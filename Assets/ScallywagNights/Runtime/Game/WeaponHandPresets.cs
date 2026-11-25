// Per-weapon hand poses. Each kit weapon (EW01…EW06) has its own firing-hand and support-hand pose, finger by finger,
// plus wrist offsets on its grip frames, so a pistol, a compact SMG, a rifle and a long sniper are each held their own
// way instead of with one universal curl. Edited in Scallywag Nights ▸ Weapon Hand Preview; stored in
// Resources/WeaponHandPresets.asset. If the asset is missing, the authored defaults below are used.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.Game
{
    // One finger: bend of the three joints in degrees (positive closes toward the palm) and sideways spread.
    [Serializable] public struct FingerPose
    {
        public float a1, a2, a3, spread;
        public FingerPose(float a1, float a2, float a3, float spread = 0) { this.a1 = a1; this.a2 = a2; this.a3 = a3; this.spread = spread; }
        public static FingerPose Lerp(FingerPose a, FingerPose b, float t) =>
            new FingerPose(Mathf.Lerp(a.a1, b.a1, t), Mathf.Lerp(a.a2, b.a2, t), Mathf.Lerp(a.a3, b.a3, t), Mathf.Lerp(a.spread, b.spread, t));
    }

    // A whole hand. thumbOppose swings the thumb across the palm (around the hand's knuckle axis) before it bends.
    [Serializable] public struct HandPose
    {
        public FingerPose index, middle, ring, little, thumb; public float thumbOppose;
        public FingerPose this[int i] => i == 0 ? index : i == 1 ? middle : i == 2 ? ring : i == 3 ? little : thumb;
        public static HandPose Lerp(HandPose a, HandPose b, float t) => new HandPose
        {
            index = FingerPose.Lerp(a.index, b.index, t), middle = FingerPose.Lerp(a.middle, b.middle, t), ring = FingerPose.Lerp(a.ring, b.ring, t),
            little = FingerPose.Lerp(a.little, b.little, t), thumb = FingerPose.Lerp(a.thumb, b.thumb, t), thumbOppose = Mathf.Lerp(a.thumbOppose, b.thumbOppose, t)
        };
    }

    public enum SupportStyle { Handguard, CupFiringHand, Cradle }

    [Serializable] public class WeaponHandPreset
    {
        public string art, label;
        public SupportStyle support;
        [Tooltip("Firing hand with the index finger along the frame, off the trigger")] public HandPose firing;
        [Tooltip("Index finger on the trigger (blended in while shooting)")] public FingerPose trigger;
        public HandPose supportHand;
        [Tooltip("Firing wrist offset in the grip frame (m): x back of hand, y up the grip, z toward the fingers")] public Vector3 rightOffset;
        public Vector3 rightRotation;
        [Tooltip("Support wrist offset in its frame (m)")] public Vector3 leftOffset;
        public Vector3 leftRotation;
        [Tooltip("Seconds for the hands to settle after drawing this weapon")] public float equipTime = .3f;
        [Tooltip("Magazine well, in kit units like WeaponGrip specs (support hand goes here during a reload)")] public Vector2 magwell;
    }

    [CreateAssetMenu(menuName = "Scallywag Nights/Weapon Hand Presets")]
    public class WeaponHandPresets : ScriptableObject
    {
        public HandPose relaxed = Defaults.Relaxed, reloadGrab = Defaults.Grab;
        public List<WeaponHandPreset> presets = new List<WeaponHandPreset>();

        static WeaponHandPresets cached; static bool looked;
        public static WeaponHandPresets Instance
        {
            get
            {
                if (cached) return cached;
                if (!looked || !Application.isPlaying) { looked = true; cached = Resources.Load<WeaponHandPresets>("WeaponHandPresets"); }
                if (!cached) { cached = CreateInstance<WeaponHandPresets>(); cached.hideFlags = HideFlags.DontSave; cached.presets = Defaults.All(); }
                return cached;
            }
        }
        public static void Reload() { cached = null; looked = false; }

        public WeaponHandPreset Get(string art)
        {
            foreach (var p in presets) if (p != null && p.art == art) return p;
            foreach (var p in Defaults.All()) if (p.art == art) { presets.Add(p); return p; }
            return null;
        }

        public static class Defaults
        {
            static FingerPose F(float a, float b, float c, float s = 0) => new FingerPose(a, b, c, s);
            public static readonly HandPose Relaxed = new HandPose { index = F(14, 18, 8, -2), middle = F(18, 24, 10), ring = F(22, 28, 12, 2), little = F(26, 30, 14, 5), thumb = F(8, 10, 6), thumbOppose = 15 };
            public static readonly HandPose Grab = new HandPose { index = F(45, 55, 30, -3), middle = F(50, 60, 35), ring = F(52, 62, 35, 2), little = F(55, 62, 35, 4), thumb = F(20, 25, 15), thumbOppose = 45 };

            public static List<WeaponHandPreset> All() => new List<WeaponHandPreset>
            {
                // Pistol: high thumb along the slide side, three fingers wrapped tight under the trigger guard, index
                // straight along the frame until firing. The support hand cups the firing fingers, thumb forward.
                new WeaponHandPreset { art = "EW01", label = "Pistol", support = SupportStyle.CupFiringHand,
                    firing = new HandPose { index = F(8, 6, 4, -4), middle = F(78, 92, 58), ring = F(82, 94, 60, 1), little = F(86, 96, 62, 3), thumb = F(12, 18, 8), thumbOppose = 38 },
                    trigger = F(38, 48, 28, -2),
                    supportHand = new HandPose { index = F(58, 66, 42, -2), middle = F(62, 70, 44), ring = F(64, 72, 46, 1), little = F(66, 72, 46, 2), thumb = F(6, 4, 2), thumbOppose = 20 },
                    rightOffset = new Vector3(0, .02f, 0), leftOffset = new Vector3(.004f, .004f, .006f), leftRotation = new Vector3(0, 0, -8),
                    equipTime = .22f, magwell = new Vector2(.03f, -.11f) },
                // Compact SMG/shotgun: small grip, full wrap; support hand under a short handguard, thumb up the near side.
                new WeaponHandPreset { art = "EW02", label = "Compact (SMG / shotgun)", support = SupportStyle.Handguard,
                    firing = new HandPose { index = F(10, 8, 5, -3), middle = F(80, 94, 60), ring = F(84, 96, 62, 1), little = F(88, 98, 64, 3), thumb = F(28, 30, 14), thumbOppose = 55 },
                    trigger = F(40, 50, 30, -2),
                    supportHand = new HandPose { index = F(48, 56, 36, -4), middle = F(52, 60, 38), ring = F(54, 62, 40, 2), little = F(56, 62, 40, 5), thumb = F(14, 10, 6), thumbOppose = 30 },
                    rightOffset = new Vector3(0, .014f, 0), equipTime = .28f, magwell = new Vector2(-.06f, -.09f) },
                // AK pattern: thumb wrapped round the grip, support hand round a mid-size handguard.
                new WeaponHandPreset { art = "EW03", label = "Rifle (AK)", support = SupportStyle.Handguard,
                    firing = new HandPose { index = F(10, 8, 5, -3), middle = F(78, 92, 58), ring = F(82, 94, 60, 1), little = F(86, 96, 62, 3), thumb = F(30, 34, 16), thumbOppose = 58 },
                    trigger = F(40, 50, 30, -2),
                    supportHand = new HandPose { index = F(52, 60, 40, -3), middle = F(56, 64, 42), ring = F(58, 66, 44, 2), little = F(60, 66, 44, 4), thumb = F(12, 8, 4), thumbOppose = 28 },
                    rightOffset = new Vector3(0, .014f, 0), equipTime = .32f, magwell = new Vector2(-.09f, -.1f) },
                // M4 / SAW: fat handguard (supportR .045), so the support fingers open wider; thumb along the rail.
                new WeaponHandPreset { art = "EW05", label = "Rifle (M4 / SAW)", support = SupportStyle.Handguard,
                    firing = new HandPose { index = F(10, 8, 5, -3), middle = F(76, 90, 56), ring = F(80, 92, 58, 1), little = F(84, 94, 60, 3), thumb = F(30, 34, 16), thumbOppose = 58 },
                    trigger = F(40, 50, 30, -2),
                    supportHand = new HandPose { index = F(26, 34, 24, -4), middle = F(28, 36, 26), ring = F(30, 38, 26, 2), little = F(32, 38, 26, 5), thumb = F(10, 6, 2), thumbOppose = 22 },
                    rightOffset = new Vector3(0, .014f, 0), leftOffset = new Vector3(0, 0, -.006f), equipTime = .34f, magwell = new Vector2(-.1f, -.1f) },
                // Sniper: relaxed firing hand, support hand cradling the fore-end flat underneath rather than gripping.
                new WeaponHandPreset { art = "EW06", label = "Sniper", support = SupportStyle.Cradle,
                    firing = new HandPose { index = F(12, 10, 6, -3), middle = F(72, 86, 54), ring = F(76, 88, 56, 1), little = F(80, 90, 58, 3), thumb = F(26, 28, 14), thumbOppose = 52 },
                    trigger = F(36, 46, 26, -2),
                    supportHand = new HandPose { index = F(24, 30, 18, -5), middle = F(26, 32, 20), ring = F(28, 34, 20, 3), little = F(30, 34, 20, 6), thumb = F(8, 4, 2), thumbOppose = 18 },
                    rightOffset = new Vector3(0, .014f, 0), leftOffset = new Vector3(0, 0, -.012f), equipTime = .4f, magwell = new Vector2(-.08f, -.09f) },
            };
        }
    }
}
