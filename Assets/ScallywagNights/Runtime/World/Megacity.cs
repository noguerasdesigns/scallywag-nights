// Parcel-backed vertical additions. CityStreamer owns each cell's meshes and collider lifetime.
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScallywagNights.World
{
    internal sealed class Megacity
    {
        [Serializable] internal sealed class Tower
        {
            public string id, cell;
            public float x, z, baseY, top, hw, hd, yaw;
            public int zone, style, seed, commerce;
            public bool landmark;
            public Quaternion Rotation => Quaternion.Euler(0, yaw, 0);
            public Vector3 At(float height) => new(x, height, z);
            public Vector3 Deck => At(top + 0.1f);
            public Vector3 Dock => Deck + Rotation * new Vector3(0, 0, -hd + 6.8f);
            public Vector3 GarageMouth => Deck + Rotation * new Vector3(0, 0, -hd - 10f);
            public bool HasGallery => commerce > 0 && hw >= 16f && hd >= 15f;
            public const float GalleryRise = 4.65f;
        }

        [Serializable] sealed class CellProof { public string cell, hash; }
        [Serializable] sealed class Plan { public string worldSha256; public CellProof[] cellSha256; public Tower[] towers; }
        readonly Dictionary<string, List<Tower>> cells = new();
        readonly Dictionary<string, string> proofs = new();
        readonly HashSet<string> rejectedCells = new();
        readonly Dictionary<Vector2Int, List<Tower>> airCells = new();
        readonly Dictionary<string, WindowInstances> windowCells = new();
        readonly Dictionary<Material, Material> instancedMaterials = new();
        readonly Plane[] frustum = new Plane[6];
        internal readonly List<Tower> Commerce = new(), All = new();
        internal Tower Empire { get; private set; }
        internal int Count { get; }
        internal static Megacity Data { get; private set; }

        internal static void Load()
        {
            Data = new Megacity();
        }

        Megacity()
        {
            if (string.Equals(System.Environment.GetEnvironmentVariable("SCALLYWAG_MEGACITY"), "off",
                StringComparison.OrdinalIgnoreCase)) return;
            string path = Path.Combine(WorldData.CityFolder, "megacity.json");
            if (!File.Exists(path)) return;
            var plan = JsonUtility.FromJson<Plan>(File.ReadAllText(path));
            if (plan?.towers == null) return;
            if (!string.Equals(plan.worldSha256, Hash(File.ReadAllBytes(Path.Combine(WorldData.CityFolder, "world.json"))),
                StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning("[megacity] Geographic source changed. Regenerate the placement plan before activating the additions.");
                return;
            }
            foreach (var proof in plan.cellSha256) proofs[proof.cell] = proof.hash;
            foreach (var t in plan.towers)
            {
                if (!cells.TryGetValue(t.cell, out var towers)) cells[t.cell] = towers = new List<Tower>();
                towers.Add(t);
                float radius = Mathf.Sqrt(t.hw * t.hw + t.hd * t.hd) + 9f;
                var a = AirCell(t.x - radius, t.z - radius);
                var b = AirCell(t.x + radius, t.z + radius);
                for (int x = a.x; x <= b.x; x++) for (int z = a.y; z <= b.y; z++)
                {
                    var key = new Vector2Int(x, z);
                    if (!airCells.TryGetValue(key, out var list)) airCells[key] = list = new List<Tower>();
                    list.Add(t);
                }
                All.Add(t);
                if (t.commerce > 0) Commerce.Add(t);
                if (t.landmark && t.id == "scallywag-empire") Empire = t;
            }
            Count = plan.towers.Length;
            Debug.Log($"[megacity] {Count} roof-backed towers in {cells.Count} sectors, {Commerce.Count} commercial decks");
        }

        static Vector2Int AirCell(float x, float z) => new(Mathf.FloorToInt(x / 110f), Mathf.FloorToInt(z / 110f));
        static string Hash(byte[] data)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
        }

        internal bool MatchesCell(string key, byte[] data) => !proofs.TryGetValue(key, out var expected) ||
            string.Equals(expected, Hash(data), StringComparison.OrdinalIgnoreCase);

        internal void RejectCell(string key)
        {
            if (rejectedCells.Add(key)) Debug.LogWarning($"[megacity] Held additions in changed source cell {key}.");
        }

        internal bool ClearFlight(Vector3 a, Vector3 b, float radius)
        {
            var start = AirCell(Mathf.Min(a.x, b.x) - radius, Mathf.Min(a.z, b.z) - radius);
            var end = AirCell(Mathf.Max(a.x, b.x) + radius, Mathf.Max(a.z, b.z) + radius);
            for (int x = start.x; x <= end.x; x++) for (int z = start.y; z <= end.y; z++)
            {
                if (!airCells.TryGetValue(new Vector2Int(x, z), out var list)) continue;
                foreach (var t in list)
                {
                    if (rejectedCells.Contains(t.cell) || SkyCity.InOpening(t, a, b, radius)) continue;
                    float cap = t.id == SkyportTower.Site ? SkyportTower.Crown : t.top + (t.commerce == 0 ? 20f : 8f);
                    if (Mathf.Max(a.y, b.y) + radius < t.baseY || Mathf.Min(a.y, b.y) - radius > cap) continue;
                    var inv = Quaternion.Inverse(t.Rotation);
                    Vector3 origin = t.At(0);
                    var from = inv * (a - origin);
                    var to = inv * (b - origin);
                    // The air limit for public decks is checked on the actual room and
                    // railing colliders. Above the open slab its footprint stays clear.
                    var half = new Vector3(t.hw + radius, (cap - t.baseY) * 0.5f + radius, t.hd + radius);
                    float top = t.commerce == 0 ? cap : t.top;
                    half.y = (top - t.baseY) * 0.5f + radius;
                    var bounds = new Bounds(new Vector3(0, (top + t.baseY) * 0.5f, 0), half * 2f);
                    Vector3 step = to - from;
                    if (bounds.Contains(from) || bounds.IntersectRay(new Ray(from, step.normalized), out var hit) && hit <= step.magnitude)
                        return false;
                }
            }
            return true;
        }

        internal BoxCollider[] BuildCell(string key, Transform parent, ref Bounds bounds, List<Mesh> ownedMeshes)
        {
            if (!cells.TryGetValue(key, out var list)) return Array.Empty<BoxCollider>();
            var assets = WorldAssets.Instance;
            if (!assets) return Array.Empty<BoxCollider>();
            var section = new GameObject("Vertical development").transform;
            section.SetParent(parent, false);
            var high = new Batches(section, "Near", ownedMeshes);
            var low = new Batches(section, "Distant", ownedMeshes);
            var collisions = new List<BoxCollider>();
            var windows = new WindowInstances();
            foreach (var t in list)
            {
                if (!(t.landmark && t.id == "scallywag-empire")) BuildTower(t, assets, high, low, section, collisions, windows);   // the HQ is built by ScallywagEstate
                SkyCity.Build(t, section, assets, high, low, collisions);
                bounds.Encapsulate(t.At(t.top + 20));
                if (t.id == SkyportTower.Site)
                    SkyportTower.Build(t, section, assets, high, low, collisions, ref bounds);
            }
            windows.bounds = bounds;
            windows.brickell = list.Exists(t => t.zone == 1);
            windowCells[key] = windows;
            var lod = section.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.14f, high.Build()), new LOD(0.002f, low.Build()) });
            lod.RecalculateBounds();
            return collisions.ToArray();
        }

        internal void DrawWindows(Camera camera)
        {
            if (!camera || windowCells.Count == 0 || !WorldAssets.Instance || !WorldAssets.Instance.cube) return;
            GeometryUtility.CalculateFrustumPlanes(camera, frustum);
            var position = camera.transform.position;
            var mesh = WorldAssets.Instance.cube;
            foreach (var group in windowCells.Values)
            {
                float range = group.brickell ? 780f : 340f;
                if (group.bounds.SqrDistance(position) > range * range || !GeometryUtility.TestPlanesAABB(frustum, group.bounds)) continue;
                foreach (var pair in group.matrices)
                {
                    if (!instancedMaterials.TryGetValue(pair.Key, out var material))
                    {
                        material = new Material(pair.Key) { name = pair.Key.name + " · skyline instances", enableInstancing = true };
                        instancedMaterials.Add(pair.Key, material);
                    }
                    if (TowerFacades.IsRoom(pair.Key, out var lit)) { var c = lit * TowerFacades.RoomGain; c.a = 1; material.SetColor("_UnlitColor", c); }
                    var render = new RenderParams(material) { worldBounds = group.bounds, shadowCastingMode = ShadowCastingMode.Off };
                    for (int i = 0; i < pair.Value.Count; i += 1023)
                        Graphics.RenderMeshInstanced(render, mesh, 0, pair.Value, Mathf.Min(1023, pair.Value.Count - i), i);
                }
            }
        }

        internal void ForgetCell(string key) => windowCells.Remove(key);

        internal void Dispose()
        {
            foreach (var material in instancedMaterials.Values) UnityEngine.Object.Destroy(material);
            instancedMaterials.Clear();
            windowCells.Clear();
        }

        sealed class WindowInstances
        {
            internal Bounds bounds;
            internal bool brickell;
            internal readonly Dictionary<Material, List<Matrix4x4>> matrices = new();
            internal void Add(Material material, Vector3 at, Quaternion rotation, Vector3 size)
            {
                if (!material) return;
                if (!matrices.TryGetValue(material, out var values)) matrices[material] = values = new List<Matrix4x4>();
                values.Add(Matrix4x4.TRS(at, rotation, size));
            }
        }

        static void BuildTower(Tower t, WorldAssets a, Batches high, Batches low, Transform parent, List<BoxCollider> collisions, WindowInstances windows)
        {
            var rng = new System.Random(t.seed);
            Transform root = null;
            if (collisions != null)
            {
                root = new GameObject("Tower · " + t.id).transform;
                root.SetParent(parent, false);
                root.SetPositionAndRotation(t.At(t.baseY), t.Rotation);
            }
            var rotationAtSite = t.Rotation;
            Vector3 AtSite(Vector3 local) => t.At(t.baseY) + rotationAtSite * local;
            float height = t.top - t.baseY;
            float w = t.hw * 2f, d = t.hd * 2f;
            var look = TowerFacades.For(t, a);   // real curtain walls and cladding (Brickell, Downtown, Miami, Edgewater)
            var stone = look != null ? look.cladding : t.zone == 6 ? a.portWall : t.zone is 3 or 5 ? a.concrete : a.metalDark;
            var glass = look != null ? look.curtain : t.zone == 6 ? a.metalDark : t.zone is 3 or 5 ? a.towerGlass : a.glassOpaque;
            var basis = t.At(t.baseY);
            float alongX = Vector3.Dot(basis, rotationAtSite * Vector3.right), alongZ = Vector3.Dot(basis, rotationAtSite * Vector3.forward);
            int roomsPlaced = 0;
            float litShare = look != null ? look.litShare * (.7f + .6f * (float)rng.NextDouble()) : 0;
            var glow = Accent(t, a);

            void Box(Vector3 at, Vector3 size, Material material, bool solid = false, bool detail = false, float pitch = 0f)
            {
                if (high != null && SkyCity.Applies(t) && pitch == 0)
                {
                    float bottom = at.y - size.y * .5f, top = at.y + size.y * .5f;
                    if (top > SkyCity.Bottom && bottom < SkyCity.Top)
                    {
                        if (bottom < SkyCity.Bottom) RawBox(new Vector3(at.x, (bottom + SkyCity.Bottom) * .5f, at.z), new Vector3(size.x, SkyCity.Bottom - bottom, size.z), material, solid, detail);
                        if (top > SkyCity.Top) RawBox(new Vector3(at.x, (top + SkyCity.Top) * .5f, at.z), new Vector3(size.x, top - SkyCity.Top, size.z), material, solid, detail);
                        return;
                    }
                }
                RawBox(at, size, material, solid, detail, pitch);
            }
            void RawBox(Vector3 at, Vector3 size, Material material, bool solid = false, bool detail = false, float pitch = 0f)
            {
                var rotation = rotationAtSite * Quaternion.Euler(pitch, 0, 0);
                high?.Box(AtSite(at), rotation, size, material);
                if (!detail) low.Box(AtSite(at), rotation, size, material);
                if (!solid || !root) return;
                BoxCollider col;
                if (pitch == 0)
                {
                    col = root.gameObject.AddComponent<BoxCollider>();
                    col.center = at;
                }
                else
                {
                    var fixture = new GameObject("Gallery ramp").transform;
                    fixture.SetParent(root, false);
                    fixture.localPosition = at;
                    fixture.localRotation = Quaternion.Euler(pitch, 0, 0);
                    col = fixture.gameObject.AddComponent<BoxCollider>();
                }
                col.size = size;
                col.enabled = false;
                collisions.Add(col);
            }

            void Mass(float bottom, float top, float width, float depth, float offset = 0)
            {
                float span = top - bottom;
                Box(new Vector3(offset, bottom + span * 0.5f, 0), new Vector3(width, span, depth), glass, true);
                Box(new Vector3(offset, top - 0.4f, 0), new Vector3(width + 0.15f, 0.8f, depth + 0.15f), stone);
                int ribs = t.style == 1 ? 5 : t.style == 3 ? 6 : 3;
                for (int i = 0; i < ribs; i++)
                {
                    float x = offset + (i / (ribs - 1f) - 0.5f) * (width - 0.75f);
                    for (int side = -1; side <= 1; side += 2)
                        Box(new Vector3(x, bottom + span * 0.5f, side * depth * 0.5f),
                            new Vector3(t.style == 1 ? 0.6f : 0.3f, span, 0.24f), stone, detail: true);
                }
                if (look != null)
                {
                    // lit rooms on the curtain wall's own grid: floors at world multiples of the floor height, rooms
                    // every `bay` along each face (aligned with the mullions, since the facade's U is world-based)
                    float vis = look.floor - look.spandrel;
                    int k0 = Mathf.CeilToInt((t.baseY + bottom) / look.floor), k1 = Mathf.FloorToInt((t.baseY + top - look.floor) / look.floor);
                    void Face(float half, float s0, bool sides)
                    {
                        float lo = (sides ? -depth * .5f : offset - width * .5f) + look.bay * .5f, hi = (sides ? depth * .5f : offset + width * .5f) - look.bay * .5f;
                        int j0 = Mathf.CeilToInt((lo + s0) / look.bay - .5f), j1 = Mathf.FloorToInt((hi + s0) / look.bay - .5f);
                        for (int k = k0; k <= k1 && roomsPlaced < 5000; k++)
                        {
                            float y = k * look.floor + look.spandrel + vis * .5f - t.baseY;
                            if (SkyCity.Applies(t) && y > SkyCity.Bottom - 1 && y < SkyCity.Top + 1) continue;
                            bool floorDark = rng.NextDouble() < .12;                     // vacant or unlit floors
                            for (int j = j0; j <= j1; j++)
                            {
                                if (floorDark || rng.NextDouble() > litShare) continue;
                                float c = (j + .5f) * look.bay - s0;
                                for (int side = -1; side <= 1; side += 2)
                                {
                                    if (side == 1 && rng.NextDouble() > litShare * 1.6f) continue;   // the two faces aren't lit alike
                                    var room = TowerFacades.Room(a, rng);
                                    if (!sides) windows?.Add(room, AtSite(new Vector3(c, y, side * (half + .025f))), rotationAtSite, new Vector3(look.bay * .9f, vis * .86f, .04f));
                                    else windows?.Add(room, AtSite(new Vector3(offset + side * (half + .025f), y, c)), rotationAtSite, new Vector3(.04f, vis * .86f, look.bay * .9f));
                                    roomsPlaced++;
                                }
                            }
                        }
                    }
                    Face(depth * .5f, alongX, false);
                    Face(width * .5f, alongZ, true);
                    return;
                }
                int rows = Mathf.Clamp(Mathf.FloorToInt(span / 7), 1, 42);
                for (int row = 0; row < rows; row++)
                {
                    float y = bottom + (row + 0.5f) * span / rows;
                    if (SkyCity.Applies(t) && y > SkyCity.Bottom - 1 && y < SkyCity.Top + 1) continue;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (rng.NextDouble() > (t.zone == 3 ? 0.35 : 0.7)) continue;
                        float widthLit = width * (0.2f + (float)rng.NextDouble() * 0.43f);
                        float shift = (float)(rng.NextDouble() - 0.5) * width * 0.26f;
                        if (t.zone == 1)
                        {
                            // Leave dark mullions and empty rooms between lit windows.
                            float bayWidth = width / Mathf.Clamp(Mathf.RoundToInt(width / 4f), 2, 9);
                            int bay = rng.Next(Mathf.Max(1, Mathf.FloorToInt(width / bayWidth)));
                            float x = offset - width * .5f + (bay + .5f) * bayWidth;
                            windows?.Add(glow, AtSite(new Vector3(x, y, side * (depth * .5f + .025f))),
                                rotationAtSite, new Vector3(bayWidth * .69f, 1.25f, .04f));
                        }
                        else
                            windows?.Add(glow, AtSite(new Vector3(offset + shift, y, side * (depth * 0.5f + 0.021f))),
                                rotationAtSite, new Vector3(widthLit, t.style == 3 ? 0.52f : 0.22f, 0.04f));
                        if ((row + side) % 3 != 0) continue;
                        windows?.Add(glow, AtSite(new Vector3(offset + side * (width * 0.5f + 0.021f), y, shift * 0.5f)),
                            rotationAtSite, new Vector3(0.04f, 0.2f, depth * 0.6f));
                    }
                }
            }

            float podium = Mathf.Min(15f, height * 0.22f);
            Box(new Vector3(0, podium * 0.5f, 0), new Vector3(w - 0.4f, podium, d - 0.4f), stone, true);
            for (int side = -1; side <= 1; side += 2)
                Box(new Vector3(side * w * 0.43f, podium * 0.5f, 0),
                    new Vector3(w * 0.12f, podium + 0.3f, d - 0.18f), a.concrete);

            float shoulder = height * (t.style == 1 ? 0.71f : 0.53f);
            Mass(podium, shoulder, w * 0.91f, d * 0.88f);
            if (t.style == 2 && t.commerce == 0 && w >= 14f)
            {
                Mass(shoulder, height, w * 0.33f, d * 0.61f, -w * 0.23f);
                Mass(shoulder, height * 0.9f, w * 0.27f, d * 0.57f, w * 0.23f);
                Box(new Vector3(0, height * 0.78f, 0), new Vector3(w * 0.5f, 3.2f, d * 0.29f), stone, true);
            }
            else Mass(shoulder, height, w * (t.style == 0 ? 0.71f : 0.79f), d * (t.style == 3 ? 0.64f : 0.76f));

            if (t.commerce != 0)
            {
                Box(new Vector3(0, height - 0.25f, 0), new Vector3(w - 0.2f, 0.7f, d - 0.2f), stone, true);
                const float hallWidth = 14f, hallHeight = 6.7f, hallDepth = 12.5f;
                float hallCenter = -t.hd + hallDepth * 0.5f;
                // The flight aperture is the actual missing front wall of a roofed hall.
                Box(new Vector3(0, height + hallHeight + 0.31f, hallCenter),
                    new Vector3(hallWidth, 0.42f, hallDepth), stone, true);
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(new Vector3(side * (hallWidth * 0.5f - 0.28f), height + hallHeight * 0.5f, hallCenter),
                        new Vector3(0.55f, hallHeight, hallDepth), stone, true);
                    Box(new Vector3(side * (hallWidth * 0.5f - 0.55f), height + 0.14f, hallCenter),
                        new Vector3(0.17f, 0.07f, hallDepth * 0.87f), glow);
                    Box(new Vector3(side * (hallWidth * 0.5f - 0.28f), height + hallHeight * 0.5f, -t.hd + 0.3f),
                        new Vector3(0.16f, hallHeight - 0.6f, 0.14f), a.signalAmber);
                }
                // A pedestrian passage alongside the parked craft connects to the shops.
                float back = -t.hd + hallDepth - 0.22f;
                Box(new Vector3(-5.8f, height + hallHeight * 0.5f, back), new Vector3(2.4f, hallHeight, 0.4f), stone, true);
                Box(new Vector3(2.45f, height + hallHeight * 0.5f, back), new Vector3(9.1f, hallHeight, 0.4f), stone, true);
                Box(new Vector3(-3.35f, height + 4.65f, back), new Vector3(2.5f, 4.1f, 0.4f), stone, true);
                for (int s = -1; s <= 1; s += 2)
                {
                    Box(new Vector3(s * (t.hw - 0.2f), height + 0.65f, 0), new Vector3(0.15f, 1.1f, d - 0.3f), stone, true);
                    if (s > 0) Box(new Vector3(0, height + 0.65f, t.hd - 0.2f), new Vector3(w - 0.3f, 1.1f, 0.15f), stone, true);
                    else
                    {
                        float width = t.hw - 7;
                        for (int side = -1; side <= 1; side += 2)
                            Box(new Vector3(side * (7f + width * 0.5f), height + 0.65f, -t.hd + 0.2f),
                                new Vector3(width, 1.1f, 0.15f), stone, true);
                    }
                }
                if (t.HasGallery)
                {
                    float end = t.hw - 4.1f;
                    float level = height + Tower.GalleryRise + 0.1f;
                    Box(new Vector3((end + 0.8f) * 0.5f, level - 0.14f, 2.75f),
                        new Vector3(end - 0.8f, 0.28f, 11.5f), stone, true);
                    Box(new Vector3((t.hw + 7f) * 0.5f, level - 0.14f, 11.1f),
                        new Vector3(t.hw - 9f, 0.28f, 1.8f), stone, true);
                    // Walkable span from the arrival landing to the upper arcade.
                    Box(new Vector3(9.35f, level - 0.14f, 9.35f),
                        new Vector3(2.35f, 0.28f, 1.7f), stone, true);
                    for (int side = -1; side <= 1; side += 2)
                        Box(new Vector3(9.35f + side * 1.1f, level + 0.52f, 9.35f),
                            new Vector3(0.12f, 1f, 1.7f), stone, true);
                    float slope = Mathf.Atan2(Tower.GalleryRise, 10.7f) * Mathf.Rad2Deg;
                    Box(new Vector3(t.hw - 2.55f, height + 0.1f + Tower.GalleryRise * 0.5f - 0.08f, 4.85f),
                        new Vector3(2.35f, 0.17f, Mathf.Sqrt(10.7f * 10.7f + Tower.GalleryRise * Tower.GalleryRise)),
                        stone, true, pitch: -slope);
                    Box(new Vector3((t.hw - 4.15f + 0.8f) * 0.5f, level + 0.52f, 11.98f),
                        new Vector3(t.hw - 4.95f, 1f, 0.13f), stone, true);
                    var liftBottom = t.Deck + t.Rotation * new Vector3(t.hw - 2.55f, 0f, 13.45f);
                    if (root) VerticalLift.Create(root, liftBottom, Tower.GalleryRise, t.Rotation,
                        "Commercial deck", "Upper gallery");
                    Box(new Vector3(0.82f, level + 0.52f, 2.75f),
                        new Vector3(0.13f, 1f, 11.5f), stone, true);
                    Box(new Vector3((end + 0.8f) * 0.5f, level + 0.52f, -2.98f),
                        new Vector3(end - 0.8f, 1f, 0.13f), stone, true);
                }
            }
            else
            {
                int count = t.style == 0 ? 3 : t.style == 1 ? 2 : 1;
                for (int i = 0; i < count; i++)
                {
                    float rise = i == 0 ? Mathf.Min(18, height * 0.19f) : Mathf.Min(10, height * 0.12f);
                    float x = i == 0 ? 0 : (i == 1 ? 1 : -1) * w * 0.23f;
                    Box(new Vector3(x, height + rise * 0.5f, 0),
                        new Vector3(t.style == 1 ? 2f : 0.75f, rise, t.style == 1 ? 2.7f : 0.75f), stone, true);
                    Box(new Vector3(x, height + rise - 0.2f, 0), new Vector3(0.85f, 0.35f, 0.85f), a.signalRed);
                }
                if (t.zone == 6 || t.style == 3)
                    Box(new Vector3(0, height + 1.45f, d * 0.19f), new Vector3(w * 0.34f, 2.9f, 2.2f), a.metalDark, true);
            }
        }

        internal void AddMirrorShells(string key, WorldAssets assets, Batches batch)
        {
            if (!cells.TryGetValue(key, out var towers)) return;
            foreach (var tower in towers)
            {
                BuildTower(tower, assets, null, batch, null, null, null);
                if (tower.id != SkyportTower.Site) continue;
                var ignoredBounds = new Bounds();
                SkyportTower.Build(tower, null, assets, null, batch, null, ref ignoredBounds);
            }
        }

        static Material Accent(Tower t, WorldAssets a)
        {
            if (t.zone is 3 or 5) return t.seed % 4 == 0 ? a.signalRed : a.signalAmber;
            if (t.zone == 6) return t.seed % 3 == 0 ? a.portBlue : a.signalOff;
            return (t.seed % 9) switch
            {
                0 or 1 or 2 => a.neonCyan,
                3 => a.signalRed,
                4 => a.neonPink,
                5 => a.signalAmber,
                6 => a.portBlue,
                7 => a.storePanel,
                _ => CityMaterials.Instance.For(8, t.zone == 4 ? 2 : 3)
            };
        }

        internal sealed class Batches
        {
            readonly Transform parent;
            readonly string label;
            readonly List<Mesh> ownedMeshes;
            readonly Func<Vector3, Vector3> reflect;
            readonly Func<Material, Material> recolor;
            readonly Dictionary<Material, Buffer> buffers = new();
            static readonly Vector3[] Normals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            sealed class Buffer
            {
                public readonly List<Vector3> vertices = new(), normals = new();
                public readonly List<Vector2> uv = new(), metric = new();   // metric: UV1 in metres (U along the face, V = height)
                public readonly List<int> indices = new();
            }

            internal Batches(Transform parent, string label, List<Mesh> ownedMeshes)
            { this.parent = parent; this.label = label; this.ownedMeshes = ownedMeshes; }

            internal Batches(Transform parent, string label, List<Mesh> ownedMeshes,
                Func<Vector3, Vector3> reflect, Func<Material, Material> recolor) : this(parent, label, ownedMeshes)
            {
                this.reflect = reflect;
                this.recolor = recolor;
            }

            internal void Box(Vector3 center, Quaternion rotation, Vector3 size, Material material)
            {
                if (!material) return;
                if (recolor != null) material = recolor(material);
                if (!buffers.TryGetValue(material, out var b)) buffers[material] = b = new Buffer();
                foreach (var normal in Normals)
                {
                    var horizontal = normal.y != 0 ? Vector3.right : Vector3.Cross(Vector3.up, normal);
                    var vertical = Vector3.Cross(normal, horizontal);
                    int start = b.vertices.Count;
                    for (int corner = 0; corner < 4; corner++)
                    {
                        float u = (corner == 1 || corner == 2) ? 1 : -1;
                        float v = corner >= 2 ? 1 : -1;
                        var vertex = center + rotation * Vector3.Scale((normal + horizontal * u + vertical * v) * 0.5f, size);
                        var direction = rotation * normal;
                        b.vertices.Add(reflect == null ? vertex - parent.position : reflect(vertex));
                        b.normals.Add(reflect == null ? direction : new Vector3(-direction.x, direction.y, direction.z));
                        b.uv.Add(new Vector2(u * 0.5f + 0.5f, v * 0.5f + 0.5f));
                        b.metric.Add(new Vector2(Vector3.Dot(vertex, rotation * horizontal), normal.y == 0 ? vertex.y : Vector3.Dot(vertex, rotation * vertical)));
                    }
                    b.indices.Add(start); b.indices.Add(start + (reflect == null ? 1 : 2)); b.indices.Add(start + (reflect == null ? 2 : 1));
                    b.indices.Add(start); b.indices.Add(start + (reflect == null ? 2 : 3)); b.indices.Add(start + (reflect == null ? 3 : 2));
                }
            }

            internal Renderer[] Build(bool keepReadable = false)
            {
                var result = new List<Renderer>(buffers.Count);
                foreach (var entry in buffers)
                {
                    var b = entry.Value;
                    var mesh = new Mesh { name = "Megacity " + label,
                        indexFormat = b.vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                    mesh.SetVertices(b.vertices);
                    mesh.SetNormals(b.normals);
                    mesh.SetUVs(0, b.uv);
                    mesh.SetUVs(1, b.metric);
                    mesh.SetTriangles(b.indices, 0);
                    mesh.RecalculateBounds();
                    // Streamed colliders own their own box shapes. These buffers are render-only.
                    if (!keepReadable) mesh.UploadMeshData(true);
                    ownedMeshes.Add(mesh);
                    var go = new GameObject(label + " · " + entry.Key.name);
                    go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = entry.Key;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    result.Add(renderer);
                }
                return result.ToArray();
            }
        }
    }
}
