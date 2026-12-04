// Scallywag Nights Launcher: main process.
import { app, BrowserWindow, clipboard, dialog, ipcMain, shell } from "electron";
import { openInBrowser } from "./open-link";
import { autoUpdater } from "electron-updater";
import * as crypto from "crypto";
import * as fs from "fs";
import * as os from "os";
import * as path from "path";
import { Installer, Progress, UpdateError } from "../../../updater-core/src/installer";
import type { Platform } from "../../../updater-core/src/manifest";
import { SITE, SiteClient, SiteError } from "./site";
import { DeviceCode, GitHubAuth, GitHubConfig } from "./github-auth";
import { GitHubSource } from "../../../updater-core/src/github";
import { verify } from "../../../updater-core/src/signing";
import { loadSettings, saveSettings, platform, Settings } from "./settings";
import { gameArgs, launch } from "./game";

declare const __SN_RELEASE_KEYS__: string[];
declare const __SN_GITHUB__: GitHubConfig | null;
// Where releases come from: GitHub Releases of the private distribution repo (default), or nd-builds.com + R2.
const GITHUB: GitHubConfig | null = typeof __SN_GITHUB__ !== "undefined" ? __SN_GITHUB__ : null;
const TRUSTED_KEYS: string[] = typeof __SN_RELEASE_KEYS__ !== "undefined" ? __SN_RELEASE_KEYS__ : [];

let win: BrowserWindow | null = null;
let settings: Settings;
const site = new SiteClient();
const github = GITHUB ? new GitHubAuth(GITHUB) : null;
let ghCode: DeviceCode | null = null;   // the code being shown, for "Copy code and open GitHub"
const signedIn = () => (github ? github.signedIn : site.signedIn);
let installer: Installer;
let busy: null | "install" | "verify" | "repair" | "uninstall" | "move" = null;
let gameRunning = false;
let lastCheck: { action: string; installed: string | null; latest: any } | null = null;

if (!app.requestSingleInstanceLock()) app.quit();
app.on("second-instance", () => { if (win) { if (win.isMinimized()) win.restore(); win.focus(); } });

function send(channel: string, payload: unknown) { win?.webContents.send(channel, payload); }

function makeInstaller() {
  const ghSource = github ? new GitHubSource({ owner: github.cfg.owner, repo: github.cfg.repo }, async () => github.token ?? "") : null;
  installer = new Installer(settings.installDir, platform as Platform, TRUSTED_KEYS, ghSource ? {
    urlTtlMs: ghSource.urlTtlMs,
    resolve: async (keys: string[]) => {
      try { return await ghSource.resolve(keys); }
      catch (e: any) { throw new UpdateError(e.message, e.status === 401 || e.status === 403 ? "forbidden" : "network"); }
    },
  } : {
    resolve: async (keys: string[]) => {
      try { return (await site.files(platform, keys)).urls; }
      catch (e: any) { throw new UpdateError(e.message, e.status === 401 || e.status === 403 ? "forbidden" : "network"); }
    },
  }, (p: Progress) => send("progress", p));
}

function createWindow() {
  win = new BrowserWindow({
    width: 1280, height: 760, minWidth: 1040, minHeight: 640, backgroundColor: "#050506", show: false,
    titleBarStyle: process.platform === "darwin" ? "hiddenInset" : "hidden",
    titleBarOverlay: process.platform === "win32" ? { color: "#00000000", symbolColor: "#d6b160", height: 36 } : undefined,
    title: "Scallywag Nights", icon: path.join(__dirname, "../assets/icon.png"),
    webPreferences: { preload: path.join(__dirname, "preload.js"), contextIsolation: true, nodeIntegration: false, sandbox: true },
  });
  win.loadFile(path.join(__dirname, "renderer", "index.html"));
  win.once("ready-to-show", () => win?.show());
  // links open in the player's browser, and only to our own site
  win.webContents.setWindowOpenHandler(({ url }) => { if (url.startsWith(SITE + "/") || url === SITE || url.startsWith("https://github.com/")) void openInBrowser(url).catch(() => undefined); return { action: "deny" }; });
  win.webContents.on("will-navigate", e => e.preventDefault());
}

