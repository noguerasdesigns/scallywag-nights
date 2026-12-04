// GitHub Releases as the release store, for a private distribution repository (only release files, never source).
//
// Layout in the distribution repo:
//   release "channels" (prerelease, assets replaced in place):
//       latest-<platform>.json          signed pointer launchers read
//       archive-<platform>-<version>.json   every signed pointer ever published (for rollback)
//       history.json                    signed list of every release
//       news.json                       signed announcements
//   release "game-<version>" (prerelease):
//       manifest-<platform>.json        signed manifest; every chunk has a location [asset key, byte offset]
//       pack-<platform>-<n>.bin         new chunks of this release, gzip'd and concatenated (each well under 2 GiB)
//   release "launcher-v<version>": launcher installers + update feed. Created as a pre-release (test build); once
//                                  verified on real PCs, sn.sh promote-launcher makes it the repo's "latest" release,
//                                  which is what installed launchers update to
//
// Downloads: the GitHub API answers an authenticated asset request with a redirect to a short-lived signed URL that
// supports Range requests. The launcher downloads each chunk as a byte range of its pack, and resolves a new URL
// whenever the old one expires, so large downloads resume across expiries.
import * as fs from "fs";
import { Store } from "./store";
import type { Source } from "./installer";

export interface GitHubRepo { owner: string; repo: string; apiBase?: string; uploadBase?: string }
const api = (r: GitHubRepo) => (r.apiBase ?? "https://api.github.com").replace(/\/$/, "");
const uploads = (r: GitHubRepo) => (r.uploadBase ?? "https://uploads.github.com").replace(/\/$/, "");

export const CHANNELS_TAG = "channels";
export const gameTag = (version: string) => `game-${version}`;
export const packKey = (tag: string, name: string) => `packs/${tag}/${name}`;

/** Maps the generic store keys used by publish.ts / installer.ts onto (release tag, asset name). */
export function tagAsset(key: string): { tag: string; asset: string } {
  let m: RegExpExecArray | null;
  if ((m = /^channels\/(mac|windows)\/latest\.json$/.exec(key))) return { tag: CHANNELS_TAG, asset: `latest-${m[1]}.json` };
  if ((m = /^channels\/(mac|windows)\/archive\/([^/]+)\.json$/.exec(key))) return { tag: CHANNELS_TAG, asset: `archive-${m[1]}-${m[2]}.json` };
  if (key === "releases/history.json") return { tag: CHANNELS_TAG, asset: "history.json" };
  if (key === "news.json") return { tag: CHANNELS_TAG, asset: "news.json" };
  if ((m = /^releases\/(mac|windows)\/([^/]+)\/manifest\.json$/.exec(key))) return { tag: gameTag(m[2]), asset: `manifest-${m[1]}.json` };
  if ((m = /^packs\/([^/]+)\/([^/]+)$/.exec(key))) return { tag: m[1], asset: m[2] };
  // launcher builds: every file of launcher <version> (both platforms' installers, update ZIP/EXE, blockmaps and
  // electron-builder's latest*.yml) goes into the normal release "launcher-v<version>" under its own name, which is
  // what electron-updater's private GitHub provider reads from the repo's latest release
  if ((m = /^launcher\/(mac|windows)\/latest\.json$/.exec(key))) return { tag: CHANNELS_TAG, asset: `launcher-${m[1]}.json` };
  if ((m = /^launcher\/(mac|windows)\/(\d[^/]*)\/([^/]+)$/.exec(key))) return { tag: `launcher-v${m[2]}`, asset: m[3] };
  throw new Error("no GitHub location for key " + key);
}
const keyOf = (tag: string, asset: string): string | null => {
  let m: RegExpExecArray | null;
  if (tag === CHANNELS_TAG) {
    if ((m = /^latest-(mac|windows)\.json$/.exec(asset))) return `channels/${m[1]}/latest.json`;
    if ((m = /^archive-(mac|windows)-(.+)\.json$/.exec(asset))) return `channels/${m[1]}/archive/${m[2]}.json`;
    if (asset === "history.json") return "releases/history.json";
    if (asset === "news.json") return "news.json";
    if ((m = /^launcher-(mac|windows)\.json$/.exec(asset))) return `launcher/${m[1]}/latest.json`;
    return null;
  }
  if (tag.startsWith("game-")) {
    if ((m = /^manifest-(mac|windows)\.json$/.exec(asset))) return `releases/${m[1]}/${tag.slice(5)}/manifest.json`;
    return packKey(tag, asset);
  }
  return null;
};

