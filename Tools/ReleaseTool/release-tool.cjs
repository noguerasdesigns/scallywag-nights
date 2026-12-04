var __create = Object.create;
var __defProp = Object.defineProperty;
var __getOwnPropDesc = Object.getOwnPropertyDescriptor;
var __getOwnPropNames = Object.getOwnPropertyNames;
var __getProtoOf = Object.getPrototypeOf;
var __hasOwnProp = Object.prototype.hasOwnProperty;
var __esm = (fn, res) => function __init() {
  return fn && (res = (0, fn[__getOwnPropNames(fn)[0]])(fn = 0)), res;
};
var __export = (target, all) => {
  for (var name in all)
    __defProp(target, name, { get: all[name], enumerable: true });
};
var __copyProps = (to, from, except, desc) => {
  if (from && typeof from === "object" || typeof from === "function") {
    for (let key of __getOwnPropNames(from))
      if (!__hasOwnProp.call(to, key) && key !== except)
        __defProp(to, key, { get: () => from[key], enumerable: !(desc = __getOwnPropDesc(from, key)) || desc.enumerable });
  }
  return to;
};
var __toESM = (mod, isNodeMode, target) => (target = mod != null ? __create(__getProtoOf(mod)) : {}, __copyProps(
  // If the importer is in node compatibility mode or this is not an ESM
  // file that has been converted to a CommonJS file using a Babel-
  // compatible transform (i.e. "__esModule" has not been set), then set
  // "default" to the CommonJS "module.exports" for node compatibility.
  isNodeMode || !mod || !mod.__esModule ? __defProp(target, "default", { value: mod, enumerable: true }) : target,
  mod
));

// ../updater-core/src/signing.ts
function canonicalJson(value) {
  return JSON.stringify(sortKeys(value));
}
function sortKeys(v) {
  if (Array.isArray(v)) return v.map(sortKeys);
  if (v && typeof v === "object") {
    const out2 = {};
    for (const k of Object.keys(v).sort()) {
      const x = v[k];
      if (x !== void 0) out2[k] = sortKeys(x);
    }
    return out2;
  }
  return v;
}
function generateKeyPair() {
  const { publicKey, privateKey } = crypto.generateKeyPairSync("ed25519");
  const publicKeyPem = publicKey.export({ type: "spki", format: "pem" }).toString();
  const privateKeyPem = privateKey.export({ type: "pkcs8", format: "pem" }).toString();
  return { publicKeyPem, privateKeyPem, keyId: keyIdOf(publicKeyPem) };
}
function keyIdOf(publicKeyPem) {
  const der = crypto.createPublicKey(publicKeyPem).export({ type: "spki", format: "der" });
  return crypto.createHash("sha256").update(der).digest("hex").slice(0, 16);
}
function sign2(payload, privateKeyPem, publicKeyPem) {
  const data = Buffer.from(canonicalJson(payload), "utf8");
  const signature = crypto.sign(null, data, crypto.createPrivateKey(privateKeyPem)).toString("base64");
  return { payload, signature, keyId: keyIdOf(publicKeyPem) };
}
function verify2(doc, trustedPublicKeysPem) {
  if (!doc || typeof doc !== "object" || !doc.payload || typeof doc.signature !== "string") throw new SignatureError("not a signed document");
  const data = Buffer.from(canonicalJson(doc.payload), "utf8");
  const sig = Buffer.from(doc.signature, "base64");
  for (const pem of trustedPublicKeysPem) {
    try {
      if (crypto.verify(null, data, crypto.createPublicKey(pem), sig)) return doc.payload;
    } catch {
    }
  }
  throw new SignatureError("signature does not match any trusted release key");
}
var crypto, SignatureError;
var init_signing = __esm({
  "../updater-core/src/signing.ts"() {
    "use strict";
    crypto = __toESM(require("crypto"));
    SignatureError = class extends Error {
    };
  }
});

// ../updater-core/src/chunker.ts
function cutPoint(buf, start, available) {
  const n = Math.min(available, MAX_CHUNK);
  if (n <= MIN_CHUNK) return n;
  const normal = Math.min(n, AVG_CHUNK);
  let h = 0, i = MIN_CHUNK;
  for (; i < normal; i++) {
    h = (h << 1) + GEAR[buf[start + i]] >>> 0;
    if ((h & MASK_S) === 0) return i + 1;
  }
  for (; i < n; i++) {
    h = (h << 1) + GEAR[buf[start + i]] >>> 0;
    if ((h & MASK_L) === 0) return i + 1;
  }
  return n;
}
async function chunkFile(path6, onChunk) {
  const BUF = 32 * 1024 * 1024;
  const buf = Buffer.allocUnsafe(BUF + MAX_CHUNK);
  const fh = await fs.promises.open(path6, "r");
  const whole = crypto2.createHash("sha256");
  const chunks = [];
  let start = 0, filled = 0, eof = false, offset = 0;
  try {
    for (; ; ) {
      if (!eof && filled - start < MAX_CHUNK) {
        if (start > 0) {
          buf.copyWithin(0, start, filled);
          filled -= start;
          start = 0;
        }
        while (!eof && filled < buf.length) {
          const { bytesRead } = await fh.read(buf, filled, buf.length - filled, null);
          if (bytesRead === 0) eof = true;
          else filled += bytesRead;
        }
      }
      if (start >= filled) break;
      const len = cutPoint(buf, start, filled - start);
      const data = buf.subarray(start, start + len);
      whole.update(data);
      const info = { offset, size: len, hash: crypto2.createHash("sha256").update(data).digest("hex") };
      chunks.push(info);
      if (onChunk) await onChunk(info, data);
      start += len;
      offset += len;
    }
  } finally {
    await fh.close();
  }
  return { chunks, hash: whole.digest("hex"), size: offset };
}
async function sha256File(path6) {
  const h = crypto2.createHash("sha256");
  await new Promise((res, rej) => fs.createReadStream(path6, { highWaterMark: 4 * 1024 * 1024 }).on("data", (d) => h.update(d)).on("end", () => res()).on("error", rej));
  return h.digest("hex");
}
var crypto2, fs, MIN_CHUNK, AVG_CHUNK, MAX_CHUNK, GEAR, maskOf, MASK_S, MASK_L;
var init_chunker = __esm({
  "../updater-core/src/chunker.ts"() {
    "use strict";
    crypto2 = __toESM(require("crypto"));
    fs = __toESM(require("fs"));
    MIN_CHUNK = 512 * 1024;
    AVG_CHUNK = 2 * 1024 * 1024;
    MAX_CHUNK = 8 * 1024 * 1024;
    GEAR = (() => {
      const g = new Uint32Array(256);
      for (let i = 0; i < 256; i++) g[i] = crypto2.createHash("sha256").update("scallywag-gear-" + i).digest().readUInt32LE(0);
      return g;
    })();
    maskOf = (bits) => (1 << bits >>> 0) - 1 << 32 - bits >>> 0;
    MASK_S = maskOf(23);
    MASK_L = maskOf(19);
  }
});

// ../updater-core/src/manifest.ts
async function listBuild(root) {
  const files = [];
  const links = [];
  const dirs = [];
  async function walk(dir, rel) {
    const entries = (await fs2.promises.readdir(dir, { withFileTypes: true })).filter((e) => !SKIP(e.name)).sort((a, b) => a.name < b.name ? -1 : a.name > b.name ? 1 : 0);
    if (entries.length === 0 && rel) dirs.push(rel);
    for (const e of entries) {
      const abs = path.join(dir, e.name), r = rel ? rel + "/" + e.name : e.name;
      if (e.isSymbolicLink()) links.push({ path: r, target: await fs2.promises.readlink(abs) });
      else if (e.isDirectory()) await walk(abs, r);
      else if (e.isFile()) {
        const st = await fs2.promises.stat(abs);
        files.push({ rel: r, abs, exec: (st.mode & 73) !== 0, size: st.size });
      }
    }
  }
  await walk(root, "");
  return { files, links, dirs };
}
async function scanBuild(root, meta, onChunk, progress) {
  const { files, links, dirs } = await listBuild(root);
  const total = files.reduce((a, f) => a + f.size, 0);
  let done = 0;
  const manifest = { format: 1, product: "scallywag-nights", platform: meta.platform, version: meta.version, title: meta.title, createdAt: (/* @__PURE__ */ new Date()).toISOString(), launch: meta.launch, totalSize: total, files: [], links, dirs, chunks: {} };
  for (const f of files) {
    const res = await chunkFile(f.abs, async (info, data) => {
      let stored = manifest.chunks[info.hash]?.stored;
      if (stored === void 0) {
        const s = onChunk ? await onChunk(info, data, f.rel) : void 0;
        stored = typeof s === "number" ? s : info.size;
        manifest.chunks[info.hash] = { size: info.size, stored };
      }
      done += info.size;
      progress?.(done, total, f.rel);
    });
    manifest.files.push({ path: f.rel, size: res.size, hash: res.hash, exec: f.exec || void 0, chunks: res.chunks.map((c) => c.hash) });
  }
  return manifest;
}
function diffManifests(prev, next) {
  const before = new Map((prev?.files ?? []).map((f) => [f.path, f]));
  const added = [], modified = [], unchanged = [];
  for (const f of next.files) {
    const p = before.get(f.path);
    if (!p) added.push(f.path);
    else if (p.hash !== f.hash) modified.push(f.path);
    else unchanged.push(f.path);
    before.delete(f.path);
  }
  const removed = [...before.keys()];
  const known = new Set(Object.keys(prev?.chunks ?? {}));
  const newChunks = Object.keys(next.chunks).filter((h) => !known.has(h));
  const downloadBytes = newChunks.reduce((a, h) => a + next.chunks[h].stored, 0);
  const fullDownloadBytes = Object.values(next.chunks).reduce((a, c) => a + c.stored, 0);
  return { added, modified, removed, unchanged, newChunks, downloadBytes, fullDownloadBytes };
}
function compareVersions(a, b) {
  const [ma, sa] = a.split("-", 2), [mb, sb] = b.split("-", 2);
  const pa = ma.split(".").map((n) => parseInt(n, 10) || 0), pb = mb.split(".").map((n) => parseInt(n, 10) || 0);
  for (let i = 0; i < Math.max(pa.length, pb.length); i++) {
    const d = (pa[i] ?? 0) - (pb[i] ?? 0);
    if (d) return Math.sign(d);
  }
  if (sa && !sb) return -1;
  if (!sa && sb) return 1;
  if (sa && sb) return sa < sb ? -1 : sa > sb ? 1 : 0;
  return 0;
}
var fs2, path, PLATFORMS, chunkKey, manifestKey, channelKey, channelArchiveKey, historyKey, SKIP;
var init_manifest = __esm({
  "../updater-core/src/manifest.ts"() {
    "use strict";
    fs2 = __toESM(require("fs"));
    path = __toESM(require("path"));
    init_chunker();
    PLATFORMS = ["mac", "windows"];
    chunkKey = (hash) => `chunks/${hash.slice(0, 2)}/${hash}.gz`;
    manifestKey = (platform, version) => `releases/${platform}/${version}/manifest.json`;
    channelKey = (platform) => `channels/${platform}/latest.json`;
    channelArchiveKey = (platform, version) => `channels/${platform}/archive/${version}.json`;
    historyKey = "releases/history.json";
    SKIP = (name) => name === ".DS_Store" || name.startsWith("._") || name === "Thumbs.db";
  }
});

