// Scallywag Nights ▸ Weapon Hand Preview: pose any character with any kit weapon in edit mode (no Play Mode), tune the
// weapon's hand preset finger by finger and its wrist offsets, and see the result rendered at once. Also runs the
// character × weapon test sheet (ContactSheet) that renders every playable rig holding every weapon and measures wrist
// reach, fingertip clipping and floating, writing Bridge/hand_sheet_*.png and Bridge/hand_report.md.
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Characters;
using ScallywagNights.Game;

namespace ScallywagNights.EditorTools
{
    public class WeaponHandPreview : EditorWindow
    {
        static readonly string[] Arts = { "EW01", "EW02", "EW03", "EW05", "EW06" };
        static readonly float[] ArtLength = { .2f, .45f, .88f, .9f, 1.15f };
        const string AssetPath = "Assets/ScallywagNights/Resources/WeaponHandPresets.asset";
        public static bool Markers;
        public static string ResetPresets() { var a = EnsureAsset(); a.presets = WeaponHandPresets.Defaults.All(); EditorUtility.SetDirty(a); AssetDatabase.SaveAssets(); WeaponHandPresets.Reload(); return "presets reset to defaults: " + a.presets.Count; }
        public static string SetMarkers(string on) { Markers = on == "1"; return "markers " + Markers; }
        static readonly Vector3 StageAt = new Vector3(0, 800, 0);

        int charIndex, artIndex; float raise = 1, trigger, reload, orbit = 35, pitch = 8, dist = 1.1f;
        Vector2 scroll; RenderTexture rt; SerializedObject so; string metrics = "";

        [MenuItem("Scallywag Nights/Weapon Hand Preview")]
        public static void Open() => GetWindow<WeaponHandPreview>("Weapon Hands");

        static List<CharacterEntry> Characters() =>
            Resources.Load<CharacterCatalog>("CharacterCatalog").characters.Where(c => c.prefab && c.avatar && c.avatar.isHuman).ToList();

        public static WeaponHandPresets EnsureAsset()
        {
            var a = AssetDatabase.LoadAssetAtPath<WeaponHandPresets>(AssetPath);
            if (!a)
            {
                a = CreateInstance<WeaponHandPresets>(); a.presets = WeaponHandPresets.Defaults.All();
                AssetDatabase.CreateAsset(a, AssetPath); AssetDatabase.SaveAssets(); WeaponHandPresets.Reload();
            }
            return a;
        }

        void OnDisable() { if (rt) { rt.Release(); DestroyImmediate(rt); } }

