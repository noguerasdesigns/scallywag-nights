// The only bridge between the launcher UI and the main process.
import { contextBridge, ipcRenderer } from "electron";

const call = (ch: string, ...a: unknown[]) => ipcRenderer.invoke(ch, ...a);
const on = (ch: string, fn: (p: any) => void) => { const h = (_: unknown, p: any) => fn(p); ipcRenderer.on(ch, h); return () => ipcRenderer.removeListener(ch, h); };

contextBridge.exposeInMainWorld("sn", {
  state: () => call("state"),
  login: (email: string, password: string, remember: boolean) => call("login", email, password, remember),
  logout: () => call("logout"),
  githubLogin: () => call("github-login"),
  githubCancel: () => call("github-cancel"),
  githubOpen: () => call("github-open"),
  onGithubLoginError: (fn: (m: string) => void) => on("github-login-error", fn),
  check: () => call("check"),
  install: () => call("install"),
  pause: () => call("pause"),
  verify: () => call("verify"),
  repair: () => call("repair"),
  rollbackLocal: () => call("rollback-local"),
  uninstall: () => call("uninstall"),
  chooseDir: () => call("choose-dir"),
  settings: (patch: unknown) => call("settings", patch),
  play: () => call("play"),
  news: () => call("news"),
  feedback: (f: unknown) => call("feedback", f),
  openSite: (p: string) => call("open-site", p),
  showFolder: () => call("show-folder"),
  restartToUpdate: () => call("restart-to-update"),
  onProgress: (fn: (p: any) => void) => on("progress", fn),
  onState: (fn: (p: any) => void) => on("state", fn),
  onCheck: (fn: (p: any) => void) => on("check", fn),
  onLauncherUpdate: (fn: (p: any) => void) => on("launcher-update", fn),
});
