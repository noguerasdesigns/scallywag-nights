// Building kit for the Scallywag Towers estate: bevelled solids (no raw cubes), fluted columns, lathe-turned shapes,
// and procedural PBR surfaces generated once at startup:
//   black polished stone (Nero Marquina veining), ivory marble (Calacatta), book-matched walnut panelling with gilt
//   reveals, an Art Deco floor (black/ivory fans and diamonds with brass inlay), brushed bronze and gold, smoked glass,
//   the curtain wall (smoked glazing, bronze mullions, stone spandrels, warm/cool lit offices), the Scallywag crest
//   (an original insignia: crowned diamond with a chevron S), tufted leather, velvet, rugs and paintings.
// All textures are sized in metres so surfaces tile at real scale (box-projected UVs, 1 UV unit = 1 m).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal static class ArchKit
    {
        static readonly Dictionary<string, Material> mats = new();
        static readonly Dictionary<string, Mesh> meshes = new();
        static Shader lit, unlit;

        // ---------- materials ----------
        static Material Lit(string name, Color c, float smooth, float metal, Texture2D map = null, float metres = 1, Texture2D mask = null, Texture2D normal = null, float normalScale = 1)
        {
            if (mats.TryGetValue(name, out var m) && m) return m;
            lit ??= Shader.Find("HDRP/Lit");
            m = new Material(lit) { name = "Estate · " + name };
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (map) { m.SetTexture("_BaseColorMap", map); m.SetTextureScale("_BaseColorMap", Vector2.one / metres); }
            if (mask) { m.SetTexture("_MaskMap", mask); m.EnableKeyword("_MASKMAP"); m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMax", 1); m.SetFloat("_SmoothnessRemapMin", 0); }
            if (normal) { m.SetTexture("_NormalMap", normal); m.SetFloat("_NormalScale", normalScale); m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_NORMALMAP_TANGENT_SPACE"); }
            try { HDMaterial.ValidateMaterial(m); } catch { }
            return mats[name] = m;
        }
        internal static Material Glow(string name, Color hdr)
        {
            if (mats.TryGetValue("glow " + name, out var m) && m) return m;
            var wa = WorldAssets.Instance; unlit ??= Shader.Find("HDRP/Unlit");
            m = wa && wa.neonCyan ? new Material(wa.neonCyan) : new Material(unlit); m.name = "Estate glow · " + name; m.SetColor("_UnlitColor", hdr);
            return mats["glow " + name] = m;
        }

        internal static Material BlackStone => Lit("Nero Marquina", Color.white, .9f, 0, Marble(true), 2.4f, null, StoneNormal(), .25f);
        internal static Material Ivory => Lit("Calacatta", Color.white, .82f, 0, Marble(false), 2.4f, null, StoneNormal(), .2f);
        internal static Material Bronze => Lit("Brushed bronze", new Color(.42f, .29f, .17f), .62f, 1, Brushed(), 1.2f);
        internal static Material DarkBronze => Lit("Dark bronze", new Color(.16f, .11f, .07f), .55f, 1, Brushed(), 1.2f);
        internal static Material Gold => Lit("Brushed gold", new Color(.86f, .68f, .38f), .72f, 1, Brushed(), .8f);
        internal static Material SmokedGlass
        {
            get
            {
                if (mats.TryGetValue("Smoked glass", out var g) && g) return g;
                g = Lit("Smoked glass", new Color(.05f, .045f, .04f, .42f), .97f, 0);
                g.SetFloat("_SurfaceType", 1); g.SetFloat("_BlendMode", 0); g.SetFloat("_EnableBlendModePreserveSpecularLighting", 1); g.SetFloat("_DoubleSidedEnable", 1);
                try { HDMaterial.ValidateMaterial(g); } catch { }
                return g;
            }
        }
        internal static Material Mirror => Lit("Mirror", new Color(.75f, .75f, .76f), .98f, 1);
        internal static Material Walnut => Lit("Walnut panelling", Color.white, .55f, 0, WalnutTex(), 2.4f, WalnutMask());
        internal static Material WalnutPlain => Lit("Walnut", Color.white, .5f, 0, WalnutGrain(), 1.2f);
        internal static Material DecoFloor => Lit("Deco marble floor", Color.white, .9f, 0, FloorTex(), 4f, FloorMask());
        internal static Material Leather => Lit("Oxblood leather", Color.white, .42f, 0, LeatherTex(new Color(.2f, .045f, .035f)), .5f, null, LeatherNormal(), .7f);
        internal static Material BlackLeather => Lit("Black leather", Color.white, .5f, 0, LeatherTex(new Color(.025f, .022f, .022f)), .5f, null, LeatherNormal(), .7f);
        internal static Material Velvet => Lit("Emerald velvet", new Color(.03f, .16f, .1f), .18f, 0);
        internal static Material NavyVelvet => Lit("Navy velvet", new Color(.04f, .05f, .14f), .18f, 0);
        internal static Material Plaster => Lit("Warm plaster", new Color(.62f, .56f, .47f), .25f, 0);
        internal static Material Curtain
        {
            get
            {
                if (mats.TryGetValue("Curtain wall", out var c) && c) return c;
                c = Lit("Curtain wall", Color.white, 1, 1, FacadeBase(), 24, FacadeMask(), null, 1, FacadeEmissive());
                c.SetTextureScale("_BaseColorMap", new Vector2(1 / FacadeW, 1 / FacadeH)); c.SetTextureScale("_EmissiveColorMap", new Vector2(1 / FacadeW, 1 / FacadeH));
                return c;
            }
        }
        internal static Material Water => WorldAssets.Instance && WorldAssets.Instance.storeGlass ? WorldAssets.Instance.storeGlass : SmokedGlass;
        internal static Material Hedge => Lit("Boxwood", new Color(.06f, .14f, .05f), .2f, 0, Foliage(), 1);
        internal static Material Soil => Lit("Planting", new Color(.07f, .05f, .04f), .1f, 0);
        internal static Material Rug => Lit("Deco rug", Color.white, .1f, 0, RugTex(), 1);
        internal static Material Crest => Lit("Scallywag crest", Color.white, .8f, 1, CrestTex(), 1, CrestMask());
        internal static Material Champagne => Glow("champagne", new Color(1f, .78f, .5f) * 3.2f);
        internal static Material Crystal => Glow("crystal", new Color(1f, .9f, .75f) * 7f);
        internal static Material Ember => Glow("ember", new Color(1f, .45f, .12f) * 4f);
        internal static Material Holo => Glow("holo", new Color(.35f, .85f, 1f) * 1.4f);

        static Material Lit(string name, Color c, float smooth, float metal, Texture2D map, float metres, Texture2D mask, Texture2D normal, float normalScale, Texture2D emissive)
        {
            if (mats.TryGetValue(name, out var m) && m) return m;
            m = Lit(name, c, smooth, metal, map, metres, mask, normal, normalScale); mats.Remove(name);
            if (emissive)
            {
                m.SetTexture("_EmissiveColorMap", emissive); m.SetTextureScale("_EmissiveColorMap", Vector2.one / metres);
                HDMaterial.SetUseEmissiveIntensity(m, true); HDMaterial.SetEmissiveColor(m, Color.white); HDMaterial.SetEmissiveIntensity(m, 4f, EmissiveIntensityUnit.Nits);
                m.EnableKeyword("_EMISSIVE_COLOR_MAP");
                try { HDMaterial.ValidateMaterial(m); } catch { }
            }
            return mats[name] = m;
        }
        internal static Material Painting(int seed) => Lit("Painting " + seed, Color.white, .35f, 0, PaintingTex(seed), 1);

        // ---------- textures ----------
        static readonly Dictionary<string, Texture2D> tex = new();
        static Texture2D Make(string key, int w, int h, System.Func<float, float, Color> f, bool linear = false, bool mips = true)
        {
            if (tex.TryGetValue(key, out var t) && t) return t;
            t = new Texture2D(w, h, TextureFormat.RGBA32, mips, linear) { name = key, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x / (float)w, y / (float)h);
            t.SetPixels(px); t.Apply(true, false); return tex[key] = t;
        }
        // tileable fractal noise
        static float Noise(float x, float y, float period, int oct = 5)
        {
            float s = 0, a = .5f, f = 1;
            for (int i = 0; i < oct; i++)
            {
                float px = x * period * f, py = y * period * f, p = period * f;
                // tile by blending four shifted samples
                float n = Mathf.PerlinNoise(px + 17.3f * i, py + 9.1f * i) * (1 - x) * (1 - y) + Mathf.PerlinNoise(px - p + 17.3f * i, py + 9.1f * i) * x * (1 - y)
                        + Mathf.PerlinNoise(px + 17.3f * i, py - p + 9.1f * i) * (1 - x) * y + Mathf.PerlinNoise(px - p + 17.3f * i, py - p + 9.1f * i) * x * y;
                s += n * a; a *= .5f; f *= 2;
            }
            return s;
        }
        static Texture2D Marble(bool black) => Make(black ? "marble black" : "marble ivory", 512, 512, (u, v) =>
        {
            float n = Noise(u, v, 3), n2 = Noise(u + .37f, v + .11f, 9, 4);
            float vein = Mathf.Pow(1 - Mathf.Abs(Mathf.Sin((u * 2.2f + v * 1.3f + n * 2.4f) * Mathf.PI * 2)), 22);
            float fine = Mathf.Pow(1 - Mathf.Abs(Mathf.Sin((u * 5 - v * 3.1f + n2 * 3) * Mathf.PI * 2)), 40) * .5f;
            float k = Mathf.Clamp01(vein + fine);
            return black ? Color.Lerp(new Color(.018f, .017f, .019f) * (.8f + n * .5f), new Color(.82f, .8f, .76f), k * .85f)
                         : Color.Lerp(new Color(.9f, .87f, .82f) * (.94f + n2 * .08f), new Color(.42f, .4f, .38f), k * .7f);
        });
        static Texture2D StoneNormal() => Make("stone normal", 256, 256, (u, v) => { float n = Noise(u, v, 8, 3); return new Color(.5f + (n - .5f) * .1f, .5f + (Noise(v, u, 8, 3) - .5f) * .1f, 1, 1); }, true);
        static Texture2D Brushed() => Make("brushed", 256, 256, (u, v) => { float n = Noise(u * .02f, v, 64, 3); float g = .88f + n * .12f; return new Color(g, g, g); });
        static Texture2D WalnutGrain() => Make("walnut grain", 512, 512, (u, v) =>
        {
            float n = Noise(u, v * .25f, 4); float ring = Mathf.Abs(Mathf.Sin((u * 26 + n * 7) * Mathf.PI));
            var c = Color.Lerp(new Color(.3f, .17f, .09f), new Color(.48f, .29f, .15f), Mathf.Pow(ring, .6f)); return c * (.85f + Noise(u, v, 30, 2) * .25f);
        });
        // 2.4 m panel module: book-matched boards, a 12 mm gilt reveal round each panel, a dado rail at 0.9 m
        static Texture2D WalnutTex() => Make("walnut panels", 1024, 1024, (u, v) =>
        {
            float px = u * 2.4f, py = v * 2.4f; float bx = Mathf.Repeat(px, 1.2f), by = Mathf.Repeat(py, 2.4f);
            bool reveal = bx < .012f || bx > 1.188f || by < .012f || Mathf.Abs(py - .9f) < .02f;
            if (reveal) return new Color(.8f, .63f, .35f);
            float mirror = Mathf.Repeat(px, 2.4f) > 1.2f ? 1.2f - bx : bx;
            float n = Noise(mirror / 1.2f, py / 2.4f, 3); float ring = Mathf.Abs(Mathf.Sin((mirror * 18 + n * 6) * Mathf.PI));
            float inset = bx > .09f && bx < 1.11f && by > .1f && by < 2.3f && Mathf.Abs(py - .9f) > .12f ? 1 : .82f;
            return Color.Lerp(new Color(.3f, .17f, .09f), new Color(.5f, .3f, .16f), Mathf.Pow(ring, .6f)) * inset;
        });
        static Texture2D WalnutMask() => Make("walnut panels mask", 512, 512, (u, v) =>
        {
            float px = u * 2.4f, py = v * 2.4f; float bx = Mathf.Repeat(px, 1.2f), by = Mathf.Repeat(py, 2.4f);
            bool reveal = bx < .012f || bx > 1.188f || by < .012f || Mathf.Abs(py - .9f) < .02f;
            return reveal ? new Color(1, 1, 0, .75f) : new Color(0, 1, 0, .55f);
        }, true);
        // 4 m floor module: an ivory field, black diamond in a black frame, quarter fans in the corners, brass inlay
        static Texture2D FloorTex() => Make("deco floor", 1024, 1024, (u, v) => FloorAt(u, v, false));
        static Texture2D FloorMask() => Make("deco floor mask", 512, 512, (u, v) => FloorAt(u, v, true), true);
        static Color FloorAt(float u, float v, bool mask)
        {
            float x = u * 2 - 1, y = v * 2 - 1; float d = Mathf.Abs(x) + Mathf.Abs(y);
            bool brass = Mathf.Abs(d - .72f) < .012f || Mathf.Abs(Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) - .96f) < .01f;
            float r = Mathf.Min(Mathf.Min(Vector2.Distance(new Vector2(x, y), new Vector2(-1, -1)), Vector2.Distance(new Vector2(x, y), new Vector2(1, -1))), Mathf.Min(Vector2.Distance(new Vector2(x, y), new Vector2(-1, 1)), Vector2.Distance(new Vector2(x, y), new Vector2(1, 1))));
            bool fan = r < .42f && Mathf.Repeat(r * 18, 1) > .18f; bool fanRay = r < .42f && Mathf.Repeat(Mathf.Atan2(y, x) * 8 / Mathf.PI, 1) < .07f;
            bool black = d < .68f && d > .3f || Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) > .97f || fan && !fanRay;
            if (mask) return brass ? new Color(1, 1, 0, .8f) : new Color(0, 1, 0, black ? .92f : .86f);
            if (brass) return new Color(.83f, .65f, .37f);
            float n = Noise(u, v, 4, 4); float vein = Mathf.Pow(1 - Mathf.Abs(Mathf.Sin((u * 3 + v * 2 + n * 2.6f) * Mathf.PI * 2)), 26);
            return black ? Color.Lerp(new Color(.02f, .02f, .022f), new Color(.6f, .58f, .55f), vein * .7f) : Color.Lerp(new Color(.9f, .87f, .81f), new Color(.5f, .48f, .45f), vein * .6f);
        }
        static Texture2D LeatherTex(Color c) => Make("leather " + c, 256, 256, (u, v) =>
        {
            float n = Noise(u, v, 24, 3); float tuft = Mathf.Min(Vector2.Distance(new Vector2(Mathf.Repeat(u * 4, 1), Mathf.Repeat(v * 4, 1)), new Vector2(.5f, .5f)) * 2, 1);
            return c * (.75f + n * .4f) * (.75f + .25f * tuft);
        });
        static Texture2D LeatherNormal() => Make("leather normal", 256, 256, (u, v) =>
        {
            var q = new Vector2(Mathf.Repeat(u * 4, 1) - .5f, Mathf.Repeat(v * 4, 1) - .5f); var g = -q * 1.2f * Mathf.Exp(-q.sqrMagnitude * 8);
            return new Color(.5f + g.x + (Noise(u, v, 40, 2) - .5f) * .08f, .5f + g.y, 1, 1);
        }, true);
        static Texture2D Foliage() => Make("foliage", 256, 256, (u, v) => { float n = Noise(u, v, 20, 4); return new Color(.5f + n * .6f, .8f + n * .5f, .45f + n * .4f); });
        static Texture2D RugTex() => Make("rug", 512, 512, (u, v) =>
        {
            float b = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
            if (b < .05f) return new Color(.05f, .06f, .12f);
            if (b < .065f) return new Color(.7f, .55f, .3f);
            float x = u * 2 - 1, y = v * 2 - 1; float d = Mathf.Abs(x) + Mathf.Abs(y);
            bool line = Mathf.Repeat(d * 6, 1) < .08f && d < 1.4f;
            return line ? new Color(.62f, .48f, .27f) : new Color(.28f, .05f, .06f) * (.9f + Noise(u, v, 60, 2) * .2f);
        });
        // The Scallywag crest: a crowned diamond, a sunburst behind, a chevron "S" in the middle.
        static Texture2D CrestTex() => Make("crest", 1024, 1024, (u, v) => CrestAt(u, v, false));
        static Texture2D CrestMask() => Make("crest mask", 512, 512, (u, v) => CrestAt(u, v, true), true);
        internal static bool CrestInk(float u, float v)
        {
            float x = u * 2 - 1, y = v * 2 - 1.08f; float d = Mathf.Abs(x) + Mathf.Abs(y) * 1.12f;
            bool ring = d > .66f && d < .74f || d > .5f && d < .53f;
            // crown: three points above the diamond
            float cy = y - .62f; bool crown = cy > 0 && cy < .26f && (Mathf.Abs(x) < .3f && cy < .1f || Mathf.Abs(Mathf.Abs(x) - .22f) < .05f + (.26f - cy) * .2f && cy < .22f || Mathf.Abs(x) < .05f + (.26f - cy) * .25f);
            // chevron S: two opposed chevrons
            bool s1 = Mathf.Abs(y - .1f - Mathf.Abs(x) * .55f) < .06f && x > -.32f && x < .32f && x < .05f || Mathf.Abs(y - .1f + (x) * .55f) < .06f && x > -.05f && x < .32f;
            bool s2 = Mathf.Abs(y + .14f + Mathf.Abs(x) * .55f) < .06f && x > -.05f && x < .32f || Mathf.Abs(y + .14f - (x) * .55f) < .06f && x > -.32f && x < .05f;
            return ring || crown || s1 || s2;
        }
        static Color CrestAt(float u, float v, bool mask)
        {
            bool ink = CrestInk(u, v); float x = u * 2 - 1, y = v * 2 - 1.08f; float d = Mathf.Abs(x) + Mathf.Abs(y) * 1.12f;
            bool sun = d > .74f && Mathf.Repeat(Mathf.Atan2(y, x) * 12 / Mathf.PI, 1) < .12f && d < 1.15f;
            if (mask) return ink || sun ? new Color(1, 1, 0, .82f) : new Color(0, 1, 0, .9f);
            return ink || sun ? new Color(.86f, .68f, .38f) : new Color(.02f, .02f, .022f);
        }
        static Texture2D PaintingTex(int seed) => Make("painting " + seed, 512, 512, (u, v) =>
        {
            var r = new System.Random(seed); Color a = Color.HSVToRGB((float)r.NextDouble(), .55f, .55f), b = Color.HSVToRGB((float)r.NextDouble(), .4f, .25f), c = Color.HSVToRGB((float)r.NextDouble(), .6f, .75f);
            float split = .35f + (float)r.NextDouble() * .3f, n = Noise(u + seed * .13f, v, 6, 5), brush = Noise(u * .2f + seed, v * 3, 30, 3);
            Color field = v > split + (n - .5f) * .08f ? a : b; field = Color.Lerp(field, c, Mathf.Clamp01((Noise(u, v + seed, 3, 4) - .62f) * 5));
            float frame = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v)); if (frame < .02f) return new Color(.05f, .045f, .04f);
            return field * (.85f + brush * .3f);
        });
        // ---------- curtain wall: 8 bays (3 m) x 16 floors (4 m) = 24 x 64 m tile ----------
        const float FacadeW = 24, FacadeH = 64;
        static Texture2D FacadeBase() => Make("facade base", 1024, 2048, (u, v) => FacadeAt(u, v, 0), false);
        static Texture2D FacadeMask() => Make("facade mask", 512, 1024, (u, v) => FacadeAt(u, v, 1), true);
        static Texture2D FacadeEmissive() => Make("facade emissive", 512, 1024, (u, v) => FacadeAt(u, v, 2));
        static Color FacadeAt(float u, float v, int layer)
        {
            float mx = u * FacadeW, my = v * FacadeH; int bay = (int)(mx / 3), floor = (int)(my / 4); float bx = mx - bay * 3, fy = my - floor * 4;
            bool mullion = bx < .07f || bx > 2.93f || Mathf.Abs(bx - 1.5f) < .025f;
            bool spandrel = fy < .95f; bool transom = Mathf.Abs(fy - 3.7f) < .03f;
            var r = new System.Random(bay * 131 + floor * 7919 + 17); float roll = (float)r.NextDouble();
            bool on = roll < .46f; float warm = (float)r.NextDouble(); float blind = r.NextDouble() < .3 ? .55f : 1;
            if (layer == 1) return mullion || transom ? new Color(1, 1, 0, .7f) : spandrel ? new Color(0, 1, 0, .9f) : new Color(.25f, 1, 0, .97f);
            if (layer == 2)
            {
                if (mullion || spandrel || transom || !on) return Color.black;
                var tone = warm < .7f ? new Color(1f, .78f, .52f) : new Color(.75f, .85f, 1f);
                float slats = blind < 1 && Mathf.Repeat(fy * 9, 1) < .45f ? .35f : 1; float depth = .55f + .45f * Mathf.Clamp01((fy - .95f) / 2.6f);
                return tone * (.35f + .65f * (float)r.NextDouble()) * slats * depth;
            }
            if (mullion || transom) return new Color(.3f, .21f, .12f);
            if (spandrel) { float n = Noise(u, v, 12, 3); return new Color(.03f, .03f, .032f) * (.8f + n * .4f) + (fy > .88f ? new Color(.25f, .19f, .1f) : Color.black); }
            return new Color(.04f, .042f, .046f);
        }

        // ---------- meshes ----------
        // A box with chamfered edges, centred on the origin. Box-projected UVs in metres.
        internal static Mesh Bevel(Vector3 size, float b)
        {
            b = Mathf.Min(b, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * .45f);
            string key = $"bevel {size.x:0.###} {size.y:0.###} {size.z:0.###} {b:0.###}";
            if (meshes.TryGetValue(key, out var m) && m) return m;
            var h = size * .5f; var v = new List<Vector3>(); var t = new List<int>();
            Vector3 P(int sx, int sy, int sz, int axis) => new Vector3(sx * (axis == 0 ? h.x : h.x - b), sy * (axis == 1 ? h.y : h.y - b), sz * (axis == 2 ? h.z : h.z - b));
            void Poly(params Vector3[] p)
            {
                var c = Vector3.zero; foreach (var q in p) c += q; c /= p.Length;
                var n = Vector3.Cross(p[1] - p[0], p[2] - p[0]); bool flip = Vector3.Dot(n, c) < 0; int s = v.Count; v.AddRange(p);
                for (int i = 1; i + 1 < p.Length; i++) { if (flip) t.AddRange(new[] { s, s + i + 1, s + i }); else t.AddRange(new[] { s, s + i, s + i + 1 }); }
            }
            int[] S = { -1, 1 };
            foreach (int s in S)
            {
                Poly(P(s, -1, -1, 0), P(s, 1, -1, 0), P(s, 1, 1, 0), P(s, -1, 1, 0));
                Poly(P(-1, s, -1, 1), P(1, s, -1, 1), P(1, s, 1, 1), P(-1, s, 1, 1));
                Poly(P(-1, -1, s, 2), P(1, -1, s, 2), P(1, 1, s, 2), P(-1, 1, s, 2));
            }
            if (b > 0.0001f)
            {
                foreach (int s1 in S) foreach (int s2 in S)
                {
                    Poly(P(s1, s2, -1, 0), P(s1, s2, 1, 0), P(s1, s2, 1, 1), P(s1, s2, -1, 1));   // x-y edges
                    Poly(P(s1, -1, s2, 0), P(s1, 1, s2, 0), P(s1, 1, s2, 2), P(s1, -1, s2, 2));   // x-z edges
                    Poly(P(-1, s1, s2, 1), P(1, s1, s2, 1), P(1, s1, s2, 2), P(-1, s1, s2, 2));   // y-z edges
                }
                foreach (int sx in S) foreach (int sy in S) foreach (int sz in S) Poly(P(sx, sy, sz, 0), P(sx, sy, sz, 1), P(sx, sy, sz, 2));
            }
            m = Finish(key, v, t); return meshes[key] = m;
        }
        static Mesh Finish(string key, List<Vector3> v, List<int> t)
        {
            var m = new Mesh { name = key, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals();
            var n = m.normals; var uv = new Vector2[v.Count];
            for (int i = 0; i < v.Count; i++)
            {
                var a = new Vector3(Mathf.Abs(n[i].x), Mathf.Abs(n[i].y), Mathf.Abs(n[i].z));
                uv[i] = a.x >= a.y && a.x >= a.z ? new Vector2(v[i].z, v[i].y) : a.y >= a.z ? new Vector2(v[i].x, v[i].z) : new Vector2(v[i].x, v[i].y);
            }
            m.uv = uv; m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
        // Lathe: a profile of (radius, height) points turned round Y. Smooth shading; UV u = around in metres, v = height.
        internal static Mesh Lathe(string key, Vector2[] profile, int segments = 32, float flutes = 0, float fluteDepth = 0)
        {
            if (meshes.TryGetValue(key, out var m) && m) return m;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); int ring = segments + 1;
            for (int i = 0; i < profile.Length; i++)
                for (int s = 0; s <= segments; s++)
                {
                    float a = s / (float)segments * Mathf.PI * 2; float r = profile[i].x;
                    if (flutes > 0) r -= fluteDepth * .5f * (1 - Mathf.Cos(a * flutes)) * (r / Mathf.Max(.001f, profile[0].x));
                    v.Add(new Vector3(Mathf.Cos(a) * r, profile[i].y, Mathf.Sin(a) * r)); uv.Add(new Vector2(s / (float)segments * Mathf.PI * 2 * profile[0].x, profile[i].y));
                }
            for (int i = 0; i + 1 < profile.Length; i++) for (int s = 0; s < segments; s++)
                { int a = i * ring + s, b = a + ring; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            m = new Mesh { name = key }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return meshes[key] = m;
        }
        internal static Mesh Column(float radius, float height) => Lathe($"column {radius} {height}", new[] { new Vector2(radius, 0), new Vector2(radius, height) }, 48, 20, radius * .12f);

        // ---------- placing ----------
        internal static Transform Block(Transform parent, string name, Vector3 local, Vector3 size, Material m, float bevel = .02f, bool solid = true, Quaternion? rot = null, bool shadows = true)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = local; g.transform.localRotation = rot ?? Quaternion.identity;
            g.AddComponent<MeshFilter>().sharedMesh = Bevel(size, bevel); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
            if (!shadows) r.shadowCastingMode = ShadowCastingMode.Off;
            if (solid) g.AddComponent<BoxCollider>().size = size;
            return g.transform;
        }
        internal static Transform Shape(Transform parent, string name, Mesh mesh, Vector3 local, Material m, Quaternion? rot = null, Vector3? scale = null, bool solidBox = false)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = local; g.transform.localRotation = rot ?? Quaternion.identity; g.transform.localScale = scale ?? Vector3.one;
            g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = m;
            if (solidBox) { var c = g.AddComponent<BoxCollider>(); c.center = mesh.bounds.center; c.size = mesh.bounds.size; }
            return g.transform;
        }
        internal static Light Lamp(Transform parent, Vector3 local, float lumen, float range, Color c, LightType type = LightType.Point, Vector3? aim = null, float angle = 60, bool shadows = false)
        {
            var g = new GameObject(type == LightType.Spot ? "Spot" : "Lamp"); g.transform.SetParent(parent, false); g.transform.localPosition = local;
            if (aim.HasValue) g.transform.localRotation = Quaternion.LookRotation(aim.Value);
            var l = g.AddComponent<Light>(); l.type = type; l.range = range; l.color = c; l.lightUnit = LightUnit.Lumen; l.intensity = lumen; l.spotAngle = angle; l.innerSpotAngle = angle * .6f;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None; g.AddComponent<HDAdditionalLightData>(); return l;
        }
        internal static readonly Color Warm = new Color(1f, .8f, .58f);
    }

    // A sliding glass or bronze door leaf: slides `travel` along its local X when anyone comes within reach.
    internal sealed class SlideDoor : MonoBehaviour
    {
        public float travel = 1.1f, reach = 2.6f; Vector3 closed; float open; bool init;
        void Update()
        {
            if (!init) { closed = transform.localPosition; init = true; }
            var gb = GameBootstrap.Instance; bool near = gb && gb.Player && (gb.Player.transform.position - transform.position).sqrMagnitude < reach * reach;
            open = Mathf.MoveTowards(open, near ? 1 : 0, Time.deltaTime * (near ? 1.6f : .9f));
            transform.localPosition = closed + Vector3.right * travel * Mathf.SmoothStep(0, 1, open);
        }
    }

    // A fire: flickering emissive embers and a warm light.
    internal sealed class Fireplace : MonoBehaviour
    {
        public Light glow; float seed;
        void Start() => seed = Random.value * 10;
        void Update() { if (glow) glow.intensity = 900 * (.8f + .35f * Mathf.PerlinNoise(Time.time * 3 + seed, seed)); }
    }

    // A slow blinking aircraft-warning light.
    internal sealed class Beacon : MonoBehaviour
    {
        public Renderer lamp; public Light glow;
        void Update() { bool on = Mathf.Repeat(Time.time, 2f) < .25f; if (lamp) lamp.enabled = on; if (glow) glow.enabled = on; }
    }
}