type Asset = { id: number; name: string; size: number; url: string };
type Release = { id: number; tag_name: string; upload_url: string; assets: Asset[]; prerelease: boolean; draft: boolean };

const isApi = (u: string | null) => { try { const h = new URL(u ?? "").host; return h === "api.github.com" || h.startsWith("localhost") || h.startsWith("127.0.0.1"); } catch { return false; } };

async function gh(r: GitHubRepo, token: string, path: string, init: RequestInit = {}): Promise<Response> {
  const url = path.startsWith("http") ? path : api(r) + path;
  for (let attempt = 0; ; attempt++) {
    let res: Response;
    try {
      res = await fetch(url, { ...init, headers: { accept: "application/vnd.github+json", authorization: `Bearer ${token}`, "x-github-api-version": "2022-11-28", "user-agent": "scallywag-nights-release", ...(init.headers as Record<string, string> | undefined) } });
    } catch (e) { if (attempt >= 4) throw e; await new Promise(z => setTimeout(z, 600 * 2 ** attempt)); continue; }
    if ((res.status >= 500 || res.status === 429) && attempt < 4) { await new Promise(z => setTimeout(z, 800 * 2 ** attempt)); continue; }
    return res;
  }
}

/** Publisher side (Release Manager / release tool): needs a token with Contents read+write on the distribution repo. */
export class GitHubStore implements Store {
  private cache = new Map<string, Release | null>();
  constructor(readonly repo: GitHubRepo, private readonly token: string) {}
  get name() { return `github:${this.repo.owner}/${this.repo.repo}`; }

