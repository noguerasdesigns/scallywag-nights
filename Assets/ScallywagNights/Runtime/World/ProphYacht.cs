// Proph's mega yacht "Slice of Life", built to the Scallywags blueprint: a ~90 m black hull with gold sheer, waterline
// and sweep lines, five tiered decks with dark glass and gold-lit edges, teak decks, a helipad with a black-and-gold
// helicopter, radar domes, a stern pool on the aft deck, a low beach-club deck with a gangway to the quay, "Scallywags"
// with the crown on both sides, the name on the transom, and crown flags. It replaces the small yacht in tower.glb.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Game;

namespace ScallywagNights.World
{
    public class ProphYacht : MonoBehaviour
    {
        public const string Name = "Slice of Life";
        public static ProphYacht Instance { get; private set; }
        // Berth: the open channel south of the tower (water from x 3186–3224, z 410–555, probed with GroundLine).
        public static readonly Vector3 Berth = new Vector3(3208f, 0f, 500f);
        public const float Length = 90f, Beam = 15f;

        const float Stern = -45f, Bow = 45f, ClubTop = 2.2f, ClubEnd = -38f;
        public Vector3 Local(float x, float y, float z) => transform.TransformPoint(new Vector3(x, y, z));
        public Vector3 AftDeck => Local(0, ClubTop + 0.05f, -41.5f);       // beach-club deck: boarding / fishing spot
        public Vector3 Helipad => Local(0, 16.2f, 6f);
        public Vector3 SternRail => Local(0, ClubTop + 0.05f, Stern + 1.6f);   // where the angler stands to fish over the stern

        // ---------- hull profile (local: +z bow, y up, waterline 0) ----------
        static float HalfW(float z)
        {
            if (z > 12f) { float t = (z - 12f) / (Bow - 12f); return 7.5f * Mathf.Sqrt(Mathf.Max(0, 1 - t * t)); }
            if (z < -40f) return 7.5f - (-40f - z) * 0.07f;
            return 7.5f;
        }
        static float Sheer(float z) => z < ClubEnd ? ClubTop : 6.5f + Mathf.Max(0, z - 15f) * 0.035f;
        static float Keel(float z) => z < 28f ? -2.4f : Mathf.Lerp(-2.4f, 3.4f, (z - 28f) / (Bow - 28f));

