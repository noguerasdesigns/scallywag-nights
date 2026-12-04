// electron-builder afterPack hook (runs on the merged universal app just before electron-builder would sign it). Without a Developer ID certificate (CSC_LINK) electron-builder leaves the Mac app
// completely unsigned, and macOS on Apple silicon then refuses to open a downloaded copy ("damaged"). An ad-hoc
// signature makes it a normal unverified app that a tester can allow (right-click > Open, or Privacy & Security >
// Open Anyway). With a real certificate electron-builder signs and notarizes as usual and this does nothing.
const { execFileSync } = require("child_process");
const path = require("path");
exports.default = async function adhocSign(ctx) {
  if (ctx.electronPlatformName !== "darwin" || process.env.CSC_LINK) return;
  // universal builds call this for each architecture and then for the merged app: sign the app that ships
  if (ctx.arch !== 4 /* Arch.universal */ && process.env.SN_MAC_ARCH !== "single") return;
  const app = path.join(ctx.appOutDir, `${ctx.packager.appInfo.productFilename}.app`);
  execFileSync("codesign", ["--force", "--deep", "--sign", "-", app], { stdio: "inherit" });
  execFileSync("codesign", ["--verify", "--deep", "--strict", "--verbose=2", app], { stdio: "inherit" });
  console.log("ad-hoc signed " + app);
};