// ../updater-core/src/s3.ts
function r2Config(accountId, bucket, accessKeyId, secretAccessKey) {
  return { endpoint: `https://${accountId}.r2.cloudflarestorage.com`, region: "auto", bucket, accessKeyId, secretAccessKey };
}
function stamp(now) {
  const iso = now.toISOString().replace(/[:-]|\.\d{3}/g, "");
  return { amz: iso, day: iso.slice(0, 8) };
}
function signingKey(secret, day, region) {
  return hmac(hmac(hmac(hmac("AWS4" + secret, day), region), "s3"), "aws4_request");
}
var crypto3, enc, encPath, sha256hex, hmac, S3Client, unxml;
var init_s3 = __esm({
  "../updater-core/src/s3.ts"() {
    "use strict";
    crypto3 = __toESM(require("crypto"));
    enc = (s) => encodeURIComponent(s).replace(/[!'()*]/g, (c) => "%" + c.charCodeAt(0).toString(16).toUpperCase());
    encPath = (key) => key.split("/").map(enc).join("/");
    sha256hex = (d) => crypto3.createHash("sha256").update(d).digest("hex");
    hmac = (k, d) => crypto3.createHmac("sha256", k).update(d).digest();
    S3Client = class {
      constructor(cfg) {
        this.cfg = cfg;
      }
      url(key, query = {}) {
        const u = new URL(this.cfg.endpoint);
        const canonicalUri = `/${enc(this.cfg.bucket)}${key ? "/" + encPath(key) : ""}`;
        const qs = Object.keys(query).sort().map((k) => `${enc(k)}=${enc(query[k])}`).join("&");
        return { host: u.host, canonicalUri, qs, href: `${u.origin}${canonicalUri}${qs ? "?" + qs : ""}` };
      }
      /** A presigned URL anyone can use until it expires (GET for downloads). */
      presign(method, key, expiresSeconds, now = /* @__PURE__ */ new Date()) {
        const { amz, day } = stamp(now);
        const scope = `${day}/${this.cfg.region}/s3/aws4_request`;
        const query = {
          "X-Amz-Algorithm": "AWS4-HMAC-SHA256",
          "X-Amz-Credential": `${this.cfg.accessKeyId}/${scope}`,
          "X-Amz-Date": amz,
          "X-Amz-Expires": String(Math.max(1, Math.min(604800, Math.floor(expiresSeconds)))),
          "X-Amz-SignedHeaders": "host"
        };
        const u = this.url(key, query);
        const canonical = [method, u.canonicalUri, u.qs, `host:${u.host}
`, "host", "UNSIGNED-PAYLOAD"].join("\n");
        const toSign = ["AWS4-HMAC-SHA256", amz, scope, sha256hex(canonical)].join("\n");
        const sig = crypto3.createHmac("sha256", signingKey(this.cfg.secretAccessKey, day, this.cfg.region)).update(toSign).digest("hex");
        return `${u.href}&X-Amz-Signature=${sig}`;
      }
      async send(method, key, query = {}, body, extra = {}) {
        const { amz, day } = stamp(/* @__PURE__ */ new Date());
        const scope = `${day}/${this.cfg.region}/s3/aws4_request`;
        const u = this.url(key, query);
        const payloadHash = body ? sha256hex(body) : sha256hex("");
        const headers = { host: u.host, "x-amz-content-sha256": payloadHash, "x-amz-date": amz };
        for (const [k, v] of Object.entries(extra)) headers[k.toLowerCase()] = v;
        const names = Object.keys(headers).sort();
        const canonical = [method, u.canonicalUri, u.qs, names.map((n) => `${n}:${headers[n].trim()}
`).join(""), names.join(";"), payloadHash].join("\n");
        const toSign = ["AWS4-HMAC-SHA256", amz, scope, sha256hex(canonical)].join("\n");
        const sig = crypto3.createHmac("sha256", signingKey(this.cfg.secretAccessKey, day, this.cfg.region)).update(toSign).digest("hex");
        const auth = `AWS4-HMAC-SHA256 Credential=${this.cfg.accessKeyId}/${scope}, SignedHeaders=${names.join(";")}, Signature=${sig}`;
        const h = { ...headers, authorization: auth };
        delete h.host;
        for (let attempt = 0; ; attempt++) {
          try {
            const res = await fetch(u.href, { method, headers: h, body: body ? new Uint8Array(body) : void 0 });
            if (res.status >= 500 && attempt < 4) {
              await new Promise((r) => setTimeout(r, 400 * 2 ** attempt));
              continue;
            }
            return res;
          } catch (e) {
            if (attempt >= 4) throw e;
            await new Promise((r) => setTimeout(r, 400 * 2 ** attempt));
          }
        }
      }
      async put(key, body, contentType = "application/octet-stream", cacheControl) {
        const extra = { "content-type": contentType };
        if (cacheControl) extra["cache-control"] = cacheControl;
        const res = await this.send("PUT", key, {}, body, extra);
        if (!res.ok) throw new Error(`R2 PUT ${key}: ${res.status} ${await res.text()}`);
      }
      async get(key) {
        const res = await this.send("GET", key);
        if (res.status === 404) return null;
        if (!res.ok) throw new Error(`R2 GET ${key}: ${res.status} ${await res.text()}`);
        return Buffer.from(await res.arrayBuffer());
      }
      async head(key) {
        const res = await this.send("HEAD", key);
        if (res.status === 404) return false;
        if (!res.ok) throw new Error(`R2 HEAD ${key}: ${res.status}`);
        return true;
      }
      async delete(key) {
        const res = await this.send("DELETE", key);
        if (!res.ok && res.status !== 404) throw new Error(`R2 DELETE ${key}: ${res.status} ${await res.text()}`);
      }
      /** Every key under a prefix, with its size. */
      async list(prefix) {
        const out2 = [];
        let token;
        do {
          const q = { "list-type": "2", prefix, "max-keys": "1000" };
          if (token) q["continuation-token"] = token;
          const res = await this.send("GET", "", q);
          if (!res.ok) throw new Error(`R2 LIST ${prefix}: ${res.status} ${await res.text()}`);
          const xml = await res.text();
          for (const m of xml.matchAll(/<Contents>([\s\S]*?)<\/Contents>/g)) {
            const key = /<Key>([\s\S]*?)<\/Key>/.exec(m[1])?.[1];
            const size = /<Size>(\d+)<\/Size>/.exec(m[1])?.[1];
            if (key) out2.push({ key: unxml(key), size: Number(size ?? 0) });
          }
          token = /<IsTruncated>true<\/IsTruncated>/.test(xml) ? unxml(/<NextContinuationToken>([\s\S]*?)<\/NextContinuationToken>/.exec(xml)?.[1] ?? "") : void 0;
        } while (token);
        return out2;
      }
    };
    unxml = (s) => s.replace(/&lt;/g, "<").replace(/&gt;/g, ">").replace(/&quot;/g, '"').replace(/&apos;/g, "'").replace(/&amp;/g, "&");
  }
});

// ../updater-core/src/store.ts
var fs3, path2, LocalStore, S3Store;
var init_store = __esm({
  "../updater-core/src/store.ts"() {
    "use strict";
    fs3 = __toESM(require("fs"));
    path2 = __toESM(require("path"));
    LocalStore = class {
      constructor(root) {
        this.root = root;
      }
      get name() {
        return this.root;
      }
      p(key) {
        const full = path2.resolve(this.root, ...key.split("/"));
        if (!full.startsWith(path2.resolve(this.root))) throw new Error("bad key " + key);
        return full;
      }
      async put(key, data) {
        const f = this.p(key);
        await fs3.promises.mkdir(path2.dirname(f), { recursive: true });
        const tmp = f + ".tmp-" + process.pid;
        await fs3.promises.writeFile(tmp, data);
        await fs3.promises.rename(tmp, f);
      }
      async get(key) {
        try {
          return await fs3.promises.readFile(this.p(key));
        } catch (e) {
          if (e.code === "ENOENT") return null;
          throw e;
        }
      }
      async has(key) {
        try {
          await fs3.promises.access(this.p(key));
          return true;
        } catch {
          return false;
        }
      }
      async delete(key) {
        await fs3.promises.rm(this.p(key), { force: true });
      }
      async list(prefix) {
        const out2 = [];
        const walk = async (dir, rel) => {
          let entries;
          try {
            entries = await fs3.promises.readdir(dir, { withFileTypes: true });
          } catch {
            return;
          }
          for (const e of entries) {
            const r = rel ? rel + "/" + e.name : e.name;
            if (e.isDirectory()) await walk(path2.join(dir, e.name), r);
            else if (r.startsWith(prefix) && !e.name.includes(".tmp-")) out2.push({ key: r, size: (await fs3.promises.stat(path2.join(dir, e.name))).size });
          }
        };
        await walk(this.root, "");
        return out2.sort((a, b) => a.key < b.key ? -1 : 1);
      }
    };
    S3Store = class {
      constructor(client) {
        this.client = client;
      }
      get name() {
        return `r2://${this.client.cfg.bucket}`;
      }
      put(key, data, contentType) {
        const cache = key.endsWith(".json") ? "no-store" : "public, max-age=31536000, immutable";
        return this.client.put(key, data, contentType ?? (key.endsWith(".json") ? "application/json" : "application/octet-stream"), cache);
      }
      get(key) {
        return this.client.get(key);
      }
      has(key) {
        return this.client.head(key);
      }
      list(prefix) {
        return this.client.list(prefix);
      }
      delete(key) {
        return this.client.delete(key);
      }
    };
  }
});

// ../updater-core/src/github.ts
function tagAsset(key) {
  let m;
  if (m = /^channels\/(mac|windows)\/latest\.json$/.exec(key)) return { tag: CHANNELS_TAG, asset: `latest-${m[1]}.json` };
  if (m = /^channels\/(mac|windows)\/archive\/([^/]+)\.json$/.exec(key)) return { tag: CHANNELS_TAG, asset: `archive-${m[1]}-${m[2]}.json` };
  if (key === "releases/history.json") return { tag: CHANNELS_TAG, asset: "history.json" };
  if (key === "news.json") return { tag: CHANNELS_TAG, asset: "news.json" };
  if (m = /^releases\/(mac|windows)\/([^/]+)\/manifest\.json$/.exec(key)) return { tag: gameTag(m[2]), asset: `manifest-${m[1]}.json` };
  if (m = /^packs\/([^/]+)\/([^/]+)$/.exec(key)) return { tag: m[1], asset: m[2] };
  if (m = /^launcher\/(mac|windows)\/latest\.json$/.exec(key)) return { tag: CHANNELS_TAG, asset: `launcher-${m[1]}.json` };
  if (m = /^launcher\/(mac|windows)\/(\d[^/]*)\/([^/]+)$/.exec(key)) return { tag: `launcher-v${m[2]}`, asset: m[3] };
  throw new Error("no GitHub location for key " + key);
}
async function gh(r, token, path6, init = {}) {
  const url = path6.startsWith("http") ? path6 : api(r) + path6;
  for (let attempt = 0; ; attempt++) {
    let res;
    try {
      res = await fetch(url, { ...init, headers: { accept: "application/vnd.github+json", authorization: `Bearer ${token}`, "x-github-api-version": "2022-11-28", "user-agent": "scallywag-nights-release", ...init.headers } });
    } catch (e) {
      if (attempt >= 4) throw e;
      await new Promise((z) => setTimeout(z, 600 * 2 ** attempt));
      continue;
    }
    if ((res.status >= 500 || res.status === 429) && attempt < 4) {
      await new Promise((z) => setTimeout(z, 800 * 2 ** attempt));
      continue;
    }
    return res;
  }
}
var fs4, api, uploads, CHANNELS_TAG, gameTag, packKey, keyOf, isApi, GitHubStore, GitHubSource;
var init_github = __esm({
  "../updater-core/src/github.ts"() {
    "use strict";
    fs4 = __toESM(require("fs"));
    api = (r) => (r.apiBase ?? "https://api.github.com").replace(/\/$/, "");
    uploads = (r) => (r.uploadBase ?? "https://uploads.github.com").replace(/\/$/, "");
    CHANNELS_TAG = "channels";
    gameTag = (version) => `game-${version}`;
    packKey = (tag, name) => `packs/${tag}/${name}`;
    keyOf = (tag, asset) => {
      let m;
      if (tag === CHANNELS_TAG) {
        if (m = /^latest-(mac|windows)\.json$/.exec(asset)) return `channels/${m[1]}/latest.json`;
        if (m = /^archive-(mac|windows)-(.+)\.json$/.exec(asset)) return `channels/${m[1]}/archive/${m[2]}.json`;
        if (asset === "history.json") return "releases/history.json";
        if (asset === "news.json") return "news.json";
        if (m = /^launcher-(mac|windows)\.json$/.exec(asset)) return `launcher/${m[1]}/latest.json`;
        return null;
      }
      if (tag.startsWith("game-")) {
        if (m = /^manifest-(mac|windows)\.json$/.exec(asset)) return `releases/${m[1]}/${tag.slice(5)}/manifest.json`;
        return packKey(tag, asset);
      }
      return null;
    };
    isApi = (u) => {
      try {
        const h = new URL(u ?? "").host;
        return h === "api.github.com" || h.startsWith("localhost") || h.startsWith("127.0.0.1");
      } catch {
        return false;
      }
    };
    GitHubStore = class {
      constructor(repo, token) {
        this.repo = repo;
        this.token = token;
      }
      cache = /* @__PURE__ */ new Map();
      get name() {
        return `github:${this.repo.owner}/${this.repo.repo}`;
      }
      async release(tag, create) {
        if (this.cache.has(tag) && (this.cache.get(tag) || !create)) return this.cache.get(tag);
        let res = await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases/tags/${encodeURIComponent(tag)}`);
        let rel = null;
        if (res.ok) rel = await res.json();
        else if (res.status !== 404) throw new Error(`GitHub release ${tag}: ${res.status} ${await res.text()}`);
        if (!rel && create) {
          const title = tag === CHANNELS_TAG ? "Release channels (managed by the Release Manager)" : tag.startsWith("game-") ? `Game ${tag.slice(5)}` : tag;
          res = await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases`, {
            method: "POST",
            headers: { "content-type": "application/json" },
            body: JSON.stringify({ tag_name: tag, name: title, prerelease: true, body: tag === CHANNELS_TAG ? "Signed pointers the Scallywag Nights Launcher reads. Do not edit by hand." : "" })
          });
          if (!res.ok) throw new Error(`GitHub create release ${tag}: ${res.status} ${await res.text()}`);
          rel = await res.json();
        }
        this.cache.set(tag, rel);
        return rel;
      }
      async refreshAssets(rel) {
        const res = await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases/${rel.id}/assets?per_page=100`);
        if (!res.ok) throw new Error(`GitHub assets: ${res.status}`);
        let all = await res.json();
        let link = res.headers.get("link");
        while (link && /<([^>]+)>;\s*rel="next"/.test(link)) {
          const next = /<([^>]+)>;\s*rel="next"/.exec(link)[1];
          const r2 = await gh(this.repo, this.token, next);
          all = all.concat(await r2.json());
          link = r2.headers.get("link");
        }
        rel.assets = all;
        return all;
      }
      /** Uploads a file (streamed, so 1.5 GB packs do not sit in memory), replacing any asset with the same name. */
      async putFile(key, file, contentType = "application/octet-stream") {
        const { tag, asset } = tagAsset(key);
        const rel = await this.release(tag, true);
        const old = (await this.refreshAssets(rel)).find((a) => a.name === asset);
        if (old) await this.deleteAsset(old.id);
        const size = fs4.statSync(file).size;
        for (let attempt = 0; ; attempt++) {
          const res = await fetch(`${uploads(this.repo)}/repos/${this.repo.owner}/${this.repo.repo}/releases/${rel.id}/assets?name=${encodeURIComponent(asset)}`, {
            method: "POST",
            headers: { authorization: `Bearer ${this.token}`, "content-type": contentType, "content-length": String(size), accept: "application/vnd.github+json", "user-agent": "scallywag-nights-release" },
            body: fs4.createReadStream(file),
            duplex: "half"
          }).catch((e) => ({ ok: false, status: 0, text: async () => String(e) }));
          if (res.ok) {
            rel.assets.push(await res.json());
            return;
          }
          if (attempt >= 3) throw new Error(`GitHub upload ${asset}: ${res.status} ${await res.text()}`);
          const stale = (await this.refreshAssets(rel)).find((a) => a.name === asset);
          if (stale) await this.deleteAsset(stale.id);
          await new Promise((z) => setTimeout(z, 2e3 * 2 ** attempt));
        }
      }
      async put(key, data, contentType) {
        const tmp = `${require("os").tmpdir()}/sn-gh-${process.pid}-${Date.now()}`;
        fs4.writeFileSync(tmp, data);
        try {
          await this.putFile(key, tmp, contentType ?? (key.endsWith(".json") ? "application/json" : "application/octet-stream"));
        } finally {
          fs4.rmSync(tmp, { force: true });
        }
      }
      async deleteAsset(id) {
        const res = await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases/assets/${id}`, { method: "DELETE" });
        if (!res.ok && res.status !== 404) throw new Error(`GitHub delete asset: ${res.status}`);
      }
      async get(key) {
        const { tag, asset } = tagAsset(key);
        const rel = await this.release(tag, false);
        if (!rel) return null;
        const a = (await this.refreshAssets(rel)).find((x) => x.name === asset);
        if (!a) return null;
        const res = await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases/assets/${a.id}`, { headers: { accept: "application/octet-stream" } });
        if (!res.ok) throw new Error(`GitHub download ${asset}: ${res.status}`);
        return Buffer.from(await res.arrayBuffer());
      }
      async has(key) {
        const { tag, asset } = tagAsset(key);
        const rel = await this.release(tag, false);
        if (!rel) return false;
        return (await this.refreshAssets(rel)).some((a) => a.name === asset);
      }
      async delete(key) {
        const { tag, asset } = tagAsset(key);
        const rel = await this.release(tag, false);
        if (!rel) return;
        const a = (await this.refreshAssets(rel)).find((x) => x.name === asset);
        if (a) await this.deleteAsset(a.id);
      }
      async deleteRelease(tag) {
        const rel = await this.release(tag, false);
        if (!rel) return;
        await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases/${rel.id}`, { method: "DELETE" });
        await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/git/refs/tags/${encodeURIComponent(tag)}`, { method: "DELETE" });
        this.cache.delete(tag);
      }
      /** Keys of every asset in every release whose key starts with `prefix`. */
      async list(prefix) {
        const out2 = [];
        for (let page = 1; page < 50; page++) {
          const res = await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases?per_page=100&page=${page}`);
          if (!res.ok) throw new Error(`GitHub releases: ${res.status}`);
          const rels = await res.json();
          if (!rels.length) break;
          for (const rel of rels) {
            const assets = rel.assets.length >= 100 ? await this.refreshAssets(rel) : rel.assets;
            for (const a of assets) {
              const k = keyOf(rel.tag_name, a.name);
              if (k && k.startsWith(prefix)) out2.push({ key: k, size: a.size });
            }
          }
          if (rels.length < 100) break;
        }
        return out2;
      }
      /** Every release tag in the repo (for pruning). */
      async tags() {
        const res = await gh(this.repo, this.token, `/repos/${this.repo.owner}/${this.repo.repo}/releases?per_page=100`);
        return res.ok ? (await res.json()).map((r) => r.tag_name) : [];
      }
    };
    GitHubSource = class {
      // GitHub's signed asset URLs last about five minutes
      constructor(repo, token) {
        this.repo = repo;
        this.token = token;
      }
      releases = /* @__PURE__ */ new Map();
      urlTtlMs = 4 * 60 * 1e3;
      async assets(tag) {
        const c = this.releases.get(tag);
        if (c && (tag !== CHANNELS_TAG || Date.now() - c.at < 5e3)) return c.assets;
        const t = await this.token();
        const res = await gh(this.repo, t, `/repos/${this.repo.owner}/${this.repo.repo}/releases/tags/${encodeURIComponent(tag)}`);
        if (res.status === 401) throw Object.assign(new Error("Your GitHub sign-in has expired. Please sign in again."), { status: 401 });
        if (res.status === 404 || res.status === 403) throw Object.assign(new Error(res.status === 404 ? `Release ${tag} not found (or this account has no access to the playtest)` : "This GitHub account does not have playtest access."), { status: 403 });
        if (!res.ok) throw new Error(`GitHub: ${res.status}`);
        const rel = await res.json();
        let assets = rel.assets;
        if (assets.length >= 30) {
          assets = [];
          for (let page = 1; page < 40; page++) {
            const r = await gh(this.repo, t, `/repos/${this.repo.owner}/${this.repo.repo}/releases/${rel.id}/assets?per_page=100&page=${page}`);
            const batch = await r.json();
            assets = assets.concat(batch);
            if (batch.length < 100) break;
          }
        }
        this.releases.set(tag, { at: Date.now(), assets });
        return assets;
      }
      async resolve(keys) {
        const out2 = {};
        const t = await this.token();
        for (const key of [...new Set(keys)]) {
          const { tag, asset } = tagAsset(key);
          for (let attempt = 0; attempt < 2 && !out2[key]; attempt++) {
            if (attempt > 0) this.releases.delete(tag);
            const a = (await this.assets(tag)).find((x) => x.name === asset);
            if (!a) continue;
            let res = await gh(this.repo, t, a.url || `/repos/${this.repo.owner}/${this.repo.repo}/releases/assets/${a.id}`, { headers: { accept: "application/octet-stream" }, redirect: "manual" });
            for (let hop = 0; hop < 3 && [301, 307, 308].includes(res.status) && isApi(res.headers.get("location")); hop++)
              res = await gh(this.repo, t, res.headers.get("location"), { headers: { accept: "application/octet-stream" }, redirect: "manual" });
            const loc = res.headers.get("location");
            if (loc) out2[key] = loc;
            else if (res.status === 401 || res.status === 403) throw Object.assign(new Error("This GitHub account does not have playtest access."), { status: 403 });
            else if (res.status !== 404) throw new Error(`GitHub asset ${asset}: ${res.status}`);
          }
        }
        return out2;
      }
    };
  }
});

