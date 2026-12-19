// Tools ▸ Scallywag Nights ▸ Weapon Alignment Editor
// Line a weapon up by eye instead of by numbers. The editor puts one character and one weapon in the Scene view (edit
// mode, nothing is saved into the scene), parents the weapon to the character's right hand bone and selects it, so the
// ordinary Unity move / rotate handles place it. A second object, the left hand target, is dragged the same way and the
// left arm reaches for it. Any clip on the character (your Mixamo uploads included) can be scrubbed or played, and a
// second clip blended in to check a transition. Finger bones are listed per hand, and each finger can be posed with
// sliders on top of the animation. The result is saved per character and weapon as a WeaponAlignmentPreset.
// Copying a saved alignment to other rigs is locked until you tick "Approved".
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using ScallywagNights.Characters;
using ScallywagNights.Game;

namespace ScallywagNights.EditorTools
{
    public class WeaponAlignmentEditor : EditorWindow
    {
        const string PresetRoot = "Assets/ScallywagNights/Resources/WeaponAlignments";
        static readonly string[] KitArts = { "EW01", "EW02", "EW03", "EW05", "EW06" };
        static readonly string[] KitNames = { "EW01 · Handgun", "EW02 · Compact (SMG / shotgun)", "EW03 · Rifle (AK)", "EW05 · Rifle (M4 / SAW)", "EW06 · Sniper" };
        static readonly float[] KitLength = { .2f, .45f, .88f, .9f, 1.15f };
        static readonly string[] FingerNames = { "Index", "Middle", "Ring", "Little", "Thumb" };
        static readonly string[] JointNames = { "Proximal", "Intermediate", "Distal" };
        static readonly Vector3 StageAt = new Vector3(0, 500, 0);

        // ----- selection -----
        int charIndex, weaponIndex; GameObject customWeapon; string charId = "alien_worker"; string weaponId = "EW01";
        // ----- preview objects (DontSave) -----
        GameObject root, character, weapon; Transform leftTarget; Animator anim; WeaponGrip.Hand rh, lh;
        PlayableGraph graph; AnimationMixerPlayable mixer; AnimationClipPlayable playA, playB; AnimationClip clipA, clipB; bool graphOk;
        // ----- authoring state -----
        WeaponAlignmentPreset preset; bool dirty;
        float timeA, timeB, blend; bool playing, playTransition; double lastTick; float transitionT;
        bool showRightFingers = true, showLeftFingers, showBones, showRig = true;
        Vector2 scroll; string status = "";
        List<CharacterEntry> chars;

        [MenuItem("Tools/Scallywag Nights/Weapon Alignment Editor")]
        public static void Open() { var w = GetWindow<WeaponAlignmentEditor>("Weapon Alignment"); w.minSize = new Vector2(420, 560); }

        void OnEnable() { EditorApplication.update += Tick; SceneView.duringSceneGui += OnScene; chars = Characters(); }
        void OnDisable() { EditorApplication.update -= Tick; SceneView.duringSceneGui -= OnScene; Teardown(); }

        static List<CharacterEntry> Characters()
        {
            var cat = Resources.Load<CharacterCatalog>("CharacterCatalog");
            return cat ? cat.characters.Where(c => c.prefab && c.avatar && c.avatar.isHuman).OrderByDescending(c => c.playable).ThenBy(c => c.displayName).ToList() : new List<CharacterEntry>();
        }

