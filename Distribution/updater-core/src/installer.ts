// The player side: install, update, verify, repair, roll back and uninstall the game from signed, chunked releases.
//
// Install folder layout (chosen by the player; saves and settings live elsewhere, in the OS's per-user data folders):
//   state.json                     { current, previous } — written atomically (temp file + rename)
//   versions/<version>/            a complete game; the launcher starts versions/<current>/<manifest.launch>
//   versions/<version>.manifest.json   the signed manifest that version was installed from
//   .staging/<version>/            an update being assembled — the working game is never touched until it is complete
//   .cache/<hash>                  verified downloaded chunks (kept until the update is in place, so downloads resume)
//   .cache/<hash>.part             a chunk being downloaded (resumed with an HTTP Range request)
import * as crypto from "crypto";
import * as fs from "fs";
import * as path from "path";
import * as zlib from "zlib";
import { pipeline } from "stream/promises";
import { Readable, Transform } from "stream";
import { Manifest, Platform, chunkKey, channelKey, compareVersions } from "./manifest";
import { verify, SignedDocument } from "./signing";
import type { Channel } from "./publish";

/** Where files come from: something that turns bucket keys into URLs (the website's signed-URL API, or a test server). */
export interface Source { resolve(keys: string[]): Promise<Record<string, string>>; headers?(): Record<string, string>; /** how long resolved URLs stay valid */ urlTtlMs?: number }

export interface Progress {
  phase: "checking" | "planning" | "downloading" | "assembling" | "verifying" | "finalizing" | "repairing" | "done" | "paused" | "error";
  version?: string; doneBytes: number; totalBytes: number; bytesPerSecond: number; etaSeconds: number | null; file?: string; message?: string;
}

export interface InstallState { current?: string; previous?: string; updatedAt?: string }

export class UpdateError extends Error { constructor(message: string, readonly code: string) { super(message); } }

export class Installer {
  private abort: AbortController | null = null;
  constructor(readonly root: string, readonly platform: Platform, readonly trustedKeys: string[], readonly source: Source,
    readonly onProgress: (p: Progress) => void = () => {}, readonly concurrency = 6) {}

  // ------------------------------------------------------------------ state
  get statePath() { return path.join(this.root, "state.json"); }
  versionDir(v: string) { return path.join(this.root, "versions", v); }
  manifestPath(v: string) { return path.join(this.root, "versions", v + ".manifest.json"); }
  get cacheDir() { return path.join(this.root, ".cache"); }

  async state(): Promise<InstallState> {
    try { return JSON.parse(await fs.promises.readFile(this.statePath, "utf8")); } catch { return {}; }
  }
  private async writeState(s: InstallState) {
    await fs.promises.mkdir(this.root, { recursive: true });
    s.updatedAt = new Date().toISOString();
    const tmp = this.statePath + ".tmp"; await fs.promises.writeFile(tmp, JSON.stringify(s, null, 1));
    await fs.promises.rename(tmp, this.statePath);   // atomic on the same volume
  }
  async installedManifest(v?: string): Promise<Manifest | null> {
    v ??= (await this.state()).current; if (!v) return null;
    try { return verify<Manifest>(JSON.parse(await fs.promises.readFile(this.manifestPath(v), "utf8")), this.trustedKeys); } catch { return null; }
  }
  /** Absolute path of what to launch, or null if nothing is installed. */
  async launchTarget(): Promise<string | null> {
    const s = await this.state(); const m = s.current ? await this.installedManifest(s.current) : null;
    return m ? path.join(this.versionDir(m.version), ...m.launch.split("/")) : null;
  }

