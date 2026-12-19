// Furniture-grade building kit for the Scallywag executive office: rounded and cushioned solids, swept mouldings,
// tubes and rings, folded drapery, and the procedural PBR surfaces the room is made of (ebonised oak planks, charcoal
// lacquered panelling with raised mouldings, diamond-tufted leather, grey wool, velvet, Spanish cedar, a book-spine
// atlas). Every texture is sized in metres so it tiles at real scale; meshes carry metric box-projected UVs.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal static class OfficeKit
    {
        static readonly Dictionary<string, Material> mats = new();
        static readonly Dictionary<string, Mesh> meshes = new();
        static readonly Dictionary<string, Texture2D> tex = new();
        static Shader lit, unlit;

        // ---------------- materials ----------------
        internal static Material Lit(string name, Color c, float smooth, float metal, Texture2D map = null, Vector2? metres = null,
            Texture2D mask = null, Texture2D normal = null, float normalScale = 1)
        {
            if (mats.TryGetValue(name, out var m) && m) return m;
            lit ??= Shader.Find("HDRP/Lit");
            m = new Material(lit) { name = "Office · " + name };
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            var tile = metres.HasValue ? new Vector2(1 / metres.Value.x, 1 / metres.Value.y) : Vector2.one;
            if (map) { m.SetTexture("_BaseColorMap", map); m.SetTextureScale("_BaseColorMap", tile); }
            if (mask)
            {
                m.SetTexture("_MaskMap", mask); m.EnableKeyword("_MASKMAP");
                m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1);
                m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
            }
            if (normal) { m.SetTexture("_NormalMap", normal); m.SetFloat("_NormalScale", normalScale); m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_NORMALMAP_TANGENT_SPACE"); }
            try { HDMaterial.ValidateMaterial(m); } catch { }
            return mats[name] = m;
        }
        static Material Transparent(string name, Color c, float smooth, float metal = 0)
        {
            if (mats.TryGetValue(name, out var m) && m) return m;
            m = Lit(name, c, smooth, metal); mats.Remove(name);
            m.SetFloat("_SurfaceType", 1); m.SetFloat("_BlendMode", 0); m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1);
            m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_TransparentDepthPrepassEnable", 0);
            try { HDMaterial.ValidateMaterial(m); } catch { }
            return mats[name] = m;
        }
        internal static Material Glow(string name, Color hdr, bool additive = false)
        {
            string key = "glow " + name;
            if (mats.TryGetValue(key, out var m) && m) return m;
            unlit ??= Shader.Find("HDRP/Unlit");
            m = new Material(unlit) { name = "Office glow · " + name }; m.SetColor("_UnlitColor", hdr);
            if (additive)
            {
                m.SetFloat("_SurfaceType", 1); m.SetFloat("_BlendMode", 1); m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_ZWrite", 0);
                m.SetFloat("_TransparentZWrite", 0);
            }
            try { HDMaterial.ValidateMaterial(m); } catch { }
            return mats[key] = m;
        }
        internal static Material Screen(string name, Texture t, float nits = 1.6f)
        {
            unlit ??= Shader.Find("HDRP/Unlit");
            var m = new Material(unlit) { name = "Office screen · " + name };
            m.SetTexture("_UnlitColorMap", t); m.SetColor("_UnlitColor", Color.white * nits);
            try { HDMaterial.ValidateMaterial(m); } catch { }
            return m;
        }

        // Surfaces
        internal static Material Planks => Lit("Ebonised oak planks", Color.white, 1, 0, PlankTex(), new Vector2(2.64f, 4.8f), PlankMask(), PlankNormal(), .8f);
        internal static Material Panelling => Lit("Charcoal lacquer panelling", Color.white, .62f, 0, PanelTex(), new Vector2(1.2f, 3f), null, PanelNormal(), 1.4f);
        internal static Material Lacquer => Lit("Charcoal lacquer", new Color(.03f, .03f, .033f), .66f, 0);
        internal static Material Ceiling => Lit("Charcoal ceiling", new Color(.028f, .027f, .029f), .3f, 0);
        internal static Material Ebony => Lit("Ebonised walnut", Color.white, .62f, 0, EbonyTex(), new Vector2(1.6f, 1.6f));
        internal static Material Cedar => Lit("Spanish cedar", Color.white, .38f, 0, CedarTex(), new Vector2(1.2f, 1.2f));
        internal static Material Cognac => Lit("Cognac tufted leather", Color.white, 1, 0, TuftTex(new Color(.36f, .15f, .065f)), new Vector2(.32f, .32f), TuftMask(), TuftNormal(), 1.6f);
        internal static Material CognacPlain => Lit("Cognac leather", Color.white, .55f, 0, HideTex(new Color(.36f, .15f, .065f)), new Vector2(.6f, .6f), null, HideNormal(), .5f);
        internal static Material Espresso => Lit("Espresso tufted leather", Color.white, 1, 0, TuftTex(new Color(.13f, .062f, .036f)), new Vector2(.28f, .28f), TuftMask(), TuftNormal(), 1.6f);
        internal static Material EspressoPlain => Lit("Espresso leather", Color.white, .55f, 0, HideTex(new Color(.13f, .062f, .036f)), new Vector2(.6f, .6f), null, HideNormal(), .5f);
        internal static Material BlackTuft => Lit("Black tufted leather", Color.white, 1, 0, TuftTex(new Color(.03f, .027f, .026f)), new Vector2(.28f, .28f), TuftMask(), TuftNormal(), 1.6f);
        internal static Material BlackHide => Lit("Black leather", Color.white, .58f, 0, HideTex(new Color(.022f, .02f, .02f)), new Vector2(.6f, .6f), null, HideNormal(), .5f);
        internal static Material Wool => Lit("Grey wool rug", Color.white, .05f, 0, WoolTex(), new Vector2(1.5f, 1.5f), null, WoolNormal(), 1.2f);
        internal static Material Velvet => TwoSided(Lit("Charcoal velvet", new Color(.032f, .031f, .034f), .22f, 0, null, null, null, WoolNormal(), .35f));
        static Material TwoSided(Material m) { if (m.GetFloat("_DoubleSidedEnable") < .5f) { m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_CullMode", 0); m.SetFloat("_CullModeForward", 0); try { HDMaterial.ValidateMaterial(m); } catch { } } return m; }
        internal static Material Iron => Lit("Blackened iron", new Color(.025f, .024f, .024f), .48f, 1);
        internal static Material Brass => ArchKit.Gold;
        internal static Material Bronze => ArchKit.Bronze;
        internal static Material DarkBronze => ArchKit.DarkBronze;
        internal static Material Marble => Lit("Office Nero marble", Color.white, 1, 0, MarbleTex(), new Vector2(2.4f, 2.4f), MarbleMask(), null);
        // The skyline window is one-way glass: a light grey tint seen from inside (low gloss, so the room doesn't mirror back),
        // and a single-sided dark mirror skin facing out (back faces are culled, so it is invisible from inside).
        internal static Material TintInside => Transparent("Tinted glazing, inside", new Color(.16f, .17f, .18f, .12f), .97f);
        internal static Material MirrorTint => Lit("One-way mirror tint", new Color(.025f, .03f, .035f), .97f, .85f);
        internal static Material Clear => Transparent("Bronze-tinted glazing", new Color(.28f, .22f, .16f, .38f), .97f);
        internal static Material BottleGlass => Transparent("Bottle glass", new Color(.7f, .72f, .7f, .2f), .95f);
        internal static Material GreenGlass => Transparent("Green bottle glass", new Color(.08f, .2f, .1f, .55f), .95f);
        internal static Material Crystal => Transparent("Crystal", new Color(.85f, .86f, .88f, .16f), .98f);
        internal static Material Smoked => Transparent("Smoked glass", new Color(.03f, .03f, .032f, .55f), .96f);
        internal static Material Whisky => Lit("Whisky", new Color(.42f, .17f, .03f), .92f, 0);
        internal static Material Brandy => Lit("Brandy", new Color(.25f, .06f, .015f), .92f, 0);
        internal static Material Gin => Lit("Clear spirit", new Color(.5f, .52f, .5f), .95f, 0);
        internal static Material Paper => Lit("Paper", new Color(.78f, .74f, .66f), .2f, 0);
        internal static Material Books => Lit("Book spines", Color.white, .35f, 0, SpineAtlas());
        internal static Material Shade => Glow("lamp shade", new Color(1f, .7f, .4f) * .75f);
        internal static Material Cream => Glow("cream shade", new Color(1f, .84f, .62f) * 1.6f);
        internal static Material Strip => Glow("shelf strip", new Color(1f, .74f, .45f) * 6f);
        internal static Material Cove => Glow("cove", new Color(1f, .72f, .44f) * 3.5f);
        internal static Material Ember => Glow("ember", new Color(1f, .42f, .1f) * 5f);
        internal static Material Holo => Glow("holo", new Color(.55f, .8f, .95f) * .55f, true);
        internal static Material HoloWarm => Glow("holo warm", new Color(1f, .78f, .5f) * .7f, true);
        internal static Material Tobacco => Lit("Tobacco leaf", new Color(.24f, .12f, .05f), .2f, 0);

        // ---------------- textures ----------------
        static Texture2D Make(string key, int w, int h, System.Func<float, float, Color> f, bool linear = false)
        {
            if (tex.TryGetValue(key, out var t) && t) return t;
            t = new Texture2D(w, h, TextureFormat.RGBA32, true, linear) { name = key, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f((x + .5f) / w, (y + .5f) / h);
            t.SetPixels(px); t.Apply(true, true); return tex[key] = t;
        }
        // A tangent-space normal map from a tileable height field (height in metres, texture spans sx by sy metres).
        static Texture2D NormalFrom(string key, int w, int h, float sx, float sy, System.Func<float, float, float> height, float strength = 1)
        {
            if (tex.TryGetValue(key, out var t) && t) return t;
            var hs = new float[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) hs[y * w + x] = height((x + .5f) / w, (y + .5f) / h);
            float dx = sx / w, dy = sy / h;
            return Make(key, w, h, (u, v) =>
            {
                int x = Mathf.Clamp((int)(u * w), 0, w - 1), y = Mathf.Clamp((int)(v * h), 0, h - 1);
                float l = hs[y * w + (x + w - 1) % w], r = hs[y * w + (x + 1) % w], d = hs[((y + h - 1) % h) * w + x], up = hs[((y + 1) % h) * w + x];
                var n = new Vector3(-(r - l) / (2 * dx) * strength, -(up - d) / (2 * dy) * strength, 1).normalized;
                return new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1);
            }, true);
        }
        static float Hash(int a, int b) { unchecked { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return (h ^ (h >> 16)) / (float)uint.MaxValue; } }
        // Tileable value-ish noise over [0,1]^2 with integer period.
        static float Tile(float u, float v, int period, int oct = 4)
        {
            float s = 0, a = .5f, norm = 0; int p = period;
            for (int o = 0; o < oct; o++)
            {
                float x = u * p, y = v * p; int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y); float fx = x - x0, fy = y - y0;
                fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
                int Wr(int i) => ((i % p) + p) % p;
                float n00 = Hash(Wr(x0) + o * 997, Wr(y0)), n10 = Hash(Wr(x0 + 1) + o * 997, Wr(y0)), n01 = Hash(Wr(x0) + o * 997, Wr(y0 + 1)), n11 = Hash(Wr(x0 + 1) + o * 997, Wr(y0 + 1));
                s += a * Mathf.Lerp(Mathf.Lerp(n00, n10, fx), Mathf.Lerp(n01, n11, fx), fy); norm += a; a *= .5f; p *= 2;
            }
            return s / norm;
        }

        // Ebonised oak floor: 12 boards of 0.22 m across 2.64 m, random-length butt joints over a 4.8 m repeat.
        const float BoardW = .22f, FloorX = 2.64f, FloorZ = 4.8f;
        static void Board(float u, float v, out int board, out int piece, out float across, out float along, out float joint)
        {
            float x = u * FloorX, z = v * FloorZ; board = Mathf.Min(11, (int)(x / BoardW)); across = x - board * BoardW;
            float start = Hash(board, 7) * FloorZ, len = 1.2f + Hash(board, 13) * 1.2f; float zz = Mathf.Repeat(z - start, FloorZ);
            // pieces: lengths cycle through the 4.8 m column so the tile repeats
            int count = Mathf.Max(2, Mathf.RoundToInt(FloorZ / len)); float pl = FloorZ / count; piece = (int)(zz / pl); along = zz - piece * pl;
            joint = Mathf.Min(along, pl - along);
        }
        static Texture2D PlankTex() => Make("planks", 512, 1024, (u, v) =>
        {
            Board(u, v, out int b, out int p, out float across, out float along, out float joint);
            float tone = .7f + Hash(b * 31 + p, 3) * .55f; float grain = Tile(u * 1f, v, 6, 3);
            float streak = Mathf.Pow(Mathf.Abs(Mathf.Sin((across * 90 + grain * 9 + Hash(b, p) * 20) )), 3);
            var c = Color.Lerp(new Color(.045f, .03f, .022f), new Color(.1f, .068f, .045f), streak * .6f + grain * .4f) * tone;
            if (across < .0025f || across > BoardW - .0025f || joint < .002f) c *= .25f;
            return c;
        });
        static Texture2D PlankMask() => Make("planks mask", 256, 512, (u, v) =>
        {
            Board(u, v, out int b, out int p, out float across, out _, out float joint);
            float seam = across < .003f || across > BoardW - .003f || joint < .003f ? 0 : 1;
            float s = Mathf.Lerp(.22f, .46f, Hash(b * 17 + p, 5)) * (.85f + .3f * Tile(u, v, 16, 2));
            return new Color(0, seam * .9f + .1f, 0, s * seam);
        }, true);
        static Texture2D PlankNormal() => NormalFrom("planks normal", 256, 512, FloorX, FloorZ, (u, v) =>
        {
            Board(u, v, out int b, out _, out float across, out _, out float joint);
            float edge = Mathf.Min(Mathf.Min(across, BoardW - across), joint); return Mathf.Clamp01(edge / .004f) * .0012f + Tile(u, v * 4, 24, 2) * .0002f;
        }, 1);

        // Charcoal lacquered panelling: 1.2 m wide by 3 m module: plinth, low panel, dado rail, tall raised panel.
        static float PanelHeight(float u, float v)
        {
            float x = u * 1.2f, y = v * 3f; float d;
            float frame = .1f;
            float Rect(float x0, float y0, float x1, float y1) => Mathf.Min(Mathf.Min(x - x0, x1 - x), Mathf.Min(y - y0, y1 - y));
            float lower = Rect(frame, .16f, 1.2f - frame, .82f), upper = Rect(frame, 1.02f, 1.2f - frame, 2.88f);
            d = Mathf.Max(lower, upper);
            float h = .008f;                                     // stiles and rails stand proud
            if (d > 0)
            {   // recessed field with a bevelled raise and an ogee bead
                float bevel = Mathf.Clamp01(d / .035f); h = Mathf.Lerp(.002f, .006f, bevel * bevel * (3 - 2 * bevel));
                if (d > .03f && d < .042f) h += .0015f * Mathf.Sin((d - .03f) / .012f * Mathf.PI);
            }
            if (Mathf.Abs(y - .92f) < .035f) h = .012f + .004f * Mathf.Cos((y - .92f) / .035f * Mathf.PI * .5f);   // dado rail
            if (y < .1f) h = .014f;                                                                                    // skirting
            return h;
        }
        static Texture2D PanelTex() => Make("panelling", 512, 1024, (u, v) =>
        {
            float h = PanelHeight(u, v); float n = Tile(u, v, 8, 3);
            var c = new Color(.034f, .033f, .036f) * (.92f + n * .16f);
            return h < .0035f ? c * .82f : c;
        });
        static Texture2D PanelNormal() => NormalFrom("panelling normal", 512, 1024, 1.2f, 3f, PanelHeight, 1);

        // Black marble: a deep, slightly warm black with sparse, fine white veins that branch and fade.
        static float Vein(float u, float v)
        {
            float warp = Tile(u, v, 3, 4);
            float a = Mathf.Abs(Tile(u + warp * .35f, u + v + warp * .2f, 3, 5) - .5f) * 2;     // ridges where the field crosses 0.5 (diagonal)
            float b = Mathf.Abs(Tile(u + .3f + warp * .2f, v - u + warp * .5f, 5, 5) - .5f) * 2;
            float main = Mathf.Pow(1 - Mathf.Clamp01(a / .018f), 1.5f), fine = Mathf.Pow(1 - Mathf.Clamp01(b / .01f), 2f) * .45f;
            float fade = Mathf.Clamp01((Tile(u, v, 2, 3) - .38f) * 3.2f);
            return Mathf.Clamp01(main * (.35f + .65f * fade) + fine * fade);
        }
        static Texture2D MarbleTex() => Make("office marble", 1024, 1024, (u, v) =>
        {
            float k = Vein(u, v); float cloud = Tile(u, v, 5, 4);
            var c = new Color(.016f, .015f, .016f) * (.75f + cloud * .5f) + new Color(.018f, .016f, .014f) * Mathf.Clamp01((cloud - .6f) * 3);
            return Color.Lerp(c, new Color(.78f, .76f, .72f), k * .85f);
        });
        static Texture2D MarbleMask() => Make("office marble mask", 512, 512, (u, v) => { float k = Vein(u, v); return new Color(0, 1, 0, .93f - k * .25f); }, true);

        static Texture2D EbonyTex() => Make("ebony", 512, 512, (u, v) =>
        {
            float n = Tile(u, v * .25f, 4, 4); float ring = Mathf.Abs(Mathf.Sin((u * 30 + n * 8) * Mathf.PI));
            return Color.Lerp(new Color(.035f, .022f, .015f), new Color(.09f, .056f, .034f), Mathf.Pow(ring, .7f)) * (.88f + Tile(u, v, 32, 2) * .2f);
        });
        static Texture2D CedarTex() => Make("cedar", 512, 512, (u, v) =>
        {
            float n = Tile(u, v * .3f, 4, 4); float ring = Mathf.Abs(Mathf.Sin((v * 22 + n * 6) * Mathf.PI));
            return Color.Lerp(new Color(.36f, .15f, .08f), new Color(.55f, .27f, .14f), Mathf.Pow(ring, .5f)) * (.85f + Tile(u, v, 24, 2) * .25f);
        });

        // Diamond tufting: buttons on a lattice, pillowed leather between, creases along the diamonds.
        static float Tuft(float u, float v, out float button)
        {
            // lattice in a 2 x 2 tile: buttons at (0,0), (.5,.5) and corners
            float best = 9; foreach (var c in new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, .5f) })
            { var d = new Vector2((u - c.x) * 1.15f, v - c.y); best = Mathf.Min(best, d.magnitude); }
            button = best;
            float crease = Mathf.Min(Mathf.Abs(Mathf.Repeat(u * 1.15f + v, 1) - .5f), Mathf.Abs(Mathf.Repeat(u * 1.15f - v, 1) - .5f));
            float pillow = Mathf.Sin(Mathf.Clamp01(best / .5f) * Mathf.PI * .5f);
            return pillow * .012f - Mathf.Exp(-crease * crease * 900) * .002f * pillow;
        }
        static Texture2D TuftTex(Color c) => Make("tuft " + c, 512, 512, (u, v) =>
        {
            float h = Tuft(u, v, out float b); float n = Tile(u, v, 16, 4);
            var col = c * (.62f + h / .012f * .45f) * (.85f + n * .3f);
            if (b < .035f) col = c * .35f;
            return col;
        });
        static Texture2D TuftMask() => Make("tuft mask", 256, 256, (u, v) => { float h = Tuft(u, v, out _); return new Color(0, .4f + h / .012f * .6f, 0, .34f + h / .012f * .18f); }, true);
        static Texture2D TuftNormal() => NormalFrom("tuft normal", 256, 256, .32f, .32f, (u, v) => Tuft(u, v, out _), 1);
        static Texture2D HideTex(Color c) => Make("hide " + c, 256, 256, (u, v) => c * (.82f + Tile(u, v, 24, 4) * .34f));
        static Texture2D HideNormal() => NormalFrom("hide normal", 256, 256, .6f, .6f, (u, v) => Tile(u, v, 48, 3) * .0006f, 1);
        static Texture2D WoolTex() => Make("wool", 512, 512, (u, v) =>
        {
            float n = Tile(u, v, 96, 3), m = Tile(u, v, 8, 3); float g = .2f + m * .07f + n * .1f; return new Color(g, g, g * 1.02f);
        });
        static Texture2D WoolNormal() => NormalFrom("wool normal", 256, 256, 1.5f, 1.5f, (u, v) => Tile(u, v, 96, 2) * .003f, 1);

        // 16 x 4 spines: leather colours, gilt bands, a title block.
        static Texture2D SpineAtlas() => Make("spines", 512, 256, (u, v) =>
        {
            int cx = (int)(u * 16), cy = (int)(v * 4); float lu = u * 16 - cx, lv = v * 4 - cy; int id = cy * 16 + cx;
            Color[] cloth = { new(.22f, .04f, .03f), new(.04f, .06f, .13f), new(.025f, .024f, .024f), new(.04f, .1f, .06f), new(.3f, .19f, .09f), new(.12f, .06f, .035f), new(.5f, .45f, .36f), new(.07f, .07f, .075f) };
            var c = cloth[(int)(Hash(id, 1) * cloth.Length) % cloth.Length] * (.8f + Tile(u, v, 64, 2) * .4f);
            bool bands = Hash(id, 2) > .35f; var gilt = new Color(.78f, .6f, .32f);
            if (bands && (Mathf.Abs(lv - .1f) < .012f || Mathf.Abs(lv - .9f) < .012f || Mathf.Abs(lv - .14f) < .006f || Mathf.Abs(lv - .86f) < .006f)) return gilt;
            if (Hash(id, 3) > .3f && lv > .55f && lv < .78f && lu > .25f && lu < .75f && Mathf.Repeat(lv * 40, 1) < .55f && Hash(id * 7 + (int)(lv * 40), 4) > .25f) return gilt * .9f;
            if (Hash(id, 5) > .6f && lv > .3f && lv < .42f && lu > .2f && lu < .8f) return Color.Lerp(c, Color.black, .5f);
            return c;
        });
        internal static Rect SpineCell(int id) { id = ((id % 64) + 64) % 64; return new Rect((id % 16) / 16f, (id / 16) / 4f, 1 / 16f, 1 / 4f); }

        // ---------------- meshes ----------------
        sealed class Builder
        {
            internal readonly List<Vector3> v = new(), n = new(); internal readonly List<Vector2> uv = new(); internal readonly List<int> t = new();
            internal Mesh Done(string key, bool recalcNormals = false)
            {
                var m = new Mesh { name = key, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
                if (recalcNormals || n.Count != v.Count) m.RecalculateNormals(); else m.SetNormals(n);
                m.RecalculateTangents(); m.RecalculateBounds(); return m;
            }
        }
        static Vector2 BoxUV(Vector3 p, Vector3 nrm)
        {
            var a = new Vector3(Mathf.Abs(nrm.x), Mathf.Abs(nrm.y), Mathf.Abs(nrm.z));
            return a.x >= a.y && a.x >= a.z ? new Vector2(p.z * Mathf.Sign(nrm.x), p.y) : a.y >= a.z ? new Vector2(p.x, p.z) : new Vector2(-p.x * Mathf.Sign(nrm.z), p.y);
        }

        // A rounded (cushion) box centred on the origin: radius r on every edge, optional puff bulging the top.
        internal static Mesh Rounded(Vector3 size, float r, float puff = 0, int seg = 3, int inner = 4)
        {
            string key = $"rounded {size.x:0.###} {size.y:0.###} {size.z:0.###} {r:0.###} {puff:0.###}";
            if (meshes.TryGetValue(key, out var cached) && cached) return cached;
            var h = size * .5f; r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .98f);
            List<float> Coords(float half)
            {
                var c = new List<float>(); float core = half - r;
                for (int i = 0; i <= seg; i++) c.Add(-half + r * i / seg);
                int m = puff > 0 ? inner : 1; for (int i = 1; i < m; i++) c.Add(-core + 2 * core * i / m);
                for (int i = 0; i <= seg; i++) c.Add(core + r * i / seg);
                return c;
            }
            var b = new Builder(); var cx = Coords(h.x); var cy = Coords(h.y); var cz = Coords(h.z);
            void Face(int axis, int sign)
            {
                int ua = (axis + 1) % 3, va = (axis + 2) % 3; var cu = ua == 0 ? cx : ua == 1 ? cy : cz; var cv = va == 0 ? cx : va == 1 ? cy : cz;
                int s = b.v.Count; float[] half = { h.x, h.y, h.z };
                foreach (var pv in cv) foreach (var pu in cu)
                {
                    var p = Vector3.zero; p[axis] = sign * half[axis]; p[ua] = pu; p[va] = pv;
                    var core = new Vector3(Mathf.Clamp(p.x, -h.x + r, h.x - r), Mathf.Clamp(p.y, -h.y + r, h.y - r), Mathf.Clamp(p.z, -h.z + r, h.z - r));
                    var d = p - core; Vector3 nrm; if (d.sqrMagnitude < 1e-10f) { nrm = Vector3.zero; nrm[axis] = sign; } else nrm = d.normalized;
                    var pos = core + nrm * r;
                    if (puff > 0 && nrm.y > 0) pos.y += puff * nrm.y * Mathf.Clamp01(1 - (p.x / h.x) * (p.x / h.x)) * Mathf.Clamp01(1 - (p.z / h.z) * (p.z / h.z));
                    b.v.Add(pos); b.n.Add(nrm); b.uv.Add(BoxUV(pos, nrm));
                }
                int W = cu.Count;
                for (int j = 0; j + 1 < cv.Count; j++) for (int i = 0; i + 1 < W; i++)
                {
                    int a0 = s + j * W + i, a1 = a0 + 1, a2 = a0 + W, a3 = a2 + 1;
                    var fn = Vector3.Cross(b.v[a1] - b.v[a0], b.v[a2] - b.v[a0]); var refN = b.n[a0] + b.n[a3];
                    if (fn.sqrMagnitude < 1e-14f) fn = Vector3.Cross(b.v[a3] - b.v[a1], b.v[a2] - b.v[a1]);
                    if (Vector3.Dot(fn, refN) >= 0) b.t.AddRange(new[] { a0, a1, a2, a1, a3, a2 }); else b.t.AddRange(new[] { a0, a2, a1, a1, a2, a3 });
                }
            }
            for (int axis = 0; axis < 3; axis++) { Face(axis, 1); Face(axis, -1); }
            return meshes[key] = b.Done(key);
        }

        // A lathe-turned solid (profile of radius, height; start and end at radius 0 to close it).
        internal static Mesh Turned(string key, Vector2[] profile, int segments = 28)
        {
            key = "turned " + key; if (meshes.TryGetValue(key, out var m) && m) return m;
            var b = new Builder(); int ring = segments + 1;
            for (int i = 0; i < profile.Length; i++) for (int s = 0; s <= segments; s++)
            {
                float a = s / (float)segments * Mathf.PI * 2; b.v.Add(new Vector3(Mathf.Cos(a) * profile[i].x, profile[i].y, Mathf.Sin(a) * profile[i].x));
                b.uv.Add(new Vector2(s / (float)segments, profile[i].y));
            }
            for (int i = 0; i + 1 < profile.Length; i++) for (int s = 0; s < segments; s++)
            { int a = i * ring + s, c = a + ring; b.t.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 }); }
            return meshes[key] = b.Done(key, true);
        }

        // A tube along a path (closed for rings), radius per point.
        internal static Mesh Tube(string key, IList<Vector3> path, float radius, int sides = 10, bool closed = false, bool caps = true)
        {
            key = "tube " + key; if (meshes.TryGetValue(key, out var m) && m) return m;
            var b = new Builder(); int n = path.Count; int ring = sides + 1;
            Vector3 prevNormal = Vector3.zero; float along = 0;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = path[closed ? (i - 1 + n) % n : Mathf.Max(0, i - 1)], c = path[closed ? (i + 1) % n : Mathf.Min(n - 1, i + 1)];
                var T = (c - a).normalized; var N = i == 0 ? Vector3.Cross(T, Mathf.Abs(T.y) < .9f ? Vector3.up : Vector3.right).normalized : Vector3.Cross(Vector3.Cross(T, prevNormal), T).normalized;
                prevNormal = N; var B = Vector3.Cross(T, N);
                if (i > 0) along += (path[i] - path[i - 1]).magnitude;
                for (int s = 0; s <= sides; s++)
                {
                    float ang = s / (float)sides * Mathf.PI * 2; var dir = N * Mathf.Cos(ang) + B * Mathf.Sin(ang);
                    b.v.Add(path[i] + dir * radius); b.n.Add(dir); b.uv.Add(new Vector2(s / (float)sides * radius * 6.283f, along));
                }
            }
            int rings = closed ? n + 1 : n;
            for (int i = 0; i + 1 < rings; i++) for (int s = 0; s < sides; s++)
            { int a0 = (i % n) * ring + s, a1 = ((i + 1) % n) * ring + s; b.t.AddRange(new[] { a0, a0 + 1, a1, a0 + 1, a1 + 1, a1 }); }
            if (!closed && caps)
                for (int end = 0; end < 2; end++)
                {
                    int i = end == 0 ? 0 : n - 1; var T = (end == 0 ? path[0] - path[1] : path[n - 1] - path[n - 2]).normalized; int c = b.v.Count;
                    b.v.Add(path[i]); b.n.Add(T); b.uv.Add(Vector2.zero);
                    for (int s = 0; s < sides; s++) { int p0 = i * ring + s, p1 = p0 + 1; if (end == 0) b.t.AddRange(new[] { c, p1, p0 }); else b.t.AddRange(new[] { c, p0, p1 }); }
                }
            // the frame flips the winding depending on handedness: check one triangle against its normal
            if (b.t.Count >= 3)
            {
                var fn = Vector3.Cross(b.v[b.t[1]] - b.v[b.t[0]], b.v[b.t[2]] - b.v[b.t[0]]);
                if (Vector3.Dot(fn, b.n[b.t[0]]) < 0) for (int i = 0; i + 2 < b.t.Count; i += 3) (b.t[i + 1], b.t[i + 2]) = (b.t[i + 2], b.t[i + 1]);
            }
            return meshes[key] = b.Done(key);
        }
        internal static Mesh Ring(float R, float r, int seg = 40, int sides = 10)
        {
            var path = new List<Vector3>(); for (int i = 0; i < seg; i++) { float a = i / (float)seg * Mathf.PI * 2; path.Add(new Vector3(Mathf.Cos(a) * R, 0, Mathf.Sin(a) * R)); }
            return Tube($"ring {R:0.###} {r:0.###}", path, r, sides, true);
        }

        // A profile swept along a polyline (mitred corners, one strip per segment): mouldings, frames, casings.
        // side = cross(up, tangent): the profile's x runs that way, its y along up.
        internal static Mesh Sweep(string key, IList<Vector3> path, Vector2[] profile, Vector3 up, bool closed)
        {
            key = "sweep " + key; if (meshes.TryGetValue(key, out var m) && m) return m;
            var b = new Builder(); int n = path.Count, segs = closed ? n : n - 1;
            Vector3 Side(int seg) { var T = (path[(seg + 1) % n] - path[seg]).normalized; return Vector3.Cross(up, T).normalized; }
            Vector3 Miter(int point, int seg)
            {
                var s = Side(seg); int other = point == seg ? seg - 1 : seg + 1;
                if (!closed && (other < 0 || other >= segs)) return s;
                var o = Side((other + segs) % segs); var mm = (s + o).normalized; return mm / Mathf.Max(.2f, Vector3.Dot(mm, s));
            }
            float along = 0;
            for (int seg = 0; seg < segs; seg++)
            {
                int p0 = seg, p1 = (seg + 1) % n; var m0 = Miter(p0, seg); var m1 = Miter(p1, seg); float len = (path[p1] - path[p0]).magnitude; int s0 = b.v.Count;
                float pd = 0;
                for (int k = 0; k < profile.Length; k++)
                {
                    if (k > 0) pd += (profile[k] - profile[k - 1]).magnitude;
                    b.v.Add(path[p0] + m0 * profile[k].x + up * profile[k].y); b.uv.Add(new Vector2(along, pd));
                    b.v.Add(path[p1] + m1 * profile[k].x + up * profile[k].y); b.uv.Add(new Vector2(along + len, pd));
                }
                for (int k = 0; k + 1 < profile.Length; k++)
                { int a0 = s0 + k * 2, a1 = a0 + 1, c0 = a0 + 2, c1 = a0 + 3; b.t.AddRange(new[] { a0, a1, c0, a1, c1, c0 }); }
                along += len;
            }
            var mesh = b.Done(key, true);
            return meshes[key] = mesh;
        }

        // Pleated drapery hanging from y = height to 0 across width (x), folds bulging along z.
        internal static Mesh Drape(float width, float height, int folds, float depth)
        {
            string key = $"drape {width:0.##} {height:0.##} {folds} {depth:0.##}"; if (meshes.TryGetValue(key, out var m) && m) return m;
            var b = new Builder(); int cols = folds * 8 + 1, rows = 12;
            for (int j = 0; j <= rows; j++) for (int i = 0; i < cols; i++)
            {
                float u = i / (float)(cols - 1), y = height * j / rows; float sway = Mathf.Sin(u * folds * Mathf.PI * 2) * depth * (.75f + .25f * Mathf.Sin(j * .7f + u * 3));
                float x = (u - .5f) * width * (1 - .06f * (1 - j / (float)rows));
                b.v.Add(new Vector3(x, y, sway)); b.uv.Add(new Vector2(u * width, y));
            }
            for (int j = 0; j < rows; j++) for (int i = 0; i + 1 < cols; i++)
            { int a = j * cols + i, c = a + cols; b.t.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 }); }
            return meshes[key] = b.Done(key, true);
        }

        // A plain quad (x by y, facing -z), for screens and pictures.
        internal static Mesh Quad(float w, float h)
        {
            string key = $"quad {w:0.###} {h:0.###}"; if (meshes.TryGetValue(key, out var m) && m) return m;
            var b = new Builder();
            b.v.AddRange(new[] { new Vector3(-w / 2, -h / 2), new Vector3(w / 2, -h / 2), new Vector3(-w / 2, h / 2), new Vector3(w / 2, h / 2) });
            b.uv.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) });
            b.t.AddRange(new[] { 0, 2, 1, 1, 2, 3 }); return meshes[key] = b.Done(key, true);
        }

        // Books: a row of volumes as one mesh, spines facing -z, UVs into the spine atlas.
        internal static Mesh BookRow(string key, float length, float maxHeight, float depth, int seed, out float used)
        {
            key = "books " + key; var b = new Builder(); var rng = new System.Random(seed); float x = -length / 2; used = 0;
            while (x < length / 2 - .02f)
            {
                if (rng.NextDouble() < .06) { x += .04f + (float)rng.NextDouble() * .1f; continue; }   // a gap
                float w = .022f + (float)rng.NextDouble() * .04f, hgt = maxHeight * (.68f + (float)rng.NextDouble() * .32f), d = depth * (.8f + (float)rng.NextDouble() * .2f);
                if (x + w > length / 2) break;
                float lean = 0; var cell = SpineCell(rng.Next(64)); int s = b.v.Count;
                var lo = new Vector3(x, 0, -depth / 2); var hi = new Vector3(x + w, hgt, -depth / 2 + d);
                void F(Vector3 a, Vector3 c, Vector3 e, Vector3 f, Rect uvr)
                {
                    int k = b.v.Count; b.v.AddRange(new[] { a, c, e, f });
                    b.uv.AddRange(new[] { new Vector2(uvr.xMin, uvr.yMin), new Vector2(uvr.xMax, uvr.yMin), new Vector2(uvr.xMin, uvr.yMax), new Vector2(uvr.xMax, uvr.yMax) });
                    b.t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
                }
                var side = new Rect(cell.x + cell.width * .1f, cell.y + cell.height * .3f, cell.width * .05f, cell.height * .05f);
                F(new(lo.x, lo.y, lo.z), new(hi.x, lo.y, lo.z), new(lo.x + lean, hi.y, lo.z), new(hi.x + lean, hi.y, lo.z), cell);   // spine (-z)
                F(new(hi.x, lo.y, hi.z), new(lo.x, lo.y, hi.z), new(hi.x + lean, hi.y, hi.z), new(lo.x + lean, hi.y, hi.z), side);
                F(new(lo.x, lo.y, hi.z), new(lo.x, lo.y, lo.z), new(lo.x + lean, hi.y, hi.z), new(lo.x + lean, hi.y, lo.z), side);
                F(new(hi.x, lo.y, lo.z), new(hi.x, lo.y, hi.z), new(hi.x + lean, hi.y, lo.z), new(hi.x + lean, hi.y, hi.z), side);
                F(new(lo.x + lean, hi.y, lo.z), new(hi.x + lean, hi.y, lo.z), new(lo.x + lean, hi.y, hi.z), new(hi.x + lean, hi.y, hi.z), new Rect(.995f, .995f, .004f, .004f));
                x += w + .001f; used = x + length / 2;
            }
            return b.Done(key, true);
        }

        // ---------------- placing ----------------
        internal static Transform Put(Transform parent, string name, Mesh mesh, Material m, Vector3 local, Quaternion? rot = null, Vector3? scale = null, bool collide = false, bool shadows = true)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = local; g.transform.localRotation = rot ?? Quaternion.identity; g.transform.localScale = scale ?? Vector3.one;
            g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
            if (!shadows) r.shadowCastingMode = ShadowCastingMode.Off;
            if (collide) { var c = g.AddComponent<BoxCollider>(); c.center = mesh.bounds.center; c.size = mesh.bounds.size; }
            return g.transform;
        }
        internal static Transform Box(Transform parent, string name, Vector3 local, Vector3 size, Material m, float radius = .01f, bool collide = true, Quaternion? rot = null, float puff = 0, bool shadows = true)
            => Put(parent, name, radius <= 0 ? ArchKit.Bevel(size, 0) : Rounded(size, radius, puff), m, local, rot, null, collide, shadows);
        internal static void Collider(Transform parent, Vector3 local, Vector3 size, Quaternion? rot = null)
        {
            var g = new GameObject("Collider"); g.transform.SetParent(parent, false); g.transform.localPosition = local; g.transform.localRotation = rot ?? Quaternion.identity;
            g.AddComponent<BoxCollider>().size = size;
        }
        internal static Light Lamp(Transform parent, Vector3 local, float lumen, float range, Color c, LightType type = LightType.Point, Vector3? aim = null, float angle = 70, bool shadows = false)
        {
            var l = ArchKit.Lamp(parent, local, lumen, range, c, type, aim, angle, shadows);
            return l;
        }
        internal static readonly Color Warm = new(1f, .76f, .52f), Candle = new(1f, .68f, .42f);

        // Merges every static mesh renderer under root by material (moving parts and anything under a `keep` transform stay).
        internal static int Combine(Transform root, System.Func<Transform, bool> keep)
        {
            var groups = new Dictionary<(Material, ShadowCastingMode), List<CombineInstance>>(); var done = new List<MeshRenderer>();
            var toLocal = root.worldToLocalMatrix;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || keep(r.transform)) continue; var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh || r.sharedMaterials.Length != 1) continue;
                var k = (r.sharedMaterial, r.shadowCastingMode); if (!groups.TryGetValue(k, out var list)) groups[k] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = f.sharedMesh, transform = toLocal * r.transform.localToWorldMatrix }); done.Add(r);
            }
            int made = 0;
            foreach (var kv in groups)
            {
                var mesh = new Mesh { name = "Office batch · " + (kv.Key.Item1 ? kv.Key.Item1.name : "?"), indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true); mesh.RecalculateBounds();
                var g = new GameObject(mesh.name); g.transform.SetParent(root, false);
                g.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = kv.Key.Item1; mr.shadowCastingMode = kv.Key.Item2; made++;
            }
            foreach (var r in done) { var f = r.GetComponent<MeshFilter>(); Object.Destroy(r); if (f) Object.Destroy(f); }
            return made;
        }
    }
}
