// Release signing: Ed25519 over the canonical JSON of a payload.
// A signed document on the wire looks like { "payload": {...}, "signature": "<base64>", "keyId": "<id>" }.
// The launcher carries the public key; only the release machine has the private key.
import * as crypto from "crypto";

/** JSON with object keys sorted at every level, no whitespace: the exact bytes that are signed. */
export function canonicalJson(value: unknown): string {
  return JSON.stringify(sortKeys(value));
}
function sortKeys(v: unknown): unknown {
  if (Array.isArray(v)) return v.map(sortKeys);
  if (v && typeof v === "object") {
    const out: Record<string, unknown> = {};
    for (const k of Object.keys(v as object).sort()) {
      const x = (v as Record<string, unknown>)[k];
      if (x !== undefined) out[k] = sortKeys(x);
    }
    return out;
  }
  return v;
}

export interface SignedDocument<T> { payload: T; signature: string; keyId: string }

export interface KeyPairPem { publicKeyPem: string; privateKeyPem: string; keyId: string }

export function generateKeyPair(): KeyPairPem {
  const { publicKey, privateKey } = crypto.generateKeyPairSync("ed25519");
  const publicKeyPem = publicKey.export({ type: "spki", format: "pem" }).toString();
  const privateKeyPem = privateKey.export({ type: "pkcs8", format: "pem" }).toString();
  return { publicKeyPem, privateKeyPem, keyId: keyIdOf(publicKeyPem) };
}

/** A short stable id for a public key (first 16 hex chars of the SHA-256 of its DER). */
export function keyIdOf(publicKeyPem: string): string {
  const der = crypto.createPublicKey(publicKeyPem).export({ type: "spki", format: "der" });
  return crypto.createHash("sha256").update(der).digest("hex").slice(0, 16);
}

export function sign<T>(payload: T, privateKeyPem: string, publicKeyPem: string): SignedDocument<T> {
  const data = Buffer.from(canonicalJson(payload), "utf8");
  const signature = crypto.sign(null, data, crypto.createPrivateKey(privateKeyPem)).toString("base64");
  return { payload, signature, keyId: keyIdOf(publicKeyPem) };
}

export class SignatureError extends Error {}

/** Verifies against any of the trusted public keys (so a key can be rotated). Throws SignatureError if none match. */
export function verify<T>(doc: SignedDocument<T>, trustedPublicKeysPem: string[]): T {
  if (!doc || typeof doc !== "object" || !doc.payload || typeof doc.signature !== "string") throw new SignatureError("not a signed document");
  const data = Buffer.from(canonicalJson(doc.payload), "utf8");
  const sig = Buffer.from(doc.signature, "base64");
  for (const pem of trustedPublicKeysPem) {
    try {
      if (crypto.verify(null, data, crypto.createPublicKey(pem), sig)) return doc.payload;
    } catch { /* try the next key */ }
  }
  throw new SignatureError("signature does not match any trusted release key");
}
