// Scallywag Nights release tool. The Unity Release Manager runs this (bundled as Tools/ReleaseTool/release-tool.cjs)
// with the system Node. Every line it prints on stdout is one JSON event: {"event":"log"|"progress"|"result"|"error",...}.
//
//   keygen                                  create the release signing key (once) and print the public key
//   status                                  published releases (history + live channel per platform)
//   prepare  --platform mac|windows --version 0.2.0 --build <dir> --launch <relative path> [--title T]
//            scans the build, writes new chunks + the signed manifest to staging, reports file changes and sizes
//   publish  --platform P --version V [--notes-file F]   uploads the prepared release and moves the channel to it
//   rollback --platform P [--to V]          withdraws the live release, the channel points back
//   prune    [--keep-archived N] [--dry-run]
//   launcher --platform P --version V --file <installer> [--feed <latest.yml>]   publishes a launcher build
//
// Configuration folder (default /Volumes/ND Mobile/.scallywag-release, or --config / SN_RELEASE_HOME):
//   release-key.pem        Ed25519 private key (never leaves this machine; back it up)
//   release-key.pub.pem    public key (compiled into the launcher)
//   r2.env                 R2_ACCOUNT_ID, R2_BUCKET, R2_ACCESS_KEY_ID, R2_SECRET_ACCESS_KEY
//   staging/               prepared releases waiting for approval
// For local testing, --remote <folder> uses a folder instead of R2.
import * as fs from "fs";
import * as path from "path";
import {
  generateKeyPair, keyIdOf, KeyPairPem, LocalStore, S3Store, S3Client, r2Config, Store, Platform, Manifest, History, Channel,
  prepareRelease, publishRelease, rollbackRelease, pruneReleases, knownChunks, readSigned, historyKey, channelKey, manifestKey, diffManifests,
  GitHubStore, pruneGitHub, sign,
} from "../../updater-core/src";
import { execFileSync } from "child_process";

const out = (o: Record<string, unknown>) => process.stdout.write(JSON.stringify(o) + "\n");
const log = (message: string) => out({ event: "log", message });

function args() {
  const a = process.argv.slice(2); const cmd = a.shift() ?? "help"; const o: Record<string, string> = {};
  for (let i = 0; i < a.length; i++) if (a[i].startsWith("--")) { const k = a[i].slice(2); o[k] = a[i + 1] && !a[i + 1].startsWith("--") ? a[++i] : "true"; }
  return { cmd, o };
}

function home(o: Record<string, string>) { return o.config ?? process.env.SN_RELEASE_HOME ?? "/Volumes/ND Mobile/.scallywag-release"; }

function loadKeys(dir: string): KeyPairPem {
  const priv = path.join(dir, "release-key.pem"), pub = path.join(dir, "release-key.pub.pem");
  if (!fs.existsSync(priv) || !fs.existsSync(pub)) throw new Error(`No release key in ${dir}. Run "keygen" first.`);
  const publicKeyPem = fs.readFileSync(pub, "utf8");
  return { privateKeyPem: fs.readFileSync(priv, "utf8"), publicKeyPem, keyId: keyIdOf(publicKeyPem) };
}

