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
                if (kind == 4) return Apply(source, Finish.Silver);
            }

            if (sub is 2 or 3 or 4 or 5 or 6)
            {
                if (kind == 2 && sub == 6) return Apply(source, Finish.Apron);
                if (kind == 2 && sub == 4) return Apply(source, Finish.Turf);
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
            float tiling = finish switch { Finish.Marble => .48f, Finish.Stone => .75f, Finish.Water => .28f, Finish.Textile => 1.35f, Finish.Turf => .17f, Finish.Apron => .12f, _ => .32f };
            material.SetTexture("_BaseColorMap", maps.color);
            material.SetTextureScale("_BaseColorMap", Vector2.one * tiling);
            material.SetTexture("_NormalMap", maps.normal);
            material.SetTexture("_MaskMap", maps.mask);
            material.SetFloat("_NormalScale", finish == Finish.Water ? .48f : finish == Finish.Marble ? .29f : .6f);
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
                _ => Color.white
            };
            material.SetColor("_BaseColor", tint);
            HDMaterial.ValidateMaterial(material);
            materials.Add((source, finish), material);
            return material;
        }

        static Maps Generate(Finish finish)
        {
            const int size = 128;
            var heights = new float[size * size];
            var colors = new Color32[heights.Length];
            var masks = new Color32[heights.Length];
            var normals = new Color32[heights.Length];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                float u = (float)x / size, v = (float)y / size;
                float broad = Noise(x, y, 32, size, 11);
                float grit = Noise(x, y, 2, size, 31);
                float pores = Noise(x, y, 1, size, 71);
                float tint, roughness, metal = 0;
                switch (finish)
                {
                    case Finish.Asphalt:
                        tint = .115f + grit * .10f + broad * .085f;
                        roughness = .69f - Mathf.SmoothStep(0, .32f, broad) * .58f;
                        heights[i] = grit * .18f + pores * .13f;
                        break;
                    case Finish.Silver:
                        float brush = Noise(x, y, 1, size, 53) * .22f + Noise(0, y, 1, size, 13) * .78f;
                        tint = .46f + broad * .11f + brush * .075f;
                        roughness = .54f + brush * .12f;
                        metal = .21f;
                        heights[i] = brush * .09f;
                        break;
                    case Finish.Marble:
                        float vein = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(2f * Mathf.PI * (u + v * 2f + broad * .38f))), 7f);
                        tint = .82f - vein * .28f + grit * .04f;
                        roughness = .18f + vein * .13f;
                        heights[i] = grit * .025f;
                        break;
                    case Finish.Water:
                        float a = 2f * Mathf.PI * (u * 3f + v * 2f);
                        float b = 2f * Mathf.PI * (u * -2f + v * 5f);
                        heights[i] = Mathf.Sin(a + 1.8f * Mathf.Sin(b) + broad * 3f) * .56f + Mathf.Sin(b + broad * 2f) * .25f;
                        tint = .91f + broad * .09f;
                        roughness = .16f + broad * .10f;
                        break;
                    case Finish.Textile:
                        float weave = (1f + Mathf.Cos(u * Mathf.PI * 80f) * Mathf.Cos(v * Mathf.PI * 80f)) * .5f;
                        tint = .48f + grit * .07f + weave * .035f;
                        roughness = .86f;
                        heights[i] = weave * .04f + pores * .02f;
                        break;
                    case Finish.Turf:
                        tint = .15f + broad * .085f + grit * .065f;
                        roughness = .88f - broad * .08f;
                        heights[i] = grit * .17f + pores * .16f;
                        break;
                    case Finish.Sidewalk:
                        tint = .42f + broad * .16f + grit * .085f;
                        roughness = .73f + grit * .14f;
                        heights[i] = grit * .13f + pores * .13f;
                        break;
                    case Finish.Apron:
                        float wear = Noise(x, y, 16, size, 207) * .6f + broad * .4f;
                        tint = .30f + wear * .24f + grit * .07f;
                        roughness = .68f + wear * .16f;
                        heights[i] = grit * .13f + pores * .08f;
                        break;
                    default:
                        tint = .38f + broad * .14f + grit * .15f;
                        roughness = .46f + grit * .19f;
                        heights[i] = grit * .15f + pores * .11f;
                        break;
                }
                colors[i] = finish switch
                {
                    Finish.Textile => new Color(tint, tint * .91f, tint * .75f, 1),
                    Finish.Turf => new Color(tint * .65f, tint, tint * .47f, 1),
                    _ => new Color(tint * .98f, tint, tint * 1.035f, 1)
                };
                masks[i] = new Color(metal, 1, 1, 1 - roughness);
            }
            float Height(int x, int y) => heights[(y & (size - 1)) * size + (x & (size - 1))];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var n = new Vector3(Height(x - 1, y) - Height(x + 1, y),
                    Height(x, y - 1) - Height(x, y + 1), 1f).normalized;
                normals[y * size + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1);
            }
            Texture2D Upload(string label, Color32[] values, bool linear)
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, linear)
                { name = finish + " " + label, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
                texture.SetPixels32(values);
                texture.Apply(true, true);
                return texture;
            }
            return new Maps(Upload("color", colors, false), Upload("normal", normals, true), Upload("mask", masks, true));
        }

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
