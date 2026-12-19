// Clothing boutiques and sneaker stores, gun shops, and restaurants / Cuban cafeterias / fast food / bars, fitted out
// the same way as the bodegas: modelled kits in Resources/Bodega (clothing.glb, gunshop.glb, restaurant.glb, plus the
// game's own weapon models in game_guns.glb), laid out from the store's size, neighbourhood and seed (so the same store
// always comes out the same), with the small goods built only while the player is close and merged per material.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal static partial class BodegaInterior
    {
        public static bool Fits(string category) => category is "pawn" or "boutique" or "sneaker" or "gun" or "restaurant" or "cafeteria" or "fastfood" or "bar";

        internal static float ShopLumens = .5f;
        static Material marbleMat, concreteMat, woodMat, terrazzoMat, clothingPosters, restPosters, gunPosters;
        static void ResetShops() { marbleMat = concreteMat = woodMat = terrazzoMat = clothingPosters = restPosters = gunPosters = null; }
        static void LoadShopSurfaces()
        {
            if (marbleMat) return;
            marbleMat = Tiled("marble", null, .85f, 1.6f);
            concreteMat = Tiled("concrete_polished", null, .55f, 3f);
            woodMat = Tiled("wood_floor", null, .45f, 2f);
            terrazzoMat = Tiled("terrazzo", null, .6f, 1.5f);
            clothingPosters = Tiled("clothing_posters", null, .3f, 1);
            restPosters = Tiled("rest_posters", null, .3f, 1);
            gunPosters = Tiled("gun_posters", null, .3f, 1);
        }

        // ------------------------------------------------------------------ shared pieces
        static Matrix4x4 At(Transform t, Vector3 local, Quaternion rot) => t.localToWorldMatrix * Matrix4x4.TRS(local, rot, Vector3.one);
        static void Put(List<(Part p, Matrix4x4 m)> l, string name, Matrix4x4 m) { var p = Get(name); if (p != null) l.Add((p, m)); }
        static float Rand(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        static T Pick<T>(System.Random r, params T[] xs) => xs[r.Next(xs.Length)];

        // a fixture backed onto a wall: wallPoint is on the wall's face, inward points into the room
        static GameObject OnWall(Transform parent, string name, Vector3 wallPoint, Vector3 inward, Result res, bool solid = true)
        {
            var p = Get(name); if (p == null) { res.report.Add("missing part " + name); return null; }
            return Place(parent, name, wallPoint + inward * (-p.bounds.min.z + .005f), inward, res, solid);
        }

        static float ShopShell(Transform root, float W, float D, float H, Material floor, Color floorTint, Color wallTint, bool drop, Result res, bool panoramaRear = false)
        {
            float xL = -W / 2 + .12f, xR = W / 2 - .12f, zBack = D - .12f;
            Surface(root, new Vector3(0, FloorY, D / 2), Vector3.up, Vector3.forward, W - .24f, D - .1f, floor, floorTint, res);
            Surface(root, new Vector3(xL + .002f, H / 2, D / 2), Vector3.right, Vector3.up, D - .1f, H, wallMat, wallTint, res);
            Surface(root, new Vector3(xR - .002f, H / 2, D / 2), Vector3.left, Vector3.up, D - .1f, H, wallMat, wallTint, res);
            if (!panoramaRear) Surface(root, new Vector3(0, H / 2, zBack - .002f), Vector3.back, Vector3.up, W - .24f, H, wallMat, wallTint, res);
            float ceil = drop ? H - .05f : H - .002f;
            Surface(root, new Vector3(0, ceil, D / 2), Vector3.down, Vector3.forward, W - .24f, D - .1f, drop ? ceilingMat : wallMat, drop ? Color.white : wallTint * .9f, res);
            return ceil;
        }

        static void ShopLights(Transform root, float W, float zFrom, float zTo, float ceil, float kelvin, float lumens, Result res)
        {
            int cols = W > 11 ? 2 : 1;
            for (float z = zFrom; z < zTo; z += 4.4f)
                for (int c = 0; c < cols; c++)
                    AddLight(root, new Vector3(cols == 1 ? 0 : (c == 0 ? -W / 4 : W / 4), ceil - 1.1f, z), kelvin, lumens * ShopLumens, Mathf.Max(W * .7f, 7), res);
        }

        static void PosterOf(Transform root, Material atlas, Vector3 centre, Vector3 facing, float w, float h, int tile, Result res)
        {
            var mesh = new Mesh { name = "poster" }; var right = Vector3.Cross(Vector3.up, -facing).normalized; var up = Vector3.up;
            var c = centre + facing * .004f;
            mesh.vertices = new[] { c - right * w / 2 - up * h / 2, c - right * w / 2 + up * h / 2, c + right * w / 2 + up * h / 2, c + right * w / 2 - up * h / 2 };
            float u0 = (tile % 4) * .25f, v1 = 1 - (tile / 4) * .5f, v0 = v1 - .5f;
            mesh.uv = new[] { new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u0 + .25f, v1), new Vector2(u0 + .25f, v0) };
            mesh.normals = new[] { facing, facing, facing, facing }; mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 }; mesh.RecalculateBounds(); res.owned.Add(mesh);
            var go = new GameObject("poster"); go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = atlas; mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void ExposureVolume(Transform root, float W, float D, float H)
        {
            var vgo = new GameObject("Interior exposure"); vgo.transform.SetParent(root, false);
            vgo.transform.localPosition = new Vector3(0, H / 2, D / 2);
            var bc = vgo.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(W - .3f, H, D - .3f);
            var vol = vgo.AddComponent<Volume>(); vol.isGlobal = false; vol.priority = 50; vol.blendDistance = 2.5f; vol.sharedProfile = InteriorProfile();
        }

        static void Troffers(Transform fx, float W, float D, float zTo, float ceil, Result res)
        {
            for (float z = 2.2f; z < zTo; z += 2.4f)
                for (float x = -W / 2 + 2.2f; x < W / 2 - 1.5f; x += 3.2f)
                    Place(fx, "troffer", new Vector3(x, ceil - .08f, z), Vector3.forward, res, false);
        }

        static Color Pastel(System.Random r) => Pick(r, new Color(.98f, .86f, .72f), new Color(.76f, .9f, .85f), new Color(.98f, .9f, .62f), new Color(.86f, .8f, .94f), new Color(.95f, .78f, .74f));

        // ------------------------------------------------------------------ entry point for the new categories
        internal static Result BuildShop(Transform R, StoreData d, float W, float D, float H, int zone)
        {
            Load(); LoadShopSurfaces();
            var res = new Result();
            var rnd = new System.Random(d.seed * 37 + 5);
            var th = ThemeFor(zone, rnd);
            var root = new GameObject("Shop fit-out · " + d.category).transform; root.SetParent(R, false);
            var fx = new GameObject("Fixtures").transform; fx.SetParent(root, false);
            var shelves = new List<Shelf>();
            var items = new List<(Part p, Matrix4x4 m)>();
            switch (d.category)
            {
                case "boutique": case "sneaker": Clothing(root, fx, d, W, D, H, zone, rnd, res, shelves, items, ref th); break;
                case "pawn":case "gun": GunShop(root, fx, R, d, W, D, H, zone, rnd, res, shelves, items, ref th); break;
                default: Eatery(root, fx, d, W, D, H, zone, rnd, res, shelves, items, ref th); break;
            }
            ExposureVolume(root, W, D, H);
            if (items.Count > 0) shelves.Add(new Shelf { items = items, family = "items" });
            var contents = root.gameObject.AddComponent<BodegaContents>();
            contents.Setup(shelves, d.seed, th, zone, res.lights, W, D, H);
            res.report.Add($"{d.category}: {shelves.Count} merchandise runs, {items.Count} placed goods");
            return res;
        }

        // ================================================================== CLOTHING (boutique, sneaker)
        static readonly string[] GarmentKinds = { "tee", "hoodie", "jacket", "guayabera", "pants" };
        static float GarmentPitch(string k) => k switch { "hoodie" => .085f, "jacket" => .09f, "pants" => .05f, "guayabera" => .06f, _ => .055f };
        static string Garment(string kind, int v) => kind + "_" + (kind == "tee" ? v % 8 : v % 4);
        static string GarmentFor(int zone, System.Random r)
        {
            int k = r.Next(100);
            return zone switch
            {
                5 => k < 35 ? "guayabera" : k < 60 ? "tee" : k < 75 ? "pants" : k < 88 ? "hoodie" : "jacket",
                1 or 4 => k < 30 ? "jacket" : k < 55 ? "tee" : k < 75 ? "pants" : k < 88 ? "guayabera" : "hoodie",
                2 => k < 35 ? "hoodie" : k < 60 ? "jacket" : k < 80 ? "tee" : "pants",
                3 => k < 40 ? "tee" : k < 65 ? "hoodie" : k < 85 ? "pants" : "jacket",
                _ => GarmentKinds[r.Next(GarmentKinds.Length)],
            };
        }

        // side-hung garments along a rail: from/dir in the fixture's frame
        static void HangRail(List<(Part p, Matrix4x4 m)> items, Transform t, Vector3 from, Vector3 dir, float length, string kind, float fill, System.Random r)
        {
            float pitch = GarmentPitch(kind); int v = r.Next(8), block = 0;
            var rot = Quaternion.LookRotation(dir, Vector3.up);
            for (float s = pitch / 2; s < length; s += pitch)
            {
                if (block-- <= 0) { block = r.Next(2, 6); v = r.Next(8); }
                if (r.NextDouble() > fill) continue;
                var jitter = Quaternion.Euler(0, Rand(r, -4, 4), Rand(r, -1.5f, 1.5f));
                Put(items, Garment(kind, v), At(t, from + dir * s, rot * jitter));
            }
        }
        static void Folded(List<(Part p, Matrix4x4 m)> items, Transform t, Vector3 local, string name, int n, float h, System.Random r)
        {
            for (int k = 0; k < n; k++) Put(items, name, At(t, local + Vector3.up * (k * h), Quaternion.Euler(0, Rand(r, -3, 3) + (r.Next(2) == 0 ? 0 : 180), 0)));
        }
        static void ShoePair(List<(Part p, Matrix4x4 m)> items, Transform t, Vector3 local, float yaw, int v)
        {
            var rot = Quaternion.Euler(0, yaw, 0); var side = rot * Vector3.right; var fwd = rot * Vector3.forward;
            Put(items, "sneaker_" + v, At(t, local - side * .068f, rot * Quaternion.Euler(0, -4, 0)));
            Put(items, "sneaker_" + v, At(t, local + side * .068f + fwd * .03f, rot * Quaternion.Euler(0, 6, 0)));
        }

        static void Clothing(Transform root, Transform fx, StoreData d, float W, float D, float H, int zone, System.Random rnd, Result res, List<Shelf> shelves, List<(Part p, Matrix4x4 m)> items, ref Theme th)
        {
            bool sneaker = d.category == "sneaker";
            Material floor; Color ft = Color.white, wt; float kelvin, lumens, fill, damage; bool pendants;
            switch (zone)
            {
                case 1: floor = marbleMat; wt = new Color(.96f, .95f, .93f); kelvin = 3500; lumens = 520; fill = .6f; damage = 0; pendants = true; break;
                case 4: floor = woodMat; wt = new Color(.92f, .9f, .86f); kelvin = 3800; lumens = 480; fill = .7f; damage = 0; pendants = true; break;
                case 2: floor = concreteMat; ft = new Color(.75f, .77f, .8f); wt = new Color(.3f, .32f, .36f); kelvin = 5200; lumens = 460; fill = .95f; damage = .12f; pendants = false; break;
                case 3: floor = concreteMat; ft = new Color(.62f, .6f, .55f); wt = new Color(.72f, .74f, .66f); kelvin = 4300; lumens = 320; fill = .7f; damage = .55f; pendants = false; break;
                case 5: floor = terrazzoMat; wt = Pastel(rnd); kelvin = 3300; lumens = 440; fill = .88f; damage = .08f; pendants = true; break;
                default: floor = woodMat; wt = new Color(.9f, .9f, .9f); kelvin = 4000; lumens = 450; fill = .85f; damage = .05f; pendants = false; break;
            }
            th.damage = damage; th.wealth = zone == 1 ? .95f : zone == 4 ? .8f : th.wealth;
            float ceil = ShopShell(root, W, D, H, floor, ft, wt, !pendants, res, d.panoramaRear);
            float xR = W / 2 - .12f, zBack = D - .12f;
            int cs = rnd.Next(2) == 0 ? -1 : 1;

            // ---- cash wrap toward the back on one side; the clerk behind it
            var cashPos = new Vector3(cs * (W / 2 - 2.5f), FloorY, D - 3.0f);
            var cash = Place(fx, "cash_wrap", cashPos, Vector3.back, res);
            res.counter = cashPos + new Vector3(0, 0, -1.0f); res.clerk = cashPos + new Vector3(0, 0, .85f); res.clerkYaw = 180;
            for (int k = 0; k < 3; k++) Put(items, "shopping_bag_" + rnd.Next(4), At(fx, cashPos + new Vector3(-.5f + k * .36f, 0, .55f), Quaternion.Euler(0, 180 + Rand(rnd, -8, 8), 0)));
            Place(fx, zone == 5 || zone == 1 ? "neon_miami" : "neon_drip", new Vector3(cashPos.x, 2.75f, zBack - .02f), Vector3.back, res, false);

            // ---- fitting rooms and a mirror on the other side of the back wall
            OnWall(fx, "fitting_rooms", new Vector3(-cs * (W / 2 - 1.2f), FloorY, zBack), Vector3.back, res);
            OnWall(fx, "mirror_full", new Vector3(-cs * (W / 2 - 2.75f), FloorY, zBack), Vector3.back, res);

            // ---- wall fixtures: back wall between the mirror and the far corner, side walls from near the door
            var walls = new List<(Vector3 p, Vector3 inward)>();
            {
                float a = -cs * (W / 2 - 3.25f), b = cs * (W / 2 - .2f); int n = Mathf.FloorToInt(Mathf.Abs(b - a) / 1.22f);
                for (int k = 0; k < n; k++) walls.Add((new Vector3(a + cs * (.61f + k * 1.22f), FloorY, zBack), Vector3.back));
                foreach (int side in new[] { -1, 1 })
                {
                    float z1 = side == cs ? D - 4.0f : D - 1.6f;   // keep clear of the cash wrap and the fitting rooms
                    for (float z = 2.5f; z + .61f < z1; z += 1.22f) walls.Add((new Vector3(side * xR, FloorY, z + .61f), new Vector3(-side, 0, 0)));
                }
            }
            int wi = 0;
            foreach (var (p, inward) in walls)
            {
                wi++;
                bool shoes = sneaker ? (inward != Vector3.back || wi % 3 == 0) : (inward != Vector3.back && wi % 7 == 3);
                if (damage > .3f && rnd.NextDouble() < .15) continue;   // a bare stretch of wall
                var u = OnWall(fx, shoes ? "sneaker_wall" : "wall_unit", p, inward, res); if (!u) continue;
                var t = u.transform;
                if (shoes)
                {
                    int v = rnd.Next(8);
                    for (int k = 0; k < 5; k++)
                        for (int s = -1; s <= 1; s++)
                        {
                            if (rnd.NextDouble() > fill + .1f) continue;
                            if (rnd.Next(3) == 0) v = rnd.Next(8);
                            Put(items, "sneaker_" + v, At(t, new Vector3(s * .36f, .556f + k * .36f, .13f), Quaternion.Euler(0, 90 + Rand(rnd, -6, 6), 0)));
                        }
                    continue;
                }
                // faceouts: tops on the upper bar, two of trousers or one jacket on the lower, folded goods on the shelf
                string top = GarmentFor(zone, rnd); if (top == "pants" || top == "jacket") top = zone == 5 ? "guayabera" : "tee";
                int tv = rnd.Next(8);
                for (int k = 0; k < 4; k++) if (rnd.NextDouble() < fill + .15f) Put(items, Garment(top, tv + (k == 0 ? 0 : rnd.Next(2))), At(t, new Vector3(0, 1.86f, .24f - k * .045f), Quaternion.Euler(0, Rand(rnd, -2, 2), 0)));
                if (rnd.Next(2) == 0)
                {
                    int pv = rnd.Next(4);
                    foreach (float x in new[] { -.29f, .29f }) for (int k = 0; k < 3; k++) if (rnd.NextDouble() < fill + .15f) Put(items, "pants_" + ((pv + (x > 0 ? 1 : 0)) % 4), At(t, new Vector3(x, 1.06f, .24f - k * .03f), Quaternion.identity));
                }
                else
                {
                    string low = Pick(rnd, "jacket", "hoodie"); int lv = rnd.Next(4);
                    for (int k = 0; k < 4; k++) if (rnd.NextDouble() < fill + .15f) Put(items, Garment(low, lv), At(t, new Vector3(0, 1.06f, .24f - k * .05f), Quaternion.identity));
                }
                int fv = rnd.Next(8);
                for (int s = -1; s <= 1; s++)
                {
                    if (rnd.NextDouble() > fill) continue;
                    if (zone == 2 && rnd.Next(3) == 0) { Put(items, "cap_" + rnd.Next(4), At(t, new Vector3(s * .36f, 2.212f, .18f), Quaternion.Euler(0, 180, 0))); continue; }
                    Folded(items, t, new Vector3(s * .36f, 2.212f, .16f), "folded_tee_" + ((fv + s + 8) % 8), rnd.Next(2, 6), .032f, rnd);
                }
            }

            // ---- floor fixtures in a grid, a clear aisle from the door to the cash wrap
            float gx = W / 2 - 2.3f;
            for (float z = 3.1f; z <= D - 4.6f; z += 2.5f)
                for (float x = -gx; x <= gx + .01f; x += 2.3f)
                {
                    if (Mathf.Abs(x) < 1.15f) continue;
                    if (zone == 1 && rnd.NextDouble() < .3) continue;   // luxury floors breathe
                    int roll = rnd.Next(100); var pos = new Vector3(x, FloorY, z);
                    if (sneaker)
                    {
                        if (roll < 40)
                        {
                            var tbl = Place(fx, "display_table", pos, Vector3.back, res); if (!tbl) continue;
                            for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) if (rnd.NextDouble() < fill + .1f) ShoePair(items, tbl.transform, new Vector3(-.5f + i * .33f, .781f, -.18f + j * .36f), 90 + Rand(rnd, -20, 20), rnd.Next(8));
                            for (int i = 0; i < 3; i++) Folded(items, tbl.transform, new Vector3(-.42f + i * .42f, .191f, 0), "shoebox_" + rnd.Next(4), rnd.Next(1, 3), .131f, rnd);
                        }
                        else if (roll < 65)
                        {
                            var tbl = Place(fx, "display_table_small", pos, Vector3.back, res); if (!tbl) continue;
                            for (int i = 0; i < 3; i++) ShoePair(items, tbl.transform, new Vector3(-.3f + i * .3f, .601f, 0), 90 + Rand(rnd, -25, 25), rnd.Next(8));
                        }
                        else if (roll < 82) Place(fx, "bench_ottoman", pos, rnd.Next(2) == 0 ? Vector3.back : Vector3.right, res);
                        else
                        {
                            var rr = Place(fx, "round_rack", pos, Vector3.back, res); if (!rr) continue;
                            RoundRack(items, rr.transform, rnd.Next(2) == 0 ? "hoodie" : "tee", fill, rnd);
                        }
                    }
                    else
                    {
                        if (roll < 40)
                        {
                            var along = rnd.Next(3) == 0 ? Vector3.right : Vector3.forward;
                            var rk = Place(fx, "rail_rack", pos, along, res); if (!rk) continue;
                            HangRail(items, rk.transform, new Vector3(-.58f, 1.462f, 0), Vector3.right, 1.16f, GarmentFor(zone, rnd), fill, rnd);
                        }
                        else if (roll < 65)
                        {
                            var rr = Place(fx, "round_rack", pos, Vector3.back, res); if (!rr) continue;
                            RoundRack(items, rr.transform, GarmentFor(zone, rnd), fill, rnd);
                        }
                        else if (roll < 90)
                        {
                            var tbl = Place(fx, "display_table", pos, Vector3.back, res); if (!tbl) continue;
                            int v = rnd.Next(8); bool jeans = rnd.Next(3) == 0;
                            for (int i = 0; i < 4; i++)
                                for (int j = 0; j < 3; j++)
                                {
                                    if (rnd.NextDouble() > fill) continue;
                                    if (rnd.Next(3) == 0) v = rnd.Next(8);
                                    Folded(items, tbl.transform, new Vector3(-.48f + i * .32f, .781f, -.26f + j * .26f), jeans ? "folded_jeans_" + v % 4 : "folded_tee_" + v, rnd.Next(2, zone == 1 ? 4 : 8), .032f, rnd);
                                }
                            for (int i = 0; i < 3; i++) if (rnd.NextDouble() < fill) Folded(items, tbl.transform, new Vector3(-.42f + i * .42f, .191f, 0), "folded_jeans_" + rnd.Next(4), rnd.Next(2, 5), .032f, rnd);
                        }
                        else
                        {
                            var tbl = Place(fx, "display_table_small", pos, Vector3.back, res); if (!tbl) continue;
                            for (int i = 0; i < 4; i++) Put(items, "cap_" + rnd.Next(4), At(tbl.transform, new Vector3(-.36f + i * .24f, .601f, .04f), Quaternion.Euler(0, 180 + Rand(rnd, -15, 15), 0)));
                        }
                    }
                }

            // ---- mannequins in the windows, a holo display in the trendier shops
            int mq = sneaker ? 1 : 2;
            for (int k = 0; k < mq; k++) Place(fx, "mannequin_" + rnd.Next(4), new Vector3((k == 0 ? -1 : 1) * Mathf.Min(W / 2 - 1.6f, 3.6f), FloorY, 1.25f), Vector3.back, res);
            if (zone == 2 || zone == 1 || sneaker) Place(fx, "holo_display", new Vector3(mq == 1 ? Mathf.Min(W / 2 - 1.6f, 3.6f) : cs * 1.75f, FloorY, 1.3f), Vector3.back, res);

            // ---- posters near the door, cartons in rougher stores
            foreach (int side in new[] { -1, 1 }) PosterOf(root, clothingPosters, new Vector3(side * (xR - .003f), 1.7f, 1.4f), new Vector3(-side, 0, 0), .8f, 1.2f, rnd.Next(8), res);
            if (damage > .3f)
                for (int k = 0; k < 3; k++)
                {
                    var p = new Vector3(cs * (W / 2 - .7f - k * .55f), FloorY, D - 1.2f);
                    Place(fx, k % 2 == 0 ? "carton_large" : "carton_small", p, Quaternion.Euler(0, rnd.Next(-15, 15), 0) * Vector3.forward, res, false);
                }

            // ---- light: pendants over the floor in the warmer shops, troffers in the others
            if (pendants)
                for (float z = 3.1f; z <= D - 4.6f; z += 2.5f) foreach (float x in new[] { -W / 4, W / 4 }) Place(fx, "pendant_lamp", new Vector3(x, ceil, z), Vector3.forward, res, false);
            else Troffers(fx, W, D, D - 1.5f, ceil, res);
            ShopLights(root, W, 2.0f, D - .8f, ceil, kelvin, lumens, res);
            res.report.Add($"clothing ({(sneaker ? "sneakers" : "boutique")}) zone {zone}");
        }

        static void RoundRack(List<(Part p, Matrix4x4 m)> items, Transform t, string kind, float fill, System.Random r)
        {
            int n = kind == "hoodie" || kind == "jacket" ? 16 : 20, v = r.Next(8);
            for (int i = 0; i < n; i++)
            {
                if (r.NextDouble() > fill) continue;
                if (i % 4 == 0) v = r.Next(8);
                float a = i * Mathf.PI * 2 / n;
                var pos = new Vector3(.45f * Mathf.Cos(a), 1.312f, .45f * Mathf.Sin(a));
                var tangent = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
                Put(items, Garment(kind, v), At(t, pos, Quaternion.LookRotation(tangent, Vector3.up) * Quaternion.Euler(0, 0, Rand(r, -1, 1))));
            }
        }

        // ================================================================== GUN SHOP
        static readonly string[] Pistols = { "gun_pistol", "gun_pistol", "gun_revolver", "gun_smartpistol", "gun_ew01" };
        static readonly string[] LongGuns = { "gun_rifle", "gun_shotgun", "gun_smg", "gun_energyrifle", "gun_ew02", "gun_ew03", "gun_ew05", "gun_ew06" };

        static void Upright(List<(Part p, Matrix4x4 m)> items, Transform t, Vector3 baseLocal, string gun, float lean)
        {
            var p = Get(gun); if (p == null) return;
            // muzzle (local -x) up; the butt rests on the base point
            var rot = Quaternion.Euler(lean, 0, 0) * Quaternion.Euler(0, 0, -90);
            Put(items, gun, At(t, baseLocal + Vector3.up * p.bounds.max.x, rot));
        }

        static void GunShop(Transform root, Transform fx, Transform R, StoreData d, float W, float D, float H, int zone, System.Random rnd, Result res, List<Shelf> shelves, List<(Part p, Matrix4x4 m)> items, ref Theme th)
        {
            Material floor; Color ft = Color.white, wt; float kelvin, lumens, damage; int faction;
            switch (zone)
            {
                case 1: floor = woodMat; wt = new Color(.22f, .24f, .27f); kelvin = 4000; lumens = 500; damage = 0; faction = 4; break;
                case 4: floor = woodMat; ft = new Color(.85f, .8f, .74f); wt = new Color(.78f, .74f, .66f); kelvin = 4000; lumens = 460; damage = 0; faction = 4; break;
                case 2: floor = concreteMat; ft = new Color(.72f, .74f, .78f); wt = new Color(.36f, .38f, .42f); kelvin = 5400; lumens = 440; damage = .2f; faction = 5; break;
                case 3: floor = concreteMat; ft = new Color(.6f, .58f, .52f); wt = new Color(.56f, .57f, .5f); kelvin = 4300; lumens = 320; damage = .6f; faction = 6; break;
                case 5: floor = terrazzoMat; wt = new Color(.86f, .8f, .68f); kelvin = 3800; lumens = 420; damage = .1f; faction = 7; break;
                default: floor = concreteMat; wt = new Color(.6f, .6f, .62f); kelvin = 4500; lumens = 420; damage = .15f; faction = 4; break;
            }
            th.damage = damage;
            float ceil = ShopShell(root, W, D, H, floor, ft, wt, true, res, d.panoramaRear);
            float xR = W / 2 - .12f, zBack = D - .12f;
            int cs = rnd.Next(2) == 0 ? -1 : 1;
            float zc = D - 3.6f;   // the glass-case counter line; staff and the long guns behind it

            // ---- glass display cases across the shop, a staff gap at one end
            int nCases = Mathf.Max(1, Mathf.FloorToInt((W - 3.2f - 1.0f) / 1.82f));
            float xa = -cs * (W / 2 - 1.6f);
            var cases = new List<Transform>();
            for (int k = 0; k < nCases; k++)
            {
                var c = Place(fx, "glass_case", new Vector3(xa + cs * (.9f + k * 1.82f), FloorY, zc), Vector3.back, res); if (!c) continue;
                cases.Add(c.transform);
                var t = c.transform;
                if (k == nCases / 2 && nCases > 2)
                {   // accessories: magazines, scopes, holsters
                    for (int i = 0; i < 6; i++) Put(items, i % 2 == 0 ? "magazine_pistol" : "magazine_rifle", At(t, new Vector3(-.75f + i * .1f, .79f, -.1f), Quaternion.Euler(0, 0, 90) * Quaternion.Euler(90, 0, 0)));
                    for (int i = 0; i < 2; i++) Put(items, "scope_boxed", At(t, new Vector3(.05f + i * .4f, .776f, -.12f), Quaternion.identity));
                    for (int i = 0; i < 4; i++) Put(items, "holster", At(t, new Vector3(-.7f + i * .4f, .79f, .14f), Quaternion.Euler(90, 0, 0)));
                    continue;
                }
                for (int row = 0; row < 2; row++)
                    for (int i = 0; i < 6; i++)
                    {
                        if (damage > .4f && rnd.NextDouble() < damage * .35) continue;   // sold or never restocked
                        string g = Pick(rnd, Pistols);
                        var rot = Quaternion.Euler(0, Rand(rnd, -12, 12) + (row == 0 ? 0 : 180), 0) * Quaternion.Euler(90, 0, 0);
                        Put(items, g, At(t, new Vector3(-.68f + i * .27f, .791f, row == 0 ? -.2f : .2f), rot));
                    }
            }
            if (cases.Count > 0)
            {
                var mid = cases[cases.Count / 2]; var mp = R.InverseTransformPoint(mid.position);
                res.counter = new Vector3(mp.x, 0, zc - .9f); res.clerk = new Vector3(mp.x, 0, zc + .85f); res.clerkYaw = 180;
                // on the glass: ear defenders, a case and a few boxes of ammunition
                Put(items, "ear_protection", At(cases[0], new Vector3(.4f, 1.016f, 0), Quaternion.Euler(0, Rand(rnd, -20, 20), 0)));
                for (int i = 0; i < 3; i++) Put(items, "ammo_" + rnd.Next(8), At(cases[cases.Count - 1], new Vector3(-.5f + i * .14f, 1.016f, .05f), Quaternion.Euler(0, 180 + Rand(rnd, -10, 10), 0)));
                if (cases.Count > 1) Put(items, "gun_marksman", At(cases[1], new Vector3(0, 1.03f, 0), Quaternion.Euler(0, Rand(rnd, -8, 8), 0) * Quaternion.Euler(90, 0, 0)));
            }

            // ---- behind the counter: long guns on slatwall along the back wall
            for (float x = -W / 2 + .75f; x < W / 2 - .7f; x += 1.22f)
            {
                var gw = OnWall(fx, "gun_wall", new Vector3(x, FloorY, zBack), Vector3.back, res, true); if (!gw) continue;
                foreach (float y in new[] { .9f, 1.3f, 1.7f, 2.1f })
                {
                    if (rnd.NextDouble() < .08 + damage * .3) continue;
                    string g = Pick(rnd, LongGuns);
                    Put(items, g, At(gw.transform, new Vector3(0, y - .045f, .05f), Quaternion.Euler(0, rnd.Next(4) == 0 ? 180 : 0, 0)));
                }
            }
            // racks of upright long guns on the far side wall, a gunsmith's bench and a safe on the near one
            for (float z = zc + .9f; z + .6f < zBack - .2f; z += 1.25f)
            {
                var rk = OnWall(fx, "long_gun_rack", new Vector3(-cs * xR, FloorY, z + .6f), new Vector3(cs, 0, 0), res); if (!rk) continue;
                for (int s = 0; s < 12; s += 1 + rnd.Next(2))
                {
                    if (rnd.NextDouble() < damage * .3) continue;
                    Upright(items, rk.transform, new Vector3(.55f - s * .1f, .132f, -.02f), Pick(rnd, LongGuns), Rand(rnd, -6, -2));
                }
            }
            {
                var wb = OnWall(fx, "workbench", new Vector3(cs * xR, FloorY, zBack - 1.1f), new Vector3(-cs, 0, 0), res);
                if (wb)
                {
                    var t = wb.transform;
                    Put(items, "gun_pistol", At(t, new Vector3(-.2f, .93f, .05f), Quaternion.Euler(0, 30, 0) * Quaternion.Euler(90, 0, 0)));
                    Put(items, "magazine_pistol", At(t, new Vector3(.05f, .926f, .1f), Quaternion.Euler(0, 70, 90) * Quaternion.Euler(90, 0, 0)));
                    Put(items, Pick(rnd, LongGuns), At(t, new Vector3(-.1f, .93f, -.15f), Quaternion.Euler(0, 180 + Rand(rnd, -6, 6), 0) * Quaternion.Euler(90, 0, 0)));
                    for (int i = 0; i < 2; i++) Put(items, "ammo_" + rnd.Next(8), At(t, new Vector3(.4f + i * .13f, .91f, -.05f), Quaternion.Euler(0, Rand(rnd, -30, 30), 0)));
                }
                OnWall(fx, "gun_safe", new Vector3(cs * xR, FloorY, zc + 1.0f), new Vector3(-cs, 0, 0), res);
            }

            // ---- the sales floor: ammunition gondolas on one wall, locked long-gun cabinets on the other, a centre run
            float zEnd = zc - 1.3f;
            for (float z = 2.6f; z + 1.22f < zEnd; z += 1.22f)
            {
                var g = Place(fx, "gondola_wall", new Vector3(-cs * (W / 2 - .12f - .27f), FloorY, z + .61f), new Vector3(cs, 0, 0), res); if (!g) continue;
                foreach (var s in GondolaShelves(g.transform, true, rnd, th, zone)) { s.family = AmmoFamily(s, R, rnd); shelves.Add(s); }
            }
            for (float z = 2.6f; z + 1.0f < zEnd; z += 1.05f)
            {
                var cab = OnWall(fx, "locked_cabinet", new Vector3(cs * xR, FloorY, z + .5f), new Vector3(-cs, 0, 0), res); if (!cab) continue;
                for (int i = 0; i < 5; i++) if (rnd.NextDouble() > damage * .4) Upright(items, cab.transform, new Vector3(-.34f + i * .17f, .03f, 0), Pick(rnd, LongGuns), Rand(rnd, -3, 3));
            }
            {
                int secs = Mathf.Clamp(Mathf.FloorToInt((zEnd - 4.0f) / 1.22f), 0, 4); float za = 3.6f;
                for (int k = 0; k < secs; k++)
                {
                    var g = Place(fx, "gondola_centre", new Vector3(cs * W / 4, FloorY, za + .45f + .61f + k * 1.22f), Vector3.right, res); if (!g) continue;
                    foreach (var s in GondolaShelves(g.transform, false, rnd, th, zone)) { s.family = AmmoFamily(s, R, rnd); shelves.Add(s); }
                }
                if (secs > 0)
                {
                    var cap = Place(fx, "gondola_endcap", new Vector3(cs * W / 4, FloorY, za + .25f), Vector3.back, res);
                    if (cap) foreach (var s in EndcapShelves(cap.transform, rnd)) { s.family = "ammo_stack"; shelves.Add(s); }
                }
            }

            // ---- banners, range rules, shutters in the rougher districts
            PosterOf(root, gunPosters, new Vector3(cs * (xR - .003f), 2.65f, Mathf.Max(2.0f, zEnd - .4f) * .5f + 1.0f), new Vector3(-cs, 0, 0), .7f, 1.05f, faction, res);
            PosterOf(root, gunPosters, new Vector3(0, 2.88f, zBack - .003f), Vector3.back, .55f, .82f, faction, res);
            PosterOf(root, gunPosters, new Vector3(-cs * (xR - .003f), 2.6f, 1.4f), new Vector3(cs, 0, 0), .5f, .75f, 1, res);   // no loaded firearms
            PosterOf(root, gunPosters, new Vector3(cs * (xR - .003f), 1.75f, 1.4f), new Vector3(-cs, 0, 0), .5f, .75f, rnd.Next(2) == 0 ? 0 : 2, res);
            if (cases.Count > 0) PosterOf(root, gunPosters, new Vector3(cs * (xR - .003f), 2.75f, zc + 2.4f), new Vector3(-cs, 0, 0), .45f, .68f, 3, res);   // licence
            if (zone == 2 || zone == 3)
                foreach (int side in new[] { -1, 1 }) Place(fx, "roll_shutter", new Vector3(side * Mathf.Min(W / 4 + .6f, W / 2 - 1.3f), H - .35f, .25f), Vector3.forward, res, false);
            if (damage > .3f)
                for (int k = 0; k < 3; k++) Place(fx, k % 2 == 0 ? "carton_large" : "carton_small", new Vector3(-cs * (W / 2 - 1.2f - k * .55f), FloorY, zc + 1.2f + (k % 2) * .2f), Quaternion.Euler(0, rnd.Next(-20, 20), 0) * Vector3.forward, res, false);

            Troffers(fx, W, D, D - .8f, ceil, res);
            ShopLights(root, W, 2.0f, D - .8f, ceil, kelvin, lumens, res);
            Place(fx, "security_camera", new Vector3(cs * (W / 2 - .5f), ceil - .03f, .6f), Vector3.forward, res, false);
            Place(fx, "security_camera", new Vector3(-cs * (W / 2 - .5f), ceil - .03f, zc - .4f), Vector3.forward, res, false);
            res.report.Add($"gun shop zone {zone}: {cases.Count} cases");
        }
        static string AmmoFamily(Shelf s, Transform R, System.Random r)
        {
            float y = s.frame.GetColumn(3).y - R.position.y;
            if (y < .3f) return "guncases";
            return r.Next(4) == 0 ? "ammo_stack" : "ammo";
        }

        // ================================================================== RESTAURANTS, CUBAN CAFETERIAS, FAST FOOD, BARS
        static void Eatery(Transform root, Transform fx, StoreData d, float W, float D, float H, int zone, System.Random rnd, Result res, List<Shelf> shelves, List<(Part p, Matrix4x4 m)> items, ref Theme th)
        {
            string kind = d.category;   // restaurant, cafeteria, fastfood, bar
            bool lh = zone == 5, rich = zone == 1 || zone == 4, rough = zone == 3, ff = kind == "fastfood", bar = kind == "bar", cafe = kind == "cafeteria";
            Material floor = ff ? floorMat : lh ? terrazzoMat : rich ? woodMat : bar ? woodMat : concreteMat;
            Color ft = ff ? new Color(.95f, .9f, .86f) : rough ? new Color(.65f, .62f, .56f) : Color.white;
            Color wt = lh ? Pastel(rnd) : rich ? new Color(.9f, .87f, .8f) : bar ? new Color(.35f, .22f, .16f) : ff ? new Color(.98f, .95f, .9f) : rough ? new Color(.75f, .72f, .62f) : new Color(.85f, .84f, .8f);
            float kelvin = ff ? 4800 : bar ? 2700 : rich ? 3000 : 3300, lumens = ff ? 520 : bar ? 260 : rough ? 300 : 400;
            th.damage = rough ? .5f : zone == 2 ? .15f : .05f;
            bool drop = ff || (zone == 2 && !bar);
            float ceil = ShopShell(root, W, D, H, floor, ft, wt, drop, res, d.panoramaRear);
            float xR = W / 2 - .12f, zBack = D - .12f;
            int cs = rnd.Next(2) == 0 ? -1 : 1;

            string table = ff ? "table_square" : bar ? "table_two" : cafe ? "table_two" : rich ? "table_cloth" : lh ? "table_round" : "table_square";
            string chair = ff || zone == 2 || rough ? "chair_diner" : "chair_bistro";
            string booth = lh || rich ? "booth_green" : "booth";
            string[] dishes = lh || cafe ? new[] { "dish_ropavieja", "dish_picadillo", "dish_cubano" } : ff ? new[] { "dish_burger" } : rich ? new[] { "plate" } : new[] { "dish_burger", "dish_cubano", "dish_picadillo" };

            float zk;   // the counter line; the kitchen (or the back bar) behind it
            if (bar)
            {
                zk = zBack - 1.75f;
                int n = Mathf.Max(1, Mathf.FloorToInt((W - 2.6f) / 2.42f));
                for (int k = 0; k < n; k++)
                {
                    float x = -(n - 1) * 1.21f + k * 2.42f;
                    var bb = OnWall(fx, "back_bar", new Vector3(x, FloorY, zBack), Vector3.back, res);
                    if (bb) BackBarShelves(bb.transform, shelves);
                    var bc = Place(fx, "bar_counter", new Vector3(x, FloorY, zk), Vector3.back, res); if (!bc) continue;
                    if (k == n / 2) { var bp = StoreRoot(root).InverseTransformPoint(bc.transform.position); res.counter = new Vector3(bp.x, 0, zk - 1.1f); res.clerk = new Vector3(bp.x, 0, zk + .75f); res.clerkYaw = 180; Put(items, "beer_taps", At(bc.transform, new Vector3(.6f, 1.106f, -.12f), Quaternion.identity)); }
                    for (float s = -.9f; s <= .91f; s += .6f)
                    {
                        Place(fx, "bar_stool", bc.transform.parent.InverseTransformPoint(bc.transform.TransformPoint(new Vector3(s, 0, .8f))), Vector3.forward, res);
                        if (rnd.Next(3) == 0) Put(items, rnd.Next(2) == 0 ? "glass_water" : "liquor_" + (3 + rnd.Next(2)), At(bc.transform, new Vector3(s + Rand(rnd, -.1f, .1f), 1.106f, .2f), Quaternion.Euler(0, rnd.Next(360), 0)));
                    }
                }
                PosterOf(root, restPosters, new Vector3(cs * (xR - .003f), 1.7f, 2.0f), new Vector3(-cs, 0, 0), .6f, .9f, 5, res);   // jazz night
            }
            else
            {
                zk = D - 3.5f;
                // kitchen along the back wall
                var line = ff ? new[] { "kitchen_fridge", "prep_table", "griddle", "fryer", "fryer", "griddle", "sink", "prep_table", "kitchen_fridge" }
                              : new[] { "kitchen_fridge", "sink", "prep_table", "range", "griddle", "fryer", "prep_table", "range", "kitchen_fridge" };
                float cx = -W / 2 + .2f; float hoodFrom = float.NaN, hoodTo = float.NaN;
                foreach (var name in line)
                {
                    var p = Get(name); if (p == null) continue; float w = p.bounds.size.x;
                    if (cx + w > W / 2 - .2f) break;
                    OnWall(fx, name, new Vector3(cx + w / 2, FloorY, zBack), Vector3.back, res);
                    if (name is "range" or "griddle" or "fryer") { if (float.IsNaN(hoodFrom)) hoodFrom = cx; hoodTo = cx + w; }
                    cx += w + .02f;
                }
                if (!float.IsNaN(hoodFrom))
                    for (float x = hoodFrom + 1.3f; x - 1.3f < hoodTo - .3f; x += 2.6f) Place(fx, "hood", new Vector3(Mathf.Min(x, W / 2 - 1.45f), 2.0f, zBack - .52f), Vector3.back, res, false);
                OnWall(fx, "pot_rack", new Vector3(-cs * xR, FloorY, zBack - 1.7f), new Vector3(cs, 0, 0), res);

                // the counter half and the partition half
                float halfW = W / 2 - .12f;
                var wallPanelTheme = th; wallPanelTheme.wallTint = wt;
                WallPanel(fx, new Vector3(-cs * (halfW / 2 + .06f), H / 2, zk + .1f), halfW - .12f, H, .12f, wallPanelTheme, res);
                if (ff)
                {
                    var oc = Place(fx, "order_counter", new Vector3(cs * (W / 4), FloorY, zk), Vector3.back, res);
                    if (oc)
                    {
                        var p = StoreRoot(root).InverseTransformPoint(oc.transform.position);
                        res.counter = new Vector3(p.x, 0, zk - 1.1f); res.clerk = new Vector3(p.x, 0, zk + .8f); res.clerkYaw = 180;
                        for (int i = 0; i < 2; i++) Put(items, "ff_tray", At(oc.transform, new Vector3(-.3f + i * .5f, 1.106f, .1f), Quaternion.Euler(0, Rand(rnd, -10, 10), 0)));
                        Put(items, "napkin_holder", At(oc.transform, new Vector3(1.3f, 1.106f, .2f), Quaternion.identity));
                    }
                    OnWall(fx, "soda_fountain", new Vector3(cs * xR, FloorY, zk - 1.8f), new Vector3(-cs, 0, 0), res);
                    PosterOf(root, restPosters, new Vector3(cs * (W / 4) - .9f, 2.55f, zk + .25f), Vector3.back, .9f, 1.35f * .55f, 2, res);
                    PosterOf(root, restPosters, new Vector3(cs * (W / 4) + .9f, 2.55f, zk + .25f), Vector3.back, .9f, 1.35f * .55f, 2, res);
                }
                else
                {
                    int n = Mathf.Max(1, Mathf.FloorToInt((halfW - .3f) / 2.42f));
                    for (int k = 0; k < n; k++)
                    {
                        float x = cs * (.4f + 1.21f + k * 2.42f);
                        bool pastry = (cafe || lh) && k == 0;
                        var bc = Place(fx, "bar_counter", new Vector3(x, FloorY, zk), Vector3.back, res); if (!bc) continue;
                        var t = bc.transform;
                        if (k == 0)
                        {
                            var p = StoreRoot(root).InverseTransformPoint(t.position);
                            res.counter = new Vector3(p.x, 0, zk - 1.1f); res.clerk = new Vector3(p.x, 0, zk + .8f); res.clerkYaw = 180;
                        }
                        if (pastry || cafe)
                        {
                            Put(items, "espresso_machine", At(t, new Vector3(-.6f, 1.106f, -.12f), Quaternion.identity));
                            for (int i = 0; i < 5; i++) Put(items, "cafecito", At(t, new Vector3(.05f + i * .14f, 1.106f, .22f), Quaternion.Euler(0, rnd.Next(360), 0)));
                        }
                        else
                        {
                            Put(items, "napkin_holder", At(t, new Vector3(-.8f, 1.106f, .2f), Quaternion.identity));
                            Put(items, "condiments", At(t, new Vector3(-.5f, 1.106f, .2f), Quaternion.identity));
                        }
                        for (float s = -.9f; s <= .91f; s += .6f)
                            if (cafe || lh || zone == 2) Place(fx, "bar_stool", fx.InverseTransformPoint(t.TransformPoint(new Vector3(s, 0, .8f))), Vector3.forward, res);
                    }
                    if (cafe || lh)
                    {   // the pastry vitrine sits in front of the counter's outer end, facing the street side
                        var pc = Place(fx, "pastry_case", new Vector3(cs * (W / 2 - .9f), FloorY, zk - 1.9f), new Vector3(-cs, 0, 0), res);
                        if (pc) PastryCase(items, pc.transform, rnd);
                    }
                    PosterOf(root, restPosters, new Vector3(cs * (W / 4), 2.6f, zk + .17f), Vector3.back, .7f, 1.05f * .7f, 1, res);   // chalk menu
                    if (lh || rough) PosterOf(root, restPosters, new Vector3(cs * (xR - .003f), 1.9f, zk - .9f), new Vector3(-cs, 0, 0), .35f, .52f, 7, res);   // cash only
                }
                PosterOf(root, restPosters, new Vector3(-cs * (halfW / 2 + .06f), 1.75f, zk + .1f - .065f), Vector3.back, 1.0f, 1.5f, lh ? 4 : rich ? 6 : ff ? 3 : 0, res);
            }

            // ---- dining room: booths along one wall (both in diners and fast food), tables in the rest, an aisle to the counter
            float zFrom = 2.1f, zTo = zk - 1.5f;
            var boothSides = ff || chair == "chair_diner" ? new[] { -1, 1 } : new[] { -cs };
            foreach (int side in boothSides)
                for (float z = zFrom; z + 1.56f < zTo + .4f; z += 1.6f)
                {
                    if(Mathf.Abs(d.doorOffset)>.01f&&Mathf.Abs(side*(W/2-.78f)-d.doorOffset)<1.4f)continue;
                    if (side == cs && ff && z + 1.6f > zk - 2.3f) break;   // the soda fountain
                    var b = Place(fx, booth, new Vector3(side * (W / 2 - .12f - .66f), FloorY, z + .78f), Vector3.forward, res); if (!b) continue;
                    foreach (int s in new[] { -1, 1 }) foreach (float x in new[] { -.3f, .3f }) Setting(items, b.transform, new Vector3(x, .752f, s * .16f), s > 0 ? 180 : 0, dishes, ff, cafe, rnd, rich);
                    Put(items, "napkin_holder", At(b.transform, new Vector3(-.52f * side, .752f, 0), Quaternion.Euler(0, 90, 0)));
                    if (!rich) Put(items, "condiments", At(b.transform, new Vector3(-.48f * side, .752f, .12f), Quaternion.Euler(0, 90, 0)));
                    foreach (int s in new[] { -1, 1 }) OnWall(fx, "frame_" + rnd.Next(8), new Vector3(side * xR, 1.35f, z + .78f + s * .4f), new Vector3(-side, 0, 0), res, false);
                }
            float xLo = boothSides.Length == 2 || boothSides[0] == -1 ? -W / 2 + 1.75f : -W / 2 + .9f;
            float xHi = boothSides.Length == 2 || boothSides[0] == 1 ? W / 2 - 1.75f : W / 2 - .9f;
            bool two = table == "table_two"; float px = two ? 1.6f : 2.2f, pz = two ? 1.75f : 2.2f;
            int tableCount = 0;
            for (float z = zFrom + pz / 2; z < zTo; z += pz)
                for (float x = xLo + px / 2; x < xHi - px / 2 + .01f; x += px)
                {
                    if (Mathf.Abs(x-d.doorOffset) < (Mathf.Abs(d.doorOffset)>.01f?1.55f:two ? .9f : 1.2f)) continue;   // the aisle
                    if (rich && Mathf.Abs(d.doorOffset)<.01f && rnd.NextDouble() < .15) continue;
                    if (Blocked(fx, new Vector3(x, FloorY + .4f, z), two ? .85f : 1.05f)) continue;   // the pastry case, the soda fountain
                    string tname = cafe && lh && rnd.Next(4) == 0 ? "domino_table" : table;
                    var t = Place(fx, tname, new Vector3(x + Rand(rnd, -.05f, .05f), FloorY, z), Vector3.forward, res); if (!t) continue;
                    tableCount++;
                    float top = tname == "domino_table" ? .772f : .752f;
                    var dirs = tname == "table_two" ? new[] { Vector3.forward, Vector3.back } : new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
                    float reach = tname switch { "table_cloth" => .74f, "table_round" => .62f, "table_two" => .52f, "domino_table" => .66f, _ => .6f };
                    foreach (var dir in dirs)
                    {
                        if (rough && rnd.NextDouble() < .2) continue;
                        var cp = t.transform.localPosition + dir * reach;
                        var ch = Place(fx, chair, cp, -dir, res, true, false, Quaternion.Euler(0, Rand(rnd, -8, 8), 0));
                        if (rough && ch && rnd.NextDouble() < .1) ch.transform.localRotation = Quaternion.LookRotation(-dir) * Quaternion.Euler(0, 0, 88);   // knocked over
                        if (tname != "domino_table") Setting(items, t.transform, dir * (tname == "table_two" ? .17f : .22f) + Vector3.up * top, Quaternion.LookRotation(-dir).eulerAngles.y, dishes, ff, cafe, rnd, rich);
                    }
                    if (tname == "table_cloth") Put(items, "glass_water", At(t.transform, new Vector3(0, top + .01f, 0), Quaternion.identity));
                    else if (tname != "domino_table") Put(items, rnd.Next(2) == 0 ? "napkin_holder" : "condiments", At(t.transform, new Vector3(0, top, 0), Quaternion.Euler(0, rnd.Next(4) * 90, 0)));
                    if (!drop && !bar && (rich || tableCount % 3 == 1)) Place(fx, "pendant_lamp", new Vector3(t.transform.localPosition.x, ceil, z), Vector3.forward, res, false);
                }

            // ---- host stand, frames and posters, fans; light
            if (rich && !bar && !ff) Place(fx, "host_stand", new Vector3(cs * 1.6f, FloorY, 1.3f), Vector3.back, res);
            if (boothSides.Length == 1)
                for (float z = zFrom + .6f; z < zTo; z += 1.7f) OnWall(fx, "frame_" + rnd.Next(8), new Vector3(cs * xR, 1.35f, z), new Vector3(-cs, 0, 0), res, false);
            if (lh) PosterOf(root, restPosters, new Vector3(cs * (xR - .003f), 1.8f, 1.2f), new Vector3(-cs, 0, 0), .6f, .9f, 0, res);
            if (rich) PosterOf(root, restPosters, new Vector3(-cs * (xR - .003f), 1.8f, 1.2f), new Vector3(cs, 0, 0), .6f, .9f, 6, res);
            if ((lh || cafe || rough) && !drop) for (float z = 3.2f; z < zTo; z += 4.4f) Place(fx, "ceiling_fan", new Vector3(0, ceil, z), Vector3.forward, res, false);
            if (drop) Troffers(fx, W, D, D - .8f, ceil, res);
            if (bar) for (float x = -W / 2 + 1.5f; x < W / 2 - 1f; x += 1.6f) Place(fx, "pendant_lamp", new Vector3(x, ceil, zk), Vector3.forward, res, false);
            ShopLights(root, W, 2.0f, D - .8f, ceil, kelvin, lumens, res);
            res.report.Add($"{kind} zone {zone}: {tableCount} tables");
        }

        static Transform StoreRoot(Transform root) => root.parent;

        static void Setting(List<(Part p, Matrix4x4 m)> items, Transform t, Vector3 local, float yaw, string[] dishes, bool ff, bool cafe, System.Random r, bool rich)
        {
            var rot = Quaternion.Euler(0, yaw, 0); var right = rot * Vector3.right;
            if (ff)
            {
                if (r.Next(3) == 0) Put(items, "ff_tray", At(t, local, rot * Quaternion.Euler(0, r.Next(-10, 10), 0)));
                return;
            }
            bool served = !rich && r.NextDouble() < .45;
            if (cafe && r.Next(2) == 0)
            {
                Put(items, "cafecito", At(t, local + right * .08f, rot));
                if (r.Next(2) == 0) Put(items, "pastelito", At(t, local - right * .06f, rot));
                return;
            }
            Put(items, served ? dishes[r.Next(dishes.Length)] : "plate", At(t, local, rot * Quaternion.Euler(0, r.Next(-15, 15), 0)));
            Put(items, "cutlery_set", At(t, local + right * .19f, rot));
            if (r.Next(3) > 0) Put(items, "glass_water", At(t, local - right * .16f + rot * Vector3.forward * .1f, rot));
        }

        static void PastryCase(List<(Part p, Matrix4x4 m)> items, Transform t, System.Random r)
        {
            string[] kinds = { "pastelito", "croqueta", "empanada", "flan" };
            int k0 = r.Next(4);
            for (int level = 0; level < 2; level++)
            {
                float y = level == 0 ? .911f : 1.124f;
                for (int tray = 0; tray < 2; tray++)
                {
                    string kind = kinds[(k0 + level * 2 + tray) % 4];
                    float pitch = kind == "empanada" ? .13f : .095f;
                    for (float x = -.54f + tray * .56f + pitch / 2; x < -.54f + tray * .56f + .52f; x += pitch)
                        for (float z = -.2f; z <= .2f; z += .1f)
                        {
                            if (r.NextDouble() < .12) continue;   // already sold
                            Put(items, kind, At(t, new Vector3(x, y + (kind == "croqueta" ? .02f : kind == "empanada" ? .012f : 0), z), Quaternion.Euler(0, r.Next(-12, 12), 0)));
                        }
                }
            }
        }

        static void BackBarShelves(Transform bb, List<Shelf> shelves)
        {
            foreach (var y in new[] { 1.258f, 1.608f, 1.958f })
                shelves.Add(new Shelf { frame = Frame(bb, new Vector3(-1.1f, y, .21f), Vector3.right, Vector3.back, 2.2f), length = 2.2f, depth = .2f, height = .33f, family = "liquor" });
            shelves.Add(new Shelf { frame = Frame(bb, new Vector3(-1.15f, .926f, .52f), Vector3.right, Vector3.back, 2.3f), length = 2.3f, depth = .2f, height = .5f, family = "liquor" });
        }
    }
}
