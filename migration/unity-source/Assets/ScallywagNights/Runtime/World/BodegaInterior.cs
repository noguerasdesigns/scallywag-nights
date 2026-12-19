// Bodegas and convenience stores, fitted out from the modelled kit in Resources/Bodega (products.glb, fixtures.glb and
// Poly Haven CC0 stockroom/clerk pieces). The layout is worked out from the store's size, its neighbourhood (wealth,
// damage, local character) and its seed, so the same store always comes out the same.
//
// Fixtures (coolers, gondolas, counter, racks, ceiling, lights) are built with the store shell; the merchandise —
// thousands of individual products — is built only while the player is close, merged into one mesh per material.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal static partial class BodegaInterior
    {
        // ------------------------------------------------------------------ the kit
        internal sealed class Part { public Mesh mesh; public Material[] mats; public Bounds bounds; }
        static Dictionary<string, Part> parts;
        static readonly List<Object> owned = new();
        internal static float EmissiveGain = 1.2f, EmissiveWeight = 0f;
        // statics outlive a play session in the editor; the runtime objects made in it do not
        public static void Reset() { ResetShops(); cementMat = muralMat = tagMat = spillMat = clubWallMat = null; clubProfile = null; beamMat = null; parts = null; polyHaven = null; interior = null; black = null; white = null; owned.Clear(); }
        static Dictionary<string, GameObject> polyHaven;
        static Material floorMat, ceilingMat, wallMat, posterMat;
        public static bool Ready { get { Load(); return parts.Count > 0; } }
        public static int PartCount => parts?.Count ?? 0;

        static void Load()
        {
            if (parts != null) return;
            parts = new Dictionary<string, Part>(); polyHaven = new Dictionary<string, GameObject>();
            foreach (var file in new[] { "products", "fixtures", "clothing", "gunshop", "restaurant", "game_guns", "nightclub" })
            {
                var go = Resources.Load<GameObject>("Bodega/" + file);
                if (!go) { Debug.LogWarning("[bodega] missing kit " + file); continue; }
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mr = mf.GetComponent<MeshRenderer>(); if (!mr || !mf.sharedMesh) continue;
                    var key = mf.gameObject.name;
                    if (!parts.ContainsKey(key)) parts[key] = new Part { mesh = mf.sharedMesh, mats = (Material[])mr.sharedMaterials.Clone(), bounds = mf.sharedMesh.bounds };
                }
            }
            foreach (var id in new[] { "steel_frame_shelves_01", "steel_frame_shelves_02", "metal_stool_01", "Television_01", "potted_plant_04" })
            {
                var go = Resources.Load<GameObject>("Bodega/ph_" + id); if (go) polyHaven[id] = go;
            }
            // the kit's materials are copied, never edited in place (they are imported assets), and the glowing ones tuned
            var copies = new Dictionary<Material, Material>();
            foreach (var part in parts.Values)
                for (int i = 0; i < part.mats.Length; i++)
                {
                    var m = part.mats[i]; if (!m) continue;
                    if (!copies.TryGetValue(m, out var c))
                    {
                        c = new Material(m) { name = m.name }; c.enableInstancing = true;
                        var e = c.HasProperty("emissiveFactor") ? c.GetColor("emissiveFactor") : Color.black;
                        if (e.maxColorComponent > 0 && c.HasProperty("emissiveExposureWeight"))
                        {
                            float gain = c.name.Contains("neon") ? EmissiveGain * 2f : c.name.Contains("led") ? EmissiveGain : EmissiveGain * .7f;
                            c.SetColor("emissiveFactor", e * gain); c.SetFloat("emissiveExposureWeight", EmissiveWeight);
                        }
                        copies[m] = c; owned.Add(c);
                    }
                    part.mats[i] = c;
                }
            floorMat = Tiled("vct_floor", "vct_normal", .35f, 1.22f);
            ceilingMat = Tiled("ceiling_tile", null, .1f, .61f);
            wallMat = Tiled("wall_paint", null, .15f, 3f);
            posterMat = Tiled("posters", null, .3f, 1);
            Debug.Log($"[bodega] kit: {parts.Count} modelled parts, {polyHaven.Count} Poly Haven models");
        }

        static Material Tiled(string tex, string normal, float smooth, float metres)
        {
            var m = new Material(Shader.Find("HDRP/Lit")) { name = "Bodega " + tex };
            var t = Resources.Load<Texture2D>("Bodega/" + tex); if (t) m.SetTexture("_BaseColorMap", t);
            if (normal != null) { var n = Resources.Load<Texture2D>("Bodega/" + normal); if (n) { m.SetTexture("_NormalMap", n); m.SetFloat("_NormalScale", .6f); } }
            m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0); m.SetTextureScale("_BaseColorMap", Vector2.one / metres);
            HDMaterial.ValidateMaterial(m); return m;
        }

        // ------------------------------------------------------------------ neighbourhood character
        internal struct Theme
        {
            public float wealth, damage; public bool partition, coffee, candles, dropCeiling, lotto; public float kelvin, lumens;
            public Color wallTint, floorTint;
        }
        internal static Theme ThemeFor(int zone, System.Random r)
        {
            var t = zone switch
            {
                1 => new Theme { wealth = .95f, damage = 0, partition = false, coffee = true, candles = false, dropCeiling = false, lotto = false, kelvin = 5200, lumens = 520, wallTint = new Color(.97f, .97f, .98f), floorTint = new Color(.55f, .56f, .6f) },
                4 => new Theme { wealth = .8f, damage = 0, partition = false, coffee = true, candles = false, dropCeiling = true, lotto = false, kelvin = 4200, lumens = 460, wallTint = new Color(.93f, .91f, .86f), floorTint = new Color(.85f, .82f, .76f) },
                2 => new Theme { wealth = .45f, damage = .25f, partition = true, coffee = false, candles = false, dropCeiling = true, lotto = true, kelvin = 5600, lumens = 420, wallTint = new Color(.8f, .85f, .88f), floorTint = new Color(.78f, .78f, .8f) },
                3 => new Theme { wealth = .15f, damage = .65f, partition = true, coffee = false, candles = true, dropCeiling = true, lotto = true, kelvin = 4300, lumens = 300, wallTint = new Color(.78f, .8f, .7f), floorTint = new Color(.7f, .68f, .62f) },
                5 => new Theme { wealth = .4f, damage = .12f, partition = r.NextDouble() < .6, coffee = true, candles = true, dropCeiling = true, lotto = true, kelvin = 3600, lumens = 400, wallTint = new Color(.98f, .9f, .74f), floorTint = new Color(1f, .96f, .9f) },
                _ => new Theme { wealth = .5f, damage = .1f, partition = false, coffee = true, candles = false, dropCeiling = true, lotto = true, kelvin = 4500, lumens = 420, wallTint = Color.white, floorTint = Color.white },
            };
            return t;
        }

        // ------------------------------------------------------------------ result handed back to the store
        internal sealed class Result
        {
            public Vector3 counter, clerk; public float clerkYaw = 180;
            public readonly List<Light> lights = new();
            public readonly List<Mesh> owned = new();
            public readonly List<string> report = new();
        }

        const float FloorY = .041f;

        // Lays out the store: R is the store root (x across, z from the shopfront to the back, y up).
        internal static Result Build(Transform R, StoreData d, float W, float D, float H, int zone)
        {
            Load();
            var res = new Result();
            var rnd = new System.Random(d.seed * 31 + 17);
            var th = ThemeFor(zone, rnd);
            var root = new GameObject("Bodega fit-out").transform; root.SetParent(R, false);
            var fixtures = new GameObject("Fixtures").transform; fixtures.SetParent(root, false);
            var shelves = new List<Shelf>();

            float xL = -W / 2 + .12f, xR = W / 2 - .12f, zBack = D - .12f;
            int cs = rnd.Next(2) == 0 ? -1 : 1;                        // the side the counter is on
            Vector3 right = Vector3.right;

            // ---- surfaces: tiled floor, painted walls, ceiling
            Surface(root, new Vector3(0, FloorY, D / 2), Vector3.up, Vector3.forward, W - .24f, D - .1f, floorMat, th.floorTint, res);
            Surface(root, new Vector3(xL + .002f, H / 2, D / 2), Vector3.right, Vector3.up, D - .1f, H, wallMat, th.wallTint, res);
            Surface(root, new Vector3(xR - .002f, H / 2, D / 2), Vector3.left, Vector3.up, D - .1f, H, wallMat, th.wallTint, res);
            Surface(root, new Vector3(0, H / 2, zBack - .002f), Vector3.back, Vector3.up, W - .24f, H, wallMat, th.wallTint, res);
            float ceil = th.dropCeiling ? H - .05f : H - .002f;
            Surface(root, new Vector3(0, ceil, D / 2), Vector3.down, Vector3.forward, W - .24f, D - .1f, th.dropCeiling ? ceilingMat : wallMat, Color.white, res);

            // ---- stockroom behind a partition wall, if the store is deep enough
            float zStock = D >= 12.5f ? D - 3.3f : zBack;
            float doorX = -cs * (W / 2 - 1.4f);
            if (zStock < zBack)
            {
                float t = .12f;
                WallPanel(fixtures, new Vector3((xL + doorX - .55f) / 2, H / 2, zStock), (doorX - .55f) - xL, H, t, th, res);
                WallPanel(fixtures, new Vector3((doorX + .55f + xR) / 2, H / 2, zStock), xR - (doorX + .55f), H, t, th, res);
                WallPanel(fixtures, new Vector3(doorX, (H + 2.2f) / 2, zStock), 1.1f, H - 2.2f, t, th, res);
                Poster(root, new Vector3(doorX, 1.75f, zStock - t / 2 - .005f), Vector3.back, .3f, .45f, 5, res);        // EMPLOYEES ONLY
                // stock room: Poly Haven steel shelving loaded with cartons, cases stacked on the floor
                for (int k = 0; k < 3; k++)
                {
                    float x = xL + .9f + k * 1.6f; if (x > xR - .8f) break;
                    var sh = PolyHaven(fixtures, k % 2 == 0 ? "steel_frame_shelves_01" : "steel_frame_shelves_02", new Vector3(x, FloorY, zBack - .35f), Vector3.back, res);
                    if (sh) for (int lvl = 0; lvl < 3; lvl++) Carton(root, new Vector3(x + (float)(rnd.NextDouble() - .5) * .3f, FloorY + .02f + lvl * .62f, zBack - .4f), rnd, res, shelves);
                }
                for (int k = 0; k < 5; k++) Carton(root, new Vector3(xR - .5f - (float)rnd.NextDouble() * 1.4f, FloorY, zStock + .6f + (float)rnd.NextDouble() * 1.6f), rnd, res, shelves);
            }

            // two floor plans: A — coolers across the back, aisles running front to back;
            //                  B — coolers down the far side wall, aisles running across the shop
            int layout = W >= 12f ? rnd.Next(2) : 0;
            res.report.Add(layout == 0 ? "plan A (coolers at the back)" : "plan B (cooler wall on the side)");
            float zCool = zStock - .07f; int bays = 0;
            if (layout == 0)
            {
                float x0 = xL + .1f, x1 = xR - .1f;
                // stop the bank short of the stockroom doorway
                if (zStock < zBack) { if (doorX < 0) x0 = Mathf.Max(x0, doorX + .7f); else x1 = Mathf.Min(x1, doorX - .7f); }
                bays = Mathf.FloorToInt((x1 - x0) / .78f); float start = (x0 + x1) / 2 - bays * .78f / 2 + .39f;
                for (int b = 0; b < bays; b++)
                {
                    var at = new Vector3(start + b * .78f, FloorY, zCool - .8f);
                    var go = Place(fixtures, "cooler_bay", at, Vector3.back, res); if (!go) break;
                    shelves.AddRange(CoolerShelves(go.transform, b, rnd));
                }
                if (bays > 0)
                {   // the coolers light the back of the shop
                    AddLight(root, new Vector3(0, 2.2f, zCool - 1.6f), 7000, th.lumens * .5f, Mathf.Max(6, bays * .78f), res);
                }
                res.report.Add($"{bays} cooler doors");
            }

            else
            {   // the cooler wall runs down the side opposite the counter
                float z0 = 2.9f, z1 = zStock - .3f; bays = Mathf.FloorToInt((z1 - z0) / .78f);
                for (int b = 0; b < bays; b++)
                {
                    var go = Place(fixtures, "cooler_bay", new Vector3(-cs * (W / 2 - .12f - .8f), FloorY, z0 + .39f + b * .78f), new Vector3(cs, 0, 0), res); if (!go) break;
                    shelves.AddRange(CoolerShelves(go.transform, b, rnd));
                }
                if (bays > 0) AddLight(root, new Vector3(-cs * (W / 2 - 2.4f), 2.2f, (z0 + z1) / 2), 7000, th.lumens * .5f, Mathf.Max(6, bays * .78f), res);
                res.report.Add($"{bays} cooler doors");
            }

            // ---- checkout at the front on the counter side; clerk between counter and wall, cigarettes on the wall behind
            {
                float zc = 2.2f, xc = cs * (W / 2 - 1.9f);
                var counterFace = new Vector3(-cs, 0, 0);
                var counter = Place(fixtures, "checkout_counter", new Vector3(xc, FloorY, zc), counterFace, res);
                if (counter)
                {
                    var c = counter.transform;
                    if (th.partition) Place(c, "counter_partition", new Vector3(0, .95f, -.36f), Vector3.forward, res, false, true);
                    // impulse candy along the front edge of the counter top
                    shelves.Add(new Shelf { frame = Frame(c, new Vector3(-.85f, .97f, -.02f), Vector3.right, Vector3.back, .5f), length = .5f, depth = .14f, height = .1f, family = "candy_flat" });
                    if (th.lotto) Poster(root, new Vector3(cs * (W / 2 - .125f), 1.15f, zc + 1.35f), counterFace, .42f, .63f, 0, res);
                    res.counter = R.InverseTransformPoint(c.TransformPoint(new Vector3(0, 0, .65f)));
                    res.clerk = R.InverseTransformPoint(c.TransformPoint(new Vector3(0, 0, -1.05f)));
                    res.clerkYaw = Quaternion.LookRotation(R.InverseTransformDirection(c.forward)).eulerAngles.y;
                    PolyHaven(fixtures, "metal_stool_01", R.InverseTransformPoint(c.TransformPoint(new Vector3(.55f, 0, -1.2f))) + Vector3.up * FloorY, counterFace, res);
                }
                var rack = Place(fixtures, "cig_rack", new Vector3(cs * (W / 2 - .42f), 1.5f, zc), counterFace, res, false);
                if (rack) shelves.AddRange(CigShelves(rack.transform));
                Poster(root, new Vector3(cs * (W / 2 - .125f), 2.65f, zc + 1.3f), counterFace, .4f, .6f, 4, res);   // payment methods
                var tv = PolyHaven(fixtures, "Television_01", new Vector3(cs * (W / 2 - .3f), 2.41f, zc - .55f), counterFace, res);
            }

            // ---- along the front: ATM and ice chest on the far side of the door, chip racks beside the counter
            {
                Place(fixtures, "ice_chest", new Vector3(-cs * 2.1f, FloorY, .95f), Vector3.forward, res);
                Place(fixtures, "atm", new Vector3(-cs * (W / 2 - .7f), FloorY, 1.45f), new Vector3(cs, 0, 0), res);
                for (int k = 0; k < 2; k++)
                {
                    var cr = Place(fixtures, "chip_rack", new Vector3(cs * (W / 2 - 2.9f - k * .7f), FloorY, 3.9f), Vector3.back, res);
                    if (cr) shelves.AddRange(ChipShelves(cr.transform));
                }
                Place(fixtures, "trash_can", new Vector3(cs * 1.4f, FloorY, .45f), Vector3.forward, res);
                var neonA = Place(fixtures, rnd.Next(2) == 0 ? "neon_abierto" : "neon_24h", new Vector3(-cs * 2.4f, 2.25f, .06f), Vector3.back, res, false);
                if (th.coffee) Place(fixtures, "coffee_station", new Vector3(cs * (W / 2 - .73f), FloorY, 4.1f), new Vector3(-cs, 0, 0), res);
                if (zone == 5) Poster(root, new Vector3(cs * (W / 2 - .125f), 2.0f, 4.1f), new Vector3(-cs, 0, 0), .45f, .68f, 3, res);   // cafecito
            }

            if (layout == 0)
            {
            // ---- wall gondolas on both side walls, behind the front fixtures
            float zWall0 = th.coffee ? 5.0f : 4.3f, zWallOpp = 2.4f, zWall1 = zCool - 1.15f;
            for (int side = -1; side <= 1; side += 2)
            {
                float z0 = side == cs ? zWall0 : zWallOpp;
                int n = Mathf.FloorToInt((zWall1 - z0) / 1.22f);
                for (int k = 0; k < n; k++)
                {
                    var go = Place(fixtures, "gondola_wall", new Vector3(side * (W / 2 - .12f - .27f), FloorY, z0 + .61f + k * 1.22f), new Vector3(-side, 0, 0), res);
                    if (go) shelves.AddRange(GondolaShelves(go.transform, true, rnd, th, zone));
                }
                if (n > 0) for (int k = 0; k < n; k += 2) Poster(root, new Vector3(side * (W / 2 - .125f), 2.65f, z0 + .9f + k * 1.22f), new Vector3(-side, 0, 0), .42f, .63f, rnd.Next(4) switch { 0 => 1, 1 => 2, 2 => 7, _ => 6 }, res);
            }

            // ---- centre runs: double-sided gondolas with end caps facing the door
            {
                float xa = -W / 2 + .12f + .54f + 1.2f, xb = W / 2 - .12f - .54f - 1.2f;
                float za = 4.9f, zb = zCool - 1.3f;
                int runs = Mathf.Max(0, Mathf.FloorToInt((xb - xa + 1.2f) / (.95f + 1.2f)));
                int secs = Mathf.FloorToInt((zb - za - .9f) / 1.22f);
                if (runs > 0 && secs > 0)
                {
                    float span = runs * .95f + (runs - 1) * 1.2f, x0 = (xa + xb) / 2 - span / 2 + .475f;
                    for (int r = 0; r < runs; r++)
                    {
                        float x = x0 + r * 2.15f;
                        for (int k = 0; k < secs; k++)
                        {
                            var go = Place(fixtures, "gondola_centre", new Vector3(x, FloorY, za + .45f + .61f + k * 1.22f), Vector3.right, res);
                            if (go) shelves.AddRange(GondolaShelves(go.transform, false, rnd, th, zone));
                        }
                        var cap = Place(fixtures, "gondola_endcap", new Vector3(x, FloorY, za + .25f), Vector3.back, res);
                        if (cap) shelves.AddRange(EndcapShelves(cap.transform, rnd));
                        var cap2 = Place(fixtures, "gondola_endcap", new Vector3(x, FloorY, za + .45f + secs * 1.22f + .2f), Vector3.forward, res);
                        if (cap2) shelves.AddRange(EndcapShelves(cap2.transform, rnd));
                    }
                    res.report.Add($"{runs} centre runs x {secs} sections");
                }
            }

            }
            else
            {
                // wall shelving down the counter side and across the stockroom wall
                float zw0 = th.coffee ? 5.0f : 4.3f, zw1 = zStock - .6f;
                int n = Mathf.FloorToInt((zw1 - zw0) / 1.22f);
                for (int k = 0; k < n; k++)
                {
                    var go = Place(fixtures, "gondola_wall", new Vector3(cs * (W / 2 - .12f - .27f), FloorY, zw0 + .61f + k * 1.22f), new Vector3(-cs, 0, 0), res);
                    if (go) shelves.AddRange(GondolaShelves(go.transform, true, rnd, th, zone));
                }
                for (int k = 0; k < n; k += 2) Poster(root, new Vector3(cs * (W / 2 - .125f), 2.65f, zw0 + .9f + k * 1.22f), new Vector3(-cs, 0, 0), .42f, .63f, rnd.Next(4) switch { 0 => 1, 1 => 2, 2 => 7, _ => 6 }, res);
                {
                    float bx0 = -cs > 0 ? -W / 2 + .7f : -W / 2 + .12f + .5f + .05f, bx1 = -cs > 0 ? W / 2 - .12f - .5f - .05f : W / 2 - .7f;
                    // keep clear of the cooler wall and of the stockroom doorway
                    if (cs > 0) bx0 = -W / 2 + .12f + .8f + .05f; else bx1 = W / 2 - .12f - .8f - .05f;
                    float dx0 = doorX - .7f, dx1 = doorX + .7f;
                    for (float x = bx0 + .61f; x + .61f <= bx1; x += 1.22f)
                    {
                        if (zStock < zBack && x + .61f > dx0 && x - .61f < dx1) continue;
                        var go = Place(fixtures, "gondola_wall", new Vector3(x, FloorY, zStock - .06f - .27f), Vector3.back, res);
                        if (go) shelves.AddRange(GondolaShelves(go.transform, true, rnd, th, zone));
                    }
                }
                // centre runs across the shop, end caps at both ends
                {
                    float xa = cs > 0 ? -W / 2 + .92f + 1.3f : -W / 2 + .62f + 1.2f, xb = cs > 0 ? W / 2 - .62f - 1.2f : W / 2 - .92f - 1.3f;
                    float za = 5.1f, zb = zStock - .6f - 1.3f;
                    int rows = Mathf.Max(0, Mathf.FloorToInt((zb - za + 1.25f) / 2.2f));
                    int secs = Mathf.FloorToInt((xb - xa - .9f) / 1.22f);
                    if (rows > 0 && secs > 0)
                        for (int r = 0; r < rows; r++)
                        {
                            float z = za + .475f + r * 2.2f, x0 = (xa + xb) / 2 - secs * 1.22f / 2;
                            for (int k = 0; k < secs; k++)
                            {
                                var go = Place(fixtures, "gondola_centre", new Vector3(x0 + .61f + k * 1.22f, FloorY, z), Vector3.forward, res);
                                if (go) shelves.AddRange(GondolaShelves(go.transform, false, rnd, th, zone));
                            }
                            var c1 = Place(fixtures, "gondola_endcap", new Vector3(x0 - .2f, FloorY, z), Vector3.left, res); if (c1) shelves.AddRange(EndcapShelves(c1.transform, rnd));
                            var c2 = Place(fixtures, "gondola_endcap", new Vector3(x0 + secs * 1.22f + .2f, FloorY, z), Vector3.right, res); if (c2) shelves.AddRange(EndcapShelves(c2.transform, rnd));
                        }
                    res.report.Add($"{rows} cross runs x {secs} sections");
                }
            }

            // ---- ceiling: troffers on a grid (some dead in rough neighbourhoods), cameras, a convex mirror in the back corner
            for (float z = 1.6f; z < zStock - .6f; z += 2.4f)
                for (float x = -W / 2 + 2.0f; x < W / 2 - 1.2f; x += 2.6f)
                {
                    bool dead = th.damage > 0 && rnd.NextDouble() < th.damage * .3f;
                    var tr = Place(fixtures, "troffer", new Vector3(x, ceil - .08f, z), Vector3.forward, res, false);
                    if (tr && dead) foreach (var mr in tr.GetComponentsInChildren<MeshRenderer>()) { var ms = mr.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i] && ms[i].name.Contains("led")) ms[i] = ceilingMat; mr.sharedMaterials = ms; }
                    if (th.damage > .4f && rnd.NextDouble() < .25)   // a missing ceiling tile: dark void above
                        Surface(root, new Vector3(x + 1.2f, ceil - .004f, z + .9f), Vector3.down, Vector3.forward, .6f, .6f, BlackMat(), Color.white, res);
                }
            for (float z = 2.2f; z < zStock - .5f; z += 4.8f) AddLight(root, new Vector3(0, ceil - 1.1f, z), th.kelvin, th.lumens, Mathf.Max(W, 7), res);
            Place(fixtures, "security_camera", new Vector3(cs * (W / 2 - .5f), ceil - .03f, .6f), Vector3.forward, res, false);
            Place(fixtures, "security_camera", new Vector3(-cs * (W / 2 - .5f), ceil - .03f, zStock - .6f), Vector3.forward, res, false);
            {
                var corner = new Vector3(-cs * (W / 2 - .3f), ceil - .45f, zStock - .3f);
                var look = (new Vector3(0, 1.2f, 2f) - corner).normalized;
                Place(fixtures, "convex_mirror", corner, look, res, false, false, Quaternion.Euler(90, 0, 0));
            }
            if (th.wealth > .7f) PolyHaven(fixtures, "potted_plant_04", new Vector3(-cs * 1.5f, FloorY, .55f), Vector3.forward, res);

            // ---- clutter for rougher stores: cartons and milk crates left in the aisles
            if (th.damage > .05f)
            {
                int n = 1 + (int)(th.damage * 6);
                for (int k = 0; k < n; k++)
                {
                    var p = new Vector3(Mathf.Lerp(xL + .6f, xR - .6f, (float)rnd.NextDouble()), FloorY, Mathf.Lerp(4.6f, zCool - 1.3f, (float)rnd.NextDouble()));
                    if (Blocked(fixtures, p, .3f)) continue;
                    if (rnd.Next(2) == 0) Carton(root, p, rnd, res, shelves); else Place(fixtures, "milk_crate", p, Quaternion.Euler(0, rnd.Next(360), 0) * Vector3.forward, res);
                }
            }

            // an interior exposure: the street is exposed for night (EV 0.1); inside, the eye adapts to shop lighting
            {
                var vgo = new GameObject("Interior exposure"); vgo.transform.SetParent(root, false);
                vgo.transform.localPosition = new Vector3(0, H / 2, D / 2);
                var bc = vgo.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(W - .3f, H, D - .3f);
                var vol = vgo.AddComponent<Volume>(); vol.isGlobal = false; vol.priority = 50; vol.blendDistance = 2.5f; vol.sharedProfile = InteriorProfile();
            }

            if (th.wealth > .7f)
            {   // upmarket: white fixtures
                foreach (var mr in fixtures.GetComponentsInChildren<MeshRenderer>())
                {
                    var ms = mr.sharedMaterials; bool any = false;
                    for (int i = 0; i < ms.Length; i++) if (ms[i] && ms[i].name.StartsWith("powder_black")) { ms[i] = WhiteFixtures(ms[i]); any = true; }
                    if (any) mr.sharedMaterials = ms;
                }
            }

            // the merchandise is built while the player is close (see BodegaContents)
            var contents = root.gameObject.AddComponent<BodegaContents>();
            contents.Setup(shelves, d.seed, th, zone, res.lights, W, D, H);
            res.report.Add($"{shelves.Count} merchandise runs");
            return res;
        }

        // ------------------------------------------------------------------ placing kit pieces
        static readonly List<(Transform t, Bounds b)> placed = new();
        static GameObject Place(Transform parent, string name, Vector3 local, Vector3 facing, Result res, bool solid = true, bool keepLocal = false, Quaternion? extra = null)
        {
            if (!parts.TryGetValue(name, out var p)) { res.report.Add("missing part " + name); return null; }
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.LookRotation(facing.sqrMagnitude > 0 ? facing : Vector3.forward, Vector3.up) * (extra ?? Quaternion.identity);
            go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = p.mats;
            if (name.StartsWith("neon") || name == "troffer" || name == "security_camera") mr.shadowCastingMode = ShadowCastingMode.Off;
            if (solid) { var bc = go.AddComponent<BoxCollider>(); bc.center = p.bounds.center; bc.size = p.bounds.size; }
            Seat.Configure(go.transform, name, p.bounds);
            return go;
        }
        static GameObject Place(Transform parent, string name, Vector3 local, Quaternion rot, Result res)
        {
            var go = Place(parent, name, local, Vector3.forward, res); if (go) go.transform.localRotation = rot; return go;
        }
        static GameObject PolyHaven(Transform parent, string id, Vector3 local, Vector3 facing, Result res)
        {
            if (!polyHaven.TryGetValue(id, out var src)) { res.report.Add("missing Poly Haven " + id); return null; }
            var go = Object.Instantiate(src, parent, false); go.name = "Poly Haven · " + id;
            go.transform.localPosition = local; go.transform.localRotation = Quaternion.LookRotation(facing, Vector3.up);
            // real-world size whatever the file's units, then rest it on the floor whatever the model's pivot
            var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length > 0)
            {
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float want = id switch { "steel_frame_shelves_01" => 1.95f, "steel_frame_shelves_02" => 1.8f, "metal_stool_01" => .74f, "Television_01" => .42f, "potted_plant_04" => 1.3f, _ => b.size.y };
                if (b.size.y > .01f && Mathf.Abs(b.size.y / want - 1) > .15f) { go.transform.localScale *= want / b.size.y; b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); }
                float lift = parent.TransformPoint(local).y - b.min.y; go.transform.position += Vector3.up * lift;
                var bc = go.AddComponent<BoxCollider>(); bc.center = go.transform.InverseTransformPoint(b.center) + Vector3.up * 0; bc.size = go.transform.InverseTransformVector(b.size); bc.size = new Vector3(Mathf.Abs(bc.size.x), Mathf.Abs(bc.size.y), Mathf.Abs(bc.size.z));
            }
            return go;
        }
        static bool Blocked(Transform fixtures, Vector3 local, float r)
        {
            var w = fixtures.TransformPoint(local);
            foreach (var c in fixtures.GetComponentsInChildren<BoxCollider>()) if (c.bounds.SqrDistance(w) < r * r) return true;
            return false;
        }
        static void Carton(Transform root, Vector3 local, System.Random rnd, Result res, List<Shelf> shelves)
        {
            var go = Place(root, rnd.Next(3) == 0 ? "carton_large" : "carton_small", local, Quaternion.Euler(0, (float)(rnd.NextDouble() * 30 - 15) + rnd.Next(4) * 90, 0) * Vector3.forward, res, false);
        }

        internal static float InteriorEV = 7.5f, LightGain = 60f;
        static VolumeProfile interior;
        static VolumeProfile InteriorProfile()
        {
            if (interior) return interior;
            interior = ScriptableObject.CreateInstance<VolumeProfile>();
            var ex = interior.Add<Exposure>(true); ex.mode.Override(ExposureMode.Fixed); ex.fixedExposure.Override(InteriorEV);
            var fog = interior.Add<Fog>(true); fog.enabled.Override(false);   // no street haze indoors
            var bloom = interior.Add<Bloom>(true); bloom.intensity.Override(.06f); bloom.threshold.Override(1.5f);   // the street's neon bloom would haze a lit room
            return interior;
        }
        internal static void SetEV(float ev) { InteriorEV = ev; if (interior && interior.TryGet<Exposure>(out var ex)) ex.fixedExposure.Override(ev); }

        static Material white;
        static Material WhiteFixtures(Material src) { if (!white) { white = new Material(src) { name = "powder_white upmarket" }; if (white.HasProperty("baseColorFactor")) white.SetColor("baseColorFactor", new Color(5.5f, 5.5f, 5.6f)); owned.Add(white); } return white; }
        static Material black;
        static Material BlackMat() { if (!black) { black = new Material(Shader.Find("HDRP/Lit")); black.SetColor("_BaseColor", new Color(.02f, .02f, .02f)); HDMaterial.ValidateMaterial(black); } return black; }

        static void Surface(Transform root, Vector3 centre, Vector3 normal, Vector3 up, float w, float h, Material m, Color tint, Result res)
        {
            var mesh = new Mesh { name = "bodega surface" };
            var right = Vector3.Cross(up, -normal).normalized;   // seen from the side the normal points to
            Vector3 c = centre;
            var v = new[] { c - right * w / 2 - up * h / 2, c - right * w / 2 + up * h / 2, c + right * w / 2 + up * h / 2, c + right * w / 2 - up * h / 2 };
            mesh.vertices = v; mesh.normals = new[] { normal, normal, normal, normal };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(0, h), new Vector2(w, h), new Vector2(w, 0) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 }; mesh.RecalculateTangents(); mesh.RecalculateBounds(); res.owned.Add(mesh);
            var go = new GameObject("surface"); go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>();
            if (tint != Color.white) { var inst = new Material(m); inst.SetColor("_BaseColor", tint); mr.sharedMaterial = inst; } else mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }
        static void WallPanel(Transform parent, Vector3 centre, float w, float h, float t, Theme th, Result res)
        {
            if (w < .05f || h < .05f) return;
            var go = new GameObject("stockroom wall"); go.transform.SetParent(parent, false); go.transform.localPosition = centre;
            var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(w, h, t);
            Surface(go.transform, new Vector3(0, 0, -t / 2), Vector3.back, Vector3.up, w, h, wallMat, th.wallTint, res);
            Surface(go.transform, new Vector3(0, 0, t / 2), Vector3.forward, Vector3.up, w, h, wallMat, th.wallTint, res);
        }
        static void Poster(Transform root, Vector3 centre, Vector3 facing, float w, float h, int tile, Result res)
        {
            var mesh = new Mesh { name = "poster" }; var right = Vector3.Cross(Vector3.up, -facing).normalized; var up = Vector3.up;
            var c = centre + facing * .004f;
            mesh.vertices = new[] { c - right * w / 2 - up * h / 2, c - right * w / 2 + up * h / 2, c + right * w / 2 + up * h / 2, c + right * w / 2 - up * h / 2 };
            float u0 = (tile % 4) * .25f, v1 = 1 - (tile / 4) * .5f, v0 = v1 - .5f;
            mesh.uv = new[] { new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u0 + .25f, v1), new Vector2(u0 + .25f, v0) };
            mesh.normals = new[] { facing, facing, facing, facing }; mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 }; mesh.RecalculateBounds(); res.owned.Add(mesh);
            var go = new GameObject("poster"); go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = posterMat; mr.shadowCastingMode = ShadowCastingMode.Off;
            posterMat.SetTextureScale("_BaseColorMap", Vector2.one);
        }
        static void AddLight(Transform root, Vector3 at, float kelvin, float lumens, float range, Result res)
        {
            var go = new GameObject("bodega light"); go.transform.SetParent(root, false); go.transform.localPosition = at;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.range = range; l.lightUnit = LightUnit.Lumen; l.intensity = lumens; l.shadows = LightShadows.None;
            l.useColorTemperature = true; l.colorTemperature = kelvin; var hd = go.AddComponent<HDAdditionalLightData>(); hd.volumetricDimmer = 0;   // no glare in the street fog
            res.lights.Add(l);
        }

        // ------------------------------------------------------------------ where merchandise goes
        // A shelf is a strip: origin at its front-left corner on the shelf surface; x runs along it, z runs from the
        // customer's edge into the shelf; products face -z (towards the customer).
        internal sealed class Shelf { public List<(Part p, Matrix4x4 m)> items; public Matrix4x4 frame; public float length, depth, height; public string family; public bool tilt; }
        static Matrix4x4 Frame(Transform t, Vector3 localOrigin, Vector3 localAlong, Vector3 localInto, float length)
        {
            // a proper (unmirrored) basis: y up, z into the shelf, x = up × z; start from whichever end x runs away from
            var o = t.TransformPoint(localOrigin); var along = t.TransformDirection(localAlong).normalized; var z = t.TransformDirection(localInto).normalized;
            var y = Vector3.up; var x = Vector3.Cross(y, z).normalized;
            if (Vector3.Dot(x, along) < 0) o += along * length;
            var m = Matrix4x4.identity; m.SetColumn(0, x); m.SetColumn(1, y); m.SetColumn(2, z); m.SetColumn(3, new Vector4(o.x, o.y, o.z, 1)); return m;
        }
        // fixtures face +z (their customer side); shelves are described in the fixture's own frame
        static IEnumerable<Shelf> CoolerShelves(Transform c, int bay, System.Random rnd)
        {
            string[] fam = { "cans", "bottles", "cans", "bottles", "glass" };
            int f0 = rnd.Next(fam.Length);
            for (int k = -1; k < 5; k++)
            {
                float y = k < 0 ? .23f : .425f + k * .29f;
                yield return new Shelf { frame = Frame(c, new Vector3(-.34f, y, -.06f), Vector3.right, Vector3.back, .68f), length = .68f, depth = .62f, height = .26f, family = fam[(f0 + k + 1 + bay) % fam.Length] };
            }
        }
        static IEnumerable<Shelf> GondolaShelves(Transform g, bool single, System.Random rnd, Theme th, int zone)
        {
            float[] levels = single ? new[] { .13f, .5f, .87f, 1.24f, 1.61f } : new[] { .13f, .48f, .83f, 1.18f };
            var families = new List<string> { "bags", "boxes", "tins", "bottles_room", "boxes_small", "bags" };
            if (th.candles) families.Add("candles");
            string pick() => families[rnd.Next(families.Count)];
            string section = pick();   // a section keeps one kind of goods across its shelves, like a real planogram
            foreach (int side in single ? new[] { 1 } : new[] { 1, -1 })
            {
                for (int k = 0; k < levels.Length; k++)
                {
                    float next = k + 1 < levels.Length ? levels[k + 1] : levels[k] + .45f;
                    string f = k == levels.Length - 1 && section == "bags" ? "bags" : (k == 0 ? (section == "tins" ? "tins" : "boxes") : section);
                    var into = new Vector3(0, 0, -side);
                    float front = single ? .19f : side * .44f;
                    yield return new Shelf { frame = Frame(g, new Vector3(-.58f * side, levels[k] + .001f, front), new Vector3(side, 0, 0), into, 1.16f), length = 1.16f, depth = single ? .4f : .4f, height = next - levels[k] - .05f, family = f };
                }
                section = pick();
            }
        }
        static IEnumerable<Shelf> EndcapShelves(Transform g, System.Random rnd)
        {
            string promo = rnd.Next(3) switch { 0 => "cans_stack", 1 => "bags", _ => "boxes" };
            foreach (var y in new[] { .13f, .48f, .83f, 1.18f })
                yield return new Shelf { frame = Frame(g, new Vector3(-.44f, y + .001f, .2f), Vector3.right, Vector3.back, .88f), length = .88f, depth = .38f, height = .3f, family = y < .2f ? "cans_stack" : promo };
        }
        static IEnumerable<Shelf> CigShelves(Transform r)
        {
            for (int k = 0; k < 5; k++)
                yield return new Shelf { frame = Frame(r, new Vector3(-.88f, .045f + k * .17f, -.01f), Vector3.right, Vector3.back, 1.76f), length = 1.76f, depth = .1f, height = .15f, family = "packs" };
        }
        static IEnumerable<Shelf> ChipShelves(Transform r)
        {
            for (int k = 0; k < 4; k++)
                yield return new Shelf { frame = Frame(r, new Vector3(-.29f, .285f + k * .36f, .15f), Vector3.right, Vector3.back, .58f), length = .58f, depth = .3f, height = .33f, family = "bags", tilt = true };
        }

        // ------------------------------------------------------------------ filling shelves with products
        internal static Part Get(string n) => parts != null && parts.TryGetValue(n, out var p) ? p : null;
        struct Item { public string prefix; public int variants; public float w, d, h; public bool stack; }
        static readonly Dictionary<string, Item> Families = new()
        {
            ["cans"] = new Item { prefix = "can_", variants = 8, w = .068f, d = .068f, h = .123f },
            ["cans_stack"] = new Item { prefix = "can_", variants = 8, w = .068f, d = .068f, h = .123f, stack = true },
            ["bottles"] = new Item { prefix = "bottle_", variants = 8, w = .07f, d = .07f, h = .228f },
            ["bottles_room"] = new Item { prefix = "bottle_", variants = 8, w = .07f, d = .07f, h = .228f },
            ["glass"] = new Item { prefix = "glassbottle_", variants = 0, w = .066f, d = .066f, h = .238f },
            ["bags"] = new Item { prefix = "bag_", variants = 8, w = .205f, d = .08f, h = .28f },
            ["boxes"] = new Item { prefix = "box_", variants = 8, w = .195f, d = .07f, h = .28f },
            ["boxes_small"] = new Item { prefix = "box_", variants = 8, w = .095f, d = .06f, h = .13f, stack = true },
            ["tins"] = new Item { prefix = "tin_", variants = 4, w = .079f, d = .079f, h = .11f, stack = true },
            ["candles"] = new Item { prefix = "candle_", variants = 4, w = .062f, d = .062f, h = .2f },
            ["packs"] = new Item { prefix = "pack_", variants = 8, w = .062f, d = .024f, h = .088f },
            ["ammo"] = new Item { prefix = "ammo_", variants = 8, w = .11f, d = .07f, h = .071f },
            ["ammo_stack"] = new Item { prefix = "ammo_", variants = 8, w = .11f, d = .07f, h = .071f, stack = true },
            ["guncases"] = new Item { prefix = "gun_case", variants = 0, w = 1.1f, d = .36f, h = .121f, stack = true },
            ["liquor"] = new Item { prefix = "liquor_", variants = 8, w = .085f, d = .085f, h = .32f },
            ["candy_flat"] = new Item { prefix = "candy_", variants = 8, w = .05f, d = .15f, h = .012f },
        };

        internal static void Fill(Shelf s, System.Random rnd, float damage, List<(Part p, Matrix4x4 m)> outList)
        {
            if (s.items != null) { outList.AddRange(s.items); return; }   // goods laid out with the fixture (garments, guns, place settings)
            if (!Families.TryGetValue(s.family, out var it)) return;
            // which variants this shelf carries: shelves hold facings of the same product side by side
            int blockLeft = 0; string cur = null; Part curPart = null; float w = it.w, dd = it.d, h = it.h;
            float x = .005f;
            while (x + it.w <= s.length)
            {
                if (blockLeft-- <= 0)
                {
                    blockLeft = 1 + rnd.Next(2, 5);
                    cur = Variant(it, s.family, rnd); curPart = Get(cur);
                    if (curPart == null) return;
                    w = it.w; dd = it.d; h = it.h;
                    if (cur == "box_2") { w = .095f; dd = .06f; h = .135f; }
                    if (cur == "box_3") { w = .145f; dd = .075f; h = .215f; }
                    if (s.family == "boxes_small") { cur = "box_2"; curPart = Get(cur); w = .095f; dd = .06f; h = .135f; }
                    if (h > s.height) { if (s.family != "bags" && s.family != "boxes") return; }
                }
                // an empty facing here and there; more where the store is struggling
                bool gap = rnd.NextDouble() < .02 + damage * .18;
                int rows = Mathf.Min(Mathf.Max(1, Mathf.FloorToInt(s.depth / (dd + .004f))), s.family == "packs" ? 1 : s.family == "candy_flat" ? 1 : 2);   // only what a customer can see: two deep
                int keep = gap ? rnd.Next(0, rows / 2) : rows - (rnd.NextDouble() < .3 ? 1 : 0);   // the front row is often pulled
                int layers = it.stack && h * 2 + .01f < s.height ? (s.family == "cans_stack" ? Mathf.Min(4, Mathf.FloorToInt(s.height / (h + .002f))) : (rnd.NextDouble() < .6 ? 2 : 1)) : 1;
                for (int r = rows - keep; r < rows; r++)
                    for (int l = 0; l < layers; l++)
                    {
                        float jx = (float)(rnd.NextDouble() - .5) * .006f, jz = (float)(rnd.NextDouble() - .5) * .01f;
                        float yaw = 180 + (float)(rnd.NextDouble() - .5) * 6f;
                        if (it.prefix == "can_" || it.prefix == "tin_" || it.prefix == "bottle_" || it.prefix == "candle_") yaw = 180 + (float)(rnd.NextDouble() - .5) * 40f;
                        var local = new Vector3(x + w / 2 + jx, l * (h + .002f), dd / 2 + .004f + r * (dd + .004f) + jz);
                        var rot = Quaternion.Euler(0, yaw, 0);
                        if (s.family == "candy_flat") { rot = Quaternion.Euler(-90, 180, 0); local.z -= dd / 2; }
                        if (s.tilt) rot = Quaternion.Euler(-14, 180, 0);
                        // damage: a product knocked over at the front
                        if (r == rows - keep && damage > .3f && rnd.NextDouble() < damage * .06 && l == 0) { rot = Quaternion.Euler(0, yaw, 90); local.y += w / 2; }
                        outList.Add((curPart, s.frame * Matrix4x4.TRS(local, rot, Vector3.one)));
                    }
                x += w + .006f;
            }
        }
        static string Variant(Item it, string family, System.Random rnd)
        {
            if (family == "guncases") return "gun_case";
            if (family == "glass") return rnd.Next(2) == 0 ? "glassbottle_1" : "glassbottle_4";
            if (family == "boxes") { int[] big = { 0, 1, 3, 4, 5, 6, 7 }; return "box_" + big[rnd.Next(big.Length)]; }
            return it.prefix + rnd.Next(it.variants);
        }
    }

    // Builds and drops a store's merchandise as the player comes and goes.
    internal sealed class BodegaContents : MonoBehaviour
    {
        List<BodegaInterior.Shelf> shelves; int seed; BodegaInterior.Theme theme; int zone;
        GameObject built; readonly List<Mesh> meshes = new();
        public int Items { get; private set; }
        public float Gain => lastGain;
        public int LightCount => lights?.Count ?? 0;
        public float BuildMs { get; private set; }
        internal static float BuildRadius = 32, DropRadius = 46;
        internal void Setup(List<BodegaInterior.Shelf> s, int seed, BodegaInterior.Theme th, int zone, List<Light> lights, float w, float d, float h)
        {
            shelves = s; this.seed = seed; theme = th; this.zone = zone; this.lights = lights; W = w; D = d; H = h;
            baseLumens = new float[lights.Count]; for (int i = 0; i < lights.Count; i++) baseLumens[i] = lights[i].intensity;
        }
        List<Light> lights; float[] baseLumens; float W, D, H, lastGain = -1;
        // Indoors the camera adapts to shop lighting (the interior volume's exposure); the lights rise with it, so a lit
        // shop seen from the night street is bright but not blinding, and bright enough indoors at the indoor exposure.
        void Adapt(Vector3 eye)
        {
            var p = transform.InverseTransformPoint(eye);
            float outside = Mathf.Max(Mathf.Abs(p.x) - W / 2, Mathf.Max(-p.z, p.z - D), Mathf.Max(-p.y, p.y - H));
            float t = Mathf.Clamp01(1 - outside / 2.5f);
            float gain = Mathf.Lerp(1f, BodegaInterior.LightGain, t * t);
            if (Mathf.Abs(gain - lastGain) < .01f) return; lastGain = gain;
            for (int i = 0; i < lights.Count; i++) if (lights[i]) lights[i].intensity = baseLumens[i] * gain;
        }

        void Update()
        {
            var cam = Camera.main; if (!cam || shelves == null) return;
            if (lights != null) Adapt(cam.transform.position);
            float d = (cam.transform.position - transform.position).magnitude;
            if (!built && d < BuildRadius) Build();
            else if (built && d > DropRadius) Drop();
        }

        bool building;
        void Build()
        {
            if (building) return; building = true; built = new GameObject("Merchandise"); built.transform.SetParent(transform, false);
            StartCoroutine(BuildOverFrames());
        }

        // spread over frames (a few milliseconds each) so walking up to a shop never hitches
        System.Collections.IEnumerator BuildOverFrames()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); float total = 0;
            var rnd = new System.Random(seed * 7 + 3);
            var items = new List<(BodegaInterior.Part p, Matrix4x4 m)>();
            int i = 0;
            while (i < shelves.Count)
            {
                BodegaInterior.Fill(shelves[i++], rnd, theme.damage, items);
                if (sw.Elapsed.TotalMilliseconds > 3) { total += (float)sw.Elapsed.TotalMilliseconds; yield return null; sw.Restart(); }
            }
            Items = items.Count;
            var toLocal = transform.worldToLocalMatrix;
            var groups = new Dictionary<Material, List<CombineInstance>>();
            foreach (var (p, m) in items)
                for (int k = 0; k < p.mesh.subMeshCount && k < p.mats.Length; k++)
                {
                    if (!groups.TryGetValue(p.mats[k], out var list)) groups[p.mats[k]] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = p.mesh, subMeshIndex = k, transform = toLocal * m });
                }
            // one mesh per material, in chunks: thousands of products cost a handful of draw calls
            foreach (var g in groups)
                for (int start = 0; start < g.Value.Count; start += 1500)
                {
                    if (!built) yield break;
                    var chunk = g.Value.GetRange(start, Mathf.Min(1500, g.Value.Count - start)).ToArray();
                    var mesh = new Mesh { name = "merch " + g.Key.name, indexFormat = IndexFormat.UInt32 };
                    mesh.CombineMeshes(chunk, true, true); mesh.RecalculateBounds(); meshes.Add(mesh);
                    var go = new GameObject(g.Key.name); go.transform.SetParent(built.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = g.Key;
                    mr.shadowCastingMode = ShadowCastingMode.Off;   // tiny shadows cost more than they show
                    if (sw.Elapsed.TotalMilliseconds > 3) { total += (float)sw.Elapsed.TotalMilliseconds; yield return null; sw.Restart(); }
                }
            BuildMs = total + (float)sw.Elapsed.TotalMilliseconds; building = false;
        }

        void Drop() { StopAllCoroutines(); building = false; foreach (var m in meshes) if (m) Destroy(m); meshes.Clear(); if (built) Destroy(built); built = null; }
        void OnDestroy() => Drop();
    }
}
