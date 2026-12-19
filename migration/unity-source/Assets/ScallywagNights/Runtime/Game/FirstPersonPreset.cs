// How one weapon sits on screen in first person: the hip carry, the sight picture when aiming down sights, the
// optic it wears, how it moves. One asset per weapon slot under Resources/FirstPersonPresets (edited in
// Tools > Scallywag Nights > First Person Combat Editor); code defaults when there is none yet.
using UnityEngine;

namespace ScallywagNights.Game
{
    public enum OpticType { IronSights, RedDot, Holographic, Magnified, Digital, Cybernetic }

    [CreateAssetMenu(menuName = "Scallywag Nights/First Person Preset")]
    public sealed class FirstPersonPreset : ScriptableObject
    {
        public int slot;
        [Header("Hip")] public Vector3 hipPosition = new Vector3(.2f, -.19f, .36f);
        public Vector3 hipEuler = new Vector3(0, -1.5f, 0);
        [Header("Aim down sights")]
        [Tooltip("Distance from the eye to the rear sight / optic, metres")] public float eyeRelief = .3f;
        [Tooltip("Fine offset of the sight picture (camera space, metres)")] public Vector3 adsNudge;
        [Tooltip("Vertical field of view while aiming")] public float adsFov = 58;
        public OpticType optic = OpticType.IronSights;
        [Tooltip("Rear sight / optic mount, as fractions of the weapon (0 = stock end, 1 = muzzle) and the top of the weapon")] public float rearAt = .3f;
        public float frontAt = .9f;
        [Tooltip("Extra height of the sight line above the top of the weapon (metres)")] public float sightLift;
        [Header("Feel")] public float sway = 1, bob = 1, kickBack = .055f, kickPitch = 5, adsTime = .2f, length;

        // Defaults tuned in Play Mode for the first two weapons (pistol, M4) and sensible ones for the rest.
        public static FirstPersonPreset Default(int slot)
        {
            var p = CreateInstance<FirstPersonPreset>(); p.slot = slot; p.name = "Default " + slot;
            switch (slot)
            {
                case 1: p.hipPosition = new Vector3(.17f, -.16f, .33f); p.eyeRelief = .3f; p.adsFov = 62; p.optic = OpticType.IronSights; p.rearAt = .12f; p.frontAt = .94f; p.kickBack = .045f; p.kickPitch = 9; p.adsTime = .16f; break;
                case 3: p.hipPosition = new Vector3(.19f, -.2f, .3f); p.eyeRelief = .16f; p.adsFov = 54; p.optic = OpticType.RedDot; p.rearAt = .42f; p.frontAt = .9f; p.kickBack = .05f; p.kickPitch = 3.5f; p.adsTime = .22f; break;
                case 7: p.eyeRelief = .1f; p.adsFov = 16; p.optic = OpticType.Magnified; p.rearAt = .38f; p.adsTime = .3f; p.kickPitch = 7; break;
                case 2: p.eyeRelief = .22f; p.adsFov = 60; p.optic = OpticType.Holographic; p.rearAt = .45f; break;
                case 4: p.eyeRelief = .2f; p.adsFov = 56; p.optic = OpticType.IronSights; p.rearAt = .4f; p.frontAt = .85f; p.kickPitch = 4.5f; break;
                case 5: p.eyeRelief = .18f; p.adsFov = 55; p.optic = OpticType.Digital; p.rearAt = .4f; break;
                case 6: p.eyeRelief = .22f; p.adsFov = 62; p.optic = OpticType.RedDot; p.rearAt = .45f; p.kickPitch = 8; break;
                case 8: p.eyeRelief = .2f; p.adsFov = 50; p.optic = OpticType.Cybernetic; p.rearAt = .45f; break;
            }
            return p;
        }

        static readonly System.Collections.Generic.Dictionary<int, FirstPersonPreset> cache = new();
        public static FirstPersonPreset For(int slot)
        {
            if (cache.TryGetValue(slot, out var p) && p) return p;
            p = Resources.Load<FirstPersonPreset>("FirstPersonPresets/Slot" + slot);
            if (p) p = Instantiate(p);   // play with a copy; the editor saves back explicitly
            else p = Default(slot);
            // the optic choice can be changed in game (the range's optic bench) and is remembered
            if (PlayerPrefs.HasKey("fp.optic" + slot)) p.optic = (OpticType)PlayerPrefs.GetInt("fp.optic" + slot);
            return cache[slot] = p;
        }
        public static void Set(int slot, FirstPersonPreset p) => cache[slot] = p;
        public static void Forget(int slot) => cache.Remove(slot);
        public static string OpticName(OpticType o) => o switch
        {
            OpticType.IronSights => "Iron sights", OpticType.RedDot => "Red-dot sight", OpticType.Holographic => "Holographic sight",
            OpticType.Magnified => "4× magnified scope", OpticType.Digital => "Digital optic", _ => "Scallywag cybernetic targeting"
        };
    }
}
