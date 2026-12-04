// Scripted entry points for the release pipeline (used by the Claude bridge and CI-style automation). Long jobs run on
// the editor's next update and write their progress to Builds/Release/automation.log so nothing blocks the caller.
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

        static void CopyDir(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (var f in Directory.GetFiles(from)) if (!Path.GetFileName(f).StartsWith("._")) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
            foreach (var d in Directory.GetDirectories(from)) CopyDir(d, Path.Combine(to, Path.GetFileName(d)));
        }

        /// Batch-mode entry used by Tools/ReleaseTool/apfs-build.sh (version from SN_VERSION). Exits non-zero on failure.
        public static void BuildWindowsCli()
        {
            var v = Environment.GetEnvironmentVariable("SN_VERSION") ?? PlayerSettings.bundleVersion;
            BuildWindows(v);
            EditorApplication.Exit(File.Exists(Path.Combine(Root, "Builds", "Release", v, "windows", "ScallywagNights.exe")) ? 0 : 1);
        }

        /// Runs Tools/ReleaseTool/sn.sh in the background (args separated by spaces: "keygen", "status",
        /// "publish-game 0.1.0 /path/to/build", "publish-launcher 1.0.0"). Log: Builds/Release/sn.log
        public static string Sn(string args)
        {
            var script = Path.Combine(Root, "Tools", "ReleaseTool", "sn.sh");
            var log = Path.Combine(Root, "Builds", "Release", "sn.log");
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

        /// Starts the APFS-image build in the background (ND Mobile is exFAT, which breaks Unity's build). Log: Builds/Release/apfs.log
        public static string BuildWindowsApfs(string version)
        {
            var script = Path.Combine(Root, "Tools", "ReleaseTool", "apfs-build.sh");
            var unity = Path.Combine(EditorApplication.applicationPath, "Contents", "MacOS", "Unity");
            var log = Path.Combine(Root, "Builds", "Release", "apfs.log");
            Directory.CreateDirectory(Path.GetDirectoryName(log));
            var psi = new System.Diagnostics.ProcessStartInfo("/bin/bash", $"-c \"nohup /bin/bash '{script}' '{Root}' '{version}' '{unity}' > '{log}' 2>&1 &\"") { UseShellExecute = false };
            System.Diagnostics.Process.Start(psi);
            return "started; log " + log;
        }

        /// Builds the Windows player for `version` into Builds/Release/<version>/windows (runs on the next editor update).
        public static string BuildWindows(string version)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)); File.WriteAllText(LogPath, "");
            // runs right away on the caller's (main) thread: delayCall does not tick while the editor is in the background
            Action job = () =>
            {
                try
                {
                    PlayerSettings.bundleVersion = version;
                    Log(CleanAppleDouble("Library/PackageCache"));
                    var dir = Path.Combine(Root, "Builds", "Release", version, "windows");
                    if (Directory.Exists(dir)) Directory.Delete(dir, true);
                    // build on the Mac's own disk: macOS adds "._" files when Unity copies onto ND Mobile (exFAT),
                    // and Unity's own second copy of those files then fails. The finished build is copied over after.
                    var work = Path.Combine(Path.GetTempPath(), "scallywag-build", version, "windows");
                    if (Directory.Exists(work)) Directory.Delete(work, true);
                    Directory.CreateDirectory(work);
                    var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                    Log($"BUILD windows {version} start ({scenes.Length} scenes) in {work}");
                    // macOS also drops "._" files into Library/Bee while the build writes there (ND Mobile is exFAT), and Burst
                    // then tries to load "._Assembly-CSharp" as an assembly. Clear them first and keep clearing during the build.
                    Log(CleanAppleDouble("Library/Bee")); Log(CleanAppleDouble("Library/ScriptAssemblies"));
                    var bee = Path.Combine(Root, "Library", "Bee", "artifacts");
                    var burst = Path.Combine(Root, "Temp", "BurstOutput");
                    int busy = 0, swept = 0;
                    using var sweeper = new System.Threading.Timer(_ =>
                    {
                        if (System.Threading.Interlocked.Exchange(ref busy, 1) == 1) return;
                        try { foreach (var d in Directory.GetDirectories(bee, "*Player*").Append(burst).Where(Directory.Exists)) foreach (var f in Directory.EnumerateFiles(d, "._*", SearchOption.AllDirectories)) { try { File.Delete(f); swept++; } catch { } } }
                        catch { }
                        finally { busy = 0; }
                    }, null, 0, 40);
                    var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = Path.Combine(work, "ScallywagNights.exe"), target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
                    sweeper.Change(System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);
                    Log($"swept {swept} AppleDouble files during the build");
                    var s = report.summary;
                    if (s.result == BuildResult.Succeeded)
                    {
                        foreach (var junk in Directory.GetDirectories(work, "*DoNotShip").Concat(Directory.GetDirectories(work, "*DontShipItWithYourGame"))) Directory.Delete(junk, true);
                        CopyDir(work, dir); Directory.Delete(work, true);
                    }
                    if (Directory.Exists(dir)) Log(CleanAppleDouble(Path.Combine("Builds", "Release", version, "windows")));
                    if (Directory.Exists(dir)) foreach (var junk in Directory.GetDirectories(dir, "*DoNotShip").Concat(Directory.GetDirectories(dir, "*DontShipItWithYourGame"))) Directory.Delete(junk, true);
                    long size = Directory.Exists(dir) ? Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) : 0;
                    bool ok = s.result == BuildResult.Succeeded && File.Exists(Path.Combine(dir, "ScallywagNights.exe")) && Directory.Exists(Path.Combine(dir, "ScallywagNights_Data"));
                    if (ok) EditorPrefs.SetString("SN.Release.lastSize.windows", size.ToString());
                    foreach (var m in report.steps.SelectMany(st => st.messages).Where(m => m.type == LogType.Error || m.type == LogType.Exception).Take(20)) Log("error: " + m.content);
                    Log($"BUILD windows {version} {(ok ? "OK" : "FAILED")} result={s.result} minutes={s.totalTime.TotalMinutes:F1} size={size} errors={s.totalErrors} warnings={s.totalWarnings} dir={dir}");
                }
                catch (Exception e) { Log("BUILD windows FAILED " + e); }
            };
            job();
            return File.ReadAllText(LogPath);
        }
    }
}