  // ------------------------------------------------------------------ remote
  private async fetchJson(key: string): Promise<{ doc: unknown; raw: Buffer }> {
    const url = (await this.source.resolve([key]))[key]; if (!url) throw new UpdateError("no access to " + key, "forbidden");
    let res: Response | null = null;
    for (let attempt = 0; ; attempt++) {
      try { res = await fetch(url, { headers: this.source.headers?.() }); if (res.status < 500 || attempt >= 3) break; }
      catch (e) { if (attempt >= 3) throw new UpdateError("Can't reach the update server", "network"); }
      await new Promise(r => setTimeout(r, 400 * 2 ** attempt));
    }
    if (!res) throw new UpdateError("Can't reach the update server", "network");
    if (res.status === 401 || res.status === 403) throw new UpdateError("access denied", "forbidden");
    if (!res.ok) throw new UpdateError(`${key}: HTTP ${res.status}`, "network");
    let raw: Buffer;
    try { raw = Buffer.from(await res.arrayBuffer()); } catch { throw new UpdateError("The connection dropped while checking for updates", "network"); }
    return { doc: JSON.parse(raw.toString("utf8")), raw };
  }
  async latest(): Promise<Channel> {
    const { doc } = await this.fetchJson(channelKey(this.platform));
    const ch = verify<Channel>(doc as SignedDocument<Channel>, this.trustedKeys);
    if (ch.platform !== this.platform) throw new UpdateError("channel is for another platform", "bad-release");
    return ch;
  }
  async fetchManifest(ch: Channel): Promise<{ manifest: Manifest; raw: Buffer }> {
    const { doc, raw } = await this.fetchJson(ch.manifestKey);
    if (crypto.createHash("sha256").update(raw).digest("hex") !== ch.manifestSha256) throw new UpdateError("manifest does not match the release pointer", "bad-release");
    const manifest = verify<Manifest>(doc as SignedDocument<Manifest>, this.trustedKeys);
    if (manifest.platform !== this.platform || manifest.version !== ch.version) throw new UpdateError("manifest does not match the release", "bad-release");
    return { manifest, raw };
  }
  async check(): Promise<{ installed: string | null; latest: Channel; action: "install" | "update" | "play" }> {
    this.emit({ phase: "checking" });
    const latest = await this.latest(); const s = await this.state(); const installed = s.current && await this.installedManifest(s.current) ? s.current : null;
    const action = !installed ? "install" : installed !== latest.version ? "update" : "play";
    // a rollback publishes an older version as latest: that is still an "update"
    return { installed, latest, action };
  }

  // ------------------------------------------------------------------ planning
  /** Where every chunk of `next` can be found locally (inside the installed version), and what must be downloaded. */
  async plan(next: Manifest) {
    const cur = await this.installedManifest();
    const local = new Map<string, { file: string; offset: number }>();
    if (cur) {
      const curDir = this.versionDir(cur.version);
      for (const f of cur.files) { let off = 0; for (const h of f.chunks) { if (!local.has(h)) local.set(h, { file: path.join(curDir, ...f.path.split("/")), offset: off }); off += cur.chunks[h].size; } }
    }
    const cached = new Set<string>();
    try { for (const n of await fs.promises.readdir(this.cacheDir)) if (!n.endsWith(".part")) cached.add(n); } catch { }
    const unchangedFiles = new Set<string>(); const curByPath = new Map((cur?.files ?? []).map(f => [f.path, f]));
    for (const f of next.files) if (curByPath.get(f.path)?.hash === f.hash) unchangedFiles.add(f.path);
    const download: string[] = [];
    for (const h of Object.keys(next.chunks)) if (!local.has(h) && !cached.has(h)) download.push(h);
    const downloadBytes = download.reduce((a, h) => a + next.chunks[h].stored, 0);
    const neededDisk = next.totalSize + download.reduce((a, h) => a + next.chunks[h].size, 0) + 64 * 1024 * 1024;
    return { current: cur, local, download, downloadBytes, unchangedFiles, neededDisk };
  }

  async freeSpace(): Promise<number> {
    await fs.promises.mkdir(this.root, { recursive: true });
    const s = await fs.promises.statfs(this.root); return Number(s.bavail) * Number(s.bsize);
  }

  pause() { this.abort?.abort(); }

