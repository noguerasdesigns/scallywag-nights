// Smoke test of the bundled CLI against a local folder "bucket": keygen, prepare, publish, a second release, status, rollback.
const { execFileSync } = require("child_process"); const fs = require("fs"); const os = require("os"); const path = require("path");
const tool = path.join(__dirname, "../../../Tools/ReleaseTool/release-tool.cjs");
const home = fs.mkdtempSync(path.join(os.tmpdir(), "rt-home-")), bucket = fs.mkdtempSync(path.join(os.tmpdir(), "rt-bucket-")), build = fs.mkdtempSync(path.join(os.tmpdir(), "rt-build-"));
const run = (...a) => { const lines = execFileSync("node", [tool, ...a, "--config", home, "--remote", bucket], { encoding: "utf8" }).trim().split("\n").map(l => JSON.parse(l)); const r = lines.find(l => l.event === "result"); if (!r) throw new Error(JSON.stringify(lines)); return r; };
fs.mkdirSync(path.join(build, "Data")); fs.writeFileSync(path.join(build, "Game.exe"), Buffer.alloc(3e6, 7)); fs.writeFileSync(path.join(build, "Data/a.bin"), require("crypto").randomBytes(5e6));
const firstKey = run("keygen").keyId; console.log("keygen", firstKey);
if (run("keygen").keyId !== firstKey) throw new Error("keygen must keep the existing key");
// a missing private key is never replaced silently
fs.renameSync(path.join(home, "release-key.pem"), path.join(home, "release-key.pem.bak"));
let refused = false; try { run("keygen"); } catch { refused = true; }
if (!refused) throw new Error("keygen replaced a missing key without --new");
fs.renameSync(path.join(home, "release-key.pem.bak"), path.join(home, "release-key.pem"));
if (run("keygen").keyId !== firstKey) throw new Error("restored key has another id");
const p1 = run("prepare", "--platform", "windows", "--version", "0.1.0", "--build", build, "--launch", "Game.exe", "--title", "First"); console.log("prepare 0.1.0", p1.installSize, p1.updateDownloadBytes);
console.log("publish", run("publish", "--platform", "windows", "--version", "0.1.0", "--notes", "hi").uploadedChunks);
fs.writeFileSync(path.join(build, "Data/b.txt"), "new file");
const p2 = run("prepare", "--platform", "windows", "--version", "0.2.0", "--build", build, "--launch", "Game.exe"); console.log("prepare 0.2.0 added", p2.added, "update bytes", p2.updateDownloadBytes);
if (p2.updateDownloadBytes > 1000) throw new Error("update should be tiny");
run("publish", "--platform", "windows", "--version", "0.2.0");
const st = run("status"); console.log("live", st.channels.windows.version, "history", st.history.releases.map(r => r.version + ":" + r.status).join(" "));
console.log("rollback ->", run("rollback", "--platform", "windows").channel.version);
// launcher: the signed record lists the SHA-512 of the installer and the update files (what launchers check before
// installing a self-update); a record signed with another key, or a tampered file, does not verify
const feed = fs.mkdtempSync(path.join(os.tmpdir(), "rt-feed-"));
fs.writeFileSync(path.join(feed, "Launcher-1.2.0-windows.exe"), Buffer.alloc(4000, 3)); fs.writeFileSync(path.join(feed, "latest.yml"), "version: 1.2.0\n");
run("launcher", "--platform", "windows", "--version", "1.2.0", "--file", path.join(feed, "Launcher-1.2.0-windows.exe"), "--feed-dir", feed);
const rec = JSON.parse(fs.readFileSync(path.join(bucket, "launcher/windows/latest.json"), "utf8"));
const { verify } = require("../../updater-core/build/src/signing.js");
const pub = fs.readFileSync(path.join(home, "release-key.pub.pem"), "utf8");
const doc = verify(rec, [pub]);
const sha = require("crypto").createHash("sha512").update(fs.readFileSync(path.join(feed, "Launcher-1.2.0-windows.exe"))).digest("base64");
if (doc.version !== "1.2.0" || !doc.files.some(f => f.sha512 === sha)) throw new Error("launcher record does not list the installer");
const other = require("../../updater-core/build/src/signing.js").generateKeyPair();
let rejected = false; try { verify(rec, [other.publicKeyPem]); } catch { rejected = true; }
if (!rejected) throw new Error("record verified with a foreign key");
console.log("launcher record signed, lists", doc.files.map(f => f.name).join(", "));
console.log("OK");
