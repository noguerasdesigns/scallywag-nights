// Weapons the imported kit doesn't have (rocket launcher, knife, machete, frag grenade), built from simple shapes in
// the kit's own convention: the barrel / blade runs along local +X, up is +Y, real size in metres. WeaponGrip.Find
// falls back to these, so the first-person view and the third-person grip treat them like kit weapons.
// First pass: proportions are approximate; fine-tune holds in Tools > Scallywag Nights > Weapon Alignment Editor.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScallywagNights.Game
{
    internal static class ProceduralWeapons
    {
        static Transform shelf; static readonly Dictionary<string, Transform> made = new Dictionary<string, Transform>();
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        internal static bool Has(string name) => name == "RPG" || name == "KNIFE" || name == "MACHETE" || name == "FRAG";

        static Material Mat(string key, Color c, float smooth, float metal, Color emit = default)
        {
            if (mats.TryGetValue(key, out var m) && m) return m;
            var sh = Shader.Find("HDRP/Lit"); var wa = World.WorldAssets.Instance;
            m = sh ? new Material(sh) : wa && wa.metalDark ? new Material(wa.metalDark) : new Material(Shader.Find("Standard"));
            m.name = "Weapon " + key; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (emit != default) { m.SetColor("_EmissiveColor", emit); m.EnableKeyword("_EMISSIVE_COLOR_MAP"); }
            return mats[key] = m;
        }

        static void Part(Transform p, PrimitiveType t, Material m, Vector3 at, Vector3 size, Vector3 euler = default)
        {
            var g = GameObject.CreatePrimitive(t); Object.Destroy(g.GetComponent<Collider>()); g.layer = 2; g.name = t.ToString();
            g.transform.SetParent(p, false); g.transform.localPosition = at; g.transform.localScale = size; g.transform.localEulerAngles = euler;
            g.GetComponent<Renderer>().sharedMaterial = m;
        }

        // A template under a hidden, inactive shelf (instantiated copies come out active).
        internal static Transform Template(string name)
        {
            if (!Has(name)) return null;
            if (made.TryGetValue(name, out var t) && t) return t;
            if (!shelf) { var go = new GameObject("Procedural weapon shelf") { hideFlags = HideFlags.HideAndDontSave }; go.SetActive(false); Object.DontDestroyOnLoad(go); shelf = go.transform; }
            t = new GameObject(name).transform; t.SetParent(shelf, false);
            var steel = Mat("steel", new Color(.55f, .57f, .6f), .85f, .9f); var dark = Mat("dark", new Color(.08f, .085f, .09f), .35f, .4f);
            var olive = Mat("olive", new Color(.22f, .26f, .16f), .3f, .1f); var grip = Mat("grip", new Color(.05f, .05f, .05f), .15f, 0);
            var glow = Mat("glow", new Color(1f, .3f, .7f), .5f, 0, new Color(1f, .3f, .7f) * 40);
            switch (name)
            {
                case "RPG":   // launch tube with the warhead loaded, pistol grip, foregrip, optic
                    Part(t, PrimitiveType.Cylinder, olive, new Vector3(0, 0, 0), new Vector3(.09f, .5f, .09f), new Vector3(0, 0, 90));
                    Part(t, PrimitiveType.Cylinder, dark, new Vector3(-.52f, 0, 0), new Vector3(.12f, .04f, .12f), new Vector3(0, 0, 90));
                    Part(t, PrimitiveType.Cylinder, dark, new Vector3(.55f, 0, 0), new Vector3(.07f, .06f, .07f), new Vector3(0, 0, 90));
                    Part(t, PrimitiveType.Sphere, olive, new Vector3(.68f, 0, 0), new Vector3(.22f, .13f, .13f));
                    Part(t, PrimitiveType.Capsule, steel, new Vector3(.8f, 0, 0), new Vector3(.05f, .05f, .05f), new Vector3(0, 0, 90));
                    Part(t, PrimitiveType.Cube, grip, new Vector3(-.06f, -.1f, 0), new Vector3(.035f, .12f, .03f), new Vector3(0, 0, 15));
                    Part(t, PrimitiveType.Cube, grip, new Vector3(.2f, -.09f, 0), new Vector3(.03f, .1f, .03f));
                    Part(t, PrimitiveType.Cube, dark, new Vector3(.02f, .08f, -.02f), new Vector3(.12f, .05f, .04f));
                    Part(t, PrimitiveType.Cube, glow, new Vector3(-.04f, .08f, -.02f), new Vector3(.005f, .03f, .03f));
                    break;
                case "KNIFE":   // handle -0.12…0, guard, a 17 cm clip-point blade
                    Part(t, PrimitiveType.Cube, grip, new Vector3(-.06f, 0, 0), new Vector3(.12f, .028f, .022f));
                    Part(t, PrimitiveType.Cube, dark, new Vector3(.002f, 0, 0), new Vector3(.008f, .05f, .03f));
                    Part(t, PrimitiveType.Cube, steel, new Vector3(.085f, .002f, 0), new Vector3(.16f, .026f, .004f));
                    Part(t, PrimitiveType.Cube, steel, new Vector3(.168f, -.004f, 0), new Vector3(.03f, .014f, .004f), new Vector3(0, 0, 25));
                    break;
                case "MACHETE":   // handle -0.14…0, a wide 46 cm blade that flares toward the tip
                    Part(t, PrimitiveType.Cube, grip, new Vector3(-.07f, 0, 0), new Vector3(.14f, .03f, .025f));
                    Part(t, PrimitiveType.Cube, dark, new Vector3(.003f, -.004f, 0), new Vector3(.01f, .045f, .03f));
                    Part(t, PrimitiveType.Cube, steel, new Vector3(.21f, -.006f, 0), new Vector3(.42f, .042f, .003f));
                    Part(t, PrimitiveType.Cube, steel, new Vector3(.4f, -.012f, 0), new Vector3(.1f, .055f, .003f), new Vector3(0, 0, -6));
                    break;
                case "FRAG":
                    Part(t, PrimitiveType.Sphere, olive, Vector3.zero, new Vector3(.065f, .08f, .065f));
                    Part(t, PrimitiveType.Cylinder, dark, new Vector3(0, .045f, 0), new Vector3(.025f, .01f, .025f));
                    Part(t, PrimitiveType.Cube, steel, new Vector3(.015f, .035f, 0), new Vector3(.01f, .05f, .012f), new Vector3(0, 0, -20));
                    break;
            }
            made[name] = t; return t;
        }
    }
}