        void OnGUI()
        {
            var chars = Characters(); if (chars.Count == 0) { GUILayout.Label("No humanoid characters in the catalog."); return; }
            var asset = EnsureAsset(); if (so == null || so.targetObject != asset) so = new SerializedObject(asset);
            EditorGUI.BeginChangeCheck();
            charIndex = EditorGUILayout.Popup("Character", Mathf.Clamp(charIndex, 0, chars.Count - 1), chars.Select(c => $"{c.id} ({c.displayName})").ToArray());
            artIndex = EditorGUILayout.Popup("Weapon", artIndex, Arts.Select(a => $"{a}  {asset.Get(a)?.label}").ToArray());
            raise = EditorGUILayout.Slider("Raise (low ready → aim)", raise, 0, 1);
            trigger = EditorGUILayout.Slider("Trigger finger", trigger, 0, 1);
            reload = EditorGUILayout.Slider("Reload", reload, 0, 1);
            orbit = EditorGUILayout.Slider("Camera orbit", orbit, -180, 180); pitch = EditorGUILayout.Slider("Camera pitch", pitch, -40, 60); dist = EditorGUILayout.Slider("Camera distance", dist, .4f, 3);
            bool viewChanged = EditorGUI.EndChangeCheck();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            GUILayout.BeginHorizontal();
            if (rt) GUILayout.Label(rt, GUILayout.Width(512), GUILayout.Height(512));
            GUILayout.BeginVertical();
            so.Update();
            var list = so.FindProperty("presets"); SerializedProperty el = null;
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).FindPropertyRelative("art").stringValue == Arts[artIndex]) el = list.GetArrayElementAtIndex(i);
            EditorGUI.BeginChangeCheck();
            if (el != null)
            {
                EditorGUILayout.PropertyField(el.FindPropertyRelative("support"));
                EditorGUILayout.PropertyField(el.FindPropertyRelative("rightOffset")); EditorGUILayout.PropertyField(el.FindPropertyRelative("rightRotation"));
                EditorGUILayout.PropertyField(el.FindPropertyRelative("leftOffset")); EditorGUILayout.PropertyField(el.FindPropertyRelative("leftRotation"));
                EditorGUILayout.PropertyField(el.FindPropertyRelative("magwell")); EditorGUILayout.PropertyField(el.FindPropertyRelative("equipTime"));
                EditorGUILayout.PropertyField(el.FindPropertyRelative("firing"), true);
                EditorGUILayout.PropertyField(el.FindPropertyRelative("trigger"), true);
                EditorGUILayout.PropertyField(el.FindPropertyRelative("supportHand"), true);
            }
            EditorGUILayout.PropertyField(so.FindProperty("relaxed"), true); EditorGUILayout.PropertyField(so.FindProperty("reloadGrab"), true);
            bool presetChanged = EditorGUI.EndChangeCheck();
            if (presetChanged) { so.ApplyModifiedProperties(); EditorUtility.SetDirty(asset); }
            if (GUILayout.Button("Save presets")) AssetDatabase.SaveAssets();
            if (GUILayout.Button("Reset this weapon to defaults")) { Undo.RecordObject(asset, "Reset preset"); asset.presets.RemoveAll(p => p.art == Arts[artIndex]); asset.Get(Arts[artIndex]); EditorUtility.SetDirty(asset); presetChanged = true; so = null; }
            if (GUILayout.Button("Run character × weapon test sheet")) Debug.Log(ContactSheet());
            EditorGUILayout.HelpBox(metrics, MessageType.None);
            GUILayout.EndVertical(); GUILayout.EndHorizontal();
            EditorGUILayout.EndScrollView();
            if (viewChanged || presetChanged || !rt)
            {
                if (!rt) rt = new RenderTexture(512, 512, 24);
                metrics = Pose(chars[Mathf.Clamp(charIndex, 0, chars.Count - 1)], Arts[artIndex], ArtLength[artIndex], raise, trigger, reload, orbit, pitch, dist, rt);
                Repaint();
            }
        }

        // Spawn, pose, hold, render, clean up. Returns the metrics line.
        static string Pose(CharacterEntry e, string art, float length, float raise, float trigger, float reload, float orbit, float pitch, float dist, RenderTexture target)
        {
            bool sampled = false; GameObject ch = null; var holder = new WeaponGrip.Holder { preview = true }; GameObject camGo = null;
            try
            {
                ch = (GameObject)Object.Instantiate(e.prefab, StageAt, Quaternion.identity); ch.hideFlags = HideFlags.HideAndDontSave;
                foreach (var mb in ch.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
                var an = ch.GetComponentInChildren<Animator>(); an.avatar = e.avatar; an.Rebind();
                // the Animator does not evaluate in edit mode: sample the idle clip so arms not on the gun hang as in game
                var clips = an.runtimeAnimatorController ? an.runtimeAnimatorController.animationClips : new AnimationClip[0];
                var idle = clips.FirstOrDefault(c => c && c.name.ToLowerInvariant().Contains("idle")) ?? clips.FirstOrDefault(c => c);
                if (idle) { if (!AnimationMode.InAnimationMode()) AnimationMode.StartAnimationMode(); AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(an.gameObject, idle, .5f); AnimationMode.EndSampling(); sampled = true; }
                if (!holder.BuildArt(art, length)) return "weapon kit missing";
                holder.trigger = trigger; holder.reload = reload;
                var aim = Quaternion.AngleAxis(4, ch.transform.right) * ch.transform.forward;
                if (!holder.Hold(an, ch.transform, aim, -2, raise, null, false)) return $"{e.id}: can't hold (no humanoid arms)";
                var m = holder.Metrics(out _);
                if (Markers)
                {
                    void Dot(Vector3 at, Color c) { var d = GameObject.CreatePrimitive(PrimitiveType.Sphere); d.hideFlags = HideFlags.HideAndDontSave; Object.DestroyImmediate(d.GetComponent<Collider>()); d.transform.SetParent(ch.transform, true); d.transform.position = at; d.transform.localScale = Vector3.one * .02f; var mat = new Material(Shader.Find("HDRP/Unlit")); mat.SetColor("_UnlitColor", c); d.GetComponent<Renderer>().sharedMaterial = mat; }
                    Dot(holder.LastRight.pos, Color.red); Dot(holder.Right.PalmCentre(), Color.green); Dot(holder.Right.hand.position, Color.blue);
                    if (holder.Right.middle) Dot(holder.Right.middle.position, Color.yellow);
                }
                var head = an.GetBoneTransform(HumanBodyBones.Head); var hips = an.GetBoneTransform(HumanBodyBones.Hips);
                var focus = holder.Right != null && holder.Left != null ? (holder.Right.hand.position + holder.Left.hand.position) * .5f : ch.transform.position + Vector3.up * 1.3f;
                camGo = new GameObject("Hand preview lights") { hideFlags = HideFlags.DontSave };
                var dirv = Quaternion.Euler(pitch, 180 + orbit, 0) * Vector3.forward;
                camGo.transform.position = focus - dirv * dist; camGo.transform.rotation = Quaternion.LookRotation(dirv);
                Key(camGo.transform, new Vector3(.6f, .8f, -.4f), new Color(1, .96f, .9f), 120); Key(camGo.transform, new Vector3(-.9f, .3f, .3f), new Color(.75f, .85f, 1), 50);
                // A camera created here is skipped by HDRP in edit mode, so borrow the scene view's camera (as the bridge's
                // screenshot does), point it at the stage, render, and put it back.
                var sv = SceneView.lastActiveSceneView; var cam = sv ? sv.camera : null; if (!cam) return "no scene view open to render with";
                var pp = cam.transform.position; var pr = cam.transform.rotation; var pf = cam.fieldOfView; var pn = cam.nearClipPlane; var pt = cam.targetTexture;
                try
                {
                    cam.transform.SetPositionAndRotation(camGo.transform.position, camGo.transform.rotation); cam.fieldOfView = 35; cam.nearClipPlane = .05f;
                    for (int i = 0; i < 3; i++) { cam.targetTexture = target; cam.Render(); }
                }
                finally { cam.transform.SetPositionAndRotation(pp, pr); cam.fieldOfView = pf; cam.nearClipPlane = pn; cam.targetTexture = pt; }
                return $"{e.id} {art}: fingers R{holder.Right?.FingerCount}/L{holder.Left?.FingerCount}  {m}";
            }
            finally { holder.Dispose(); if (ch) Object.DestroyImmediate(ch); if (camGo) Object.DestroyImmediate(camGo); if (sampled && AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode(); }
        }

        static void Key(Transform cam, Vector3 local, Color c, float lumens)
        {
            var l = new GameObject("key").AddComponent<Light>(); l.gameObject.hideFlags = HideFlags.HideAndDontSave; l.transform.SetParent(cam, false); l.transform.localPosition = local;
            l.type = LightType.Point; l.lightUnit = LightUnit.Lumen; l.intensity = lumens; l.color = c; l.range = 6; l.shadows = LightShadows.None; l.gameObject.AddComponent<HDAdditionalLightData>();
        }
        static void Render(Camera cam, RenderTexture rt)
        {
            cam.targetTexture = rt; cam.Render();
        }

        // Every playable rig with every weapon (aimed, trigger on), one row per character. Returns a summary.
        public static string ContactSheet()
        {
            EnsureAsset();
            var chars = Resources.Load<CharacterCatalog>("CharacterCatalog").characters.Where(c => c.playable && c.prefab && c.avatar && c.avatar.isHuman).ToList();
            const int T = 200; int cols = Arts.Length + 1, perSheet = 16;
            var rt = new RenderTexture(T, T, 24);
            var report = new StringBuilder("# Weapon hands: every playable character × every weapon\n\nAimed, finger on the trigger. `!` = wrist more than 3 cm off its target, or fingertips clipping into / floating off the grip.\n\n| character | fingers | " + string.Join(" | ", Arts) + " |\n|---|---|" + string.Concat(Arts.Select(_ => "---|")) + "\n");
            int sheets = 0, problems = 0;
            for (int start = 0; start < chars.Count; start += perSheet)
            {
                var rows = chars.Skip(start).Take(perSheet).ToList();
                var sheet = new Texture2D(T * cols, T * rows.Count, TextureFormat.RGB24, false);
                var px = sheet.GetPixels32(); for (int i = 0; i < px.Length; i++) px[i] = new Color32(30, 32, 36, 255); sheet.SetPixels32(px);
                for (int r = 0; r < rows.Count; r++)
                {
                    var e = rows[r]; var cells = new List<string>(); int fingers = 0;
                    for (int a = 0; a < Arts.Length; a++)
                    {
                        var line = Pose(e, Arts[a], ArtLength[a], 1, 1, 0, 35, 8, .85f, rt);
                        if (line.Contains("!")) problems++;
                        var fi = line.IndexOf("fingers R"); if (fi >= 0) int.TryParse(new string(line.Skip(fi + 9).TakeWhile(char.IsDigit).ToArray()), out fingers);
                        cells.Add(line.Contains("R: wrist") ? line.Substring(line.IndexOf("R: wrist")).Replace("|", "/").Trim() : line);
                        RenderTexture.active = rt; var tile = new Texture2D(T, T, TextureFormat.RGB24, false); tile.ReadPixels(new Rect(0, 0, T, T), 0, 0); tile.Apply(); RenderTexture.active = null;
                        sheet.SetPixels((a + 1) * T, (rows.Count - 1 - r) * T, T, T, tile.GetPixels()); Object.DestroyImmediate(tile);
                    }
                    Label(sheet, 4, (rows.Count - 1 - r) * T + T / 2, e.id);
                    report.Append($"| {e.id} | {fingers}/5 | {string.Join(" | ", cells)} |\n");
                }
                sheet.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, $"../Bridge/hand_sheet_{++sheets}.png"), sheet.EncodeToPNG());
                Object.DestroyImmediate(sheet);
            }
            rt.Release(); Object.DestroyImmediate(rt);
            report.Append($"\n{chars.Count} characters × {Arts.Length} weapons, {problems} flagged. Columns in the sheets: name, then {string.Join(", ", Arts)}.\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../Bridge/hand_report.md"), report.ToString());
            return $"{sheets} sheets, {chars.Count} characters, {problems} flagged";
        }

        // Render one character/weapon to Bridge/hand_one.png (for checking a single combination from the bridge).
        public static string One(string id, string art, string raise, string trigger, string reload, string orbit, string distance)
        {
            EnsureAsset(); var e = Characters().FirstOrDefault(c => c.id == id); if (e == null) return "no " + id;
            int a = System.Array.IndexOf(Arts, art); if (a < 0) return "no " + art;
            var rt = new RenderTexture(512, 512, 24);
            var line = Pose(e, art, ArtLength[a], float.Parse(raise), float.Parse(trigger), float.Parse(reload), float.Parse(orbit), 8, float.Parse(distance), rt);
            RenderTexture.active = rt; var tex = new Texture2D(512, 512, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); tex.Apply(); RenderTexture.active = null;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "../Bridge/hand_one.png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
            return line;
        }

        // A tiny 3×5 pixel font, enough to name each row.
        static void Label(Texture2D t, int x, int y, string s)
        {
            const string glyphs = "abcdefghijklmnopqrstuvwxyz0123456789_-";
            string[] font = { "111101111101101", "110101110101110", "111100100100111", "110101101101110", "111100110100111", "111100110100100", "111100101101111", "101101111101101", "111010010010111", "001001001101111", "101110100110101", "100100100100111", "101111111101101", "111101101101101", "111101101101111", "111101111100100", "111101101111001", "111101110101101", "111100111001111", "111010010010010", "101101101101111", "101101101101010", "101101111111101", "101101010101101", "101101111010010", "111001010100111", "111101101101111", "010110010010111", "111001111100111", "111001111001111", "101101111001001", "111100111001111", "111100111101111", "111001001001001", "111101111101111", "111101111001111", "000000000000111", "000000111000000" };
            int cx = x;
            foreach (var c in s.ToLowerInvariant())
            {
                int g = glyphs.IndexOf(c); if (g < 0) { cx += 8; continue; }
                for (int row = 0; row < 5; row++) for (int col = 0; col < 3; col++) if (font[g][row * 3 + col] == '1')
                    for (int dy = 0; dy < 2; dy++) for (int dx = 0; dx < 2; dx++) t.SetPixel(cx + col * 2 + dx, y + (4 - row) * 2 + dy, Color.white);
                cx += 8;
            }
        }
    }
}
