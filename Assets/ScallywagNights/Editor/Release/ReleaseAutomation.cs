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

        /// Builds the Windows player for `version` into Builds/Release/<version>/windows (runs on the next editor update).
        public static string BuildWindows(string version)
        {
            File.WriteAllText(LogPath, "");
            // runs right away on the caller's (main) thread: delayCall does not tick while the editor is in the background
            Action job = () =>
            {
                try
                {
                    PlayerSettings.bundleVersion = version;
                    Log(CleanAppleDouble("Library/PackageCache"));
                    var dir = Path.Combine(Root, "Builds", "Release", version, "windows");
                    if (Directory.Exists(dir)) Directory.Delete(dir, true);
                    Directory.CreateDirectory(dir);
                    var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                    Log($"BUILD windows {version} start ({scenes.Length} scenes)");
                    var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = Path.Combine(dir, "ScallywagNights.exe"), target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
                    var s = report.summary;
                    if (Directory.Exists(dir)) Log(CleanAppleDouble(Path.Combine("Builds", "Release", version, "windows")));
                    foreach (var junk in Directory.GetDirectories(dir, "*DoNotShip").Concat(Directory.GetDirectories(dir, "*DontShipItWithYourGame"))) Directory.Delete(junk, true);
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
