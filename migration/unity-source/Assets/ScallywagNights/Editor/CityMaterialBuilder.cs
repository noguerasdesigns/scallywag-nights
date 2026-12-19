// Generates the city's textures and HDRP materials and the assets the runtime needs:
//  * facades: four building styles x two lighting variants, each with base colour, lit-window emission,
//    a mask map (reflective glass, matte wall) and a normal map (recessed windows), tinted per district;
//  * ground floors: shopfronts with painted signs (commercial districts), houses (Overtown, Little Havana),
//    police-blue industrial fronts (the port);
//  * asphalt, concrete flags, ground, rippled water, neon, lamps, palms, signals, car paint.
// Colours follow the Three.js game's district palette (DISTRICT_ROOFS, districtLand, etc.).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.World;

namespace ScallywagNights.EditorTools
{
    public static class CityMaterialBuilder
    {
        const string Gen = "Assets/ScallywagNights/Generated";
        const string Tex = Gen + "/Textures";
        const string Mat = Gen + "/Materials";

        // Wall tint per district: 0 Miami, 1 Brickell, 2 Downtown, 3 Overtown, 4 Edgewater, 5 Little Havana, 6 Port.
        static readonly Color[] ZoneWall = {
            new Color(0.82f, 0.82f, 0.84f), new Color(0.9f, 0.93f, 0.97f), new Color(0.74f, 0.76f, 0.8f), new Color(0.66f, 0.56f, 0.48f),
            new Color(0.8f, 0.92f, 0.92f), new Color(0.98f, 0.82f, 0.7f), new Color(0.6f, 0.63f, 0.68f) };
        static readonly int[] RoofHex = { 0x8f9198, 0xb9bcc2, 0x8f9198, 0x5a5650, 0xd6d8da, 0xa5553a, 0x6a7078 };
        static readonly Color[] Neon = { Hex(0x00f0ff), Hex(0xff2bd6), Hex(0xfcee0a), Hex(0x39ff88), Hex(0xff8a1e) };
        static readonly float[] RoadWear = { 0.5f, 0.15f, 0.45f, 1f, 0.2f, 0.8f, 0.6f };
        const float WindowNits = 2.2f;

        static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

