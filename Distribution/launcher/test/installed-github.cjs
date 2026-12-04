// Drives the INSTALLED launcher (GitHub mode) on Windows: the sign-in screen gets a real device code from GitHub,
// nothing is opened by itself, "Copy code and open GitHub" puts the code on the clipboard and opens the page in a
// web browser. Usage: node installed-github.cjs "<path to Scallywag Nights.exe>"   (SHOTS = screenshot folder)
const { _electron: electron } = require("playwright-core");
const { execSync } = require("child_process"); const fs = require("fs"); const path = require("path"); const os = require("os");
const shots = process.env.SHOTS || path.join(os.tmpdir(), "launcher-shots"); fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const procs = () => execSync("tasklist /fo csv /nh", { encoding: "utf8" }).split(/\r?\n/).map(l => (l.split(",")[0] || "").replace(/"/g, "").toLowerCase()).filter(Boolean);
const browsers = ["msedge.exe", "chrome.exe", "firefox.exe", "brave.exe", "opera.exe"];
const notBrowsers = ["outlook.exe", "olk.exe", "hxoutlook.exe", "claude.exe", "winword.exe"];

(async () => {
  const before = new Set(procs());
  const app = await electron.launch({ executablePath: process.argv[2] });
  const page = await app.firstWindow();
  page.on("console", m => { if (m.type() === "error") console.log("console:", m.text()); });
  await page.waitForSelector("#gh-login:not([hidden])", { timeout: 30000 }); await sleep(800);
  await page.screenshot({ path: `${shots}/gh-1-sign-in.png` });
  await page.click("#gh-btn");
  await page.waitForFunction(() => /^[A-Z0-9]{4}-[A-Z0-9]{4}$/.test(document.querySelector("#gh-code").textContent.trim()), null, { timeout: 30000 });
  const code = (await page.textContent("#gh-code")).trim();
  console.log("device code from GitHub:", code);
  await sleep(3000);
  const opened = procs().filter(p => !before.has(p));
  console.log("apps started by showing the code:", opened.join(", ") || "none");
  if (opened.some(p => browsers.includes(p) || notBrowsers.includes(p))) throw new Error("something was opened without a click");
  await page.screenshot({ path: `${shots}/gh-2-code.png` });

  await page.click("#gh-reopen"); await sleep(6000);
  const clip = await app.evaluate(({ clipboard }) => clipboard.readText());
  console.log("clipboard:", clip);
  if (clip.trim() !== code) throw new Error("the code was not copied");
  const after = procs().filter(p => !before.has(p));
  console.log("apps started by the button:", after.join(", ") || "none");
  if (after.some(p => notBrowsers.includes(p))) throw new Error("a non-browser app opened the GitHub page");
  if (!after.some(p => browsers.includes(p))) throw new Error("no web browser opened the GitHub page");
  const handler = execSync('reg query "HKCU\\Software\\Microsoft\\Windows\\Shell\\Associations\\UrlAssociations\\https\\UserChoice" /v ProgId 2>nul || echo none', { encoding: "utf8" }).trim().split(/\r?\n/).pop();
  console.log("https handler on this PC:", handler);
  await page.screenshot({ path: `${shots}/gh-3-after-open.png` });
  await app.close();
  for (const b of browsers) try { execSync(`taskkill /im ${b} /f`, { stdio: "ignore" }); } catch { }
  console.log("INSTALLED GITHUB SIGN-IN OK");
})().catch(e => { console.error(e); process.exit(1); });