  // ------------------------------------------------------------------ install / update
  /** Installs or updates to `latest` (default: the published release). The installed game keeps working until the very last step. */
  async installOrUpdate(target?: Channel): Promise<string> {
    this.abort = new AbortController(); const signal = this.abort.signal;
    try {
      const ch = target ?? await this.latest();
      const before = await this.state();
      if (before.current === ch.version && await this.installedManifest(ch.version)) { this.emit({ phase: "done", version: ch.version }); return ch.version; }
      // a release rollback to the version this computer still has from before the last update: just switch back to it
      if (before.previous === ch.version && await this.installedManifest(ch.version)) { await this.writeState({ current: ch.version, previous: before.current }); this.emit({ phase: "done", version: ch.version }); return ch.version; }
      this.emit({ phase: "planning", version: ch.version });
      const { manifest, raw } = await this.fetchManifest(ch);
      const plan = await this.plan(manifest);
      const free = await this.freeSpace();
      if (free < plan.neededDisk) throw new UpdateError(`Not enough disk space: ${fmt(plan.neededDisk)} needed, ${fmt(free)} free`, "disk-space");

      await this.download(manifest, plan.download, signal, ch.version);
      const staging = path.join(this.root, ".staging", manifest.version);
      await fs.promises.rm(staging, { recursive: true, force: true }); await fs.promises.mkdir(staging, { recursive: true });
      await this.assemble(manifest, staging, plan, signal);

      // finalize: move the complete, verified version into place and switch to it atomically
      this.emit({ phase: "finalizing", version: manifest.version });
      const dest = this.versionDir(manifest.version); const s = await this.state();
      await fs.promises.mkdir(path.dirname(dest), { recursive: true });
      await fs.promises.rm(dest, { recursive: true, force: true });
      await fs.promises.rename(staging, dest);
      await fs.promises.writeFile(this.manifestPath(manifest.version), raw);
      await this.writeState({ current: manifest.version, previous: s.current });
      await this.cleanup();
      this.emit({ phase: "done", version: manifest.version, doneBytes: 1, totalBytes: 1 });
      return manifest.version;
    } catch (e: any) {
      if (signal.aborted) { this.emit({ phase: "paused", message: "Paused" }); throw new UpdateError("paused", "paused"); }
      this.emit({ phase: "error", message: e.message });
      throw e;
    } finally { this.abort = null; }
  }

  /** Keeps only the current and previous versions; clears staging and the chunk cache. */
  private async cleanup() {
    const s = await this.state(); const keep = new Set([s.current, s.previous].filter(Boolean) as string[]);
    const vdir = path.join(this.root, "versions");
    for (const n of await fs.promises.readdir(vdir).catch(() => [] as string[])) {
      const v = n.endsWith(".manifest.json") ? n.slice(0, -".manifest.json".length) : n;
      if (!keep.has(v)) await fs.promises.rm(path.join(vdir, n), { recursive: true, force: true });
    }
    await fs.promises.rm(path.join(this.root, ".staging"), { recursive: true, force: true });
    await fs.promises.rm(this.cacheDir, { recursive: true, force: true });
  }

