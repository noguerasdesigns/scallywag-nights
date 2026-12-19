// Remote command bridge for the Unity Editor.
// Drop a JSON file into <project>/Bridge/inbox/ and the editor runs it, writing the answer to
// <project>/Bridge/outbox/<id>.json. Console output goes to Bridge/log.txt and compiler messages to
// Bridge/compile.txt, so the project can be driven and checked without clicking through the editor.
// This assembly references none of the game code: it keeps working when the game scripts fail to compile.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ScallywagNights.Bridge
{
    [InitializeOnLoad]
    public static class ClaudeBridge
    {
        static readonly string Root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Bridge"));
        static readonly string Inbox = Path.Combine(Root, "inbox");
        static readonly string Outbox = Path.Combine(Root, "outbox");
        static readonly string LogFile = Path.Combine(Root, "log.txt");
        static readonly string CompileFile = Path.Combine(Root, "compile.txt");
        static readonly object LogLock = new object();
        static double nextPoll;
        static AddAndRemoveRequest packageRequest;
        static string packageId;
        static string pendingPlayId;
        static System.Threading.Timer wake;

        [Serializable] class Command { public string id; public string cmd; public string[] args; }

        static ClaudeBridge()
        {
            Directory.CreateDirectory(Inbox);
            Directory.CreateDirectory(Outbox);
            Application.logMessageReceivedThreaded -= OnLog;
            Application.logMessageReceivedThreaded += OnLog;
            CompilationPipeline.assemblyCompilationFinished -= OnCompiled;
            CompilationPipeline.assemblyCompilationFinished += OnCompiled;
            CompilationPipeline.compilationStarted -= OnCompileStart;
            CompilationPipeline.compilationStarted += OnCompileStart;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged -= OnPlayMode;
            EditorApplication.playModeStateChanged += OnPlayMode;
            // The editor slows its update loop when it is in the background; this keeps it ticking.
            wake?.Dispose();
            wake = new System.Threading.Timer(_ => EditorApplication.QueuePlayerLoopUpdate(), null, 500, 500);
            File.WriteAllText(Path.Combine(Root, "status.txt"), $"ready {DateTime.UtcNow:o} unity {Application.unityVersion}\n");
        }

        static void OnCompileStart(object _) { try { File.WriteAllText(CompileFile, $"compiling {DateTime.UtcNow:o}\n"); } catch { } }

        static void OnCompiled(string assembly, CompilerMessage[] messages)
        {
            var sb = new StringBuilder();
            foreach (var m in messages)
                if (m.type == CompilerMessageType.Error || m.type == CompilerMessageType.Warning && !m.message.Contains("CS0618"))
                    sb.AppendLine($"{m.type} {Path.GetFileName(assembly)} {m.file}:{m.line} {m.message}");
            try { File.AppendAllText(CompileFile, $"done {Path.GetFileName(assembly)} errors={messages.Count(m => m.type == CompilerMessageType.Error)}\n" + sb); } catch { }
        }

        static void OnLog(string message, string stack, LogType type)
        {
            var line = $"[{DateTime.Now:HH:mm:ss}] {type}: {message}\n";
            if (type == LogType.Exception || type == LogType.Error) line += stack.Split('\n').Take(6).Aggregate("", (a, s) => a + "    " + s + "\n");
            lock (LogLock) { try { File.AppendAllText(LogFile, line); } catch { } }
        }

        static void OnPlayMode(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.EnteredPlayMode && pendingPlayId != null) { Reply(pendingPlayId, true, "entered play mode"); pendingPlayId = null; }
        }

        static void Tick()
        {
            if (packageRequest != null && packageRequest.IsCompleted)
            {
                var ok = packageRequest.Status == StatusCode.Success;
                Reply(packageId, ok, ok ? string.Join(", ", packageRequest.Result.Select(p => p.name + "@" + p.version)) : packageRequest.Error?.message);
                packageRequest = null;
            }
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 0.4;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            string[] files;
            try { files = Directory.GetFiles(Inbox, "*.json").OrderBy(f => f).ToArray(); } catch { return; }
            foreach (var f in files)
            {
                Command c;
                try { var text = File.ReadAllText(f); if (string.IsNullOrWhiteSpace(text)) continue; c = JsonUtility.FromJson<Command>(text); if (c == null || c.cmd == null) continue; File.Move(f, f + ".taken"); }
                catch (Exception e) { Debug.LogWarning("[bridge] bad command " + f + ": " + e.Message); try { File.Move(f, f + ".bad"); } catch { } continue; }
                Run(c);
                // A command that reloads the domain or changes play mode ends this tick.
                if (c.cmd == "refresh" || c.cmd == "play" || c.cmd == "stop" || c.cmd == "packages") break;
            }
        }

        static void Run(Command c)
        {
            var a = c.args ?? new string[0];
            try
            {
                switch (c.cmd)
                {
                    case "ping": Reply(c.id, true, $"pong {Application.unityVersion} playing={EditorApplication.isPlaying} scene={EditorSceneManager.GetActiveScene().path}"); break;
                    case "refresh":
                        Reply(c.id, true, "refreshing");
                        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                        break;
                    case "packages":
                        packageId = c.id;
                        packageRequest = Client.AddAndRemove(a, null);
                        break;
                    case "menu": Reply(c.id, EditorApplication.ExecuteMenuItem(a[0]), a[0]); break;
                    case "open": EditorSceneManager.OpenScene(a[0]); Reply(c.id, true, a[0]); break;
                    case "save": EditorSceneManager.SaveOpenScenes(); Reply(c.id, true, "saved"); break;
                    case "play": pendingPlayId = c.id; EditorApplication.isPlaying = true; break;
                    case "stop": EditorApplication.isPlaying = false; Reply(c.id, true, "stopped"); break;
                    case "exec": Reply(c.id, true, Exec(a[0], a.Skip(1).ToArray())); break;
                    case "shot": Reply(c.id, true, Shot(a.Length > 0 ? a[0] : "shot.png", a.Length > 1 ? int.Parse(a[1]) : 1280, a.Length > 2 ? int.Parse(a[2]) : 720)); break;
                    case "clearlog": lock (LogLock) File.WriteAllText(LogFile, ""); Reply(c.id, true, "cleared"); break;
                    default: Reply(c.id, false, "unknown command " + c.cmd); break;
                }
            }
            catch (Exception e) { Reply(c.id, false, e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        }

        // Calls a public static method, e.g. "ScallywagNights.EditorTools.CityImport.Build", in any loaded assembly.
        static string Exec(string path, string[] args)
        {
            var dot = path.LastIndexOf('.');
            var typeName = path.Substring(0, dot); var method = path.Substring(dot + 1);
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetType(typeName)).FirstOrDefault(t => t != null);
            if (type == null) throw new Exception("type not found: " + typeName);
            var m = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).FirstOrDefault(x => x.Name == method && x.GetParameters().Length == args.Length);
            if (m == null) throw new Exception("method not found: " + path + "/" + args.Length);
            var ps = m.GetParameters();
            var values = args.Select((s, i) => Convert.ChangeType(s, ps[i].ParameterType, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            // A Diagnostics hook means an automated test is driving play mode: keep it out of the player's saves and city history.
            if (typeName == "ScallywagNights.Diagnostics" && Application.isPlaying)
                AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetType("ScallywagNights.Game.GameState")).FirstOrDefault(t => t != null)?.GetMethod("EnterHarness")?.Invoke(null, null);
            var r = m.Invoke(null, values);
            return r == null ? "ok" : r.ToString();
        }

        // Renders the main camera (or the scene view camera outside play mode) to Bridge/<name>.
        static string Shot(string name, int w, int h)
        {
            var cam = Camera.main;
            if (cam == null && SceneView.lastActiveSceneView != null) cam = SceneView.lastActiveSceneView.camera;
            if (cam == null) cam = UnityEngine.Object.FindObjectsByType<Camera>().FirstOrDefault();
            if (cam == null) throw new Exception("no camera");
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var prev = cam.targetTexture; cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prev;
            var old = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = old;
            var path = Path.Combine(Root, name);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
            return path;
        }

        static void Reply(string id, bool ok, string text)
        {
            try { File.WriteAllText(Path.Combine(Outbox, (id ?? "noid") + ".json"), JsonUtility.ToJson(new Answer { id = id, ok = ok, text = text, time = DateTime.UtcNow.ToString("o") })); } catch { }
        }
        [Serializable] class Answer { public string id; public bool ok; public string text; public string time; }
    }
}
