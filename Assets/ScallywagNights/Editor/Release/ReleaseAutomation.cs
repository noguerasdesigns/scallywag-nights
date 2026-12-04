// Scripted entry points for the release pipeline (used by the Release Manager window, the Claude bridge and batch mode).
// Builds and release jobs run in background processes and write their progress to logs in Builds/Release.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ScallywagNights.EditorTools.Release
{
    public static class ReleaseAutomation
    {
        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        public static string LogPath => Path.Combine(Root, "Builds", "Release", "automation.log");
        static void Log(string s) { Directory.CreateDirectory(Path.GetDirectoryName(LogPath)); File.AppendAllText(LogPath, $"[{DateTime.Now:HH:mm:ss}] {s}\n"); UnityEngine.Debug.Log("[Release] " + s); }

        /// One-line readiness report.
        public static string Status()
        {
            bool win = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            bool mac = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);
            var home = Environment.GetFolderPath(Environment.SpecialFolder.Personal);
            var nvm = Path.Combine(home, ".nvm", "versions", "node");
            var node = new[] { "/opt/homebrew/bin/node", "/usr/local/bin/node" }.Concat(Directory.Exists(nvm) ? Directory.GetDirectories(nvm).Select(d => Path.Combine(d, "bin", "node")) : new string[0]).FirstOrDefault(File.Exists);
            var hub = "/Applications/Unity Hub.app/Contents/MacOS/Unity Hub";
            var gh = new[] { "/opt/homebrew/bin/gh", "/usr/local/bin/gh" }.FirstOrDefault(File.Exists);
            return $"gh={gh ?? "none"} unity {Application.unityVersion} windowsSupport={win} macSupport={mac} activeTarget={EditorUserBuildSettings.activeBuildTarget} node={node ?? "none"} hub={File.Exists(hub)} version={PlayerSettings.bundleVersion}";
        }

        /// Asks Unity Hub to add Windows Build Support (Mono) to this editor version, in the background.
        public static string InstallWindowsModule()
        {
            var hub = "/Applications/Unity Hub.app/Contents/MacOS/Unity Hub";
            if (!File.Exists(hub)) return "Unity Hub not found at " + hub;
            var log = Path.Combine(Root, "Builds", "Release", "hub-install.log"); Directory.CreateDirectory(Path.GetDirectoryName(log));
            var psi = new ProcessStartInfo("/bin/sh", $"-c \"'{hub}' -- --headless install-modules --version {Application.unityVersion} -m windows-mono > '{log}' 2>&1; echo EXIT $? >> '{log}'\"") { UseShellExecute = false, CreateNoWindow = true };
            Process.Start(psi);
            return "started; log: " + log;
        }

        /// macOS writes "._name" AppleDouble files on non-Mac-formatted drives (ND Mobile). Unity's package checksum
        /// checks reject them, and they must never ship, so they are removed from the package cache and build output.
        public static string CleanAppleDouble(string relative)
        {
            var dir = Path.Combine(Root, relative); if (!Directory.Exists(dir)) return "missing " + dir;
            int n = 0;
            foreach (var f in Directory.EnumerateFiles(dir, "._*", SearchOption.AllDirectories)) { try { File.Delete(f); n++; } catch { } }
            return $"removed {n} AppleDouble files under {relative}";
        }

        // ------------------------------------------------------------ builds
        // ND Mobile is exFAT: macOS litters it with "._" AppleDouble files and Unity's player build fails on them (Burst,
        // Bee and plugin copies). Release builds therefore run in a copy of the project inside an APFS disk image on
        // ND Mobile (Tools/ReleaseTool/apfs-build.sh), in a batch-mode Unity, while this editor stays usable.
        public const string ApfsProject = "/Volumes/SNBuild/proj";
        public static string ApfsLog => Path.Combine(Root, "Builds", "Release", "apfs.log");
        public static string ApfsBuildDir(string version, string platform) => Path.Combine(ApfsProject, "Builds", "Release", version, platform);
        public static string LaunchName(string platform) => platform == "mac" ? "Scallywag Nights.app" : "ScallywagNights.exe";

        /// Batch-mode entry for apfs-build.sh: SN_VERSION, SN_PLATFORMS ("windows", "mac" or "windows,mac"). Exits 0 only if every platform built.
        public static void BuildCli()
        {
            var v = Environment.GetEnvironmentVariable("SN_VERSION") ?? PlayerSettings.bundleVersion;
            var platforms = (Environment.GetEnvironmentVariable("SN_PLATFORMS") ?? "windows").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)); File.WriteAllText(LogPath, "");
            bool all = true; foreach (var p in platforms) all &= BuildPlatform(p.Trim(), v);
            EditorApplication.Exit(all ? 0 : 1);
        }
        public static void BuildWindowsCli() { Environment.SetEnvironmentVariable("SN_PLATFORMS", "windows"); BuildCli(); }

        /// Builds one platform into Builds/Release/<version>/<platform> of this project and validates it; Mac builds are
        /// signed (Developer ID + notarization when set up, ad-hoc otherwise). Run it in the APFS copy (BuildApfs).
        public static bool BuildPlatform(string platform, string version)
        {
            try
            {
                var target = platform == "mac" ? BuildTarget.StandaloneOSX : BuildTarget.StandaloneWindows64;
                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target)) { Log($"BUILD {platform} {version} FAILED: build support is not installed"); return false; }
                PlayerSettings.bundleVersion = version;
                if (platform == "mac") UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64ARM64;
                var dir = Path.Combine(Root, "Builds", "Release", version, platform);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                Directory.CreateDirectory(dir);
                var launch = Path.Combine(dir, LaunchName(platform));
                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                Log($"BUILD {platform} {version} start ({scenes.Length} scenes) in {dir}");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = launch, target = target, options = BuildOptions.None });
                var s = report.summary;
                foreach (var junk in Directory.GetDirectories(dir, "*DoNotShip").Concat(Directory.GetDirectories(dir, "*DontShipItWithYourGame"))) Directory.Delete(junk, true);
                bool ok = s.result == BuildResult.Succeeded && (platform == "mac"
                    ? Directory.Exists(Path.Combine(launch, "Contents", "MacOS")) && Directory.Exists(Path.Combine(launch, "Contents", "Resources", "Data"))
                    : File.Exists(launch) && Directory.Exists(Path.Combine(dir, "ScallywagNights_Data")));
                foreach (var m in report.steps.SelectMany(st => st.messages).Where(m => m.type == LogType.Error || m.type == LogType.Exception).Take(20)) Log("error: " + m.content);
                if (ok && platform == "mac") Log(SignMacApp(launch));
                long size = Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
                if (ok) EditorPrefs.SetString("SN.Release.lastSize." + platform, size.ToString());
                Log($"BUILD {platform} {version} {(ok ? "OK" : "FAILED")} result={s.result} minutes={s.totalTime.TotalMinutes:F1} size={size} errors={s.totalErrors} warnings={s.totalWarnings} dir={dir}");
                return ok;
            }
            catch (Exception e) { Log($"BUILD {platform} {version} FAILED {e}"); return false; }
        }

        /// Signs a Mac build. With a "Developer ID Application" certificate in the keychain: hardened runtime with the
        /// JIT entitlements Unity's Mono needs, then notarization (keychain profile "scallywag-notary") and stapling.
        /// Without one: an ad-hoc signature, so Apple silicon Macs run it (an unsigned app is reported as damaged).
        public static string SignMacApp(string app)
        {
            if (Application.platform != RuntimePlatform.OSXEditor) return "mac: not on a Mac, not signed";
            var entitlements = Path.Combine(Root, "Distribution", "mac", "game.entitlements");
            var ids = Sh("/usr/bin/security", "find-identity -v -p codesigning");
            var line = ids.Split('\n').FirstOrDefault(l => l.Contains("Developer ID Application"));
            if (line == null)
            {
                var r0 = Sh("/usr/bin/codesign", $"--force --deep --sign - \"{app}\"");
                var v0 = Sh("/usr/bin/codesign", $"--verify --deep --strict \"{app}\"");
                return "mac: no Developer ID certificate in the keychain, ad-hoc signed" + (r0.Trim().Length > 0 ? ": " + r0.Trim() : "") + (v0.Trim().Length > 0 ? " verify: " + v0.Trim() : " (verified)");
            }
            var identity = line.Substring(line.IndexOf('"') + 1).TrimEnd('"', ' ', '\r');
            var outp = new System.Text.StringBuilder("mac: signing with " + identity + "\n");
            outp.AppendLine(Sh("/usr/bin/codesign", $"--force --deep --timestamp --options runtime --entitlements \"{entitlements}\" --sign \"{identity}\" \"{app}\"").Trim());
            var zip = app + ".notarize.zip";
            Sh("/usr/bin/ditto", $"-c -k --keepParent \"{app}\" \"{zip}\"");
            var n = Sh("/usr/bin/xcrun", $"notarytool submit \"{zip}\" --keychain-profile scallywag-notary --wait", 1800);
            try { File.Delete(zip); } catch { }
            outp.AppendLine(n.Trim());
            if (n.Contains("status: Accepted")) outp.AppendLine(Sh("/usr/bin/xcrun", $"stapler staple \"{app}\"").Trim());
            else outp.AppendLine("mac: not notarized. Run once: xcrun notarytool store-credentials scallywag-notary. The build is signed.");
            return outp.ToString().Trim();
        }

        static string Sh(string exe, string args, int timeoutSeconds = 600)
        {
            try
            {
                var p = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true });
                var o = p.StandardOutput.ReadToEndAsync(); var e = p.StandardError.ReadToEndAsync();
                p.WaitForExit(timeoutSeconds * 1000);
                return o.Result + e.Result;
            }
            catch (Exception ex) { return ex.Message; }
        }

        /// Starts a release build of `platforms` ("windows", "mac" or "windows,mac") in the APFS copy, in the background.
        /// apfs.log ends with "DONE" or "FAILED"; each platform reports "RESULT <platform> OK|FAILED <dir>".
        /// zip: also make Builds/Release/ScallywagNights-<version>-windows.zip (standalone alpha for testers without the launcher).
        public static string BuildApfs(string version, string platforms, bool zip)
        {
            var script = Path.Combine(Root, "Tools", "ReleaseTool", "apfs-build.sh");
            var unity = Path.Combine(EditorApplication.applicationPath, "Contents", "MacOS", "Unity");
            Directory.CreateDirectory(Path.GetDirectoryName(ApfsLog));
            File.WriteAllText(ApfsLog, "");
            var psi = new ProcessStartInfo("/bin/bash", $"-c \"nohup /bin/bash '{script}' '{Root}' '{version}' '{unity}' '{platforms}' '{(zip ? "zip" : "nozip")}' > '{ApfsLog}' 2>&1 &\"") { UseShellExecute = false };
            Process.Start(psi);
            return "started; log " + ApfsLog;
        }
        public static string BuildWindowsApfs(string version) => BuildApfs(version, "windows", true);
        public static string BuildMacApfs(string version) => BuildApfs(version, "mac", false);

        /// Runs Tools/ReleaseTool/sn.sh in the background (args separated by spaces: "keygen", "status",
        /// "publish-game 0.1.0 /path/to/build", "publish-launcher 1.0.0"). Log: Builds/Release/sn-<command>.log
        public static string Sn(string args)
        {
            var script = Path.Combine(Root, "Tools", "ReleaseTool", "sn.sh");
            var log = Path.Combine(Root, "Builds", "Release", "sn-" + args.Split(' ')[0] + ".log");
            Directory.CreateDirectory(Path.GetDirectoryName(log));
            var quoted = string.Join(" ", args.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(a => "'" + a.Replace("'", "") + "'"));
            var psi = new System.Diagnostics.ProcessStartInfo("/bin/bash", $"-c \"nohup /bin/bash '{script}' '{Root}' {quoted} > '{log}' 2>&1 &\"") { UseShellExecute = false };
            System.Diagnostics.Process.Start(psi);
            return "started; log " + log;
        }

        /// Publishes Builds/Release/ScallywagNights-<version>-<platform>.zip as a private alpha prerelease with the gh CLI. Log: Builds/Release/publish.log
        public static string PublishAlpha(string version, string platform)
        {
            var script = Path.Combine(Root, "Tools", "ReleaseTool", "publish-alpha.sh");
            var log = Path.Combine(Root, "Builds", "Release", "publish.log");
            var psi = new System.Diagnostics.ProcessStartInfo("/bin/bash", $"-c \"nohup /bin/bash '{script}' '{Root}' '{version}' '{platform}' > '{log}' 2>&1 &\"") { UseShellExecute = false };
            System.Diagnostics.Process.Start(psi);
            return "started; log " + log;
        }

        /// Builds Windows in this editor (only works when the project is not on ND Mobile). Prefer BuildWindowsApfs.
        public static string BuildWindows(string version) { Directory.CreateDirectory(Path.GetDirectoryName(LogPath)); File.WriteAllText(LogPath, ""); BuildPlatform("windows", version); return File.ReadAllText(LogPath); }
    }
}
