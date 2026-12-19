// Options the Scallywag Nights Launcher passes on the command line (Unity itself handles -screen-* / -window-mode /
// -monitor). -sn-quality <name> picks a quality preset by name (Low, Medium, High, Ultra) when the project has one.
using System;
using UnityEngine;

namespace ScallywagNights.Game
{
    public static class LauncherArgs
    {
        /// True when the game was started by the launcher.
        public static bool FromLauncher { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-sn-launcher") FromLauncher = true;
                if (args[i] == "-sn-quality" && i + 1 < args.Length)
                {
                    var want = args[i + 1]; var names = QualitySettings.names;
                    int best = Array.FindIndex(names, n => string.Equals(n, want, StringComparison.OrdinalIgnoreCase));
                    if (best < 0) best = want.ToLowerInvariant() switch { "low" => 0, "medium" => names.Length / 3, "high" => names.Length * 2 / 3, "ultra" => names.Length - 1, _ => -1 };
                    if (best >= 0 && best < names.Length) { QualitySettings.SetQualityLevel(best, true); Debug.Log($"Launcher quality: {names[best]}"); }
                }
            }
        }
    }
}
