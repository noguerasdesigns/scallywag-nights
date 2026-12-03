// Release manifests: every file of a platform build, its SHA-256, and the content-defined chunks it is made of.
import * as fs from "fs";
import * as path from "path";
import { chunkFile, ChunkInfo } from "./chunker";

export type Platform = "mac" | "windows";
export const PLATFORMS: Platform[] = ["mac", "windows"];

export interface ManifestFile {
  path: string;          // relative, forward slashes
  size: number;
  hash: string;          // SHA-256 of the whole file
  exec?: boolean;        // needs the executable bit (macOS)
  chunks: string[];      // chunk hashes in order
}
export interface ManifestLink { path: string; target: string }
export interface ChunkEntry { size: number; stored: number }   // stored = compressed bytes in the bucket

export interface Manifest {
  format: 1;
  product: "scallywag-nights";
  platform: Platform;
  version: string;
  title?: string;
  createdAt: string;
  launch: string;                    // relative path of what the launcher starts (the .app on macOS, the .exe on Windows)
  totalSize: number;                 // installed bytes
  files: ManifestFile[];
  links: ManifestLink[];
  dirs: string[];                    // empty directories to recreate
  chunks: Record<string, ChunkEntry>;
  /** Packed stores (GitHub Releases): where each chunk lives, as [store key of the pack asset, byte offset]. */
  locations?: Record<string, [string, number]>;
}

export const chunkKey = (hash: string) => `chunks/${hash.slice(0, 2)}/${hash}.gz`;
export const manifestKey = (platform: Platform, version: string) => `releases/${platform}/${version}/manifest.json`;
export const channelKey = (platform: Platform) => `channels/${platform}/latest.json`;
export const channelArchiveKey = (platform: Platform, version: string) => `channels/${platform}/archive/${version}.json`;
export const historyKey = "releases/history.json";

const SKIP = (name: string) => name === ".DS_Store" || name.startsWith("._") || name === "Thumbs.db";

/** Walks a build folder (sorted, deterministic). */
export async function listBuild(root: string): Promise<{ files: { rel: string; abs: string; exec: boolean; size: number }[]; links: ManifestLink[]; dirs: string[] }> {
  const files: { rel: string; abs: string; exec: boolean; size: number }[] = []; const links: ManifestLink[] = []; const dirs: string[] = [];
  async function walk(dir: string, rel: string) {
    const entries = (await fs.promises.readdir(dir, { withFileTypes: true })).filter(e => !SKIP(e.name)).sort((a, b) => a.name < b.name ? -1 : a.name > b.name ? 1 : 0);
    if (entries.length === 0 && rel) dirs.push(rel);
    for (const e of entries) {
      const abs = path.join(dir, e.name), r = rel ? rel + "/" + e.name : e.name;
      if (e.isSymbolicLink()) links.push({ path: r, target: await fs.promises.readlink(abs) });
      else if (e.isDirectory()) await walk(abs, r);
      else if (e.isFile()) { const st = await fs.promises.stat(abs); files.push({ rel: r, abs, exec: (st.mode & 0o111) !== 0, size: st.size }); }
    }
  }
  await walk(root, "");
  return { files, links, dirs };
}

/**
 * Scans a build into a manifest. `onChunk` sees every chunk (with its bytes) so the caller can store new ones.
 * `progress` reports bytes scanned out of the total.
 */
export async function scanBuild(root: string, meta: { platform: Platform; version: string; launch: string; title?: string },
  onChunk?: (info: ChunkInfo, data: Buffer, file: string) => Promise<number | void>,
  progress?: (done: number, total: number, file: string) => void): Promise<Manifest> {
  const { files, links, dirs } = await listBuild(root);
  const total = files.reduce((a, f) => a + f.size, 0); let done = 0;
  const manifest: Manifest = { format: 1, product: "scallywag-nights", platform: meta.platform, version: meta.version, title: meta.title, createdAt: new Date().toISOString(), launch: meta.launch, totalSize: total, files: [], links, dirs, chunks: {} };
  for (const f of files) {
    const res = await chunkFile(f.abs, async (info, data) => {
      let stored = manifest.chunks[info.hash]?.stored;
      if (stored === undefined) {
        const s = onChunk ? await onChunk(info, data, f.rel) : undefined;
        stored = typeof s === "number" ? s : info.size;
        manifest.chunks[info.hash] = { size: info.size, stored };
      }
      done += info.size; progress?.(done, total, f.rel);
    });
    manifest.files.push({ path: f.rel, size: res.size, hash: res.hash, exec: f.exec || undefined, chunks: res.chunks.map(c => c.hash) });
  }
  return manifest;
}

/** Files in `next` that are new or changed compared with `prev`, files removed, and the chunk hashes `next` needs that `prev` doesn't have. */
export function diffManifests(prev: Manifest | null, next: Manifest) {
  const before = new Map((prev?.files ?? []).map(f => [f.path, f]));
  const added: string[] = [], modified: string[] = [], unchanged: string[] = [];
  for (const f of next.files) {
    const p = before.get(f.path);
    if (!p) added.push(f.path); else if (p.hash !== f.hash) modified.push(f.path); else unchanged.push(f.path);
    before.delete(f.path);
  }
  const removed = [...before.keys()];
  const known = new Set(Object.keys(prev?.chunks ?? {}));
  const newChunks = Object.keys(next.chunks).filter(h => !known.has(h));
  const downloadBytes = newChunks.reduce((a, h) => a + next.chunks[h].stored, 0);
  const fullDownloadBytes = Object.values(next.chunks).reduce((a, c) => a + c.stored, 0);
  return { added, modified, removed, unchanged, newChunks, downloadBytes, fullDownloadBytes };
}

/** Compares dotted versions numerically ("0.10.0" > "0.9.3"); a suffix after "-" sorts before the plain version. */
export function compareVersions(a: string, b: string): number {
  const [ma, sa] = a.split("-", 2), [mb, sb] = b.split("-", 2);
  const pa = ma.split(".").map(n => parseInt(n, 10) || 0), pb = mb.split(".").map(n => parseInt(n, 10) || 0);
  for (let i = 0; i < Math.max(pa.length, pb.length); i++) { const d = (pa[i] ?? 0) - (pb[i] ?? 0); if (d) return Math.sign(d); }
  if (sa && !sb) return -1; if (!sa && sb) return 1; if (sa && sb) return sa < sb ? -1 : sa > sb ? 1 : 0;
  return 0;
}
