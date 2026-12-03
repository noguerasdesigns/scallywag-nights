// Starting the installed game with the player's display settings.
// Unity reads -screen-* / -window-mode / -monitor itself; the game reads -sn-quality (a quality preset name).
import { spawn, ChildProcess } from "child_process";
import * as fs from "fs";
import * as path from "path";
import type { Graphics } from "./settings";

export function gameArgs(g: Graphics): string[] {
  const a: string[] = [];
  if (g.mode === "windowed") a.push("-screen-fullscreen", "0", "-window-mode", "windowed");
  else if (g.mode === "borderless") a.push("-screen-fullscreen", "1", "-window-mode", "borderless");
  else a.push("-screen-fullscreen", "1", "-window-mode", "exclusive");
  if (g.width > 0 && g.height > 0) a.push("-screen-width", String(g.width), "-screen-height", String(g.height));
  if (g.monitor > 0) a.push("-monitor", String(g.monitor));
  if (g.quality !== "Auto") a.push("-sn-quality", g.quality);
  a.push("-sn-launcher");
  return a;
}

/** Launches the game. On macOS `target` is the .app bundle; on Windows the .exe. Resolves with the child process. */
export function launch(target: string, args: string[], onExit: (code: number | null) => void): ChildProcess {
  let child: ChildProcess;
  if (process.platform === "darwin") {
    // run the bundle's executable directly so we know when the game quits (open -W would also work)
    const plist = fs.readFileSync(path.join(target, "Contents", "Info.plist"), "utf8");
    const exe = /<key>CFBundleExecutable<\/key>\s*<string>([^<]+)<\/string>/.exec(plist)?.[1];
    if (!exe) throw new Error("The installed game is incomplete. Use Verify Game Files.");
    child = spawn(path.join(target, "Contents", "MacOS", exe), args, { cwd: path.dirname(target), detached: false, stdio: "ignore" });
  } else {
    child = spawn(target, args, { cwd: path.dirname(target), detached: false, stdio: "ignore", windowsHide: false });
  }
  child.on("exit", code => onExit(code));
  child.on("error", () => onExit(-1));
  return child;
}
