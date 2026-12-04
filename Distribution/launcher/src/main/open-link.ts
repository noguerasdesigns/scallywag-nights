// Opens web pages in a real web browser. shell.openExternal hands a link to whatever app Windows has registered for
// https links, and on some PCs that is not a browser at all (a playtester's opened Outlook, then Claude). On Windows we
// read which app owns https links and, unless it is a known browser, open the page in Microsoft Edge, which every
// Windows 10/11 PC has. Only https pages are ever opened.
import { shell } from "electron";
import { execFile } from "child_process";

const BROWSERS = /chrome|msedge|edge|firefox|brave|opera|vivaldi|arc|librewolf|waterfox|thorium|chromium|duckduckgo|zen|yandex|ie\.https/i;

function httpsHandler(): Promise<string | null> {
  return new Promise(resolve => {
    execFile("reg", ["query", "HKCU\\Software\\Microsoft\\Windows\\Shell\\Associations\\UrlAssociations\\https\\UserChoice", "/v", "ProgId"], { windowsHide: true, timeout: 4000 },
      (err, out) => resolve(err ? null : (/ProgId\s+REG_SZ\s+(\S+)/i.exec(out)?.[1] ?? null)));
  });
}

/** Which app would open https links (Windows only; null elsewhere or when unknown). */
export async function linkHandler(): Promise<{ progId: string | null; isBrowser: boolean }> {
  if (process.platform !== "win32") return { progId: null, isBrowser: true };
  const progId = await httpsHandler();
  return { progId, isBrowser: Boolean(progId && BROWSERS.test(progId)) };
}

export async function openInBrowser(url: string): Promise<void> {
  if (!/^https:\/\//i.test(url)) throw new Error("Refusing to open " + url);
  if (process.platform === "win32") {
    const h = await linkHandler();
    if (!h.isBrowser) { await shell.openExternal("microsoft-edge:" + url); return; }
  }
  await shell.openExternal(url);
}