        [MenuItem("Scallywag Nights/Setup/City Materials")]
        public static string Build()
        {
            Directory.CreateDirectory(Tex); Directory.CreateDirectory(Mat); Directory.CreateDirectory("Assets/ScallywagNights/Resources");
            var cm = AssetDatabase.LoadAssetAtPath<CityMaterials>("Assets/ScallywagNights/Resources/CityMaterials.asset");
            if (cm == null) { cm = ScriptableObject.CreateInstance<CityMaterials>(); AssetDatabase.CreateAsset(cm, "Assets/ScallywagNights/Resources/CityMaterials.asset"); }
            cm.walls = new Material[64]; cm.groundFloors = new Material[7];

            for (int style = 0; style < 4; style++) for (int v = 0; v < 2; v++)
            {
                var f = Facade(style, v);
                for (int z = 0; z < 7; z++)
                {
                    var tint = ZoneWall[z] * (v == 1 ? 0.9f : 1f); tint.a = 1;
                    float nits = WindowNits * (z == 6 ? 0.5f : z == 3 ? 0.6f : 1f);
                    cm.walls[style * 16 + v * 8 + z] = Lit($"Wall_s{style}_v{v}_z{z}", tint, f.b, null, 1f, 1f, 1 / 24f, 0, f.m, f.n);
                }
            }
            // Lit windows are a procedural overlay, one material per style (same bays and window boxes as the textures).
            cm.wallGlow = new Material[4];
            var glow = Shader.Find("ScallywagNights/WindowGlow");
            float[] bays = { 3f, 1.5f, 2f, 4f }, rooms = { 1, 2, 3, 1 };
            Vector4[] wins = { new Vector4(0.8f, 2.2f, 0.95f, 2.4f), new Vector4(0.05f, 1.45f, 0.8f, 2.95f), new Vector4(0.08f, 1.92f, 1.0f, 2.35f), new Vector4(0.3f, 3.7f, 0.18f, 2.6f) };
            for (int style = 0; style < 4 && glow != null; style++)
            {
                var path = $"{Mat}/WindowGlow_s{style}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(glow); AssetDatabase.CreateAsset(m, path); }
                m.shader = glow; m.SetFloat("_Bay", bays[style]); m.SetVector("_Win", wins[style]); m.SetFloat("_Room", rooms[style]); m.SetFloat("_Gain", WindowNits * 1.1f); m.renderQueue = 2980;
                EditorUtility.SetDirty(m); cm.wallGlow[style] = m;
            }
            var shop = Ground(0); var house = Ground(1); var depot = Ground(2);
            for (int z = 0; z < 7; z++)
            {
                var g = z == 6 ? depot : z == 3 || z == 5 ? house : shop;
                var m = Lit($"Ground_z{z}", ZoneWall[z], g.b, g.e, 1f, 1f, 1f, z == 3 ? 2.5f : 5f, g.m, g.n);
                m.SetTextureScale("_BaseColorMap", new Vector2(0.25f, 1)); m.SetTextureScale("_EmissiveColorMap", new Vector2(0.25f, 1));
                cm.groundFloors[z] = m;
            }
            var asphalt = Noise("Asphalt", 512, new Color(0.045f, 0.045f, 0.05f), new Color(0.1f, 0.1f, 0.105f), 3);
            var asphaltN = NormalFromNoise("Asphalt_N", 512, 0.9f, 0.012f);
            var flags = Flags("SidewalkFlags", 512); var flagsN = FlagsNormal("SidewalkFlags_N", 512);
            var grass = Noise("Ground", 512, new Color(0.05f, 0.075f, 0.04f), new Color(0.13f, 0.14f, 0.09f), 5);
            var apron = Flags("PortApron", 512, 0.2f);
            var lawn = Lawn("Lawn", 512); var lawnN = NormalFromNoise("Lawn_N", 512, 0.85f, 0.02f);
            for (int z = 0; z < 7; z++)
            {
                float wear = RoadWear[z];
                cm.roads[z] = Lit($"Road_z{z}", Color.Lerp(new Color(0.85f, 0.85f, 0.88f), new Color(1.1f, 1.05f, 1f), wear), asphalt, null, 0.55f - wear * 0.25f, 0, 1 / 8f, 0, null, asphaltN);
                cm.sidewalks[z] = Lit($"Sidewalk_z{z}", new Color(0.64f, 0.66f, 0.69f), null, null, 0.37f, 0.22f, 1, 0);
                if (z == 1 || z == 4 || z == 2 || z == 0) { cm.land[z] = Lit($"Land_z{z}", new Color(1.25f, 1.35f, 1.1f), lawn, null, 0.22f, 0, 1 / 6f, 0, null, lawnN); continue; }
                cm.land[z] = z == 6 ? Lit("Land_z6", new Color(0.5f, 0.51f, 0.53f), apron, null, 0.25f, 0, 1 / 30f, 0)
                    : Lit($"Land_z{z}", z == 3 || z == 5 ? new Color(0.9f, 0.85f, 0.75f) : new Color(0.5f, 0.52f, 0.54f), z == 3 || z == 5 ? grass : flags, null, 0.25f, 0, z == 3 || z == 5 ? 1 / 20f : 1 / 9f, 0, null, z == 3 || z == 5 ? null : flagsN);
                cm.roofs[z] = Lit($"Roof_z{z}", Hex(RoofHex[z]) * 0.5f, null, null, 0.25f, 0, 1, 0);
            }
            cm.markings = Lit("Markings", new Color(0.8f, 0.78f, 0.66f), null, null, 0.4f, 0, 1, 0.15f);
            var waterN = NormalFromNoise("Water_N", 512, 0.05f, 0.06f);
            cm.bayWater = Lit("BayWater", new Color(0.012f, 0.028f, 0.045f), null, null, 0.93f, 0.2f, 1 / 14f, 0, null, waterN);
            cm.riverWater = Lit("RiverWater", new Color(0.016f, 0.03f, 0.036f), null, null, 0.92f, 0.2f, 1 / 10f, 0, null, waterN);
            for (int i = 0; i < 5; i++) cm.neon[i] = Unlit($"Neon_{i}", Neon[i] * 5f);
            cm.fallback = Lit("Fallback", new Color(0.5f, 0.5f, 0.55f), null, null, 0.3f, 0, 1, 0);
            WorldKit();
            EditorUtility.SetDirty(cm); AssetDatabase.SaveAssets();
            return "city materials ok";
        }

