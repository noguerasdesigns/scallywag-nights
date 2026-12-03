// The release side: turn a platform build into a signed, chunked release; publish it; roll back; prune old releases.
//
// Bucket layout
//   chunks/<aa>/<sha256>.gz                   immutable gzip'd content chunks, shared by every release and platform
//   releases/<platform>/<version>/manifest.json   signed manifest
//   releases/history.json                     signed list of every release (status: live, previous, withdrawn, archived)
//   channels/<platform>/latest.json           signed pointer the launchers read
//   launcher/...                              launcher installers and their update feeds
import * as crypto from "crypto";
import * as zlib from "zlib";
import { Manifest, Platform, scanBuild, diffManifests, chunkKey, manifestKey, channelKey, channelArchiveKey, historyKey } from "./manifest";
import { sign, verify, SignedDocument, KeyPairPem } from "./signing";
import { Store } from "./store";
import { GitHubStore, gameTag, packKey } from "./github";
import * as fs from "fs";
import * as os from "os";
import * as path from "path";

export interface Channel {
  product: "scallywag-nights"; platform: Platform; version: string; title?: string; notes?: string;
  manifestKey: string; manifestSha256: string; publishedAt: string; totalSize: number; fullDownloadSize: number;
}
export type ReleaseStatus = "live" | "previous" | "withdrawn" | "archived";
export interface HistoryEntry {
  platform: Platform; version: string; title?: string; notes?: string; publishedAt: string; manifestKey: string; manifestSha256: string;
  totalSize: number; fullDownloadSize: number; updateSizeFromPrevious?: number; previousVersion?: string; status: ReleaseStatus;
}
export interface History { product: "scallywag-nights"; updatedAt: string; releases: HistoryEntry[] }

const gzip = (b: Buffer) => zlib.gzipSync(b, { level: 6 });
const json = (o: unknown) => Buffer.from(JSON.stringify(o, null, 1));
const sha = (b: Buffer) => crypto.createHash("sha256").update(b).digest("hex");

export async function readSigned<T>(store: Store, key: string, trusted: string[]): Promise<{ payload: T; raw: Buffer } | null> {
  const raw = await store.get(key); if (!raw) return null;
  return { payload: verify<T>(JSON.parse(raw.toString("utf8")) as SignedDocument<T>, trusted), raw };
}

/** Every chunk hash already in the bucket (from the manifests of releases still kept there). */
export async function knownChunks(store: Store, trusted: string[]): Promise<Set<string>> {
  const set = new Set<string>();
  for (const m of await store.list("releases/")) {
    if (!m.key.endsWith("/manifest.json")) continue;
    const doc = await readSigned<Manifest>(store, m.key, trusted); if (!doc) continue;
    for (const h of Object.keys(doc.payload.chunks)) set.add(h);
  }
  return set;
}

export interface PreparedRelease {
  manifest: Manifest; signedManifest: Buffer; diff: ReturnType<typeof diffManifests>; previous: Manifest | null;
  stagedChunks: string[]; stagedBytes: number;
}

/**
 * Scans a build and writes the chunks the bucket doesn't have yet (gzip'd) plus the signed manifest into `staging`.
 * Nothing is uploaded. `previous` is the currently published manifest (for the update-size estimate).
 */
export async function prepareRelease(o: {
  buildDir: string; platform: Platform; version: string; title?: string; launch: string;
  staging: Store; existing: Set<string>; previous: Manifest | null; keys: KeyPairPem;
  progress?: (done: number, total: number, file: string) => void;
}): Promise<PreparedRelease> {
  const staged: string[] = []; let stagedBytes = 0;
  const manifest = await scanBuild(o.buildDir, { platform: o.platform, version: o.version, launch: o.launch, title: o.title }, async (info, data) => {
    const key = chunkKey(info.hash);
    const prevEntry = o.previous?.chunks[info.hash];
    if (o.existing.has(info.hash) && prevEntry) return prevEntry.stored;   // already published: reuse its stored size
    const existingStaged = await o.staging.get(key);
    if (existingStaged) return existingStaged.length;
    const z = gzip(Buffer.from(data)); await o.staging.put(key, z); staged.push(info.hash); stagedBytes += z.length;
    return z.length;
  }, o.progress);
  if (!manifest.files.some(f => f.path === o.launch || f.path.startsWith(o.launch + "/"))) throw new Error(`launch target "${o.launch}" is not in the build`);
  const signedManifest = json(sign(manifest, o.keys.privateKeyPem, o.keys.publicKeyPem));
  await o.staging.put(manifestKey(o.platform, o.version), signedManifest);
  return { manifest, signedManifest, diff: diffManifests(o.previous, manifest), previous: o.previous, stagedChunks: staged, stagedBytes };
}

