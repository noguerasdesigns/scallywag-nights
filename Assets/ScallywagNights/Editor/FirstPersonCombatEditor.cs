// Tools > Scallywag Nights > First Person Combat Editor
// Live tuning of the first-person presentation while the game runs (best on the Brickell range):
//   weapon       pick a weapon; equip it; fire, reload, hold aim-down-sights to inspect the sight picture
//   presentation hip pose, eye relief and sight nudge, sight FOV, optic, sight points along the weapon, sway, bob,
//                recoil, aim time: every change shows immediately in the Game view
//   crosshair    style, colour, size, thickness, gap, opacity, with a preview here
//   camera       field of view, aiming sensitivity, aim transition speed, shake and motion blur
//   HUD          force the combat HUD on for a preview
//   presets      Save writes Resources/FirstPersonPresets/Slot<n>.asset (the game loads it from then on); Revert
//                drops unsaved edits; Defaults restores the code defaults.
using UnityEditor;
using UnityEngine;
using ScallywagNights.Game;

namespace ScallywagNights.EditorTools
{
    public sealed class FirstPersonCombatEditor : EditorWindow
    {
        static readonly string[] Weapons = { "1 Pistol", "2 Uzi", "3 M4 Carbine", "4 AK-47", "5 M249 SAW", "6 AA-12", "7 Barrett M82", "8 RPG" };
        int slot = 1; Vector2 scroll; bool holdAim, fp = true;
        const string Folder = "Assets/ScallywagNights/Resources/FirstPersonPresets";

        [MenuItem("Tools/Scallywag Nights/First Person Combat Editor")]
        static void Open() { var w = GetWindow<FirstPersonCombatEditor>("FP Combat"); w.minSize = new Vector2(380, 560); }

        void OnInspectorUpdate() { if (Application.isPlaying) Repaint(); }

        PlayerWeapons Weapons_ => Application.isPlaying && GameBootstrap.Instance && GameBootstrap.Instance.Player ? GameBootstrap.Instance.Player.GetComponent<PlayerWeapons>() : null;

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("First Person Combat Editor", EditorStyles.boldLabel);
            if (!Application.isPlaying)
                EditorGUILayout.HelpBox("Enter Play Mode and choose SHOOTING RANGE on the main menu (or press Open range below once playing). Edits apply live; Save keeps them.", MessageType.Info);

            // ---- weapon ----
            EditorGUILayout.Space(); EditorGUILayout.LabelField("Weapon", EditorStyles.boldLabel);
            int pick = EditorGUILayout.Popup("Weapon", slot - 1, Weapons) + 1; if (pick != slot) { slot = pick; Weapons_?.TestEquip(slot); }
            var wp = Weapons_;
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Open range")) Diagnostics.RangeStart(PlayerPrefs.GetString("playAs", "coco"));
                if (GUILayout.Button("Equip")) wp?.TestEquip(slot);
                if (GUILayout.Button("Fire")) Diagnostics.FireAt(slot, .35f);
                if (GUILayout.Button("Reload")) wp?.TestReload();
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.BeginHorizontal();
                bool aim = GUILayout.Toggle(holdAim, "Hold aim (ADS)", "Button"); if (aim != holdAim) { holdAim = aim; Player.PlayerController.TestAimUntil = aim ? Time.time + 9999 : 0; }
                bool f = GUILayout.Toggle(fp, "First person", "Button"); if (f != fp) { fp = f; Diagnostics.FirstPerson(f ? 1 : 0); }
                CombatHud.ForcePreview = GUILayout.Toggle(CombatHud.ForcePreview, "Force HUD", "Button");
                EditorGUILayout.EndHorizontal();
                if (Application.isPlaying) EditorGUILayout.LabelField($"Aim blend {FirstPersonWeapon.AimBlend:0.00} · view FOV {FirstPersonWeapon.ViewFov:0.0}° · optic {FirstPersonWeapon.ActiveOptic} · showing {FirstPersonWeapon.Showing}", EditorStyles.miniLabel);
            }

            // ---- presentation preset ----
            EditorGUILayout.Space(); EditorGUILayout.LabelField("Presentation (" + Weapons[slot - 1] + ")", EditorStyles.boldLabel);
            var p = FirstPersonPreset.For(slot);
            var so = new SerializedObject(p); so.Update();
            var before = (p.optic, p.rearAt, p.frontAt, p.sightLift);
            var it = so.GetIterator(); it.NextVisible(true);
            while (it.NextVisible(false)) if (it.name != "m_Script" && it.name != "slot") EditorGUILayout.PropertyField(it, true);
            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                if (before != (p.optic, p.rearAt, p.frontAt, p.sightLift)) { wp?.FirstPersonView.Refit(); PlayerPrefs.SetInt("fp.optic" + slot, (int)p.optic); }
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Save preset")) Save(p);
            if (GUILayout.Button("Revert")) { FirstPersonPreset.Forget(slot); PlayerPrefs.DeleteKey("fp.optic" + slot); wp?.FirstPersonView.Refit(); }
            if (GUILayout.Button("Defaults")) { FirstPersonPreset.Set(slot, FirstPersonPreset.Default(slot)); PlayerPrefs.DeleteKey("fp.optic" + slot); wp?.FirstPersonView.Refit(); }
            EditorGUILayout.EndHorizontal();