  // ------------------------------------------------------------------ downloading
  private async download(m: Manifest, hashes: string[], signal: AbortSignal, version: string) {
    await fs.promises.mkdir(this.cacheDir, { recursive: true });
    const total = hashes.reduce((a, h) => a + m.chunks[h].stored, 0);
    let done = 0; const t0 = Date.now(); let speed = 0, lastT = t0, lastDone = 0;
    // count partial downloads already on disk towards progress
    for (const h of hashes) { try { done += (await fs.promises.stat(path.join(this.cacheDir, h + ".part"))).size; } catch { } }
    const tick = (n: number) => {
      done += n; const now = Date.now();
      if (now - lastT > 500) { const inst = (done - lastDone) / ((now - lastT) / 1000); speed = speed ? speed * .7 + inst * .3 : inst; lastT = now; lastDone = done; }
      this.emit({ phase: "downloading", version, doneBytes: done, totalBytes: total, bytesPerSecond: speed, etaSeconds: speed > 0 ? (total - done) / speed : null });
    };
    // packed stores keep many chunks in one asset: fetch them in pack order so neighbouring ranges come together
    const loc = (h: string) => m.locations?.[h];
    const keyFor = (h: string) => loc(h)?.[0] ?? chunkKey(h);
    const queue = [...hashes].sort((a, b) => m.locations ? (keyFor(a) < keyFor(b) ? -1 : keyFor(a) > keyFor(b) ? 1 : loc(a)![1] - loc(b)![1]) : m.chunks[b].stored - m.chunks[a].stored);
    const BATCH = 100, TTL = this.source.urlTtlMs ?? 20 * 60 * 1000; let urls: Record<string, string> = {}; let resolvedAt = 0;
    const urlFor = async (h: string, fresh = false) => {
      const key = keyFor(h);
      if (fresh || Date.now() - resolvedAt > TTL) urls = {};
      if (!urls[key]) {
        const batch = [...new Set([key, ...queue.slice(0, BATCH - 1).map(keyFor)])];
        urls = { ...urls, ...(await this.source.resolve(batch)) }; resolvedAt = Date.now();
      }
      const u = urls[key]; if (!u) throw new UpdateError("no access to " + key, "forbidden"); return u;
    };
    const worker = async () => {
      for (let h = queue.shift(); h; h = queue.shift()) {
        if (signal.aborted) return;
        for (let attempt = 0; ; attempt++) {
          try { await this.fetchChunk(h, m.chunks[h].size, m.chunks[h].stored, loc(h)?.[1], await urlFor(h, attempt > 0), signal, tick); break; }
          catch (e: any) {
            if (signal.aborted || e instanceof UpdateError && e.code === "forbidden") throw e;
            if (attempt >= 6) throw new UpdateError(`Download failed (${e.message})`, "network");
            // an expired signed URL is normal on long downloads: get a fresh one and carry on from the same byte
            if (e instanceof UpdateError && e.code === "expired") { urls = {}; continue; }
            await new Promise(r => setTimeout(r, 500 * 2 ** attempt));
          }
        }
      }
    };
    this.emit({ phase: "downloading", version, doneBytes: done, totalBytes: total, bytesPerSecond: 0, etaSeconds: null });
    await Promise.all(Array.from({ length: this.concurrency }, worker));
    if (signal.aborted) throw new UpdateError("paused", "paused");
  }

  /** Downloads one gzip'd chunk, resuming a partial file with a Range request, then unpacks and verifies it into the cache. */
  private async fetchChunk(hash: string, size: number, stored: number, offset: number | undefined, url: string, signal: AbortSignal, tick: (n: number) => void) {
    const part = path.join(this.cacheDir, hash + ".part"), out = path.join(this.cacheDir, hash);
    let have = 0; try { have = (await fs.promises.stat(part)).size; } catch { }
    if (offset !== undefined && have >= stored) { have = 0; await fs.promises.rm(part, { force: true }); }
    const headers: Record<string, string> = { ...(this.source.headers?.() ?? {}) };
    // packed: the chunk is bytes [offset, offset + stored) of its pack; resume from where the partial file ends
    if (offset !== undefined) headers.range = `bytes=${offset + have}-${offset + stored - 1}`;
    else if (have > 0) headers.range = `bytes=${have}-`;
    const res = await fetch(url, { headers, signal });
    if (res.status === 403 || res.status === 401) throw new UpdateError("download link expired or access revoked", res.status === 403 ? "expired" : "forbidden");
    if (res.status === 416) { have = 0; await fs.promises.rm(part, { force: true }); throw new Error("range not satisfiable"); }
    if (!res.ok || !res.body) throw new Error("HTTP " + res.status);
    if (offset !== undefined && res.status !== 206) throw new Error("server ignored the byte range");
    if (have > 0 && res.status !== 206) { have = 0; await fs.promises.rm(part, { force: true }); }   // server ignored the range: start over
    const counter = new Transform({ transform(c, _e, cb) { tick(c.length); cb(null, c); } });
    await pipeline(Readable.fromWeb(res.body as any), counter, fs.createWriteStream(part, { flags: have > 0 ? "a" : "w" }), { signal });
    // unpack + verify
    const data = zlib.gunzipSync(await fs.promises.readFile(part));
    if (data.length !== size || crypto.createHash("sha256").update(data).digest("hex") !== hash) {
      await fs.promises.rm(part, { force: true }); throw new Error("chunk failed verification");
    }
    await fs.promises.writeFile(out + ".tmp", data); await fs.promises.rename(out + ".tmp", out); await fs.promises.rm(part, { force: true });
  }

