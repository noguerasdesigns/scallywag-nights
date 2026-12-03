// A small S3-compatible client (AWS Signature Version 4) for Cloudflare R2, with no SDK dependency.
// R2 endpoint: https://<accountId>.r2.cloudflarestorage.com, region "auto", path-style addressing.
import * as crypto from "crypto";

export interface S3Config { endpoint: string; region: string; bucket: string; accessKeyId: string; secretAccessKey: string }

export function r2Config(accountId: string, bucket: string, accessKeyId: string, secretAccessKey: string): S3Config {
  return { endpoint: `https://${accountId}.r2.cloudflarestorage.com`, region: "auto", bucket, accessKeyId, secretAccessKey };
}

const enc = (s: string) => encodeURIComponent(s).replace(/[!'()*]/g, c => "%" + c.charCodeAt(0).toString(16).toUpperCase());
const encPath = (key: string) => key.split("/").map(enc).join("/");
const sha256hex = (d: string | Buffer) => crypto.createHash("sha256").update(d).digest("hex");
const hmac = (k: Buffer | string, d: string) => crypto.createHmac("sha256", k).update(d).digest();

function stamp(now: Date) {
  const iso = now.toISOString().replace(/[:-]|\.\d{3}/g, "");   // 20261203T204400Z
  return { amz: iso, day: iso.slice(0, 8) };
}
function signingKey(secret: string, day: string, region: string) {
  return hmac(hmac(hmac(hmac("AWS4" + secret, day), region), "s3"), "aws4_request");
}

export class S3Client {
  constructor(readonly cfg: S3Config) {}

  private url(key: string, query: Record<string, string> = {}) {
    const u = new URL(this.cfg.endpoint);
    const canonicalUri = `/${enc(this.cfg.bucket)}${key ? "/" + encPath(key) : ""}`;
    const qs = Object.keys(query).sort().map(k => `${enc(k)}=${enc(query[k])}`).join("&");
    return { host: u.host, canonicalUri, qs, href: `${u.origin}${canonicalUri}${qs ? "?" + qs : ""}` };
  }

  /** A presigned URL anyone can use until it expires (GET for downloads). */
  presign(method: "GET" | "PUT" | "HEAD", key: string, expiresSeconds: number, now = new Date()): string {
    const { amz, day } = stamp(now); const scope = `${day}/${this.cfg.region}/s3/aws4_request`;
    const query: Record<string, string> = {
      "X-Amz-Algorithm": "AWS4-HMAC-SHA256", "X-Amz-Credential": `${this.cfg.accessKeyId}/${scope}`, "X-Amz-Date": amz,
      "X-Amz-Expires": String(Math.max(1, Math.min(604800, Math.floor(expiresSeconds)))), "X-Amz-SignedHeaders": "host",
    };
    const u = this.url(key, query);
    const canonical = [method, u.canonicalUri, u.qs, `host:${u.host}\n`, "host", "UNSIGNED-PAYLOAD"].join("\n");
    const toSign = ["AWS4-HMAC-SHA256", amz, scope, sha256hex(canonical)].join("\n");
    const sig = crypto.createHmac("sha256", signingKey(this.cfg.secretAccessKey, day, this.cfg.region)).update(toSign).digest("hex");
    return `${u.href}&X-Amz-Signature=${sig}`;
  }

  private async send(method: string, key: string, query: Record<string, string> = {}, body?: Buffer, extra: Record<string, string> = {}): Promise<Response> {
    const { amz, day } = stamp(new Date()); const scope = `${day}/${this.cfg.region}/s3/aws4_request`;
    const u = this.url(key, query); const payloadHash = body ? sha256hex(body) : sha256hex("");
    const headers: Record<string, string> = { host: u.host, "x-amz-content-sha256": payloadHash, "x-amz-date": amz };
    for (const [k, v] of Object.entries(extra)) headers[k.toLowerCase()] = v;
    const names = Object.keys(headers).sort();
    const canonical = [method, u.canonicalUri, u.qs, names.map(n => `${n}:${headers[n].trim()}\n`).join(""), names.join(";"), payloadHash].join("\n");
    const toSign = ["AWS4-HMAC-SHA256", amz, scope, sha256hex(canonical)].join("\n");
    const sig = crypto.createHmac("sha256", signingKey(this.cfg.secretAccessKey, day, this.cfg.region)).update(toSign).digest("hex");
    const auth = `AWS4-HMAC-SHA256 Credential=${this.cfg.accessKeyId}/${scope}, SignedHeaders=${names.join(";")}, Signature=${sig}`;
    const h = { ...headers, authorization: auth }; delete (h as Record<string, string>).host;
    for (let attempt = 0; ; attempt++) {
      try {
        const res = await fetch(u.href, { method, headers: h, body: body ? new Uint8Array(body) : undefined });
        if (res.status >= 500 && attempt < 4) { await new Promise(r => setTimeout(r, 400 * 2 ** attempt)); continue; }
        return res;
      } catch (e) { if (attempt >= 4) throw e; await new Promise(r => setTimeout(r, 400 * 2 ** attempt)); }
    }
  }

  async put(key: string, body: Buffer, contentType = "application/octet-stream", cacheControl?: string): Promise<void> {
    const extra: Record<string, string> = { "content-type": contentType };
    if (cacheControl) extra["cache-control"] = cacheControl;
    const res = await this.send("PUT", key, {}, body, extra);
    if (!res.ok) throw new Error(`R2 PUT ${key}: ${res.status} ${await res.text()}`);
  }
  async get(key: string): Promise<Buffer | null> {
    const res = await this.send("GET", key);
    if (res.status === 404) return null;
    if (!res.ok) throw new Error(`R2 GET ${key}: ${res.status} ${await res.text()}`);
    return Buffer.from(await res.arrayBuffer());
  }
  async head(key: string): Promise<boolean> {
    const res = await this.send("HEAD", key);
    if (res.status === 404) return false;
    if (!res.ok) throw new Error(`R2 HEAD ${key}: ${res.status}`);
    return true;
  }
  async delete(key: string): Promise<void> {
    const res = await this.send("DELETE", key);
    if (!res.ok && res.status !== 404) throw new Error(`R2 DELETE ${key}: ${res.status} ${await res.text()}`);
  }
  /** Every key under a prefix, with its size. */
  async list(prefix: string): Promise<{ key: string; size: number }[]> {
    const out: { key: string; size: number }[] = []; let token: string | undefined;
    do {
      const q: Record<string, string> = { "list-type": "2", prefix, "max-keys": "1000" }; if (token) q["continuation-token"] = token;
      const res = await this.send("GET", "", q);
      if (!res.ok) throw new Error(`R2 LIST ${prefix}: ${res.status} ${await res.text()}`);
      const xml = await res.text();
      for (const m of xml.matchAll(/<Contents>([\s\S]*?)<\/Contents>/g)) {
        const key = /<Key>([\s\S]*?)<\/Key>/.exec(m[1])?.[1]; const size = /<Size>(\d+)<\/Size>/.exec(m[1])?.[1];
        if (key) out.push({ key: unxml(key), size: Number(size ?? 0) });
      }
      token = /<IsTruncated>true<\/IsTruncated>/.test(xml) ? unxml(/<NextContinuationToken>([\s\S]*?)<\/NextContinuationToken>/.exec(xml)?.[1] ?? "") : undefined;
    } while (token);
    return out;
  }
}
const unxml = (s: string) => s.replace(/&lt;/g, "<").replace(/&gt;/g, ">").replace(/&quot;/g, "\"").replace(/&apos;/g, "'").replace(/&amp;/g, "&");