  private async release(tag: string, create: boolean): Promise<Release | null> {
    if (this.cache.has(tag) && (this.cache.get(tag) || !create)) return this.cache.get(tag)!;
    let res = await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases/tags/${encodeURIComponent(tag)}`);
    let rel: Release | null = null;
    if (res.ok) rel = await res.json() as Release;
    else if (res.status !== 404) throw new Error(`GitHub release ${tag}: ${res.status} ${await res.text()}`);
    if (!rel && create) {
      const title = tag === CHANNELS_TAG ? "Release channels (managed by the Release Manager)" : tag.startsWith("game-") ? `Game ${tag.slice(5)}` : tag;
      res = await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases`, { method: "POST", headers: { "content-type": "application/json" },
        body: JSON.stringify({ tag_name: tag, name: title, prerelease: true /* launcher-v* too: a launcher becomes the stable "latest" release only via sn.sh promote-launcher */, body: tag === CHANNELS_TAG ? "Signed pointers the Scallywag Nights Launcher reads. Do not edit by hand." : "" }) });
      if (!res.ok) throw new Error(`GitHub create release ${tag}: ${res.status} ${await res.text()}`);
      rel = await res.json() as Release;
    }
    this.cache.set(tag, rel); return rel;
  }
  private async refreshAssets(rel: Release) {
    const res = await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases/${rel.id}/assets?per_page=100`);
    if (!res.ok) throw new Error(`GitHub assets: ${res.status}`);
    let all: Asset[] = await res.json() as Asset[];
    // follow pagination for big releases
    let link = res.headers.get("link");
    while (link && /<([^>]+)>;\s*rel="next"/.test(link)) {
      const next = /<([^>]+)>;\s*rel="next"/.exec(link)![1]; const r2 = await gh(this.repo, this.token, next); all = all.concat(await r2.json() as Asset[]); link = r2.headers.get("link");
    }
    rel.assets = all; return all;
  }

  /** Uploads a file (streamed, so 1.5 GB packs do not sit in memory), replacing any asset with the same name. */
  async putFile(key: string, file: string, contentType = "application/octet-stream") {
    const { tag, asset } = tagAsset(key);
    const rel = (await this.release(tag, true))!;
    const old = (await this.refreshAssets(rel)).find(a => a.name === asset);
    if (old) await this.deleteAsset(old.id);
    const size = fs.statSync(file).size;
    for (let attempt = 0; ; attempt++) {
      const res = await fetch(`${uploads(this.repo)}/repos/${this.repo.owner}/${this.repo.repo}/releases/${rel.id}/assets?name=${encodeURIComponent(asset)}`, {
        method: "POST", headers: { authorization: `Bearer ${this.token}`, "content-type": contentType, "content-length": String(size), accept: "application/vnd.github+json", "user-agent": "scallywag-nights-release" },
        body: fs.createReadStream(file) as any, duplex: "half",
      } as RequestInit).catch(e => ({ ok: false, status: 0, text: async () => String(e) }) as unknown as Response);
      if (res.ok) { rel.assets.push(await res.json() as Asset); return; }
      if (attempt >= 3) throw new Error(`GitHub upload ${asset}: ${res.status} ${await res.text()}`);
      // a half-finished upload leaves a "starter" asset behind: remove it before retrying
      const stale = (await this.refreshAssets(rel)).find(a => a.name === asset); if (stale) await this.deleteAsset(stale.id);
      await new Promise(z => setTimeout(z, 2000 * 2 ** attempt));
    }
  }
  async put(key: string, data: Buffer, contentType?: string) {
    const tmp = `${require("os").tmpdir()}/sn-gh-${process.pid}-${Date.now()}`;
    fs.writeFileSync(tmp, data);
    try { await this.putFile(key, tmp, contentType ?? (key.endsWith(".json") ? "application/json" : "application/octet-stream")); } finally { fs.rmSync(tmp, { force: true }); }
  }
  private async deleteAsset(id: number) {
    const res = await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases/assets/${id}`, { method: "DELETE" });
    if (!res.ok && res.status !== 404) throw new Error(`GitHub delete asset: ${res.status}`);
  }
  async get(key: string): Promise<Buffer | null> {
    const { tag, asset } = tagAsset(key);
    const rel = await this.release(tag, false); if (!rel) return null;
    const a = (await this.refreshAssets(rel)).find(x => x.name === asset); if (!a) return null;
    const res = await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases/assets/${a.id}`, { headers: { accept: "application/octet-stream" } });
    if (!res.ok) throw new Error(`GitHub download ${asset}: ${res.status}`);
    return Buffer.from(await res.arrayBuffer());
  }
  async has(key: string) {
    const { tag, asset } = tagAsset(key);
    const rel = await this.release(tag, false); if (!rel) return false;
    return (await this.refreshAssets(rel)).some(a => a.name === asset);
  }
  async delete(key: string) {
    const { tag, asset } = tagAsset(key);
    const rel = await this.release(tag, false); if (!rel) return;
    const a = (await this.refreshAssets(rel)).find(x => x.name === asset); if (a) await this.deleteAsset(a.id);
  }
  async deleteRelease(tag: string) {
    const rel = await this.release(tag, false); if (!rel) return;
    await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases/${rel.id}`, { method: "DELETE" });
    await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/git/refs/tags/${encodeURIComponent(tag)}`, { method: "DELETE" });
    this.cache.delete(tag);
  }
  /** Keys of every asset in every release whose key starts with `prefix`. */
  async list(prefix: string) {
    const out: { key: string; size: number }[] = [];
    for (let page = 1; page < 50; page++) {
      const res = await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases?per_page=100&page=${page}`);
      if (!res.ok) throw new Error(`GitHub releases: ${res.status}`);
      const rels = await res.json() as Release[]; if (!rels.length) break;
      for (const rel of rels) {
        const assets = rel.assets.length >= 100 ? await this.refreshAssets(rel) : rel.assets;
        for (const a of assets) { const k = keyOf(rel.tag_name, a.name); if (k && k.startsWith(prefix)) out.push({ key: k, size: a.size }); }
      }
      if (rels.length < 100) break;
    }
    return out;
  }
  /** Every release tag in the repo (for pruning). */
  async tags(): Promise<string[]> {
    const res = await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases?per_page=100`);
    return res.ok ? (await res.json() as Release[]).map(r => r.tag_name) : [];
  }
}

/**
 * Player side: resolves store keys to short-lived signed download URLs using the playtester's own GitHub token (a
 * GitHub App user token that can only read the distribution repo). The token is sent to api.github.com only; the
 * signed URL it redirects to needs no token.
 */
export class GitHubSource implements Source {
  private releases = new Map<string, { at: number; assets: Asset[] }>();
  readonly urlTtlMs = 4 * 60 * 1000;   // GitHub's signed asset URLs last about five minutes
  constructor(readonly repo: GitHubRepo, private readonly token: () => Promise<string>) {}

  private async assets(tag: string): Promise<Asset[]> {
    const c = this.releases.get(tag);
    // the channels release changes when something is published or rolled back: never trust an old listing of it
    if (c && (tag !== CHANNELS_TAG || Date.now() - c.at < 5_000)) return c.assets;
    const t = await this.token();
    const res = await gh(this.repo, t, `/repos/${this.repo.owner}/${this.repo.repo}/releases/tags/${encodeURIComponent(tag)}`);
    if (res.status === 401) throw Object.assign(new Error("Your GitHub sign-in has expired. Please sign in again."), { status: 401 });
    if (res.status === 404 || res.status === 403) throw Object.assign(new Error(res.status === 404 ? `Release ${tag} not found (or this account has no access to the playtest)` : "This GitHub account does not have playtest access."), { status: 403 });
    if (!res.ok) throw new Error(`GitHub: ${res.status}`);
    const rel = await res.json() as Release;
    let assets = rel.assets;
    if (assets.length >= 30) {   // the release object lists only the first 30 assets
      assets = []; for (let page = 1; page < 40; page++) {
        const r = await gh(this.repo, t, `/repos/${this.repo.owner}/${this.repo.repo}/releases/${rel.id}/assets?per_page=100&page=${page}`);
        const batch = await r.json() as Asset[]; assets = assets.concat(batch); if (batch.length < 100) break;
      }
    }
    this.releases.set(tag, { at: Date.now(), assets }); return assets;
  }

  async resolve(keys: string[]): Promise<Record<string, string>> {
    const out: Record<string, string> = {}; const t = await this.token();
    for (const key of [...new Set(keys)]) {
      const { tag, asset } = tagAsset(key);
      // two tries: an asset that was just replaced (channels) has a new id, so a stale listing is refreshed once
      for (let attempt = 0; attempt < 2 && !out[key]; attempt++) {
        if (attempt > 0) this.releases.delete(tag);
        const a = (await this.assets(tag)).find(x => x.name === asset);
        if (!a) continue;
        // the asset's own API url follows the repo wherever it lives; if the repo was moved (transferred or renamed) the
        // API first answers 301/307 to its new address: follow those (with the token) until the signed download URL
        let res = await gh(this.repo, t, a.url || `/repos/${this.repo.owner}/${this.repo.repo}/releases/assets/${a.id}`, { headers: { accept: "application/octet-stream" }, redirect: "manual" });
        for (let hop = 0; hop < 3 && [301, 307, 308].includes(res.status) && isApi(res.headers.get("location")); hop++)
          res = await gh(this.repo, t, res.headers.get("location")!, { headers: { accept: "application/octet-stream" }, redirect: "manual" });
        const loc = res.headers.get("location");
        if (loc) out[key] = loc;
        else if (res.status === 401 || res.status === 403) throw Object.assign(new Error("This GitHub account does not have playtest access."), { status: 403 });
        else if (res.status !== 404) throw new Error(`GitHub asset ${asset}: ${res.status}`);
      }
    }
    return out;
  }
}
