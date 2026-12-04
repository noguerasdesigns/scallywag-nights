// End-to-end: publish a release from a fake build, install it over HTTP, publish a small update, update incrementally,
// then corrupt / interrupt / roll back / tamper and check the installer copes with each.
import { test } from "node:test";
import * as assert from "node:assert/strict";
import * as crypto from "crypto";
import * as fs from "fs";
import * as http from "http";
import * as os from "os";
import * as path from "path";
import {
  generateKeyPair, LocalStore, prepareRelease, publishRelease, rollbackRelease, pruneReleases, knownChunks, readSigned,
  Installer, Manifest, Progress, channelKey, historyKey, History, sign, SignatureError, cutPoint, MIN_CHUNK, MAX_CHUNK, compareVersions,
} from "../src";

const tmp = (n: string) => fs.mkdtempSync(path.join(os.tmpdir(), "sn-" + n + "-"));
const rnd = (n: number, seed: string) => { const out = Buffer.alloc(n); let h = crypto.createHash("sha256").update(seed).digest(); for (let i = 0; i < n; i += 32) { h.copy(out, i); h = crypto.createHash("sha256").update(h).digest(); } return out; };

function writeBuild(dir: string, files: Record<string, Buffer>, exec: string[] = []) {
  fs.rmSync(dir, { recursive: true, force: true });
  for (const [rel, data] of Object.entries(files)) { const p = path.join(dir, rel); fs.mkdirSync(path.dirname(p), { recursive: true }); fs.writeFileSync(p, data); if (exec.includes(rel)) fs.chmodSync(p, 0o755); }
}

/** A tiny bucket server with Range support and per-test request accounting; `deny` simulates a revoked playtester. */
function serve(root: string) {
  const stats = { bytes: 0, requests: 0 }; let deny = false; let cutAfter = -1;
  const server = http.createServer((req, res) => {
    const key = decodeURIComponent((req.url ?? "/").slice(1).split("?")[0]);
    if (deny) { res.writeHead(403); res.end(); return; }
    const p = path.join(root, ...key.split("/"));
    if (!fs.existsSync(p)) { res.writeHead(404); res.end(); return; }
    const data = fs.readFileSync(p); stats.requests++;
    const m = /bytes=(\d+)-/.exec(req.headers.range ?? "");
    const start = m ? Number(m[1]) : 0; const body = data.subarray(start);
    res.writeHead(m ? 206 : 200, { "content-length": body.length });
    if (cutAfter >= 0 && key.startsWith("chunks/") && body.length > 1000) { const n = Math.min(cutAfter, body.length - 1); stats.bytes += n; res.write(body.subarray(0, n)); res.destroy(); return; }   // simulate a dropped connection
    stats.bytes += body.length; res.end(body);
  });
  return new Promise<{ url: string; stats: typeof stats; close: () => void; setDeny: (d: boolean) => void; setCut: (n: number) => void }>(r => server.listen(0, "127.0.0.1", () => {
    const port = (server.address() as any).port;
    r({ url: `http://127.0.0.1:${port}`, stats, close: () => server.close(), setDeny: d => { deny = d; }, setCut: n => { cutAfter = n; } });
  }));
}

test("chunk boundaries are content-defined and bounded", () => {
  const a = rnd(20 * 1024 * 1024, "a");
  let off = 0; const cuts: number[] = [];
  while (off < a.length) { const n = cutPoint(a, off, a.length - off); assert.ok(n >= Math.min(MIN_CHUNK, a.length - off) && n <= MAX_CHUNK); cuts.push(off += n); }
  // insert 1000 bytes near the front: later boundaries shift by exactly 1000
  const b = Buffer.concat([a.subarray(0, 100000), rnd(1000, "ins"), a.subarray(100000)]);
  off = 0; const cutsB: number[] = []; while (off < b.length) cutsB.push(off += cutPoint(b, off, b.length - off));
  const shifted = new Set(cutsB.map(c => c - 1000)); const shared = cuts.filter(c => shifted.has(c)).length;
  assert.ok(shared >= cuts.length - 2, `most boundaries survive an insertion (${shared}/${cuts.length})`);
});

test("versions compare numerically", () => {
  assert.equal(compareVersions("0.10.0", "0.9.9"), 1); assert.equal(compareVersions("1.0.0-rc1", "1.0.0"), -1); assert.equal(compareVersions("1.2", "1.2.0"), 0);
});

