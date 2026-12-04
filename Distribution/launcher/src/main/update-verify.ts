// Launcher self-update verification. The release tool publishes launcher/<platform>/latest.json in the channels
// release: { platform, version, files: [{ name, size, sha512 }] }, signed (Ed25519) with the release key whose public
// half is compiled into the launcher. A downloaded update may be installed only when that record verifies against a
// trusted key, is for this platform and the version electron-updater downloaded, and lists the downloaded file's
// SHA-512 and size. Anything else (no record, a record signed with another key, an edited record, a replaced or
// tampered installer, a different version) is rejected.
import * as crypto from "crypto";
import * as fs from "fs";
import { verify, SignedDocument } from "../../../updater-core/src/signing";

export type LauncherRecord = { platform: string; version: string; files?: { name: string; size: number; sha512: string }[] };

export async function checkLauncherUpdate(o: {
  record: unknown; trustedKeys: string[]; platform: string; version: string; downloadedFile: string;
}): Promise<{ ok: true } | { ok: false; reason: string }> {
  if (!o.trustedKeys.length) return { ok: false, reason: "this launcher has no release key" };
  if (!o.record) return { ok: false, reason: "no signed release record" };
  let rec: LauncherRecord;
  try { rec = verify<LauncherRecord>(o.record as SignedDocument<LauncherRecord>, o.trustedKeys); }
  catch { return { ok: false, reason: "the release record is not signed with the release key" }; }
  if (rec.platform !== o.platform) return { ok: false, reason: `record is for ${rec.platform}` };
  if (rec.version !== o.version) return { ok: false, reason: `record is for ${rec.version}, the download is ${o.version}` };
  if (!rec.files?.length) return { ok: false, reason: "record lists no files" };
  let bytes: Buffer;
  try { bytes = await fs.promises.readFile(o.downloadedFile); } catch { return { ok: false, reason: "downloaded file missing" }; }
  const sha = crypto.createHash("sha512").update(bytes).digest("base64");
  return rec.files.some(f => f.sha512 === sha && f.size === bytes.length) ? { ok: true } : { ok: false, reason: "the downloaded file does not match the signed record" };
}