        // Street furniture meshes, car paint and the shared world assets.
        static void WorldKit()
        {
            var wa = AssetDatabase.LoadAssetAtPath<WorldAssets>("Assets/ScallywagNights/Resources/WorldAssets.asset");
            if (wa == null) { wa = ScriptableObject.CreateInstance<WorldAssets>(); AssetDatabase.CreateAsset(wa, "Assets/ScallywagNights/Resources/WorldAssets.asset"); }
            wa.lampPole = Boxes("LampPole", new[] { (new Vector3(0, 4.1f, 0), new Vector3(0.16f, 8.2f, 0.16f)), (new Vector3(0, 8.15f, 1.1f), new Vector3(0.1f, 0.1f, 2.4f)) });
            wa.lampHead = Boxes("LampHead", new[] { (new Vector3(0, 8.07f, 1.9f), new Vector3(0.42f, 0.07f, 1.1f)) });
            wa.signalPole = Boxes("SignalPole", new[] { (new Vector3(0, 3.1f, 0), new Vector3(0.18f, 6.2f, 0.18f)), (new Vector3(0, 6.1f, 2.6f), new Vector3(0.12f, 0.12f, 5.2f)), (new Vector3(0, 5.55f, 4.9f), new Vector3(0.34f, 1.0f, 0.3f)) });
            wa.cube = Boxes("UnitCube", new[] { (Vector3.zero, Vector3.one) });
            wa.lampPoleMat = Inst(Lit("LampPole", new Color(0.1f, 0.11f, 0.12f), null, null, 0.5f, 0.7f, 1, 0));
            wa.lampHeadMat = Inst(Lit("LampHead", new Color(1f, 0.95f, 0.85f), null, null, 0.5f, 0, 1, 30f));
            wa.signalRed = Inst(Unlit("SignalRed", new Color(1f, 0.08f, 0.05f) * 6f)); wa.signalAmber = Inst(Unlit("SignalAmber", new Color(1f, 0.6f, 0.05f) * 6f));
            wa.signalGreen = Inst(Unlit("SignalGreen", new Color(0.1f, 1f, 0.45f) * 6f)); wa.signalOff = Inst(Lit("SignalOff", new Color(0.03f, 0.03f, 0.03f), null, null, 0.4f, 0, 1, 0));
            wa.palm = Palm(); wa.palmTrunk = Inst(Lit("PalmTrunk", new Color(0.22f, 0.17f, 0.12f), null, null, 0.15f, 0, 1, 0));
            wa.palmFrond = Inst(Lit("PalmFrond", new Color(0.06f, 0.16f, 0.05f), null, null, 0.35f, 0, 1, 0, null, null, true));
            wa.palmFrond.SetFloat("_AlphaCutoffEnable", 1f);
            HDMaterial.ValidateMaterial(wa.palmFrond);
            Color[] paints = { Hex(0xe8e8ea), Hex(0x15171c), Hex(0x1d5fbf), Hex(0xb3122e), Hex(0xf07a14), Hex(0x15a050), Hex(0x6b2fb3), Hex(0x8a8d93), Hex(0x0a8f8f), Hex(0x3a3d44) };
            wa.carLiveries = new Material[paints.Length];
            for (int i = 0; i < paints.Length; i++) wa.carLiveries[i] = Coat(Lit("CarPaint_" + i, paints[i], null, null, 0.88f, 0.6f, 1, 0));
            wa.policeLivery = Coat(Lit("CarPaint_Police", new Color(0.92f, 0.94f, 0.97f), null, null, 0.9f, 0.4f, 1, 0));
            wa.cabLivery = Coat(Lit("CarPaint_Uzer", Hex(0xf2c200), null, null, 0.9f, 0.45f, 1, 0));
            wa.glassOpaque = Lit("CarGlass_Opaque", new Color(0.03f, 0.04f, 0.055f), null, null, 0.95f, 0.75f, 1, 0);   // tinted, never see-through
            wa.headlight = Unlit("Headlight", new Color(1f, 0.96f, 0.85f) * 7f); wa.taillight = Unlit("Taillight", new Color(1f, 0.05f, 0.03f) * 3.5f);
            wa.hoverGlow = Unlit("HoverGlow", new Color(0.2f, 0.85f, 1f) * 0.9f);
            // Walk-in stores: clear shopfront glass, polished floor, ceiling, trim, light panels, wall colours and goods.
            wa.hologram = Additive("Hologram", new Color(0.25f, 0.65f, 1f, 0.55f) * 3f);
            wa.beam = Additive("ObjectiveBeam", new Color(1f, 0.75f, 0.15f, 0.35f) * 2f);
            wa.storeGlass = Glass("StoreGlass");
            wa.storeFloor = Lit("StoreFloor", new Color(0.55f, 0.53f, 0.5f), Flags("StoreTiles", 512, 0.8f), null, 0.75f, 0, 1 / 1.2f, 0);
            wa.storeCeiling = Lit("StoreCeiling", new Color(0.85f, 0.85f, 0.83f), null, null, 0.2f, 0, 1, 0);
            wa.storeTrim = Lit("StoreTrim", new Color(0.12f, 0.12f, 0.13f), null, null, 0.6f, 0.85f, 1, 0);
            wa.storePanel = Inst(Unlit("StoreLightPanel", new Color(1f, 0.96f, 0.9f) * 2.5f));
            int[] wallHex = { 0x293139, 0x60736e, 0x8b594b, 0x26354b, 0x4a314b, 0x857549, 0x6cb7b1, 0xb5547d, 0xe0d5b3, 0x181d24 };   // the original storeAssets palette
            wa.storeWalls = new Material[wallHex.Length]; for (int i = 0; i < wallHex.Length; i++) wa.storeWalls[i] = Lit("StoreWall_" + i, Hex(wallHex[i]), null, null, 0.35f, 0.05f, 1, 0);
            int[] goodsHex = { 0xd9433b, 0xf2b630, 0x2f8fd8, 0x36b37e, 0xf0f0f0, 0x8e5bd6, 0xff7a2f, 0x202020 };
            wa.storeGoods = new Material[goodsHex.Length]; for (int i = 0; i < goodsHex.Length; i++) wa.storeGoods[i] = Inst(Lit("StoreGoods_" + i, Hex(goodsHex[i]), null, null, 0.5f, 0.1f, 1, 0));
            wa.towerGlass = Lit("TowerGlass", new Color(0.03f, 0.045f, 0.065f), null, null, 0.93f, 0.7f, 1, 0);
            wa.portWall = Lit("PortWall", new Color(0.3f, 0.33f, 0.38f), null, null, 0.4f, 0.3f, 1, 0); wa.portRoof = Lit("PortRoof", new Color(0.12f, 0.13f, 0.15f), null, null, 0.3f, 0.2f, 1, 0);
            wa.portBlue = Unlit("PortBlue", new Color(0.1f, 0.35f, 1f) * 4f); wa.concrete = Lit("Concrete", new Color(0.4f, 0.4f, 0.4f), null, null, 0.2f, 0, 1, 0);
            wa.metalDark = Lit("MetalDark", new Color(0.08f, 0.085f, 0.09f), null, null, 0.6f, 0.9f, 1, 0);
            wa.containerA = Inst(Lit("ContainerA", Hex(0x1d4f9f), null, null, 0.4f, 0.5f, 1, 0)); wa.containerB = Inst(Lit("ContainerB", Hex(0x8a8d93), null, null, 0.4f, 0.5f, 1, 0)); wa.containerC = Inst(Lit("ContainerC", Hex(0x7a1f1f), null, null, 0.4f, 0.5f, 1, 0));
            wa.neonPink = Unlit("NeonPink", Hex(0xff2bd6) * 5f); wa.neonCyan = Unlit("NeonCyan", Hex(0x00f0ff) * 5f);
            wa.floorDance = Lit("DanceFloor", new Color(0.05f, 0.05f, 0.07f), null, null, 0.92f, 0.3f, 1, 0);
            wa.tower = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ScallywagNights/Models/Kits/tower.glb");
            wa.hoverCar = KitPart("Assets/ScallywagNights/Models/Kits/cars.glb", "av_body", "HoverCar");
            wa.policeMech = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ScallywagNights/Models/Units/police-mech.glb");
            wa.policeDrone = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ScallywagNights/Models/Units/police-drone.glb");
            wa.helicopter = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ScallywagNights/Models/Vehicles/scallywag-neon-helicopter.glb");
            EditorUtility.SetDirty(wa);
        }

