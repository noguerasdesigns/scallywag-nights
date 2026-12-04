// Launcher end-to-end under Xvfb: sign-in, first install, play, incremental auto-update, verify/repair, screenshots.
const { _electron: electron } = require("playwright-core");
const { execFileSync } = require("child_process"); const fs = require("fs"); const os = require("os"); const path = require("path"); const crypto = require("crypto");
const mockSite = require("./mock-site.cjs");
const root = path.join(__dirname, ".."); const tool = path.join(root, "../../Tools/ReleaseTool/release-tool.cjs");
const tmp = n => fs.mkdtempSync(path.join(os.tmpdir(), "lt-" + n + "-"));
const shots = process.env.SHOTS || path.join(os.tmpdir(), "launcher-shots"); fs.mkdirSync(shots, { recursive: true });
const cfg = tmp("cfg"), bucket = tmp("bucket"), build = tmp("build"), home = tmp("home");
const rt = (...a) => JSON.parse(execFileSync("node", [tool, ...a, "--config", cfg, "--remote", bucket], { encoding: "utf8" }).trim().split("\n").pop());
const sleep = ms => new Promise(r => setTimeout(r, ms));

(async () => {
  rt("keygen");
  if (process.platform === "win32") {
    // a real Windows game stand-in: records the arguments it was started with, like the shell script below
    const cs = path.join(build, "..", "Game.cs");
    fs.writeFileSync(cs, 'using System; using System.IO; class G { static void Main(string[] a) { File.WriteAllText(Environment.GetEnvironmentVariable("SN_PLAYED"), string.Join(" ", a)); System.Threading.Thread.Sleep(3000); } }');
    execFileSync(path.join(process.env.WINDIR, "Microsoft.NET", "Framework64", "v4.0.30319", "csc.exe"), ["/nologo", "/target:winexe", "/out:" + path.join(build, "Game.exe"), cs], { stdio: "inherit" });
  } else fs.writeFileSync(path.join(build, "Game.exe"), `#!/bin/sh\necho "$@" > "${home}/played.txt"\nsleep 3\n`, { mode: 0o755 });
  fs.mkdirSync(path.join(build, "Game_Data")); const big = crypto.randomBytes(30e6); fs.writeFileSync(path.join(build, "Game_Data/data.unity3d"), big);
  fs.writeFileSync(path.join(build, "Game_Data/boot.config"), "v1");
  rt("prepare", "--platform", "windows", "--version", "0.1.0", "--build", build, "--launch", "Game.exe", "--title", "First playtest");
  rt("publish", "--platform", "windows", "--version", "0.1.0", "--notes", "The towers, the VIP office and the tattoo shop.");

  execFileSync("node", [path.join(root, "build.mjs")], { env: { ...process.env, SN_RELEASE_PUBKEY_FILE: path.join(cfg, "release-key.pub.pem") }, stdio: "inherit" });
  const site = await mockSite(bucket);
  const app = await electron.launch({ executablePath: require(path.join(root, "node_modules/electron")), args: ["--no-sandbox", root], env: { ...process.env, SN_SITE: site.url, HOME: home, XDG_CONFIG_HOME: path.join(home, ".config"), SN_PLAYED: path.join(home, "played.txt") } });
  const page = await app.firstWindow(); await page.setViewportSize?.({ width: 1280, height: 760 }).catch(() => {});
  page.on("console", m => { if (m.type() === "error") console.log("console:", m.text()); });
  await page.waitForSelector("#login:not([hidden])"); await sleep(800);
  await page.screenshot({ path: `${shots}/1-login.png` });
  await page.fill("input[name=email]", "bob@example.com"); await page.fill("input[name=password]", "wrong"); await page.click("#login-btn");
  await page.waitForFunction(() => document.querySelector("#login-error").textContent.length > 0);
  console.log("bad password ->", await page.textContent("#login-error"));
  await page.fill("input[name=password]", "correct-horse"); await page.click("#login-btn");
  await page.waitForSelector("#consent:not([hidden])"); await page.screenshot({ path: `${shots}/2-consent.png` });
  await page.click("#consent-yes");
  await page.waitForFunction(() => document.querySelector("#btn-main").textContent === "Install", null, { timeout: 20000 });
  await sleep(500); await page.screenshot({ path: `${shots}/3-ready-to-install.png` });
  await page.click("#btn-main");
  await page.waitForFunction(() => /Installing|Updating|Preparing|Installing files|Verifying|Finishing/.test(document.querySelector("#status-title").textContent), null, { timeout: 20000 }).catch(() => {});
  await sleep(150); await page.screenshot({ path: `${shots}/4-installing.png` });
  await page.waitForFunction(() => document.querySelector("#btn-main").textContent === "Play", null, { timeout: 120000 });
  await sleep(400); await page.screenshot({ path: `${shots}/5-ready-to-play.png` });
  const bytesAfterInstall = site.log.length;

  // play: the fake game records the arguments it was started with
  await page.click("#btn-main"); await sleep(1200);
  console.log("game started with:", fs.readFileSync(path.join(home, "played.txt"), "utf8").trim());
  await page.waitForFunction(() => document.querySelector("#btn-main").textContent === "Play", null, { timeout: 20000 });

  // publish a small update; the launcher finds it on "Check for updates" and installs it automatically
  fs.writeFileSync(path.join(build, "Game_Data/boot.config"), "v2"); fs.writeFileSync(path.join(build, "Game_Data/new_level.bin"), crypto.randomBytes(200000));
  const p2 = rt("prepare", "--platform", "windows", "--version", "0.2.0", "--build", build, "--launch", "Game.exe", "--title", "Christmas");
  rt("publish", "--platform", "windows", "--version", "0.2.0", "--notes", "Christmas tree in the VIP office.\nFixed the beam in front of the portrait.");
  console.log(`update 0.2.0 prepared: install ${p2.installSize} B, update download ${p2.updateDownloadBytes} B`);
  const chunkReqBefore = site.log.filter(l => l.startsWith("GET /bucket/chunks/")).length;
  await page.click("#tabs button[data-tab=updates]"); await page.click("#btn-check");
  await page.waitForFunction(() => document.querySelector("#versions").textContent.includes("0.2.0") && document.querySelector("#btn-main").textContent === "Play", null, { timeout: 120000 });
  const chunkReqUpdate = site.log.filter(l => l.startsWith("GET /bucket/chunks/")).length - chunkReqBefore;
  console.log(`update installed; chunk downloads during update: ${chunkReqUpdate}`);
  await sleep(500); await page.screenshot({ path: `${shots}/6-updates-tab.png` });
  await page.click("#tabs button[data-tab=home]"); await sleep(600); await page.screenshot({ path: `${shots}/7-home-updated.png` });

  // damage a file, verify + repair from Settings
  const installRoot = process.platform === "win32" ? path.join(process.env.LOCALAPPDATA, "Scallywag Nights", "Game") : path.join(home, "Games/Scallywag Nights");
  const inst = path.join(installRoot, "versions/0.2.0/Game_Data/data.unity3d"); const d = fs.readFileSync(inst); d[5] ^= 1; fs.writeFileSync(inst, d);
  await page.click("#tabs button[data-tab=settings]"); await sleep(400);
  await page.click("#btn-verify");
  await page.waitForFunction(() => /Repaired|intact/.test(document.querySelector("#maint-msg").textContent), null, { timeout: 60000 });
  console.log("verify:", await page.textContent("#maint-msg"));
  await page.screenshot({ path: `${shots}/8-settings.png` });
  await page.click("#tabs button[data-tab=support]"); await page.fill("input[name=title]", "Fell through the skybridge"); await page.fill("textarea[name=body]", "Teleported to x 3138 and fell to the street.");
  await page.click("#feedback button.gold"); await page.waitForFunction(() => document.querySelector("#fb-msg").textContent.startsWith("Thanks"));
  await page.screenshot({ path: `${shots}/9-support.png` });
  await page.click("#tabs button[data-tab=gallery]"); await sleep(700); await page.screenshot({ path: `${shots}/10-gallery.png` });
  console.log("telemetry/feedback calls:", site.log.filter(l => l.includes("telemetry") || l.includes("feedback")).length);
  await app.close(); site.close();
  console.log("LAUNCHER E2E OK");
})().catch(e => { console.error(e); process.exit(1); });
