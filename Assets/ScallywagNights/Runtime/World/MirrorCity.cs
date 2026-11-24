using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ScallywagNights.Game;
using ScallywagNights.Player;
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
        readonly Dictionary<(int kind,int source),Material> streetSkins = new();
        readonly Dictionary<int,Material> cityWindows = new();
        readonly CancellationTokenSource lifetime = new();
        Transform gallery, model, galleryLights;
        WorldAssets assets;
        bool started, failed;
        Transform streetTerminal;
        GeographicDistrict street;
        Vector3 streetArrival;
        bool crossing;
        string streetPrompt;
        Vector3 miamiGate;
        float leaveHold;
        const float LeaveSeconds = 1.5f;
        internal static MirrorCity ActiveStreet { get; private set; }
        internal Vector3 ReturnMarker => streetArrival;
        internal Vector3 SourcePosition(Vector3 at) => street ? street.ToSource(at) : at;
        internal Vector3 StreetPosition(Vector3 source) => street ? street.ToWorld(source) : source;
        internal static Vector3 ReflectDirection(Vector3 direction) => new(-direction.x, direction.y, direction.z);
        internal bool GroundReady(Vector3 at) => street && street.HasCell(at);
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
            streetTerminal = new GameObject("Mirror City access gate").transform;
            streetTerminal.SetParent(gallery, false);
            streetTerminal.localPosition = new(7f, .06f, -GalleryDepth * .5f + 4f);
            for (int side = -1; side <= 1; side += 2)
                SkydeckDestinations.Box(streetTerminal, "Street gate pylon", new(side * 1.6f, 1.5f, 0), new(.15f, 3f, .2f), light, art);
            SkydeckDestinations.Box(streetTerminal, "Street gate header", new(0, 3, 0), new(3.3f, .16f, .2f), rail, art, false);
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
            var player = game.Player;
            if (streetPrompt != null && GameState.Prompt == streetPrompt) GameState.Prompt = "";
            streetPrompt = null;
            if (crossing) return;
            if (ActiveStreet == this)
            {
                var point = player.transform.position;
                if (street && point.x > 23000)
                {
                    street.Focus(point);
                    if (CanTransfer(player))
                    {
                        if ((point - streetArrival).sqrMagnitude < 4.3f * 4.3f) { leaveHold = 0; OfferStreet("Return to the mothership gallery", () => ExitStreet(player)); }
                        else if ((point - miamiGate).sqrMagnitude < 3.2f * 3.2f) { leaveHold = 0; OfferStreet("Exit to Miami", () => ExitToMiami(player)); }
                        else HoldToLeave(player);
                    }
                    else leaveHold = 0;
                    return;
                }
                ExitStreet(null);
            }
            var local = transform.InverseTransformPoint(player.transform.position);
            bool inside = Mathf.Abs(local.x) <= GalleryWidth * .5f && local.y > ModelBase - 1f
                && local.y < GalleryHeight && local.z >= -11f && local.z <= GalleryStart + GalleryDepth;
            if (inside) Prepare();
            if (galleryLights.gameObject.activeSelf != inside) galleryLights.gameObject.SetActive(inside);
            bool showModel = inside && !failed;
            if (model.gameObject.activeSelf != showModel) model.gameObject.SetActive(showModel);
            if (inside && Ready && CanTransfer(player) && (player.transform.position - streetTerminal.position).sqrMagnitude < 3.4f * 3.4f)
                OfferStreet("Explore Mirror City streets", () => StartCoroutine(EnterStreet(player)));
        }

        static bool CanTransfer(PlayerController player) =>
            !Story.MainMenu.Open && !Story.Cinematics.Playing && !Story.Dialogue.Active &&
            !player.InputLocked && !player.Frozen && !player.Flying && Cursor.lockState == CursorLockMode.Locked;

        void OfferStreet(string destination, System.Action action)
        {
            if (!string.IsNullOrEmpty(GameState.Prompt)) return;
            GameState.Prompt = streetPrompt = "E / Y · " + destination;
            if (GameInput.Interact.WasPressedThisFrame()) action();
        }

        IEnumerator EnterStreet(PlayerController player)
        {
            crossing = true;
            player.Frozen = true;
            GameState.ShowBanner("Opening Mirror City", 3f);
            var world = WorldData.Load();
            var district = new GameObject("Mirror City street realm");
            district.transform.SetParent(transform, true);
            district.transform.position = new Vector3(32000, 0, 500);
            street = district.AddComponent<GeographicDistrict>();
            street.Configure(world.cells, Path.Combine(WorldData.CityFolder, "cells"), world.cellSize,
                palette, true, StreetWindows, skyline: true, style: StreetSkin);
            var target = street.ToWorld(world.StreetSpawn);
            street.Focus(target);
            float until = Time.unscaledTime + 12;
            while (player && !street.HasCell(target) && Time.unscaledTime < until) yield return null;
            Physics.SyncTransforms();
            if (!player || !Physics.Raycast(target + Vector3.up * 2f, Vector3.down, out var floor, 4f,
                    PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore))
            {
                Destroy(district);
                street = null;
                if (player) player.Frozen = false;
                crossing = false;
                GameState.ShowBanner("Mirror City streets unavailable", 3);
                yield break;
            }
            streetArrival = floor.point + Vector3.up * .12f;
            var portal = new GameObject("Mirror City return gate").transform;
            portal.SetParent(district.transform, true);
            portal.position = streetArrival + Vector3.back * 3f;
            SkydeckDestinations.Box(portal, "Return beacon", new(0, 1.5f, 0), new(.3f, 3f, .3f), palette[8], assets, false);
            // a second gate beside the arrival beacon goes straight back to the real city
            miamiGate = streetArrival + Vector3.right * 4.5f;
            var exit = new GameObject("Mirror City exit to Miami").transform;
            exit.SetParent(district.transform, true);
            exit.position = miamiGate + Vector3.back * 1.5f;
            SkydeckDestinations.Box(exit, "Miami exit post", new(-1.1f, 1.5f, 0), new(.25f, 3f, .25f), palette[3], assets, false);
            SkydeckDestinations.Box(exit, "Miami exit post", new(1.1f, 1.5f, 0), new(.25f, 3f, .25f), palette[3], assets, false);
            SkydeckDestinations.Box(exit, "Miami exit lintel", new(0, 3.1f, 0), new(2.5f, .22f, .25f), palette[3], assets, false);
            ActiveStreet = this;
            model.gameObject.SetActive(false);
            galleryLights.gameObject.SetActive(false);
            player.Teleport(streetArrival, 180);
            player.Frozen = false;
            crossing = false;
            GameState.ShowBanner("Mirror City · Brickell   (hold E anywhere to return to Miami)", 5);
        }

        Material StreetSkin(int kind,int variant)
        {
            if (kind is not (0 or 1 or 2 or 3 or 4 or 5 or 6 or 7 or 9)) return null;
            if (streetSkins.TryGetValue((kind,variant),out var material)) return material;
            var source=CityMaterials.Instance.For(kind,variant);
            if (!source || !source.HasProperty("_BaseColor")) return null;
            material=new Material(source) {name="Mirror City alloy · "+source.name};
            var tint=kind switch
            {
                0 or 1 => new Color(.024f,.092f,.14f),
                2 => new Color(.25f,.29f,.37f),
                3 => new Color(.56f,.68f,.82f),
                4 => new Color(.37f,.52f,.66f),
                5 => new Color(.36f,.90f,1f),
                6 => new Color(.42f,.57f,.74f),
                7 => new Color(.21f,.30f,.44f),
                _ => new Color(.54f,.62f,.77f)
            };
            material.SetColor("_BaseColor",tint);
            if (kind is 6 or 7 or 9)
            {
                material.SetFloat("_Metallic",.68f);
                material.SetFloat("_Smoothness",.74f);
                if (material.HasProperty("_EmissiveColor"))
                    material.SetColor("_EmissiveColor",kind==9 ? new Color(.036f,.07f,.12f) : new Color(.018f,.027f,.065f));
            }
            materials.Add(material);
            streetSkins.Add((kind,variant),material);
            return material;
        }

        Material StreetWindows(int style)
        {
            if (cityWindows.TryGetValue(style,out var material)) return material;
            if (style<0 || style>=windows.Length || !windows[style]) return null;
            material=new Material(windows[style]) {name="Reconstructed district facade lights"};
            material.SetColor("_Tint",style%2==0 ? new Color(.39f,.87f,1f) : new Color(.77f,.46f,1f));
            material.SetFloat("_Gain",2.15f);
            cityWindows.Add(style,material);
            materials.Add(material);
            return material;
        }

        void ExitStreet(PlayerController player)
        {
            if (player) player.Teleport(streetTerminal.position + Vector3.right * 4f, 90);
            ActiveStreet = null;
            if (street)
            {
                street.gameObject.SetActive(false);
                Destroy(street.gameObject);
            }
            street = null;
        }

        // Leaving from anywhere: hold Interact. The player comes out at the same place in the real city, on the nearest footway.
        void HoldToLeave(PlayerController player)
        {
            if (!string.IsNullOrEmpty(GameState.Prompt) && GameState.Prompt != streetPrompt) { leaveHold = 0; return; }
            if (GameInput.Interact.IsPressed())
            {
                leaveHold += Time.unscaledDeltaTime;
                GameState.Prompt = streetPrompt = $"Leaving Mirror City… {Mathf.Clamp01(leaveHold / LeaveSeconds) * 100:0}%";
                if (leaveHold >= LeaveSeconds) { leaveHold = 0; ExitToMiami(player); }
            }
            else
            {
                leaveHold = 0;
                GameState.Prompt = streetPrompt = "Hold E / Y · Return to Miami";
            }
        }

        internal void TestEnter(PlayerController player) { if (!crossing) StartCoroutine(EnterStreet(player)); }
        internal void TestLeave(PlayerController player) => ExitToMiami(player);

        void ExitToMiami(PlayerController player)
        {
            if (!player) return;
            var here = player.transform.position;
            var source = SourcePosition(here);
            var facing = ReflectDirection(player.transform.forward); facing.y = 0;
            float yaw = facing.sqrMagnitude > .01f ? Quaternion.LookRotation(facing).eulerAngles.y : 0;
            // land on the nearest footway so nobody comes out inside a building or in the bay
            var world = WorldData.Load(); var at = new Vector3(source.x, 0, source.z); float best = float.MaxValue;
            if (world.paths != null)
                foreach (var path in world.paths)
                    for (int i = 0; i + 1 < path.pts.Length; i += 2)
                    {
                        float dx = path.pts[i] - source.x, dz = path.pts[i + 1] - source.z, d = dx * dx + dz * dz;
                        if (d < best) { best = d; at = new Vector3(path.pts[i], 0, path.pts[i + 1]); }
                    }
            ExitStreet(null);
            model.gameObject.SetActive(false);
            galleryLights.gameObject.SetActive(false);
            player.Teleport(at + Vector3.up, yaw);
            GameState.Prompt = ""; streetPrompt = null;
            GameState.ShowBanner("Back in Miami · " + world.ZoneName(at.x, at.z), 3.5f);
        }

        internal static Vector3 SavePosition(Vector3 normal) => ActiveStreet && normal.x > 23000
            ? ActiveStreet.streetTerminal.position + Vector3.right * 4f : normal;

        internal static bool Recover(PlayerController player)
        {
            if (!ActiveStreet || player.transform.position.x <= 23000) return false;
            if (!ActiveStreet.crossing) ActiveStreet.StartCoroutine(ActiveStreet.RecoverStreet(player));
            return true;
        }

        IEnumerator RecoverStreet(PlayerController player)
        {
            crossing = true;
            player.Frozen = true;
            street.Focus(streetArrival);
            float until = Time.unscaledTime + 10f;
            while (player && street && !street.HasCell(streetArrival) && Time.unscaledTime < until) yield return null;
            if (player)
            {
                if (street && street.HasCell(streetArrival)) player.Teleport(streetArrival, 180);
                else ExitStreet(player);
                player.Frozen = false;
            }
            crossing = false;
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
            if (ActiveStreet == this) ActiveStreet = null;
            lifetime.Cancel();
            lifetime.Dispose();
            foreach (var mesh in meshes) Destroy(mesh);
            foreach (var material in materials) Destroy(material);
        }
    }
}
