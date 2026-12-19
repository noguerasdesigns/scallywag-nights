// Player-facing first-person combat options (Settings menu and the First Person Combat Editor), saved in PlayerPrefs.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.Game
{
    public static class CombatSettings
    {
        public enum CrosshairStyle { Lines, DotOnly, Off }
        public static readonly Color[] Palette = { Color.white, new Color(.35f, 1f, .55f), new Color(0f, .95f, 1f), new Color(1f, .85f, .2f), new Color(1f, .3f, .75f) };
        public static readonly string[] PaletteNames = { "White", "Green", "Cyan", "Amber", "Magenta" };

        public static CrosshairStyle Crosshair = CrosshairStyle.Lines;
        public static float CrosshairOpacity = .9f, CrosshairSize = 7, CrosshairThickness = 1.6f, CrosshairGap = 5;
        public static int CrosshairColor;
        public static float FieldOfView = 72, AdsSensitivity = .75f, AdsSpeed = 1;
        public static bool CameraShake = true, MotionBlur = false, EnemyHealthBars = true, NameTags = true, WeaponBob = true;

        public static Color CrosshairTint { get { var c = Palette[Mathf.Clamp(CrosshairColor, 0, Palette.Length - 1)]; c.a = CrosshairOpacity; return c; } }

        static bool loaded;
        public static void Load()
        {
            if (loaded) return; loaded = true;
            Crosshair = (CrosshairStyle)PlayerPrefs.GetInt("fp.crosshair", 0);
            CrosshairOpacity = PlayerPrefs.GetFloat("fp.xOpacity", .9f); CrosshairSize = PlayerPrefs.GetFloat("fp.xSize", 7);
            CrosshairThickness = PlayerPrefs.GetFloat("fp.xThick", 1.6f); CrosshairGap = PlayerPrefs.GetFloat("fp.xGap", 5); CrosshairColor = PlayerPrefs.GetInt("fp.xColor", 0);
            FieldOfView = PlayerPrefs.GetFloat("fp.fov", 72); AdsSensitivity = PlayerPrefs.GetFloat("fp.adsSens", .75f); AdsSpeed = PlayerPrefs.GetFloat("fp.adsSpeed", 1);
            CameraShake = PlayerPrefs.GetInt("fp.shake", 1) == 1; MotionBlur = PlayerPrefs.GetInt("fp.blur", 0) == 1;
            EnemyHealthBars = PlayerPrefs.GetInt("fp.hpBars", 1) == 1; NameTags = PlayerPrefs.GetInt("fp.tags", 1) == 1; WeaponBob = PlayerPrefs.GetInt("fp.bob", 1) == 1;
            ApplyMotionBlur();
        }
        public static void Save()
        {
            PlayerPrefs.SetInt("fp.crosshair", (int)Crosshair); PlayerPrefs.SetFloat("fp.xOpacity", CrosshairOpacity); PlayerPrefs.SetFloat("fp.xSize", CrosshairSize);
            PlayerPrefs.SetFloat("fp.xThick", CrosshairThickness); PlayerPrefs.SetFloat("fp.xGap", CrosshairGap); PlayerPrefs.SetInt("fp.xColor", CrosshairColor);
            PlayerPrefs.SetFloat("fp.fov", FieldOfView); PlayerPrefs.SetFloat("fp.adsSens", AdsSensitivity); PlayerPrefs.SetFloat("fp.adsSpeed", AdsSpeed);
            PlayerPrefs.SetInt("fp.shake", CameraShake ? 1 : 0); PlayerPrefs.SetInt("fp.blur", MotionBlur ? 1 : 0);
            PlayerPrefs.SetInt("fp.hpBars", EnemyHealthBars ? 1 : 0); PlayerPrefs.SetInt("fp.tags", NameTags ? 1 : 0); PlayerPrefs.SetInt("fp.bob", WeaponBob ? 1 : 0);
            ApplyMotionBlur();
        }

        // Motion blur lives in the HDRP volumes: switch it on or off everywhere.
        public static void ApplyMotionBlur()
        {
            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
                if (v.sharedProfile && v.sharedProfile.TryGet<MotionBlur>(out var mb)) { mb.active = MotionBlur; }
        }

        // The combat block of the Settings page.
        public static void DrawSettings(GUIStyle label)
        {
            Load();
            GUILayout.Label("— FIRST-PERSON COMBAT —", label);
            GUILayout.Label($"Field of view  {FieldOfView:0}°", label); FieldOfView = Mathf.Round(GUILayout.HorizontalSlider(FieldOfView, 55, 90));
            GUILayout.Label($"Aim-down-sights sensitivity  {AdsSensitivity:0.00}×", label); AdsSensitivity = GUILayout.HorizontalSlider(AdsSensitivity, .2f, 1.5f);
            GUILayout.Label($"Aim transition speed  {AdsSpeed:0.0}×", label); AdsSpeed = GUILayout.HorizontalSlider(AdsSpeed, .5f, 2f);
            GUILayout.BeginHorizontal();
            foreach (CrosshairStyle s in System.Enum.GetValues(typeof(CrosshairStyle))) if (GUILayout.Toggle(Crosshair == s, s == CrosshairStyle.Lines ? "Crosshair" : s == CrosshairStyle.DotOnly ? "Dot only" : "Off", "Button")) Crosshair = s;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            for (int i = 0; i < Palette.Length; i++) if (GUILayout.Toggle(CrosshairColor == i, PaletteNames[i], "Button")) CrosshairColor = i;
            GUILayout.EndHorizontal();
            GUILayout.Label($"Crosshair size {CrosshairSize:0} · thickness {CrosshairThickness:0.0} · opacity {CrosshairOpacity:0.00}", label);
            CrosshairSize = GUILayout.HorizontalSlider(CrosshairSize, 3, 16); CrosshairThickness = GUILayout.HorizontalSlider(CrosshairThickness, 1, 4); CrosshairOpacity = GUILayout.HorizontalSlider(CrosshairOpacity, .2f, 1);
            CameraShake = GUILayout.Toggle(CameraShake, "Camera shake (recoil kick, blasts)");
            MotionBlur = GUILayout.Toggle(MotionBlur, "Motion blur");
            WeaponBob = GUILayout.Toggle(WeaponBob, "Weapon movement while walking");
            NameTags = GUILayout.Toggle(NameTags, "Name tags (only when in view)");
            EnemyHealthBars = GUILayout.Toggle(EnemyHealthBars, "Enemy health bars");
            if (GUI.changed) Save();
        }
    }
}