// ../updater-core/src/publish.ts
async function readSigned(store, key, trusted) {
  const raw = await store.get(key);
  if (!raw) return null;
  return { payload: verify2(JSON.parse(raw.toString("utf8")), trusted), raw };
}
async function knownChunks(store, trusted) {
  const set = /* @__PURE__ */ new Set();
  for (const m of await store.list("releases/")) {
    if (!m.key.endsWith("/manifest.json")) continue;
    const doc = await readSigned(store, m.key, trusted);
    if (!doc) continue;
    for (const h of Object.keys(doc.payload.chunks)) set.add(h);
  }
  return set;
}
async function prepareRelease(o) {
  const staged = [];
  let stagedBytes = 0;
  const manifest = await scanBuild(o.buildDir, { platform: o.platform, version: o.version, launch: o.launch, title: o.title }, async (info, data) => {
    const key = chunkKey(info.hash);
    const prevEntry = o.previous?.chunks[info.hash];
    if (o.existing.has(info.hash) && prevEntry) return prevEntry.stored;
    const existingStaged = await o.staging.get(key);
    if (existingStaged) return existingStaged.length;
    const z = gzip(Buffer.from(data));
    await o.staging.put(key, z);
    staged.push(info.hash);
    stagedBytes += z.length;
    return z.length;
  }, o.progress);
  if (!manifest.files.some((f) => f.path === o.launch || f.path.startsWith(o.launch + "/"))) throw new Error(`launch target "${o.launch}" is not in the build`);
  const signedManifest = json(sign2(manifest, o.keys.privateKeyPem, o.keys.publicKeyPem));
  await o.staging.put(manifestKey(o.platform, o.version), signedManifest);
  return { manifest, signedManifest, diff: diffManifests(o.previous, manifest), previous: o.previous, stagedChunks: staged, stagedBytes };
}
async function publishRelease(o) {
  const mKey = manifestKey(o.platform, o.version);
  let signedManifest = await o.staging.get(mKey);
  if (!signedManifest) throw new Error("release not prepared: " + mKey);
  const manifest = verify2(JSON.parse(signedManifest.toString("utf8")), o.trusted);
  let done = 0, bytes = 0, uploaded = 0;
  if (o.remote instanceof GitHubStore) {
    const r = await packAndUpload(o.remote, o.staging, manifest, o.platform, o.version, o.trusted, o.progress);
    manifest.locations = r.locations;
    bytes = r.bytes;
    uploaded = r.chunks;
    signedManifest = json(sign2(manifest, o.keys.privateKeyPem, o.keys.publicKeyPem));
  } else {
    const remoteChunks = new Set((await o.remote.list("chunks/")).map((e) => e.key));
    const todo = Object.keys(manifest.chunks).map(chunkKey).filter((k) => !remoteChunks.has(k));
    const queue = [...todo];
    const worker = async () => {
      for (let k = queue.shift(); k; k = queue.shift()) {
        const data = await o.staging.get(k);
        if (!data) throw new Error("staged chunk missing: " + k);
        await o.remote.put(k, data);
        bytes += data.length;
        done++;
        o.progress?.(done, todo.length, k);
      }
    };
    await Promise.all(Array.from({ length: 8 }, worker));
    uploaded = todo.length;
  }
  await o.remote.put(mKey, signedManifest);
  const history = (await readSigned(o.remote, historyKey, o.trusted))?.payload ?? { product: "scallywag-nights", updatedAt: "", releases: [] };
  const prevLive = history.releases.find((r) => r.platform === o.platform && r.status === "live");
  let prevManifest = null;
  if (prevLive) prevManifest = (await readSigned(o.remote, prevLive.manifestKey, o.trusted))?.payload ?? null;
  const d = diffManifests(prevManifest, manifest);
  for (const r of history.releases) if (r.platform === o.platform && (r.status === "live" || r.status === "previous")) r.status = r === prevLive ? "previous" : "archived";
  const now = (/* @__PURE__ */ new Date()).toISOString();
  const entry = {
    platform: o.platform,
    version: o.version,
    title: manifest.title,
    notes: o.notes,
    publishedAt: now,
    manifestKey: mKey,
    manifestSha256: sha(signedManifest),
    totalSize: manifest.totalSize,
    fullDownloadSize: d.fullDownloadBytes,
    updateSizeFromPrevious: prevManifest ? d.downloadBytes : void 0,
    previousVersion: prevLive?.version,
    status: "live"
  };
  history.releases = history.releases.filter((r) => !(r.platform === o.platform && r.version === o.version));
  history.releases.unshift(entry);
  history.updatedAt = now;
  await o.remote.put(historyKey, json(sign2(history, o.keys.privateKeyPem, o.keys.publicKeyPem)));
  const channel = channelFrom(entry);
  const signedChannel = json(sign2(channel, o.keys.privateKeyPem, o.keys.publicKeyPem));
  await o.remote.put(channelArchiveKey(o.platform, o.version), signedChannel);
  await o.remote.put(channelKey(o.platform), signedChannel);
  return { channel, uploadedChunks: uploaded, uploadedBytes: bytes };
}
async function rollbackRelease(o) {
  const history = (await readSigned(o.remote, historyKey, o.trusted))?.payload;
  if (!history) throw new Error("no release history");
  const live = history.releases.find((r) => r.platform === o.platform && r.status === "live");
  const target = o.toVersion ? history.releases.find((r) => r.platform === o.platform && r.version === o.toVersion && r.status !== "withdrawn") : history.releases.find((r) => r.platform === o.platform && r.status === "previous");
  if (!target) throw new Error("no release to roll back to");
  if (!await o.remote.has(target.manifestKey)) throw new Error(`release ${target.version} has been pruned from storage`);
  if (live) live.status = "withdrawn";
  target.status = "live";
  history.updatedAt = (/* @__PURE__ */ new Date()).toISOString();
  const older = history.releases.filter((r) => r.platform === o.platform && r !== target && r.status !== "withdrawn");
  for (const r of older) if (r.status === "previous" || r.status === "live") r.status = "archived";
  const fallback = older.find((r) => r.status === "archived");
  if (fallback) fallback.status = "previous";
  await o.remote.put(historyKey, json(sign2(history, o.keys.privateKeyPem, o.keys.publicKeyPem)));
  const channel = channelFrom(target);
  await o.remote.put(channelKey(o.platform), json(sign2(channel, o.keys.privateKeyPem, o.keys.publicKeyPem)));
  return channel;
}
async function pruneReleases(o) {
  const history = (await readSigned(o.remote, historyKey, o.trusted))?.payload;
  if (!history) return { deletedReleases: [], deletedChunks: 0, freedBytes: 0 };
  const keep = /* @__PURE__ */ new Set();
  const drop = [];
  for (const p of ["mac", "windows"]) {
    let archived = 0;
    for (const r of history.releases.filter((x) => x.platform === p)) {
      if (r.status === "live" || r.status === "previous" || r.status === "archived" && archived++ < (o.keepArchived ?? 0)) keep.add(r.manifestKey);
      else drop.push(r);
    }
  }
  const needed = /* @__PURE__ */ new Set();
  for (const k of keep) {
    const m = await readSigned(o.remote, k, o.trusted);
    if (m) for (const h of Object.keys(m.payload.chunks)) needed.add(chunkKey(h));
  }
  const chunks = await o.remote.list("chunks/");
  let freed = 0, n = 0;
  for (const c of chunks) if (!needed.has(c.key)) {
    freed += c.size;
    n++;
    if (!o.dryRun) await o.remote.delete(c.key);
  }
  if (!o.dryRun) {
    for (const r of drop) await o.remote.delete(r.manifestKey);
    history.releases = history.releases.filter((r) => !drop.includes(r));
    history.updatedAt = (/* @__PURE__ */ new Date()).toISOString();
    await o.remote.put(historyKey, json(sign2(history, o.keys.privateKeyPem, o.keys.publicKeyPem)));
  }
  return { deletedReleases: drop.map((r) => `${r.platform} ${r.version}`), deletedChunks: n, freedBytes: freed };
}
async function packAndUpload(remote2, staging, manifest, platform, version, trusted, progress, maxPack = MAX_PACK_BYTES) {
  const known = /* @__PURE__ */ new Map();
  const history = (await readSigned(remote2, historyKey, trusted))?.payload;
  for (const r of history?.releases ?? []) {
    const m = (await readSigned(remote2, r.manifestKey, trusted).catch(() => null))?.payload;
    for (const [h, l] of Object.entries(m?.locations ?? {})) if (!known.has(h)) known.set(h, l);
  }
  const order = [];
  const seen = /* @__PURE__ */ new Set();
  for (const f of manifest.files) for (const h of f.chunks) if (!seen.has(h)) {
    seen.add(h);
    order.push(h);
  }
  const locations = {};
  const missing = [];
  for (const h of order) {
    const l = known.get(h);
    if (l) locations[h] = l;
    else missing.push(h);
  }
  const tmp = fs5.mkdtempSync(path3.join(os.tmpdir(), "sn-packs-"));
  const packs = [];
  try {
    let fd = -1, offset = 0, n = 0, file = "";
    const open = () => {
      n++;
      file = path3.join(tmp, `pack-${platform}-${n}.bin`);
      fd = fs5.openSync(file, "w");
      offset = 0;
      packs.push({ key: packKey(gameTag(version), path3.basename(file)), file, size: 0 });
    };
    for (const h of missing) {
      const data = await staging.get(chunkKey(h));
      if (!data) throw new Error("staged chunk missing: " + h);
      if (fd < 0 || offset + data.length > maxPack) {
        if (fd >= 0) fs5.closeSync(fd);
        open();
      }
      fs5.writeSync(fd, data);
      locations[h] = [packs[packs.length - 1].key, offset];
      offset += data.length;
      packs[packs.length - 1].size = offset;
    }
    if (fd >= 0) fs5.closeSync(fd);
    let bytes = 0, i = 0;
    for (const p of packs) {
      progress?.(i, packs.length, path3.basename(p.file));
      await remote2.putFile(p.key, p.file);
      bytes += p.size;
      progress?.(++i, packs.length, path3.basename(p.file));
    }
    return { locations, bytes, chunks: missing.length, packs: packs.map((p) => p.key) };
  } finally {
    fs5.rmSync(tmp, { recursive: true, force: true });
  }
}
async function pruneGitHub(o) {
  const history = (await readSigned(o.remote, historyKey, o.trusted))?.payload;
  if (!history) return { deletedReleases: [] };
  const keep = [], drop = [];
  for (const p of ["mac", "windows"]) {
    let archived = 0;
    for (const r of history.releases.filter((x) => x.platform === p))
      (r.status === "live" || r.status === "previous" || r.status === "archived" && archived++ < (o.keepArchived ?? 0) ? keep : drop).push(r);
  }
  const neededTags = /* @__PURE__ */ new Set();
  for (const r of keep) {
    neededTags.add(gameTag(r.version));
    const m = (await readSigned(o.remote, r.manifestKey, o.trusted))?.payload;
    for (const l of Object.values(m?.locations ?? {})) neededTags.add(l[0].split("/")[1]);
  }
  const deleted = [];
  for (const tag of await o.remote.tags()) if (tag.startsWith("game-") && !neededTags.has(tag)) {
    deleted.push(tag);
    if (!o.dryRun) await o.remote.deleteRelease(tag);
  }
  if (!o.dryRun) {
    for (const r of drop) if (neededTags.has(gameTag(r.version))) await o.remote.delete(r.manifestKey);
    history.releases = history.releases.filter((r) => !drop.includes(r));
    history.updatedAt = (/* @__PURE__ */ new Date()).toISOString();
    await o.remote.put(historyKey, json(sign2(history, o.keys.privateKeyPem, o.keys.publicKeyPem)));
  }
  return { deletedReleases: deleted };
}
var crypto4, zlib, fs5, os, path3, gzip, json, sha, channelFrom, MAX_PACK_BYTES;
var init_publish = __esm({
  "../updater-core/src/publish.ts"() {
    "use strict";
    crypto4 = __toESM(require("crypto"));
    zlib = __toESM(require("zlib"));
    init_manifest();
    init_signing();
    init_github();
    fs5 = __toESM(require("fs"));
    os = __toESM(require("os"));
    path3 = __toESM(require("path"));
    gzip = (b) => zlib.gzipSync(b, { level: 6 });
    json = (o) => Buffer.from(JSON.stringify(o, null, 1));
    sha = (b) => crypto4.createHash("sha256").update(b).digest("hex");
    channelFrom = (e) => ({
      product: "scallywag-nights",
      platform: e.platform,
      version: e.version,
      title: e.title,
      notes: e.notes,
      manifestKey: e.manifestKey,
      manifestSha256: e.manifestSha256,
      publishedAt: e.publishedAt,
      totalSize: e.totalSize,
      fullDownloadSize: e.fullDownloadSize
    });
    MAX_PACK_BYTES = 1536 * 1024 * 1024;
  }
});

