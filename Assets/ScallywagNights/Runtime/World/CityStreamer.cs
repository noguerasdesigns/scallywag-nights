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
            int pending = 0, near = 0;
            foreach (var info in world.cells)
            {
                // Cell (x, z) covers Unity x in [x*cs, (x+1)*cs] and Unity z in [-(z+1)*cs, -z*cs].
                float cx = (info.x + 0.5f) * cs, cz = -(info.z + 0.5f) * cs;
                float d = Mathf.Max(0, Mathf.Max(Mathf.Abs(f.x - cx), Mathf.Abs(f.z - cz)) - cs * 0.5f);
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

        internal static List<Layer> Parse(byte[] b)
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
            return list;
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
                bool want = c.bounds.SqrDistance(new Vector3(f.x, c.bounds.center.y, f.z)) < colliderRadius * colliderRadius;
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
