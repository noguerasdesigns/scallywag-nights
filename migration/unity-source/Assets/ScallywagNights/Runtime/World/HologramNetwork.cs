// Bounded, collider-free skyline advertisements. Story and faction events can borrow the network.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Game;
using UnityEngine.Rendering;

namespace ScallywagNights.World
{
    public sealed class HologramNetwork : MonoBehaviour
    {
        sealed class Projection
        {
            public Megacity.Tower tower;
            public Transform root, product;
            public Renderer panel, scan;
            public float phase, size;
        }

        static readonly string[][] Campaigns = {
            new[] { "NEW MIAMI 2099", "CITY ABOVE THE FLOOD" },
            new[] { "SCALLYWAG INDUSTRIES", "EMPIRE SKY SERVICES", "THE PLAYGROUND", "CROWN AIR LUXURY" },
            new[] { "MIDNIGHT EXCHANGE", "THE DJ PRESENTS", "SKY COMMERCE", "NIGHT SHIFT AIR" },
            new[] { "SIGNAL LOST", "OT BOYS CONTROL" },
            new[] { "DRAGON SYSTEMS", "GHOSTLINE OPTICS", "EDGEWATER SIGNAL" },
            new[] { "HAVANA CAFE", "OCHO KINGS RADIO" },
            new[] { "PORT SECURITY", "MECHANIZED AUTHORITY", "RESTRICTED AIRSPACE" }
        };
        static readonly Color[] Palettes = { Color.cyan, new(0.32f, 0.75f, 1f),
            new(0.8f, 0.22f, 0.85f), new(1f, 0.17f, 0.18f), new(0.4f, 0.3f, 1f),
            new(1f, 0.48f, 0.12f), new(0.23f, 0.42f, 1f) };
        readonly Dictionary<Megacity.Tower, Projection> active = new();
        readonly List<Megacity.Tower> toRemove = new();
        readonly Dictionary<string, Texture2D> messages = new();
        readonly Dictionary<int, (string text, float until)> overrides = new();
        MaterialPropertyBlock block;
        WorldAssets art;
        Mesh panelMesh;
        float refresh, animate;
        public static HologramNetwork Instance { get; private set; }
        public int ActiveCount => active.Count;
        public float Interference { get; set; }

