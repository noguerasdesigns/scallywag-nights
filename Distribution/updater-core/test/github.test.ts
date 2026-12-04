// GitHub Releases backend against a local stand-in for the GitHub API: packed publish, install through short-lived
// signed URLs that expire mid-download (and connections that drop), incremental update, rollback, prune, and a
// player token that cannot write.
import { test } from "node:test";
import * as assert from "node:assert/strict";
import * as crypto from "crypto";
import * as fs from "fs";
import * as http from "http";
import * as os from "os";
import * as path from "path";
import { generateKeyPair, LocalStore, prepareRelease, publishRelease, rollbackRelease, readSigned, Installer, Manifest, GitHubStore, GitHubSource, pruneGitHub, knownChunks, History, historyKey } from "../src";

const tmp = (n: string) => fs.mkdtempSync(path.join(os.tmpdir(), "gh-" + n + "-"));
const rnd = (n: number, seed: string) => { const out = Buffer.alloc(n); let h = crypto.createHash("sha256").update(seed).digest(); for (let i = 0; i < n; i += 32) { h.copy(out, i); h = crypto.createHash("sha256").update(h).digest(); } return out; };

type Asset = { id: number; name: string; size: number; data: Buffer };
type Rel = { id: number; tag_name: string; prerelease: boolean; assets: Asset[] };

