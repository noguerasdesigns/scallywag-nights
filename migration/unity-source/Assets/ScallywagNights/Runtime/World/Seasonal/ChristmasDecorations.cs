// Christmas in the Scallywag VIP office: a 5.8 m (19 ft) Nordmann fir in the north-east corner by the skyline window,
// dressed by a professional decorator — several hundred warm-white lights that twinkle softly, red, gold and champagne
// baubles, a spiralling red velvet ribbon with bows, a gold bead garland, an illuminated gold star, a velvet skirt and
// a heap of wrapped presents — plus wreaths on the window mullions, garland swags along the window head, a garland
// round the entrance doors and along the back bar, and poinsettias at the doors.
//
// Everything is built once, procedurally, under one "ChristmasDecorations" object that SeasonalDecorationManager shows
// and hides by the calendar. Nothing in the office is moved, changed or covered: the tree stands clear of the desk,
// the conference table, the doors and the skybridge door, and the portrait wall is left untouched.
// Office frame: x -13 (west) … +13 (east), z -9 (entrance) … +9 (window), floor y 0, ceiling 6 (soffit 5.5 at the walls).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal static class ChristmasDecorations
    {
        // the tree: centre, the lowest and highest branch tiers, the widest radius
        static readonly Vector3 TC = new(10.15f, 0, 5.85f);
        const float Base = .42f, Top = 5.18f, MaxR = 1.8f;
        static float R(float h) => .05f + MaxR * Mathf.Pow(Mathf.Clamp01((Top - h) / (Top - Base)), .92f);

        static System.Random rng;
        static float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        internal static GameObject Build(Transform room)
        {
            rng = new System.Random(1225);
            var root = new GameObject("ChristmasDecorations"); root.transform.SetParent(room, false);
            root.SetActive(false);   // the manager shows it
            var twinkle = root.AddComponent<Twinkle>();
            Tree(root.transform, twinkle);
            Presents(root.transform);
            Decor(root.transform, twinkle);
            return root;
        }

        // ================================================================ materials
        static Material needles, innerFir, redGloss, gold, champagne, glitter, velvetRed, goldBead, starGlow;
        static Material[] bulbs;
        static void Materials()
        {
            if (needles) return;
            needles = Cutout(OfficeKit.Lit("Fir needles", new Color(.92f, 1f, .92f), .2f, 0, NeedleTex()), .42f);
            innerFir = OfficeKit.Lit("Fir shadow", new Color(.018f, .045f, .026f), .08f, 0);
            redGloss = OfficeKit.Lit("Bauble red", new Color(.5f, .025f, .035f), .92f, .25f);
            gold = OfficeKit.Lit("Bauble gold", new Color(1f, .74f, .38f), .86f, 1f);
            champagne = OfficeKit.Lit("Bauble champagne", new Color(.93f, .82f, .64f), .8f, 1f);
            glitter = OfficeKit.Lit("Bauble glitter gold", new Color(.9f, .66f, .3f), .5f, 1f, GlitterTex(), new Vector2(.08f, .08f));
            velvetRed = TwoSided(OfficeKit.Lit("Ribbon red velvet", new Color(.4f, .018f, .03f), .36f, 0));
            goldBead = OfficeKit.Lit("Garland gold bead", new Color(1f, .78f, .42f), .9f, 1f);
            starGlow = OfficeKit.Glow("Christmas star", new Color(1f, .8f, .46f) * 9f);
            bulbs = new Material[4];
            for (int i = 0; i < 4; i++) { bulbs[i] = new Material(OfficeKit.Glow("fairy bulb", new Color(1f, .84f, .6f) * 7f)) { name = "Fairy bulb " + i }; }
        }
        static Material Cutout(Material m, float cutoff)
        {
            m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_AlphaCutoff", cutoff); m.EnableKeyword("_ALPHATEST_ON");
            return TwoSided(m);
        }
        static Material TwoSided(Material m)
        {
            m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_CullMode", 0); m.SetFloat("_CullModeForward", 0); m.SetFloat("_DoubleSidedNormalMode", 0);
            try { HDMaterial.ValidateMaterial(m); } catch { }
            return m;
        }
        static Material Wrap(string name, Color c, float smooth, float metal) => OfficeKit.Lit("Gift wrap " + name, c, smooth, metal);

        // ================================================================ the tree
        static void Tree(Transform root, Twinkle tw)
        {
            Materials();
            var t = new GameObject("Christmas tree").transform; t.SetParent(root, false); t.localPosition = TC;
            var fir = new MB(); var shade = new MB();
            // the dark inner cone that stops the eye seeing through to the window
            for (int s = 0; s < 32; s++)
            {
                float a0 = s / 32f * Mathf.PI * 2, a1 = (s + 1) / 32f * Mathf.PI * 2;
                for (float h = Base - .1f; h < Top - .2f; h += .3f)
                {
                    float h1 = Mathf.Min(h + .3f, Top - .2f), r0 = R(h) * .72f, r1 = R(h1) * .72f;
                    var p00 = Ring(a0, r0, h); var p10 = Ring(a1, r0, h); var p01 = Ring(a0, r1, h1); var p11 = Ring(a1, r1, h1);
                    shade.Quad(p00, p01, p11, p10, (p00 + p10).normalized + Vector3.up * .3f);
                }
            }
            // branches in whorls: each a bent card of needles, crossed with a second card for depth
            for (float h = Base; h < Top - .05f; h += .105f)
            {
                float r = R(h); int n = Mathf.Max(5, Mathf.CeilToInt(2 * Mathf.PI * r / .19f)); float spin = Rand(0, 6.3f);
                float pitch = Mathf.Lerp(-24f, 14f, (h - Base) / (Top - Base));
                for (int i = 0; i < n; i++)
                {
                    float a = spin + i * Mathf.PI * 2 / n + Rand(-.12f, .12f);
                    var radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var tangent = new Vector3(-radial.z, 0, radial.x);
                    float len = Mathf.Min(r * .8f + .22f, 1.05f) * Rand(.85f, 1.12f);
                    float pt = (pitch + Rand(-8, 8)) * Mathf.Deg2Rad;
                    var dir = (radial * Mathf.Cos(pt) + Vector3.up * Mathf.Sin(pt)).normalized;
                    var bas = Vector3.up * (h + Rand(-.04f, .04f)) + radial * Mathf.Max(.03f, r * 1.02f - len * Mathf.Cos(pt));
                    var outN = (radial + Vector3.up * .45f).normalized;
                    float w = Mathf.Lerp(.3f, .44f, len);
                    var side = Quaternion.AngleAxis(Rand(-18, 18), dir) * tangent;
                    fir.Card(bas, dir, side, len, w, len * .16f, outN);
                    fir.Card(bas, dir, Quaternion.AngleAxis(70, dir) * side, len * .9f, w * .8f, len * .14f, outN);
                }
            }
            // the leader: a few short upright sprays under the star
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.26f; var radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var dir = (Vector3.up * 2.2f + radial).normalized;
                fir.Card(Vector3.up * (Top - .28f), dir, new Vector3(-radial.z, 0, radial.x), .4f, .22f, .02f, (radial + Vector3.up).normalized);
            }
            fir.Make(t, "Fir branches", needles);
            shade.Make(t, "Fir shadow", innerFir, false);

            // trunk, gold collar, velvet skirt with a gold rope trim
            var trunk = new MB(); trunk.Cylinder(Vector3.zero, .075f, Base + .3f, 10); trunk.Make(t, "Trunk", OfficeKit.Lit("Fir bark", new Color(.13f, .085f, .055f), .15f, 0));
            Part(t, "Tree collar", OfficeKit.Turned("xmas collar", new[] { new Vector2(0, 0), new Vector2(.5f, 0), new Vector2(.56f, .04f), new Vector2(.5f, .1f), new Vector2(.47f, .38f), new Vector2(.54f, .42f), new Vector2(.54f, .46f), new Vector2(0, .46f) }, 40), gold, Vector3.zero);
            var skirt = new MB(); skirt.Disc(new Vector3(0, .008f, 0), 1.6f, 48); skirt.Make(t, "Tree skirt", velvetRed);
            var rope = new List<Vector3>(); for (int i = 0; i <= 64; i++) { float a = i / 64f * Mathf.PI * 2; rope.Add(new Vector3(Mathf.Cos(a) * 1.6f, .018f, Mathf.Sin(a) * 1.6f)); }
            Part(t, "Skirt trim", OfficeKit.Tube("xmas skirt trim", rope, .02f, 8, true), gold, Vector3.zero);

            // baubles: red, gold, champagne and glitter gold, spread by area so the wide base gets its share
            var placed = new List<Vector3>(); var balls = new Dictionary<Material, MB>(); var caps = new MB();
            int tries = 0;
            while (placed.Count < 175 && tries++ < 6000)
            {
                float h = Rand(.6f, Top - .45f); if (Rand(0, 1) > R(h) / MaxR + .08f) continue;
                float a = Rand(0, Mathf.PI * 2), r = R(h) * Rand(.88f, 1f);
                var p = new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r);
                bool clash = false; foreach (var q in placed) if ((q - p).sqrMagnitude < .19f * .19f) { clash = true; break; }
                if (clash) continue;
                placed.Add(p);
                float size = Rand(.045f, .1f) * (h < 2.4f ? 1f : .82f);
                float pick = Rand(0, 1); var m = pick < .38f ? redGloss : pick < .66f ? gold : pick < .86f ? champagne : glitter;
                if (!balls.TryGetValue(m, out var mb)) balls[m] = mb = new MB();
                mb.Sphere(p - Vector3.up * size * .2f, size, 14, 10);
                caps.Cylinder(p + Vector3.up * size * .72f, size * .26f, size * .22f, 8);
            }
            foreach (var kv in balls) kv.Value.Make(t, "Baubles " + kv.Key.name, kv.Key);
            caps.Make(t, "Bauble caps", gold);

            // fairy lights: several hundred warm-white bulbs among the branches, in four groups that twinkle out of step
            var lights = new MB[4]; for (int i = 0; i < 4; i++) lights[i] = new MB();
            int bulbCount = 0; tries = 0;
            while (bulbCount < 520 && tries++ < 8000)
            {
                float h = Rand(.5f, Top - .3f); if (Rand(0, 1) > R(h) / MaxR + .1f) continue;
                float a = Rand(0, Mathf.PI * 2), r = R(h) * Rand(.78f, 1.03f);
                lights[rng.Next(4)].Sphere(new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r), .014f, 6, 4); bulbCount++;
            }
            for (int i = 0; i < 4; i++) lights[i].Make(t, "Fairy lights " + i, bulbs[i], false);
            tw.bulbs = bulbs; tw.bulbBase = new Color(1f, .84f, .6f) * 7f;

            // the red velvet ribbon spiralling down, tucked in and out of the branches
            var ribbon = new MB(); var path = new List<Vector3>(); var across = new List<Vector3>(); var widths = new List<float>();
            int steps = 260; float turns = 3.3f;
            for (int i = 0; i <= steps; i++)
            {
                float s = i / (float)steps, h = Mathf.Lerp(Top - .5f, .75f, s), a = s * turns * Mathf.PI * 2 + .6f;
                var radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                float r = R(h) + .03f + .045f * Mathf.Sin(a * 7f);
                path.Add(radial * r + Vector3.up * h); across.Add((Vector3.up + radial * .4f).normalized); widths.Add(Mathf.Lerp(.1f, .17f, s));
            }
            ribbon.Strip(path, across, widths); ribbon.Make(t, "Velvet ribbon", velvetRed);
            // bows on the ribbon, and a big one under the star
            var bows = new MB();
            for (int i = 0; i < 18; i++)
            {
                int k = Mathf.Clamp(8 + i * 14 + rng.Next(-3, 4), 0, steps); var p = path[k]; var radial = new Vector3(p.x, 0, p.z).normalized;
                Bow(bows, p + radial * .03f, radial, Rand(.85f, 1.1f));
            }
            Bow(bows, new Vector3(0, Top - .42f, 0) + new Vector3(-.6f, 0, -.8f).normalized * .14f, new Vector3(-.6f, 0, -.8f).normalized, 1.7f);
            bows.Make(t, "Velvet bows", velvetRed);
            // the gold bead garland, swagging between tucks on a second spiral
            var bead = new List<Vector3>();
            for (int i = 0; i <= 300; i++)
            {
                float s = i / 300f, h = Mathf.Lerp(Top - .7f, .85f, s), a = s * 2.9f * Mathf.PI * 2 + 3.6f;
                h -= .07f * Mathf.Abs(Mathf.Sin(a * 3f)); var radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                bead.Add(radial * (R(h) + .02f) + Vector3.up * h);
            }
            Part(t, "Gold bead garland", OfficeKit.Tube("xmas bead garland", bead, .013f, 6, false), goldBead, Vector3.zero);

            // the star: an illuminated gold five-point star facing the room, a bright core light
            var star = new MB(); star.Star(Vector3.zero, .3f, .13f, .065f);
            var starT = new GameObject("Star").transform; starT.SetParent(t, false); starT.localPosition = new Vector3(0, Top + .28f, 0);
            starT.localRotation = Quaternion.LookRotation(new Vector3(.6f, 0, .8f));   // faces south-west, towards the room and the doors
            star.Make(starT, "Star", starGlow, false);
            var back = new MB(); back.Star(new Vector3(0, 0, .02f), .33f, .145f, .05f); back.Make(starT, "Star setting", gold);
            Part(starT, "Star stem", OfficeKit.Tube("xmas star stem", new List<Vector3> { new(0, -.38f, .01f), new(0, -.12f, .01f) }, .012f, 6), gold, Vector3.zero);
            var starLight = OfficeKit.Lamp(starT, new Vector3(0, 0, -.25f), 220, 3.2f, new Color(1f, .8f, .5f));

            // the glow from inside the tree onto the floor, the presents and the window glass
            tw.lamps = new[]
            {
                OfficeKit.Lamp(t, new Vector3(-.2f, 1.1f, -.25f), 520, 4.6f, new Color(1f, .77f, .5f)),
                OfficeKit.Lamp(t, new Vector3(-.15f, 2.4f, -.15f), 380, 4f, new Color(1f, .77f, .5f)),
                OfficeKit.Lamp(t, new Vector3(-.1f, 3.7f, -.1f), 240, 3.2f, new Color(1f, .77f, .5f)),
                starLight,
            };
            tw.lampBase = new float[tw.lamps.Length]; for (int i = 0; i < tw.lamps.Length; i++) tw.lampBase[i] = tw.lamps[i].intensity;

            // you can't walk into the tree (the camera's raycasts ignore layer 2, like the furniture)
            var col = new GameObject("Tree collider"); col.layer = 2; col.transform.SetParent(t, false);
            var cap = col.AddComponent<CapsuleCollider>(); cap.radius = 1.2f; cap.height = 4.4f; cap.center = new Vector3(0, 2.2f, 0);
        }

        static Vector3 Ring(float a, float r, float h) => new(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r);

        // A ribbon bow: two loops and two tails, facing `fwd`.
        static void Bow(MB mb, Vector3 c, Vector3 fwd, float k)
        {
            fwd.y = 0; fwd.Normalize(); var side = new Vector3(-fwd.z, 0, fwd.x); var up = Vector3.up;
            float a = .1f * k, b = .065f * k, w = .055f * k;
            for (int sg = -1; sg <= 1; sg += 2)
            {
                var loop = new List<Vector3>(); var acr = new List<Vector3>(); var wid = new List<float>();
                for (int i = 0; i <= 16; i++)
                {
                    float th = i / 16f * Mathf.PI * 2;
                    loop.Add(c + side * sg * a * (1 - Mathf.Cos(th)) + up * b * Mathf.Sin(th) + fwd * .012f * k * Mathf.Sin(th * .5f));
                    acr.Add((fwd + up * .15f).normalized); wid.Add(w);
                }
                mb.Strip(loop, acr, wid);
                var tail = new List<Vector3>(); var tacr = new List<Vector3>(); var twid = new List<float>();
                for (int i = 0; i <= 6; i++)
                {
                    float s = i / 6f;
                    tail.Add(c + side * sg * (.02f + .07f * s) * k - up * .24f * s * k + fwd * .015f * Mathf.Sin(s * 3f) * k);
                    tacr.Add(fwd); twid.Add(w * .9f);
                }
                mb.Strip(tail, tacr, twid);
            }
            mb.Box(c + fwd * .01f * k, new Vector3(.05f, .05f, .035f) * k, Quaternion.LookRotation(fwd));
        }

        // ================================================================ presents
        static void Presents(Transform root)
        {
            Materials();
            var g = new GameObject("Presents").transform; g.SetParent(root, false); g.localPosition = TC;
            var wraps = new[]
            {
                (Wrap("crimson", new Color(.46f, .02f, .03f), .55f, 0), gold),
                (Wrap("gold foil", new Color(1f, .72f, .36f), .78f, 1f), velvetRed),
                (Wrap("champagne", new Color(.9f, .8f, .64f), .6f, .6f), velvetRed),
                (Wrap("forest green", new Color(.02f, .1f, .05f), .55f, 0), gold),
                (Wrap("black lacquer", new Color(.02f, .02f, .022f), .82f, 0), gold),
                (Wrap("ivory", new Color(.86f, .82f, .74f), .5f, 0), gold),
            };
            var boxes = new Dictionary<Material, MB>(); var bows = new MB(); var goldBows = new MB();
            MB Of(Material m) { if (!boxes.TryGetValue(m, out var b)) boxes[m] = b = new MB(); return b; }
            var placed = new List<(Vector2 c, float r, float h, Vector3 size, float yaw)>();
            int tries = 0;
            while (placed.Count < 24 && tries++ < 3000)
            {
                var size = new Vector3(Rand(.26f, .62f), Rand(.2f, .5f), Rand(.26f, .62f));
                float ang = Rand(0, Mathf.PI * 2), dist = Rand(1.25f, 2.3f), yaw = Rand(-12, 12) + (rng.Next(2) == 0 ? 0 : 90);
                var c = new Vector2(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist);
                float br = new Vector2(size.x, size.z).magnitude * .5f;
                var world = new Vector2(TC.x, TC.z) + c;
                if (world.x + br > 12.1f || world.y + br > 8.3f || world.x - br < 7.3f || world.y - br < 3.15f) continue;   // clear of the bookcase, the drapes, the conference table and the desk rug
                bool clash = false; foreach (var p in placed) if ((p.c - c).magnitude < p.r + br + .03f) { clash = true; break; }
                if (clash) continue;
                placed.Add((c, br, size.y, size, yaw));
            }
            int n = 0;
            foreach (var p in placed)
            {
                var (wrap, ribbon) = wraps[n++ % wraps.Length];
                Present(Of(wrap), Of(ribbon), ribbon == gold ? goldBows : bows, new Vector3(p.c.x, 0, p.c.y), p.size, p.yaw, g);
                // smaller presents stacked on some of the big ones
                if (p.size.x > .45f && p.size.z > .45f && n % 2 == 0)
                {
                    var (w2, r2) = wraps[(n + 3) % wraps.Length]; var s2 = new Vector3(p.size.x * Rand(.45f, .65f), Rand(.16f, .3f), p.size.z * Rand(.45f, .65f));
                    Present(Of(w2), Of(r2), r2 == gold ? goldBows : bows, new Vector3(p.c.x, p.size.y, p.c.y), s2, p.yaw + Rand(-25, 25), null);
                }
            }
            foreach (var kv in boxes) kv.Value.Make(g, "Presents " + kv.Key.name, kv.Key);
            bows.Make(g, "Present bows red", velvetRed); goldBows.Make(g, "Present bows gold", gold);
        }

        static void Present(MB box, MB band, MB bow, Vector3 at, Vector3 size, float yaw, Transform colliders)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            box.Box(at + Vector3.up * size.y / 2, size, q);
            float bw = Mathf.Min(size.x, size.z) * .12f + .015f;
            band.Box(at + Vector3.up * (size.y / 2 + .002f), new Vector3(size.x + .008f, size.y + .006f, bw), q);
            band.Box(at + Vector3.up * (size.y / 2 + .002f), new Vector3(bw, size.y + .006f, size.z + .008f), q);
            float k = Mathf.Clamp(Mathf.Min(size.x, size.z) * 2.6f, .7f, 1.5f);
            Bow(bow, at + Vector3.up * (size.y + .045f * k), q * Vector3.forward, k);
            if (colliders)
            {
                var c = new GameObject("Present collider"); c.layer = 2; c.transform.SetParent(colliders, false);
                c.transform.localPosition = at + Vector3.up * size.y / 2; c.transform.localRotation = q; c.AddComponent<BoxCollider>().size = size;
            }
        }

        // ================================================================ wreaths, garlands, poinsettias
        static void Decor(Transform root, Twinkle tw)
        {
            Materials();
            var g = new GameObject("Wreaths and garlands").transform; g.SetParent(root, false);
            var fir = new MB(); var balls = new Dictionary<Material, MB>(); var bows = new MB(); var lights = new MB[4]; for (int i = 0; i < 4; i++) lights[i] = new MB();
            void Ball(Vector3 p, float r, Material m) { if (!balls.TryGetValue(m, out var b)) balls[m] = b = new MB(); b.Sphere(p, r, 10, 8); }
            void Bulb(Vector3 p) => lights[rng.Next(4)].Sphere(p, .012f, 6, 4);

            // wreaths on two window mullions (x -5.2 and +2.6), each hung on a velvet ribbon from the head of the window
            foreach (float x in new[] { -5.2f, 2.6f })
            {
                var c = new Vector3(x, 3.05f, 8.8f); var face = Vector3.back; float R0 = .42f;
                for (int layer = 0; layer < 3; layer++)
                    for (int i = 0; i < 34; i++)
                    {
                        float a = i / 34f * Mathf.PI * 2 + layer * .33f + Rand(-.06f, .06f), rr = R0 + (layer - 1) * .07f;
                        var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); var tangent = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0);
                        var dir = (tangent + radial * Rand(-.35f, .35f) + face * Rand(-.2f, .25f)).normalized;
                        fir.Card(c + radial * rr - dir * .1f + face * (layer * .03f), dir, Vector3.Cross(dir, face).normalized, Rand(.24f, .3f), .16f, .01f, (face + radial * .4f).normalized);
                    }
                for (int i = 0; i < 16; i++)
                {
                    float a = Rand(0, Mathf.PI * 2); var p = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * (R0 + Rand(-.06f, .06f)) + face * .1f;
                    Ball(p, Rand(.03f, .05f), i % 3 == 0 ? gold : i % 3 == 1 ? redGloss : champagne);
                }
                for (int i = 0; i < 40; i++) { float a = Rand(0, Mathf.PI * 2); Bulb(c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * (R0 + Rand(-.1f, .1f)) + face * Rand(.04f, .12f)); }
                BowFacing(bows, c + new Vector3(0, -R0 - .02f, 0) + face * .12f, face, 1.9f);
                var hang = new List<Vector3> { c + new Vector3(0, R0 + .05f, .02f), new(x, 5.42f, 8.82f) };
                var mb = new MB(); mb.Strip(hang, new List<Vector3> { Vector3.right, Vector3.right }, new List<float> { .07f, .07f }); mb.Make(g, "Wreath ribbon", velvetRed);
                BowFacing(bows, new Vector3(x, 5.25f, 8.75f), face, 1.2f);
            }

            // garland swags along the head of the window, gathered at every mullion with a bow
            var anchors = new List<float>(); for (int i = 0; i <= 10; i++) anchors.Add(-13f + 2.6f * i);
            anchors[0] = -12.6f; anchors[10] = 12.6f;
            for (int i = 0; i + 1 < anchors.Count; i++)
            {
                var path = new List<Vector3>();
                for (int s = 0; s <= 20; s++) { float u = s / 20f; path.Add(new Vector3(Mathf.Lerp(anchors[i], anchors[i + 1], u), 5.38f - .42f * (1 - (2 * u - 1) * (2 * u - 1)), 8.45f)); }
                Garland(fir, path, Vector3.back, Bulb, (p, r) => Ball(p, r, rng.Next(2) == 0 ? gold : redGloss));
            }
            for (int i = 1; i < anchors.Count - 1; i++) if (Mathf.Abs(anchors[i] - 2.6f) > .1f && Mathf.Abs(anchors[i] + 5.2f) > .1f) BowFacing(bows, new Vector3(anchors[i], 5.3f, 8.32f), Vector3.back, 1.3f);

            // round the entrance doors: up both sides and swagged across the top (clear of the swinging leaves)
            {
                var path = new List<Vector3>();
                for (int s = 0; s <= 24; s++) path.Add(new Vector3(-2.05f, Mathf.Lerp(.35f, 4.6f, s / 24f), -8.8f));
                for (int s = 1; s <= 20; s++) { float u = s / 20f; path.Add(new Vector3(Mathf.Lerp(-2.05f, 2.05f, u), 4.62f + .08f * Mathf.Sin(u * Mathf.PI) - .22f * Mathf.Sin(u * Mathf.PI * 2) * Mathf.Sin(u * Mathf.PI * 2), -8.8f)); }
                for (int s = 1; s <= 24; s++) path.Add(new Vector3(2.05f, Mathf.Lerp(4.6f, .35f, s / 24f), -8.8f));
                Garland(fir, path, Vector3.forward, Bulb, (p, r) => Ball(p, r, rng.Next(3) == 0 ? champagne : rng.Next(2) == 0 ? gold : redGloss));
                BowFacing(bows, new Vector3(-2.05f, 4.62f, -8.68f), Vector3.forward, 1.6f); BowFacing(bows, new Vector3(2.05f, 4.62f, -8.68f), Vector3.forward, 1.6f);
                BowFacing(bows, new Vector3(0, 4.72f, -8.68f), Vector3.forward, 1.9f);
            }

            // along the back bar, behind the bottles' reach
            {
                var path = new List<Vector3>(); for (int s = 0; s <= 30; s++) path.Add(new Vector3(Mathf.Lerp(-9.4f, -4f, s / 30f), 1.03f, -8.86f));
                Garland(fir, path, (Vector3.forward + Vector3.up).normalized, Bulb, (p, r) => Ball(p, r, rng.Next(2) == 0 ? gold : redGloss), .8f);
                BowFacing(bows, new Vector3(-9.4f, 1.1f, -8.7f), Vector3.forward, 1.1f); BowFacing(bows, new Vector3(-4f, 1.1f, -8.7f), Vector3.forward, 1.1f);
            }

            fir.Make(g, "Garland fir", needles);
            foreach (var kv in balls) kv.Value.Make(g, "Garland baubles " + kv.Key.name, kv.Key);
            bows.Make(g, "Garland bows", velvetRed);
            for (int i = 0; i < 4; i++) lights[i].Make(g, "Garland lights " + i, bulbs[i], false);

            // poinsettias in gold planters either side of the entrance doors
            foreach (float x in new[] { -2.45f, 2.45f }) Poinsettia(g, new Vector3(x, 0, -8.45f));
        }

        static void BowFacing(MB mb, Vector3 c, Vector3 fwd, float k) => Bow(mb, c, fwd, k);

        // Fir sprays along a path, with lights and the odd bauble; `face` is the side the room sees.
        static void Garland(MB fir, List<Vector3> path, Vector3 face, System.Action<Vector3> bulb, System.Action<Vector3, float> ball, float thick = 1f)
        {
            float carry = 0;
            for (int i = 0; i + 1 < path.Count; i++)
            {
                var a = path[i]; var b = path[i + 1]; var along = (b - a); float len = along.magnitude; if (len < 1e-4f) continue; along /= len;
                for (float d = carry; d < len; d += .065f)
                {
                    var p = a + along * d; var perp = Vector3.Cross(along, face).normalized;
                    for (int k = 0; k < 2; k++)
                    {
                        var dir = (along * (k == 0 ? 1 : -1) * Rand(.4f, 1f) + perp * Rand(-1f, 1f) + face * Rand(-.2f, .5f)).normalized;
                        float l = Rand(.2f, .28f) * thick;
                        fir.Card(p - dir * l * .35f, dir, Vector3.Cross(dir, face).normalized, l, .14f * thick, .01f, (face + perp * Rand(-.4f, .4f)).normalized);
                    }
                    if (rng.NextDouble() < .55) bulb(p + perp * Rand(-.08f, .08f) * thick + face * Rand(.03f, .09f));
                    if (rng.NextDouble() < .1) ball(p + perp * Rand(-.05f, .05f) + face * .07f, Rand(.028f, .042f));
                    carry = d + .065f - len;
                }
            }
        }

        static void Poinsettia(Transform parent, Vector3 at)
        {
            var p = new GameObject("Poinsettia").transform; p.SetParent(parent, false); p.localPosition = at;
            Part(p, "Planter", OfficeKit.Turned("xmas planter", new[] { new Vector2(0, 0), new Vector2(.2f, 0), new Vector2(.27f, .42f), new Vector2(.3f, .44f), new Vector2(.28f, .46f), new Vector2(0, .46f) }, 32), gold, Vector3.zero);
            var red = Cutout(OfficeKit.Lit("Poinsettia bracts", Color.white, .35f, 0, LeafTex(true)), .4f);
            var green = Cutout(OfficeKit.Lit("Poinsettia leaves", Color.white, .3f, 0, LeafTex(false)), .4f);
            var r = new MB(); var gmb = new MB();
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51f + Rand(-10, 10); var off = Quaternion.Euler(0, a, 0) * new Vector3(Rand(.04f, .16f), 0, 0);
                float y = .5f + Rand(0, .22f), s = Rand(.32f, .44f);
                var rot = Quaternion.Euler(Rand(-14, 14), Rand(0, 360), Rand(-14, 14));
                gmb.Quad(off + Vector3.up * (y - .04f) + rot * new Vector3(-s * .65f, 0, -s * .65f), off + Vector3.up * (y - .04f) + rot * new Vector3(-s * .65f, 0, s * .65f), off + Vector3.up * (y - .04f) + rot * new Vector3(s * .65f, 0, s * .65f), off + Vector3.up * (y - .04f) + rot * new Vector3(s * .65f, 0, -s * .65f), Vector3.up, true);
                r.Quad(off + Vector3.up * y + rot * new Vector3(-s / 2, 0, -s / 2), off + Vector3.up * y + rot * new Vector3(-s / 2, 0, s / 2), off + Vector3.up * y + rot * new Vector3(s / 2, 0, s / 2), off + Vector3.up * y + rot * new Vector3(s / 2, 0, -s / 2), Vector3.up, true);
            }
            gmb.Make(p, "Leaves", green); r.Make(p, "Bracts", red);
            var c = new GameObject("Planter collider"); c.layer = 2; c.transform.SetParent(p, false); c.transform.localPosition = new Vector3(0, .35f, 0);
            var cc = c.AddComponent<CapsuleCollider>(); cc.radius = .3f; cc.height = .7f;
        }

        static void Part(Transform p, string n, Mesh mesh, Material m, Vector3 at)
        {
            var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.localPosition = at;
            g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = m;
        }

        // ================================================================ textures
        // A fir spray: a stem along u with alternating side shoots, all densely needled, dark glossy green with lighter tips.
        static Texture2D NeedleTex()
        {
            const int W = 512, Hh = 256; var px = new Color[W * Hh]; var bg = new Color(.06f, .15f, .08f, 0); for (int i = 0; i < px.Length; i++) px[i] = bg;
            var r = new System.Random(7);
            float Rf(float a, float b) => a + (float)r.NextDouble() * (b - a);
            void Line(Vector2 a, Vector2 b, Color c, float th)
            {
                int n = Mathf.CeilToInt((b - a).magnitude * 1.5f) + 1;
                for (int i = 0; i <= n; i++)
                {
                    var p = Vector2.Lerp(a, b, i / (float)n); float t2 = th * Mathf.Lerp(1f, .55f, i / (float)n);
                    for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++)
                    {
                        if (dx * dx + dy * dy > t2 * t2) continue; int x = (int)p.x + dx, y = (int)p.y + dy;
                        if (x < 0 || y < 0 || x >= W || y >= Hh) continue; var col = Color.Lerp(c, c * 1.25f, i / (float)n); col.a = 1; px[y * W + x] = col;
                    }
                }
            }
            void Needles(Vector2 a, Vector2 b, float len)
            {
                var d = (b - a); float L = d.magnitude; d /= L; var n = new Vector2(-d.y, d.x);
                for (float s = 0; s < L; s += 2.6f)
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        float ang = Rf(45, 72) * Mathf.Deg2Rad, l = len * Rf(.75f, 1.15f) * Mathf.Lerp(1f, .7f, s / L);
                        var dir = d * Mathf.Cos(ang) + n * sg * Mathf.Sin(ang); var p = a + d * s;
                        float tip = s / L; var c = Color.Lerp(new Color(Rf(.05f, .08f), Rf(.17f, .24f), Rf(.08f, .11f)), new Color(.16f, .33f, .15f), tip * tip * .8f + Rf(0, .15f));
                        Line(p, p + dir * l, c, 1.6f);
                    }
            }
            var stemA = new Vector2(4, Hh / 2f); var stemB = new Vector2(W - 8, Hh / 2f + 4);
            for (int k = 0; k < 12; k++)
            {
                float u0 = 34 + k * 37; int sg = k % 2 == 0 ? 1 : -1; float L = Mathf.Min(120, (W - u0) * .5f);
                var a = Vector2.Lerp(stemA, stemB, u0 / W); float ang = Rf(28, 40) * Mathf.Deg2Rad;
                var b = a + new Vector2(Mathf.Cos(ang), sg * Mathf.Sin(ang)) * L; b.y = Mathf.Clamp(b.y, 14, Hh - 14);
                Line(a, b, new Color(.2f, .15f, .08f), 1.6f); Needles(a, b, 15);
            }
            Line(stemA, stemB, new Color(.22f, .16f, .08f), 2.6f); Needles(stemA, stemB, 19);
            var t = new Texture2D(W, Hh, TextureFormat.RGBA32, true) { name = "Fir spray", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            t.SetPixels(px); t.Apply(true); return t;
        }

        // Poinsettia rosette: pointed bracts round a centre (red with a few yellow cyathia), or the green leaves beneath.
        static Texture2D LeafTex(bool red)
        {
            const int S = 256; var px = new Color[S * S]; var bg = red ? new Color(.45f, .03f, .04f, 0) : new Color(.05f, .16f, .07f, 0);
            for (int i = 0; i < px.Length; i++) px[i] = bg;
            int petals = red ? 7 : 6;
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = (x - S / 2f) / (S / 2f), v = (y - S / 2f) / (S / 2f), rr = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u);
                float k = a * petals / (2 * Mathf.PI); float f = k - Mathf.Floor(k) - .5f;   // -0.5 … 0.5 across a petal
                float width = .5f * Mathf.Sin(Mathf.Clamp01(rr) * Mathf.PI) * (1 - rr * .25f);
                if (rr < .97f && Mathf.Abs(f) < width * .9f)
                {
                    float vein = Mathf.Abs(f) < .02f ? .75f : 1f;
                    var c = red ? new Color(.5f, .025f, .04f) * Mathf.Lerp(1.1f, .8f, rr) : new Color(.05f, .17f, .07f) * Mathf.Lerp(1.15f, .8f, rr);
                    c *= vein; c.a = 1; px[y * S + x] = c;
                }
                if (red && rr < .09f) { bool dot = ((x / 6) + (y / 6)) % 2 == 0; px[y * S + x] = dot ? new Color(.85f, .7f, .15f, 1) : new Color(.25f, .3f, .05f, 1); }
            }
            var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = red ? "Poinsettia bracts" : "Poinsettia leaves", wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px); t.Apply(true); return t;
        }

        static Texture2D GlitterTex()
        {
            const int S = 128; var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "Glitter" }; var r = new System.Random(3);
            var px = new Color[S * S]; for (int i = 0; i < px.Length; i++) { float g = .55f + (float)r.NextDouble() * .45f; if (r.NextDouble() < .06) g = 1.6f; px[i] = new Color(g, g, g, 1); }
            t.SetPixels(px); t.Apply(true); return t;
        }

        // ================================================================ mesh builder
        sealed class MB
        {
            readonly List<Vector3> v = new(), n = new(); readonly List<Vector2> uv = new(); readonly List<int> t = new();

            internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, bool fullUv = false)
            {
                int i = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); for (int k = 0; k < 4; k++) n.Add(normal.normalized);
                uv.Add(new(0, 0)); uv.Add(new(0, 1)); uv.Add(new(1, 1)); uv.Add(new(1, 0));
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            // a bent card: u along the branch (0 at the base), v across; drooping by `droop` at the tip
            internal void Card(Vector3 bas, Vector3 dir, Vector3 side, float len, float width, float droop, Vector3 normal)
            {
                int i0 = v.Count; const int seg = 3; side = side.normalized;
                for (int s = 0; s <= seg; s++)
                {
                    float f = s / (float)seg; var p = bas + dir * len * f + Vector3.down * droop * f * f; float w = width * (.6f + .4f * Mathf.Sin(Mathf.Min(1, f * 1.4f + .15f) * Mathf.PI * .5f));
                    v.Add(p - side * w / 2); v.Add(p + side * w / 2); n.Add(normal); n.Add(normal); uv.Add(new(f, 0)); uv.Add(new(f, 1));
                }
                for (int s = 0; s < seg; s++) { int a = i0 + s * 2; t.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 }); }
            }
            internal void Sphere(Vector3 c, float r, int lon, int lat)
            {
                int i0 = v.Count;
                for (int y = 0; y <= lat; y++) for (int x = 0; x <= lon; x++)
                {
                    float th = y / (float)lat * Mathf.PI, ph = x / (float)lon * Mathf.PI * 2;
                    var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    v.Add(c + d * r); n.Add(d); uv.Add(new(x / (float)lon, y / (float)lat));
                }
                for (int y = 0; y < lat; y++) for (int x = 0; x < lon; x++)
                { int a = i0 + y * (lon + 1) + x, b = a + lon + 1; t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b }); }
            }
            internal void Cylinder(Vector3 c, float r, float h, int sides)
            {
                int i0 = v.Count;
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    v.Add(c + d * r); v.Add(c + d * r + Vector3.up * h); n.Add(d); n.Add(d); uv.Add(new(s / (float)sides, 0)); uv.Add(new(s / (float)sides, 1));
                }
                for (int s = 0; s < sides; s++) { int a = i0 + s * 2; t.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 }); }
                int top = v.Count; v.Add(c + Vector3.up * h); n.Add(Vector3.up); uv.Add(new(.5f, .5f));
                for (int s = 0; s <= sides; s++) { float a = s / (float)sides * Mathf.PI * 2; v.Add(c + new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r)); n.Add(Vector3.up); uv.Add(new(.5f, .5f)); }
                for (int s = 0; s < sides; s++) t.AddRange(new[] { top, top + 2 + s, top + 1 + s });
            }
            internal void Disc(Vector3 c, float r, int sides)
            {
                int i0 = v.Count; v.Add(c); n.Add(Vector3.up); uv.Add(new(.5f, .5f));
                for (int s = 0; s <= sides; s++) { float a = s / (float)sides * Mathf.PI * 2; v.Add(c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); n.Add(Vector3.up); uv.Add(new(.5f + Mathf.Cos(a) * .5f, .5f + Mathf.Sin(a) * .5f)); }
                for (int s = 0; s < sides; s++) t.AddRange(new[] { i0, i0 + 2 + s, i0 + 1 + s });
            }
            internal void Box(Vector3 c, Vector3 size, Quaternion q)
            {
                var h = size / 2;
                void F(Vector3 nn, Vector3 u, Vector3 w)
                {
                    var o = c + q * Vector3.Scale(nn, h); var du = q * Vector3.Scale(u, h); var dw = q * Vector3.Scale(w, h);
                    Quad(o - du - dw, o - du + dw, o + du + dw, o + du - dw, q * nn);
                }
                F(Vector3.up, Vector3.right, Vector3.forward); F(Vector3.down, Vector3.forward, Vector3.right);
                F(Vector3.right, Vector3.forward, Vector3.up); F(Vector3.left, Vector3.up, Vector3.forward);
                F(Vector3.forward, Vector3.up, Vector3.right); F(Vector3.back, Vector3.right, Vector3.up);
            }
            // a flat ribbon along a path; `across` gives the width direction at each point
            internal void Strip(List<Vector3> path, List<Vector3> across, List<float> width)
            {
                int i0 = v.Count;
                for (int i = 0; i < path.Count; i++)
                {
                    var tan = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                    var ac = across[i].normalized; var nn = Vector3.Cross(tan, ac).normalized; if (nn.sqrMagnitude < .5f) nn = Vector3.up;
                    v.Add(path[i] - ac * width[i] / 2); v.Add(path[i] + ac * width[i] / 2); n.Add(nn); n.Add(nn);
                    uv.Add(new(i / (float)(path.Count - 1), 0)); uv.Add(new(i / (float)(path.Count - 1), 1));
                }
                for (int i = 0; i + 1 < path.Count; i++) { int a = i0 + i * 2; t.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 }); }
            }
            // a five-point star in the XY plane, bevelled to a ridge (depth d each side)
            internal void Star(Vector3 c, float outer, float inner, float d)
            {
                var rim = new List<Vector3>(); for (int i = 0; i < 10; i++) { float a = Mathf.PI / 2 + i * Mathf.PI / 5; float r = i % 2 == 0 ? outer : inner; rim.Add(c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0)); }
                foreach (int sg in new[] { -1, 1 })
                {
                    var apex = c + new Vector3(0, 0, -sg * d);
                    for (int i = 0; i < 10; i++)
                    {
                        var a = rim[i]; var b = rim[(i + 1) % 10]; var nn = Vector3.Cross(b - a, apex - a).normalized * sg; if (Vector3.Dot(nn, new Vector3(0, 0, -sg)) < 0) nn = -nn;
                        int k = v.Count; v.Add(apex); v.Add(a); v.Add(b); n.Add(nn); n.Add(nn); n.Add(nn); uv.Add(new(.5f, .5f)); uv.Add(Vector2.zero); uv.Add(Vector2.one);
                        if (sg > 0) t.AddRange(new[] { k, k + 1, k + 2 }); else t.AddRange(new[] { k, k + 2, k + 1 });
                    }
                }
            }
            internal void Make(Transform parent, string name, Material m, bool shadows = true)
            {
                if (v.Count == 0) return;
                var mesh = new Mesh { name = "Christmas · " + name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); mesh.RecalculateTangents();
                var g = new GameObject(name); g.transform.SetParent(parent, false);
                g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
                r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
        }
    }

    // Soft, out-of-step twinkle for the four bulb groups, and a gentle breathing of the tree's own lights.
    internal sealed class Twinkle : MonoBehaviour
    {
        internal Material[] bulbs; internal Color bulbBase; internal Light[] lamps; internal float[] lampBase;
        static readonly int Unlit = Shader.PropertyToID("_UnlitColor");
        static readonly float[] speed = { 1.7f, 2.3f, 1.3f, 2.9f }, phase = { 0f, 2.1f, 4.0f, 5.3f };
        void Update()
        {
            float t = Time.time;
            if (bulbs != null)
                for (int i = 0; i < bulbs.Length; i++)
                {
                    float k = .55f + .45f * Mathf.Pow(.5f + .5f * Mathf.Sin(t * speed[i] + phase[i]), 1.6f);
                    if (bulbs[i]) bulbs[i].SetColor(Unlit, bulbBase * k);
                }
            if (lamps != null)
                for (int i = 0; i < lamps.Length; i++)
                    if (lamps[i]) lamps[i].intensity = lampBase[i] * (.93f + .07f * Mathf.Sin(t * (1.1f + i * .37f) + i));
        }
    }
}