test("full release cycle: install, incremental update, resume, repair, rollback, tamper, revoke, prune", async () => {
  const keys = generateKeyPair(); const trusted = [keys.publicKeyPem];
  const bucketDir = tmp("bucket"), stagingDir = tmp("staging"), buildDir = tmp("build"), installDir = tmp("install");
  const remote = new LocalStore(bucketDir), staging = new LocalStore(stagingDir);
  const srv = await serve(bucketDir);
  const source = { resolve: async (keys: string[]) => Object.fromEntries(keys.map(k => [k, `${srv.url}/${k}`])) };
  const phases: Progress[] = [];
  const inst = new Installer(installDir, "mac", trusted, source, p => phases.push(p), 4);
  try {
    // ---- v0.1.0: a big data file, a medium one, small configs, an executable and a symlink
    const big = rnd(24 * 1024 * 1024, "data"), level = rnd(6 * 1024 * 1024, "level");
    const v1 = { "Game.app/Contents/MacOS/Game": rnd(300000, "exe"), "Game.app/Contents/Resources/Data/data.unity3d": big, "Game.app/Contents/Resources/Data/level1": level, "Game.app/Contents/Info.plist": Buffer.from("<plist>0.1.0</plist>") };
    writeBuild(buildDir, v1, ["Game.app/Contents/MacOS/Game"]);
    fs.symlinkSync("MacOS/Game", path.join(buildDir, "Game.app/Contents/Current"));
    const p1 = await prepareRelease({ buildDir, platform: "mac", version: "0.1.0", title: "First", launch: "Game.app", staging, existing: new Set(), previous: null, keys });
    assert.equal(p1.diff.added.length, 4);
    await publishRelease({ staging, remote, platform: "mac", version: "0.1.0", notes: "hello", keys, trusted });

    const c1 = await inst.check(); assert.equal(c1.action, "install"); assert.equal(c1.latest.version, "0.1.0");
    await inst.installOrUpdate();
    const fullBytes = srv.stats.bytes;
    assert.equal((await inst.state()).current, "0.1.0");
    const exe = path.join(installDir, "versions/0.1.0/Game.app/Contents/MacOS/Game");
    if (process.platform !== "win32") assert.ok((fs.statSync(exe).mode & 0o111) !== 0, "exec bit kept");   // Windows has no exec bit
    assert.equal(fs.readlinkSync(path.join(installDir, "versions/0.1.0/Game.app/Contents/Current")).replace(/\\/g, "/"), "MacOS/Game");
    assert.equal(await inst.launchTarget(), path.join(installDir, "versions/0.1.0/Game.app"));
    assert.equal((await inst.check()).action, "play");

    // ---- v0.2.0: a small edit in the middle of the big file, one config changed, a new small file
    const big2 = Buffer.from(big); rnd(5000, "patch").copy(big2, 12 * 1024 * 1024);
    const v2 = { ...v1, "Game.app/Contents/Resources/Data/data.unity3d": big2, "Game.app/Contents/Info.plist": Buffer.from("<plist>0.2.0</plist>"), "Game.app/Contents/Resources/Data/new.txt": Buffer.from("new") };
    writeBuild(buildDir, v2, ["Game.app/Contents/MacOS/Game"]); fs.symlinkSync("MacOS/Game", path.join(buildDir, "Game.app/Contents/Current"));
    const prevManifest = (await readSigned<Manifest>(remote, "releases/mac/0.1.0/manifest.json", trusted))!.payload;
    const p2 = await prepareRelease({ buildDir, platform: "mac", version: "0.2.0", title: "Patch", launch: "Game.app", staging, existing: await knownChunks(remote, trusted), previous: prevManifest, keys });
    assert.deepEqual(p2.diff.modified.sort(), ["Game.app/Contents/Info.plist", "Game.app/Contents/Resources/Data/data.unity3d"]);
    assert.deepEqual(p2.diff.added, ["Game.app/Contents/Resources/Data/new.txt"]);
    assert.ok(p2.diff.downloadBytes < p2.diff.fullDownloadBytes / 4, `update ${p2.diff.downloadBytes} vs full ${p2.diff.fullDownloadBytes}`);
    await publishRelease({ staging, remote, platform: "mac", version: "0.2.0", notes: "fixes", keys, trusted });

    // interrupted download: the connection drops mid-chunk on the first try, the retry resumes with a Range request
    srv.stats.bytes = 0; srv.setCut(3000);
    const c2 = await inst.check(); assert.equal(c2.action, "update");
    const running = inst.installOrUpdate();
    setTimeout(() => srv.setCut(-1), 300);
    await running;
    const updateBytes = srv.stats.bytes;
    assert.equal((await inst.state()).current, "0.2.0"); assert.equal((await inst.state()).previous, "0.1.0");
    assert.ok(updateBytes < fullBytes / 3, `incremental download ${updateBytes} B vs full install ${fullBytes} B`);
    assert.deepEqual(fs.readFileSync(path.join(installDir, "versions/0.2.0/Game.app/Contents/Resources/Data/data.unity3d")), big2);
    console.log(`full install ${fullBytes} B, update ${updateBytes} B (${(100 * updateBytes / fullBytes).toFixed(1)}%)`);

    // the old version is still on disk for a local rollback; nothing older
    assert.ok(fs.existsSync(path.join(installDir, "versions/0.1.0")));

    // corruption: damage one file and delete another; verify finds both, repair downloads only what it needs
    const lvl = path.join(installDir, "versions/0.2.0/Game.app/Contents/Resources/Data/level1");
    const d = fs.readFileSync(lvl); d[1234] ^= 0xff; fs.writeFileSync(lvl, d);
    fs.rmSync(path.join(installDir, "versions/0.2.0/Game.app/Contents/Info.plist"));
    const v = await inst.verifyInstall(); assert.deepEqual(v.bad.sort(), ["Game.app/Contents/Info.plist", "Game.app/Contents/Resources/Data/level1"]);
    srv.stats.bytes = 0; await inst.repair();
    assert.equal((await inst.verifyInstall()).bad.length, 0);
    assert.ok(srv.stats.bytes < level.length + 100000, "repair fetched only the damaged files' chunks");

    // publisher rollback: 0.2.0 withdrawn, launchers go back to 0.1.0 (switches locally, no download)
    await rollbackRelease({ remote, platform: "mac", keys, trusted });
    const hist = (await readSigned<History>(remote, historyKey, trusted))!.payload;
    assert.equal(hist.releases.find(r => r.version === "0.2.0")!.status, "withdrawn");
    srv.stats.bytes = 0; const c3 = await inst.check(); assert.equal(c3.latest.version, "0.1.0"); assert.equal(c3.action, "update");
    await inst.installOrUpdate(); assert.equal((await inst.state()).current, "0.1.0");
    assert.ok(srv.stats.bytes < 10000, "rollback to the version kept on disk needs no game download");

    // the archived pointer for 0.2.0 is a valid signed document (the website serves these for an emergency rollback)
    const arch = JSON.parse(fs.readFileSync(path.join(bucketDir, "channels/mac/archive/0.2.0.json"), "utf8"));
    assert.equal(arch.payload.version, "0.2.0");

    // a tampered channel pointer is rejected
    const chRaw = JSON.parse(fs.readFileSync(path.join(bucketDir, channelKey("mac")), "utf8")); chRaw.payload.version = "9.9.9";
    fs.writeFileSync(path.join(bucketDir, channelKey("mac")), JSON.stringify(chRaw));
    await assert.rejects(inst.check(), SignatureError);
    // signed by another key: rejected too
    const evil = generateKeyPair(); fs.writeFileSync(path.join(bucketDir, channelKey("mac")), JSON.stringify(sign(chRaw.payload, evil.privateKeyPem, evil.publicKeyPem)));
    await assert.rejects(inst.check(), SignatureError);
    await rollbackRelease({ remote, platform: "mac", toVersion: "0.1.0", keys, trusted }).catch(() => {});

    // revoked access: the server refuses, the installed game is untouched
    srv.setDeny(true); await assert.rejects(inst.check()); srv.setDeny(false);
    assert.ok(await inst.launchTarget());

    // prune keeps live + previous, removes unreferenced chunks
    const pr = await pruneReleases({ remote, keys, trusted, dryRun: true });
    assert.ok(Array.isArray(pr.deletedReleases));

    // uninstall leaves nothing behind
    await inst.uninstall(); assert.ok(!fs.existsSync(path.join(installDir, "versions")));
    assert.ok(phases.some(p => p.phase === "downloading" && p.totalBytes > 0));
  } finally { srv.close(); for (const d of [bucketDir, stagingDir, buildDir, installDir]) fs.rmSync(d, { recursive: true, force: true }); }
});