async function state() {
  const s = await installer.state();
  const free = await installer.freeSpace().catch(() => 0);
  return {
    signedIn: signedIn(), playtester: github ? (github.user ? { displayName: github.user.name || github.user.login, email: "@" + github.user.login, status: "approved" } : null) : site.playtester, platform,
    backend: github ? "github" : "site", launcherVersion: app.getVersion(), site: SITE,
    settings, installed: s.current ?? null, previous: s.previous ?? null, freeSpace: free, busy, gameRunning, lastCheck,
    keysConfigured: TRUSTED_KEYS.length > 0,
  };
}

async function check() {
  if (!signedIn()) return null;
  try {
    const c = await installer.check();
    lastCheck = { action: c.action, installed: c.installed, latest: c.latest };
    send("check", lastCheck);
    if (c.action === "update" && settings.autoUpdate && !busy && !gameRunning) void install();
    return lastCheck;
  } catch (e: any) { send("progress", { phase: "error", message: e.message, doneBytes: 0, totalBytes: 0, bytesPerSecond: 0, etaSeconds: null }); return null; }
}

async function install() {
  if (busy) return;
  busy = "install";
  const before = (await installer.state()).current ?? null;
  try {
    const v = await installer.installOrUpdate();
    if (settings.telemetry && !github) void site.telemetry({ installId: settings.installId, platform, gameVersion: v, launcherVersion: app.getVersion(), os: `${os.platform()} ${os.release()}`, event: before ? "update_complete" : "install_complete", bytes: lastCheck?.latest?.fullDownloadSize });
    lastCheck = { action: "play", installed: v, latest: lastCheck?.latest };
  } catch (e: any) {
    if (!(e instanceof UpdateError && e.code === "paused")) send("progress", { phase: "error", message: e.message, doneBytes: 0, totalBytes: 0, bytesPerSecond: 0, etaSeconds: null });
  } finally { busy = null; send("state", await state()); }
}

function guard<T extends any[], R>(fn: (...a: T) => Promise<R>) {
  return async (_e: Electron.IpcMainInvokeEvent, ...a: T) => {
    try { return { ok: true, value: await fn(...a) }; }
    catch (e: any) { return { ok: false, error: e?.message ?? String(e), status: e instanceof SiteError ? e.status : undefined }; }
  };
}