// ../updater-core/src/installer.ts
async function hashFile(p) {
  const h = crypto5.createHash("sha256");
  await (0, import_promises.pipeline)(fs6.createReadStream(p, { highWaterMark: 4 * 1024 * 1024 }), new import_stream.Transform({ transform(c, _e, cb) {
    h.update(c);
    cb();
  } }));
  return h.digest("hex");
}
var crypto5, fs6, path4, zlib2, import_promises, import_stream, UpdateError, Installer, fmt;
var init_installer = __esm({
  "../updater-core/src/installer.ts"() {
    "use strict";
    crypto5 = __toESM(require("crypto"));
    fs6 = __toESM(require("fs"));
    path4 = __toESM(require("path"));
    zlib2 = __toESM(require("zlib"));
    import_promises = require("stream/promises");
    import_stream = require("stream");
    init_manifest();
    init_signing();
    UpdateError = class extends Error {
      constructor(message, code) {
        super(message);
        this.code = code;
      }
    };
    Installer = class {
      constructor(root, platform, trustedKeys, source, onProgress = () => {
      }, concurrency = 6) {
        this.root = root;
        this.platform = platform;
        this.trustedKeys = trustedKeys;
        this.source = source;
        this.onProgress = onProgress;
        this.concurrency = concurrency;
      }
      abort = null;
      // ------------------------------------------------------------------ state
      get statePath() {
        return path4.join(this.root, "state.json");
      }
      versionDir(v) {
        return path4.join(this.root, "versions", v);
      }
      manifestPath(v) {
        return path4.join(this.root, "versions", v + ".manifest.json");
      }
      get cacheDir() {
        return path4.join(this.root, ".cache");
      }
      async state() {
        try {
          return JSON.parse(await fs6.promises.readFile(this.statePath, "utf8"));
        } catch {
          return {};
        }
      }
      async writeState(s) {
        await fs6.promises.mkdir(this.root, { recursive: true });
        s.updatedAt = (/* @__PURE__ */ new Date()).toISOString();
        const tmp = this.statePath + ".tmp";
        await fs6.promises.writeFile(tmp, JSON.stringify(s, null, 1));
        await fs6.promises.rename(tmp, this.statePath);
      }
      async installedManifest(v) {
        v ??= (await this.state()).current;
        if (!v) return null;
        try {
          return verify2(JSON.parse(await fs6.promises.readFile(this.manifestPath(v), "utf8")), this.trustedKeys);
        } catch {
          return null;
        }
      }
      /** Absolute path of what to launch, or null if nothing is installed. */
      async launchTarget() {
        const s = await this.state();
        const m = s.current ? await this.installedManifest(s.current) : null;
        return m ? path4.join(this.versionDir(m.version), ...m.launch.split("/")) : null;
      }
      // ------------------------------------------------------------------ remote
      async fetchJson(key) {
        const url = (await this.source.resolve([key]))[key];
        if (!url) throw new UpdateError("no access to " + key, "forbidden");
        let res = null;
        for (let attempt = 0; ; attempt++) {
          try {
            res = await fetch(url, { headers: this.source.headers?.() });
            if (res.status < 500 || attempt >= 3) break;
          } catch (e) {
            if (attempt >= 3) throw new UpdateError("Can't reach the update server", "network");
          }
          await new Promise((r) => setTimeout(r, 400 * 2 ** attempt));
        }
        if (!res) throw new UpdateError("Can't reach the update server", "network");
        if (res.status === 401 || res.status === 403) throw new UpdateError("access denied", "forbidden");
        if (!res.ok) throw new UpdateError(`${key}: HTTP ${res.status}`, "network");
        let raw;
        try {
          raw = Buffer.from(await res.arrayBuffer());
        } catch {
          throw new UpdateError("The connection dropped while checking for updates", "network");
        }
        return { doc: JSON.parse(raw.toString("utf8")), raw };
      }
      async latest() {
        const { doc } = await this.fetchJson(channelKey(this.platform));
        const ch = verify2(doc, this.trustedKeys);
        if (ch.platform !== this.platform) throw new UpdateError("channel is for another platform", "bad-release");
        return ch;
      }
      async fetchManifest(ch) {
        const { doc, raw } = await this.fetchJson(ch.manifestKey);
        if (crypto5.createHash("sha256").update(raw).digest("hex") !== ch.manifestSha256) throw new UpdateError("manifest does not match the release pointer", "bad-release");
        const manifest = verify2(doc, this.trustedKeys);
        if (manifest.platform !== this.platform || manifest.version !== ch.version) throw new UpdateError("manifest does not match the release", "bad-release");
        return { manifest, raw };
      }
      async check() {
        this.emit({ phase: "checking" });
        const latest = await this.latest();
        const s = await this.state();
        const installed = s.current && await this.installedManifest(s.current) ? s.current : null;
        const action = !installed ? "install" : installed !== latest.version ? "update" : "play";
        return { installed, latest, action };
      }
      // ------------------------------------------------------------------ planning
      /** Where every chunk of `next` can be found locally (inside the installed version), and what must be downloaded. */
      async plan(next) {
        const cur = await this.installedManifest();
        const local = /* @__PURE__ */ new Map();
        if (cur) {
          const curDir = this.versionDir(cur.version);
          for (const f of cur.files) {
            let off = 0;
            for (const h of f.chunks) {
              if (!local.has(h)) local.set(h, { file: path4.join(curDir, ...f.path.split("/")), offset: off });
              off += cur.chunks[h].size;
            }
          }
        }
        const cached = /* @__PURE__ */ new Set();
        try {
          for (const n of await fs6.promises.readdir(this.cacheDir)) if (!n.endsWith(".part")) cached.add(n);
        } catch {
        }
        const unchangedFiles = /* @__PURE__ */ new Set();
        const curByPath = new Map((cur?.files ?? []).map((f) => [f.path, f]));
        for (const f of next.files) if (curByPath.get(f.path)?.hash === f.hash) unchangedFiles.add(f.path);
        const download = [];
        for (const h of Object.keys(next.chunks)) if (!local.has(h) && !cached.has(h)) download.push(h);
        const downloadBytes = download.reduce((a, h) => a + next.chunks[h].stored, 0);
        const neededDisk = next.totalSize + download.reduce((a, h) => a + next.chunks[h].size, 0) + 64 * 1024 * 1024;
        return { current: cur, local, download, downloadBytes, unchangedFiles, neededDisk };
      }
      async freeSpace() {
        await fs6.promises.mkdir(this.root, { recursive: true });
        const s = await fs6.promises.statfs(this.root);
        return Number(s.bavail) * Number(s.bsize);
      }
      pause() {
        this.abort?.abort();
      }
      // ------------------------------------------------------------------ install / update
      /** Installs or updates to `latest` (default: the published release). The installed game keeps working until the very last step. */
      async installOrUpdate(target) {
        this.abort = new AbortController();
        const signal = this.abort.signal;
        try {
          const ch = target ?? await this.latest();
          const before = await this.state();
          if (before.current === ch.version && await this.installedManifest(ch.version)) {
            this.emit({ phase: "done", version: ch.version });
            return ch.version;
          }
          if (before.previous === ch.version && await this.installedManifest(ch.version)) {
            await this.writeState({ current: ch.version, previous: before.current });
            this.emit({ phase: "done", version: ch.version });
            return ch.version;
          }
          this.emit({ phase: "planning", version: ch.version });
          const { manifest, raw } = await this.fetchManifest(ch);
          const plan = await this.plan(manifest);
          const free = await this.freeSpace();
          if (free < plan.neededDisk) throw new UpdateError(`Not enough disk space: ${fmt(plan.neededDisk)} needed, ${fmt(free)} free`, "disk-space");
          await this.download(manifest, plan.download, signal, ch.version);
          const staging = path4.join(this.root, ".staging", manifest.version);
          await fs6.promises.rm(staging, { recursive: true, force: true });
          await fs6.promises.mkdir(staging, { recursive: true });
          await this.assemble(manifest, staging, plan, signal);
          this.emit({ phase: "finalizing", version: manifest.version });
          const dest = this.versionDir(manifest.version);
          const s = await this.state();
          await fs6.promises.mkdir(path4.dirname(dest), { recursive: true });
          await fs6.promises.rm(dest, { recursive: true, force: true });
          await fs6.promises.rename(staging, dest);
          await fs6.promises.writeFile(this.manifestPath(manifest.version), raw);
          await this.writeState({ current: manifest.version, previous: s.current });
          await this.cleanup();
          this.emit({ phase: "done", version: manifest.version, doneBytes: 1, totalBytes: 1 });
          return manifest.version;
        } catch (e) {
          if (signal.aborted) {
            this.emit({ phase: "paused", message: "Paused" });
            throw new UpdateError("paused", "paused");
          }
          this.emit({ phase: "error", message: e.message });
          throw e;
        } finally {
          this.abort = null;
        }
      }
      /** Keeps only the current and previous versions; clears staging and the chunk cache. */
      async cleanup() {
        const s = await this.state();
        const keep = new Set([s.current, s.previous].filter(Boolean));
        const vdir = path4.join(this.root, "versions");
        for (const n of await fs6.promises.readdir(vdir).catch(() => [])) {
          const v = n.endsWith(".manifest.json") ? n.slice(0, -".manifest.json".length) : n;
          if (!keep.has(v)) await fs6.promises.rm(path4.join(vdir, n), { recursive: true, force: true });
        }
        await fs6.promises.rm(path4.join(this.root, ".staging"), { recursive: true, force: true });
        await fs6.promises.rm(this.cacheDir, { recursive: true, force: true });
      }
      // ------------------------------------------------------------------ downloading
      async download(m, hashes, signal, version) {
        await fs6.promises.mkdir(this.cacheDir, { recursive: true });
        const total = hashes.reduce((a, h) => a + m.chunks[h].stored, 0);
        let done = 0;
        const t0 = Date.now();
        let speed = 0, lastT = t0, lastDone = 0;
        for (const h of hashes) {
          try {
            done += (await fs6.promises.stat(path4.join(this.cacheDir, h + ".part"))).size;
          } catch {
          }
        }
        const tick = (n) => {
          done += n;
          const now = Date.now();
          if (now - lastT > 500) {
            const inst = (done - lastDone) / ((now - lastT) / 1e3);
            speed = speed ? speed * 0.7 + inst * 0.3 : inst;
            lastT = now;
            lastDone = done;
          }
          this.emit({ phase: "downloading", version, doneBytes: done, totalBytes: total, bytesPerSecond: speed, etaSeconds: speed > 0 ? (total - done) / speed : null });
        };
        const loc = (h) => m.locations?.[h];
        const keyFor = (h) => loc(h)?.[0] ?? chunkKey(h);
        const queue = [...hashes].sort((a, b) => m.locations ? keyFor(a) < keyFor(b) ? -1 : keyFor(a) > keyFor(b) ? 1 : loc(a)[1] - loc(b)[1] : m.chunks[b].stored - m.chunks[a].stored);
        const BATCH = 100, TTL = this.source.urlTtlMs ?? 20 * 60 * 1e3;
        let urls = {};
        let resolvedAt = 0;
        const urlFor = async (h, fresh = false) => {
          const key = keyFor(h);
          if (fresh || Date.now() - resolvedAt > TTL) urls = {};
          if (!urls[key]) {
            const batch = [.../* @__PURE__ */ new Set([key, ...queue.slice(0, BATCH - 1).map(keyFor)])];
            urls = { ...urls, ...await this.source.resolve(batch) };
            resolvedAt = Date.now();
          }
          const u = urls[key];
          if (!u) throw new UpdateError("no access to " + key, "forbidden");
          return u;
        };
        const worker = async () => {
          for (let h = queue.shift(); h; h = queue.shift()) {
            if (signal.aborted) return;
            for (let attempt = 0; ; attempt++) {
              try {
                await this.fetchChunk(h, m.chunks[h].size, m.chunks[h].stored, loc(h)?.[1], await urlFor(h, attempt > 0), signal, tick);
                break;
              } catch (e) {
                if (signal.aborted || e instanceof UpdateError && e.code === "forbidden") throw e;
                if (attempt >= 6) throw new UpdateError(`Download failed (${e.message})`, "network");
                if (e instanceof UpdateError && e.code === "expired") {
                  urls = {};
                  continue;
                }
                await new Promise((r) => setTimeout(r, 500 * 2 ** attempt));
              }
            }
          }
        };
        this.emit({ phase: "downloading", version, doneBytes: done, totalBytes: total, bytesPerSecond: 0, etaSeconds: null });
        await Promise.all(Array.from({ length: this.concurrency }, worker));
        if (signal.aborted) throw new UpdateError("paused", "paused");
      }
      /** Downloads one gzip'd chunk, resuming a partial file with a Range request, then unpacks and verifies it into the cache. */
      async fetchChunk(hash, size, stored, offset, url, signal, tick) {
        const part = path4.join(this.cacheDir, hash + ".part"), out2 = path4.join(this.cacheDir, hash);
        let have = 0;
        try {
          have = (await fs6.promises.stat(part)).size;
        } catch {
        }
        if (offset !== void 0 && have >= stored) {
          have = 0;
          await fs6.promises.rm(part, { force: true });
        }
        const headers = { ...this.source.headers?.() ?? {} };
        if (offset !== void 0) headers.range = `bytes=${offset + have}-${offset + stored - 1}`;
        else if (have > 0) headers.range = `bytes=${have}-`;
        const res = await fetch(url, { headers, signal });
        if (res.status === 403 || res.status === 401) throw new UpdateError("download link expired or access revoked", res.status === 403 ? "expired" : "forbidden");
        if (res.status === 416) {
          have = 0;
          await fs6.promises.rm(part, { force: true });
          throw new Error("range not satisfiable");
        }
        if (!res.ok || !res.body) throw new Error("HTTP " + res.status);
        if (offset !== void 0 && res.status !== 206) throw new Error("server ignored the byte range");
        if (have > 0 && res.status !== 206) {
          have = 0;
          await fs6.promises.rm(part, { force: true });
        }
        const counter = new import_stream.Transform({ transform(c, _e, cb) {
          tick(c.length);
          cb(null, c);
        } });
        await (0, import_promises.pipeline)(import_stream.Readable.fromWeb(res.body), counter, fs6.createWriteStream(part, { flags: have > 0 ? "a" : "w" }), { signal });
        const data = zlib2.gunzipSync(await fs6.promises.readFile(part));
        if (data.length !== size || crypto5.createHash("sha256").update(data).digest("hex") !== hash) {
          await fs6.promises.rm(part, { force: true });
          throw new Error("chunk failed verification");
        }
        await fs6.promises.writeFile(out2 + ".tmp", data);
        await fs6.promises.rename(out2 + ".tmp", out2);
        await fs6.promises.rm(part, { force: true });
      }
      // ------------------------------------------------------------------ assembling
      async readChunk(h, m, local) {
        try {
          return await fs6.promises.readFile(path4.join(this.cacheDir, h));
        } catch {
        }
        const src = local.get(h);
        if (src) {
          const fh = await fs6.promises.open(src.file, "r");
          try {
            const b = Buffer.allocUnsafe(m.chunks[h].size);
            const { bytesRead } = await fh.read(b, 0, b.length, src.offset);
            if (bytesRead === b.length && crypto5.createHash("sha256").update(b).digest("hex") === h) return b;
          } finally {
            await fh.close();
          }
        }
        throw new UpdateError("chunk " + h.slice(0, 12) + " unavailable", "missing-chunk");
      }
      /** Builds every file of `m` under `dir`: unchanged files are cloned from the installed version, the rest written from chunks. Every file's SHA-256 is checked. */
      async assemble(m, dir, plan, signal, only) {
        const files = only ? m.files.filter((f) => only.has(f.path)) : m.files;
        const total = files.reduce((a, f) => a + f.size, 0);
        let done = 0;
        for (const f of files) {
          if (signal.aborted) throw new UpdateError("paused", "paused");
          const dest = path4.join(dir, ...f.path.split("/"));
          await fs6.promises.mkdir(path4.dirname(dest), { recursive: true });
          const tmp = dest + ".sn-tmp";
          let ok = false;
          if (plan.unchangedFiles.has(f.path) && plan.current && !only) {
            const src = path4.join(this.versionDir(plan.current.version), ...f.path.split("/"));
            try {
              await fs6.promises.copyFile(src, tmp, fs6.constants.COPYFILE_FICLONE);
              ok = await hashFile(tmp) === f.hash;
            } catch {
              ok = false;
            }
          }
          if (!ok) {
            const h = crypto5.createHash("sha256");
            const fh = await fs6.promises.open(tmp, "w");
            try {
              for (const c of f.chunks) {
                const b = await this.readChunk(c, m, plan.local);
                h.update(b);
                await fh.write(b);
              }
            } finally {
              await fh.close();
            }
            if (h.digest("hex") !== f.hash) throw new UpdateError(`${f.path} failed verification`, "corrupt");
          }
          if (f.exec && process.platform !== "win32") await fs6.promises.chmod(tmp, 493);
          await fs6.promises.rename(tmp, dest);
          done += f.size;
          this.emit({ phase: only ? "repairing" : "assembling", version: m.version, doneBytes: done, totalBytes: total, file: f.path });
        }
        if (!only) {
          for (const d of m.dirs) await fs6.promises.mkdir(path4.join(dir, ...d.split("/")), { recursive: true });
          for (const l of m.links) {
            const p = path4.join(dir, ...l.path.split("/"));
            await fs6.promises.mkdir(path4.dirname(p), { recursive: true });
            await fs6.promises.rm(p, { force: true });
            await fs6.promises.symlink(l.target, p);
          }
        }
      }
      // ------------------------------------------------------------------ verify / repair / rollback / uninstall
      /** Hashes every installed file against the manifest. */
      async verifyInstall() {
        const m = await this.installedManifest();
        if (!m) return { version: null, bad: [], checked: 0 };
        const dir = this.versionDir(m.version);
        const bad = [];
        const total = m.totalSize;
        let done = 0;
        for (const f of m.files) {
          const p = path4.join(dir, ...f.path.split("/"));
          try {
            const st = await fs6.promises.stat(p);
            if (st.size !== f.size || await hashFile(p) !== f.hash) bad.push(f.path);
          } catch {
            bad.push(f.path);
          }
          done += f.size;
          this.emit({ phase: "verifying", version: m.version, doneBytes: done, totalBytes: total, file: f.path });
        }
        for (const l of m.links) {
          try {
            if (await fs6.promises.readlink(path4.join(dir, ...l.path.split("/"))) !== l.target) bad.push(l.path);
          } catch {
            bad.push(l.path);
          }
        }
        return { version: m.version, bad, checked: m.files.length };
      }
      /** Re-downloads only the chunks of damaged or missing files and rewrites those files in place. */
      async repair() {
        this.abort = new AbortController();
        const signal = this.abort.signal;
        try {
          const v = await this.verifyInstall();
          const m = await this.installedManifest();
          if (!m || v.bad.length === 0) {
            this.emit({ phase: "done", message: "All files verified" });
            return { repaired: [] };
          }
          const badSet = new Set(v.bad);
          const dir = this.versionDir(m.version);
          const local = /* @__PURE__ */ new Map();
          for (const f of m.files) {
            if (badSet.has(f.path)) continue;
            let off = 0;
            for (const h of f.chunks) {
              if (!local.has(h)) local.set(h, { file: path4.join(dir, ...f.path.split("/")), offset: off });
              off += m.chunks[h].size;
            }
          }
          const needed = /* @__PURE__ */ new Set();
          for (const f of m.files) if (badSet.has(f.path)) {
            for (const h of f.chunks) if (!local.has(h)) needed.add(h);
          }
          await this.download(m, [...needed], signal, m.version);
          await this.assemble(m, dir, { current: null, local, download: [], downloadBytes: 0, unchangedFiles: /* @__PURE__ */ new Set(), neededDisk: 0 }, signal, new Set(m.files.filter((f) => badSet.has(f.path)).map((f) => f.path)));
          for (const l of m.links) if (badSet.has(l.path)) {
            const p = path4.join(dir, ...l.path.split("/"));
            await fs6.promises.rm(p, { force: true });
            await fs6.promises.symlink(l.target, p);
          }
          await fs6.promises.rm(this.cacheDir, { recursive: true, force: true });
          this.emit({ phase: "done", version: m.version, message: `Repaired ${v.bad.length} file(s)` });
          return { repaired: v.bad };
        } finally {
          this.abort = null;
        }
      }
      /** Switches back to the previously installed version (kept on disk after every update). */
      async rollbackLocal() {
        const s = await this.state();
        if (!s.previous || !await this.installedManifest(s.previous)) throw new UpdateError("no previous version on this computer", "no-previous");
        await this.writeState({ current: s.previous, previous: s.current });
        return s.previous;
      }
      async uninstall() {
        for (const n of ["versions", ".staging", ".cache", "state.json", "state.json.tmp"]) await fs6.promises.rm(path4.join(this.root, n), { recursive: true, force: true });
        try {
          if ((await fs6.promises.readdir(this.root)).length === 0) await fs6.promises.rmdir(this.root);
        } catch {
        }
      }
      emit(p) {
        this.onProgress({ doneBytes: 0, totalBytes: 0, bytesPerSecond: 0, etaSeconds: null, ...p });
      }
    };
    fmt = (b) => b >= 1e9 ? (b / 1e9).toFixed(2) + " GB" : b >= 1e6 ? (b / 1e6).toFixed(1) + " MB" : (b / 1e3).toFixed(0) + " KB";
  }
});

