// Smoke test of the bundled CLI against a local folder "bucket": keygen, prepare, publish, a second release, status, rollback.
const { execFileSync } = require("child_process"); const fs = require("fs"); const os = require("os"); const path = require("path");
const tool = path.join(__dirname, "../../../Tools/ReleaseTool/release-tool.cjs");
const home = fs.mkdtempSync(path.join(os.tmpdir(), "rt-home-")), bucket = fs.mkdtempSync(path.join(os.tmpdir(), "rt-bucket-")), build = fs.mkdtempSync(path.join(os.tmpdir(), "rt-build-"));
const run = (...a) => { const lines = execFileSync("node", [tool, ...a, "--config", home, "--remote", bucket], { encoding: "utf8" }).trim().split("\n").map(l => JSON.parse(l)); const r = lines.find(l => l.event === "result"); if (!r) throw new Error(JSON.stringify(lines)); return r; };
fs.mkdirSync(path.join(build, "Data")); fs.writeFileSync(path.join(build, "Game.exe"), Buffer.alloc(3e6, 7)); fs.writeFileSync(path.join(build, "Data/a.bin"), require("crypto").randomBytes(5e6));
console.log("keygen", run("keygen").keyId);
const p1 = run("prepare", "--platform", "windows", "--version", "0.1.0", "--build", build, "--launch", "Game.exe", "--title", "First"); console.log("prepare 0.1.0", p1.installSize, p1.updateDownloadBytes);
console.log("publish", run("publish", "--platform", "windows", "--version", "0.1.0", "--notes", "hi").uploadedChunks);
fs.writeFileSync(path.join(build, "Data/b.txt"), "new file");
const p2 = run("prepare", "--platform", "windows", "--version", "0.2.0", "--build", build, "--launch", "Game.exe"); console.log("prepare 0.2.0 added", p2.added, "update bytes", p2.updateDownloadBytes);
if (p2.updateDownloadBytes > 1000) throw new Error("update should be tiny");
run("publish", "--platform", "windows", "--version", "0.2.0");
const st = run("status"); console.log("live", st.channels.windows.version, "history", st.history.releases.map(r => r.version + ":" + r.status).join(" "));
console.log("rollback ->", run("rollback", "--platform", "windows").channel.version);
console.log("OK");