app.whenReady().then(async () => {
  settings = loadSettings();
  makeInstaller();
  createWindow();

  ipcMain.handle("state", guard(state));
  ipcMain.handle("login", guard(async (email: string, password: string, remember: boolean) => { await site.login(email, password, remember); void check(); return state(); }));
  ipcMain.handle("logout", guard(async () => { if (github) github.logout(); else site.logout(); lastCheck = null; return state(); }));
  // GitHub sign-in: show the code, open github.com/login/device, finish when the player approves
  ipcMain.handle("github-login", guard(async () => {
    if (!github) throw new Error("This launcher signs in with nd-builds.com.");
    if (!github.cfg.clientId) throw new Error("GitHub sign-in is not configured in this build yet.");
    const { code, done } = await github.start(); ghCode = code;
    done.then(async () => { send("state", await state()); void check(); }, async (e: Error) => { send("github-login-error", e.message); send("state", await state()); });
    return code;
  }));
  // copies the code and opens GitHub's device page in a real browser (never automatically)
  ipcMain.handle("github-open", guard(async () => {
    if (!ghCode) throw new Error("Start sign-in first.");
    clipboard.writeText(ghCode.userCode);
    await openInBrowser(ghCode.verificationUri.startsWith("https://github.com/") ? ghCode.verificationUri : "https://github.com/login/device");
    return true;
  }));
  ipcMain.handle("github-cancel", guard(async () => { github?.cancel(); return true; }));
  ipcMain.handle("check", guard(check));
  ipcMain.handle("install", guard(async () => { void install(); return true; }));
  ipcMain.handle("pause", guard(async () => { installer.pause(); return true; }));
  ipcMain.handle("verify", guard(async () => {
    if (busy) throw new Error("Busy");
    busy = "verify"; try { return await installer.verifyInstall(); } finally { busy = null; send("state", await state()); }
  }));
  ipcMain.handle("repair", guard(async () => {
    if (busy) throw new Error("Busy");
    busy = "repair";
    try { const r = await installer.repair(); if (settings.telemetry && r.repaired.length) void site.telemetry({ installId: settings.installId, platform, gameVersion: (await installer.state()).current ?? null, launcherVersion: app.getVersion(), os: `${os.platform()} ${os.release()}`, event: "repair_complete" }); return r; }
    finally { busy = null; send("state", await state()); }
  }));
  ipcMain.handle("rollback-local", guard(async () => { if (busy || gameRunning) throw new Error("Busy"); const v = await installer.rollbackLocal(); settings.autoUpdate = false; saveSettings(settings); send("state", await state()); return v; }));
  ipcMain.handle("uninstall", guard(async () => {
    if (busy || gameRunning) throw new Error("Close the game first.");
    const r = await dialog.showMessageBox(win!, { type: "warning", buttons: ["Uninstall", "Cancel"], defaultId: 1, cancelId: 1, message: "Uninstall Scallywag Nights?", detail: "The game files are removed. Your saves and settings stay on this computer." });
    if (r.response !== 0) return false;
    busy = "uninstall"; try { await installer.uninstall(); lastCheck = null; } finally { busy = null; send("state", await state()); }
    return true;
  }));
  ipcMain.handle("choose-dir", guard(async () => {
    if (busy || gameRunning) throw new Error("Close the game and wait for downloads to finish first.");
    const r = await dialog.showOpenDialog(win!, { title: "Choose where to install Scallywag Nights", properties: ["openDirectory", "createDirectory"], defaultPath: path.dirname(settings.installDir) });
    if (r.canceled || !r.filePaths[0]) return null;
    const dest = path.join(r.filePaths[0], "Scallywag Nights");
    if (dest === settings.installDir) return dest;
    const st = await installer.state();
    if (st.current) {
      // move the existing install: same disk is an instant rename; another disk is copied then the old copy removed
      busy = "move"; send("progress", { phase: "finalizing", message: "Moving the game…", doneBytes: 0, totalBytes: 0, bytesPerSecond: 0, etaSeconds: null });
      try {
        fs.mkdirSync(path.dirname(dest), { recursive: true });
        try { fs.renameSync(settings.installDir, dest); }
        catch { await fs.promises.cp(settings.installDir, dest, { recursive: true, verbatimSymlinks: true }); await fs.promises.rm(settings.installDir, { recursive: true, force: true }); }
      } finally { busy = null; }
    }
    settings.installDir = dest; saveSettings(settings); makeInstaller();
    send("state", await state()); return dest;
  }));
  ipcMain.handle("settings", guard(async (patch: Partial<Settings>) => {
    settings = { ...settings, ...patch, graphics: { ...settings.graphics, ...(patch.graphics ?? {}) }, installDir: settings.installDir, installId: settings.installId };
    saveSettings(settings); return settings;
  }));
  ipcMain.handle("play", guard(async () => {
    if (gameRunning) return true;
    const target = await installer.launchTarget(); if (!target) throw new Error("The game is not installed.");
    gameRunning = true; send("state", await state());
    launch(target, gameArgs(settings.graphics), async () => { gameRunning = false; send("state", await state()); if (settings.closeOnPlay) win?.show(); void check(); });
    if (settings.telemetry && !github) void site.telemetry({ installId: settings.installId, platform, gameVersion: (await installer.state()).current ?? null, launcherVersion: app.getVersion(), os: `${os.platform()} ${os.release()}`, event: "heartbeat" });
    if (settings.closeOnPlay) win?.hide();
    return true;
  }));
  ipcMain.handle("news", guard(async () => {
    if (!github) return site.releases();
    // signed news and release history straight from the channels release
    const get = async (key: string) => {
      const url = (await installer.source.resolve([key]))[key]; if (!url) return null;
      const r = await fetch(url); return r.ok ? verify<any>(await r.json() as any, TRUSTED_KEYS) : null;
    };
    const [news, history] = await Promise.all([get("news.json").catch(() => null), get("releases/history.json").catch(() => null)]);
    return {
      announcements: (news?.items ?? []).map((n: any) => ({ title: n.title, body: n.body, created_at: n.date })),
      notes: (history?.releases ?? []).filter((r: any) => r.status !== "withdrawn").map((r: any) => ({ platform: r.platform, version: r.version, title: r.title ?? null, notes: r.notes ?? null, publishedAt: r.publishedAt })),
    };
  }));
  ipcMain.handle("feedback", guard(async (f: { kind: string; title: string; body: string; includeSystem: boolean }) => {
    const s = await installer.state();
    const system = f.includeSystem ? { os: `${os.type()} ${os.release()}`, arch: os.arch(), cpu: os.cpus()[0]?.model ?? "?", cores: os.cpus().length, memoryGB: Math.round(os.totalmem() / 1e9), launcher: app.getVersion() } : undefined;
    if (github) {
      const lines = [f.body, "", `Platform: ${platform}`, `Game version: ${s.current ?? "not installed"}`, ...(system ? Object.entries(system).map(([k, v]) => `${k}: ${v}`) : [])];
      return github.createIssue(f.title, lines.join("\n"), [f.kind === "bug" ? "bug" : "enhancement", `platform:${platform}`]);
    }
    return site.feedback({ kind: f.kind, title: f.title, body: f.body, platform, gameVersion: s.current ?? undefined, system });
  }));
  ipcMain.handle("open-site", guard(async (p: string) => { await openInBrowser(SITE + (p.startsWith("/") ? p : "/scallywag-nights")); return true; }));
  ipcMain.handle("show-folder", guard(async () => { const t = await installer.launchTarget(); if (t) shell.showItemInFolder(t); else await shell.openPath(settings.installDir); return true; }));
  ipcMain.handle("restart-to-update", guard(async () => {
    if (!verifiedLauncherUpdate) throw new Error("This launcher update could not be verified, so it was not installed.");
    autoUpdater.quitAndInstall(); return true;
  }));

  // remembered sign-in, then a first check; afterwards check every 30 minutes
  if (github ? await github.restore() : await site.restore()) void check();
  send("state", await state());
  setInterval(() => { if (!busy && !gameRunning) void check(); }, 30 * 60 * 1000);

  // the launcher updates itself from nd-builds.com (electron-updater generic feed)
  if (app.isPackaged) {
    // GitHub: the newest normal (non-prerelease) release of the distribution repo is the launcher; game releases are
    // prereleases, so they never look like launcher updates. The player's own token reads it.
    if (github) autoUpdater.setFeedURL({ provider: "github", owner: github.cfg.owner, repo: github.cfg.repo, private: true, token: github.token ?? undefined } as any);
    else autoUpdater.setFeedURL({ provider: "generic", url: `${SITE}/api/scallywag/launcher/feed/${platform}` });
    // a downloaded launcher update is installed only after it matches the record signed with the release key
    // (verifyLauncherUpdate): anyone who can edit the GitHub release cannot get other players to install their file
    autoUpdater.autoDownload = true; autoUpdater.autoInstallOnAppQuit = false;
    autoUpdater.on("update-downloaded", async info => {
      if (await verifyLauncherUpdate(info as { version: string; downloadedFile?: string })) {
        verifiedLauncherUpdate = info.version; autoUpdater.autoInstallOnAppQuit = true;
        send("launcher-update", { version: info.version });
      } else console.warn(`launcher update ${info.version} does not match the signed release record: not installing it`);
    });
    autoUpdater.on("error", () => undefined);
    const tick = () => autoUpdater.checkForUpdates().catch(() => undefined);
    void tick(); setInterval(tick, 2 * 60 * 60 * 1000);
  }
});

