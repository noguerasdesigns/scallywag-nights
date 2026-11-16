using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScallywagNights.World
{
    // Owns an independently streamed district, its render meshes and its collision surfaces.
    internal sealed class GeographicDistrict : MonoBehaviour
    {
        const float LoadRadius = 420f, RetainRadius = 645f;
        readonly Dictionary<string, Cell> loaded = new();
        readonly HashSet<string> failed = new();
        readonly List<string> expired = new();
        CellInfo[] sources;
        float cellSize, deadline;
        string folder;
        Material[] palette;
        bool reflect;
        Vector3 focus;
        Task<(List<CityStreamer.Layer> layers, bool skyline)> read;
        CellInfo pending;
        Func<int, Material> windowMaterial;
        Func<int,int,Material> surfaceMaterial;
        bool mirrorSkyline;

        sealed class Cell
        {
            internal GameObject root;
            internal List<Mesh> meshes = new();
        }

        internal void Configure(CellInfo[] cells, string path, float size, Material[] materials, bool reflected,
            Func<int, Material> windows = null, bool skyline = false, Func<int,int,Material> style = null)
        {
            sources = cells;
            folder = path;
            cellSize = size;
            palette = materials;
            reflect = reflected;
            windowMaterial = windows;
            surfaceMaterial = style;
            mirrorSkyline = skyline;
        }

        internal Vector3 ToWorld(Vector3 source) => transform.position + new Vector3(reflect ? -source.x : source.x, source.y, source.z);
        internal Vector3 ToSource(Vector3 world)
        {
            var relative = world - transform.position;
            if (reflect) relative.x = -relative.x;
            return relative;
        }

        internal void Focus(Vector3 at) => focus = ToSource(at);
        internal int Loaded => loaded.Count;
        internal bool HasCell(Vector3 at)
        {
            var source = ToSource(at);
            var key = WorldData.CellOf(source.x, source.z, cellSize);
            return loaded.ContainsKey(key.x + "_" + key.y);
        }

        float Distance(CellInfo info)
        {
            float x = (info.x + .5f) * cellSize, z = -(info.z + .5f) * cellSize;
            return Mathf.Max(Mathf.Abs(x - focus.x), Mathf.Abs(z - focus.z));
        }

        void Update()
        {
            if (sources == null) return;
            if (read != null && read.IsCompleted)
            {
                if (read.IsFaulted)
                {
                    failed.Add(pending.key);
                    Debug.LogWarning($"[{name}] cell {pending.key}: {read.Exception?.GetBaseException().Message}");
                }
                else if (Distance(pending) < RetainRadius)
                    Build(pending, read.Result.layers, read.Result.skyline);
                read = null;
            }
            if (Time.unscaledTime < deadline && read != null) return;
            deadline = Time.unscaledTime + .2f;

            expired.Clear();
            foreach (var info in sources)
                if (loaded.ContainsKey(info.key) && Distance(info) > RetainRadius) expired.Add(info.key);
            foreach (var key in expired)
            {
                Release(loaded[key]);
                loaded.Remove(key);
            }

            if (read != null) return;
            CellInfo nearest = null;
            float best = LoadRadius;
            foreach (var info in sources)
            {
                if (loaded.ContainsKey(info.key) || failed.Contains(info.key)) continue;
                float distance = Distance(info);
                if (distance >= best) continue;
                nearest = info;
                best = distance;
            }
            if (nearest == null) return;
            pending = nearest;
            string path = Path.Combine(folder, nearest.key + ".bin");
            var plan = mirrorSkyline ? Megacity.Data : null;
            string sourceKey = nearest.key;
            read = Task.Run(() =>
            {
                var bytes = File.ReadAllBytes(path);
                return (CityStreamer.Parse(bytes), plan != null && plan.MatchesCell(sourceKey, bytes));
            });
        }

        void Build(CellInfo info, List<CityStreamer.Layer> layers, bool skyline)
        {
            var cell = new Cell { root = new GameObject("District cell " + info.key) };
            cell.root.transform.SetParent(transform, false);
            loaded.Add(info.key, cell);
            if (skyline && Megacity.Data != null && WorldAssets.Instance)
            {
                Vector3 Reflect(Vector3 p) => new(-p.x, p.y, p.z);
                Material Recolor(Material m) => m.HasProperty("_UnlitColor") ? palette[8] :
                    surfaceMaterial?.Invoke(6,0) ?? palette[6];
                var shells = new Megacity.Batches(cell.root.transform, "Mirror skyline", cell.meshes, Reflect, Recolor);
                Megacity.Data.AddMirrorShells(info.key, WorldAssets.Instance, shells);
                foreach (var renderer in shells.Build(keepReadable: true)) renderer.gameObject.AddComponent<MeshCollider>();
            }
            foreach (var layer in layers)
            {
                if (layer.kind >= palette.Length || layer.i.Length == 0 || !palette[layer.kind]) continue;
                if (reflect)
                {
                    for (int i = 0; i < layer.p.Length; i++) layer.p[i].x = -layer.p[i].x;
                    if (!layer.lines)
                        for (int i = 0; i < layer.i.Length; i += 3)
                            (layer.i[i + 1], layer.i[i + 2]) = (layer.i[i + 2], layer.i[i + 1]);
                }
                var mesh = new Mesh { name = $"District {info.key}:{layer.kind}", indexFormat = IndexFormat.UInt32 };
                cell.meshes.Add(mesh);
                mesh.vertices = layer.p;
                mesh.uv = layer.uv;
                mesh.uv2 = layer.uv2;
                mesh.SetIndices(layer.i, layer.lines ? MeshTopology.Lines : MeshTopology.Triangles, 0);
                var skin = surfaceMaterial?.Invoke(layer.kind,layer.sub);
                if (!layer.lines)
                {
                    mesh.RecalculateNormals();
                    if (skin && skin.HasProperty("_NormalMap")) mesh.RecalculateTangents();
                }
                var label = reflect && layer.kind == 3 ? "Roads " + layer.sub : palette[layer.kind].name;
                var item = new GameObject(label);
                item.transform.SetParent(cell.root.transform, false);
                item.AddComponent<MeshFilter>().sharedMesh = mesh;
                var draw = item.AddComponent<MeshRenderer>();
                draw.sharedMaterial = skin ? skin : palette[layer.kind];
                draw.shadowCastingMode = ShadowCastingMode.Off;
                var windows = layer.kind == 6 ? windowMaterial?.Invoke(layer.sub / 16) : null;
                if (windows) draw.sharedMaterials = new[] { draw.sharedMaterial, windows };
                if (!layer.lines && (layer.kind is 2 or 3 or 4 or 6 or 7 or 9 || !reflect && layer.kind == 0))
                    item.AddComponent<MeshCollider>().sharedMesh = mesh;
                else mesh.UploadMeshData(true);
            }
        }

        static void Release(Cell cell)
        {
            cell.root.SetActive(false);
            Destroy(cell.root);
            foreach (var mesh in cell.meshes) Destroy(mesh);
        }

        void OnDestroy()
        {
            foreach (var entry in loaded.Values)
            {
                if (entry.root) entry.root.SetActive(false);
                foreach (var mesh in entry.meshes) Destroy(mesh);
            }
        }
    }
}