        class MB
        {
            public readonly List<Vector3> v = new List<Vector3>(); public readonly List<int> t = new List<int>(); public readonly List<Vector2> uv = new List<Vector2>();
            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 hint)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), hint) < 0) { var s = b; b = c; c = s; }
                int i = v.Count; v.Add(a); v.Add(b); v.Add(c); uv.Add(new Vector2(a.x + a.z, a.y)); uv.Add(new Vector2(b.x + b.z, b.y)); uv.Add(new Vector2(c.x + c.z, c.y)); t.Add(i); t.Add(i + 1); t.Add(i + 2);
            }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hint) { Tri(a, b, c, hint); Tri(a, c, d, hint); }
            public Mesh Build(string n)
            {
                var m = new Mesh { name = n, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                m.SetVertices(v); m.SetTriangles(t, 0); m.SetUVs(0, uv); m.RecalculateNormals(); m.RecalculateBounds(); return m;
            }
        }

        MB hull, teak, glass, gold, white, pool;

        // Superstructure footprint: straight aft end, elliptical bow.
        static List<Vector2> Foot(float hw, float zb, float zf, float zp)
        {
            var p = new List<Vector2> { new Vector2(-hw, zb), new Vector2(hw, zb) };
            for (int i = 0; i <= 10; i++) { float a = i / 10f * Mathf.PI; p.Add(new Vector2(hw * Mathf.Cos(a), zf + (zp - zf) * Mathf.Sin(a))); }
            return p;
        }
        static void Prism(List<Vector2> f, float y0, float y1, MB sides, MB top)
        {
            var c = Vector2.zero; foreach (var p in f) c += p; c /= f.Count;
            for (int i = 0; i < f.Count; i++)
            {
                var a = f[i]; var b = f[(i + 1) % f.Count]; if ((a - b).sqrMagnitude < 1e-6f) continue;
                var mid = (a + b) / 2 - c; var hint = new Vector3(mid.x, 0, mid.y);
                sides?.Quad(new Vector3(a.x, y0, a.y), new Vector3(b.x, y0, b.y), new Vector3(b.x, y1, b.y), new Vector3(a.x, y1, a.y), hint);
                top?.Tri(new Vector3(c.x, y1, c.y), new Vector3(a.x, y1, a.y), new Vector3(b.x, y1, b.y), Vector3.up);
            }
        }
        // A level of the superstructure: walls, a dark glass band, an overhanging teak deck plate with a gold-lit edge and rail.
        void Level(float hw, float zb, float zf, float zp, float y0, float y1, bool plate = true)
        {
            Prism(Foot(hw, zb, zf, zp), y0, y1, hull, plate ? null : hull);
            Prism(Foot(hw + 0.03f, zb - 0.03f, zf, zp + 0.03f), y0 + 0.75f, y1 - 0.55f, glass, null);
            if (!plate) return;
            float o = 0.7f; var pf = Foot(hw + o, zb - o, zf, zp + o);
            Prism(pf, y1, y1 + 0.28f, hull, teak);
            Prism(Foot(hw + o + 0.02f, zb - o - 0.02f, zf, zp + o + 0.02f), y1 + 0.06f, y1 + 0.2f, gold, null);
            Prism(Foot(hw + o - 0.05f, zb - o + 0.05f, zf, zp + o - 0.05f), y1 + 1.12f, y1 + 1.18f, gold, null);
        }
        // A strip that follows the hull side (both sides), offset out from the plating.
        void HullStrip(MB mb, float z0, float z1, System.Func<float, float> y, float halfT, float off = 0.04f)
        {
            for (float z = z0; z < z1 - 0.01f; z += 1f)
            {
                float za = z, zb2 = Mathf.Min(z + 1f, z1);
                foreach (var s in new[] { -1f, 1f })
                {
                    float xa = s * (HalfW(za) + off), xb = s * (HalfW(zb2) + off);
                    mb.Quad(new Vector3(xa, y(za) - halfT, za), new Vector3(xb, y(zb2) - halfT, zb2), new Vector3(xb, y(zb2) + halfT, zb2), new Vector3(xa, y(za) + halfT, za), new Vector3(s, 0, 0));
                }
            }
        }
        void HullSegment(float z0, float z1, bool club)
        {
            const float step = 1f; Vector3[] Ring(float z)
            {
                float w = HalfW(z), s = club ? ClubTop : Sheer(z), k = Keel(z), ch = Mathf.Min(0.8f, s - 0.1f);
                return new[] { new Vector3(-w, s, z), new Vector3(-w * 0.98f, ch, z), new Vector3(-w * 0.62f, k + 0.55f, z), new Vector3(0, k, z), new Vector3(w * 0.62f, k + 0.55f, z), new Vector3(w * 0.98f, ch, z), new Vector3(w, s, z) };
            }
            Vector3[] prev = Ring(z0);
            for (float z = z0 + step; z <= z1 + 0.001f; z += step)
            {
                var cur = Ring(Mathf.Min(z, z1));
                for (int i = 0; i < prev.Length - 1; i++)
                {
                    var mid = (prev[i] + prev[i + 1] + cur[i] + cur[i + 1]) / 4;
                    var hint = new Vector3(mid.x, mid.y - 1.5f, 0); if (hint.sqrMagnitude < 0.01f) hint = Vector3.down;
                    hull.Quad(prev[i], prev[i + 1], cur[i + 1], cur[i], hint);
                }
                teak.Quad(prev[0], prev[6], cur[6], cur[0], Vector3.up);
                prev = cur;
            }
            // end caps (transom / step face / bow tip)
            foreach (var (z, dir) in new[] { (z0, -1f), (z1, 1f) })
            {
                var r = Ring(z); if (HalfW(z) < 0.05f) continue; var c = new Vector3(0, ((club ? ClubTop : Sheer(z)) + Keel(z)) / 2, z);
                for (int i = 0; i < r.Length; i++) hull.Tri(c, r[i], r[(i + 1) % r.Length], new Vector3(0, 0, dir));
            }
        }

        static Material Lit(Material src, Color c, float metal, float smooth)
        {
            var m = new Material(src) { name = "Yacht Lit" }; m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); return m;
        }
        static Material Unlit(Material src, Color c, Texture tex = null)
        {
            var m = new Material(src) { name = "Yacht Glow" }; m.SetTexture("_UnlitColorMap", tex ? tex : Texture2D.whiteTexture); m.SetColor("_UnlitColor", c); return m;
        }
        GameObject Emit(MB mb, Material mat, string n, bool collide)
        {
            if (mb.v.Count == 0) return null;
            var go = new GameObject(n); go.transform.SetParent(transform, false);
            var mesh = mb.Build(n); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            if (collide) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }
        Transform Box(string n, Vector3 at, Vector3 size, Material m, bool collide = false, Transform parent = null, PrimitiveType shape = PrimitiveType.Cube)
        {
            var g = GameObject.CreatePrimitive(shape); g.name = n; if (!collide) Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent ? parent : transform, false); g.transform.localPosition = at; g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m; return g.transform;
        }
        void Board(Texture2D tex, Material baseUnlit, Vector3 at, Vector3 outward, float h, string n)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = n; q.transform.SetParent(transform, false);
            q.transform.localPosition = at; q.transform.localRotation = Quaternion.LookRotation(-outward); q.transform.localScale = new Vector3(h * tex.width / tex.height, h, 1);
            var r = q.GetComponent<Renderer>(); r.sharedMaterial = Unlit(baseUnlit, Color.white * 1.3f, tex); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ---------- procedural textures ----------
        static readonly Color GoldC = new Color(1f, 0.74f, 0.26f), Ink = new Color(0.015f, 0.015f, 0.02f);
        static Texture2D Tex(int w, int h, System.Func<int, int, Color> f)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
            t.SetPixels(px); t.Apply(); return t;
        }
        static readonly string[] CrownArt = {
            "..........................",
            "..##.......####.......##..",
            "..##.......####.......##..",
            "...#........##........#...",
            "...##.......##.......##...",
            "...###.....####.....###...",
            "...####...######...####...",
            "...#####.########.#####...",
            "...####################...",
            "...####################...",
            "...####################...",
            "..........................",
            "...####################...",
            "...####################...",
            ".........................."
        };
        static Texture2D Crown(Color bg) => Tex(CrownArt[0].Length * 8, CrownArt.Length * 8, (x, y) => CrownArt[CrownArt.Length - 1 - y / 8][x / 8] == '#' ? GoldC : bg);
        static Texture2D HelipadTex() => Tex(256, 256, (x, y) =>
        {
            float u = (x - 127.5f) / 128f, v = (y - 127.5f) / 128f, r = Mathf.Sqrt(u * u + v * v);
            if (r > 0.98f) return Ink; if (r > 0.80f && r < 0.88f) return GoldC;
            bool h = (Mathf.Abs(u + 0.27f) < 0.07f || Mathf.Abs(u - 0.27f) < 0.07f) && Mathf.Abs(v) < 0.42f || Mathf.Abs(v) < 0.06f && Mathf.Abs(u) < 0.3f;
            return h ? GoldC : new Color(0.03f, 0.03f, 0.035f);
        });

        public void Build()
        {
            Instance = this;
            var wa = WorldAssets.Instance; if (wa == null || wa.metalDark == null || wa.portBlue == null) { Debug.LogWarning("[yacht] world assets missing"); return; }
            transform.position = Berth; transform.rotation = Quaternion.Euler(0, 180f, 0);   // bow points south down the channel, stern at the quay

            var mHull = Lit(wa.metalDark, new Color(0.012f, 0.012f, 0.016f), 0.55f, 0.93f);
            var mTeak = Lit(wa.metalDark, new Color(0.40f, 0.29f, 0.19f), 0f, 0.55f);
            var mWhite = Lit(wa.metalDark, new Color(0.92f, 0.9f, 0.86f), 0f, 0.35f);
            var mGlass = wa.towerGlass ? wa.towerGlass : Lit(wa.metalDark, new Color(0.03f, 0.045f, 0.065f), 1f, 0.93f);
            // Window bands: navy panes between thin gold mullions, about a third lit warm from inside (u runs along the deck, 2 m a pane).
            var rnd = new System.Random(77); var lit = new bool[24]; for (int i = 0; i < lit.Length; i++) lit[i] = rnd.NextDouble() < 0.3;
            var paneTex = Tex(lit.Length * 16, 4, (x, y) => x % 16 == 0 ? GoldC * 0.8f : lit[x / 16] ? new Color(0.95f, 0.66f, 0.32f) * 0.5f : new Color(0.04f, 0.07f, 0.13f));
            paneTex.wrapMode = TextureWrapMode.Repeat; paneTex.filterMode = FilterMode.Point;
            var mPanes = Unlit(wa.portBlue, Color.white, paneTex); mPanes.SetTextureScale("_UnlitColorMap", new Vector2(1f / (1.3f * lit.Length), 1f));
            var mGold = Unlit(wa.portBlue, GoldC * 2.2f);
            var mGoldSolid = Lit(wa.metalDark, GoldC, 1f, 0.8f);
            var mPool = Unlit(wa.portBlue, new Color(0.15f, 0.65f, 1f) * 1.6f);
            hull = new MB(); teak = new MB(); glass = new MB(); gold = new MB(); white = new MB(); pool = new MB();

            // Hull: low beach-club stern, then the main hull to the raked bow.
            HullSegment(Stern, ClubEnd, true); HullSegment(ClubEnd, Bow, false);
            // Gold lines: sheer, waterline, and two sweeps running from high aft to low forward (as on the blueprint).
            HullStrip(gold, ClubEnd + 0.01f, Bow - 1.5f, z => Sheer(z) - 0.1f, 0.08f);
            HullStrip(gold, Stern + 0.5f, ClubEnd, z => ClubTop - 0.1f, 0.08f);
            HullStrip(gold, Stern + 0.5f, Bow - 6f, z => 0.75f, 0.06f);
            HullStrip(gold, -34f, 30f, z => Mathf.Lerp(5.6f, 2.2f, (z + 34f) / 64f), 0.1f);
            HullStrip(gold, -20f, 22f, z => Mathf.Lerp(5.0f, 2.9f, (z + 20f) / 42f), 0.05f);
            HullStrip(glass, -30f, 14f, z => 5.4f, 0.25f, 0.03f);   // lower-deck hull windows

            // Superstructure: five decks stepping back toward the bow.
            Level(6.8f, -24f, 22f, 31f, 6.5f, 9.8f);
            Level(6.1f, -27f, 14f, 22f, 10.1f, 13.2f);
            Level(5.4f, -19f, 6f, 13f, 13.5f, 16.0f);
            Level(4.2f, -14f, -3f, 0f, 16.3f, 19.1f);
            Level(3.0f, -11f, -7f, -5f, 19.4f, 21.6f, false);
            // Helipad on the forward part of the third deck's roof.
            Emit(hull, mHull, "Hull & Superstructure", true); Emit(teak, mTeak, "Teak Decks", true); Emit(glass, mPanes, "Windows", false); Emit(gold, mGold, "Gold Lights", false);

            var pad = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(pad.GetComponent<Collider>()); pad.name = "Helipad"; pad.transform.SetParent(transform, false);
            pad.transform.localPosition = new Vector3(0, 16.33f, 7.5f); pad.transform.localRotation = Quaternion.Euler(90, 0, 0); pad.transform.localScale = new Vector3(10f, 10f, 1);
            pad.GetComponent<Renderer>().sharedMaterial = Unlit(wa.portBlue, Color.white * 1.2f, HelipadTex());
            BuildHeli(mHull, mGoldSolid, mGlass, new Vector3(0, 16.34f, 7.5f));

            // Mast with radar domes and a crown flag up top.
            Box("Mast", new Vector3(0, 23.6f, -9f), new Vector3(0.35f, 4f, 0.35f), mGoldSolid);
            Box("Radar Arch", new Vector3(0, 22.0f, -9f), new Vector3(6.4f, 0.35f, 1.2f), mHull);
            foreach (var x in new[] { -2.6f, -1.0f, 1.0f, 2.6f }) Box("Radar Dome", new Vector3(x, 22.9f, -9f), Vector3.one * (Mathf.Abs(x) > 2 ? 1.4f : 1.8f), mHull, false, null, PrimitiveType.Sphere);
            Box("Radar Bar", new Vector3(0, 25.4f, -9f), new Vector3(3.2f, 0.12f, 0.3f), mGoldSolid);

            // Aft main deck: pool with a gold rim and loungers; stairs down to the beach-club deck.
            var poolC = new Vector3(-1.6f, 6.56f, -30.5f);
            Box("Pool", poolC, new Vector3(6.4f, 0.04f, 7.4f), mPool);
            Box("Pool Rim", poolC + new Vector3(0, -0.01f, 0), new Vector3(7.0f, 0.06f, 8.0f), mGold);
            foreach (var z in new[] { -27.8f, -30.5f, -33.2f }) Box("Lounger", new Vector3(4.3f, 6.75f, z), new Vector3(1.0f, 0.4f, 2.1f), mWhite);
            Box("Aft Sofa", new Vector3(0, 7.0f, -25.3f), new Vector3(9f, 0.9f, 1.2f), mWhite);
            // stairs from the beach club (2.2) to the main deck (6.5), starboard side; a hidden ramp carries the player.
            const int steps = 14; for (int i = 0; i < steps; i++) { float t = (i + 0.5f) / steps; Box("Step", new Vector3(4.6f, Mathf.Lerp(ClubTop, 6.5f, t) - 0.15f, Mathf.Lerp(ClubEnd - 6.5f, ClubEnd, t)), new Vector3(2.6f, 0.3f, 0.5f), mTeak); }
            Ramp(new Vector3(4.6f, ClubTop, ClubEnd - 6.6f), new Vector3(4.6f, 6.5f, ClubEnd + 0.1f), 2.6f);
            var rail = Box("Stair Rail", Vector3.zero, Vector3.one, mGold); rail.localPosition = new Vector3(3.25f, (ClubTop + 6.5f) / 2 + 1f, ClubEnd - 3.25f); rail.localRotation = Quaternion.LookRotation(new Vector3(0, 6.5f - ClubTop, 6.5f)); rail.localScale = new Vector3(0.08f, 0.08f, 7.8f);

            // Beach-club entrance in the step face: glass doors under a gold-lit lintel (it was a blank black wall).
            Box("Club Doors", new Vector3(-1.2f, (ClubTop + 5.7f) / 2, ClubEnd - 0.05f), new Vector3(7.5f, 5.7f - ClubTop, 0.06f), mGlass);
            Box("Club Lintel", new Vector3(0, 6.15f, ClubEnd - 0.07f), new Vector3(Beam - 1.2f, 0.12f, 0.06f), mGold);
            Box("Club Sill", new Vector3(0, ClubTop + 0.08f, ClubEnd - 0.07f), new Vector3(Beam - 1.2f, 0.06f, 0.06f), mGold);
            // Beach club: sofas and the transom name.
            Box("Club Sofa", new Vector3(-4.6f, ClubTop + 0.35f, -42f), new Vector3(1.2f, 0.7f, 4.5f), mWhite);
            Board(PixelFont.Texture(Name.ToUpperInvariant(), GoldC, Ink, 6, 2, true), wa.portBlue, new Vector3(0, 1.25f, Stern - 0.06f), Vector3.back, 0.85f, "Transom Name");
            Board(Crown(Ink), wa.portBlue, new Vector3(-1.2f, 4.6f, ClubEnd - 0.1f), Vector3.back, 1.4f, "Club Crown");

            // Sides: crown + "Scallywags" mid-hull, the yacht's name small near the bow.
            var script = PixelFont.Texture("Scallywags", GoldC, Ink, 6, 2, true);
            foreach (var s in new[] { -1f, 1f })
            {
                float x = s * (HalfW(0) + 0.06f);
                Board(script, wa.portBlue, new Vector3(x, 3.6f, -2f), new Vector3(s, 0, 0), 3.2f, "Scallywags");
                float tw = 3.2f * script.width / script.height / 2 + 1.9f; // crown sits ahead of the word as you read it
                var ahead = Quaternion.LookRotation(-new Vector3(s, 0, 0)) * Vector3.right; // the quad's +x in local space
                Board(Crown(Ink), wa.portBlue, new Vector3(x, 3.6f, -2f) - ahead * tw, new Vector3(s, 0, 0), 2.8f, "Crown");
                Board(PixelFont.Texture(Name, GoldC, Ink, 6, 2, true), wa.portBlue, new Vector3(s * (HalfW(18f) + 0.06f), 5.2f, 18f), new Vector3(s, 0, 0), 0.7f, "Bow Name");
            }

            // Crown flags: stern staff and mast top (two back-to-back quads so both sides read).
            Flag(wa.portBlue, new Vector3(-5.6f, ClubTop, Stern + 1.2f), 5.5f, mGoldSolid);   // corner, clear of the gangway
            Flag(wa.portBlue, new Vector3(0, 25.6f, -9f), 2.2f, mGoldSolid);

            // Gangway: quay (land starts at world z ≈ 555) up to the beach-club deck.
            var quay = transform.InverseTransformPoint(new Vector3(Berth.x, 0.25f, 559.5f)); var top = new Vector3(0, ClubTop, Stern);
            var gangStart = new Vector3(0, 0.25f, quay.z + 0f); var pier = new Vector3(0, 0.25f, Stern - 8.5f);
            Box("Pier", new Vector3(0, 0.12f, (gangStart.z + pier.z) / 2), new Vector3(3.2f, 0.3f, Mathf.Abs(gangStart.z - pier.z) + 0.2f), mTeak, true);
            var ramp = Ramp(pier + Vector3.up * 0.05f, top, 2.0f); ramp.GetComponent<Renderer>().enabled = true; ramp.GetComponent<Renderer>().sharedMaterial = mTeak;
            foreach (var s in new[] { -1f, 1f }) { var r = Box("Gangway Rail", Vector3.zero, Vector3.one, mGold, false); r.position = (transform.TransformPoint(pier + new Vector3(s, 1.3f, 0)) + transform.TransformPoint(top + new Vector3(s, 1.05f, 0))) / 2; r.rotation = ramp.rotation; r.localScale = new Vector3(0.06f, 0.06f, ramp.localScale.z); }

            // Gold underwater/hull glow and deck lights so it reads at night like the render.
            foreach (var (p, range, inten) in new[] { (new Vector3(0, 9f, -32f), 12f, 300f), (new Vector3(0, 3.6f, -42f), 8f, 260f) })   // deck lights only: no hull glow on the water at night
            {
                var lg = new GameObject("Yacht Light"); lg.transform.SetParent(transform, false); lg.transform.localPosition = p;
                var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.72f, 0.35f); l.range = range; l.lightUnit = UnityEngine.Rendering.LightUnit.Lumen; l.intensity = inten; l.shadows = LightShadows.None; lg.AddComponent<HDAdditionalLightData>();
            }
            Debug.Log($"[yacht] {Name} built at {transform.position} ({Length} m mega yacht)");
        }

        Transform Ramp(Vector3 a, Vector3 b, float width)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "Ramp"; g.transform.SetParent(transform, false);
            var d = b - a; g.transform.localPosition = (a + b) / 2 - Vector3.up * 0.1f; g.transform.localRotation = Quaternion.LookRotation(d); g.transform.localScale = new Vector3(width, 0.2f, d.magnitude);
            g.GetComponent<Renderer>().enabled = false; return g.transform;
        }
        void Flag(Material baseUnlit, Vector3 foot, float pole, Material poleMat)
        {
            Box("Flag Staff", foot + Vector3.up * pole / 2, new Vector3(0.12f, pole, 0.12f), poleMat);
            var tex = Crown(Ink); float h = pole > 3 ? 1.6f : 1.0f, w = h * 1.5f;
            foreach (var dir in new[] { Vector3.left, Vector3.right })
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = "Crown Flag"; q.transform.SetParent(transform, false);
                q.transform.localPosition = foot + new Vector3(0, pole - h / 2, -w / 2 - 0.06f); q.transform.localRotation = Quaternion.LookRotation(-dir); q.transform.localScale = new Vector3(w, h, 1);
                q.GetComponent<Renderer>().sharedMaterial = Unlit(baseUnlit, Color.white, tex);
            }
        }
        void BuildHeli(Material body, Material gold, Material glassM, Vector3 at)
        {
            var h = new GameObject("Helicopter").transform; h.SetParent(transform, false); h.localPosition = at; h.localRotation = Quaternion.Euler(0, 180f, 0);   // nose toward the bridge, tail over the bow
            Box("Cabin", new Vector3(0, 1.45f, 0), new Vector3(2.0f, 1.9f, 4.6f), body, false, h, PrimitiveType.Sphere);
            Box("Canopy", new Vector3(0, 1.65f, 1.35f), new Vector3(1.7f, 1.3f, 2.0f), glassM, false, h, PrimitiveType.Sphere);
            Box("Stripe", new Vector3(0, 1.3f, -0.2f), new Vector3(2.02f, 0.12f, 3.6f), gold, false, h);
            Box("Tail Boom", new Vector3(0, 1.75f, -4.2f), new Vector3(0.35f, 0.35f, 5.2f), body, false, h);
            Box("Tail Fin", new Vector3(0, 2.4f, -6.6f), new Vector3(0.12f, 1.4f, 0.8f), body, false, h);
            Box("Tail Rotor", new Vector3(0.22f, 2.5f, -6.6f), new Vector3(0.05f, 1.5f, 0.15f), gold, false, h);
            Box("Mast", new Vector3(0, 2.55f, 0), new Vector3(0.25f, 0.4f, 0.25f), gold, false, h);
            var rotor = new GameObject("Rotor").transform; rotor.SetParent(h, false); rotor.localPosition = new Vector3(0, 2.78f, 0); rotor.localRotation = Quaternion.Euler(0, 30f, 0);
            Box("Blade", Vector3.zero, new Vector3(10.5f, 0.06f, 0.3f), body, false, rotor); Box("Blade", Vector3.zero, new Vector3(0.3f, 0.06f, 10.5f), body, false, rotor);
            foreach (var x in new[] { -0.85f, 0.85f }) { Box("Skid", new Vector3(x, 0.12f, 0), new Vector3(0.1f, 0.1f, 4.0f), gold, false, h); Box("Strut", new Vector3(x * 0.8f, 0.45f, 0.8f), new Vector3(0.08f, 0.7f, 0.08f), gold, false, h); Box("Strut", new Vector3(x * 0.8f, 0.45f, -0.8f), new Vector3(0.08f, 0.7f, 0.08f), gold, false, h); }
        }

        // Hide tower.glb's small yacht: its own hull/glass objects, plus the yacht's share of the merged deck/rail/steel meshes
        // (everything east of the quay edge and below the Skydeck).
        // ---------- at sea ----------
        // Proph fishes from a moving boat: she slips the berth, runs out east past the island into Biscayne Bay, trolls a
        // slow loop while he fishes, comes to a stop over the cartel drop, then runs home. Everyone standing on her rides
        // along (the player, Joshua, anyone a mission put aboard). The gangway and pier stay at the quay.
        // Route probed from the city's water polygons with at least ~40 m of open water either side.
        static readonly Vector2[] OutRoute = { new Vector2(3208, 470), new Vector2(3250, 455), new Vector2(3330, 500), new Vector2(3450, 525), new Vector2(3620, 525), new Vector2(3715, 455), new Vector2(3800, 360), new Vector2(3820, 150), new Vector2(3815, -100), new Vector2(3762, -250) };
        static readonly Vector2[] Loop = { new Vector2(3762, -376), new Vector2(3853, -483), new Vector2(3989, -555), new Vector2(4150, -580), new Vector2(4311, -555), new Vector2(4447, -483), new Vector2(4538, -376), new Vector2(4570, -250), new Vector2(4538, -124), new Vector2(4447, -17), new Vector2(4311, 55), new Vector2(4150, 80), new Vector2(3989, 55), new Vector2(3853, -17), new Vector2(3762, -124), new Vector2(3730, -250) };
        public enum Sea { Berthed, Waiting, Outbound, Trolling, Holding, Returning }
        public Sea State { get; private set; } = Sea.Berthed;
        public bool Stationary => speed < .25f && (State == Sea.Holding || State == Sea.Berthed);
        readonly List<Vector3> route = new List<Vector3>(); int wp; float speed, heading; bool wantHold; Transform gangway;
        const float Cruise = 7f, Troll = 2.2f, Turn = 5f;   // m/s, m/s, deg/s

        // Joshua at the wheel: an open helm on the flybridge roof, ahead of the upper saloon. Whoever is Pilot stands there
        // (riding with the boat) for as long as she is under way.
        public Story.MissionNPC Pilot { get => pilot; set { pilot = value; placed = false; } }
        Story.MissionNPC pilot; bool placed; Transform helm;
        public Vector3 HelmSpot => Local(0, 9.85f, 17.2f);
        void Helm()
        {
            if (helm) return; var root = new GameObject("Helm").transform; root.SetParent(transform, false); root.localPosition = new Vector3(0, 9.8f, 18.4f); helm = root;
            var dark = Lit(WorldAssets.Instance.metalDark, new Color(.03f, .03f, .035f), .3f, .7f); var gold = Lit(WorldAssets.Instance.metalDark, new Color(.85f, .65f, .25f), 1f, .85f);
            Box("Helm Console", new Vector3(0, .55f, 0), new Vector3(1.6f, 1.1f, .6f), dark, true, root);
            Box("Helm Screen", new Vector3(-.4f, 1.12f, -.22f), new Vector3(.55f, .3f, .03f), Lit(WorldAssets.Instance.metalDark, new Color(.05f, .2f, .35f), 0, .95f), false, root).localRotation = Quaternion.Euler(-25, 0, 0);
            var wheel = Box("Helm Wheel", new Vector3(.25f, 1.15f, -.36f), new Vector3(.5f, .5f, .04f), gold, false, root, PrimitiveType.Cylinder); wheel.localRotation = Quaternion.Euler(-65, 0, 0); wheel.localScale = new Vector3(.5f, .02f, .5f);
            Box("Helm Seat", new Vector3(.25f, .45f, -1.0f), new Vector3(.6f, .9f, .55f), Lit(WorldAssets.Instance.metalDark, new Color(.9f, .88f, .82f), 0, .4f), true, root);
        }
        void KeepPilot()
        {
            if (!pilot) return;
            if (State == Sea.Berthed || State == Sea.Waiting) { placed = false; return; }
            if (!placed)
            {
                Helm(); var cc = pilot.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
                pilot.transform.SetPositionAndRotation(HelmSpot, Quaternion.Euler(0, transform.eulerAngles.y, 0)); pilot.stationary = true; pilot.Rehome();
                if (cc) cc.enabled = true; placed = true;
                var an = pilot.GetComponentInChildren<Animator>(); if (an) an.SetBool("Talk", false);
            }
            else pilot.transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);   // eyes on the water ahead
        }

        public bool OnBoard(Vector3 p) { var l = transform.InverseTransformPoint(p); return Mathf.Abs(l.x) < 9f && l.z > Stern - 3 && l.z < Bow + 2 && l.y > -1.5f && l.y < 24f; }

        // Missions: a fishing objective puts to sea (trolling), a drop retrieval holds station; anything else heads home.
        public void Sail(bool holdForDrop)
        {
            wantHold = holdForDrop;
            if (State == Sea.Berthed) State = Sea.Waiting;                       // casts off once the angler is aboard
            else if (State == Sea.Returning) { BuildRoute(false); State = Sea.Outbound; }
            if (holdForDrop && State == Sea.Trolling) State = Sea.Holding;   // over the drop: bring her to a stop (outbound, she stops when she gets there)
        }
        public void ReturnToBerth() { if (State == Sea.Berthed || State == Sea.Returning) return; if (State == Sea.Waiting) { State = Sea.Berthed; return; } BuildRoute(true); State = Sea.Returning; }

        void BuildRoute(bool home)
        {
            route.Clear(); wp = 0;
            if (!home) { foreach (var v in OutRoute) route.Add(new Vector3(v.x, 0, v.y)); return; }
            // nearest loop point, back up the channel route, into the berth
            int near = 0; float best = float.MaxValue; for (int i = 0; i < Loop.Length; i++) { float d = (new Vector3(Loop[i].x, 0, Loop[i].y) - transform.position).sqrMagnitude; if (d < best) { best = d; near = i; } }
            bool atSea = (new Vector3(OutRoute[OutRoute.Length - 1].x, 0, OutRoute[OutRoute.Length - 1].y) - transform.position).magnitude > 60 && transform.position.z < 300;
            if (atSea) route.Add(new Vector3(Loop[near].x, 0, Loop[near].y));
            // walk the outbound route backwards, starting from the leg closest to us
            int start = OutRoute.Length - 1; best = float.MaxValue; for (int i = 0; i < OutRoute.Length; i++) { float d = (new Vector3(OutRoute[i].x, 0, OutRoute[i].y) - transform.position).sqrMagnitude; if (d < best) { best = d; start = i; } }
            for (int i = start; i >= 0; i--) route.Add(new Vector3(OutRoute[i].x, 0, OutRoute[i].y));
            route.Add(new Vector3(Berth.x, 0, Berth.z));
        }

        void Update()
        {
            if (gangway == null) DetachGangway();
            KeepPilot();
            var gb = GameBootstrap.Instance; var player = gb && gb.Player ? gb.Player : null;
            if (State == Sea.Berthed) return;
            if (State == Sea.Waiting) { if (player && OnBoard(player.transform.position)) { BuildRoute(false); State = Sea.Outbound; heading = transform.eulerAngles.y; GameState.ShowBanner("Slice of Life · casting off", 2.5f); } return; }

            // where to steer
            float want = Cruise; Vector3 goal;
            if (State == Sea.Trolling || State == Sea.Holding)
            {
                if (route.Count == 0 || wp >= route.Count) { route.Clear(); foreach (var v in Loop) route.Add(new Vector3(v.x, 0, v.y)); wp = 0; }
                want = State == Sea.Holding ? 0 : Troll;
            }
            if (wp >= route.Count) { if (State == Sea.Outbound) { State = wantHold ? Sea.Holding : Sea.Trolling; route.Clear(); } else if (State == Sea.Returning) Dock(); return; }
            goal = route[wp]; var to = goal - transform.position; to.y = 0;
            bool last = State == Sea.Returning && wp == route.Count - 1;
            if (last) want = Mathf.Min(want, Mathf.Max(.6f, to.magnitude * .12f));
            if (State == Sea.Outbound && wp < 2) want = Mathf.Min(want, 3f);   // easy out of the berth
            if (State == Sea.Outbound && !wantHold && Activities.Fishing.TestState != "Idle") want = Mathf.Min(want, 3.5f);   // line out: slow to a troll
            if (to.magnitude < (last ? 3f : 30f)) { wp++; if (State == Sea.Trolling && wp >= route.Count) wp = 0; }
            if (State == Sea.Holding && wantHold == false) State = Sea.Trolling;

            speed = Mathf.MoveTowards(speed, want, Time.deltaTime * (want < speed ? 1.2f : .6f));
            float aim = to.sqrMagnitude > .01f ? Quaternion.LookRotation(to).eulerAngles.y : heading;
            if (last && to.magnitude < 12f) aim = 180f;                    // swing onto the berth heading
            heading = Mathf.MoveTowardsAngle(heading, aim, Turn * Mathf.Clamp(speed / 2f, .25f, 1f) * Time.deltaTime);
            float roll = Mathf.Sin(Time.time * .55f) * .6f, pitchA = Mathf.Sin(Time.time * .37f + 1) * .35f;
            Move(transform.position + Quaternion.Euler(0, heading, 0) * Vector3.forward * speed * Time.deltaTime, Quaternion.Euler(pitchA, heading, roll), player);
        }

        void Dock() { Move(Berth, Quaternion.Euler(0, 180, 0), GameBootstrap.Instance ? GameBootstrap.Instance.Player : null); speed = 0; State = Sea.Berthed; route.Clear(); GameState.ShowBanner("Slice of Life · alongside", 2.5f); }

        // Move the boat and carry everyone aboard with her.
        void Move(Vector3 pos, Quaternion rot, ScallywagNights.Player.PlayerController player)
        {
            var riders = new List<(Transform t, Vector3 local, float yaw, CharacterController cc)>();
            if (player && OnBoard(player.transform.position)) riders.Add((player.transform, transform.InverseTransformPoint(player.transform.position), 0, player.GetComponent<CharacterController>()));
            foreach (var n in Story.MissionNPC.All) if (n && OnBoard(n.transform.position)) riders.Add((n.transform, transform.InverseTransformPoint(n.transform.position), 0, n.GetComponent<CharacterController>()));
            float oldYaw = transform.eulerAngles.y;
            transform.SetPositionAndRotation(pos, rot);
            float dy = Mathf.DeltaAngle(oldYaw, transform.eulerAngles.y);
            foreach (var r in riders)
            {
                bool was = r.cc && r.cc.enabled; if (r.cc) r.cc.enabled = false;
                r.t.position = transform.TransformPoint(r.local); r.t.rotation = Quaternion.Euler(0, r.t.eulerAngles.y + dy, 0) ;
                if (r.cc) r.cc.enabled = was;
                if (player && r.t == player.transform) player.Yaw += dy;
            }
        }

        // The pier, gangway ramp and its rails belong to the quay, not the boat.
        void DetachGangway()
        {
            gangway = new GameObject("Slice of Life Gangway").transform;
            foreach (Transform c in new List<Transform>(GetComponentsInChildren<Transform>(true)))
                if (c && c.parent == transform && (c.name == "Pier" || c.name == "Ramp" || c.name == "Gangway Rail")) c.SetParent(gangway, true);
        }

        public static void HideGlbYacht(Transform tower)
        {
            int cut = 0;
            foreach (var mf in tower.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.name.StartsWith("TW_HULL") || mf.name.StartsWith("TW_YGLASS")) { mf.gameObject.SetActive(false); cut++; continue; }
                var mesh = mf.sharedMesh; if (mesh == null || !mesh.isReadable) continue;
                var rb = mf.GetComponent<Renderer>().bounds; if (rb.max.x < 3184f) continue;
                var v = mesh.vertices; var tr = mf.transform; bool changed = false; var m2 = Object.Instantiate(mesh);
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var t = mesh.GetTriangles(s); var keep = new List<int>(t.Length);
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        var c = tr.TransformPoint((v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3);
                        if (c.x > 3184.5f && c.y < 30f) { changed = true; continue; }
                        keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]);
                    }
                    m2.SetTriangles(keep, s);
                }
                if (!changed) { Object.Destroy(m2); continue; }
                m2.RecalculateBounds(); mf.sharedMesh = m2; var mc = mf.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = m2; cut++;
            }
            Debug.Log($"[yacht] old tower.glb yacht hidden ({cut} meshes trimmed)");
        }
    }
}
