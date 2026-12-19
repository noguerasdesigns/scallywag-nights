using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    // Shared finishes owned by one scene. Existing colliders retain their source mesh.
    internal sealed class CityFinishes : IDisposable
    {
        enum Finish { Asphalt, Silver, Stone, Marble, Water, Textile, Turf, Sidewalk, Apron }
        readonly Dictionary<Finish, Maps> textures = new();
        readonly Dictionary<(Material, Finish), Material> materials = new();
        readonly struct Maps
        {
            internal readonly Texture2D color, normal, mask;
            internal Maps(Texture2D color, Texture2D normal, Texture2D mask)
            { this.color = color; this.normal = normal; this.mask = mask; }
        }

        internal Material Street(Material source, int kind, int sub)
        {
            if (!source) return source;
            if (sub == 1)
            {
                if (kind == 2) return Apply(source, Finish.Turf);
                if (kind == 3) return Apply(source, Finish.Asphalt);
                if (kind == 4) return Apply(source, Finish.Sidewalk);   // Brickell: real concrete flags, not brushed metal
            }

            if (sub is 2 or 3 or 4 or 5 or 6)
            {
                if (kind == 2 && sub == 6) return Apply(source, Finish.Apron);
                if (kind == 2 && sub == 4) return Apply(source, Finish.Turf);
                if (kind == 2) return Apply(source, Finish.Apron);      // vacant lots and yards: broken concrete and dirt, not a flat colour
                if (kind == 3) return Apply(source, Finish.Asphalt);
                if (kind == 4) return Apply(source, Finish.Sidewalk);
            }
            return source;
        }

        internal Material Deck(string name, WorldAssets assets)
        {
            return name switch
            {
                "TW_DECK" => Apply(assets.concrete, Finish.Stone),
                "TW_CUSHION" or "TW_UMB" => Apply(assets.concrete, Finish.Textile),
                "TW_MARBLE" => Apply(assets.concrete, Finish.Marble),
                "TW_STEEL" or "TW_RAIL" => Apply(assets.storeTrim, Finish.Silver),
                "POOL_WATER" => Apply(assets.storeGlass, Finish.Water),
                _ => null
            };
        }

        Material Apply(Material source, Finish finish)
        {
            if (!source || !source.HasProperty("_NormalMap")) return source;
            if (materials.TryGetValue((source, finish), out var material)) return material;
            if (!textures.TryGetValue(finish, out var maps)) textures[finish] = maps = Generate(finish);
            material = new Material(source) { name = source.name + " · " + finish };
            float tiling = finish switch { Finish.Marble => .48f, Finish.Stone => .75f, Finish.Water => .28f, Finish.Textile => 1.35f, Finish.Turf => .07f, Finish.Apron => .05f, Finish.Asphalt => .085f, Finish.Sidewalk => .25f, _ => .32f };   // metres: asphalt 12 m, flags 4 m
            material.SetTexture("_BaseColorMap", maps.color);
            material.SetTextureScale("_BaseColorMap", Vector2.one * tiling);
            material.SetTexture("_NormalMap", maps.normal);
            material.SetTexture("_MaskMap", maps.mask);
            material.SetFloat("_NormalScale", finish == Finish.Water ? .48f : finish == Finish.Marble ? .29f : finish is Finish.Asphalt or Finish.Sidewalk ? 1f : .6f);
            material.SetFloat("_MetallicRemapMin", 0);
            material.SetFloat("_MetallicRemapMax", 1);
            material.SetFloat("_SmoothnessRemapMin", 0);
            material.SetFloat("_SmoothnessRemapMax", 1);
            var tint = finish switch
            {
                Finish.Water => new Color(.19f, .49f, .57f, .38f),
                Finish.Asphalt => source.GetColor("_BaseColor"),
                Finish.Sidewalk when source.name.EndsWith("z3") => new Color(.87f, .83f, .76f),
                Finish.Sidewalk when source.name.EndsWith("z5") => new Color(.98f, .91f, .82f),
                Finish.Sidewalk when source.name.EndsWith("z6") => new Color(.82f, .88f, .89f),
                Finish.Sidewalk when source.name.EndsWith("z1") => new Color(.95f, .94f, .92f),
                Finish.Apron => new Color(.78f, .74f, .70f),
                _ => Color.white
            };
            material.SetColor("_BaseColor", tint);
            HDMaterial.ValidateMaterial(material);
            materials.Add((source, finish), material);
            return material;
        }

        // Street surfaces at 512 px over several metres, so the repeat is not visible from the street:
        // asphalt with aggregate, patched seams, cracks, oil stains and standing water after rain (mirror-smooth puddles,
        // darker wet ground around them); concrete sidewalk flags with joints, per-slab colour, chewing-gum spots and damp.
        static Maps Generate(Finish finish)
        {
            int size = finish is Finish.Asphalt or Finish.Sidewalk or Finish.Turf or Finish.Apron ? 512 : 256;
            var heights = new float[size * size];
            var colors = new Color32[heights.Length];
            var masks = new Color32[heights.Length];
            var normals = new Color32[heights.Length];
            float Fbm(int x, int y, int step, int oct, uint seed) { float s = 0, a = .5f, n = 0; for (int o = 0; o < oct && step >= 1; o++) { s += Noise(x, y, step, size, seed + (uint)o * 101) * a; n += a; a *= .5f; step /= 2; } return s / n; }
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                float u = (float)x / size, v = (float)y / size;
                float broad = Fbm(x, y, size / 4, 3, 11);
                float grit = Noise(x, y, 2, size, 31) * .6f + Noise(x, y, 1, size, 37) * .4f;
                float pores = Noise(x, y, 1, size, 71);
                float tint, roughness, metal = 0; float r = 1, g = 1, b = 1;
                switch (finish)
                {
                    case Finish.Asphalt:
                    {
                        float stones = Mathf.Pow(Noise(x, y, 3, size, 91), 3f);                     // light aggregate chips
                        float puddleField = Fbm(x, y, size / 4, 4, 404);
                        float puddle = Edge(.70f, .74f, puddleField);                    // standing water (a few, in the dips)
                        float damp = Edge(.62f, .72f, puddleField);                      // wet halo round it
                        float crackField = Fbm(x, y, size / 8, 3, 515);
                        float crack = Mathf.Clamp01(1f - Mathf.Abs(crackField - .5f) / .006f) * Edge(.45f, .7f, Fbm(x, y, size / 4, 2, 77));
                        float oil = Edge(.70f, .78f, Fbm(x, y, size / 16, 3, 616));
                        float patch = Edge(.72f, .74f, Noise(x, y, size / 8, size, 818));  // patched repair squares
                        tint = .24f + grit * .07f + stones * .10f + broad * .06f + patch * .03f;   // aged asphalt reads mid-grey in daylight
                        tint *= 1f - .45f * damp - .25f * oil; tint *= 1f - .65f * crack;
                        roughness = Mathf.Lerp(.78f - broad * .12f, .32f, damp);
                        roughness = Mathf.Lerp(roughness, .03f, puddle); roughness = Mathf.Lerp(roughness, .25f, oil * (1 - puddle)); roughness = Mathf.Max(roughness, crack * .9f);
                        heights[i] = (grit * .22f + stones * .25f + pores * .1f) * (1f - puddle * .9f) - crack * .6f;
                        r = .98f; b = 1.03f;
                        break;
                    }
                    case Finish.Silver:
                    {
                        float brush = Noise(x, y, 1, size, 53) * .22f + Noise(0, y, 1, size, 13) * .78f;
                        tint = .46f + broad * .11f + brush * .075f; roughness = .54f + brush * .12f; metal = .21f; heights[i] = brush * .09f;
                        break;
                    }
                    case Finish.Marble:
                    {
                        float vein = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(2f * Mathf.PI * (u + v * 2f + broad * .38f))), 7f);
                        tint = .82f - vein * .28f + grit * .04f; roughness = .18f + vein * .13f; heights[i] = grit * .025f;
                        break;
                    }
                    case Finish.Water:
                    {
                        float a = 2f * Mathf.PI * (u * 3f + v * 2f), c = 2f * Mathf.PI * (u * -2f + v * 5f);
                        heights[i] = Mathf.Sin(a + 1.8f * Mathf.Sin(c) + broad * 3f) * .56f + Mathf.Sin(c + broad * 2f) * .25f;
                        tint = .91f + broad * .09f; roughness = .16f + broad * .10f;
                        break;
                    }
                    case Finish.Textile:
                    {
                        float weave = (1f + Mathf.Cos(u * Mathf.PI * 80f) * Mathf.Cos(v * Mathf.PI * 80f)) * .5f;
                        tint = .48f + grit * .07f + weave * .035f; roughness = .86f; heights[i] = weave * .04f + pores * .02f;
                        r = 1; g = .91f; b = .75f;
                        break;
                    }
                    case Finish.Turf:
                    {
                        float blades = Noise(x, y, 1, size, 141) * .5f + Noise(x, y, 2, size, 151) * .5f;
                        float bare = Edge(.74f, .84f, Fbm(x, y, size / 8, 3, 161));      // the odd worn patch
                        float stripe = Mathf.Repeat(u * 12f, 1f) < .5f ? 1.025f : .975f;             // faint mowing stripes, ~1.2 m
                        tint = (.86f + broad * .18f + blades * .16f) * stripe;
                        roughness = Mathf.Lerp(.82f, .7f, bare);
                        heights[i] = blades * .3f + pores * .1f;
                        // kept St Augustine lawn ~ sRGB (.22 .33 .12); bare earth (.46 .41 .32)
                        r = Mathf.Lerp(.22f, .46f, bare); g = Mathf.Lerp(.33f, .41f, bare); b = Mathf.Lerp(.12f, .32f, bare);
                        break;
                    }
                    case Finish.Sidewalk:
                    {
                        const int slabs = 4;                                                     // 4 x 4 flags per tile (1 m flags at 4 m tiling)
                        float fu = u * slabs, fv = v * slabs; int su = (int)fu, sv = (int)fv;
                        float du = Mathf.Min(fu - su, 1 - (fu - su)), dv = Mathf.Min(fv - sv, 1 - (fv - sv));
                        float joint = 1f - Edge(.008f, .022f, Mathf.Min(du, dv));
                        float slab = Noise(su * 7, sv * 13, 1, 4096, 222);                      // each flag its own pour
                        float gum = Mathf.Pow(Noise(x, y, 2, size, 333), 14f) > .35f ? 1f : 0f;
                        float damp = Edge(.6f, .7f, Fbm(x, y, size / 4, 3, 444));
                        tint = (.56f + slab * .08f + broad * .07f + grit * .05f) * (1f - joint * .4f) * (1f - gum * .3f) * (1f - damp * .25f);
                        roughness = Mathf.Lerp(.78f + grit * .1f, .4f, damp); roughness = Mathf.Max(roughness, joint * .9f);
                        heights[i] = grit * .12f + pores * .1f - joint * .5f + gum * .1f;
                        b = 1.02f;
                        break;
                    }
                    case Finish.Apron:
                    {
                        float wear = Noise(x, y, 16, size, 207) * .6f + broad * .4f;
                        tint = .42f + wear * .2f + grit * .06f; roughness = .68f + wear * .16f; heights[i] = grit * .13f + pores * .08f;
                        break;
                    }
                    default:
                        tint = .38f + broad * .14f + grit * .15f; roughness = .46f + grit * .19f; heights[i] = grit * .15f + pores * .11f;
                        break;
                }
                colors[i] = new Color(Mathf.Clamp01(tint * r), Mathf.Clamp01(tint * g), Mathf.Clamp01(tint * b), 1);
                masks[i] = new Color(metal, 1, 1, 1 - Mathf.Clamp01(roughness));
            }
            float Height(int x, int y) => heights[((y % size + size) % size) * size + ((x % size + size) % size)];
            float strength = size >= 512 ? 2.2f : 1f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var n = new Vector3((Height(x - 1, y) - Height(x + 1, y)) * strength, (Height(x, y - 1) - Height(x, y + 1)) * strength, 1f).normalized;
                normals[y * size + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1);
            }
            Texture2D Upload(string label, Color32[] values, bool linear)
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, linear)
                { name = finish + " " + label, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 16 };
                texture.SetPixels32(values);
                texture.Apply(true, true);
                return texture;
            }
            return new Maps(Upload("color", colors, false), Upload("normal", normals, true), Upload("mask", masks, true));
        }

        // A soft threshold, as the shader smoothstep(e0, e1, x): 0 below e0, 1 above e1. (Mathf.SmoothStep(a, b, t) is an
        // interpolation from a to b, not a threshold: used as one, every mask here came out a near-constant, so lawns were
        // all bare earth and every street and flag was uniformly wet and dark.)
        static float Edge(float e0, float e1, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(e0, e1, x));

        static float Noise(int x, int y, int step, int size, uint seed)
        {
            uint Grid(int a, int b)
            {
                unchecked
                {
                    uint h = (uint)((a & (size - 1)) * 73856093 ^ (b & (size - 1)) * 19349663) + seed;
                    h = (h ^ (h >> 16)) * 0x7feb352d;
                    return (h ^ (h >> 15)) & 65535;
                }
            }
            int left = x / step * step, bottom = y / step * step;
            float u = Mathf.SmoothStep(0, 1, (float)(x - left) / step);
            float v = Mathf.SmoothStep(0, 1, (float)(y - bottom) / step);
            return Mathf.Lerp(Mathf.Lerp(Grid(left, bottom), Grid(left + step, bottom), u),
                Mathf.Lerp(Grid(left, bottom + step), Grid(left + step, bottom + step), u), v) / 65535f;
        }

        public void Dispose()
        {
            foreach (var material in materials.Values) UnityEngine.Object.Destroy(material);
            foreach (var map in textures.Values)
            {
                UnityEngine.Object.Destroy(map.color);
                UnityEngine.Object.Destroy(map.normal);
                UnityEngine.Object.Destroy(map.mask);
            }
        }
    }
}
