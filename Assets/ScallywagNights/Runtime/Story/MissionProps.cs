// Real-looking mission objects instead of glowing cubes: each "collect" item is built to what its label says it is
// (a steel cash box, a phone, rifle crates, a manila case file, a tea tray...), sitting on the ground the way it would
// be left; hack nodes are roadside CCTV junction boxes on a pole with a camera on top and a screen that fills as you
// work; the cartel drop is a plastic-wrapped bale with a float that rides the swell. All built from primitives with
// HDRP/Lit materials, pivot on the ground (or the waterline).
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.Story
{
    public static class MissionProps
    {
        public enum Carry { Pocket, TwoHands }

        static Material Mat(Color c, float smooth, float metal, Color emit = default)
        {
            var sh = Shader.Find("HDRP/Lit"); var wa = World.WorldAssets.Instance;
            var m = sh ? new Material(sh) : new Material(wa && wa.metalDark ? wa.metalDark : null);
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (emit != default) { m.SetColor("_EmissiveColor", emit); m.EnableKeyword("_EMISSIVE_COLOR_MAP"); }
            try { HDMaterial.ValidateMaterial(m); } catch { }
            return m;
        }
        static Material steel, olive, wood, card, tape, black, screen, manila, leather, yellow, plastic, orange, white, chrome, porcelain, tea, grey, camGlass, red;
        static void Mats()
        {
            if (steel) return;
            steel = Mat(new Color(.36f, .38f, .40f), .55f, .85f); olive = Mat(new Color(.20f, .23f, .14f), .25f, .1f); wood = Mat(new Color(.42f, .30f, .18f), .2f, 0);
            card = Mat(new Color(.55f, .40f, .25f), .15f, 0); tape = Mat(new Color(.75f, .62f, .40f), .55f, 0); black = Mat(new Color(.02f, .02f, .025f), .8f, .2f);
            screen = Mat(new Color(.02f, .03f, .05f), .95f, 0, new Color(.25f, .55f, 1f) * 6f); manila = Mat(new Color(.82f, .70f, .45f), .2f, 0);
            leather = Mat(new Color(.08f, .06f, .05f), .45f, 0); yellow = Mat(new Color(.95f, .72f, .05f), .45f, .1f); plastic = Mat(new Color(.04f, .05f, .06f), .9f, 0);
            orange = Mat(new Color(1f, .35f, .05f), .6f, 0); white = Mat(new Color(.85f, .85f, .82f), .35f, 0); chrome = Mat(new Color(.8f, .8f, .82f), .92f, 1f);
            porcelain = Mat(new Color(.93f, .92f, .88f), .85f, 0); tea = Mat(new Color(.30f, .15f, .05f), .95f, 0); grey = Mat(new Color(.55f, .57f, .58f), .35f, .6f);
            camGlass = Mat(new Color(.01f, .01f, .015f), .98f, 0); red = Mat(new Color(.9f, .05f, .05f), .5f, 0, new Color(1f, .05f, .05f) * 4f);
        }

        static Transform P(PrimitiveType t, Transform parent, Vector3 pos, Vector3 size, Material m, Vector3 euler = default, bool collider = false)
        {
            var g = GameObject.CreatePrimitive(t); if (!collider) Object.Destroy(g.GetComponent<Collider>()); else g.layer = 2;
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(euler); g.transform.localScale = size;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; return g.transform;
        }
        static Transform Box(Transform p, Vector3 pos, Vector3 size, Material m, Vector3 euler = default) => P(PrimitiveType.Cube, p, pos, size, m, euler);
        static Transform Cyl(Transform p, Vector3 pos, float d, float h, Material m, Vector3 euler = default) => P(PrimitiveType.Cylinder, p, pos, new Vector3(d, h / 2, d), m, euler);

        // A collect-objective item. `size` is roughly its footprint (for where hands go when it's carried).
        public static GameObject Item(string label, out Carry carry, out Vector3 size)
        {
            Mats(); var l = (label ?? "").ToLowerInvariant(); var root = new GameObject(label ?? "item"); var t = root.transform; carry = Carry.Pocket;
            if (l.Contains("phone"))
            {
                size = new Vector3(.075f, .01f, .155f); Box(t, new Vector3(0, .005f, 0), size, black, new Vector3(0, 23, 0));
                Box(t, new Vector3(0, .0105f, 0), new Vector3(.068f, .001f, .145f), screen, new Vector3(0, 23, 0));
            }
            else if (l.Contains("file") || l.Contains("plans") || l.Contains("book") || l.Contains("ledger"))
            {
                bool book = l.Contains("book") || l.Contains("ledger"); size = book ? new Vector3(.17f, .035f, .24f) : new Vector3(.24f, .02f, .31f);
                Box(t, new Vector3(0, size.y / 2, 0), size, book ? leather : manila, new Vector3(0, -12, 0));
                Box(t, new Vector3(.004f, size.y / 2, .002f), new Vector3(size.x - .01f, size.y * .8f, size.z - .012f), white, new Vector3(0, -12, 0));   // pages
                if (!book) Box(t, new Vector3(.03f, size.y + .001f, -.11f), new Vector3(.12f, .002f, .025f), white, new Vector3(0, -12, 0));          // label strip
            }
            else if (l.Contains("cash"))
            {
                size = new Vector3(.36f, .13f, .26f); Box(t, new Vector3(0, .065f, 0), size, steel, new Vector3(0, 8, 0));
                Box(t, new Vector3(0, .132f, 0), new Vector3(.37f, .012f, .27f), grey, new Vector3(0, 8, 0));
                Box(t, new Vector3(0, .15f, 0), new Vector3(.12f, .02f, .02f), black, new Vector3(0, 8, 0));                                     // handle
                Box(t, new Vector3(0, .09f, -.132f), new Vector3(.04f, .03f, .006f), chrome, new Vector3(0, 8, 0));                               // lock
            }
            else if (l.Contains("tea"))
            {
                carry = Carry.TwoHands; size = new Vector3(.46f, .12f, .32f);
                Box(t, new Vector3(0, .01f, 0), new Vector3(.46f, .015f, .32f), wood);
                Cyl(t, new Vector3(-.08f, .075f, 0), .14f, .11f, porcelain); Cyl(t, new Vector3(-.08f, .14f, 0), .05f, .03f, porcelain);
                Cyl(t, new Vector3(.01f, .07f, 0), .025f, .015f, porcelain, new Vector3(0, 0, 60));                                               // spout
                for (int i = 0; i < 2; i++) { Cyl(t, new Vector3(.13f, .04f, -.07f + i * .14f), .065f, .05f, porcelain); Cyl(t, new Vector3(.13f, .064f, -.07f + i * .14f), .056f, .002f, tea); }
            }
            else if (l.Contains("controller"))
            {
                carry = Carry.TwoHands; size = new Vector3(.48f, .28f, .32f);
                Box(t, new Vector3(0, .14f, 0), size, yellow); Box(t, new Vector3(0, .2f, -.165f), new Vector3(.32f, .12f, .01f), black);
                Box(t, new Vector3(0, .2f, -.171f), new Vector3(.14f, .06f, .002f), screen);
                foreach (float s in new[] { -1f, 1f }) Box(t, new Vector3(s * .26f, .2f, 0), new Vector3(.03f, .03f, .2f), black);                   // handles
            }
            else if (l.Contains("crate") || l.Contains("shipment") || l.Contains("cargo"))
            {
                carry = Carry.TwoHands; bool military = l.Contains("rifle") || l.Contains("shipment"); var m = military ? olive : wood;
                size = military ? new Vector3(1.05f, .32f, .42f) : new Vector3(.7f, .45f, .5f);
                int stack = l.Contains("crates") || l.Contains("shipment") || l.Contains("cargo") ? 2 : 1;
                for (int k = 0; k < stack; k++)
                {
                    float y = k * (size.y + .005f), yaw = k * 3f;
                    Box(t, new Vector3(0, y + size.y / 2, 0), size, m, new Vector3(0, yaw, 0));
                    foreach (float s in new[] { -.35f, .35f }) Box(t, new Vector3(s * size.x, y + size.y / 2, 0), new Vector3(.04f, size.y + .01f, size.z + .01f), military ? black : wood, new Vector3(0, yaw, 0));   // straps / battens
                    if (military) Box(t, new Vector3(0, y + size.y * .55f, -size.z / 2 - .002f), new Vector3(.36f, .07f, .002f), Mat(new Color(.85f, .82f, .7f), .2f, 0), new Vector3(0, yaw, 0));   // stencil plate
                }
                size.y *= stack;
            }
            else   // a package / box / Ben's package
            {
                carry = Carry.TwoHands; size = new Vector3(.42f, .30f, .32f);
                Box(t, new Vector3(0, .15f, 0), size, card, new Vector3(0, 6, 0));
                Box(t, new Vector3(0, .301f, 0), new Vector3(.43f, .004f, .07f), tape, new Vector3(0, 6, 0));
                Box(t, new Vector3(.05f, .2f, -.161f), new Vector3(.12f, .08f, .002f), white, new Vector3(0, 6, 0));                                 // shipping label
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return root;
        }

        // A CCTV junction box on a pole: steel cabinet at chest height with an open door and a small screen, a camera on top.
        // Children: "Panel" (where hands go, +z out of the face), "Fill" (progress bar, scale x 0..1), "Status" (light).
        public static GameObject Terminal()
        {
            Mats(); var root = new GameObject("Camera Node"); var t = root.transform;
            var pole = Cyl(t, new Vector3(0, 1.6f, .18f), .09f, 3.2f, grey); var col = pole.gameObject.AddComponent<CapsuleCollider>(); col.gameObject.layer = 2;
            Box(t, new Vector3(0, 1.15f, 0), new Vector3(.46f, .58f, .2f), steel);                                                   // cabinet
            Box(t, new Vector3(-.37f, 1.15f, -.2f), new Vector3(.44f, .56f, .015f), steel, new Vector3(0, -62, 0));              // door swung open
            var panel = new GameObject("Panel").transform; panel.SetParent(t, false); panel.localPosition = new Vector3(0, 1.17f, -.1f); panel.localRotation = Quaternion.Euler(0, 180, 0);
            Box(t, new Vector3(0, 1.17f, -.101f), new Vector3(.38f, .48f, .004f), Mat(new Color(.12f, .14f, .13f), .3f, .2f));     // circuit board back plate
            for (int i = 0; i < 5; i++) Box(t, new Vector3(-.12f + i * .06f, 1.02f, -.105f), new Vector3(.035f, .1f, .012f), black); // terminal blocks
            Box(t, new Vector3(0, 1.3f, -.106f), new Vector3(.2f, .09f, .004f), plastic);                                          // screen bezel
            var fill = Box(t, new Vector3(-.085f, 1.3f, -.109f), new Vector3(.001f, .05f, .002f), screen); fill.name = "Fill";
            var led = Cyl(t, new Vector3(.15f, 1.38f, -.106f), .02f, .004f, red, new Vector3(90, 0, 0)); led.name = "Status";
            Cyl(t, new Vector3(0, 1.05f, .25f), .03f, 1.3f, black);                                                                   // conduit to the camera
            var cam = new GameObject("Camera").transform; cam.SetParent(t, false); cam.localPosition = new Vector3(0, 3.15f, .1f); cam.localRotation = Quaternion.Euler(18, 160, 0);
            Box(cam, new Vector3(0, 0, .12f), new Vector3(.14f, .13f, .34f), white); Box(cam, new Vector3(0, .08f, .14f), new Vector3(.18f, .015f, .38f), white);   // housing + sunshade
            Cyl(cam, new Vector3(0, 0, .295f), .09f, .01f, camGlass, new Vector3(90, 0, 0)); Box(cam, new Vector3(0, -.06f, -.02f), new Vector3(.05f, .1f, .05f), grey);
            var glow = new GameObject("Glow").AddComponent<Light>(); glow.transform.SetParent(t, false); glow.transform.localPosition = new Vector3(0, 1.3f, -.35f);
            glow.type = LightType.Point; glow.color = new Color(.3f, .6f, 1f); glow.range = 2.2f; glow.intensity = 60; glow.shadows = LightShadows.None;
            return root;
        }

        // A cartel bale like the ones on the Coast Guard pallets: a fat pillow of bricks shrink-wrapped in black or white
        // plastic or sewn into burlap, tied off with twine, a pink tag on the knot. ~0.9 x 0.42 x 0.6 m. Pivot at the
        // bottom; it floats with about a third under water.
        public static GameObject Bale(int variant)
        {
            Mats(); var root = new GameObject("Bale"); var t = root.transform;
            var skin = (variant % 20) switch { < 9 => Mat(new Color(.05f, .05f, .055f), .82f, 0), < 17 => Mat(new Color(.9f, .9f, .87f), .7f, 0), _ => Mat(new Color(.55f, .44f, .28f), .15f, 0) };
            var twine = Mat(new Color(.62f, .52f, .36f), .2f, 0); var pink = Mat(new Color(1f, .25f, .55f), .5f, 0, new Color(1f, .2f, .5f) * .4f);
            float yaw = (variant * 37 % 9) - 4;
            Box(t, new Vector3(0, .21f, 0), new Vector3(.82f, .34f, .52f), skin, new Vector3(0, yaw, 0));                          // the bricks
            P(PrimitiveType.Sphere, t, new Vector3(0, .21f, 0), new Vector3(.94f, .44f, .62f), skin, new Vector3(0, yaw, 0));         // the wrap bulging over them
            P(PrimitiveType.Sphere, t, new Vector3(.3f, .38f, .12f), new Vector3(.22f, .07f, .18f), skin, new Vector3(0, yaw + 20, 0)); // a fold of plastic
            foreach (float x in new[] { -.24f, .24f }) Box(t, new Vector3(x, .21f, 0), new Vector3(.015f, .46f, .64f), twine, new Vector3(0, yaw, 0));   // twine round it
            Box(t, new Vector3(0, .21f, 0), new Vector3(.96f, .46f, .015f), twine, new Vector3(0, yaw, 0));
            var tag = Box(t, new Vector3(.25f, .45f, -.05f), new Vector3(.06f, .004f, .1f), pink, new Vector3(0, yaw + 30, 0));
            return root;
        }
        public static GameObject FloatingPackage() => Bale(Random.Range(0, 20));
        // A wooden pallet for the bales to be stacked on.
        public static GameObject Pallet()
        {
            Mats(); var root = new GameObject("Pallet"); var t = root.transform; var w = Mat(new Color(.6f, .48f, .3f), .2f, 0);
            for (int i = 0; i < 7; i++) Box(t, new Vector3(-.6f + i * .2f, .13f, 0), new Vector3(.14f, .02f, 1.4f), w);
            foreach (float z in new[] { -.65f, 0f, .65f }) Box(t, new Vector3(0, .06f, z), new Vector3(1.35f, .1f, .1f), w);
            return root;
        }

        // A caught fish to show on the line: body, tail, a hint of colour by species rarity.
        public static GameObject Fish(float lengthM, int rarity)
        {
            Mats(); var root = new GameObject("Fish"); var t = root.transform;
            var col = rarity >= 4 ? new Color(.7f, .55f, .15f) : rarity >= 2 ? new Color(.55f, .6f, .62f) : new Color(.45f, .5f, .45f);
            var body = Mat(col, .9f, .4f);
            P(PrimitiveType.Sphere, t, new Vector3(0, -lengthM * .45f, 0), new Vector3(lengthM * .22f, lengthM * .62f, lengthM * .12f), body);
            Box(t, new Vector3(0, -lengthM * .88f, 0), new Vector3(lengthM * .26f, lengthM * .12f, .01f), body, new Vector3(0, 0, 45));
            return root;
        }
    }
}