test("pause and resume keeps downloaded chunks", async () => {
  const keys = generateKeyPair(); const trusted = [keys.publicKeyPem];
  const bucketDir = tmp("b2"), stagingDir = tmp("s2"), buildDir = tmp("bd2"), installDir = tmp("i2");
  const remote = new LocalStore(bucketDir), staging = new LocalStore(stagingDir); const srv = await serve(bucketDir);
  const source = { resolve: async (k: string[]) => Object.fromEntries(k.map(x => [x, `${srv.url}/${x}`])) };
  try {
    writeBuild(buildDir, { "G.exe": rnd(40 * 1024 * 1024, "w") });
    await prepareRelease({ buildDir, platform: "windows", version: "1.0.0", launch: "G.exe", staging, existing: new Set(), previous: null, keys });
    await publishRelease({ staging, remote, platform: "windows", version: "1.0.0", keys, trusted });
    let paused = false;
    const inst: Installer = new Installer(installDir, "windows", trusted, source, p => { if (!paused && p.phase === "downloading" && p.doneBytes > 8 * 1024 * 1024) { paused = true; inst.pause(); } }, 1);
    await assert.rejects(inst.installOrUpdate(), /paused/);
    assert.equal((await inst.state()).current, undefined, "nothing switched while paused");
    const first = srv.stats.bytes; srv.stats.bytes = 0;
    await inst.installOrUpdate();
    assert.equal((await inst.state()).current, "1.0.0");
    assert.ok(srv.stats.bytes < 40 * 1024 * 1024 + 1e6 - first + 4 * 1024 * 1024, "resume did not start from zero");
  } finally { srv.close(); for (const d of [bucketDir, stagingDir, buildDir, installDir]) fs.rmSync(d, { recursive: true, force: true }); }
});