            // ---- crosshair ----
            EditorGUILayout.Space(); EditorGUILayout.LabelField("Crosshair", EditorStyles.boldLabel);
            CombatSettings.Load();
            EditorGUI.BeginChangeCheck();
            CombatSettings.Crosshair = (CombatSettings.CrosshairStyle)EditorGUILayout.EnumPopup("Style", CombatSettings.Crosshair);
            CombatSettings.CrosshairColor = EditorGUILayout.Popup("Colour", CombatSettings.CrosshairColor, CombatSettings.PaletteNames);
            CombatSettings.CrosshairSize = EditorGUILayout.Slider("Line length", CombatSettings.CrosshairSize, 3, 16);
            CombatSettings.CrosshairThickness = EditorGUILayout.Slider("Thickness", CombatSettings.CrosshairThickness, 1, 4);
            CombatSettings.CrosshairGap = EditorGUILayout.Slider("Base gap", CombatSettings.CrosshairGap, 0, 14);
            CombatSettings.CrosshairOpacity = EditorGUILayout.Slider("Opacity", CombatSettings.CrosshairOpacity, .2f, 1);
            // preview
            var r = GUILayoutUtility.GetRect(200, 120); EditorGUI.DrawRect(r, new Color(.18f, .2f, .23f));
            var c = r.center; var col = CombatSettings.CrosshairTint; float t = CombatSettings.CrosshairThickness, len = CombatSettings.CrosshairSize * 2, g = CombatSettings.CrosshairGap * 2 + 6;
            if (CombatSettings.Crosshair == CombatSettings.CrosshairStyle.Lines)
            { EditorGUI.DrawRect(new Rect(c.x - t / 2, c.y - g - len, t, len), col); EditorGUI.DrawRect(new Rect(c.x - t / 2, c.y + g, t, len), col); EditorGUI.DrawRect(new Rect(c.x - g - len, c.y - t / 2, len, t), col); EditorGUI.DrawRect(new Rect(c.x + g, c.y - t / 2, len, t), col); }
            if (CombatSettings.Crosshair != CombatSettings.CrosshairStyle.Off) EditorGUI.DrawRect(new Rect(c.x - t, c.y - t, t * 2, t * 2), col);

            // ---- camera ----
            EditorGUILayout.Space(); EditorGUILayout.LabelField("Camera", EditorStyles.boldLabel);
            CombatSettings.FieldOfView = EditorGUILayout.Slider("Field of view", CombatSettings.FieldOfView, 55, 90);
            CombatSettings.AdsSensitivity = EditorGUILayout.Slider("Aim sensitivity", CombatSettings.AdsSensitivity, .2f, 1.5f);
            CombatSettings.AdsSpeed = EditorGUILayout.Slider("Aim transition speed", CombatSettings.AdsSpeed, .5f, 2);
            CombatSettings.CameraShake = EditorGUILayout.Toggle("Camera shake", CombatSettings.CameraShake);
            CombatSettings.MotionBlur = EditorGUILayout.Toggle("Motion blur", CombatSettings.MotionBlur);
            CombatSettings.WeaponBob = EditorGUILayout.Toggle("Weapon movement", CombatSettings.WeaponBob);
            CombatSettings.NameTags = EditorGUILayout.Toggle("Name tags", CombatSettings.NameTags);
            CombatSettings.EnemyHealthBars = EditorGUILayout.Toggle("Enemy health bars", CombatSettings.EnemyHealthBars);
            if (EditorGUI.EndChangeCheck()) CombatSettings.Save();
            EditorGUILayout.EndScrollView();
        }

        void Save(FirstPersonPreset p)
        {
            if (!AssetDatabase.IsValidFolder(Folder)) { if (!AssetDatabase.IsValidFolder("Assets/ScallywagNights/Resources")) AssetDatabase.CreateFolder("Assets/ScallywagNights", "Resources"); AssetDatabase.CreateFolder("Assets/ScallywagNights/Resources", "FirstPersonPresets"); }
            string path = $"{Folder}/Slot{slot}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<FirstPersonPreset>(path);
            if (existing) { EditorUtility.CopySerialized(p, existing); existing.name = "Slot" + slot; EditorUtility.SetDirty(existing); }
            else { var copy = Instantiate(p); copy.name = "Slot" + slot; AssetDatabase.CreateAsset(copy, path); }
            AssetDatabase.SaveAssets();
            ShowNotification(new GUIContent("Saved " + path));
        }

        // Test hooks (editor bridge)
        public static string TestSave(int s) { var w = CreateInstance<FirstPersonCombatEditor>(); w.slot = s; w.Save(FirstPersonPreset.For(s)); DestroyImmediate(w); return "saved slot " + s; }
    }
}
