// The sights that sit on a weapon in first person. Each is built in the weapon's view space (+Z down the barrel,
// +Y up) on the top of the weapon, and reports where its sight line runs so aiming down sights can put that line
// exactly on the centre of the screen.
//   Iron sights        a rear aperture and a hooded front post (the weapon's own sight picture).
//   Red-dot            a short tube with a lens and a small red dot.
//   Holographic        an open window on a squared housing, a 65 MOA ring round a 1 MOA dot.
//   Magnified (4x)     a scope tube with bells and turrets; at full aim the screen becomes the scope picture.
//   Digital            a compact housing with a screen; the HUD shows its digital reticle and rangefinder.
//   Cybernetic         nothing on the weapon: the Scallywag Industries implant draws the target display.
using UnityEngine;
using K = ScallywagNights.World.ArchKit;

namespace ScallywagNights.Game
{
    internal static class Optics
    {
        static Material black, glass, dark;
        static Material Black { get { if (!black) { black = new Material(Shader.Find("HDRP/Lit")) { name = "Gun black" }; black.SetColor("_BaseColor", new Color(.035f, .036f, .038f)); black.SetFloat("_Smoothness", .38f); black.SetFloat("_Metallic", .25f); } return black; } }
        static Material Dark { get { if (!dark) { dark = new Material(Black) { name = "Gun graphite" }; dark.SetColor("_BaseColor", new Color(.09f, .09f, .095f)); dark.SetFloat("_Smoothness", .5f); } return dark; } }
        static Material lens;
        static Material feed; static Material Feed { get { if (!feed) { feed = new Material(K.SmokedGlass) { name = "Digital feed" }; feed.SetColor("_BaseColor", new Color(.3f, 1f, .6f, .16f)); feed.SetFloat("_Smoothness", .2f); } return feed; } }
        static Material Lens { get { if (!lens) { lens = new Material(K.SmokedGlass) { name = "Optic lens" }; lens.SetColor("_BaseColor", new Color(.55f, .65f, .75f, .1f)); lens.SetFloat("_Smoothness", 1); } return lens; } }
        static Material Reticle(string key, Texture2D tex, Color c, float k)
        {
            var m = new Material(K.Glow(key, c * k)) { name = "Reticle " + key };
            m.SetTexture("_UnlitColorMap", tex); m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_AlphaCutoff", .3f); m.EnableKeyword("_ALPHATEST_ON");
            try { UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(m); } catch { }
            return m;
        }
        static Texture2D dotTex, holoTex;
        static Texture2D Tex(ref Texture2D t, System.Func<float, float, float> a)
        {
            if (t) return t; t = new Texture2D(128, 128, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[128 * 128]; for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) px[y * 128 + x] = new Color(1, 1, 1, a(x / 127f * 2 - 1, y / 127f * 2 - 1));
            t.SetPixels(px); t.Apply(); return t;
        }
        static Texture2D DotTex => Tex(ref dotTex, (x, y) => Mathf.Clamp01(1 - (Mathf.Sqrt(x * x + y * y) - .55f) * 6));
        static Texture2D HoloTex => Tex(ref holoTex, (x, y) => { float r = Mathf.Sqrt(x * x + y * y); return Mathf.Abs(r - .88f) < .05f || r < .07f || Mathf.Abs(x) < .025f && Mathf.Abs(y + .65f) < .12f ? 1 : 0; });
        static Mesh quad; static Mesh Quad => quad ? quad : quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

        static Transform Part(Transform p, string n, Mesh mesh, Vector3 at, Material m, Quaternion? r = null, Vector3? s = null)
        {
            var t = K.Shape(p, n, mesh, at, m, r, s); var mr = t.GetComponent<Renderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; return t;
        }
        static Transform Box(Transform p, string n, Vector3 at, Vector3 size, Material m, float bevel = .002f) => Part(p, n, K.Bevel(size, bevel), at, m);
        // A tube along +Z (lathe turned on its side).
        static Transform Tube(Transform p, string n, Vector2[] profile, Vector3 at, Material m) => Part(p, n, K.Lathe("optic " + n + profile.Length + profile[0], profile, 32), at, m, Quaternion.Euler(90, 0, 0));