        // =====================================================================================================
        // GUI
        // =====================================================================================================
        void OnGUI()
        {
            chars ??= Characters();
            if (chars.Count == 0) { EditorGUILayout.HelpBox("No humanoid characters in the catalog.", MessageType.Error); return; }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("Pairing", EditorStyles.boldLabel);
            charIndex = Mathf.Max(0, chars.FindIndex(c => c.id == charId));
            int ci = EditorGUILayout.Popup("Character", charIndex, chars.Select(c => $"{c.displayName} ({c.id}){(c.playable ? "" : "  · not playable")}").ToArray());
            weaponIndex = System.Array.IndexOf(KitArts, weaponId); if (customWeapon) weaponIndex = KitArts.Length;
            int wi = EditorGUILayout.Popup("Weapon", Mathf.Max(0, weaponIndex), KitNames.Concat(new[] { "Custom prefab…" }).ToArray());
            GameObject cw = customWeapon;
            if (wi == KitArts.Length) cw = (GameObject)EditorGUILayout.ObjectField("Weapon prefab", customWeapon, typeof(GameObject), false);
            bool pairingChanged = chars[ci].id != charId || (wi < KitArts.Length ? (customWeapon != null || KitArts[wi] != weaponId) : cw != customWeapon);
            if (pairingChanged)
            {
                if (dirty && !EditorUtility.DisplayDialog("Unsaved alignment", "Discard the unsaved changes to this alignment?", "Discard", "Keep editing")) { }
                else { charId = chars[ci].id; if (wi < KitArts.Length) { weaponId = KitArts[wi]; customWeapon = null; } else { customWeapon = cw; weaponId = cw ? cw.name : weaponId; } if (root) Build(); }
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(root ? "Rebuild preview" : "Start preview", GUILayout.Height(28))) Build();
            GUI.enabled = root; if (GUILayout.Button("End preview", GUILayout.Height(28))) Teardown(); GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
            if (!root) { EditorGUILayout.HelpBox("Start the preview: the character appears in the Scene view with the weapon in its right hand.\nNothing is added to your scene file.", MessageType.Info); EditorGUILayout.EndScrollView(); return; }

            Section("1 · Place the weapon");
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Select weapon (W move / E rotate)")) SelectForHandles(weapon);
            if (GUILayout.Button("Frame hands")) Frame();
            EditorGUILayout.EndHorizontal();
            EditorGUI.BeginChangeCheck();
            var wp = EditorGUILayout.Vector3Field("Position (hand local)", weapon.transform.localPosition);
            var wr = EditorGUILayout.Vector3Field("Rotation (hand local)", weapon.transform.localEulerAngles);
            var ws = EditorGUILayout.FloatField("Scale", weapon.transform.localScale.x);
            if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(weapon.transform, "Weapon alignment"); weapon.transform.localPosition = wp; weapon.transform.localEulerAngles = wr; weapon.transform.localScale = Vector3.one * Mathf.Max(.01f, ws); }
            EditorGUILayout.HelpBox("The weapon starts at the wrist. Select it and use the Scene view handles (W move, E rotate) until the grip sits in the palm.", MessageType.None);