// ../updater-core/src/index.ts
var src_exports = {};
__export(src_exports, {
  AVG_CHUNK: () => AVG_CHUNK,
  CHANNELS_TAG: () => CHANNELS_TAG,
  GitHubSource: () => GitHubSource,
  GitHubStore: () => GitHubStore,
  Installer: () => Installer,
  LocalStore: () => LocalStore,
  MAX_CHUNK: () => MAX_CHUNK,
  MAX_PACK_BYTES: () => MAX_PACK_BYTES,
  MIN_CHUNK: () => MIN_CHUNK,
  PLATFORMS: () => PLATFORMS,
  S3Client: () => S3Client,
  S3Store: () => S3Store,
  SignatureError: () => SignatureError,
  UpdateError: () => UpdateError,
  canonicalJson: () => canonicalJson,
  channelArchiveKey: () => channelArchiveKey,
  channelKey: () => channelKey,
  chunkFile: () => chunkFile,
  chunkKey: () => chunkKey,
  compareVersions: () => compareVersions,
  cutPoint: () => cutPoint,
  diffManifests: () => diffManifests,
  fmt: () => fmt,
  gameTag: () => gameTag,
  generateKeyPair: () => generateKeyPair,
  hashFile: () => hashFile,
  historyKey: () => historyKey,
  keyIdOf: () => keyIdOf,
  knownChunks: () => knownChunks,
  listBuild: () => listBuild,
  manifestKey: () => manifestKey,
  packAndUpload: () => packAndUpload,
  packKey: () => packKey,
  prepareRelease: () => prepareRelease,
  pruneGitHub: () => pruneGitHub,
  pruneReleases: () => pruneReleases,
  publishRelease: () => publishRelease,
  r2Config: () => r2Config,
  readSigned: () => readSigned,
  rollbackRelease: () => rollbackRelease,
  scanBuild: () => scanBuild,
  sha256File: () => sha256File,
  sign: () => sign2,
  tagAsset: () => tagAsset,
  verify: () => verify2
});
var init_src = __esm({
  "../updater-core/src/index.ts"() {
    "use strict";
    init_signing();
    init_chunker();
    init_manifest();
    init_s3();
    init_store();
    init_publish();
    init_installer();
    init_github();
  }
});