        // Builds the optic on `mount` (view space, top of the weapon at the rear sight) and returns the height of its
        // sight line above the mount and how far forward the aiming eye point sits.
        internal static Transform Build(OpticType type, Transform weapon, Vector3 rear, Vector3 front, out float lineHeight, bool handgun = false)
        {
            var o = new GameObject("Optic · " + type).transform; o.SetParent(weapon, false); o.localPosition = rear;
            lineHeight = 0;
            if (type == OpticType.IronSights && handgun)
            {   // a handgun's square notch with two tritium dots, and a front post with the third: dot the i
                lineHeight = .0075f;
                var tri = K.Glow("tritium", new Color(.5f, 1f, .4f) * 1.2f);
                foreach (var s in new[] { -1, 1 })
                {
                    Box(o, "Rear sight ear", new Vector3(s * .0062f, .0045f, 0), new Vector3(.0068f, .009f, .006f), Black, .0008f);
                    Part(o, "Rear dot", Quad, new Vector3(s * .0062f, .0042f, -.0031f), tri, Quaternion.identity, new Vector3(.0022f, .0022f, 1));
                }
                Box(o, "Rear sight base", new Vector3(0, .001f, 0), new Vector3(.019f, .002f, .007f), Black, .0005f);
                var f = front - rear;
                Box(o, "Front post", f + new Vector3(0, .004f, 0), new Vector3(.0032f, .008f, .004f), Black, .0006f);
                Part(o, "Front dot", Quad, f + new Vector3(0, .0058f, -.0021f), tri, Quaternion.identity, new Vector3(.0022f, .0022f, 1));
                // the dots sit on the sight line: line = notch floor + a hair, so the post's dot sits between the two
                lineHeight = .0058f;
                return o;
            }
            switch (type)
            {
                case OpticType.IronSights:
                {   // rear aperture (a ring on a block) and a hooded front post
                    lineHeight = .022f;
                    Box(o, "Rear sight base", new Vector3(0, .006f, 0), new Vector3(.024f, .012f, .02f), Black);
                    Part(o, "Rear aperture", K.Lathe("aperture", new[] { new Vector2(.0095f, -.003f), new Vector2(.0095f, .003f), new Vector2(.0035f, .003f), new Vector2(.0035f, -.003f), new Vector2(.0095f, -.003f) }, 24), new Vector3(0, lineHeight, 0), Black, Quaternion.Euler(90, 0, 0));
                    Box(o, "Aperture wings", new Vector3(0, .016f, 0), new Vector3(.026f, .008f, .006f), Black);
                    var f = front - rear;
                    Box(o, "Front post", f + new Vector3(0, lineHeight * .5f + .001f, 0), new Vector3(.0022f, lineHeight + .002f, .003f), Black);
                    Box(o, "Front base", f + new Vector3(0, .004f, 0), new Vector3(.016f, .008f, .016f), Black);
                    foreach (var s in new[] { -1, 1 }) Box(o, "Post hood", f + new Vector3(s * .0075f, lineHeight * .55f, 0), new Vector3(.0016f, lineHeight * 1.1f + .006f, .008f), Black);
                    Box(o, "Front post tip", f + new Vector3(0, lineHeight + .0006f, -.0012f), new Vector3(.0016f, .0016f, .0008f), K.Glow("tritium", new Color(.5f, 1f, .4f) * 1.2f), 0);
                    break;
                }
                case OpticType.RedDot:
                {
                    lineHeight = .046f;
                    Box(o, "Mount", new Vector3(0, .009f, .02f), new Vector3(.026f, .018f, .05f), Black);
                    Tube(o, "Body", new[] { new Vector2(.019f, -.035f), new Vector2(.021f, -.03f), new Vector2(.021f, .035f), new Vector2(.023f, .04f), new Vector2(.023f, .05f) }, new Vector3(0, lineHeight, .02f), Dark);
                    Part(o, "Lens", Quad, new Vector3(0, lineHeight, .045f), Lens, Quaternion.identity, new Vector3(.036f, .036f, 1));
                    Box(o, "Turret", new Vector3(.024f, lineHeight, .02f), new Vector3(.012f, .014f, .014f), Black);
                    Box(o, "Turret top", new Vector3(0, lineHeight + .024f, .02f), new Vector3(.013f, .01f, .014f), Black);
                    Part(o, "Red dot", Quad, new Vector3(0, lineHeight, -.03f), Reticle("dot", DotTex, new Color(1f, .08f, .05f), 6), Quaternion.identity, new Vector3(.0022f, .0022f, 1));
                    break;
                }
                case OpticType.Holographic:
                {
                    lineHeight = .04f;
                    Box(o, "Base", new Vector3(0, .01f, .01f), new Vector3(.04f, .02f, .095f), Black);
                    Box(o, "Window hood", new Vector3(0, lineHeight + .022f, .03f), new Vector3(.046f, .006f, .05f), Black);
                    foreach (var s in new[] { -1, 1 }) Box(o, "Window side", new Vector3(s * .022f, lineHeight + .004f, .03f), new Vector3(.005f, .042f, .05f), Black);
                    Box(o, "Battery", new Vector3(0, .016f, -.038f), new Vector3(.034f, .03f, .02f), Dark);
                    Part(o, "Window front", Quad, new Vector3(0, lineHeight + .003f, .055f), Lens, Quaternion.identity, new Vector3(.04f, .036f, 1));
                    Part(o, "Holo reticle", Quad, new Vector3(0, lineHeight, .01f), Reticle("holo", HoloTex, new Color(1f, .15f, .08f), 5), Quaternion.identity, new Vector3(.011f, .011f, 1));
                    break;
                }
                case OpticType.Magnified:
                {
                    lineHeight = .05f;
                    foreach (var z in new[] { -.02f, .07f }) Box(o, "Ring mount", new Vector3(0, .02f, z), new Vector3(.024f, .04f, .016f), Black);
                    Tube(o, "Scope", new[] { new Vector2(.024f, -.09f), new Vector2(.024f, -.05f), new Vector2(.0165f, -.035f), new Vector2(.0165f, .11f), new Vector2(.029f, .15f), new Vector2(.029f, .2f) }, new Vector3(0, lineHeight, 0), Black);
                    Box(o, "Elevation turret", new Vector3(0, lineHeight + .024f, .03f), new Vector3(.018f, .016f, .018f), Dark, .004f);
                    Box(o, "Windage turret", new Vector3(.024f, lineHeight, .03f), new Vector3(.016f, .018f, .018f), Dark, .004f);
                    Part(o, "Objective", Quad, new Vector3(0, lineHeight, .2f), Lens, Quaternion.identity, new Vector3(.05f, .05f, 1));
                    Part(o, "Ocular", Quad, new Vector3(0, lineHeight, -.09f), Lens, Quaternion.Euler(0, 180, 0), new Vector3(.042f, .042f, 1));
                    break;
                }
                case OpticType.Digital:
                {
                    lineHeight = .042f;
                    Part(o, "Screen", Quad, new Vector3(0, lineHeight, -.0235f), K.Glow("digital screen", new Color(.25f, .9f, .6f) * .35f), Quaternion.identity, new Vector3(.04f, .032f, 1));
                    // aimed, the screen shows the magnified picture: a green-tinted feed (the main view already carries the zoom)
                    Part(o, "Screen feed", Quad, new Vector3(0, lineHeight, -.0236f), Feed, Quaternion.identity, new Vector3(.04f, .032f, 1));
                    // and its open back, so the housing doesn't block the picture it is showing
                    Box(o, "Housing", new Vector3(0, .03f, .02f), new Vector3(.05f, .052f, .085f), Dark, .005f).name = "Digital housing";
                    // a bezel that stays when the housing is opened up for the aimed picture
                    foreach (var sy in new[] { -1, 1 }) Box(o, "Bezel", new Vector3(0, lineHeight + sy * .0185f, -.022f), new Vector3(.05f, .005f, .006f), Dark, .001f);
                    foreach (var sx in new[] { -1, 1 }) Box(o, "Bezel", new Vector3(sx * .0225f, lineHeight, -.022f), new Vector3(.005f, .042f, .006f), Dark, .001f);
                    Box(o, "Lens hood", new Vector3(0, lineHeight, .07f), new Vector3(.034f, .03f, .02f), Black);
                    Box(o, "Status light", new Vector3(.018f, .058f, -.01f), new Vector3(.004f, .002f, .004f), K.Glow("status", new Color(.3f, 1f, .5f) * 4), 0);
                    break;
                }
                case OpticType.Cybernetic:
                    lineHeight = .02f;   // the implant aims along the weapon's own top line
                    Box(o, "Link node", new Vector3(0, .005f, 0), new Vector3(.012f, .01f, .02f), Black);
                    Box(o, "Link light", new Vector3(0, .011f, .004f), new Vector3(.006f, .002f, .008f), K.Glow("implant", new Color(1f, .75f, .35f) * 4), 0);
                    break;
            }
            return o;
        }
    }
}
