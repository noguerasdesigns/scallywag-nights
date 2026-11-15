// Exterior seawalls selected from the existing bay-facing terrain boundary.
// The source water datum and the river/bridge exclusions stay in the geographic files.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ScallywagNights.Game;
using ScallywagNights.Player;

namespace ScallywagNights.World
{
    internal sealed class FloodDefenses
    {
        [Serializable] internal sealed class Segment
        {
            public float x, z, nx, nz, length;
            public bool facility;
            public Vector3 Shore => new(x, 0f, z);
            public Vector3 Out => new(nx, 0f, nz);
            public Quaternion Rotation => Quaternion.LookRotation(new Vector3(-nz, 0, nx));
            public Vector3 Interior => Shore - Out * 8.5f;
        }

        [Serializable] sealed class Plan { public Segment[] segments; }
        const float WallTop = 46f;
        readonly Dictionary<string, List<Segment>> cells = new();
        readonly Dictionary<Vector2Int, List<Segment>> air = new();
        internal static FloodDefenses Data { get; private set; }
        internal Segment Facility { get; private set; }
        internal int Count { get; private set; }

        internal static void Load(WorldData world) => Data = new FloodDefenses(world);

        FloodDefenses(WorldData world)
        {
            if (System.Environment.GetEnvironmentVariable("SCALLYWAG_FLOOD_DEFENSE") == "off") return;
            string path = Path.Combine(WorldData.CityFolder, "flood-defense.json");
            if (!File.Exists(path)) return;
            var plan = JsonUtility.FromJson<Plan>(File.ReadAllText(path));
            if (plan?.segments == null) return;
            var owned = new HashSet<string>();
            foreach (var cell in world.cells) owned.Add(cell.key);
            foreach (var s in plan.segments)
            {
                var key = CellKey(s.Shore, world.cellSize);
                if (!owned.Contains(key)) key = CellKey(s.Shore - s.Out * 4f, world.cellSize);
                if (!owned.Contains(key)) continue;
                if (!cells.TryGetValue(key, out var sections)) cells[key] = sections = new List<Segment>();
                sections.Add(s);
                if (s.facility) Facility = s;
                Count++;
                float radius = s.length * 0.5f + 19f;
                var low = AirKey(s.x - radius, s.z - radius);
                var high = AirKey(s.x + radius, s.z + radius);
                for (int x = low.x; x <= high.x; x++) for (int z = low.y; z <= high.y; z++)
                {
                    var cell = new Vector2Int(x, z);
                    if (!air.TryGetValue(cell, out var spans)) air[cell] = spans = new List<Segment>();
                    spans.Add(s);
                }
            }
            Debug.Log($"[flood defenses] {Count} shoreline sections; coastal water datum retained");
        }

        static string CellKey(Vector3 p, float size) => $"{Mathf.FloorToInt(p.x / size)}_{Mathf.FloorToInt(-p.z / size)}";
        static Vector2Int AirKey(float x, float z) => new(Mathf.FloorToInt(x / 90f), Mathf.FloorToInt(z / 90f));

        internal bool ClearFlight(Vector3 from, Vector3 to, float radius)
        {
            if (Mathf.Min(from.y, to.y) - radius > WallTop + 10f || air.Count == 0) return true;
            var a = AirKey(Mathf.Min(from.x, to.x) - radius, Mathf.Min(from.z, to.z) - radius);
            var b = AirKey(Mathf.Max(from.x, to.x) + radius, Mathf.Max(from.z, to.z) + radius);
            for (int x = a.x; x <= b.x; x++) for (int z = a.y; z <= b.y; z++)
            {
                if (!air.TryGetValue(new Vector2Int(x, z), out var spans)) continue;
                foreach (var span in spans)
                {
                    var rotation = Quaternion.Inverse(span.Rotation);
                    var start = rotation * (from - span.Shore);
                    var end = rotation * (to - span.Shore);
                    var area = new Bounds(new Vector3(5f, WallTop / 2f, 0f),
                        new Vector3(16f + 2f * radius, WallTop + 8f + 2f * radius, span.length + 3f + 2f * radius));
                    Vector3 step = end - start;
                    if (area.Contains(start) || step.sqrMagnitude > 0.001f &&
                        area.IntersectRay(new Ray(start, step.normalized), out var hit) && hit <= step.magnitude) return false;
                }
            }
            return true;
        }