  // ------------------------------------------------------------------ assembling
  private async readChunk(h: string, m: Manifest, local: Map<string, { file: string; offset: number }>): Promise<Buffer> {
    try { return await fs.promises.readFile(path.join(this.cacheDir, h)); } catch { }
    const src = local.get(h);
    if (src) {
      const fh = await fs.promises.open(src.file, "r");
      try {
        const b = Buffer.allocUnsafe(m.chunks[h].size); const { bytesRead } = await fh.read(b, 0, b.length, src.offset);
        if (bytesRead === b.length && crypto.createHash("sha256").update(b).digest("hex") === h) return b;
      } finally { await fh.close(); }
    }
    throw new UpdateError("chunk " + h.slice(0, 12) + " unavailable", "missing-chunk");
  }

  /** Builds every file of `m` under `dir`: unchanged files are cloned from the installed version, the rest written from chunks. Every file's SHA-256 is checked. */
  private async assemble(m: Manifest, dir: string, plan: Awaited<ReturnType<Installer["plan"]>>, signal: AbortSignal, only?: Set<string>) {
    const files = only ? m.files.filter(f => only.has(f.path)) : m.files;
    const total = files.reduce((a, f) => a + f.size, 0); let done = 0;
    for (const f of files) {
      if (signal.aborted) throw new UpdateError("paused", "paused");
      const dest = path.join(dir, ...f.path.split("/")); await fs.promises.mkdir(path.dirname(dest), { recursive: true });
      const tmp = dest + ".sn-tmp";
      let ok = false;
      if (plan.unchangedFiles.has(f.path) && plan.current && !only) {
        const src = path.join(this.versionDir(plan.current.version), ...f.path.split("/"));
        try { await fs.promises.copyFile(src, tmp, fs.constants.COPYFILE_FICLONE); ok = (await hashFile(tmp)) === f.hash; } catch { ok = false; }
      }
      if (!ok) {
        const h = crypto.createHash("sha256"); const fh = await fs.promises.open(tmp, "w");
        try { for (const c of f.chunks) { const b = await this.readChunk(c, m, plan.local); h.update(b); await fh.write(b); } } finally { await fh.close(); }
        if (h.digest("hex") !== f.hash) throw new UpdateError(`${f.path} failed verification`, "corrupt");
      }
      if (f.exec && process.platform !== "win32") await fs.promises.chmod(tmp, 0o755);
      await fs.promises.rename(tmp, dest);
      done += f.size; this.emit({ phase: only ? "repairing" : "assembling", version: m.version, doneBytes: done, totalBytes: total, file: f.path });
    }
    if (!only) {
      for (const d of m.dirs) await fs.promises.mkdir(path.join(dir, ...d.split("/")), { recursive: true });
      for (const l of m.links) {
        const p = path.join(dir, ...l.path.split("/")); await fs.promises.mkdir(path.dirname(p), { recursive: true });
        await fs.promises.rm(p, { force: true }); await fs.promises.symlink(l.target, p);
      }
    }
  }

