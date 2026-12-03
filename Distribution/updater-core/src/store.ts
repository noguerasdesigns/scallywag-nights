// Object storage: a local folder (release staging on ND Mobile, and tests) or an S3-compatible bucket (Cloudflare R2).
import * as fs from "fs";
import * as path from "path";
import { S3Client } from "./s3";

export interface Store {
  readonly name: string;
  put(key: string, data: Buffer, contentType?: string): Promise<void>;
  get(key: string): Promise<Buffer | null>;
  has(key: string): Promise<boolean>;
  list(prefix: string): Promise<{ key: string; size: number }[]>;
  delete(key: string): Promise<void>;
}

export class LocalStore implements Store {
  constructor(readonly root: string) {}
  get name() { return this.root; }
  private p(key: string) {
    const full = path.resolve(this.root, ...key.split("/"));
    if (!full.startsWith(path.resolve(this.root))) throw new Error("bad key " + key);
    return full;
  }
  async put(key: string, data: Buffer) {
    const f = this.p(key); await fs.promises.mkdir(path.dirname(f), { recursive: true });
    const tmp = f + ".tmp-" + process.pid; await fs.promises.writeFile(tmp, data); await fs.promises.rename(tmp, f);
  }
  async get(key: string) { try { return await fs.promises.readFile(this.p(key)); } catch (e: any) { if (e.code === "ENOENT") return null; throw e; } }
  async has(key: string) { try { await fs.promises.access(this.p(key)); return true; } catch { return false; } }
  async delete(key: string) { await fs.promises.rm(this.p(key), { force: true }); }
  async list(prefix: string) {
    const out: { key: string; size: number }[] = [];
    const walk = async (dir: string, rel: string) => {
      let entries: fs.Dirent[]; try { entries = await fs.promises.readdir(dir, { withFileTypes: true }); } catch { return; }
      for (const e of entries) {
        const r = rel ? rel + "/" + e.name : e.name;
        if (e.isDirectory()) await walk(path.join(dir, e.name), r);
        else if (r.startsWith(prefix) && !e.name.includes(".tmp-")) out.push({ key: r, size: (await fs.promises.stat(path.join(dir, e.name))).size });
      }
    };
    await walk(this.root, ""); return out.sort((a, b) => a.key < b.key ? -1 : 1);
  }
}

export class S3Store implements Store {
  constructor(readonly client: S3Client) {}
  get name() { return `r2://${this.client.cfg.bucket}`; }
  put(key: string, data: Buffer, contentType?: string) {
    // signed JSON pointers must never be served stale from a cache; chunks are immutable
    const cache = key.endsWith(".json") ? "no-store" : "public, max-age=31536000, immutable";
    return this.client.put(key, data, contentType ?? (key.endsWith(".json") ? "application/json" : "application/octet-stream"), cache);
  }
  get(key: string) { return this.client.get(key); }
  has(key: string) { return this.client.head(key); }
  list(prefix: string) { return this.client.list(prefix); }
  delete(key: string) { return this.client.delete(key); }
}