// src/cli.ts
var fs7 = __toESM(require("fs"));
var path5 = __toESM(require("path"));
init_src();
var import_child_process = require("child_process");
var out = (o) => process.stdout.write(JSON.stringify(o) + "\n");
var log = (message) => out({ event: "log", message });
function args() {
  const a = process.argv.slice(2);
  const cmd = a.shift() ?? "help";
  const o = {};
  for (let i = 0; i < a.length; i++) if (a[i].startsWith("--")) {
    const k = a[i].slice(2);
    o[k] = a[i + 1] && !a[i + 1].startsWith("--") ? a[++i] : "true";
  }
  return { cmd, o };
}
function home(o) {
  return o.config ?? process.env.SN_RELEASE_HOME ?? "/Volumes/ND Mobile/.scallywag-release";
}
function loadKeys(dir) {
  const priv = path5.join(dir, "release-key.pem"), pub = path5.join(dir, "release-key.pub.pem");
  if (!fs7.existsSync(priv) || !fs7.existsSync(pub)) throw new Error(`No release key in ${dir}. Run "keygen" first.`);
  const publicKeyPem = fs7.readFileSync(pub, "utf8");
  return { privateKeyPem: fs7.readFileSync(priv, "utf8"), publicKeyPem, keyId: keyIdOf(publicKeyPem) };
}
function readEnv(file) {
  const env = {};
  if (fs7.existsSync(file)) for (const line of fs7.readFileSync(file, "utf8").split(/\r?\n/)) {
    const m = /^\s*([A-Z0-9_]+)\s*=\s*(.*?)\s*$/.exec(line);
    if (m) env[m[1]] = m[2].replace(/^["']|["']$/g, "");
  }
  return env;
}
function githubToken(o) {
  const env = { ...readEnv(path5.join(home(o), "github.env")), ...process.env };
  if (env.GITHUB_TOKEN) return env.GITHUB_TOKEN;
  for (const gh2 of ["gh", "/opt/homebrew/bin/gh", "/usr/local/bin/gh"]) {
    try {
      const t = (0, import_child_process.execFileSync)(gh2, ["auth", "token"], { encoding: "utf8", stdio: ["ignore", "pipe", "ignore"] }).trim();
      if (t) return t;
    } catch {
    }
  }
  throw new Error("No GitHub token: sign in with the GitHub CLI (gh auth login) or put GITHUB_TOKEN in " + path5.join(home(o), "github.env"));
}
function githubRepo(o) {
  const env = { ...readEnv(path5.join(home(o), "github.env")), ...process.env };
  return o.github ?? env.GITHUB_REPO ?? null;
}
function remote(o) {
  if (o.remote) return new LocalStore(o.remote);
  const gh2 = githubRepo(o);
  if (gh2 && o.r2 !== "true") {
    const [owner, repo] = gh2.split("/");
    return new GitHubStore({ owner, repo }, githubToken(o));
  }
  const env = { ...readEnv(path5.join(home(o), "r2.env")), ...process.env };
  const need = ["R2_ACCOUNT_ID", "R2_BUCKET", "R2_ACCESS_KEY_ID", "R2_SECRET_ACCESS_KEY"].filter((k) => !env[k]);
  if (need.length) throw new Error(`R2 is not configured: ${need.join(", ")} missing in ${path5.join(home(o), "r2.env")}`);
  return new S3Store(new S3Client(r2Config(env.R2_ACCOUNT_ID, env.R2_BUCKET, env.R2_ACCESS_KEY_ID, env.R2_SECRET_ACCESS_KEY)));
}
var platformOf = (o) => {
  if (o.platform !== "mac" && o.platform !== "windows") throw new Error("--platform must be mac or windows");
  return o.platform;
};
async function main() {
  const { cmd, o } = args();
  const dir = home(o);
  switch (cmd) {
    case "keygen": {
      fs7.mkdirSync(dir, { recursive: true, mode: 448 });
      const priv = path5.join(dir, "release-key.pem"), pub = path5.join(dir, "release-key.pub.pem");
      if (!fs7.existsSync(priv) && fs7.existsSync(pub) && o.new !== "true")
        throw new Error(`The release signing key ${priv} is missing but its public key is still in ${dir}. Restore release-key.pem from your backup (see SCALLYWAG_DISTRIBUTION_PROGRESS.md). Only if the key is truly lost, run keygen --new and ship a new launcher.`);
      if (!fs7.existsSync(priv) && fs7.existsSync(pub)) fs7.renameSync(pub, pub + ".replaced-" + Date.now());
      if (!fs7.existsSync(priv)) {
        const k = generateKeyPair();
        fs7.writeFileSync(priv, k.privateKeyPem, { mode: 384 });
        fs7.writeFileSync(pub, k.publicKeyPem);
        log("Created a new release signing key. Back up " + priv + ": without it you cannot publish updates existing launchers trust.");
      }
      const publicKeyPem = fs7.readFileSync(pub, "utf8");
      out({ event: "result", publicKeyPem, keyId: keyIdOf(publicKeyPem), path: pub });
      return;
    }
    case "status": {
      const keys = loadKeys(dir);
      const r = remote(o);
      const trusted = [keys.publicKeyPem];
      const history = (await readSigned(r, historyKey, trusted))?.payload ?? null;
      const channels = {};
      for (const p of ["mac", "windows"]) channels[p] = (await readSigned(r, channelKey(p), trusted))?.payload ?? null;
      let storageBytes = 0;
      try {
        storageBytes = (await r.list("")).reduce((a, e) => a + e.size, 0);
      } catch {
      }
      const staged = fs7.existsSync(path5.join(dir, "staging", "releases")) ? (await new LocalStore(path5.join(dir, "staging")).list("releases/")).map((e) => e.key) : [];
      out({ event: "result", remote: r.name, channels, history, storageBytes, staged });
      return;
    }
    case "prepare": {
      const keys = loadKeys(dir);
      const platform = platformOf(o);
      const trusted = [keys.publicKeyPem];
      if (!o.version || !o.build || !o.launch) throw new Error("prepare needs --version, --build and --launch");
      const r = remote(o);
      const staging = new LocalStore(path5.join(dir, "staging"));
      const live = (await readSigned(r, channelKey(platform), trusted))?.payload ?? null;
      const previous = live ? (await readSigned(r, live.manifestKey, trusted))?.payload ?? null : null;
      if (live && live.version === o.version) throw new Error(`${o.version} is already the published ${platform} version: choose a new version number`);
      log(`Scanning ${o.build}${previous ? `, comparing with published ${previous.version}` : " (first release)"}`);
      const existing = await knownChunks(r, trusted);
      let last = 0;
      const prepared = await prepareRelease({
        buildDir: o.build,
        platform,
        version: o.version,
        title: o.title,
        launch: o.launch,
        staging,
        existing,
        previous,
        keys,
        progress: (done, total, file) => {
          const now = Date.now();
          if (now - last > 250 || done === total) {
            last = now;
            out({ event: "progress", stage: "scan", done, total, file });
          }
        }
      });
      const d = prepared.diff;
      out({
        event: "result",
        platform,
        version: o.version,
        previous: previous?.version ?? null,
        installSize: prepared.manifest.totalSize,
        fileCount: prepared.manifest.files.length,
        added: d.added,
        modified: d.modified,
        removed: d.removed,
        unchangedCount: d.unchanged.length,
        updateDownloadBytes: previous ? d.downloadBytes : d.fullDownloadBytes,
        fullDownloadBytes: d.fullDownloadBytes,
        stagedChunks: prepared.stagedChunks.length,
        stagedBytes: prepared.stagedBytes
      });
      return;
    }
    case "publish": {
      const keys = loadKeys(dir);
      const platform = platformOf(o);
      if (!o.version) throw new Error("publish needs --version");
      const notes = o["notes-file"] && fs7.existsSync(o["notes-file"]) ? fs7.readFileSync(o["notes-file"], "utf8") : o.notes;
      const staging = new LocalStore(path5.join(dir, "staging"));
      if (!await staging.has(manifestKey(platform, o.version))) throw new Error(`${platform} ${o.version} has not been built and tested yet`);
      const res = await publishRelease({
        staging,
        remote: remote(o),
        platform,
        version: o.version,
        notes,
        keys,
        trusted: [keys.publicKeyPem],
        progress: (done, total) => out({ event: "progress", stage: "upload", done, total })
      });
      await staging.delete(manifestKey(platform, o.version));
      out({ event: "result", channel: res.channel, uploadedChunks: res.uploadedChunks, uploadedBytes: res.uploadedBytes });
      return;
    }
    case "rollback": {
      const keys = loadKeys(dir);
      const platform = platformOf(o);
      const ch = await rollbackRelease({ remote: remote(o), platform, toVersion: o.to, keys, trusted: [keys.publicKeyPem] });
      out({ event: "result", channel: ch });
      return;
    }
    case "news": {
      const keys = loadKeys(dir);
      const items = JSON.parse(fs7.readFileSync(o.file, "utf8"));
      await remote(o).put("news.json", Buffer.from(JSON.stringify(sign2(items, keys.privateKeyPem, keys.publicKeyPem), null, 1)));
      out({ event: "result", items: items.items?.length ?? 0 });
      return;
    }
    case "prune": {
      const keys = loadKeys(dir);
      const r0 = remote(o);
      if (r0 instanceof GitHubStore) {
        out({ event: "result", ...await pruneGitHub({ remote: r0, keys, trusted: [keys.publicKeyPem], keepArchived: Number(o["keep-archived"] ?? 0), dryRun: o["dry-run"] === "true" }) });
        return;
      }
      const res = await pruneReleases({ remote: remote(o), keys, trusted: [keys.publicKeyPem], keepArchived: Number(o["keep-archived"] ?? 0), dryRun: o["dry-run"] === "true" });
      if (o["dry-run"] !== "true") fs7.rmSync(path5.join(dir, "staging", "chunks"), { recursive: true, force: true });
      out({ event: "result", ...res });
      return;
    }
    case "launcher": {
      const platform = platformOf(o);
      if (!o.version || !o.file) throw new Error("launcher needs --version and --file");
      const r = remote(o);
      const name = path5.basename(o.file);
      const fileKey = `launcher/${platform}/${o.version}/${name}`;
      if (r instanceof GitHubStore) await r.putFile(fileKey, o.file);
      else await r.put(fileKey, fs7.readFileSync(o.file));
      const feed = [];
      if (o["feed-dir"]) for (const f of fs7.readdirSync(o["feed-dir"]).sort((a, b) => Number(a.endsWith(".yml")) - Number(b.endsWith(".yml")))) {
        if (!/\.(yml|zip|exe|blockmap|dmg)$/.test(f) || f.startsWith("builder-")) continue;
        if (f.endsWith(".yml") && !/^latest(-mac)?\.yml$/.test(f)) continue;
        const feedKey = r instanceof GitHubStore ? `launcher/${platform}/${o.version}/${f}` : `launcher/${platform}/feed/${f}`;
        if (feedKey === fileKey) continue;
        if (r instanceof GitHubStore) await r.putFile(feedKey, path5.join(o["feed-dir"], f));
        else await r.put(feedKey, fs7.readFileSync(path5.join(o["feed-dir"], f)));
        feed.push(f);
        out({ event: "progress", stage: "upload", done: feed.length, total: 0, file: f });
      }
      const keys = loadKeys(dir);
      const sha512 = (f) => require("crypto").createHash("sha512").update(fs7.readFileSync(f)).digest("base64");
      const files = [o.file, ...feed.filter((f) => !f.endsWith(".yml") && !f.endsWith(".blockmap")).map((f) => path5.join(o["feed-dir"], f))].filter((f, i, a) => a.indexOf(f) === i).map((f) => ({ name: path5.basename(f), size: fs7.statSync(f).size, sha512: sha512(f) }));
      const record = { platform, version: o.version, file: fileKey, size: fs7.statSync(o.file).size, files, publishedAt: (/* @__PURE__ */ new Date()).toISOString() };
      await r.put(`launcher/${platform}/latest.json`, Buffer.from(JSON.stringify(sign2(record, keys.privateKeyPem, keys.publicKeyPem), null, 1)));
      out({ event: "result", key: fileKey, feed });
      return;
    }
    case "diff": {
      const { scanBuild: scanBuild2 } = await Promise.resolve().then(() => (init_src(), src_exports));
      const a = await scanBuild2(o.a, { platform: "mac", version: "a", launch: "" });
      const b = await scanBuild2(o.b, { platform: "mac", version: "b", launch: "" });
      const d = diffManifests(a, b);
      out({ event: "result", added: d.added, modified: d.modified, removed: d.removed, newChunkBytes: d.newChunks.reduce((s, h) => s + b.chunks[h].size, 0), totalBytes: b.totalSize });
      return;
    }
    default:
      out({ event: "result", usage: "keygen | status | prepare | publish | rollback | prune | launcher | diff (see the header of cli.ts)" });
  }
}
main().catch((e) => {
  out({ event: "error", message: e?.message ?? String(e) });
  process.exitCode = 1;
});
