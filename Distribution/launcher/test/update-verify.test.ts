// Launcher self-update verification: only an update listed in a record signed with the release key is accepted.
import { test } from "node:test";
import * as assert from "node:assert/strict";
import * as crypto from "crypto";
import * as fs from "fs";
import * as os from "os";
import * as path from "path";
import { checkLauncherUpdate } from "../src/main/update-verify";
import { generateKeyPair, sign } from "../../updater-core/src/signing";

const dir = fs.mkdtempSync(path.join(os.tmpdir(), "luv-"));
const file = path.join(dir, "Scallywag-Nights-Launcher-1.0.2-windows.exe");
fs.writeFileSync(file, crypto.randomBytes(300000));
const sha = (f: string) => crypto.createHash("sha512").update(fs.readFileSync(f)).digest("base64");
const release = generateKeyPair(), attacker = generateKeyPair();
const record = (o: Partial<{ version: string; platform: string; sha: string; size: number }> = {}) =>
  ({ platform: o.platform ?? "windows", version: o.version ?? "1.0.2", files: [{ name: path.basename(file), size: o.size ?? fs.statSync(file).size, sha512: o.sha ?? sha(file) }] });
const check = (rec: unknown, f = file, version = "1.0.2", keys = [release.publicKeyPem]) =>
  checkLauncherUpdate({ record: rec, trustedKeys: keys, platform: "windows", version, downloadedFile: f });

test("accepts the update listed in a record signed with the release key", async () => {
  assert.deepEqual(await check(sign(record(), release.privateKeyPem, release.publicKeyPem)), { ok: true });
});
test("rejects a missing record", async () => {
  assert.equal((await check(null)).ok, false);
});
test("rejects a record signed with another key (someone who can edit the GitHub release)", async () => {
  assert.equal((await check(sign(record(), attacker.privateKeyPem, attacker.publicKeyPem))).ok, false);
});
test("rejects a signed record whose contents were edited afterwards", async () => {
  const doc = sign(record(), release.privateKeyPem, release.publicKeyPem) as any;
  doc.payload.files[0].sha512 = sha(file).replace(/^./, c => (c === "A" ? "B" : "A"));
  assert.equal((await check(doc)).ok, false);
});
test("rejects a replaced or tampered installer", async () => {
  const other = path.join(dir, "evil.exe"); fs.writeFileSync(other, crypto.randomBytes(300000));
  assert.equal((await check(sign(record(), release.privateKeyPem, release.publicKeyPem), other)).ok, false);
  const t = path.join(dir, "tampered.exe"); const b = fs.readFileSync(file); b[1000] ^= 1; fs.writeFileSync(t, b);
  assert.equal((await check(sign(record(), release.privateKeyPem, release.publicKeyPem), t)).ok, false);
});
test("rejects a record for another version or platform", async () => {
  assert.equal((await check(sign(record({ version: "1.0.1" }), release.privateKeyPem, release.publicKeyPem))).ok, false);
  assert.equal((await check(sign(record({ platform: "mac" }), release.privateKeyPem, release.publicKeyPem))).ok, false);
});
test("rejects everything when the launcher has no release key", async () => {
  assert.equal((await check(sign(record(), release.privateKeyPem, release.publicKeyPem), file, "1.0.2", [])).ok, false);
});
