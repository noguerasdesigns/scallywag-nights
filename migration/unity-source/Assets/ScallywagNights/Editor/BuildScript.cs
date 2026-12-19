// Command-line and bridge builds: macOS (Apple Silicon + Intel universal) and Windows x64.
// Unity CLI: Unity -batchmode -quit -projectPath . -executeMethod ScallywagNights.EditorTools.BuildScript.MacOS
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace ScallywagNights.EditorTools
{
    public static class BuildScript
    {
        [MenuItem("Scallywag Nights/Build/macOS")]
        public static string MacOS()
        {
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64ARM64;
            return Build(BuildTarget.StandaloneOSX, "Builds/macOS/Scallywag Nights.app");
        }

        [MenuItem("Scallywag Nights/Build/Windows x64")]
        public static string Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/ScallywagNights.exe");

        static string Build(BuildTarget target, string path)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target)) return "build target not installed: " + target + " (add the module in Unity Hub ▸ Installs)";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { SceneBuilder.ScenePath }, locationPathName = path, target = target, options = BuildOptions.None });
            var s = report.summary;
            return $"{target}: {s.result} in {s.totalTime.TotalMinutes:F1} min, {s.totalSize / (1024 * 1024)} MB, errors {s.totalErrors}, warnings {s.totalWarnings} → {path}";
        }
    }
}