/**
 * Publishes a prepared release: chunks first, then the manifest, then history, and only last the channel pointer, so a
 * launcher can never see a release whose data is not fully uploaded. The release it replaces stays as "previous".
 */
export async function publishRelease(o: {
  staging: Store; remote: Store; platform: Platform; version: string; notes?: string; keys: KeyPairPem; trusted: string[];
  progress?: (done: number, total: number, what: string) => void;
}): Promise<{ channel: Channel; uploadedChunks: number; uploadedBytes: number }> {
  const mKey = manifestKey(o.platform, o.version);
  let signedManifest = await o.staging.get(mKey); if (!signedManifest) throw new Error("release not prepared: " + mKey);
  const manifest = verify<Manifest>(JSON.parse(signedManifest.toString("utf8")), o.trusted);
  let done = 0, bytes = 0, uploaded = 0;
  if (o.remote instanceof GitHubStore) {
    // GitHub Releases: new chunks are packed into a few large assets; the manifest records where every chunk lives
    const r = await packAndUpload(o.remote, o.staging, manifest, o.platform, o.version, o.trusted, o.progress);
    manifest.locations = r.locations; bytes = r.bytes; uploaded = r.chunks;
    signedManifest = json(sign(manifest, o.keys.privateKeyPem, o.keys.publicKeyPem));
  } else {
    const remoteChunks = new Set((await o.remote.list("chunks/")).map(e => e.key));
    const todo = Object.keys(manifest.chunks).map(chunkKey).filter(k => !remoteChunks.has(k));
    const queue = [...todo];
    const worker = async () => {
      for (let k = queue.shift(); k; k = queue.shift()) {
        const data = await o.staging.get(k); if (!data) throw new Error("staged chunk missing: " + k);
        await o.remote.put(k, data); bytes += data.length; done++; o.progress?.(done, todo.length, k);
      }
    };
    await Promise.all(Array.from({ length: 8 }, worker));
    uploaded = todo.length;
  }
  await o.remote.put(mKey, signedManifest);

  const history = (await readSigned<History>(o.remote, historyKey, o.trusted))?.payload ?? { product: "scallywag-nights", updatedAt: "", releases: [] };
  const prevLive = history.releases.find(r => r.platform === o.platform && r.status === "live");
  let prevManifest: Manifest | null = null;
  if (prevLive) prevManifest = (await readSigned<Manifest>(o.remote, prevLive.manifestKey, o.trusted))?.payload ?? null;
  const d = diffManifests(prevManifest, manifest);
  for (const r of history.releases) if (r.platform === o.platform && (r.status === "live" || r.status === "previous")) r.status = r === prevLive ? "previous" : "archived";
  const now = new Date().toISOString();
  const entry: HistoryEntry = {
    platform: o.platform, version: o.version, title: manifest.title, notes: o.notes, publishedAt: now, manifestKey: mKey, manifestSha256: sha(signedManifest),
    totalSize: manifest.totalSize, fullDownloadSize: d.fullDownloadBytes, updateSizeFromPrevious: prevManifest ? d.downloadBytes : undefined, previousVersion: prevLive?.version, status: "live",
  };
  history.releases = history.releases.filter(r => !(r.platform === o.platform && r.version === o.version));
  history.releases.unshift(entry); history.updatedAt = now;
  await o.remote.put(historyKey, json(sign(history, o.keys.privateKeyPem, o.keys.publicKeyPem)));
  const channel = channelFrom(entry);
  const signedChannel = json(sign(channel, o.keys.privateKeyPem, o.keys.publicKeyPem));
  // every signed pointer is archived, so the website can roll launchers back to an older release by serving its
  // archived pointer, without the signing key ever leaving the release machine
  await o.remote.put(channelArchiveKey(o.platform, o.version), signedChannel);
  await o.remote.put(channelKey(o.platform), signedChannel);
  return { channel, uploadedChunks: uploaded, uploadedBytes: bytes };
}