        void Awake()
        {
            Instance = this;
            art = WorldAssets.Instance;
            block = new MaterialPropertyBlock();
            panelMesh = new Mesh { name = "Hologram screen" };
            panelMesh.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f),
                new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
            panelMesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            panelMesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 };
            panelMesh.RecalculateBounds();
        }

        public bool Hijack(int zone, string faction, float seconds)
        {
            if (zone < 1 || zone > 6 || !Factions.IsGang(faction) || seconds <= 0f) return false;
            overrides[zone] = (Factions.Name(faction).ToUpperInvariant() + " · SIGNAL OVERRIDE",
                Time.time + Mathf.Clamp(seconds, 1f, 120f));
            return true;
        }

        void Update()
        {
            var game = GameBootstrap.Instance;
            if (!game || !game.Player || !game.City.InitialAreaReady || !art || !art.hologram || Megacity.Data == null) return;
            Vector3 focus = game.City.FocusPosition;
            if (Time.time >= refresh)
            {
                refresh = Time.time + 0.7f;
                toRemove.Clear();
                foreach (var item in active)
                    if (FlatDistance(item.Value.root.position, focus) > 620 * 620) toRemove.Add(item.Key);
                foreach (var tower in toRemove)
                {
                    Destroy(active[tower].root.gameObject);
                    active.Remove(tower);
                }
                int budget = 4;
                foreach (var tower in Megacity.Data.All)
                {
                    if (active.Count >= 19 || budget == 0) break;
                    if (!Eligible(tower) || active.ContainsKey(tower) || FlatDistance(tower.At(0), focus) > 540 * 540 ||
                        !game.City.HasGroundNear(tower.At(0))) continue;
                    active.Add(tower, Build(tower));
                    budget--;
                }
            }
            if (Time.time < animate) return;
            animate = Time.time + 0.1f;
            var camera = Camera.main;
            if (!camera) return;
            foreach (var projection in active.Values)
            {
                float t = Time.time + projection.phase;
                int zone = projection.tower.zone;
                var table = Campaigns[zone];
                string message = overrides.TryGetValue(zone, out var hack) && Time.time < hack.until
                    ? hack.text : table[Mathf.FloorToInt(t / 8f) % table.Length];
                var delta = projection.root.position - camera.transform.position;
                delta.y = 0;
                if (delta.sqrMagnitude > 0.1f) projection.root.rotation = Quaternion.LookRotation(delta);
                float noise = Mathf.Clamp01(Interference);
                float power = (0.65f + Mathf.Sin(t * 3f) * (0.075f + noise * 0.18f)) *
                    Mathf.SmoothStep(0.42f, 1f, Mathf.Abs(Mathf.Sin(Mathf.PI * (t % 8f) / 8f)));
                block.Clear();
                block.SetTexture("_UnlitColorMap", Texture(message));
                block.SetColor("_UnlitColor", Palettes[zone] * (power * Mathf.Lerp(.4f, 1f, WorldTimeManager.NightWeight)));
                projection.panel.SetPropertyBlock(block);
                projection.scan.transform.localPosition = new Vector3(Mathf.Sin(t * 2.5f) * noise * 0.25f,
                    (Mathf.Repeat(t * 0.3f, 1f) - 0.5f) * projection.size * 0.34f, -0.025f);
                projection.product.localRotation = Quaternion.Euler(Mathf.Sin(t) * 8f, t * 16f % 360f, 0);
            }
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        { var d = a - b; return d.x * d.x + d.z * d.z; }

        static bool Eligible(Megacity.Tower tower) => tower.landmark || tower.commerce > 0 ||
            (tower.zone is 1 or 2 ? tower.seed % 4 == 0 : tower.zone is 4 or 6 ? tower.seed % 7 == 0 : tower.seed % 19 == 0);

        Projection Build(Megacity.Tower tower)
        {
            var root = new GameObject("Sky hologram").transform;
            root.SetParent(transform, false);
            float height = tower.zone is 3 or 5 ? tower.top + 6f : Mathf.Lerp(tower.baseY, tower.top, 0.7f);
            root.position = tower.At(height) + tower.Rotation * new Vector3(tower.hw + 6f, 0, tower.hd * 0.2f);
            float size = tower.zone is 1 or 2 ? 28f : tower.zone is 3 or 5 ? 9f : 21f;
            var panel = Part(root, "Campaign screen", panelMesh, Vector3.zero, new Vector3(size, size * 0.38f, 1));
            var scan = Part(root, "Scanline", art.cube, Vector3.zero, new Vector3(size, 0.075f, 0.035f));
            var product = new GameObject("Product projection").transform;
            product.SetParent(root, false);
            product.localPosition = Vector3.up * size * 0.33f;
            if (tower.seed % 3 == 0 && tower.zone is 1 or 2 or 4)
            {
                Part(product, "Mascot face", art.cube, Vector3.up * (size * 0.18f), Vector3.one * (size * 0.13f));
                Part(product, "Mascot torso", art.cube, Vector3.zero, new Vector3(size * 0.21f, size * 0.22f, size * 0.09f));
                for (int side = -1; side <= 1; side += 2)
                {
                    var limb = Part(product, "Mascot arm", art.cube,
                        new Vector3(side * size * 0.14f, -size * 0.015f, 0), new Vector3(size * 0.055f, size * 0.22f, size * 0.06f));
                    limb.transform.localRotation = Quaternion.Euler(0, 0, side * 16f);
                    Part(product, "Mascot leg", art.cube, new Vector3(side * size * 0.058f, -size * 0.19f, 0),
                        new Vector3(size * 0.07f, size * 0.24f, size * 0.068f));
                }
            }
            else Part(product, "Rotating emblem", art.cube, Vector3.zero, new Vector3(size * 0.25f, size * 0.12f, size * 0.25f));
            Part(product, "Orbit", art.cube, Vector3.up * 1.4f, new Vector3(size * 0.33f, 0.12f, size * 0.32f));
            return new Projection { tower = tower, root = root, panel = panel, scan = scan, size = size,
                product = product, phase = tower.seed % 19 };
        }

        Renderer Part(Transform parent, string name, Mesh mesh, Vector3 local, Vector3 size)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = local;
            root.transform.localScale = size;
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = art.hologram;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        Texture2D Texture(string message)
        {
            if (!messages.TryGetValue(message, out var texture))
                messages[message] = texture = PixelFont.CreateTexture(message, Color.white, Color.clear);
            return texture;
        }

        void OnDestroy()
        {
            foreach (var texture in messages.Values) Destroy(texture);
            Destroy(panelMesh);
            if (Instance == this) Instance = null;
        }
    }
}