        internal void Build(string key, Transform parent, List<Mesh> meshes, List<BoxCollider> colliders, ref Bounds bounds)
        {
            if (!cells.TryGetValue(key, out var spans)) return;
            var art = WorldAssets.Instance;
            if (!art || !art.cube) return;
            var root = new GameObject("Great Flood defenses").transform;
            root.SetParent(parent, false);
            var batch = new Megacity.Batches(root, "Seawall", meshes);
            foreach (var span in spans)
            {
                var rotation = span.Rotation;
                var site = new GameObject(span.facility ? "Great Flood · Gate Control" : "Seawall section").transform;
                site.SetParent(root, false);
                site.SetPositionAndRotation(span.Shore, rotation);
                bounds.Encapsulate(span.Shore + Vector3.up * (WallTop + 8));
                void Part(Vector3 center, Vector3 size, Material material, bool solid)
                {
                    batch.Box(site.TransformPoint(center), rotation, size, material);
                    if (!solid) return;
                    var col = site.gameObject.AddComponent<BoxCollider>();
                    col.center = center;
                    col.size = size;
                    col.enabled = false;
                    colliders.Add(col);
                }

                float width = span.length + 0.7f;
                if (!span.facility)
                    Part(new Vector3(5f, 22f, 0), new Vector3(8.7f, 48f, width), art.concrete, true);
                else
                {
                    float endWidth = (width - 10.5f) * 0.5f;
                    for (int side = -1; side <= 1; side += 2)
                        Part(new Vector3(5f, 22f, side * (5.25f + endWidth * 0.5f)),
                            new Vector3(8.7f, 48f, endWidth), art.concrete, true);
                    Part(new Vector3(5f, 40.5f, 0), new Vector3(8.7f, 11f, 11f), art.portWall, true);
                    MakeFacility(site, art, colliders);
                }
                Part(new Vector3(5, WallTop + 0.15f, 0), new Vector3(9.4f, 0.3f, width), art.portRoof, true);
                Part(new Vector3(9.5f, WallTop + 0.75f, 0), new Vector3(0.26f, 1.45f, width), art.metalDark, true);
                Part(new Vector3(0.4f, WallTop + 0.75f, 0), new Vector3(0.22f, 1.45f, width), art.metalDark, true);
                Part(new Vector3(10.45f, 17.8f, 0), new Vector3(4.4f, 39f, Mathf.Min(4.2f, width * 0.45f)), art.portWall, true);
                Part(new Vector3(9.4f, 33.2f, 0), new Vector3(0.28f, 0.38f, width), art.metalDark, false);
                Part(new Vector3(10f, WallTop + 1.2f, 0), Vector3.one * 0.40f, art.signalAmber, false);
            }
            batch.Build();
        }