const channelFrom = (e: HistoryEntry): Channel => ({
  product: "scallywag-nights", platform: e.platform, version: e.version, title: e.title, notes: e.notes, manifestKey: e.manifestKey,
  manifestSha256: e.manifestSha256, publishedAt: e.publishedAt, totalSize: e.totalSize, fullDownloadSize: e.fullDownloadSize,
});

/**
 * Emergency rollback: the live release is marked withdrawn and the channel points back to `toVersion` (default: the
 * previous release). Launchers then install it like any update, from chunks that are still in the bucket.
 */
export async function rollbackRelease(o: { remote: Store; platform: Platform; toVersion?: string; keys: KeyPairPem; trusted: string[] }): Promise<Channel> {
  const history = (await readSigned<History>(o.remote, historyKey, o.trusted))?.payload;
  if (!history) throw new Error("no release history");
  const live = history.releases.find(r => r.platform === o.platform && r.status === "live");
  const target = o.toVersion
    ? history.releases.find(r => r.platform === o.platform && r.version === o.toVersion && r.status !== "withdrawn")
    : history.releases.find(r => r.platform === o.platform && r.status === "previous");
  if (!target) throw new Error("no release to roll back to");
  if (!(await o.remote.has(target.manifestKey))) throw new Error(`release ${target.version} has been pruned from storage`);
  if (live) live.status = "withdrawn";
  target.status = "live"; history.updatedAt = new Date().toISOString();
  // whatever came before the target becomes the new fallback
  const older = history.releases.filter(r => r.platform === o.platform && r !== target && r.status !== "withdrawn");
  for (const r of older) if (r.status === "previous" || r.status === "live") r.status = "archived";
  const fallback = older.find(r => r.status === "archived"); if (fallback) fallback.status = "previous";
  await o.remote.put(historyKey, json(sign(history, o.keys.privateKeyPem, o.keys.publicKeyPem)));
  const channel = channelFrom(target);
  await o.remote.put(channelKey(o.platform), json(sign(channel, o.keys.privateKeyPem, o.keys.publicKeyPem)));
  return channel;
}

/** Keeps the live and previous release per platform (plus `keepArchived` more) and deletes everything else, chunks included. */
export async function pruneReleases(o: { remote: Store; keys: KeyPairPem; trusted: string[]; keepArchived?: number; dryRun?: boolean }): Promise<{ deletedReleases: string[]; deletedChunks: number; freedBytes: number }> {
  const history = (await readSigned<History>(o.remote, historyKey, o.trusted))?.payload; if (!history) return { deletedReleases: [], deletedChunks: 0, freedBytes: 0 };
  const keep = new Set<string>(); const drop: HistoryEntry[] = [];
  for (const p of ["mac", "windows"] as Platform[]) {
    let archived = 0;
    for (const r of history.releases.filter(x => x.platform === p)) {
      if (r.status === "live" || r.status === "previous" || (r.status === "archived" && archived++ < (o.keepArchived ?? 0))) keep.add(r.manifestKey); else drop.push(r);
    }
  }
  const needed = new Set<string>();
  for (const k of keep) { const m = await readSigned<Manifest>(o.remote, k, o.trusted); if (m) for (const h of Object.keys(m.payload.chunks)) needed.add(chunkKey(h)); }
  const chunks = await o.remote.list("chunks/"); let freed = 0, n = 0;
  for (const c of chunks) if (!needed.has(c.key)) { freed += c.size; n++; if (!o.dryRun) await o.remote.delete(c.key); }
  if (!o.dryRun) {
    for (const r of drop) await o.remote.delete(r.manifestKey);
    history.releases = history.releases.filter(r => !drop.includes(r)); history.updatedAt = new Date().toISOString();
    await o.remote.put(historyKey, json(sign(history, o.keys.privateKeyPem, o.keys.publicKeyPem)));
  }
  return { deletedReleases: drop.map(r => `${r.platform} ${r.version}`), deletedChunks: n, freedBytes: freed };
}

/** Largest pack asset: GitHub allows 2 GiB per asset; stay well below it. */
export const MAX_PACK_BYTES = 1536 * 1024 * 1024;

/**
 * Finds every chunk already published (in any kept release's packs) and packs the rest, in file order, into
 * pack-<platform>-<n>.bin assets of the new game-<version> release.
 */