            Section("2 · Left hand");
            preset.useLeftHand = EditorGUILayout.Toggle("Left hand on the weapon", preset.useLeftHand);
            if (preset.useLeftHand)
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Select left hand target")) SelectForHandles(leftTarget.gameObject);
                if (GUILayout.Button("Reset target")) PlaceLeftTargetDefault();
                EditorGUILayout.EndHorizontal();
                EditorGUI.BeginChangeCheck();
                var lp = EditorGUILayout.Vector3Field("Target position (weapon local)", leftTarget.localPosition);
                var lr = EditorGUILayout.Vector3Field("Target rotation (weapon local)", leftTarget.localEulerAngles);
                if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(leftTarget, "Left target"); leftTarget.localPosition = lp; leftTarget.localEulerAngles = lr; }
                EditorGUILayout.HelpBox("The target is the left wrist: move it where the wrist should be, rotate it to turn the hand. The arm bends to reach it.", MessageType.None);
            }

            Section("3 · Animation");
            var clips = Clips();
            var names = new[] { "(bind pose)" }.Concat(clips.Select(c => c.name)).ToArray();
            int ia = clipA ? clips.IndexOf(clipA) + 1 : 0, ib = clipB ? clips.IndexOf(clipB) + 1 : 0;
            int na = EditorGUILayout.Popup("Hold / aim clip", ia, names);
            if (na != ia) { clipA = na == 0 ? null : clips[na - 1]; preset.holdClip = clipA ? clipA.name : null; RebuildGraph(); dirty = true; }
            if (clipA) timeA = EditorGUILayout.Slider("Time", timeA, 0, clipA.length);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(playing ? "❚❚ Pause" : "▶ Play")) { playing = !playing; lastTick = EditorApplication.timeSinceStartup; }
            if (GUILayout.Button("⟲ Start")) { timeA = timeB = 0; }
            EditorGUILayout.EndHorizontal();
            int nb = EditorGUILayout.Popup("Transition to", ib, names);
            if (nb != ib) { clipB = nb == 0 ? null : clips[nb - 1]; preset.transitionClip = clipB ? clipB.name : null; RebuildGraph(); }
            if (clipB)
            {
                blend = EditorGUILayout.Slider("Blend A → B", blend, 0, 1);
                timeB = EditorGUILayout.Slider("Time in B", timeB, 0, clipB.length);
                if (GUILayout.Button("▶ Play transition (0.35 s blend)")) { playTransition = true; transitionT = 0; blend = 0; playing = true; lastTick = EditorApplication.timeSinceStartup; }
            }

            Section("4 · Fingers");
            preset.authoredFingers = EditorGUILayout.ToggleLeft("Use the authored finger poses (off: fingers as the clip has them)", preset.authoredFingers);
            showRightFingers = EditorGUILayout.Foldout(showRightFingers, $"Right hand ({(rh != null ? rh.FingerCount : 0)}/5 fingers rigged)", true);
            if (showRightFingers) preset.rightFingers = PoseSliders(preset.rightFingers, rh);
            showLeftFingers = EditorGUILayout.Foldout(showLeftFingers, $"Left hand ({(lh != null ? lh.FingerCount : 0)}/5 fingers rigged)", true);
            if (showLeftFingers) preset.leftFingers = PoseSliders(preset.leftFingers, lh);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Fingers: start from this weapon's default")) { DefaultFingers(); dirty = true; }
            if (GUILayout.Button("Fingers: open")) { preset.rightFingers = default; preset.leftFingers = default; dirty = true; }
            EditorGUILayout.EndHorizontal();

            Section("5 · Rig check");
            showRig = EditorGUILayout.Foldout(showRig, RigVerdict(out var type), true);
            if (showRig) EditorGUILayout.HelpBox(RigDetail(), type);
            showBones = EditorGUILayout.Foldout(showBones, "Finger bone assignments", true);
            if (showBones) BoneTable();
            if (GUILayout.Button("Audit every character's rig (writes Bridge/rig_audit.md)")) status = HandRigAudit.Run();

            Section("6 · Save");
            preset.notes = EditorGUILayout.TextField("Notes", preset.notes);
            bool was = preset.approved;
            preset.approved = EditorGUILayout.ToggleLeft("Approved: this alignment looks right to me", preset.approved);
            if (was != preset.approved) dirty = true;
            EditorGUILayout.BeginHorizontal();
            GUI.backgroundColor = dirty ? new Color(1f, .85f, .4f) : Color.white;
            if (GUILayout.Button(dirty ? "Save alignment *" : "Save alignment", GUILayout.Height(30))) Save();
            GUI.backgroundColor = Color.white;
            if (GUILayout.Button("Revert to saved", GUILayout.Height(30))) { LoadPreset(); ApplyPresetToPreview(); }
            if (GUILayout.Button("Reset to zero", GUILayout.Height(30)) && EditorUtility.DisplayDialog("Reset", "Put the weapon back at the wrist with no rotation and open the fingers?", "Reset", "Cancel")) ResetAll();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("Saved as", PresetPath(charId, weaponId), EditorStyles.miniLabel);
            GUI.enabled = preset.approved && !dirty;
            if (GUILayout.Button(preset.approved ? "Copy this alignment to compatible rigs…" : "Copy to compatible rigs (tick Approved and save first)")) CopyToCompatible();
            GUI.enabled = true;
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.None);
            EditorGUILayout.EndScrollView();
        }

        static void Section(string title) { EditorGUILayout.Space(8); EditorGUILayout.LabelField(title, EditorStyles.boldLabel); }

        HandPose PoseSliders(HandPose p, WeaponGrip.Hand h)
        {
            EditorGUI.indentLevel++;
            EditorGUI.BeginChangeCheck();
            for (int i = 0; i < 5; i++)
            {
                bool rigged = h != null && h.fingers[i][0];
                EditorGUILayout.LabelField(FingerNames[i] + (rigged ? "" : "  (no bones)"), EditorStyles.miniBoldLabel);
                GUI.enabled = rigged;
                var f = p[i];
                f.a1 = EditorGUILayout.Slider("Base", f.a1, -30, 110); f.a2 = EditorGUILayout.Slider("Middle", f.a2, -10, 120); f.a3 = EditorGUILayout.Slider("Tip", f.a3, -10, 100);
                f.spread = EditorGUILayout.Slider("Spread", f.spread, -25, 25);
                if (i == 0) p.index = f; else if (i == 1) p.middle = f; else if (i == 2) p.ring = f; else if (i == 3) p.little = f; else p.thumb = f;
                GUI.enabled = true;
            }
            p.thumbOppose = EditorGUILayout.Slider("Thumb across palm", p.thumbOppose, -20, 90);
            if (EditorGUI.EndChangeCheck()) dirty = true;
            EditorGUI.indentLevel--;
            return p;
        }

        // =====================================================================================================
        // preview
        // =====================================================================================================
        CharacterEntry Entry => chars?.FirstOrDefault(c => c.id == charId);

        public void Build()
        {
            Teardown();
            var e = Entry; if (e == null) { status = "No character " + charId; return; }
            root = new GameObject("⚙ Weapon Alignment Preview (not saved)") { hideFlags = HideFlags.DontSave };
            root.transform.position = StageAt;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder); floor.name = "floor"; floor.hideFlags = HideFlags.DontSave; DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.SetParent(root.transform, false); floor.transform.localScale = new Vector3(3, .01f, 3); floor.transform.localPosition = Vector3.down * .01f;
            character = (GameObject)Instantiate(e.prefab, root.transform); character.name = e.id; character.transform.localPosition = Vector3.zero; character.transform.localRotation = Quaternion.identity;
            foreach (var t in character.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;
            foreach (var mb in character.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
            anim = character.GetComponentInChildren<Animator>(); anim.avatar = e.avatar; anim.applyRootMotion = false; anim.enabled = true; anim.Rebind();
            rh = WeaponGrip.Hand.Of(anim, true); lh = WeaponGrip.Hand.Of(anim, false);
            var hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            if (!hand) { status = "This rig has no right hand bone."; return; }
            weapon = MakeWeapon(); if (!weapon) { status = "Weapon not found: " + weaponId; return; }
            weapon.transform.SetParent(hand, false);
            leftTarget = new GameObject("Left hand target").transform; leftTarget.gameObject.hideFlags = HideFlags.DontSave; leftTarget.SetParent(weapon.transform, false);
            LoadPreset();
            if (clipA == null) clipA = Clips().FirstOrDefault(c => c.name == preset.holdClip) ?? DefaultClip();
            clipB = Clips().FirstOrDefault(c => c.name == preset.transitionClip);
            RebuildGraph();
            ApplyPresetToPreview();
            SelectForHandles(weapon); Frame();
            status = $"{e.displayName} + {weaponId}: move the weapon with the Scene view handles.";
        }

        GameObject MakeWeapon()
        {
            GameObject src = customWeapon;
            int k = System.Array.IndexOf(KitArts, weaponId);
            if (!src && k >= 0) { var kit = Resources.Load<GameObject>("FirstPersonWeaponKit"); var t = kit ? kit.transform.Find(weaponId) : null; src = t ? t.gameObject : null; }
            if (!src) return null;
            var w = (GameObject)Instantiate(src); w.name = "Weapon · " + weaponId;
            foreach (var t in w.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;
            foreach (var c in w.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            if (k >= 0)
            {   // kit models are built at their own scale: start at the weapon's real length
                var b = Bounds(w); w.transform.localScale = Vector3.one * (KitLength[k] / Mathf.Max(.01f, b.size.x));
            }
            return w;
        }

        static Bounds Bounds(GameObject g)
        {
            var b = new Bounds(); bool first = true;
            foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            return b;
        }

        void Teardown()
        {
            if (graph.IsValid()) graph.Destroy(); graphOk = false;
            if (root && Selection.activeTransform && Selection.activeTransform.IsChildOf(root.transform)) Selection.activeObject = null;   // the Inspector must not hold a preview object we destroy
            if (root) DestroyImmediate(root);
            root = character = weapon = null; leftTarget = null; anim = null; rh = lh = null;
        }

        List<AnimationClip> Clips()
        {
            var list = new List<AnimationClip>();
            void Add(RuntimeAnimatorController c) { if (c) foreach (var a in c.animationClips) if (a && !list.Any(x => x.name == a.name)) list.Add(a); }
            Add(Resources.Load<RuntimeAnimatorController>("Animation/PlayerCombat"));
            if (anim) Add(anim.runtimeAnimatorController);
            return list.OrderBy(a => a.name).ToList();
        }
        AnimationClip DefaultClip()
        {
            bool pistol = WeaponGrip.TryGet(weaponId, out var s) && s.pistol;
            var cl = Clips(); return cl.FirstOrDefault(c => c.name == (pistol ? "Shooting" : "Firing_Rifle")) ?? cl.FirstOrDefault(c => c.name.ToLower().Contains("idle"));
        }

        void RebuildGraph()
        {
            if (graph.IsValid()) graph.Destroy(); graphOk = false;
            if (!anim) return;
            anim.Rebind();
            graph = PlayableGraph.Create("Weapon alignment preview"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph, "pose", anim);
            mixer = AnimationMixerPlayable.Create(graph, 2); output.SetSourcePlayable(mixer);
            if (clipA) { playA = AnimationClipPlayable.Create(graph, clipA); playA.SetApplyFootIK(false); graph.Connect(playA, 0, mixer, 0); }
            if (clipB) { playB = AnimationClipPlayable.Create(graph, clipB); playB.SetApplyFootIK(false); graph.Connect(playB, 0, mixer, 1); }
            graphOk = clipA || clipB;
        }

        // Every editor tick: pose from the clips, then the left arm onto its target, then the authored fingers.
        void Tick()
        {
            if (!root || !anim) return;
            if (playing)
            {
                double now = EditorApplication.timeSinceStartup; float dt = (float)(now - lastTick); lastTick = now; dt = Mathf.Min(dt, .1f);
                if (clipA) timeA = Mathf.Repeat(timeA + dt, Mathf.Max(.01f, clipA.length));
                if (clipB) timeB = Mathf.Repeat(timeB + dt, Mathf.Max(.01f, clipB.length));
                if (playTransition) { transitionT += dt; blend = Mathf.Clamp01(transitionT / .35f); if (transitionT > clipB.length) { playTransition = false; playing = false; } }
                Repaint();
            }
            Pose();
            // what the handles changed is the alignment
            if (weapon && (weapon.transform.localPosition != preset.weaponPosition || weapon.transform.localEulerAngles != preset.weaponRotation || !Mathf.Approximately(weapon.transform.localScale.x, preset.weaponScale)))
            { preset.weaponPosition = weapon.transform.localPosition; preset.weaponRotation = weapon.transform.localEulerAngles; preset.weaponScale = weapon.transform.localScale.x; dirty = true; Repaint(); }
            if (leftTarget && (leftTarget.localPosition != preset.leftPosition || leftTarget.localEulerAngles != preset.leftRotation))
            { preset.leftPosition = leftTarget.localPosition; preset.leftRotation = leftTarget.localEulerAngles; dirty = true; Repaint(); }
        }

        public void Pose()
        {
            if (!anim) return;
            if (graphOk && graph.IsValid())
            {
                if (playA.IsValid()) playA.SetTime(timeA); if (playB.IsValid()) playB.SetTime(timeB);
                float b = clipB ? blend : 0; mixer.SetInputWeight(0, clipA ? 1 - b : 0); mixer.SetInputWeight(1, clipB ? b : 0);
                graph.Evaluate(0);
            }
            else anim.Rebind();
            if (preset.useLeftHand && lh != null && leftTarget)
            {
                var body = character.transform; var pole = lh.lower.position - body.right * .3f - body.up * .35f;
                WeaponGrip.TwoBone(lh.upper, lh.lower, lh.hand, leftTarget.position, pole);
                lh.hand.rotation = leftTarget.rotation;
            }
            if (preset.authoredFingers)
            {
                if (rh != null) rh.PoseFingers(preset.rightFingers, 1);
                if (lh != null && preset.useLeftHand) lh.PoseFingers(preset.leftFingers, 1);
            }
            SceneView.RepaintAll();
        }

        void OnScene(SceneView sv)
        {
            if (!root) return;
            Handles.color = new Color(1f, .3f, .7f);
            if (preset.useLeftHand && leftTarget)
            {
                float s = HandleUtility.GetHandleSize(leftTarget.position) * .12f;
                if (Handles.Button(leftTarget.position, leftTarget.rotation, s, s, Handles.SphereHandleCap)) SelectForHandles(leftTarget.gameObject);
                Handles.Label(leftTarget.position + Vector3.up * s * 2, "left wrist target");
            }
            if (weapon && Selection.activeGameObject != weapon)
            {
                float s = HandleUtility.GetHandleSize(weapon.transform.position) * .1f; Handles.color = new Color(.2f, .9f, 1f);
                if (Handles.Button(weapon.transform.position, weapon.transform.rotation, s, s, Handles.CubeHandleCap)) SelectForHandles(weapon);
                Handles.Label(weapon.transform.position + Vector3.up * s * 2, "weapon (click to select)");
            }
            // draw missing fingers as red marks at the hands
            foreach (var h in new[] { rh, lh }) if (h != null && h.FingerCount < 5) { Handles.color = Color.red; Handles.Label(h.hand.position, $"{5 - h.FingerCount} finger(s) not rigged"); }
        }

        void SelectForHandles(GameObject g) { if (!g) return; Selection.activeGameObject = g; if (Tools.current == Tool.View || Tools.current == Tool.None) Tools.current = Tool.Move; }

        public void Frame()
        {
            var sv = SceneView.lastActiveSceneView; if (!sv || !anim) return;
            var b = new Bounds(anim.GetBoneTransform(HumanBodyBones.RightHand).position, Vector3.one * .3f);
            var l = anim.GetBoneTransform(HumanBodyBones.LeftHand); if (l) b.Encapsulate(l.position);
            if (weapon) b.Encapsulate(Bounds(weapon));
            sv.Frame(b, false);
        }

        void PlaceLeftTargetDefault()
        {
            if (!leftTarget || lh == null) return;
            Undo.RecordObject(leftTarget, "Left target");
            Vector3 at = weapon.transform.position;
            if (WeaponGrip.TryGet(weaponId, out var spec)) at = weapon.transform.TransformPoint(WeaponGrip.Local(spec.support));
            leftTarget.position = at - character.transform.right * .03f - character.transform.up * .05f;
            leftTarget.rotation = lh.hand.rotation;
            dirty = true;
        }

        void DefaultFingers()
        {
            var lib = WeaponHandPresets.Instance; var p = lib ? lib.Get(weaponId) : null;
            if (p == null) { preset.rightFingers = WeaponHandPresets.Defaults.Relaxed; preset.leftFingers = WeaponHandPresets.Defaults.Relaxed; return; }
            preset.rightFingers = p.firing; preset.leftFingers = p.supportHand;
        }

        void ResetAll()
        {
            Undo.RecordObject(weapon.transform, "Reset alignment");
            weapon.transform.localPosition = Vector3.zero; weapon.transform.localRotation = Quaternion.identity;
            int k = System.Array.IndexOf(KitArts, weaponId); if (k >= 0) { var tmp = MakeWeapon(); weapon.transform.localScale = tmp.transform.localScale; DestroyImmediate(tmp); }
            PlaceLeftTargetDefault(); preset.rightFingers = default; preset.leftFingers = default; dirty = true;
        }

        // =====================================================================================================
        // rig check
        // =====================================================================================================
        string RigVerdict(out MessageType type)
        {
            type = MessageType.Info;
            if (!anim || !anim.isHuman) { type = MessageType.Error; return "Rig: NOT HUMANOID"; }
            int r = rh?.FingerCount ?? 0, l = lh?.FingerCount ?? 0;
            if (r == 5 && l == 5) return "Rig: humanoid, all fingers rigged ✓";
            type = MessageType.Warning; return $"Rig: fingers missing (right {r}/5, left {l}/5)";
        }

        string RigDetail()
        {
            if (!anim || !anim.isHuman) return "This model has no valid Humanoid avatar. It must be re-imported as Humanoid (Rig ▸ Animation Type ▸ Humanoid) before any weapon can be aligned.";
            int r = rh?.FingerCount ?? 0, l = lh?.FingerCount ?? 0;
            if (r == 5 && l == 5) return "Humanoid avatar with all 30 finger bones mapped. Finger sliders and the copy button work on this rig.";
            return "Some finger bones are not mapped in the avatar, so those fingers cannot close on a grip (sliders for them are disabled). " +
                   "Check the model: select its file ▸ Inspector ▸ Rig ▸ Configure ▸ Left Hand / Right Hand. If the model has no finger joints at all, it needs re-rigging (for example through Mixamo's auto-rigger with fingers on) — no script can bend fingers that do not exist.";
        }

        void BoneTable()
        {
            if (!anim || !anim.isHuman) return;
            foreach (var side in new[] { "Left", "Right" })
            {
                EditorGUILayout.LabelField(side + " hand", EditorStyles.miniBoldLabel);
                for (int f = 0; f < 5; f++)
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField(FingerNames[f], GUILayout.Width(60));
                    for (int j = 0; j < 3; j++)
                    {
                        string n = side + (FingerNames[f] == "Little" ? "Little" : FingerNames[f]) + JointNames[j];
                        var t = System.Enum.TryParse<HumanBodyBones>(n, out var hb) ? anim.GetBoneTransform(hb) : null;
                        var c = GUI.color; GUI.color = t ? Color.white : new Color(1, .45f, .45f);
                        if (GUILayout.Button(t ? t.name.Replace("mixamorig", "").TrimStart(':', '1', '2', '3', '4', '5', '6', '7', '8', '9', '0') : "missing", EditorStyles.miniButton) && t) { EditorGUIUtility.PingObject(t.gameObject); Selection.activeTransform = t; }
                        GUI.color = c;
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }
        }

        // =====================================================================================================
        // presets
        // =====================================================================================================
        static string Safe(string s) => string.Concat((s ?? "none").Select(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '-' ? ch : '_'));
        public static string PresetPath(string character, string weaponName) => $"{PresetRoot}/{Safe(weaponName)}/{Safe(character)}.asset";

        void LoadPreset()
        {
            var saved = AssetDatabase.LoadAssetAtPath<WeaponAlignmentPreset>(PresetPath(charId, weaponId));
            preset = saved ? Instantiate(saved) : CreateInstance<WeaponAlignmentPreset>();
            preset.hideFlags = HideFlags.DontSave;
            if (!saved)
            {
                preset.character = charId; preset.weapon = weaponId; preset.weaponPrefab = customWeapon;
                preset.weaponScale = weapon ? weapon.transform.localScale.x : 1; preset.useLeftHand = true; preset.authoredFingers = true;
                DefaultFingers();
            }
            dirty = false;
        }

        void ApplyPresetToPreview()
        {
            if (!weapon) return;
            var saved = AssetDatabase.LoadAssetAtPath<WeaponAlignmentPreset>(PresetPath(charId, weaponId));
            weapon.transform.localPosition = preset.weaponPosition; weapon.transform.localEulerAngles = preset.weaponRotation;
            if (saved) weapon.transform.localScale = Vector3.one * preset.weaponScale;
            if (saved) { leftTarget.localPosition = preset.leftPosition; leftTarget.localEulerAngles = preset.leftRotation; }
            else { Pose(); PlaceLeftTargetDefault(); }
            preset.weaponScale = weapon.transform.localScale.x; preset.leftPosition = leftTarget.localPosition; preset.leftRotation = leftTarget.localEulerAngles; preset.weaponPosition = weapon.transform.localPosition; preset.weaponRotation = weapon.transform.localEulerAngles;
            dirty = false;
        }

        public void Save()
        {
            var path = PresetPath(charId, weaponId); var dir = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(dir);
            var asset = AssetDatabase.LoadAssetAtPath<WeaponAlignmentPreset>(path);
            if (!asset) { asset = CreateInstance<WeaponAlignmentPreset>(); AssetDatabase.CreateAsset(asset, path); }
            var keepName = asset.name; EditorUtility.CopySerialized(preset, asset); asset.name = keepName; asset.hideFlags = HideFlags.None;
            asset.character = charId; asset.weapon = weaponId; asset.weaponPrefab = customWeapon;
            EditorUtility.SetDirty(asset); AssetDatabase.SaveAssets();
            dirty = false; status = "Saved " + path;
        }

        static void EnsureFolder(string dir)
        {
            if (AssetDatabase.IsValidFolder(dir)) return;
            var parent = System.IO.Path.GetDirectoryName(dir).Replace('\\', '/'); EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(dir));
        }

        // Only after approval: the same alignment for every other humanoid with all fingers rigged, marked for review.
        void CopyToCompatible()
        {
            var targets = chars.Where(c => c.id != charId && c.playable).ToList();
            var ok = new List<string>(); var skipped = new List<string>();
            foreach (var c in targets)
            {
                var inst = (GameObject)Instantiate(c.prefab); inst.hideFlags = HideFlags.HideAndDontSave;
                try
                {
                    var an = inst.GetComponentInChildren<Animator>(); an.avatar = c.avatar; an.Rebind();
                    var r = WeaponGrip.Hand.Of(an, true); var l = WeaponGrip.Hand.Of(an, false);
                    if (r == null || l == null || r.FingerCount < 5 || l.FingerCount < 5) { skipped.Add(c.id); continue; }
                }
                finally { DestroyImmediate(inst); }
                if (AssetDatabase.LoadAssetAtPath<WeaponAlignmentPreset>(PresetPath(c.id, weaponId))) { skipped.Add(c.id + " (has its own)"); continue; }
                ok.Add(c.id);
            }
            if (ok.Count == 0) { status = "No compatible rigs without their own alignment. Skipped: " + string.Join(", ", skipped); return; }
            if (!EditorUtility.DisplayDialog("Copy alignment", $"Copy this {weaponId} alignment to {ok.Count} rig(s)?\n\n{string.Join(", ", ok)}\n\nEach copy is marked not approved so you can check it here.", "Copy", "Cancel")) return;
            foreach (var id in ok)
            {
                var path = PresetPath(id, weaponId); EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
                var a = CreateInstance<WeaponAlignmentPreset>(); EditorUtility.CopySerialized(preset, a);
                a.hideFlags = HideFlags.None; a.character = id; a.approved = false; a.notes = $"Copied from {charId}; check before approving.";
                AssetDatabase.CreateAsset(a, path);
            }
            AssetDatabase.SaveAssets();
            status = $"Copied to {ok.Count}: {string.Join(", ", ok)}. Skipped: {string.Join(", ", skipped)}";
        }

        // =====================================================================================================
        // bridge test hooks (exec): open a pairing headless, render the Scene view framing, save
        // =====================================================================================================
        static WeaponAlignmentEditor Session;
        public static string TestOpen(string character, string weaponArt)
        {
            Session = GetWindow<WeaponAlignmentEditor>("Weapon Alignment"); Session.chars = Characters();
            Session.charId = character; Session.weaponId = weaponArt; Session.customWeapon = null; Session.Build(); Session.Pose();
            return $"{Session.status} | rig: {Session.RigVerdict(out _)} | clip {(Session.clipA ? Session.clipA.name : "none")} | weapon at {Session.weapon?.transform.localPosition}";
        }
        public static string TestTime(string t) { if (!Session) return "no session"; Session.timeA = float.Parse(t); Session.Pose(); return "ok"; }
        public static string TestRender(string file, string orbit, string distance)
        {
            if (!Session || !Session.anim) return "no session";
            var sv = SceneView.lastActiveSceneView; var cam = sv ? sv.camera : null; if (!cam) return "no scene view";
            Session.Pose();
            var focus = Session.weapon ? Bounds(Session.weapon).center : Session.anim.GetBoneTransform(HumanBodyBones.RightHand).position;
            var dir = Quaternion.Euler(10, 180 + float.Parse(orbit), 0) * Vector3.forward;
            var rt = new RenderTexture(768, 768, 24);
            var pp = cam.transform.position; var pr = cam.transform.rotation; var pf = cam.fieldOfView; var pn = cam.nearClipPlane; var pt = cam.targetTexture;
            try
            {
                cam.transform.SetPositionAndRotation(focus - dir * float.Parse(distance), Quaternion.LookRotation(dir)); cam.fieldOfView = 35; cam.nearClipPlane = .03f;
                for (int i = 0; i < 3; i++) { cam.targetTexture = rt; cam.Render(); }
                RenderTexture.active = rt; var tex = new Texture2D(768, 768, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 768, 768), 0, 0); tex.Apply(); RenderTexture.active = null;
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "../Bridge/" + file), tex.EncodeToPNG()); DestroyImmediate(tex);
            }
            finally { cam.transform.SetPositionAndRotation(pp, pr); cam.fieldOfView = pf; cam.nearClipPlane = pn; cam.targetTexture = pt; rt.Release(); DestroyImmediate(rt); }
            return "rendered " + file;
        }
        public static string TestClose() { if (Session) { Session.Teardown(); Session.Close(); } return "closed"; }
    }
}