        static Material Inst(Material m) { m.enableInstancing = true; EditorUtility.SetDirty(m); return m; }
        static Material Coat(Material m) { m.SetFloat("_CoatMask", 1f); HDMaterial.ValidateMaterial(m); return m; }

        static GameObject KitPart(string glb, string part, string prefabName)
        {
            var kit = AssetDatabase.LoadAssetAtPath<GameObject>(glb); if (kit == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(kit);
            try
            {
                var t = inst.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == part); if (t == null) return null;
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                t.SetParent(null, true); t.position = Vector3.zero; t.rotation = Quaternion.identity;
                Directory.CreateDirectory("Assets/ScallywagNights/Prefabs/Vehicles");
                var prefab = PrefabUtility.SaveAsPrefabAsset(t.gameObject, $"Assets/ScallywagNights/Prefabs/Vehicles/{prefabName}.prefab");
                Object.DestroyImmediate(t.gameObject);
                return prefab;
            }
            finally { Object.DestroyImmediate(inst); }
        }

        static Mesh Boxes(string name, (Vector3 c, Vector3 s)[] boxes)
        {
            var parts = new List<CombineInstance>();
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            foreach (var (c, s) in boxes) parts.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(c, Quaternion.identity, s) });
            var m = new Mesh { name = name }; m.CombineMeshes(parts.ToArray(), true, true);
            return SaveMesh(m, name);
        }

        static Mesh SaveMesh(Mesh m, string name) { var path = $"{Gen}/{name}.asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(m, path); return m; }

        // A royal palm: curved tapering trunk (submesh 0) and a crown of drooping fronds (submesh 1).
        static Mesh Palm()
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t0 = new List<int>(); var t1 = new List<int>();
            const int sides = 7, rings = 7; const float H = 9f;
            for (int r = 0; r <= rings; r++)
            {
                float k = r / (float)rings, rad = Mathf.Lerp(0.26f, 0.14f, k) + (r == 0 ? 0.08f : 0); var c = new Vector3(Mathf.Sin(k * 1.2f) * 0.5f, k * H, 0);
                for (int s = 0; s < sides; s++) { float a = s * Mathf.PI * 2 / sides; v.Add(c + new Vector3(Mathf.Cos(a) * rad, 0, Mathf.Sin(a) * rad)); uv.Add(new Vector2(s / (float)sides, k * 6)); }
            }
            for (int r = 0; r < rings; r++) for (int s = 0; s < sides; s++)
            {
                int a = r * sides + s, b = r * sides + (s + 1) % sides, c = a + sides, d = b + sides;
                t0.Add(a); t0.Add(c); t0.Add(b); t0.Add(b); t0.Add(c); t0.Add(d);
            }
            var top = new Vector3(Mathf.Sin(1.2f) * 0.5f, H, 0);
            for (int f = 0; f < 13; f++)
            {
                float yaw = f * 137.5f * Mathf.Deg2Rad, lift = 0.55f - (f % 3) * 0.3f, len = 3.6f + (f % 4) * 0.35f;
                var dir = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw)); var side = new Vector3(-dir.z, 0, dir.x);
                int b0 = v.Count; const int seg = 5;
                for (int s = 0; s <= seg; s++)
                {
                    float k = s / (float)seg, w = Mathf.Sin(Mathf.Clamp01(k * 1.05f) * Mathf.PI) * 0.55f + 0.04f;
                    var p = top + dir * (k * len) + Vector3.up * (lift * k * len * 0.6f - k * k * len * 0.62f);
                    v.Add(p - side * w); v.Add(p + Vector3.up * 0.12f * (1 - k)); v.Add(p + side * w);
                    uv.Add(new Vector2(0, k)); uv.Add(new Vector2(0.5f, k)); uv.Add(new Vector2(1, k));
                }
                for (int s = 0; s < seg; s++) for (int h = 0; h < 2; h++)
                {
                    int a = b0 + s * 3 + h, b = a + 1, c = a + 3, d = a + 4;
                    t1.Add(a); t1.Add(c); t1.Add(b); t1.Add(b); t1.Add(c); t1.Add(d);
                }
            }
            var m = new Mesh { name = "Palm" }; m.SetVertices(v); m.SetUVs(0, uv); m.subMeshCount = 2; m.SetTriangles(t0, 0); m.SetTriangles(t1, 1);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMesh(m, "Palm");
        }

        static Material Lit(string name, Color tint, Texture2D baseMap, Texture2D emissive, float smooth, float metal, float tiling, float emitNits, Texture2D mask = null, Texture2D normal = null, bool doubleSided = false)
        {
            var path = $"{Mat}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, path); }
            tint.a = 1; m.SetColor("_BaseColor", tint);
            m.SetTexture("_BaseColorMap", baseMap);
            m.SetTextureScale("_BaseColorMap", new Vector2(tiling, tiling));
            m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            m.SetTexture("_MaskMap", mask);
            if (mask != null) { m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1); m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1); }
            m.SetTexture("_NormalMap", normal); if (normal != null) m.SetFloat("_NormalScale", 1f);
            if (doubleSided) { m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_DoubleSidedNormalMode", 0); }
            if (emissive == null && emitNits <= 0) { m.SetTexture("_EmissiveColorMap", null); HDMaterial.SetEmissiveColor(m, Color.black); }
            if (emissive != null || emitNits > 0)
            {
                m.SetTexture("_EmissiveColorMap", emissive);
                m.SetTextureScale("_EmissiveColorMap", new Vector2(tiling, tiling));
                HDMaterial.SetUseEmissiveIntensity(m, true);
                HDMaterial.SetEmissiveColor(m, emissive != null ? Color.white : tint);
                HDMaterial.SetEmissiveIntensity(m, emitNits, EmissiveIntensityUnit.Nits);
            }
            HDMaterial.ValidateMaterial(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Glass(string name)
        {
            var path = $"{Mat}/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetFloat("_SurfaceType", 1); m.SetFloat("_BlendMode", 0); m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1);
            m.SetColor("_BaseColor", new Color(0.55f, 0.65f, 0.7f, 0.14f)); m.SetFloat("_Smoothness", 0.97f); m.SetFloat("_Metallic", 0);
            m.SetFloat("_TransparentDepthPrepassEnable", 0); m.SetFloat("_ZWrite", 0); m.SetFloat("_DoubleSidedEnable", 1);
            HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
        }

        static Material Additive(string name, Color hdr)
        {
            var path = $"{Mat}/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("HDRP/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetFloat("_SurfaceType", 1); m.SetFloat("_BlendMode", 1); m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_ZWrite", 0);
            m.SetColor("_UnlitColor", hdr); HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
        }

        static Material Unlit(string name, Color hdr)
        {
            var path = $"{Mat}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("HDRP/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_UnlitColor", hdr);
            HDMaterial.ValidateMaterial(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        struct Maps { public Texture2D b, e, m, n; }
        static readonly Color[] RoomTones = { new Color(1f, 0.76f, 0.45f), new Color(1f, 0.86f, 0.64f), new Color(1f, 0.93f, 0.8f), new Color(0.8f, 0.88f, 1f), new Color(0.45f, 0.6f, 1f), new Color(1f, 0.5f, 0.75f) };

        // One facade tile: 1024 px = 24 m (eight 3 m floors). Windows are recessed, glass is reflective, and a
        // minority of rooms are lit: warm lamps mostly, a few cool or TV-blue, with curtains and blinds.
        static Maps Facade(int style, int variant)
        {
            const int S = 1024; const float ppm = S / 24f;
            var b = new Color[S * S]; var e = new Color[S * S]; var mk = new Color[S * S]; var hgt = new Color[S * S];
            var rng = new System.Random(900 + style * 77 + variant * 13);
            Color wall = style switch { 0 => new Color(0.74f, 0.7f, 0.62f), 1 => new Color(0.1f, 0.12f, 0.15f), 2 => new Color(0.46f, 0.46f, 0.47f), _ => new Color(0.7f, 0.71f, 0.7f) };
            float bay = style switch { 0 => 3f, 1 => 1.5f, 2 => 2f, _ => 4f };
            float wx0 = style switch { 0 => 0.8f, 1 => 0.05f, 2 => 0.08f, _ => 0.3f }, wx1 = bay - wx0;
            float wy0 = style switch { 0 => 0.95f, 1 => 0.8f, 2 => 1.0f, _ => 0.18f }, wy1 = style switch { 0 => 2.4f, 1 => 2.95f, 2 => 2.35f, _ => 2.6f };
            int cols = Mathf.RoundToInt(24 / bay), room = style == 1 ? 2 : style == 2 ? 3 : 1, floors = 8;
            var lit = new float[cols, floors]; var tone = new Color[cols, floors]; var curtain = new float[cols, floors]; var blinds = new bool[cols, floors]; var refl = new float[cols, floors];
            for (int f = 0; f < floors; f++) for (int c = 0; c < cols; c++)
            {
                if (c % room != 0) { lit[c, f] = lit[c - 1, f]; tone[c, f] = tone[c - 1, f]; curtain[c, f] = curtain[c - 1, f]; blinds[c, f] = blinds[c - 1, f]; refl[c, f] = (float)rng.NextDouble(); continue; }
                double r = rng.NextDouble();
                lit[c, f] = r < 0.13 ? 0.55f + (float)rng.NextDouble() * 0.45f : r < 0.2 ? 0.12f + (float)rng.NextDouble() * 0.15f : 0;
                double t = rng.NextDouble(); tone[c, f] = RoomTones[t < 0.4 ? 0 : t < 0.65 ? 1 : t < 0.8 ? 2 : t < 0.9 ? 3 : t < 0.96 ? 4 : 5];
                curtain[c, f] = rng.NextDouble() < 0.5 ? (float)rng.NextDouble() * 0.45f : 0; blinds[c, f] = rng.NextDouble() < 0.25; refl[c, f] = (float)rng.NextDouble();
            }
            for (int y = 0; y < S; y++)
            {
                float my = y / ppm; int f = Mathf.Min(floors - 1, (int)(my / 3f)); float fy = my - f * 3f;
                for (int x = 0; x < S; x++)
                {
                    float mx = x / ppm; int c = Mathf.Min(cols - 1, (int)(mx / bay)); float fx = mx - c * bay; int i = y * S + x;
                    bool inWin = fx > wx0 && fx < wx1 && fy > wy0 && fy < wy1;
                    float edge = Mathf.Min(Mathf.Min(fx - wx0, wx1 - fx), Mathf.Min(fy - wy0, wy1 - fy));
                    bool frame = inWin && edge < 0.055f || inWin && style == 3 && Mathf.Abs(fx - bay / 2) < 0.03f || inWin && style == 0 && (Mathf.Abs(fx - bay / 2) < 0.025f || Mathf.Abs(fy - 1.75f) < 0.025f);
                    float grain = (float)rng.NextDouble() * 0.05f, streak = Mathf.PerlinNoise(mx * 0.7f + style * 9, my * 0.12f) * 0.14f;
                    Color col = wall * (0.9f + grain - streak * 0.5f); float sm = 0.22f, met = 0, h = 1;
                    if (style == 1 && !inWin) { col = new Color(0.035f, 0.045f, 0.06f); sm = 0.9f; met = 0.55f; h = 0.9f; if (fx < 0.05f || fx > bay - 0.05f || fy < 0.06f) { col = new Color(0.2f, 0.21f, 0.23f); sm = 0.6f; met = 0.9f; h = 1; } }
                    if (style == 2 && (fy > 2.6f || fy < 0.7f)) col = wall * (0.72f + grain);
                    if (style == 3 && fy < 0.16f) { col = new Color(0.8f, 0.8f, 0.8f) * (0.9f + grain); h = 1.3f; }
                    if (style == 0 && fy > wy0 - 0.12f && fy <= wy0 && fx > wx0 - 0.1f && fx < wx1 + 0.1f) { col = wall * 1.12f; h = 1.2f; }   // sill
                    Color em = Color.black;
                    if (inWin)
                    {
                        h = 0.35f;
                        if (frame) { col = style == 1 ? new Color(0.2f, 0.21f, 0.23f) : new Color(0.12f, 0.12f, 0.13f); sm = 0.5f; met = 0.6f; h = 0.6f; }
                        else
                        {
                            col = Color.Lerp(new Color(0.02f, 0.03f, 0.045f), new Color(0.05f, 0.07f, 0.1f), refl[c, f]); sm = 0.94f; met = 0.5f;
                            float L = lit[c, f];
                            if (L > 0)
                            {
                                float u = (fx - wx0) / (wx1 - wx0), vv = (fy - wy0) / (wy1 - wy0);
                                float shade = 0.5f + 0.5f * vv;                                         // brighter toward the ceiling
                                if (u < curtain[c, f] || u > 1 - curtain[c, f] * 0.7f) shade *= 0.35f;      // drawn curtains
                                if (blinds[c, f]) shade *= 0.55f + 0.45f * Mathf.Round(Mathf.Repeat(fy * 9f, 1));
                                shade *= 0.8f + 0.2f * Mathf.PerlinNoise(mx * 2.1f, my * 2.3f);
                                em = tone[c, f] * L * shade;
                            }
                            if (style == 3 && fy < 1.25f) { col += new Color(0.02f, 0.025f, 0.03f); if (fy > 1.2f) { col = new Color(0.3f, 0.32f, 0.34f); sm = 0.7f; met = 0.9f; em = Color.black; h = 0.9f; } else em *= 0.8f; }   // glass balustrade and rail
                        }
                    }
                    col.a = 1; b[i] = col; em.a = 1; e[i] = em; mk[i] = new Color(met, 1, 0, sm); hgt[i] = new Color(h * 0.6f, h * 0.6f, h * 0.6f, 1);
                }
            }
            string n = $"Facade{style}{(variant == 0 ? "" : "b")}";
            return new Maps { b = Save(n, S, S, b, true), e = Save(n + "_Emit", S, S, e, true), m = Save(n + "_Mask", S, S, mk, false), n = Save(n + "_N", S, S, hgt, false, true, 0.03f) };
        }

        static readonly string[] ShopNames = { "CAFE 305", "BODEGA", "NOODLE BAR", "PHARMA", "VIBES INK", "LIQUOR", "CYBER FIX", "PAWN", "TACOS", "ARCADE", "RAMEN", "BARBER" };

        // Ground-floor strip: 2048 x 512 px = four 8 m bays, 4.2 m tall. kind 0 shops, 1 houses, 2 police depots.
        static Maps Ground(int kind)
        {
            const int W = 2048, H = 512; const float ppm = W / 32f;
            var b = new Color[W * H]; var e = new Color[W * H]; var mk = new Color[W * H]; var hg = new Color[W * H];
            var rng = new System.Random(4242 + kind);
            Color wall = kind == 0 ? new Color(0.2f, 0.2f, 0.22f) : kind == 1 ? new Color(0.72f, 0.68f, 0.6f) : new Color(0.3f, 0.32f, 0.36f);
            Color[] signCols = { Hex(0xff2bd6), Hex(0x00f0ff), Hex(0xfcee0a), Hex(0x39ff88), Hex(0xff8a1e), Hex(0xff3355) };
            var bayLit = new float[4]; var bayTone = new Color[4]; var shelves = new float[4, 12];
            for (int k = 0; k < 4; k++) { bayLit[k] = kind == 0 ? (rng.NextDouble() < 0.75 ? 0.6f + (float)rng.NextDouble() * 0.4f : 0.05f) : rng.NextDouble() < 0.4 ? 0.7f : 0; bayTone[k] = RoomTones[rng.Next(4)]; for (int s = 0; s < 12; s++) shelves[k, s] = (float)rng.NextDouble(); }
            for (int y = 0; y < H; y++)
            {
                float my = y / (float)H * 4.2f;
                for (int x = 0; x < W; x++)
                {
                    float mx = x / ppm; int k = Mathf.Min(3, (int)(mx / 8f)); float fx = mx - k * 8f; int i = y * W + x;
                    float grain = (float)rng.NextDouble() * 0.05f; Color col = wall * (0.9f + grain), em = Color.black; float sm = 0.25f, met = 0, h = 1;
                    if (kind == 0)
                    {
                        bool glass = my > 0.45f && my < 3.0f && (fx > 0.45f && fx < 5.2f || fx > 5.7f && fx < 7.4f);
                        bool door = fx > 5.7f && fx < 7.4f;
                        if (my < 0.45f) col = new Color(0.07f, 0.07f, 0.08f);
                        if (my > 3.1f && my < 3.95f && fx > 0.3f && fx < 7.7f) { col = new Color(0.03f, 0.03f, 0.035f); h = 1.2f; }                    // sign fascia
                        if (door && my <= 0.45f && my > 0.08f) glass = true;
                        if (glass)
                        {
                            float fe = Mathf.Min(Mathf.Min(Mathf.Abs(fx - 0.45f), Mathf.Abs(fx - 5.2f)), Mathf.Min(Mathf.Abs(fx - 5.7f), Mathf.Abs(fx - 7.4f)));
                            if (fe < 0.05f || Mathf.Abs(my - 3.0f) < 0.05f || door && Mathf.Abs(fx - 6.55f) < 0.03f) { col = new Color(0.1f, 0.1f, 0.11f); sm = 0.6f; met = 0.8f; h = 0.8f; }
                            else
                            {
                                col = new Color(0.03f, 0.04f, 0.05f); sm = 0.95f; met = 0.4f; h = 0.4f;
                                int sx = Mathf.Clamp((int)(fx / 8f * 12), 0, 11); float shelf = my < 0.9f + shelves[k, sx] * 1.2f && !door ? 0.45f : 1f;   // goods silhouettes
                                em = bayTone[k] * bayLit[k] * shelf * (0.7f + 0.3f * (my / 3f));
                            }
                        }
                    }
                    else if (kind == 1)
                    {
                        bool door = fx > 3.5f && fx < 4.5f && my < 2.15f, win = my > 1.0f && my < 2.2f && (fx > 1.2f && fx < 2.6f || fx > 5.4f && fx < 6.8f);
                        if (my < 0.25f) col = wall * 0.7f;
                        if (door) { col = new Color(0.16f, 0.1f, 0.07f); h = 0.7f; sm = 0.4f; }
                        if (win) { col = new Color(0.03f, 0.04f, 0.05f); sm = 0.9f; met = 0.4f; h = 0.5f; if ((fx < 4 ? k % 2 == 0 : k % 3 != 0) && bayLit[k] > 0) em = bayTone[k] * 0.7f * (my > 1.55f && my < 1.62f ? 0.2f : 1f); }
                        if (Mathf.Abs(fx - 4.9f) < 0.07f && Mathf.Abs(my - 2.35f) < 0.07f) em = new Color(1f, 0.8f, 0.5f) * 3f;                           // porch light
                    }
                    else
                    {
                        bool shutter = fx > 1f && fx < 5.5f && my < 3.3f, door = fx > 6.2f && fx < 7.2f && my < 2.2f;
                        col *= 0.92f + 0.08f * Mathf.Round(Mathf.Repeat(fx * 6f, 1));                                                                    // corrugated cladding
                        if (shutter) { col = new Color(0.22f, 0.23f, 0.25f) * (0.85f + 0.15f * Mathf.Round(Mathf.Repeat(my * 7f, 1))); met = 0.8f; sm = 0.5f; h = 0.8f + 0.2f * Mathf.Round(Mathf.Repeat(my * 7f, 1)); }
                        if (door) { col = new Color(0.1f, 0.12f, 0.16f); h = 0.7f; }
                        if (my > 3.5f && my < 3.75f) { col = new Color(0.05f, 0.15f, 0.5f); em = new Color(0.1f, 0.35f, 1f) * 1.2f; }                    // police-blue band
                    }
                    col.a = 1; em.a = 1; b[i] = col; e[i] = em; mk[i] = new Color(met, 1, 0, sm); hg[i] = new Color(h * 0.6f, h * 0.6f, h * 0.6f, 1);
                }
            }
            // Painted signs.
            for (int k = 0; k < 4; k++)
            {
                if (kind == 1) continue;
                string text = kind == 2 ? (k % 2 == 0 ? "MIAMI POLICE" : "PD LOGISTICS") : ShopNames[rng.Next(ShopNames.Length)];
                int scale = 5, tw = PixelFont.Width(text, scale), x0 = (int)((k * 8 + 4) * ppm) - tw / 2, y0 = kind == 2 ? (int)(3.85f / 4.2f * H) : (int)(3.3f / 4.2f * H);
                var c = kind == 2 ? new Color(0.5f, 0.75f, 1f) : signCols[rng.Next(signCols.Length)];
                PixelFont.Draw(e, W, H, text, x0, y0, scale, c * 2.2f); PixelFont.Draw(b, W, H, text, x0, y0, scale, c);
            }
            string n = "GroundFloor" + kind;
            return new Maps { b = Save(n, W, H, b, true), e = Save(n + "_Emit", W, H, e, true), m = Save(n + "_Mask", W, H, mk, false), n = Save(n + "_N", W, H, hg, false, true, 0.03f) };
        }

        static Texture2D Noise(string name, int S, Color a, Color c, int seed)
        {
            var px = new Color[S * S]; var r = new System.Random(seed);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.05f + seed, y * 0.05f) * 0.6f + (float)r.NextDouble() * 0.4f;
                px[y * S + x] = Color.Lerp(a, c, n);
            }
            return Save(name, S, S, px, true);
        }

        // Clipped lawn with mower stripes, darker clumps and the odd bare patch.
        static Texture2D Lawn(string name, int S)
        {
            var px = new Color[S * S]; var r = new System.Random(77);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = x / (float)S, v = y / (float)S;
                float clump = Mathf.PerlinNoise(u * 9 + 3, v * 9) * 0.5f + Mathf.PerlinNoise(u * 31, v * 31 + 5) * 0.3f;
                float stripe = Mathf.Sin(u * Mathf.PI * 2 * 4) > 0 ? 1.06f : 0.94f;
                float blade = (float)r.NextDouble() * 0.25f;
                var c = new Color(0.10f, 0.20f, 0.06f) * (0.75f + clump * 0.5f + blade) * stripe;
                float bare = Mathf.PerlinNoise(u * 4 + 11, v * 4 + 2); if (bare > 0.78f) c = Color.Lerp(c, new Color(0.22f, 0.18f, 0.12f), (bare - 0.78f) * 3f);
                c.a = 1; px[y * S + x] = c;
            }
            return Save(name, S, S, px, true);
        }

        static Texture2D NormalFromNoise(string name, int S, float grain, float bump)
        {
            var px = new Color[S * S]; var r = new System.Random(name.GetHashCode());
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float u = x / (float)S, v = y / (float)S;   // periodic, so the tile repeats without seams
                float n = Mathf.Sin(u * Mathf.PI * 2 * 3 + Mathf.Sin(v * Mathf.PI * 2 * 2) * 1.3f) * 0.25f + Mathf.Sin(v * Mathf.PI * 2 * 5 + Mathf.Sin(u * Mathf.PI * 2 * 4) * 1.1f) * 0.25f + 0.5f;
                n = Mathf.Lerp(n, (float)r.NextDouble(), grain);
                px[y * S + x] = new Color(n, n, n, 1);
            }
            return Save(name, S, S, px, false, true, bump);
        }

        // Concrete flags with dark joints; one tile = 4 x 4 flags.
        static Texture2D Flags(string name, int S, float jointDark = 0.45f)
        {
            var px = new Color[S * S]; var r = new System.Random(name.GetHashCode());
            int cell = S / 4;
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                bool joint = x % cell < 3 || y % cell < 3;
                float n = Mathf.PerlinNoise(x * 0.03f, y * 0.03f) * 0.25f + (float)r.NextDouble() * 0.12f + 0.63f;
                var c = new Color(n, n, n * 0.98f, 1) * (joint ? jointDark : 1f); c.a = 1; px[y * S + x] = c;
            }
            return Save(name, S, S, px, true);
        }

        static Texture2D FlagsNormal(string name, int S)
        {
            var px = new Color[S * S]; var r = new System.Random(7); int cell = S / 4;
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float h = (x % cell < 4 || y % cell < 4 ? 0.2f : 0.7f) + (float)r.NextDouble() * 0.1f; px[y * S + x] = new Color(h, h, h, 1); }
            return Save(name, S, S, px, false, true, 0.02f);
        }

        static Texture2D Save(string name, int W, int H, Color[] px, bool srgb, bool heightToNormal = false, float bump = 0.02f)
        {
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false, !srgb); t.SetPixels(px); t.Apply();
            var path = $"{Tex}/{name}.png";
            File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = heightToNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (heightToNormal) { imp.convertToNormalmap = true; imp.heightmapScale = bump; }
            imp.sRGBTexture = srgb; imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true; imp.anisoLevel = 12; imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