        static void MakeFacility(Transform site, WorldAssets art, List<BoxCollider> colliders)
        {
            Transform Part(string name, Vector3 at, Vector3 size, Material material, bool tracked = true)
            {
                var go = new GameObject(name);
                go.transform.SetParent(site, false);
                go.transform.localPosition = at;
                go.transform.localScale = size;
                go.AddComponent<MeshFilter>().sharedMesh = art.cube;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
                var col = go.AddComponent<BoxCollider>();
                if (tracked) { col.enabled = false; colliders.Add(col); }
                return go.transform;
            }
            Part("Walk-in control room floor", new Vector3(-8f, 0.08f, 0), new Vector3(10f, 0.17f, 10f), art.portRoof);
            Part("Control room ceiling", new Vector3(-8f, 3.8f, 0), new Vector3(10f, 0.25f, 10f), art.portRoof);
            for (int side = -1; side <= 1; side += 2)
            {
                Part("Control room wall", new Vector3(-8f, 1.9f, side * 4.9f), new Vector3(10f, 3.8f, 0.20f), art.portWall);
                Part("Maintenance entrance post", new Vector3(-12.9f, 1.9f, side * 3.1f),
                    new Vector3(0.23f, 3.8f, 3.8f), art.portWall);
                Part("Gate hydraulic ram", new Vector3(2.9f, 16f, side * 5.15f),
                    new Vector3(2.1f, 31f, 1.6f), art.metalDark);
                Part("Flood pump", new Vector3(-5.4f, 0.85f, side * 3.65f),
                    new Vector3(2.6f, 1.7f, 1.45f), art.portBlue);
            }
            Part("Control console", new Vector3(-5.25f, 0.5f, 0), new Vector3(1.1f, 1f, 1.8f), art.metalDark);
            Part("Control room wall", new Vector3(-3.05f, 1.9f, 0), new Vector3(0.2f, 3.8f, 10f), art.portWall);
            var gate = Part("Hydraulic gate", new Vector3(5f, 9f, 0), new Vector3(4.25f, 20f, 10.5f), art.portWall, false);
            var station = site.gameObject.AddComponent<FloodGateConsole>();
            station.Configure(site.TransformPoint(new Vector3(-6.4f, 0.2f, 0)), gate);
            var topLanding = site.TransformPoint(new Vector3(-1.25f, WallTop + 0.3f, 5.8f));
            Part("Maintenance landing", new Vector3(-0.25f, WallTop + 0.15f, 5.8f),
                new Vector3(3.2f, 0.3f, 3.25f), art.portRoof);
            Part("Maintenance landing bridge", new Vector3(0f, WallTop + 0.15f, 3.2f),
                new Vector3(3f, 0.3f, 2.6f), art.portRoof);
            VerticalLift.Create(site, topLanding - Vector3.up * WallTop, WallTop, site.rotation,
                "Flood gate access", "Seawall maintenance walk");
            Sign(site, art, "SCALLYWAG INDUSTRIES", new Vector3(0.55f, 29f, 0), 8.2f);
            Sign(site, art, "GREAT FLOOD CONTROL", new Vector3(-13.05f, 3.02f, 0), 4.0f);
        }

        static void Sign(Transform site, WorldAssets art, string words, Vector3 location, float width)
        {
            var sign = new GameObject(words);
            sign.transform.SetParent(site, false);
            sign.transform.localPosition = location;
            sign.transform.localRotation = Quaternion.Euler(0, -90, 0);
            sign.transform.localScale = new Vector3(0.02f, 1, 1);
            var visual = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.Destroy(visual.GetComponent<Collider>());
            visual.transform.SetParent(sign.transform, false);
            visual.transform.localScale = new Vector3(width / 0.02f, width * 0.2f, 1f);
            var texture = PixelFont.CreateTexture(words, Color.white, Color.clear);
            var material = new Material(art.hologram);
            material.SetTexture("_UnlitColorMap", texture);
            material.SetColor("_UnlitColor", new Color(0.45f, 1f, 1.3f));
            visual.GetComponent<Renderer>().sharedMaterial = material;
            sign.AddComponent<FloodSignResources>().Own(material, texture);
        }
    }

    internal sealed class FloodSignResources : MonoBehaviour
    {
        Material material;
        Texture2D texture;
        internal void Own(Material m, Texture2D t) { material = m; texture = t; }
        void OnDestroy() { if (material) Destroy(material); if (texture) Destroy(texture); }
    }

    internal sealed class FloodGateConsole : MonoBehaviour
    {
        Vector3 console;
        Transform shutter;
        Vector3 closed;
        bool opening;
        internal float Openness { get; private set; }
        internal Vector3 Console => console;
        internal void Configure(Vector3 place, Transform gate)
        {
            console = place; shutter = gate; closed = gate.localPosition;
        }

        void Update()
        {
            var game = GameBootstrap.Instance;
            if (!game || !game.Player || !game.City.HasGroundNear(console)) return;
            var player = game.Player;
            const string prompt = "E / Y · Cycle flood gate";
            if ((player.transform.position - console).sqrMagnitude > 3f * 3f || player.Frozen || player.InputLocked)
            {
                if (GameState.Prompt == prompt) GameState.Prompt = "";
            }
            else
            {
                if (string.IsNullOrEmpty(GameState.Prompt)) GameState.Prompt = prompt;
                if (GameInput.Interact.WasPressedThisFrame()) { opening = !opening; Sfx.Ui(530); }
            }
            float want = Mathf.MoveTowards(Openness, opening ? 1f : 0f, Time.deltaTime * 0.22f);
            var next = closed + Vector3.up * (want * 16f);
            var position = shutter.parent.TransformPoint(next);
            if (want < Openness && (position - player.transform.position).sqrMagnitude < 12f * 12f) return;
            Openness = want;
            shutter.localPosition = next;
        }
    }
}