function readEnv(file: string): Record<string, string> {
  const env: Record<string, string> = {};
  if (fs.existsSync(file)) for (const line of fs.readFileSync(file, "utf8").split(/\r?\n/)) { const m = /^\s*([A-Z0-9_]+)\s*=\s*(.*?)\s*$/.exec(line); if (m) env[m[1]] = m[2].replace(/^["']|["']$/g, ""); }
  return env;
}

/** A GitHub token: GITHUB_TOKEN (env or github.env), else the GitHub CLI's own sign-in (`gh auth token`). */
function githubToken(o: Record<string, string>): string {
  const env = { ...readEnv(path.join(home(o), "github.env")), ...process.env } as Record<string, string>;
  if (env.GITHUB_TOKEN) return env.GITHUB_TOKEN;
  for (const gh of ["gh", "/opt/homebrew/bin/gh", "/usr/local/bin/gh"]) {
    try { const t = execFileSync(gh, ["auth", "token"], { encoding: "utf8", stdio: ["ignore", "pipe", "ignore"] }).trim(); if (t) return t; } catch { }
  }
  throw new Error("No GitHub token: sign in with the GitHub CLI (gh auth login) or put GITHUB_TOKEN in " + path.join(home(o), "github.env"));
}

function githubRepo(o: Record<string, string>): string | null {
  const env = { ...readEnv(path.join(home(o), "github.env")), ...process.env } as Record<string, string>;
  return o.github ?? env.GITHUB_REPO ?? null;
}

function remote(o: Record<string, string>): Store {
  if (o.remote) return new LocalStore(o.remote);
  const gh = githubRepo(o);
  if (gh && o.r2 !== "true") { const [owner, repo] = gh.split("/"); return new GitHubStore({ owner, repo }, githubToken(o)); }
  const env = { ...readEnv(path.join(home(o), "r2.env")), ...process.env } as Record<string, string>;
  const need = ["R2_ACCOUNT_ID", "R2_BUCKET", "R2_ACCESS_KEY_ID", "R2_SECRET_ACCESS_KEY"].filter(k => !env[k]);
  if (need.length) throw new Error(`R2 is not configured: ${need.join(", ")} missing in ${path.join(home(o), "r2.env")}`);
  return new S3Store(new S3Client(r2Config(env.R2_ACCOUNT_ID, env.R2_BUCKET, env.R2_ACCESS_KEY_ID, env.R2_SECRET_ACCESS_KEY)));
}

const platformOf = (o: Record<string, string>): Platform => {
  if (o.platform !== "mac" && o.platform !== "windows") throw new Error("--platform must be mac or windows"); return o.platform;
};

async function main() {
  const { cmd, o } = args();
  const dir = home(o);
  switch (cmd) {
    case "keygen": {
      fs.mkdirSync(dir, { recursive: true, mode: 0o700 });
      const priv = path.join(dir, "release-key.pem"), pub = path.join(dir, "release-key.pub.pem");
      // never replace a lost key silently: launchers only trust the existing public key, so a new key would make every
      // future release unusable for them. If the public key is here but the private key is not, restore the backup.
      if (!fs.existsSync(priv) && fs.existsSync(pub) && o.new !== "true")
        throw new Error(`The release signing key ${priv} is missing but its public key is still in ${dir}. Restore release-key.pem from your backup (see SCALLYWAG_DISTRIBUTION_PROGRESS.md). Only if the key is truly lost, run keygen --new and ship a new launcher.`);
      if (!fs.existsSync(priv) && fs.existsSync(pub)) fs.renameSync(pub, pub + ".replaced-" + Date.now());
      if (!fs.existsSync(priv)) {
        const k = generateKeyPair(); fs.writeFileSync(priv, k.privateKeyPem, { mode: 0o600 }); fs.writeFileSync(pub, k.publicKeyPem);
        log("Created a new release signing key. Back up " + priv + ": without it you cannot publish updates existing launchers trust.");
      }
      const publicKeyPem = fs.readFileSync(pub, "utf8");
      out({ event: "result", publicKeyPem, keyId: keyIdOf(publicKeyPem), path: pub });
      return;
    }
    case "status": {
      const keys = loadKeys(dir); const r = remote(o); const trusted = [keys.publicKeyPem];
      const history = (await readSigned<History>(r, historyKey, trusted))?.payload ?? null;
      const channels: Record<string, Channel | null> = {};
      for (const p of ["mac", "windows"] as Platform[]) channels[p] = (await readSigned<Channel>(r, channelKey(p), trusted))?.payload ?? null;
      let storageBytes = 0; try { storageBytes = (await r.list("")).reduce((a, e) => a + e.size, 0); } catch { }
      const staged = fs.existsSync(path.join(dir, "staging", "releases")) ? (await new LocalStore(path.join(dir, "staging")).list("releases/")).map(e => e.key) : [];
      out({ event: "result", remote: r.name, channels, history, storageBytes, staged });
      return;
    }
    case "prepare": {
      const keys = loadKeys(dir); const platform = platformOf(o); const trusted = [keys.publicKeyPem];
      if (!o.version || !o.build || !o.launch) throw new Error("prepare needs --version, --build and --launch");
      const r = remote(o); const staging = new LocalStore(path.join(dir, "staging"));
      const live = (await readSigned<Channel>(r, channelKey(platform), trusted))?.payload ?? null;
      const previous = live ? (await readSigned<Manifest>(r, live.manifestKey, trusted))?.payload ?? null : null;
      if (live && live.version === o.version) throw new Error(`${o.version} is already the published ${platform} version: choose a new version number`);
      log(`Scanning ${o.build}${previous ? `, comparing with published ${previous.version}` : " (first release)"}`);
      const existing = await knownChunks(r, trusted);
      let last = 0;
      const prepared = await prepareRelease({ buildDir: o.build, platform, version: o.version, title: o.title, launch: o.launch, staging, existing, previous, keys,
        progress: (done, total, file) => { const now = Date.now(); if (now - last > 250 || done === total) { last = now; out({ event: "progress", stage: "scan", done, total, file }); } } });
      const d = prepared.diff;
      out({ event: "result", platform, version: o.version, previous: previous?.version ?? null, installSize: prepared.manifest.totalSize, fileCount: prepared.manifest.files.length,
        added: d.added, modified: d.modified, removed: d.removed, unchangedCount: d.unchanged.length,
        updateDownloadBytes: previous ? d.downloadBytes : d.fullDownloadBytes, fullDownloadBytes: d.fullDownloadBytes, stagedChunks: prepared.stagedChunks.length, stagedBytes: prepared.stagedBytes });
      return;
    }
    case "publish": {
      const keys = loadKeys(dir); const platform = platformOf(o); if (!o.version) throw new Error("publish needs --version");
      const notes = o["notes-file"] && fs.existsSync(o["notes-file"]) ? fs.readFileSync(o["notes-file"], "utf8") : o.notes;
      const staging = new LocalStore(path.join(dir, "staging"));
      if (!(await staging.has(manifestKey(platform, o.version)))) throw new Error(`${platform} ${o.version} has not been built and tested yet`);
      const res = await publishRelease({ staging, remote: remote(o), platform, version: o.version, notes, keys, trusted: [keys.publicKeyPem],
        progress: (done, total) => out({ event: "progress", stage: "upload", done, total }) });
      // the staged manifest has served its purpose; staged chunks are kept until the next prune (the next release can reuse them)
      await staging.delete(manifestKey(platform, o.version));
      out({ event: "result", channel: res.channel, uploadedChunks: res.uploadedChunks, uploadedBytes: res.uploadedBytes });
      return;
    }
    case "rollback": {
      const keys = loadKeys(dir); const platform = platformOf(o);
      const ch = await rollbackRelease({ remote: remote(o), platform, toVersion: o.to, keys, trusted: [keys.publicKeyPem] });
      out({ event: "result", channel: ch });
      return;
    }
    case "news": {
      // --file news.json: { "items": [ { "title", "body", "date" } ] }; signed so launchers trust it
      const keys = loadKeys(dir); const items = JSON.parse(fs.readFileSync(o.file, "utf8"));
      await remote(o).put("news.json", Buffer.from(JSON.stringify(sign(items, keys.privateKeyPem, keys.publicKeyPem), null, 1)));
      out({ event: "result", items: items.items?.length ?? 0 });
      return;
    }
    case "prune": {
      const keys = loadKeys(dir);
      const r0 = remote(o);
      if (r0 instanceof GitHubStore) { out({ event: "result", ...(await pruneGitHub({ remote: r0, keys, trusted: [keys.publicKeyPem], keepArchived: Number(o["keep-archived"] ?? 0), dryRun: o["dry-run"] === "true" })) }); return; }
      const res = await pruneReleases({ remote: remote(o), keys, trusted: [keys.publicKeyPem], keepArchived: Number(o["keep-archived"] ?? 0), dryRun: o["dry-run"] === "true" });
      // staged chunks already in the bucket are no longer needed locally
      if (o["dry-run"] !== "true") fs.rmSync(path.join(dir, "staging", "chunks"), { recursive: true, force: true });
      out({ event: "result", ...res });
      return;
    }
    case "launcher": {
      // --file: the installer people download from the website (DMG / setup EXE)
      // --feed-dir: electron-builder's output folder; its latest*.yml, update ZIP/EXE and blockmaps feed self-updates
      const platform = platformOf(o); if (!o.version || !o.file) throw new Error("launcher needs --version and --file");
      const r = remote(o); const name = path.basename(o.file);
      const fileKey = `launcher/${platform}/${o.version}/${name}`;
      if (r instanceof GitHubStore) await (r as GitHubStore).putFile(fileKey, o.file); else await r.put(fileKey, fs.readFileSync(o.file));
      const feed: string[] = [];
      if (o["feed-dir"]) for (const f of fs.readdirSync(o["feed-dir"]).sort((a, b) => Number(a.endsWith(".yml")) - Number(b.endsWith(".yml")))) {
        if (!/\.(yml|zip|exe|blockmap|dmg)$/.test(f) || f.startsWith("builder-")) continue;
        if (f.endsWith(".yml") && !/^latest(-mac)?\.yml$/.test(f)) continue;
        // on GitHub the feed lives in the launcher-v<version> release itself (electron-updater reads the latest release)
        const feedKey = r instanceof GitHubStore ? `launcher/${platform}/${o.version}/${f}` : `launcher/${platform}/feed/${f}`;
        if (feedKey === fileKey) continue;
        if (r instanceof GitHubStore) await (r as GitHubStore).putFile(feedKey, path.join(o["feed-dir"], f));
        else await r.put(feedKey, fs.readFileSync(path.join(o["feed-dir"], f)));
        feed.push(f);
        out({ event: "progress", stage: "upload", done: feed.length, total: 0, file: f });
      }
      // the feed's yml goes last so launchers never see an update whose files are not there yet
      // signed record of this launcher version: launchers install a self-update only if its SHA-512 is listed here
      const keys = loadKeys(dir);
      const sha512 = (f: string) => require("crypto").createHash("sha512").update(fs.readFileSync(f)).digest("base64") as string;
      const files = [o.file, ...feed.filter(f => !f.endsWith(".yml") && !f.endsWith(".blockmap")).map(f => path.join(o["feed-dir"], f))]
        .filter((f, i, a) => a.indexOf(f) === i).map(f => ({ name: path.basename(f), size: fs.statSync(f).size, sha512: sha512(f) }));
      const record = { platform, version: o.version, file: fileKey, size: fs.statSync(o.file).size, files, publishedAt: new Date().toISOString() };
      await r.put(`launcher/${platform}/latest.json`, Buffer.from(JSON.stringify(sign(record, keys.privateKeyPem, keys.publicKeyPem), null, 1)));
      out({ event: "result", key: fileKey, feed });
      return;
    }
    case "diff": {   // compare two local builds without touching anything (handy for checking what an update would cost)
      const { scanBuild } = await import("../../updater-core/src");
      const a = await scanBuild(o.a, { platform: "mac", version: "a", launch: "" }); const b = await scanBuild(o.b, { platform: "mac", version: "b", launch: "" });
      const d = diffManifests(a, b); out({ event: "result", added: d.added, modified: d.modified, removed: d.removed, newChunkBytes: d.newChunks.reduce((s, h) => s + b.chunks[h].size, 0), totalBytes: b.totalSize });
      return;
    }
    default:
      out({ event: "result", usage: "keygen | status | prepare | publish | rollback | prune | launcher | diff (see the header of cli.ts)" });
  }
}

main().catch(e => { out({ event: "error", message: e?.message ?? String(e) }); process.exitCode = 1; });
