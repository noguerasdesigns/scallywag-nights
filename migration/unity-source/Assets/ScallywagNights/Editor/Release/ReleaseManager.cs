// Scallywag > Release Manager: build, test, publish and roll back game updates for the Scallywag Nights Launcher.
//
// Build and Test:  builds the selected platforms (Windows x64, macOS universal) into Builds/Release/<version>/,
//                  checks each build, signs + notarizes the Mac app when credentials exist, then runs the release
//                  tool to compare with the published version, write only the new chunks, sign the manifest and
//                  report sizes. Nothing is uploaded.
// Publish Update:  after you approve, uploads the new chunks, the signed manifest and release notes; launchers see
//                  the update on their next check. The previous release stays available for rollback.
// Rollback:        withdraws the live release of a platform; launchers return to the previous one.
//
// The release tool (Tools/ReleaseTool/release-tool.cjs, Node) keeps its key and R2 settings in
// /Volumes/ND Mobile/.scallywag-release (release-key.pem, release-key.pub.pem, r2.env). Never commit that folder.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace ScallywagNights.EditorTools.Release
{
    public sealed class ReleaseManager : EditorWindow
    {
        [MenuItem("Scallywag/Release Manager", priority = 0)]
        public static void Open() { var w = GetWindow<ReleaseManager>("Release Manager"); w.minSize = new Vector2(560, 640); }

        // ------------------------------------------------------------ persistent fields
        string version, title = "", notes = "";
        bool buildWindows = true, buildMac = true;
        string releaseHome = "/Volumes/ND Mobile/.scallywag-release";
        Vector2 scroll, logScroll;

        // ------------------------------------------------------------ state
        [Serializable] class PlatformResult { public string platform, version, previous; public long installSize, updateDownloadBytes, fullDownloadBytes; public int added, modified, removed, fileCount; public string buildPath; public bool ready; }
        readonly List<PlatformResult> tested = new();
        readonly StringBuilder log = new();
        string status = "Idle", statusJson;
        float progress; string progressLabel = "";
        bool working;
        Process proc; readonly Queue<string> lines = new(); Action<Dictionary<string, object>> onResult; Action<string> onError; Action onExit;
        string liveSummary = "Press Refresh to load the published releases.";
        List<Dictionary<string, object>> history = new();

        static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        /// The private distribution repository (release files only; the Unity source stays in noguerasdesigns/scallywag-nights).
        public const string DistributionRepo = "ndbuilds/scallywag-nights-releases";
        static string ToolPath => Path.Combine(ProjectRoot, "Tools", "ReleaseTool", "release-tool.cjs");
        static string LauncherKeyPath => Path.Combine(ProjectRoot, "Distribution", "launcher", "release-key.pub.pem");

        void OnEnable()
        {
            version = EditorPrefs.GetString("SN.Release.version", BumpPatch(PlayerSettings.bundleVersion));
            title = EditorPrefs.GetString("SN.Release.title", ""); notes = EditorPrefs.GetString("SN.Release.notes", "");
            releaseHome = EditorPrefs.GetString("SN.Release.home", releaseHome);
            buildWindows = EditorPrefs.GetBool("SN.Release.win", true); buildMac = EditorPrefs.GetBool("SN.Release.mac", true);
            EditorApplication.update += Pump;
        }
        void OnDisable()
        {
            EditorApplication.update -= Pump;
            EditorPrefs.SetString("SN.Release.version", version); EditorPrefs.SetString("SN.Release.title", title); EditorPrefs.SetString("SN.Release.notes", notes);
            EditorPrefs.SetString("SN.Release.home", releaseHome); EditorPrefs.SetBool("SN.Release.win", buildWindows); EditorPrefs.SetBool("SN.Release.mac", buildMac);
        }

        static string BumpPatch(string v)
        {
            var p = (v ?? "0.1.0").Split('-')[0].Split('.').Select(s => int.TryParse(s, out var n) ? n : 0).ToList();
            while (p.Count < 3) p.Add(0); p[2]++; return string.Join(".", p);
        }

        // ------------------------------------------------------------ UI
        void OnGUI()
        {
            var gold = new Color(0.84f, 0.69f, 0.38f);
            var h = new GUIStyle(EditorStyles.boldLabel) { fontSize = 13 }; h.normal.textColor = gold;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            GUILayout.Label("SCALLYWAG NIGHTS · RELEASE MANAGER", new GUIStyle(EditorStyles.boldLabel) { fontSize = 15 });
            EditorGUILayout.Space();

            GUILayout.Label("Published", h);
            EditorGUILayout.HelpBox(liveSummary, MessageType.None);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.enabled = !working;
                if (GUILayout.Button("Refresh")) Refresh();
                if (GUILayout.Button("Set up release key")) KeyGen();
                if (GUILayout.Button("Open settings folder")) { Directory.CreateDirectory(releaseHome); EditorUtility.RevealInFinder(releaseHome); }
                GUI.enabled = true;
            }
            releaseHome = EditorGUILayout.TextField("Release settings folder", releaseHome);
            var ghEnv = Path.Combine(releaseHome, "github.env");
            if (!File.Exists(ghEnv) && !File.Exists(Path.Combine(releaseHome, "r2.env")))
            {
                // default: publish to GitHub Releases of the private distribution repo
                try { Directory.CreateDirectory(releaseHome); File.WriteAllText(ghEnv, $"GITHUB_REPO={DistributionRepo}\n"); } catch { }
            }
            else if (File.Exists(ghEnv))
            {
                // the distribution repo moved from the personal account to the ndbuilds organization (2026-12-03)
                try { var t = File.ReadAllText(ghEnv); if (t.Contains("noguerasdesigns/scallywag-nights-releases")) File.WriteAllText(ghEnv, t.Replace("noguerasdesigns/scallywag-nights-releases", DistributionRepo)); } catch { }
            }
            EditorGUILayout.HelpBox(File.Exists(ghEnv)
                ? $"Publishing to GitHub Releases: {DistributionRepo} (private). The GitHub CLI's sign-in (gh auth login) or GITHUB_TOKEN in github.env is used to upload."
                : "Publishing to Cloudflare R2 (r2.env).", MessageType.None);

            EditorGUILayout.Space();
            GUILayout.Label("New release", h);
            version = EditorGUILayout.TextField("Version", version);
            title = EditorGUILayout.TextField("Title", title);
            GUILayout.Label("Release notes (shown on the website and in the launcher)");
            notes = EditorGUILayout.TextArea(notes, GUILayout.MinHeight(90));
            using (new EditorGUILayout.HorizontalScope())
            {
                buildWindows = EditorGUILayout.ToggleLeft("Windows x64", buildWindows, GUILayout.Width(130));
                buildMac = EditorGUILayout.ToggleLeft("macOS (Apple silicon + Intel)", buildMac);
            }
            makeAlphaZip = EditorGUILayout.ToggleLeft("Also make the standalone Windows zip (Builds/Release, for testers without the launcher)", makeAlphaZip);
            EditorGUILayout.HelpBox("Builds run in the background in a copy of the project on the SNBuild disk image (ND Mobile's exFAT format breaks Unity's player build), so Unity stays usable. Mac builds are signed: Developer ID + notarization when the certificate and the scallywag-notary profile are set up, otherwise ad-hoc.", MessageType.None);
            if (buildWindows && !BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                EditorGUILayout.HelpBox("Windows Build Support is not installed. Unity Hub > Installs > 6000.6.9f1 > Add modules > Windows Build Support (Mono).", MessageType.Error);
            var last = LastBuildSizes();
            if (last.Length > 0) EditorGUILayout.LabelField("Estimated build size", last);

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.enabled = !working && (buildWindows || buildMac) && !string.IsNullOrWhiteSpace(version);
                if (GUILayout.Button("Build and Test", GUILayout.Height(34))) BuildAndTest();
                GUI.enabled = !working && tested.Count > 0 && tested.All(t => t.ready);
                var bg = GUI.backgroundColor; GUI.backgroundColor = gold;
                if (GUILayout.Button($"Publish Update{(tested.Count > 0 ? " " + tested[0].version : "")}", GUILayout.Height(34))) Publish();
                GUI.backgroundColor = bg; GUI.enabled = true;
            }

            if (tested.Count > 0)
            {
                GUILayout.Label("Ready for approval", h);
                foreach (var t in tested)
                    EditorGUILayout.HelpBox($"{(t.platform == "mac" ? "macOS" : "Windows")} {t.version}{(t.previous != null ? $" (replaces {t.previous})" : " (first release)")}\n" +
                        $"Install size {Size(t.installSize)}, {t.fileCount} files. Changes: {t.added} new, {t.modified} modified, {t.removed} removed.\n" +
                        $"Players download {Size(t.updateDownloadBytes)}{(t.previous != null ? $" instead of the full {Size(t.fullDownloadBytes)}" : "")}.", t.ready ? MessageType.Info : MessageType.Warning);
            }

            EditorGUILayout.Space();
            GUILayout.Label("Status", h);
            var r = EditorGUILayout.GetControlRect(false, 20); EditorGUI.ProgressBar(r, progress, string.IsNullOrEmpty(progressLabel) ? status : progressLabel);

            EditorGUILayout.Space();
            GUILayout.Label("Rollback", h);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.enabled = !working;
                if (GUILayout.Button("Roll back Windows")) Rollback("windows");
                if (GUILayout.Button("Roll back macOS")) Rollback("mac");
                GUI.enabled = true;
            }
            EditorGUILayout.HelpBox("Rollback withdraws the live release; launchers go back to the previous one on their next check. You can also do this from nd-builds.com/scallywag-nights/admin.", MessageType.None);

            if (history.Count > 0)
            {
                GUILayout.Label("Release history", h);
                foreach (var e in history.Take(20))
                    EditorGUILayout.LabelField($"{Get(e, "platform")} {Get(e, "version")}  {Get(e, "status")}", $"{Get(e, "title")}  {Get(e, "publishedAt")?.Substring(0, Math.Min(10, Get(e, "publishedAt")?.Length ?? 0))}  {Size(Num(e, "totalSize"))}");
            }

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Log", h);
                if (GUILayout.Button("Copy", GUILayout.Width(60))) EditorGUIUtility.systemCopyBuffer = log.ToString();
                if (GUILayout.Button("Clear", GUILayout.Width(60))) log.Clear();
            }
            logScroll = EditorGUILayout.BeginScrollView(logScroll, GUILayout.MinHeight(160));
            EditorGUILayout.SelectableLabel(log.ToString(), EditorStyles.textArea, GUILayout.ExpandHeight(true), GUILayout.MinHeight(Mathf.Max(160, log.ToString().Split('\n').Length * 14)));
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndScrollView();
        }

        static string Size(long b) => b >= 1_000_000_000 ? $"{b / 1e9:F2} GB" : b >= 1_000_000 ? $"{b / 1e6:F1} MB" : $"{Math.Max(1, b / 1000)} KB";
        static string Get(Dictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out var v) && v != null ? v.ToString() : null;
        static long Num(Dictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out var v) && v != null ? Convert.ToInt64(Convert.ToDouble(v)) : 0;

        string LastBuildSizes()
        {
            var parts = new List<string>();
            foreach (var p in new[] { "windows", "mac" })
            {
                var size = EditorPrefs.GetString("SN.Release.lastSize." + p, "");
                if (size.Length > 0) parts.Add($"{(p == "mac" ? "macOS" : "Windows")} about {Size(long.Parse(size))}");
            }
            return string.Join(", ", parts);
        }

        void Log(string s) { log.AppendLine($"[{DateTime.Now:HH:mm:ss}] {s}"); logScroll.y = float.MaxValue; Repaint(); }

        // ------------------------------------------------------------ release tool (node)
        static string FindNode()
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.Personal);
            var candidates = new List<string> { "/opt/homebrew/bin/node", "/usr/local/bin/node", "/usr/bin/node" };
            var nvm = Path.Combine(home, ".nvm", "versions", "node");
            if (Directory.Exists(nvm)) candidates.InsertRange(0, Directory.GetDirectories(nvm).OrderByDescending(d => d).Select(d => Path.Combine(d, "bin", "node")));
            if (Application.platform == RuntimePlatform.WindowsEditor) candidates.Insert(0, @"C:\Program Files\nodejs\node.exe");
            return candidates.FirstOrDefault(File.Exists);
        }

        void RunTool(string args, Action<Dictionary<string, object>> result, Action done = null, Action<string> error = null)
        {
            var node = FindNode();
            if (node == null) { Log("Node.js was not found. Install it from nodejs.org (LTS) and reopen Unity."); working = false; return; }
            if (!File.Exists(ToolPath)) { Log("Missing " + ToolPath); working = false; return; }
            var psi = new ProcessStartInfo(node, $"\"{ToolPath}\" {args} --config \"{releaseHome}\"") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true, WorkingDirectory = ProjectRoot };
            onResult = result; onExit = done; onError = error; working = true;
            proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
            proc.OutputDataReceived += (_, e) => { if (e.Data != null) lock (lines) lines.Enqueue(e.Data); };
            proc.ErrorDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) lock (lines) lines.Enqueue("{\"event\":\"stderr\",\"message\":" + JsonQuote(e.Data) + "}"); };
            proc.Start(); proc.BeginOutputReadLine(); proc.BeginErrorReadLine();
        }

        void Pump()
        {
            bool any = false;
            while (true)
            {
                string l; lock (lines) { if (lines.Count == 0) break; l = lines.Dequeue(); }
                any = true;
                Dictionary<string, object> ev = null;
                try { ev = MiniJson.Parse(l) as Dictionary<string, object>; } catch { }
                if (ev == null) { Log(l); continue; }
                switch (Get(ev, "event"))
                {
                    case "log": Log(Get(ev, "message")); break;
                    case "stderr": Log("! " + Get(ev, "message")); break;
                    case "progress":
                        var total = Num(ev, "total"); progress = total > 0 ? (float)Num(ev, "done") / total : progress;
                        progressLabel = $"{Get(ev, "stage")} {(total > 0 ? $"{100f * Num(ev, "done") / total:F0}%" : "")} {Path.GetFileName(Get(ev, "file") ?? "")}"; break;
                    case "result": onResult?.Invoke(ev); break;
                    case "error": Log("ERROR: " + Get(ev, "message")); onError?.Invoke(Get(ev, "message")); break;
                }
            }
            if (proc != null && proc.HasExited)
            {
                lock (lines) if (lines.Count > 0) { Repaint(); return; }
                proc = null; working = false; progressLabel = ""; var exit = onExit; onExit = null; exit?.Invoke();
                any = true;
            }
            if (any) Repaint();
        }

        static string JsonQuote(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "").Replace("\t", " ") + "\"";

        void Refresh()
        {
            RunTool("status", r =>
            {
                var ch = r.TryGetValue("channels", out var c) ? c as Dictionary<string, object> : null;
                string Line(string p) { var x = ch != null && ch.TryGetValue(p, out var v) ? v as Dictionary<string, object> : null; return x == null ? "not published" : $"{Get(x, "version")} {Get(x, "title")} ({Get(x, "publishedAt")?.Substring(0, 10)}), {Size(Num(x, "totalSize"))}"; }
                liveSummary = $"Windows: {Line("windows")}\nmacOS: {Line("mac")}\nStorage: {Get(r, "remote")}, {Size(Num(r, "storageBytes"))} used";
                history = (r.TryGetValue("history", out var hh) && hh is Dictionary<string, object> hd && hd.TryGetValue("releases", out var rel) && rel is List<object> list) ? list.OfType<Dictionary<string, object>>().ToList() : new List<Dictionary<string, object>>();
            }, error: e => liveSummary = e);
        }

        void KeyGen()
        {
            RunTool("keygen", r =>
            {
                var pem = Get(r, "publicKeyPem");
                Directory.CreateDirectory(Path.GetDirectoryName(LauncherKeyPath));
                File.WriteAllText(LauncherKeyPath, pem);
                Log($"Release key {Get(r, "keyId")} ready. Public key written to Distribution/launcher/release-key.pub.pem: commit it so launcher builds trust your releases. Back up {releaseHome}/release-key.pem somewhere safe (not in git).");
            });
        }

        // ------------------------------------------------------------ build and test
        void BuildAndTest()
        {
            if (!Confirm("Build and Test", $"Build version {version} for {(buildWindows ? "Windows " : "")}{(buildMac ? "macOS" : "")}?\nThe build runs in the background in a copy of the project; Unity stays usable. Nothing is uploaded.", "Build")) return;
            tested.Clear(); log.Clear();
            PlayerSettings.bundleVersion = version;
            var platforms = new List<string>(); if (buildWindows) platforms.Add("windows"); if (buildMac) platforms.Add("mac");
            if (Application.platform == RuntimePlatform.OSXEditor)
            {
                // ND Mobile is exFAT and Unity's player build fails there: build in the APFS copy (ReleaseAutomation.BuildApfs)
                Log(ReleaseAutomation.BuildApfs(version, string.Join(",", platforms), buildWindows && makeAlphaZip));
                apfsLines = 0; nextPoll = 0; working = true; progress = 0;
                status = "Building in the background (copy of the project on the SNBuild disk image)…";
                EditorApplication.update -= PollApfs; EditorApplication.update += PollApfs;
                return;
            }
            var built = new List<(string platform, string dir, string launch)>();
            foreach (var p in platforms)
            {
                if (!ReleaseAutomation.BuildPlatform(p, version)) { status = "Build failed: see Builds/Release/automation.log"; return; }
                built.Add((p, Path.Combine(ProjectRoot, "Builds", "Release", version, p), ReleaseAutomation.LaunchName(p)));
            }
            PrepareNext(built, 0);
        }

        int apfsLines; double nextPoll;
        void PollApfs()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 2;
            string[] all; try { all = File.ReadAllLines(ReleaseAutomation.ApfsLog); } catch { return; }
            for (; apfsLines < all.Length; apfsLines++)
            {
                var l = all[apfsLines]; if (l.StartsWith("/dev/") || l.Contains("is deprecated") || l.Trim().Length == 0) continue;
                Log(l); status = l.Length > 120 ? l.Substring(0, 120) : l;
            }
            var last = all.LastOrDefault(l => l.Trim().Length > 0) ?? "";
            bool done = last.EndsWith("] DONE"), failed = last.Contains("] FAILED");
            if (!done && !failed) { progress = Mathf.Min(0.95f, progress + 0.002f); Repaint(); return; }
            EditorApplication.update -= PollApfs; working = false; progress = 1;
            if (failed) { status = "Build failed: see the log and Builds/Release/apfs-unity.log"; Repaint(); return; }
            var built = all.Where(l => l.StartsWith("RESULT ") && l.Split(' ')[2] == "OK").Select(l => l.Split(' ')[1])
                .Select(p => (p, ReleaseAutomation.ApfsBuildDir(version, p), ReleaseAutomation.LaunchName(p))).ToList();
            PrepareNext(built, 0);
        }

        // ------------------------------------------------------------ scripted use (Claude bridge, tests)
        static bool autoConfirm;
        bool makeAlphaZip;
        bool Confirm(string t, string m, string ok) => autoConfirm || EditorUtility.DisplayDialog(t, m, ok, "Cancel");

        /// Drives the window's own actions without dialogs: "refresh", "build <version> <windows|mac|windows,mac> [title...]",
        /// "publish [notes...]", "rollback <platform>", "report" (status, tested releases and the log).
        public static string Run(string command)
        {
            var w = GetWindow<ReleaseManager>("Release Manager");
            var a = command.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            autoConfirm = true;
            try
            {
                switch (a.Length > 0 ? a[0] : "report")
                {
                    case "refresh": w.Refresh(); break;
                    case "build":
                        if (w.working) return "busy: " + w.status;
                        w.version = a[1]; var p = a.Length > 2 ? a[2] : "windows,mac";
                        w.buildWindows = p.Contains("windows"); w.buildMac = p.Contains("mac");
                        if (a.Length > 3) w.title = string.Join(" ", a.Skip(3));
                        w.BuildAndTest(); break;
                    case "publish": if (a.Length > 1) w.notes = string.Join(" ", a.Skip(1)); w.Publish(); break;
                    case "rollback": w.Rollback(a[1]); break;
                }
            }
            finally { autoConfirm = false; }
            return $"status: {w.status}\nworking: {w.working}\nlive: {w.liveSummary}\ntested: {string.Join("; ", w.tested.Select(t => $"{t.platform} {t.version} ready={t.ready} files={t.fileCount} update={t.updateDownloadBytes} full={t.fullDownloadBytes} modified={t.modified} added={t.added} removed={t.removed}"))}\nlog:\n{w.log}";
        }

        void PrepareNext(List<(string platform, string dir, string launch)> built, int i)
        {
            if (i >= built.Count) { status = tested.Count > 0 ? "Tested. Review the sizes, then Publish Update." : "Nothing prepared"; progress = 1; Repaint(); return; }
            var b = built[i]; status = $"Comparing {b.platform} with the published version…"; progress = 0;
            RunTool($"prepare --platform {b.platform} --version {version} --build \"{b.dir}\" --launch \"{b.launch}\" --title {JsonQuoteArg(title)}", r =>
            {
                tested.Add(new PlatformResult
                {
                    platform = b.platform, version = version, previous = Get(r, "previous"), installSize = Num(r, "installSize"), updateDownloadBytes = Num(r, "updateDownloadBytes"),
                    fullDownloadBytes = Num(r, "fullDownloadBytes"), fileCount = (int)Num(r, "fileCount"), added = (r["added"] as List<object>)?.Count ?? 0,
                    modified = (r["modified"] as List<object>)?.Count ?? 0, removed = (r["removed"] as List<object>)?.Count ?? 0, buildPath = b.dir, ready = true,
                });
                Log($"{b.platform}: {Num(r, "fileCount")} files, update download {Size(Num(r, "updateDownloadBytes"))} (full {Size(Num(r, "fullDownloadBytes"))}).");
            }, () => PrepareNext(built, i + 1), e => status = "Prepare failed: " + e);
        }

        static string JsonQuoteArg(string s) => "\"" + (s ?? "").Replace("\"", "'") + "\"";

        // ------------------------------------------------------------ publish / rollback
        void Publish()
        {
            var summary = string.Join("\n", tested.Select(t => $"{t.platform} {t.version}: players download {Size(t.updateDownloadBytes)}"));
            if (!Confirm("Publish Update", $"Publish this release to every playtester?\n\n{summary}\n\nTitle: {title}\n\nLaunchers pick it up on their next check.", "Publish")) return;
            var notesFile = Path.Combine(releaseHome, "staging", $"notes-{version}.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(notesFile)); File.WriteAllText(notesFile, notes ?? "");
            PublishNext(0, notesFile);
        }

        void PublishNext(int i, string notesFile)
        {
            if (i >= tested.Count)
            {
                status = "Published"; Log("All platforms published. The website and launchers show the new version within a minute.");
                tested.Clear(); version = BumpPatch(version); title = ""; notes = ""; Refresh(); return;
            }
            var t = tested[i]; status = $"Uploading {t.platform} {t.version}…";
            RunTool($"publish --platform {t.platform} --version {t.version} --notes-file \"{notesFile}\"",
                r => Log($"{t.platform}: published ({Num(r, "uploadedChunks")} new chunks, {Size(Num(r, "uploadedBytes"))} uploaded)."),
                () => PublishNext(i + 1, notesFile), e => status = "Publish failed: " + e);
        }

        void Rollback(string platform)
        {
            if (!Confirm("Rollback", $"Withdraw the live {platform} release and send every {platform} launcher back to the previous version?", "Roll back")) return;
            RunTool($"rollback --platform {platform}", r => { var ch = r["channel"] as Dictionary<string, object>; Log($"{platform} rolled back to {Get(ch, "version")}."); }, Refresh);
        }
    }

    /// Minimal JSON reader for the release tool's output (objects, arrays, strings, numbers, booleans, null).
    static class MiniJson
    {
        public static object Parse(string s) { int i = 0; var v = Value(s, ref i); return v; }
        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            switch (s[i])
            {
                case '{':
                    var o = new Dictionary<string, object>(); i++; Ws(s, ref i);
                    if (s[i] == '}') { i++; return o; }
                    while (true) { Ws(s, ref i); var k = Str(s, ref i); Ws(s, ref i); i++; o[k] = Value(s, ref i); Ws(s, ref i); if (s[i++] == '}') return o; }
                case '[':
                    var a = new List<object>(); i++; Ws(s, ref i);
                    if (s[i] == ']') { i++; return a; }
                    while (true) { a.Add(Value(s, ref i)); Ws(s, ref i); if (s[i++] == ']') return a; }
                case '"': return Str(s, ref i);
                case 't': i += 4; return true;
                case 'f': i += 5; return false;
                case 'n': i += 4; return null;
                default:
                    int st = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                    return double.Parse(s.Substring(st, i - st), System.Globalization.CultureInfo.InvariantCulture);
            }
        }
        static string Str(string s, ref int i)
        {
            var sb = new StringBuilder(); i++;
            while (s[i] != '"')
            {
                if (s[i] == '\\')
                {
                    i++;
                    switch (s[i])
                    {
                        case 'n': sb.Append('\n'); break; case 't': sb.Append('\t'); break; case 'r': sb.Append('\r'); break; case 'b': sb.Append('\b'); break; case 'f': sb.Append('\f'); break;
                        case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; break;
                        default: sb.Append(s[i]); break;
                    }
                }
                else sb.Append(s[i]);
                i++;
            }
            i++; return sb.ToString();
        }
    }
}