  // ------------------------------------------------------------------ verify / repair / rollback / uninstall
  /** Hashes every installed file against the manifest. */
  async verifyInstall(): Promise<{ version: string | null; bad: string[]; checked: number }> {
    const m = await this.installedManifest(); if (!m) return { version: null, bad: [], checked: 0 };
    const dir = this.versionDir(m.version); const bad: string[] = []; const total = m.totalSize; let done = 0;
    for (const f of m.files) {
      const p = path.join(dir, ...f.path.split("/"));
      try { const st = await fs.promises.stat(p); if (st.size !== f.size || await hashFile(p) !== f.hash) bad.push(f.path); } catch { bad.push(f.path); }
      done += f.size; this.emit({ phase: "verifying", version: m.version, doneBytes: done, totalBytes: total, file: f.path });
    }
    for (const l of m.links) { try { if (await fs.promises.readlink(path.join(dir, ...l.path.split("/"))) !== l.target) bad.push(l.path); } catch { bad.push(l.path); } }
    return { version: m.version, bad, checked: m.files.length };
  }

  /** Re-downloads only the chunks of damaged or missing files and rewrites those files in place. */
  async repair(): Promise<{ repaired: string[] }> {
    this.abort = new AbortController(); const signal = this.abort.signal;
    try {
      const v = await this.verifyInstall(); const m = await this.installedManifest();
      if (!m || v.bad.length === 0) { this.emit({ phase: "done", message: "All files verified" }); return { repaired: [] }; }
      const badSet = new Set(v.bad); const dir = this.versionDir(m.version);
      // chunks still readable from healthy files are reused; the rest are downloaded
      const local = new Map<string, { file: string; offset: number }>();
      for (const f of m.files) { if (badSet.has(f.path)) continue; let off = 0; for (const h of f.chunks) { if (!local.has(h)) local.set(h, { file: path.join(dir, ...f.path.split("/")), offset: off }); off += m.chunks[h].size; } }
      const needed = new Set<string>(); for (const f of m.files) if (badSet.has(f.path)) for (const h of f.chunks) if (!local.has(h)) needed.add(h);
      await this.download(m, [...needed], signal, m.version);
      await this.assemble(m, dir, { current: null, local, download: [], downloadBytes: 0, unchangedFiles: new Set(), neededDisk: 0 }, signal, new Set(m.files.filter(f => badSet.has(f.path)).map(f => f.path)));
      for (const l of m.links) if (badSet.has(l.path)) { const p = path.join(dir, ...l.path.split("/")); await fs.promises.rm(p, { force: true }); await fs.promises.symlink(l.target, p); }
      await fs.promises.rm(this.cacheDir, { recursive: true, force: true });
      this.emit({ phase: "done", version: m.version, message: `Repaired ${v.bad.length} file(s)` });
      return { repaired: v.bad };
    } finally { this.abort = null; }
  }

  /** Switches back to the previously installed version (kept on disk after every update). */
  async rollbackLocal(): Promise<string> {
    const s = await this.state();
    if (!s.previous || !(await this.installedManifest(s.previous))) throw new UpdateError("no previous version on this computer", "no-previous");
    await this.writeState({ current: s.previous, previous: s.current });
    return s.previous;
  }

  async uninstall(): Promise<void> {
    for (const n of ["versions", ".staging", ".cache", "state.json", "state.json.tmp"]) await fs.promises.rm(path.join(this.root, n), { recursive: true, force: true });
    try { if ((await fs.promises.readdir(this.root)).length === 0) await fs.promises.rmdir(this.root); } catch { }
  }

  private emit(p: Partial<Progress> & { phase: Progress["phase"] }) {
    this.onProgress({ doneBytes: 0, totalBytes: 0, bytesPerSecond: 0, etaSeconds: null, ...p });
  }
}

export async function hashFile(p: string): Promise<string> {
  const h = crypto.createHash("sha256");
  await pipeline(fs.createReadStream(p, { highWaterMark: 4 * 1024 * 1024 }), new Transform({ transform(c, _e, cb) { h.update(c); cb(); } }));
  return h.digest("hex");
}
export const fmt = (b: number) => b >= 1e9 ? (b / 1e9).toFixed(2) + " GB" : b >= 1e6 ? (b / 1e6).toFixed(1) + " MB" : (b / 1e3).toFixed(0) + " KB";
export { compareVersions };