function fakeGitHub(opts: { urlLifetimeMs: number; dropAfterBytes: number; bytesPerTick: number }) {
  const rels: Rel[] = []; let nextId = 1; let responses = 0;
  const stats = { expired: 0, ranged: 0, resumedRanges: 0, servedBytes: 0, writesByPlayer: 0 };
  const pub = (r: Rel) => ({ id: r.id, tag_name: r.tag_name, prerelease: r.prerelease, upload_url: "", assets: r.assets.slice(0, 30).map(a => ({ id: a.id, name: a.name, size: a.size, url: "" })) });
  const server = http.createServer(async (req, res) => {
    const u = new URL(req.url!, "http://x"); const auth = req.headers.authorization ?? "";
    const chunks: Buffer[] = []; for await (const c of req) chunks.push(c as Buffer); const body = Buffer.concat(chunks);
    const json = (code: number, o: unknown) => { res.writeHead(code, { "content-type": "application/json" }); res.end(JSON.stringify(o)); };
    let m: RegExpExecArray | null;
    if ((m = /^\/dl\/(\d+)$/.exec(u.pathname))) {
      if (Date.now() > Number(u.searchParams.get("exp"))) { stats.expired++; res.writeHead(403); return res.end("Request has expired"); }
      const a = rels.flatMap(r => r.assets).find(x => x.id === Number(m![1])); if (!a) return json(404, {});
      const rg = /bytes=(\d+)-(\d*)/.exec(req.headers.range ?? "");
      const start = rg ? Number(rg[1]) : 0, end = rg && rg[2] ? Number(rg[2]) : a.data.length - 1;
      if (rg) stats.ranged++;
      const slice = a.data.subarray(start, end + 1);
      res.writeHead(rg ? 206 : 200, { "content-length": slice.length });
      // slow, and the connection drops part-way through big ranges, like a flaky Wi-Fi link
      let sent = 0; const drop = opts.dropAfterBytes > 0 && slice.length > opts.dropAfterBytes * 2 && (++responses % 3 === 0) ? opts.dropAfterBytes : Infinity;
      const tick = () => {
        if (sent >= slice.length) return res.end();
        if (sent >= drop) { res.destroy(); return; }
        const n = Math.min(opts.bytesPerTick, slice.length - sent, drop - sent); res.write(slice.subarray(sent, sent + n)); sent += n; stats.servedBytes += n; setTimeout(tick, 1);
      };
      return tick();
    }
    // the repo was transferred from owner "old" to "o": GitHub answers the old API paths with a 301 to the new one
    if (u.pathname.startsWith("/repos/old/dist/")) { res.writeHead(301, { location: `http://${req.headers.host}${u.pathname.replace("/repos/old/dist/", "/repos/o/dist/")}${u.search}` }); return res.end(); }
    if (!auth.startsWith("Bearer ")) return json(401, { message: "Requires authentication" });
    const writer = auth === "Bearer publisher-token";
    const isWrite = req.method !== "GET";
    if (isWrite && !writer) { stats.writesByPlayer++; return json(403, { message: "Resource not accessible by integration" }); }
    if ((m = /^\/repos\/o\/dist\/releases\/tags\/(.+)$/.exec(u.pathname))) { const r = rels.find(x => x.tag_name === decodeURIComponent(m![1])); return r ? json(200, pub(r)) : json(404, {}); }
    if (u.pathname === "/repos/o/dist/releases" && req.method === "POST") { const b = JSON.parse(body.toString()); const r: Rel = { id: nextId++, tag_name: b.tag_name, prerelease: b.prerelease, assets: [] }; rels.push(r); return json(201, pub(r)); }
    if (u.pathname === "/repos/o/dist/releases" && req.method === "GET") { const page = Number(u.searchParams.get("page") ?? 1); return json(200, page === 1 ? rels.map(pub) : []); }
    if ((m = /^\/repos\/o\/dist\/releases\/(\d+)\/assets$/.exec(u.pathname))) {
      const r = rels.find(x => x.id === Number(m![1]))!;
      if (req.method === "POST") { const a: Asset = { id: nextId++, name: u.searchParams.get("name")!, size: body.length, data: body }; r.assets.push(a); return json(201, { id: a.id, name: a.name, size: a.size }); }
      const page = Number(u.searchParams.get("page") ?? 1), per = Number(u.searchParams.get("per_page") ?? 30);
      return json(200, r.assets.slice((page - 1) * per, page * per).map(a => ({ id: a.id, name: a.name, size: a.size })));
    }
    if ((m = /^\/repos\/o\/dist\/releases\/assets\/(\d+)$/.exec(u.pathname))) {
      const id = Number(m[1]);
      if (req.method === "DELETE") { for (const r of rels) r.assets = r.assets.filter(a => a.id !== id); res.writeHead(204); return res.end(); }
      if (!rels.some(r => r.assets.some(a => a.id === id))) return json(404, { message: "Not Found" });
      res.writeHead(302, { location: `http://127.0.0.1:${(server.address() as any).port}/dl/${id}?exp=${Date.now() + opts.urlLifetimeMs}` }); return res.end();
    }
    if ((m = /^\/repos\/o\/dist\/releases\/(\d+)$/.exec(u.pathname)) && req.method === "DELETE") { const i = rels.findIndex(r => r.id === Number(m![1])); rels.splice(i, 1); res.writeHead(204); return res.end(); }
    if (/^\/repos\/o\/dist\/git\/refs\/tags\//.test(u.pathname)) { res.writeHead(204); return res.end(); }
    json(404, { message: "Not Found " + u.pathname });
  });
  return new Promise<{ base: string; stats: typeof stats; rels: Rel[]; close: () => void }>(r => server.listen(0, "127.0.0.1", () => r({ base: `http://127.0.0.1:${(server.address() as any).port}`, stats, rels, close: () => server.close() })));
}

test("GitHub Releases: packed publish, install across expiring URLs and dropped connections, update, rollback, prune", async () => {
  const keys = generateKeyPair(); const trusted = [keys.publicKeyPem];
  const stagingDir = tmp("staging"), buildDir = tmp("build"), installDir = tmp("install");
  // signed URLs live 0.4 s, but the launcher assumes 4 min (like GitHub's ~5 min): it must recover from 403s
  const gh = await fakeGitHub({ urlLifetimeMs: 400, dropAfterBytes: 700_000, bytesPerTick: 12 * 1024 });
  const repo = { owner: "o", repo: "dist", apiBase: gh.base, uploadBase: gh.base };
  const remote = new GitHubStore(repo, "publisher-token"); const staging = new LocalStore(stagingDir);
  const source = new GitHubSource(repo, async () => "player-token");
  const inst = new Installer(installDir, "windows", trusted, source, () => {}, 3);
  try {
    const big = rnd(20 * 1024 * 1024, "w-data");
    const files = { "ScallywagNights.exe": rnd(400_000, "exe"), "ScallywagNights_Data/data.unity3d": big, "ScallywagNights_Data/boot.config": Buffer.from("v1") };
    const write = (f: Record<string, Buffer>) => { fs.rmSync(buildDir, { recursive: true, force: true }); for (const [k, v] of Object.entries(f)) { fs.mkdirSync(path.dirname(path.join(buildDir, k)), { recursive: true }); fs.writeFileSync(path.join(buildDir, k), v); } };
    write(files);
    await prepareRelease({ buildDir, platform: "windows", version: "0.1.0", launch: "ScallywagNights.exe", staging, existing: new Set(), previous: null, keys });
    // small packs so the test exercises several pack assets (production uses 1.5 GiB)
    const { MAX_PACK_BYTES } = require("../src/publish"); void MAX_PACK_BYTES;
    await publishRelease({ staging, remote, platform: "windows", version: "0.1.0", notes: "first", keys, trusted });
    const rel1 = gh.rels.find(r => r.tag_name === "game-0.1.0")!;
    assert.ok(rel1.prerelease && rel1.assets.some(a => a.name === "manifest-windows.json") && rel1.assets.some(a => a.name.startsWith("pack-windows-")));
    assert.ok(gh.rels.find(r => r.tag_name === "channels")!.assets.some(a => a.name === "latest-windows.json"));

    // a player token cannot publish
    await assert.rejects(new GitHubStore(repo, "player-token").put("news.json", Buffer.from("{}")));
    assert.equal(gh.stats.writesByPlayer > 0, true);

    const c = await inst.check(); assert.equal(c.action, "install");
    const t0 = Date.now(); await inst.installOrUpdate();
    assert.equal((await inst.state()).current, "0.1.0");
    assert.deepEqual(fs.readFileSync(path.join(installDir, "versions/0.1.0/ScallywagNights_Data/data.unity3d")), big);
    console.log(`install took ${Date.now() - t0} ms; expired-URL 403s: ${gh.stats.expired}; ranged requests: ${gh.stats.ranged}`);
    assert.ok(gh.stats.expired > 0, "signed URLs expired during the install and were renewed");
    assert.ok(gh.stats.ranged > 0);
    assert.ok(fs.readdirSync(path.join(installDir)).every(n => n !== ".cache"), "cache cleaned up");
    const fullBytes = gh.stats.servedBytes;

    // incremental update: 3 KB edit inside the 20 MB file + config change
    const big2 = Buffer.from(big); rnd(3000, "p").copy(big2, 9 * 1024 * 1024);
    write({ ...files, "ScallywagNights_Data/data.unity3d": big2, "ScallywagNights_Data/boot.config": Buffer.from("v2") });
    const prev = (await readSigned<Manifest>(remote, "releases/windows/0.1.0/manifest.json", trusted))!.payload;
    const p2 = await prepareRelease({ buildDir, platform: "windows", version: "0.2.0", launch: "ScallywagNights.exe", staging, existing: await knownChunks(remote, trusted), previous: prev, keys });
    await publishRelease({ staging, remote, platform: "windows", version: "0.2.0", notes: "fix", keys, trusted });
    const m2 = (await readSigned<Manifest>(remote, "releases/windows/0.2.0/manifest.json", trusted))!.payload;
    const reused = Object.values(m2.locations!).filter(l => l[0].startsWith("packs/game-0.1.0/")).length;
    assert.ok(reused > 5, "unchanged chunks point at the 0.1.0 packs");
    gh.stats.servedBytes = 0;
    await inst.installOrUpdate();
    assert.equal((await inst.state()).current, "0.2.0");
    assert.deepEqual(fs.readFileSync(path.join(installDir, "versions/0.2.0/ScallywagNights_Data/data.unity3d")), big2);
    console.log(`full install ${fullBytes} B, update ${gh.stats.servedBytes} B; predicted ${p2.diff.downloadBytes} B`);
    assert.ok(gh.stats.servedBytes < fullBytes / 4);

    // a launcher built before the repo moved (owner "old") still finds and downloads the release through the redirects
    const moved = new GitHubSource({ owner: "old", repo: "dist", apiBase: gh.base, uploadBase: gh.base }, async () => "player-token");
    const movedInst = new Installer(fs.mkdtempSync(path.join(os.tmpdir(), "ghmoved-")), "windows", trusted, moved, () => {}, 3);
    assert.equal((await movedInst.check()).latest.version, "0.2.0");
    await movedInst.installOrUpdate();
    assert.equal((await movedInst.state()).current, "0.2.0");
    assert.deepEqual(fs.readFileSync(path.join(movedInst.root, "versions/0.2.0/ScallywagNights_Data/data.unity3d")), big2);

    // rollback, then prune keeps both releases (live + previous)
    await rollbackRelease({ remote, platform: "windows", keys, trusted });
    assert.equal((await inst.check()).latest.version, "0.1.0");
    await inst.installOrUpdate(); assert.equal((await inst.state()).current, "0.1.0");
    const pr = await pruneGitHub({ remote, keys, trusted, dryRun: true }); assert.deepEqual(pr.deletedReleases, ["game-0.2.0"], "only the withdrawn release would be pruned");
    const hist = (await readSigned<History>(remote, historyKey, trusted))!.payload; assert.equal(hist.releases.length, 2);
  } finally { gh.close(); for (const d of [stagingDir, buildDir, installDir]) fs.rmSync(d, { recursive: true, force: true }); }
});