// ------------------------------------------------------------------ launcher self-update verification
let verifiedLauncherUpdate: string | null = null;
/** The release tool publishes launcher/<platform>/latest.json, signed with the release key, listing the SHA-512 of
 *  every launcher file of that version. The downloaded update must be one of them. nd-builds.com feeds are not checked. */
async function verifyLauncherUpdate(info: { version: string; downloadedFile?: string }): Promise<boolean> {
  if (!github) return true;
  try {
    if (!info.downloadedFile || !TRUSTED_KEYS.length) return false;
    const src = new GitHubSource({ owner: github.cfg.owner, repo: github.cfg.repo }, async () => github.token ?? "");
    const key = `launcher/${platform}/latest.json`;
    const url = (await src.resolve([key]))[key]; if (!url) return false;
    const res = await fetch(url); if (!res.ok) return false;
    const doc = verify<{ version: string; files?: { name: string; sha512: string }[] }>(await res.json() as never, TRUSTED_KEYS);
    if (doc.version !== info.version || !doc.files?.length) return false;
    const sha = crypto.createHash("sha512").update(await fs.promises.readFile(info.downloadedFile)).digest("base64");
    return doc.files.some(f => f.sha512 === sha);
  } catch { return false; }
}

app.on("window-all-closed", () => { if (!gameRunning) app.quit(); });
app.on("activate", () => { if (!win) createWindow(); });
app.on("before-quit", () => installer?.pause());
