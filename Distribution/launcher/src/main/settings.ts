// Launcher preferences, kept in the launcher's own data folder (never inside the game folder).
import { app } from "electron";
import * as crypto from "crypto";
import * as fs from "fs";
import * as os from "os";
import * as path from "path";

export type Graphics = { mode: "fullscreen" | "borderless" | "windowed"; width: number; height: number; quality: "Low" | "Medium" | "High" | "Ultra" | "Auto"; monitor: number };

export type Settings = {
  installDir: string;
  autoUpdate: boolean;
  telemetry: boolean | null;          // null: not asked yet
  installId: string;                   // random, only sent when telemetry is on
  graphics: Graphics;
  closeOnPlay: boolean;
};

export const platform = process.platform === "darwin" ? "mac" : "windows";

function defaultInstallDir() {
  if (process.platform === "win32") return path.join(process.env.LOCALAPPDATA || path.join(os.homedir(), "AppData", "Local"), "Scallywag Nights", "Game");
  return path.join(os.homedir(), "Games", "Scallywag Nights");
}

const file = () => path.join(app.getPath("userData"), "settings.json");

export function loadSettings(): Settings {
  const base: Settings = {
    installDir: defaultInstallDir(), autoUpdate: true, telemetry: null, installId: crypto.randomUUID(), closeOnPlay: false,
    graphics: { mode: "fullscreen", width: 0, height: 0, quality: "Auto", monitor: 0 },
  };
  try { const s = JSON.parse(fs.readFileSync(file(), "utf8")); return { ...base, ...s, graphics: { ...base.graphics, ...(s.graphics ?? {}) } }; }
  catch { saveSettings(base); return base; }
}

export function saveSettings(s: Settings) {
  fs.mkdirSync(path.dirname(file()), { recursive: true });
  const tmp = file() + ".tmp"; fs.writeFileSync(tmp, JSON.stringify(s, null, 1)); fs.renameSync(tmp, file());
}
