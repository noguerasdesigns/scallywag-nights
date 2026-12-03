// Scallywag Nights Launcher: main process.
import { app, BrowserWindow, dialog, ipcMain, shell } from "electron";
import { autoUpdater } from "electron-updater";
import * as fs from "fs";
import * as os from "os";
import * as path from "path";
import { Installer, Progress, UpdateError, Platform } from "../../../updater-core/src/installer";
import { SITE, SiteClient, SiteError } from "./site";
import { loadSettings, saveSettings, platform, Settings } from "./settings";
import { gameArgs, launch } from "./game";

declare const __SN_RELEASE_KEYS__: string[];
const TRUSTED_KEYS: string[] = typeof __SN_RELEASE_KEYS__ !== "undefined" ? __SN_RELEASE_KEYS__ : [];

let win: BrowserWindow | null = null;
let settings: Settings;
const site = new SiteClient();
let installer: Installer;
let busy: null | "install" | "verify" | "repair" | "uninstall" | "move" = null;
let gameRunning = false;
let lastCheck: { action: string; installed: string | null; latest: any } | null = null;

if (!app.requestSingleInstanceLock()) app.quit();
app.on("second-instance", () => { if (win) { if (win.isMinimized()) win.restore(); win.focus(); } });

function send(channel: string, payload: unknown) { win?.webContents.send(channel, payload); }

function makeInstaller() {
  installer = new Installer(settings.installDir, platform as Platform, TRUSTED_KEYS, {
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
  win.webContents.setWindowOpenHandler(({ url }) => { if (url.startsWith(SITE + "/") || url === SITE) void shell.openExternal(url); return { action: "deny" }; });
  win.webContents.on("will-navigate", e => e.preventDefault());
}

async function state() {
  const s = await installer.state();
  const free = await installer.freeSpace().catch(() => 0);
  return {
    signedIn: site.signedIn, playtester: site.playtester, platform, launcherVersion: app.getVersion(), site: SITE,
    settings, installed: s.current ?? null, previous: s.previous ?? null, freeSpace: free, busy, gameRunning, lastCheck,
    keysConfigured: TRUSTED_KEYS.length > 0,
  };
}

async function check() {
  if (!site.signedIn) return null;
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
    if (settings.telemetry) void site.telemetry({ installId: settings.installId, platform, gameVersion: v, launcherVersion: app.getVersion(), os: `${os.platform()} ${os.release()}`, event: before ? "update_complete" : "install_complete", bytes: lastCheck?.latest?.fullDownloadSize });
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
  ipcMain.handle("logout", guard(async () => { site.logout(); lastCheck = null; return state(); }));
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
    if (settings.telemetry) void site.telemetry({ installId: settings.installId, platform, gameVersion: (await installer.state()).current ?? null, launcherVersion: app.getVersion(), os: `${os.platform()} ${os.release()}`, event: "heartbeat" });
    if (settings.closeOnPlay) win?.hide();
    return true;
  }));
  ipcMain.handle("news", guard(() => site.releases()));
  ipcMain.handle("feedback", guard(async (f: { kind: string; title: string; body: string; includeSystem: boolean }) => {
    const s = await installer.state();
    const system = f.includeSystem ? { os: `${os.type()} ${os.release()}`, arch: os.arch(), cpu: os.cpus()[0]?.model ?? "?", cores: os.cpus().length, memoryGB: Math.round(os.totalmem() / 1e9), launcher: app.getVersion() } : undefined;
    return site.feedback({ kind: f.kind, title: f.title, body: f.body, platform, gameVersion: s.current ?? undefined, system });
  }));
  ipcMain.handle("open-site", guard(async (p: string) => { await shell.openExternal(SITE + (p.startsWith("/") ? p : "/scallywag-nights")); return true; }));
  ipcMain.handle("show-folder", guard(async () => { const t = await installer.launchTarget(); if (t) shell.showItemInFolder(t); else await shell.openPath(settings.installDir); return true; }));
  ipcMain.handle("restart-to-update", guard(async () => { autoUpdater.quitAndInstall(); return true; }));

  // remembered sign-in, then a first check; afterwards check every 30 minutes
  if (await site.restore()) void check();
  send("state", await state());
  setInterval(() => { if (!busy && !gameRunning) void check(); }, 30 * 60 * 1000);

  // the launcher updates itself from nd-builds.com (electron-updater generic feed)
  if (app.isPackaged) {
    autoUpdater.setFeedURL({ provider: "generic", url: `${SITE}/api/scallywag/launcher/feed/${platform}` });
    autoUpdater.autoDownload = true; autoUpdater.autoInstallOnAppQuit = true;
    autoUpdater.on("update-downloaded", info => send("launcher-update", { version: info.version }));
    autoUpdater.on("error", () => undefined);
    const tick = () => autoUpdater.checkForUpdates().catch(() => undefined);
    void tick(); setInterval(tick, 2 * 60 * 60 * 1000);
  }
});

app.on("window-all-closed", () => { if (!gameRunning) app.quit(); });
app.on("activate", () => { if (!win) createWindow(); });
app.on("before-quit", () => installer?.pause());
