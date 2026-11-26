// Streams the Miami map around the focus (normally the player) from StreamingAssets/City/cells/*.bin.
// Cells are the original game's 250 m chunks, pre-triangulated by Converter/convert-city.mjs: water, river,
// land, roads, sidewalks, road markings, extruded buildings (walls by style and district, roofs by district)
// and neon trim lines. Files are read on a worker thread; meshes and colliders are built on the main thread,
// a few per frame, so streaming does not hitch.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScallywagNights.World
{
    public class CityStreamer : MonoBehaviour
    {
        public Transform focus;
        [Tooltip("Cells closer than this (metres from the focus) are loaded.")] public float loadRadius = 1100;
        [Tooltip("Cells further than this are unloaded.")] public float unloadRadius = 1400;
        [Tooltip("Colliders are only kept on cells within this radius.")] public float colliderRadius = 420;
        public int buildsPerFrame = 2;
        public static CityStreamer Instance { get; private set; }

        internal class Layer { public byte kind, sub; public bool lines; public Vector3[] p; public Vector2[] uv, uv2; public int[] i; }
        class Cell { public string key; public int x, z; public GameObject root; public bool loading; public List<Layer> data; public MeshCollider[] colliders; public BoxCollider[] towerColliders; public List<Mesh> ownedMeshes; public bool hasColliders, towerPlanValid, scarsBuilt; public Bounds bounds; }

        readonly Dictionary<string, Cell> cells = new Dictionary<string, Cell>();
        readonly ConcurrentQueue<Cell> ready = new ConcurrentQueue<Cell>();
        WorldData world;
        CityMaterials mats;
        readonly CityFinishes finishes = new();
        StreetScars streetScars;
        public int LoadedCells { get; private set; }
        public bool InitialAreaReady { get; private set; }

        // A pinned area (an arena district): every cell touching it stays loaded with its colliders, wherever the focus is.
        // Pin(x, z) says whether a ground point is in the area; the cells it touches are found by sampling.
        public static System.Func<float, float, bool> Pin { get => pin; set { pin = value; pinnedKeys = null; } }
        static System.Func<float, float, bool> pin; static HashSet<string> pinnedKeys;
        public int PinnedTotal => pinnedKeys?.Count ?? 0;
        public int PinnedReady { get { if (pinnedKeys == null) return 0; int n = 0; foreach (var k in pinnedKeys) if (cells.TryGetValue(k, out var c) && c.root != null && (c.colliders == null || c.hasColliders)) n++; return n; } }
        bool Pinned(string key) => pinnedKeys != null && pinnedKeys.Contains(key);
        void FindPinned()
        {
            if (pin == null) { pinnedKeys = null; return; }
            if (pinnedKeys != null) return;
            pinnedKeys = new HashSet<string>(); float cs = world.cellSize;
            foreach (var info in world.cells)
            {
                bool hit = false;
                for (int i = 0; i <= 4 && !hit; i++) for (int j = 0; j <= 4 && !hit; j++)
                    hit = pin(info.x * cs + cs * i / 4f, -(info.z + 1) * cs + cs * j / 4f);
                if (hit) pinnedKeys.Add(info.key);
            }
        }
        float nextScan;

        void Awake() { Instance = this; world = WorldData.Load(); mats = CityMaterials.Instance; Megacity.Load(); FloodDefenses.Load(world); streetScars = new StreetScars(world); }

        public Vector3 FocusPosition => focus ? focus.position : (Camera.main ? Camera.main.transform.position : world.SpawnPoint);

        void Update()
        {
            if (Time.unscaledTime >= nextScan) { nextScan = Time.unscaledTime + 0.25f; Scan(); }
            for (int n = 0; n < buildsPerFrame && ready.TryDequeue(out var c); n++) Build(c);
            UpdateColliders();
            FloodDefenses.Data.UpdateTide();
        }

        void LateUpdate() => Megacity.Data?.DrawWindows(Camera.main);
        void OnDestroy()
        {
            Megacity.Data?.Dispose();
            finishes.Dispose();
        }

        void Scan()
        {
            var f = FocusPosition; float cs = world.cellSize;
            int pending = 0, near = 0; FindPinned();
            foreach (var info in world.cells)
            {
                // Cell (x, z) covers Unity x in [x*cs, (x+1)*cs] and Unity z in [-(z+1)*cs, -z*cs].
                float cx = (info.x + 0.5f) * cs, cz = -(info.z + 0.5f) * cs;
                float d = Mathf.Max(0, Mathf.Max(Mathf.Abs(f.x - cx), Mathf.Abs(f.z - cz)) - cs * 0.5f);
                if (Pinned(info.key)) d = Mathf.Min(d, loadRadius - 1);   // pinned cells stay loaded
                cells.TryGetValue(info.key, out var cell);
                if (d < loadRadius)
                {
                    if (d < 300) near++;
                    if (cell == null) { cell = new Cell { key = info.key, x = info.x, z = info.z }; cells[info.key] = cell; Load(cell); }
                    if (cell.root == null) pending += d < 300 ? 1 : 0;
                }
                else if (d > unloadRadius && cell != null && cell.root != null) Unload(cell);
            }
            if (!InitialAreaReady && near > 0 && pending == 0) InitialAreaReady = true;
        }

        void Load(Cell c)
        {
            c.loading = true;
            var path = Path.Combine(WorldData.CityFolder, "cells", c.key + ".bin");
            var vertical = Megacity.Data;
            Task.Run(() =>
            {
                try
                {
                    var bytes = File.ReadAllBytes(path);
                    c.data = Parse(bytes);
                    c.towerPlanValid = vertical.MatchesCell(c.key, bytes);
                }
                catch (Exception e) { Debug.LogWarning($"[city] cell {c.key}: {e.Message}"); c.data = new List<Layer>(); }
                ready.Enqueue(c);
            });
        }

        internal static List<Layer> Parse(byte[] b, bool mainlandAdaptations = true)
        {
            var list = new List<Layer>();
            using var r = new BinaryReader(new MemoryStream(b));
            if (new string(r.ReadChars(4)) != "SNC1") throw new Exception("bad cell header");
            int n = r.ReadUInt16();
            for (int k = 0; k < n; k++)
            {
                var l = new Layer { kind = r.ReadByte(), sub = r.ReadByte(), lines = r.ReadByte() != 0 };
                int nv = (int)r.ReadUInt32(), ni = (int)r.ReadUInt32();
                l.p = new Vector3[nv]; l.uv = new Vector2[nv]; l.uv2 = new Vector2[nv]; l.i = new int[ni];
                for (int i = 0; i < nv; i++) l.p[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                for (int i = 0; i < nv; i++) l.uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                for (int i = 0; i < nv; i++) l.uv2[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                for (int i = 0; i < ni; i++) l.i[i] = (int)r.ReadUInt32();
                list.Add(l);
            }
            if(mainlandAdaptations)
            {
                StorefrontReplication.OpenFrontages(list);
                FixCrossings(list);
            }
            return list;
        }

        // Crossings. The source data draws footways straight across the carriageway as part of the sidewalk polygons,
        // so they came out as raised kerb slabs that read as pavement and stop traffic. Any sidewalk triangle lying on a
        // road drops to the road surface with the road's finish, kerb faces standing on the road go, and the crossing
        // gets painted zebra bars. Runs on the loader thread (plain maths only).
        static void FixCrossings(List<Layer> list)
        {
            const float G = 5f; var grid = new Dictionary<long, List<int>>(); var roadTris = new List<(Vector3 a, Vector3 b, Vector3 c)>();
            long K(int x, int z) => ((long)x << 32) ^ (uint)z;
            foreach (var l in list)
            {
                if (l.kind != 3 || l.lines) continue;
                for (int t = 0; t + 2 < l.i.Length; t += 3)
                {
                    Vector3 a = l.p[l.i[t]], b = l.p[l.i[t + 1]], c = l.p[l.i[t + 2]]; int id = roadTris.Count; roadTris.Add((a, b, c));
                    int x0 = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) / G), x1 = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) / G);
                    int z0 = Mathf.FloorToInt(Mathf.Min(a.z, Mathf.Min(b.z, c.z)) / G), z1 = Mathf.FloorToInt(Mathf.Max(a.z, Mathf.Max(b.z, c.z)) / G);
                    if ((x1 - x0) * (z1 - z0) > 400) continue;
                    for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { if (!grid.TryGetValue(K(x, z), out var ls)) grid[K(x, z)] = ls = new List<int>(); ls.Add(id); }
                }
            }
            if (roadTris.Count == 0) return;
            bool OnRoad(float px, float pz)
            {
                if (!grid.TryGetValue(K(Mathf.FloorToInt(px / G), Mathf.FloorToInt(pz / G)), out var ls)) return false;
                foreach (var id in ls) { var (a, b, c) = roadTris[id]; float d1 = (px - b.x) * (a.z - b.z) - (a.x - b.x) * (pz - b.z), d2 = (px - c.x) * (b.z - c.z) - (b.x - c.x) * (pz - c.z), d3 = (px - a.x) * (c.z - a.z) - (c.x - a.x) * (pz - a.z); bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0; if (!(neg && pos)) return true; }
                return false;
            }
            var added = new List<Layer>();
            foreach (var l in list)
            {
                if (l.kind != 4 || l.lines) continue;
                var keep = new List<int>(l.i.Length); var flatP = new List<Vector3>(); var flatUv = new List<Vector2>(); var flatUv2 = new List<Vector2>(); var flatI = new List<int>(); var dropped = new List<int>();
                for (int t = 0; t + 2 < l.i.Length; t += 3)
                {
                    int ia = l.i[t], ib = l.i[t + 1], ic = l.i[t + 2]; Vector3 a = l.p[ia], b = l.p[ib], c = l.p[ic];
                    float ymin = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), ymax = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                    float cx = (a.x + b.x + c.x) / 3, cz = (a.z + b.z + c.z) / 3;
                    if (ymax - ymin > .08f)
                    {   // a kerb face: drop it where it stands on the carriageway (both its ends and its middle are on the road)
                        if (OnRoad(cx, cz) && OnRoad((a.x + b.x) * .5f, (a.z + b.z) * .5f) && OnRoad((b.x + c.x) * .5f, (b.z + c.z) * .5f)) continue;
                        keep.Add(ia); keep.Add(ib); keep.Add(ic); continue;
                    }
                    if (ymin > .1f && OnRoad(cx, cz))
                    {   // the top of a crossing: down to the road, with the road's finish
                        foreach (var v in new[] { ia, ib, ic }) { flatI.Add(flatP.Count); flatP.Add(new Vector3(l.p[v].x, .046f, l.p[v].z)); flatUv.Add(l.uv[v]); flatUv2.Add(l.uv2[v]); }
                        dropped.Add(ia); dropped.Add(ib); dropped.Add(ic); continue;
                    }
                    keep.Add(ia); keep.Add(ib); keep.Add(ic);
                }
                if (flatI.Count == 0 && keep.Count == l.i.Length) continue;
                l.i = keep.ToArray();
                if (flatI.Count > 0) added.Add(new Layer { kind = 3, sub = l.sub, p = flatP.ToArray(), uv = flatUv.ToArray(), uv2 = flatUv2.ToArray(), i = flatI.ToArray() });
                var bars = ZebraBars(l.p, dropped); if (bars != null) added.Add(bars);
            }
            list.AddRange(added);
        }

        // White bars across each crossing: group the lowered triangles that touch, find each group's long axis (across the road)
        // and paint 0.5 m bars every metre along it, running with the traffic.
        static Layer ZebraBars(Vector3[] p, List<int> tri)
        {
            if (tri.Count == 0) return null;
            var parent = new Dictionary<int, int>(); int Find(int x) { while (parent.TryGetValue(x, out var q) && q != x) { parent[x] = parent.TryGetValue(q, out var r) ? r : q; x = q; } return x; }
            void Union(int x, int y) { x = Find(x); y = Find(y); if (x != y) parent[x] = y; }
            for (int t = 0; t + 2 < tri.Count; t += 3) { foreach (var v in new[] { tri[t], tri[t + 1], tri[t + 2] }) if (!parent.ContainsKey(v)) parent[v] = v; Union(tri[t], tri[t + 1]); Union(tri[t + 1], tri[t + 2]); }
            var groups = new Dictionary<int, HashSet<int>>(); foreach (var v in new List<int>(parent.Keys)) { int r = Find(v); if (!groups.TryGetValue(r, out var g)) groups[r] = g = new HashSet<int>(); g.Add(v); }
            var P = new List<Vector3>(); var I = new List<int>();
            foreach (var g in groups.Values)
            {
                if (g.Count < 3) continue;
                float mx = 0, mz = 0; foreach (var v in g) { mx += p[v].x; mz += p[v].z; } mx /= g.Count; mz /= g.Count;
                float sxx = 0, szz = 0, sxz = 0; foreach (var v in g) { float dx = p[v].x - mx, dz = p[v].z - mz; sxx += dx * dx; szz += dz * dz; sxz += dx * dz; }
                float ang = .5f * Mathf.Atan2(2 * sxz, sxx - szz); var u = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)); var w = new Vector2(-u.y, u.x);
                float u0 = 1e9f, u1 = -1e9f, w0 = 1e9f, w1 = -1e9f;
                foreach (var v in g) { float du = (p[v].x - mx) * u.x + (p[v].z - mz) * u.y, dw = (p[v].x - mx) * w.x + (p[v].z - mz) * w.y; u0 = Mathf.Min(u0, du); u1 = Mathf.Max(u1, du); w0 = Mathf.Min(w0, dw); w1 = Mathf.Max(w1, dw); }
                u0 += .4f; u1 -= .4f; w0 += .3f; w1 -= .3f;
                if (u1 - u0 < 4 || w1 - w0 < 1.2f || w1 - w0 > 7f) continue;                  // not a crossing-shaped strip
                for (float s = u0; s + .5f <= u1; s += 1f)
                {
                    Vector3 Q(float du, float dw) => new Vector3(mx + u.x * du + w.x * dw, .052f, mz + u.y * du + w.y * dw);
                    int b = P.Count; P.Add(Q(s, w0)); P.Add(Q(s + .5f, w0)); P.Add(Q(s + .5f, w1)); P.Add(Q(s, w1));
                    I.Add(b); I.Add(b + 2); I.Add(b + 1); I.Add(b); I.Add(b + 3); I.Add(b + 2);
                }
            }
            if (I.Count == 0) return null;
            // both windings, so the bars show whichever way the strip's axes came out
            int n = I.Count; for (int k = 0; k < n; k += 3) { I.Add(I[k]); I.Add(I[k + 2]); I.Add(I[k + 1]); }
            var uv = new Vector2[P.Count]; for (int k = 0; k < uv.Length; k++) uv[k] = new Vector2(P[k].x, P[k].z);
            return new Layer { kind = 5, sub = 0, p = P.ToArray(), uv = uv, uv2 = uv, i = I.ToArray() };
        }

        void Build(Cell c)
        {
            c.loading = false;
            if (c.data == null) return;
            if (c.root != null) Destroy(c.root);
            c.root = new GameObject("Cell " + c.key) { isStatic = true };
            c.root.transform.SetParent(transform, false);
            var colliders = new List<MeshCollider>();
            c.ownedMeshes = new List<Mesh>();
            var bounds = new Bounds(); bool first = true;
            foreach (var l in c.data)
            {
                if (l.i.Length == 0) continue;
                var mesh = new Mesh { name = $"{c.key}:{l.kind}:{l.sub}", indexFormat = l.p.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                c.ownedMeshes.Add(mesh);
                mesh.vertices = l.p; mesh.uv = l.uv; mesh.uv2 = l.uv2;
                if (l.lines) mesh.SetIndices(l.i, MeshTopology.Lines, 0);
                else { mesh.triangles = l.i; mesh.RecalculateNormals(); mesh.RecalculateTangents(); }
                mesh.RecalculateBounds();
                var go = new GameObject(KindName(l.kind) + " " + l.sub) { isStatic = true, layer = l.kind <= 1 ? 4 : 0 };
                go.transform.SetParent(c.root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mats != null ? finishes.Street(mats.For(l.kind, l.sub), l.kind, l.sub) : null;
                // Walls get the lit-window overlay for their style as a second material on the same mesh.
                if (l.kind == 6 && mats != null && mats.wallGlow != null && mats.wallGlow.Length == 4 && mats.wallGlow[l.sub / 16] != null) mr.sharedMaterials = new[] { mr.sharedMaterial, mats.wallGlow[l.sub / 16] };
                mr.shadowCastingMode = l.kind == 6 || l.kind == 7 || l.kind == 9 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                // Ground, roads, sidewalks and buildings are solid; water is not (you fall in).
                if (!l.lines && (l.kind >= 2 && l.kind <= 4 || l.kind == 6 || l.kind == 7 || l.kind == 9))
                {
                    var mc = go.AddComponent<MeshCollider>(); mc.enabled = false; colliders.Add(mc);
                }
                if (first) { bounds = mr.bounds; first = false; } else bounds.Encapsulate(mr.bounds);
            }
            if (!c.towerPlanValid) Megacity.Data.RejectCell(c.key);
            c.towerColliders = c.towerPlanValid
                ? Megacity.Data.BuildCell(c.key, c.root.transform, ref bounds, c.ownedMeshes) : Array.Empty<BoxCollider>();
            var additions = new List<BoxCollider>(c.towerColliders);
            FloodDefenses.Data.Build(c.key, c.root.transform, c.ownedMeshes, additions, ref bounds);
            c.towerColliders = additions.ToArray();
            c.colliders = colliders.ToArray(); c.hasColliders = false; c.bounds = bounds;
            c.data = null;
            LoadedCells++;
        }

        // Physics meshes are cooked lazily, only for cells near the focus.
        void UpdateColliders()
        {
            var f = FocusPosition; int cooked = 0;
            foreach (var c in cells.Values)
            {
                if (c.root == null || c.colliders == null) continue;
                bool want = Pinned(c.key) || c.bounds.SqrDistance(new Vector3(f.x, c.bounds.center.y, f.z)) < colliderRadius * colliderRadius;
                if (want == c.hasColliders) continue;
                if (want && cooked++ > 1) continue;
                foreach (var mc in c.colliders) { if (want && mc.sharedMesh == null) mc.sharedMesh = mc.GetComponent<MeshFilter>().sharedMesh; mc.enabled = want; }
                foreach (var box in c.towerColliders) box.enabled = want;
                c.hasColliders = want;
                if (want && !c.scarsBuilt)
                {
                    c.scarsBuilt = true;
                    streetScars.Build(c.key, c.root.transform, c.ownedMeshes);
                }
            }
        }

        void Unload(Cell c)
        {
            Megacity.Data.ForgetCell(c.key);
            foreach (var mesh in c.ownedMeshes) Destroy(mesh);
            c.ownedMeshes.Clear();
            Destroy(c.root); c.root = null; c.colliders = null; cells.Remove(c.key); LoadedCells--;
        }

        // True once the physics ground near a point exists, so the player is not dropped before it is ready.
        public bool HasGroundNear(Vector3 p)
        {
            foreach (var c in cells.Values) if (c.hasColliders && c.bounds.Contains(new Vector3(p.x, c.bounds.center.y, p.z))) return true;
            return false;
        }

        static string KindName(int k) => k switch { 0 => "Bay", 1 => "River", 2 => "Land", 3 => "Roads", 4 => "Sidewalks", 5 => "Markings", 6 => "Walls", 7 => "Roofs", 8 => "Neon", 9 => "Ground floors", _ => "Layer" };
    }
}
