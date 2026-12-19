// Real-world tower facades for the streamed skyline (Brickell, Downtown, Miami, Edgewater):
//   * curtain walls: floor slabs, aluminium mullions and vision glass, mapped in metres (Batches writes metric UV1:
//     U along the face, V = world height), so floors line up across every box of a tower and with the lit windows.
//     Glass is a dielectric (F0 4%), so it reads dark straight on and mirrors the sky at a glance, as real glass does.
//     Three types: a Brickell condo (white slab edges, blue-green glass), a glass office (dark spandrel glass) and a
//     Downtown aluminium tower (silver spandrels).
//   * cladding: white architectural concrete or brushed aluminium for podiums, crowns and fins (was black metal).
//   * lit rooms: warm, neutral and cool interiors (no neon), on the facade's floor and bay grid, dimmed by day.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal static class TowerFacades
    {
        internal sealed class Look
        {
            internal Material curtain, cladding;
            internal float floor, spandrel, bay, litShare;
        }

        // floor height, spandrel (slab band) height, pane width, panes per lit room, glass, spandrel, mullion colours
        struct Spec
        {
            public float floor, spandrel, pane; public int panesPerRoom;
            public Color glass, band, mullion; public float bandSmooth, bandMetal, mullionMetal;
        }

        static readonly Spec[] Specs =
        {
            // 0 Brickell condo: 3.2 m floors, white concrete slab edges, 1.5 m blue-green panes
            new Spec { floor = 3.2f, spandrel = .55f, pane = 1.5f, panesPerRoom = 2, glass = new Color(.17f, .25f, .27f), band = new Color(.86f, .85f, .82f), mullion = new Color(.70f, .71f, .72f), bandSmooth = .35f, bandMetal = 0, mullionMetal = .9f },
            // 1 glass office: 4 m floors, dark spandrel glass, 1.5 m panes
            new Spec { floor = 4f, spandrel = 1.1f, pane = 1.5f, panesPerRoom = 2, glass = new Color(.15f, .20f, .25f), band = new Color(.10f, .12f, .14f), mullion = new Color(.30f, .31f, .33f), bandSmooth = .9f, bandMetal = 0, mullionMetal = .9f },
            // 2 Downtown aluminium: 3.6 m floors, silver spandrels, 1.2 m panes
            new Spec { floor = 3.6f, spandrel = .8f, pane = 1.2f, panesPerRoom = 3, glass = new Color(.13f, .18f, .21f), band = new Color(.62f, .63f, .65f), mullion = new Color(.55f, .56f, .58f), bandSmooth = .55f, bandMetal = .85f, mullionMetal = .9f },
        };

        static readonly Look[] looks = new Look[Specs.Length * 2];
        static Material[] rooms;
        static readonly Dictionary<Material, Color> roomBase = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { System.Array.Clear(looks, 0, looks.Length); rooms = null; roomBase.Clear(); }

        /// <summary>The facade for a tower, or null for districts that keep their own (Overtown, Little Havana, the port).</summary>
        internal static Look For(Megacity.Tower t, WorldAssets a)
        {
            if (t.zone is 3 or 5 or 6 || !a || !a.towerGlass) return null;
            int type = t.zone switch
            {
                1 => t.seed % 5 < 3 ? 0 : 1,          // Brickell: mostly condos, some offices
                2 => t.seed % 3 == 0 ? 1 : 2,         // Downtown: aluminium and glass offices
                _ => t.seed % 2 == 0 ? 0 : 2,
            };
            int finish = type == 0 ? 0 : 1;            // white concrete for condos, aluminium otherwise
            int key = type * 2 + finish;
            if (looks[key] != null) return looks[key];
            var s = Specs[type];
            var look = new Look { curtain = Curtain(a.towerGlass, type, s), cladding = Cladding(a.towerGlass, finish), floor = s.floor, spandrel = s.spandrel, bay = s.pane * s.panesPerRoom, litShare = type == 1 ? .42f : .36f };
            return looks[key] = look;
        }

        /// <summary>Interior light for a lit room: mostly warm, some neutral, a few cool or TV-blue.</summary>
        internal static Material Room(WorldAssets a, System.Random rng)
        {
            if (rooms == null)
            {
                var src = a.storePanel ? a.storePanel : a.neonCyan;
                Color[] tones = { new(1f, .70f, .42f), new(1f, .80f, .58f), new(1f, .90f, .76f), new(.86f, .92f, 1f), new(.50f, .62f, 1f) };
                rooms = new Material[tones.Length];
                for (int i = 0; i < tones.Length; i++)
                {
                    var m = new Material(src) { name = "Lit room " + i, enableInstancing = true };
                    var c = tones[i] * 2.6f; c.a = 1;
                    m.SetColor("_UnlitColor", c);
                    rooms[i] = m;
                    roomBase[m] = c;
                }
            }
            double r = rng.NextDouble();
            return rooms[r < .38 ? 0 : r < .66 ? 1 : r < .84 ? 2 : r < .95 ? 3 : 4];
        }

        /// <summary>True for the room materials (their brightness follows the time of day).</summary>
        internal static bool IsRoom(Material m, out Color baseColor) => roomBase.TryGetValue(m, out baseColor);

        /// <summary>How bright interiors read from outside: full at night, faint behind daylit glass.</summary>
        internal static float RoomGain => Mathf.Lerp(.1f, 1f, WorldTimeManager.NightWeight);

        static Material Cladding(Material src, int finish)
        {
            var m = new Material(src) { name = finish == 0 ? "Facade · white concrete" : "Facade · brushed aluminium" };
            foreach (var p in new[] { "_BaseColorMap", "_MaskMap", "_NormalMap" }) if (m.HasProperty(p)) m.SetTexture(p, null);
            m.SetColor("_BaseColor", finish == 0 ? new Color(.80f, .79f, .76f) : new Color(.64f, .65f, .67f));
            m.SetFloat("_Metallic", finish == 0 ? 0 : .8f);
            m.SetFloat("_Smoothness", finish == 0 ? .3f : .55f);
            HDMaterial.ValidateMaterial(m);
            return m;
        }

        static Material Curtain(Material src, int type, Spec s)
        {
            const int W = 512, H = 512;
            float tileW = s.pane * 4, tileH = s.floor * 2;                 // four panes by two floors per tile
            var col = new Color32[W * H]; var mask = new Color32[W * H]; var height = new float[W * H];
            var rng = new System.Random(7100 + type);
            int panes = 4, floors = 2;
            var paneTint = new float[panes, floors]; var blind = new float[panes, floors];
            for (int f = 0; f < floors; f++) for (int p = 0; p < panes; p++)
            { paneTint[p, f] = (float)rng.NextDouble(); blind[p, f] = rng.NextDouble() < .35 ? .4f + (float)rng.NextDouble() * .5f : 0; }
            for (int y = 0; y < H; y++)
            {
                float my = (y + .5f) / H * tileH; int f = Mathf.Min(floors - 1, (int)(my / s.floor)); float fy = my - f * s.floor;
                for (int x = 0; x < W; x++)
                {
                    float mx = (x + .5f) / W * tileW; int p = Mathf.Min(panes - 1, (int)(mx / s.pane)); float fx = mx - p * s.pane;
                    int i = y * W + x;
                    float edgeX = Mathf.Min(fx, s.pane - fx);
                    bool band = fy < s.spandrel;
                    bool mullion = edgeX < .035f;
                    bool transom = !band && Mathf.Abs(fy - s.spandrel) < .03f;
                    Color c; float smooth, metal, h;
                    if (mullion || transom) { c = s.mullion; smooth = .6f; metal = s.mullionMetal; h = 1f; }
                    else if (band)
                    {
                        c = s.band * (.96f + .04f * Mathf.PerlinNoise(mx * .8f, my * .8f + type));
                        smooth = s.bandSmooth; metal = s.bandMetal; h = type == 0 ? .9f : .55f;
                        if (type == 0 && fy < .06f) { c *= .8f; h = .8f; }          // shadow line under the slab nose
                    }
                    else
                    {
                        // vision glass: each pane its own reflectance tint; behind some, pale blinds part-drawn
                        float v = (fy - s.spandrel) / (s.floor - s.spandrel);
                        c = s.glass * (.9f + .2f * paneTint[p, f]);
                        if (blind[p, f] > 0 && v > 1 - blind[p, f]) c = Color.Lerp(c, new Color(.42f, .41f, .38f), .35f);
                        smooth = .96f; metal = 0; h = .5f;
                    }
                    col[i] = (Color32)new Color(c.r, c.g, c.b, 1);
                    mask[i] = new Color32((byte)(metal * 255), 255, 0, (byte)(smooth * 255));
                    height[i] = h;
                }
            }
            var normal = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float Hh(int xx, int yy) => height[((yy + H) % H) * W + ((xx + W) % W)];
                var n = new Vector3((Hh(x - 1, y) - Hh(x + 1, y)) * 1.4f, (Hh(x, y - 1) - Hh(x, y + 1)) * 1.4f, 1).normalized;
                normal[y * W + x] = new Color32((byte)((n.x * .5f + .5f) * 255), (byte)((n.y * .5f + .5f) * 255), (byte)((n.z * .5f + .5f) * 255), 255);
            }
            Texture2D Tex(string label, Color32[] px, bool linear)
            {
                var t = new Texture2D(W, H, TextureFormat.RGBA32, true, linear) { name = $"Curtain wall {type} {label}", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
                t.SetPixels32(px); t.Apply(true, true); return t;
            }
            var m = new Material(src) { name = "Facade · curtain wall " + type };
            m.SetTexture("_BaseColorMap", Tex("colour", col, false));
            m.SetTexture("_MaskMap", Tex("mask", mask, true));
            m.SetTexture("_NormalMap", Tex("normal", normal, true));
            m.SetFloat("_NormalScale", .8f);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1);
            m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1);
            m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
            // metric UV1: one tile = four panes by two floors
            m.SetFloat("_UVBase", 1); m.SetVector("_UVMappingMask", new Vector4(0, 1, 0, 0));
            m.SetTextureScale("_BaseColorMap", new Vector2(1 / tileW, 1 / tileH));
            m.SetTextureOffset("_BaseColorMap", Vector2.zero);
            HDMaterial.ValidateMaterial(m);
            m.SetVector("_UVMappingMask", new Vector4(0, 1, 0, 0));
            return m;
        }
    }
}
