using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ScallywagNights.Game;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    // A separate observation deck. It mirrors the streamed geometry without activating a second city simulation.
    internal sealed class MirrorCity : MonoBehaviour
    {
        const float GalleryWidth = 120f, GalleryDepth = 98f, ExhibitWidth = 108f, ExhibitDepth = 83f;
        const float GalleryStart = 11f, GalleryHeight = 10f, ModelBase = -3.8f;
        const int CellsPerBatch = 32;
        readonly List<Mesh> meshes = new();
        readonly List<Material> materials = new();
        readonly CancellationTokenSource lifetime = new();
        Transform gallery, model, galleryLights;
        WorldAssets assets;
        bool started, failed;
        internal bool Ready { get; private set; }
        Material[] palette;
        Material[] windows;

        internal void Build(WorldAssets art)
        {
            assets = art;
            gallery = new GameObject("Mirror City · Observation Gallery").transform;
            gallery.SetParent(transform, false);
            gallery.localPosition = new(0, 0, GalleryStart + GalleryDepth / 2f);
            model = new GameObject("Reflected Miami geography").transform;
            model.SetParent(gallery, false);
            model.localPosition = new(0, ModelBase, 0);
            galleryLights = new GameObject("Mirror City perimeter lighting").transform;
            galleryLights.SetParent(gallery, false);
            galleryLights.gameObject.SetActive(false);


            var floor = Lit("Volcanic glass promenade", new(.065f, .076f, .10f));
            var shell = Lit("Black alloy gallery shell", new(.026f, .035f, .054f));
            var light = Unlit("Violet bioluminescent trim", new(.72f, .24f, 1.9f));
            var rail = Unlit("Cyan bioluminescent trim", new(.08f, .68f, .92f));
            float sideWidth = (GalleryWidth - ExhibitWidth) * .5f;
            float endDepth = (GalleryDepth - ExhibitDepth) * .5f;
            for (int side = -1; side <= 1; side += 2)
            {
                Part("Promenade", new(side * (ExhibitWidth + sideWidth) * .5f, -.18f, 0), new(sideWidth, .36f, GalleryDepth), floor);
                Part("Observation landing", new(0, -.18f, side * (ExhibitDepth + endDepth) * .5f), new(ExhibitWidth, .36f, endDepth), floor);
                Part("Gallery side shell", new(side * GalleryWidth * .5f, 5, 0), new(.32f, GalleryHeight, GalleryDepth), shell);
                Part("Side safety barrier", new(side * ExhibitWidth * .5f, .53f, 0), new(.18f, 1.06f, ExhibitDepth), shell);
                Part("End safety barrier", new(0, .53f, side * ExhibitDepth * .5f), new(ExhibitWidth, 1.06f, .18f), shell);
                Part("Side observation glass", new(side * ExhibitWidth * .5f, 5.53f, 0), new(.09f, 8.94f, ExhibitDepth), art.storeGlass);
                Part("End observation glass", new(0, 5.53f, side * ExhibitDepth * .5f), new(ExhibitWidth, 8.94f, .09f), art.storeGlass);
                Part("Promenade guide light", new(side * 58.1f, .016f, 0), new(.11f, .028f, GalleryDepth - 1), light, false);
                Part("Landing guide light", new(0, .016f, side * 46.4f), new(ExhibitWidth - 1, .028f, .11f), light, false);
                Part("Side rail light", new(side * ExhibitWidth * .5f, 1.066f, 0), new(.12f, .04f, ExhibitDepth), rail, false);
                Part("End rail light", new(0, 1.066f, side * ExhibitDepth * .5f), new(ExhibitWidth, .04f, .12f), rail, false);
                Part("Entry bulkhead", new(side * 31.5f, 5, -GalleryDepth * .5f), new(57f, GalleryHeight, .32f), shell);
                Part("Ceiling inlay", new(side * 57, 9.81f, 0), new(.17f, .12f, GalleryDepth), light, false);
                for (int bay = -2; bay <= 2; bay++)
                {
                    float z = bay * 20f;
                    Part("Bulkhead pillar", new(side * 59.55f, 4.94f, z), new(.55f, 9.88f, 1.5f), floor);
                    Part("Pillar status light", new(side * 59.24f, 2.7f, z), new(.12f, 2.8f, .11f), rail, false);
                    GalleryLamp(new Vector3(side * 56.2f, 7.4f, z), new Color(.41f, .41f, 1f));
                }
                GalleryLamp(new Vector3(0f, 7.4f, side * 45.5f), new Color(.32f, .65f, 1f));
            }
            Part("Far gallery bulkhead", new(0, 5, GalleryDepth * .5f), new(GalleryWidth, GalleryHeight, .32f), shell);
            Part("Entry lintel", new(0, 7, -GalleryDepth * .5f), new(6f, 6f, .32f), shell);
            Part("Gallery ceiling", new(0, GalleryHeight, 0), new(GalleryWidth, .24f, GalleryDepth), shell);
            Part("Exhibit foundation", new(0, ModelBase - .48f, 0), new(ExhibitWidth, .36f, ExhibitDepth), shell);
            var sign = Unlit("Mirror City sign", Color.white);
            sign.SetTexture("_UnlitColorMap", PixelFont.Texture("MIRROR CITY", new(.49f, .82f, 1f), new(.012f, .018f, .045f)));
            // The sign faces the arrival chamber.
            var board = new GameObject("Mirror City entrance sign");
            board.transform.SetParent(transform, false);
            board.transform.localPosition = new(0, 3.55f, 10.8f);
            board.transform.localScale = new(4.8f, .60f, 1f);
            var quad = new Mesh { name = "Mirror City sign face" };
            meshes.Add(quad);
            quad.vertices = new[] { new Vector3(-.5f,-.5f,0), new Vector3(-.5f,.5f,0), new Vector3(.5f,.5f,0), new Vector3(.5f,-.5f,0) };
            quad.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            board.AddComponent<MeshFilter>().sharedMesh = quad;
            board.AddComponent<MeshRenderer>().sharedMaterial = sign;
        }

        void Part(string label, Vector3 at, Vector3 size, Material material, bool solid = true) =>
            SkydeckDestinations.Box(gallery, label, at, size, material, assets, solid);

        void GalleryLamp(Vector3 at, Color color)
        {
            var fixture = new GameObject("Recessed promenade wash");
            fixture.transform.SetParent(galleryLights, false);
            fixture.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(90, 0, 0));
            var lamp = fixture.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.spotAngle = 79;
            lamp.color = color;
            lamp.range = 13;
            lamp.lightUnit = LightUnit.Lumen;
            lamp.intensity = 2440;
            lamp.shadows = LightShadows.None;
            fixture.AddComponent<HDAdditionalLightData>();
        }

        Material Lit(string name, Color color)
        {
            var material = new Material(assets.concrete) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", .33f);
            material.SetFloat("_Smoothness", .63f);
            materials.Add(material);
            return material;
        }

        Material Unlit(string name, Color color)
        {
            var material = new Material(assets.neonCyan) { name = name };
            material.SetColor("_UnlitColor", color);
            materials.Add(material);
            return material;
        }

        void Update()
        {
            var game = GameBootstrap.Instance;
            if (!game || !game.Player) return;
            var local = transform.InverseTransformPoint(game.Player.transform.position);
            bool inside = Mathf.Abs(local.x) <= GalleryWidth * .5f && local.y > ModelBase - 1f
                && local.y < GalleryHeight && local.z >= -11f && local.z <= GalleryStart + GalleryDepth;
            if (inside) Prepare();
            if (galleryLights.gameObject.activeSelf != inside) galleryLights.gameObject.SetActive(inside);
            bool showModel = inside && !failed;
            if (model.gameObject.activeSelf != showModel) model.gameObject.SetActive(showModel);
        }

        internal void Prepare()
        {
            if (started) return;
            started = true;

            StartCoroutine(Load(WorldData.Load(), lifetime.Token));
        }

        IEnumerator Load(WorldData world, CancellationToken cancel)
        {
            palette = new[]
            {
                Unlit("Abyssal bay", new(.11f, .25f, .39f)),
                Unlit("Tidal river", new(.13f, .43f, .67f)),
                Unlit("Obsidian terrain", new(.20f, .16f, .28f)),
                Unlit("Cyan road network", new(.15f, .78f, .93f)),
                Unlit("Sidewalks", new(.18f, .18f, .32f)),
                Unlit("Road markings", new(.2f, .56f, .60f)),
                Unlit("Amethyst facades", new(.35f, .19f, .55f)),
                Unlit("Slate roofs", new(.54f, .41f, .80f)),
                Unlit("Violet skyline accents", new(.83f, .22f, 1.46f)),
                Unlit("Ground-floor facades", new(.19f, .115f, .30f))
            };
            windows = new Material[4];
            var sources = CityMaterials.Instance.wallGlow;
            for (int i = 0; i < windows.Length; i++)
            {
                if (sources == null || i >= sources.Length || !sources[i]) continue;
                windows[i] = new Material(sources[i]) { name = "Mirror City window lights" };
                windows[i].SetColor("_Tint", new Color(.67f, .20f, 1f));
                windows[i].SetFloat("_Gain", .65f);
                materials.Add(windows[i]);
            }
            float x = (world.bounds[0] + world.bounds[2]) * .5f;
            float z = (world.bounds[1] + world.bounds[3]) * .5f;
            float scale = Mathf.Min((ExhibitWidth - 2) / (world.bounds[2] - world.bounds[0]),
                (ExhibitDepth - 2) / (world.bounds[3] - world.bounds[1]));
            var origin = new Vector3(x, 0, z);
            Vector3 Reflect(Vector3 p) => new((origin.x - p.x) * scale, p.y * scale, (p.z - origin.z) * scale);
            Material Recolor(Material m) => m.HasProperty("_UnlitColor") ? palette[8]
                : m == assets.glassOpaque || m == assets.towerGlass ? palette[6] : palette[7];
            AddScallywagTower(origin, scale);
            var megacity = Megacity.Data;
            string folder = Path.Combine(WorldData.CityFolder, "cells");
            for (int offset = 0; offset < world.cells.Length; offset += CellsPerBatch)
            {
                int start = offset;
                var task = Task.Run(() => ReadBatch(world.cells, folder, start, origin, scale, megacity, cancel), cancel);
                while (!task.IsCompleted) yield return null;
                if (task.IsFaulted)
                {
                    Debug.LogError($"Mirror City source cells {start}–{start + CellsPerBatch - 1}: {task.Exception?.GetBaseException().Message}");
                    failed = true;
                    if (model.gameObject.activeSelf) GameState.ShowBanner("Mirror City projection unavailable", 3f);
                    model.gameObject.SetActive(false);
                    yield break;
                }
                if (task.IsCanceled) yield break;
                if (megacity != null)
                {
                    var skyline = new Megacity.Batches(model, "Reflected skyline", meshes, Reflect, Recolor);
                    foreach (var key in task.Result.skylineCells) megacity.AddMirrorShells(key, assets, skyline);
                    skyline.Build();
                }
                foreach (var pair in task.Result.geometry)
                {
                    BuildMesh(pair.Key, pair.Value);
                    yield return null;
                }
            }
            Ready = true;
            Debug.Log($"[Mirror City] Reflected all {world.cells.Length} mapped cells.");
        }

        void AddScallywagTower(Vector3 origin, float scale)
        {
            var landmark = Landmarks.Instance;
            if (!landmark || !landmark.Tower) return;
            var reflection = new GameObject("Reflected Scallywag Towers").transform;
            reflection.SetParent(model, false);
            reflection.localScale = new Vector3(-scale, scale, scale);
            foreach (var source in landmark.Tower.GetComponentsInChildren<MeshFilter>())
            {
                var sourceRenderer = source.GetComponent<MeshRenderer>();
                if (!source.sharedMesh || !sourceRenderer || !sourceRenderer.enabled) continue;
                var replica = new GameObject(source.name).transform;
                replica.SetParent(reflection, false);
                replica.localPosition = source.transform.position - origin;
                replica.localRotation = source.transform.rotation;
                replica.localScale = source.transform.lossyScale;
                replica.gameObject.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                var renderer = replica.gameObject.AddComponent<MeshRenderer>();
                var mapped = sourceRenderer.sharedMaterials;
                for (int i = 0; i < mapped.Length; i++)
                    mapped[i] = mapped[i] && mapped[i].HasProperty("_UnlitColor") ? palette[8] : palette[7];
                renderer.sharedMaterials = mapped;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        sealed class Batch
        {
            internal readonly List<Vector3> vertices = new();
            internal readonly List<Vector2> uv = new(), uv2 = new();
            internal readonly List<int> indices = new();
        }

        static (Dictionary<(int kind, int style, bool lines), Batch> geometry, List<string> skylineCells)
            ReadBatch(CellInfo[] cells, string folder, int start, Vector3 origin, float scale,
                Megacity megacity, CancellationToken cancel)
        {
            var batches = new Dictionary<(int kind, int style, bool lines), Batch>();
            var skylineCells = new List<string>();
            for (int i = start; i < cells.Length && i < start + CellsPerBatch; i++)
            {
                cancel.ThrowIfCancellationRequested();
                string keyOnDisk = cells[i].key;
                byte[] data = File.ReadAllBytes(Path.Combine(folder, keyOnDisk + ".bin"));
                if (megacity != null && megacity.MatchesCell(keyOnDisk, data)) skylineCells.Add(keyOnDisk);
                foreach (var layer in CityStreamer.Parse(data))
                {
                    if (layer.kind > 9 || layer.i.Length == 0) continue;
                    var key = ((int)layer.kind, layer.kind == 6 ? layer.sub / 16 : 0, layer.lines);
                    if (!batches.TryGetValue(key, out var batch)) batches[key] = batch = new Batch();
                    int first = batch.vertices.Count;
                    foreach (var p in layer.p)
                        batch.vertices.Add(new((origin.x - p.x) * scale, p.y * scale, (p.z - origin.z) * scale));
                    if (layer.kind == 6)
                    {
                        batch.uv.AddRange(layer.uv);
                        batch.uv2.AddRange(layer.uv2);
                    }
                    if (layer.lines)
                    {
                        foreach (int index in layer.i) batch.indices.Add(first + index);
                    }
                    else
                    {
                        for (int j = 0; j < layer.i.Length; j += 3)
                        {
                            batch.indices.Add(first + layer.i[j]);
                            batch.indices.Add(first + layer.i[j + 2]);
                            batch.indices.Add(first + layer.i[j + 1]);
                        }
                    }
                }
            }
            return (batches, skylineCells);
        }

        void BuildMesh((int kind, int style, bool lines) key, Batch batch)
        {
            var mesh = new Mesh { name = palette[key.kind].name, indexFormat = IndexFormat.UInt32 };
            meshes.Add(mesh);
            mesh.SetVertices(batch.vertices);
            if (key.kind == 6)
            {
                mesh.SetUVs(0, batch.uv);
                mesh.SetUVs(1, batch.uv2);
            }
            mesh.SetIndices(batch.indices, key.lines ? MeshTopology.Lines : MeshTopology.Triangles, 0);
            mesh.UploadMeshData(true);
            var part = new GameObject(mesh.name);
            part.transform.SetParent(model, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = palette[key.kind];
            if (key.kind == 6 && key.style < windows.Length && windows[key.style])
                renderer.sharedMaterials = new[] { renderer.sharedMaterial, windows[key.style] };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        void OnDestroy()
        {
            lifetime.Cancel();
            lifetime.Dispose();
            foreach (var mesh in meshes) Destroy(mesh);
            foreach (var material in materials) Destroy(material);
        }
    }
}