export async function packAndUpload(remote: GitHubStore, staging: Store, manifest: Manifest, platform: Platform, version: string, trusted: string[],
  progress?: (done: number, total: number, what: string) => void, maxPack = MAX_PACK_BYTES) {
  const known = new Map<string, [string, number]>();
  const history = (await readSigned<History>(remote, historyKey, trusted))?.payload;
  for (const r of history?.releases ?? []) {
    const m = (await readSigned<Manifest>(remote, r.manifestKey, trusted).catch(() => null))?.payload;
    for (const [h, l] of Object.entries(m?.locations ?? {})) if (!known.has(h)) known.set(h, l);
  }
  const order: string[] = []; const seen = new Set<string>();
  for (const f of manifest.files) for (const h of f.chunks) if (!seen.has(h)) { seen.add(h); order.push(h); }
  const locations: Record<string, [string, number]> = {}; const missing: string[] = [];
  for (const h of order) { const l = known.get(h); if (l) locations[h] = l; else missing.push(h); }

  const tmp = fs.mkdtempSync(path.join(os.tmpdir(), "sn-packs-")); const packs: { key: string; file: string; size: number }[] = [];
  try {
    let fd = -1, offset = 0, n = 0, file = "";
    const open = () => { n++; file = path.join(tmp, `pack-${platform}-${n}.bin`); fd = fs.openSync(file, "w"); offset = 0; packs.push({ key: packKey(gameTag(version), path.basename(file)), file, size: 0 }); };
    for (const h of missing) {
      const data = await staging.get(chunkKey(h)); if (!data) throw new Error("staged chunk missing: " + h);
      if (fd < 0 || offset + data.length > maxPack) { if (fd >= 0) fs.closeSync(fd); open(); }
      fs.writeSync(fd, data); locations[h] = [packs[packs.length - 1].key, offset]; offset += data.length; packs[packs.length - 1].size = offset;
    }
    if (fd >= 0) fs.closeSync(fd);
    let bytes = 0, i = 0;
    for (const p of packs) { progress?.(i, packs.length, path.basename(p.file)); await remote.putFile(p.key, p.file); bytes += p.size; progress?.(++i, packs.length, path.basename(p.file)); }
    return { locations, bytes, chunks: missing.length, packs: packs.map(p => p.key) };
  } finally { fs.rmSync(tmp, { recursive: true, force: true }); }
}

/** GitHub pruning: keeps live + previous (+ keepArchived) releases and every game release whose packs they still use. */
export async function pruneGitHub(o: { remote: GitHubStore; keys: KeyPairPem; trusted: string[]; keepArchived?: number; dryRun?: boolean }): Promise<{ deletedReleases: string[] }> {
  const history = (await readSigned<History>(o.remote, historyKey, o.trusted))?.payload; if (!history) return { deletedReleases: [] };
  const keep: HistoryEntry[] = [], drop: HistoryEntry[] = [];
  for (const p of ["mac", "windows"] as Platform[]) {
    let archived = 0;
    for (const r of history.releases.filter(x => x.platform === p))
      (r.status === "live" || r.status === "previous" || (r.status === "archived" && archived++ < (o.keepArchived ?? 0)) ? keep : drop).push(r);
  }
  const neededTags = new Set<string>();
  for (const r of keep) {
    neededTags.add(gameTag(r.version));
    const m = (await readSigned<Manifest>(o.remote, r.manifestKey, o.trusted))?.payload;
    for (const l of Object.values(m?.locations ?? {})) neededTags.add(l[0].split("/")[1]);
  }
  const deleted: string[] = [];
  for (const tag of await o.remote.tags()) if (tag.startsWith("game-") && !neededTags.has(tag)) { deleted.push(tag); if (!o.dryRun) await o.remote.deleteRelease(tag); }
  if (!o.dryRun) {
    // manifests of dropped releases that live in kept game releases (the other platform still uses that tag)
    for (const r of drop) if (neededTags.has(gameTag(r.version))) await o.remote.delete(r.manifestKey);
    history.releases = history.releases.filter(r => !drop.includes(r)); history.updatedAt = new Date().toISOString();
    await o.remote.put(historyKey, json(sign(history, o.keys.privateKeyPem, o.keys.publicKeyPem)));
  }
  return { deletedReleases: deleted };
}
