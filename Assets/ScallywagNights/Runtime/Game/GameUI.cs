// HUD and menus: health, cash, weapon and ammo, wanted stars, district, a north-up minimap whose arrow turns
// with the character, the phone (Uzer, fast travel for testing, character select), the full map (M) and
// the pause menu (resume, save, load, settings, quit).
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using ScallywagNights.Characters;
using ScallywagNights.Player;
using ScallywagNights.World;

namespace ScallywagNights.Game
{
    public partial class GameUI : MonoBehaviour
    {
        enum Panel { None, Phone, Pause, Map, Creator }
        enum PausePage { Main, Settings, Saves }
        readonly NeonMenu pauseMenu = new();
        PausePage pausePage;
        CharacterCreator creator;
        Panel panel; int phoneTab; Vector2 scroll; bool help = true, helpTouched;
        GUIStyle big, small, mid, box, streetMini, streetMap; string street; float nextStreet; Texture2D map, white, southChart, mirrorChart; WorldData world; string district = ""; float nextZone;
        float mapZoom = 1f, targetMapZoom = 1f;
        Vector2 mapPan, targetMapPan;
        int mapMode;
        string mapSearch = "";
        bool atlasSearchFocused;
        GUIStyle atlasButton, atlasField;
        MapDestination? selectedDestination;
        Vector3? waypoint;
        FootwayNavigation footways;
        readonly List<Vector3> walkingRoute = new();
        float nextRouteCheck, routeDistance;
        int lastRouteStart = -2, lastRouteGoal = -2;
        readonly List<MapDestination> destinations = new();
        static readonly Color WaypointColor = new(.72f, .52f, 1f);
        static readonly string[] MapModes = { "Satellite", "Navigation", "Territories", "Vertical city" };
        [System.Serializable] sealed class CountyAddressIndex { public CountyAddress[] addresses; }
        [System.Serializable] sealed class CountyAddress
        {
            public string address, municipality, zip;
            public float x, z;
        }
        readonly struct MapDestination
        {
            internal readonly string Name, Detail;
            internal readonly Vector3 Position;
            internal readonly float[] Footprint;
            internal MapDestination(string name, string detail, Vector3 position, float[] footprint = null)
            { Name = name; Detail = detail; Position = position; Footprint = footprint; }
        }
        float mx0, mz0, mScale;   // map: pixels per metre
        const int MiniPx = 220; const float MiniScale = 0.62f;   // minimap pixels per metre
        Texture2D mini; Color32[] miniPx; float nextMini;
        readonly HashSet<RoadData> localRoads = new();
        static readonly Color32 AtlasWater = new(4, 18, 37, 255);
        // Territory colours from the directive: Scallywags olive/yellow, Dogs purple, OT Boys green, Dragons red, Ocho Kings orange, Police blue.
        static readonly Color[] ZoneTint = { new Color(0.07f, 0.08f, 0.1f), new Color(0.3f, 0.29f, 0.07f), new Color(0.22f, 0.09f, 0.36f), new Color(0.07f, 0.3f, 0.1f), new Color(0.36f, 0.06f, 0.06f), new Color(0.38f, 0.2f, 0.03f), new Color(0.05f, 0.13f, 0.38f) };

        void Start()
        {
            world = WorldData.Load(); white = Texture2D.whiteTexture;
            foreach (var business in VerifiedBusinesses.Entries)
                destinations.Add(new MapDestination(business.name, business.address, new Vector3(business.x, 0, business.z), business.footprint));
            destinations.Add(new MapDestination(BullyMonument.PlaceName, "Brickell · 2099 landmark", BullyMonument.Position));
            bool elBosque = ElBosqueExterior.TryMapProperty(out var propertyName, out var addressLabel, out var approach, out var footprint);
            if (elBosque) destinations.Add(new MapDestination(propertyName, addressLabel, approach, footprint));
            var countyFile = Path.Combine(WorldData.CityFolder, "map-addresses.json");
            if (File.Exists(countyFile))
            {
                var county = JsonUtility.FromJson<CountyAddressIndex>(File.ReadAllText(countyFile));
                if (county?.addresses != null)
                    foreach (var address in county.addresses)
                    {
                        if (elBosque && address.address == "777 SW 9TH AVE") continue;
                        destinations.Add(new MapDestination(address.address,
                            address.municipality + " " + address.zip, new Vector3(address.x, 0, address.z)));
                    }
            }
            foreach (var feature in LandmarkReferences.Features)
                destinations.Add(new MapDestination(feature.name, "Landmark", new Vector3(feature.x, 0, feature.z),
                    feature.outlines is { Length: > 0 } ? feature.outlines[0].points : null));
            if (Megacity.Data?.All.Find(t => t.id == SkyportTower.Site) is { } tower)
                destinations.Add(new MapDestination("Skyport Tower", "Skyport deck", tower.At(SkyportTower.Deck)));
            if (PlayerPrefs.HasKey("WorldMap.Waypoint.X"))
                waypoint = new Vector3(PlayerPrefs.GetFloat("WorldMap.Waypoint.X"),
                    PlayerPrefs.GetFloat("WorldMap.Waypoint.Y"), PlayerPrefs.GetFloat("WorldMap.Waypoint.Z"));
            BuildWorldChart();
        }

        void BuildWorldChart()
        {
            if (map) Destroy(map);
            int S = MiamiRegions.Data == null ? 1024 : 2048; var b = world.ChartBounds; float w = b[2] - b[0], h = b[3] - b[1]; mScale = S / Mathf.Max(w, h); mx0 = b[0]; mz0 = b[1];
            var px = new Color32[S * S];
            for (int y = 0; y < S; y += 2) for (int x = 0; x < S; x += 2) { int zone = mapMode == 2 ? world.Zone(mx0 + x / mScale, mz0 + y / mScale) : 0;
                Color32 c = zone > 0 ? ZoneTint[zone] : AtlasWater; px[y * S + x] = px[y * S + x + 1] = px[(y + 1) * S + x] = px[(y + 1) * S + x + 1] = c; }
            DrawRegionalLand(px, S, mx0, mz0, mScale, mapMode == 2, mapMode == 0, AtlasWater);
            DrawBeachLand(px,S,mx0,mz0,mScale);
            DrawLandmarkReferences(px, S, mx0, mz0, mScale);

            foreach (var r in world.ChartRoads)
            {
                if (mapMode == 3 && !r.bridge && r.deck <= 2f && r.layer <= 0) continue;
                bool main = r.highway == "primary" || r.highway == "secondary" || r.highway == "trunk" || r.highway == "motorway" || r.highway == "tertiary";
                Color32 c = main ? new Color32(132, 126, 110, 255) : new Color32(32, 51, 48, 255);
                for (int i = 2; i < r.pts.Length; i += 2) Line(px, S, (r.pts[i - 2] - mx0) * mScale, (r.pts[i - 1] - mz0) * mScale, (r.pts[i] - mx0) * mScale, (r.pts[i + 1] - mz0) * mScale, c, main);
            }
            map = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; map.SetPixels32(px); map.Apply();
        }

        // Redraws the minimap around the player straight from the street data, so it is sharp at any zoom:
        // district colour, building blocks, then streets (wide for main roads).
        void DrawMini(Vector3 p)
        {
            if (mini == null) { mini = new Texture2D(MiniPx, MiniPx, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; miniPx = new Color32[MiniPx * MiniPx]; }
            float half = MiniPx / 2f / MiniScale; const int B = 22;
            for (int by = 0; by < MiniPx; by += B) for (int bx = 0; bx < MiniPx; bx += B)
            {
                Color32 c = ZoneTint[world.Zone(p.x + (bx + B / 2 - MiniPx / 2) / MiniScale, p.z + (by + B / 2 - MiniPx / 2) / MiniScale)];
                for (int y = by; y < by + B && y < MiniPx; y++) for (int x = bx; x < bx + B && x < MiniPx; x++) miniPx[y * MiniPx + x] = c;
            }
            DrawRegionalLand(miniPx, MiniPx, p.x - half, p.z - half, MiniScale, false);
            DrawBeachLand(miniPx,MiniPx,p.x-half,p.z-half,MiniScale);
            DrawLandmarkReferences(miniPx, MiniPx, p.x - half, p.z - half, MiniScale);

            var bc = new Color32(18, 20, 28, 255);
            foreach (var b in world.buildings)
            {
                if (Mathf.Abs(b.x - p.x) > half || Mathf.Abs(b.z - p.z) > half) continue;
                int cx = (int)((b.x - p.x) * MiniScale + MiniPx / 2), cy = (int)((b.z - p.z) * MiniScale + MiniPx / 2), r = b.h > 40 ? 5 : 3;
                for (int y = cy - r; y <= cy + r; y++) for (int x = cx - r; x <= cx + r; x++) if (x >= 0 && y >= 0 && x < MiniPx && y < MiniPx) miniPx[y * MiniPx + x] = bc;
            }
            world.RoadIndex.Collect(p, half + 4, localRoads);
            for (int pass = 0; pass < 2; pass++) foreach (var rd in localRoads)
            {
                bool main = rd.highway == "primary" || rd.highway == "secondary" || rd.highway == "trunk" || rd.highway == "motorway" || rd.highway == "tertiary";
                if (main != (pass == 1)) continue;
                Color32 c = main ? new Color32(235, 238, 245, 255) : new Color32(120, 126, 138, 255); int w = main ? 2 : 1;
                for (int i = 2; i < rd.pts.Length; i += 2)
                {
                    float x0 = (rd.pts[i - 2] - p.x) * MiniScale + MiniPx / 2, y0 = (rd.pts[i - 1] - p.z) * MiniScale + MiniPx / 2, x1 = (rd.pts[i] - p.x) * MiniScale + MiniPx / 2, y1 = (rd.pts[i + 1] - p.z) * MiniScale + MiniPx / 2;
                    int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))) + 1; if (n > 2000) continue;
                    for (int k = 0; k <= n; k++) { int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, k / (float)n)), y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, k / (float)n)); for (int oy = -w + 1; oy < w; oy++) for (int ox = -w + 1; ox < w; ox++) { int X = x + ox, Y = y + oy; if (X >= 0 && Y >= 0 && X < MiniPx && Y < MiniPx) miniPx[Y * MiniPx + X] = c; } }
                }
            }
            for (int i = 1; i < walkingRoute.Count; i++)
            {
                Vector3 a = walkingRoute[i - 1], b = walkingRoute[i];
                float halfPixel = MiniPx / 2f;
                Vector2 start = new((a.x - p.x) * MiniScale + halfPixel, (a.z - p.z) * MiniScale + halfPixel);
                Vector2 end = new((b.x - p.x) * MiniScale + halfPixel, (b.z - p.z) * MiniScale + halfPixel);
                if (ClipLine(new Rect(0, 0, MiniPx - 1, MiniPx - 1), ref start, ref end))
                    Line(miniPx, MiniPx, start.x, start.y, end.x, end.y, WaypointColor, true);
            }
            mini.SetPixels32(miniPx); mini.Apply(false);
        }

        static void DrawRegionalLand(Color32[] pixels, int size, float originX, float originZ, float scale, bool outlineCities, bool satellite = false, Color32? water = null)
        {
            var chart = MiamiRegions.Data;
            if (chart == null) return;
            var landColor = satellite ? new Color32(27, 54, 43, 255) : new Color32(27, 35, 42, 255);
            var unclaimed = water ?? (Color32)ZoneTint[0];
            var crossings = new List<float>();
            foreach (var polygon in chart.land)
                FillMapPolygon(pixels, size, originX, originZ, scale, polygon.points, polygon.holes,
                    polygon.bounds, crossings, landColor, unclaimed);

            if (!outlineCities || chart.municipalities == null) return;
            foreach (var city in chart.municipalities)
                if (city.parts != null)
                    foreach (var part in city.parts)
                        DrawMapOutline(pixels, size, originX, originZ, scale, part.points, new Color32(73, 127, 128, 255));
        }

        static void DrawLandmarkReferences(Color32[] pixels, int size, float originX, float originZ, float scale)
        {
            var color = new Color32(112, 176, 131, 255);
            foreach (var feature in LandmarkReferences.Features)
                if (feature.outlines != null)
                    foreach (var outline in feature.outlines)
                        DrawMapOutline(pixels, size, originX, originZ, scale, outline.points, color);
        }

        static void DrawBeachLand(Color32[] pixels, int size, float originX, float originZ, float scale)
        {
            var chart = SurfaceBeach.Data;
            var ring = chart?.shoreline;
            if (ring == null || ring.Length < 6) return;
            FillMapPolygon(pixels, size, originX, originZ, scale, ring, null, chart.bounds,
                new List<float>(), new Color32(62, 72, 69, 255));
            DrawMapOutline(pixels, size, originX, originZ, scale, ring, new Color32(75, 181, 189, 255));
        }

        static void FillMapPolygon(Color32[] pixels, int size, float originX, float originZ, float scale,
            float[] outline, MiamiRegions.Polygon[] holes, float[] bounds, List<float> crossings, Color32 color,
            Color32? replaceOnly = null)
        {
            if (outline == null || outline.Length < 6 || bounds == null ||
                bounds[2] < originX || bounds[0] > originX + size / scale) return;
            int bottom = Mathf.Max(0, Mathf.FloorToInt((bounds[1] - originZ) * scale));
            int top = Mathf.Min(size - 1, Mathf.CeilToInt((bounds[3] - originZ) * scale));
            for (int y = bottom; y <= top; y++)
            {
                float z = originZ + (y + .5f) / scale;
                crossings.Clear();
                AddCrossings(outline, z, crossings);
                if (holes != null)
                    foreach (var hole in holes)
                        if (hole.bounds != null && z >= hole.bounds[1] && z <= hole.bounds[3])
                            AddCrossings(hole.points, z, crossings);
                crossings.Sort();
                for (int i = 0; i + 1 < crossings.Count; i += 2)
                {
                    int left = Mathf.Max(0, Mathf.CeilToInt((crossings[i] - originX) * scale - .5f));
                    int right = Mathf.Min(size - 1, Mathf.FloorToInt((crossings[i + 1] - originX) * scale - .5f));
                    for (int x = left; x <= right; x++)
                    {
                        int index = y * size + x;
                        if (!replaceOnly.HasValue || pixels[index].Equals(replaceOnly.Value)) pixels[index] = color;
                    }
                }
            }
        }

        static void AddCrossings(float[] ring, float z, List<float> crossings)
        {
            int count = ring.Length / 2;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                float ax = ring[i * 2], az = ring[i * 2 + 1], bx = ring[j * 2], bz = ring[j * 2 + 1];
                if ((az > z) != (bz > z)) crossings.Add(ax + (bx - ax) * (z - az) / (bz - az));
            }
        }

        static void DrawMapOutline(Color32[] pixels, int size, float originX, float originZ, float scale,
            float[] ring, Color32 color)
        {
            if (ring == null) return;
            for (int i = 0, j = ring.Length - 2; i + 1 < ring.Length; j = i, i += 2)
            {
                float x0 = (ring[j] - originX) * scale, z0 = (ring[j + 1] - originZ) * scale;
                float x1 = (ring[i] - originX) * scale, z1 = (ring[i + 1] - originZ) * scale;
                if (Mathf.Max(x0, x1) < 0 || Mathf.Max(z0, z1) < 0 ||
                    Mathf.Min(x0, x1) >= size || Mathf.Min(z0, z1) >= size) continue;
                Line(pixels, size, x0, z0, x1, z1, color, false);
            }
        }

        static void Line(Color32[] px, int S, float x0, float y0, float x1, float y1, Color32 c, bool thick)
        {
            int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))) + 1;
            for (int i = 0; i <= n; i++) { int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, i / (float)n)), y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, i / (float)n)); if (x < 1 || y < 1 || x >= S - 1 || y >= S - 1) continue; px[y * S + x] = c; if (thick) { px[y * S + x + 1] = c; px[(y + 1) * S + x] = c; } }
        }

        void Update()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return; var pc = gb.Player;
            if (Story.MainMenu.Open || Story.Cinematics.Playing || Story.Dialogue.Active) { if (panel != Panel.None) panel = Panel.None; Time.timeScale = 1; return; }
            bool riding = Uzer.Instance && (Uzer.Instance.phase == Uzer.Phase.Riding || Uzer.Instance.phase == Uzer.Phase.Walk || Uzer.Instance.phase == Uzer.Phase.Open || Uzer.Instance.phase == Uzer.Phase.Exit);
            if (panel == Panel.Creator)
            {
                if (GameInput.Pause.WasPressedThisFrame()) { creator.Close(); Open(Panel.Pause); }
                return;
            }
            if (GameInput.Pause.WasPressedThisFrame()) Open(panel == Panel.None ? Panel.Pause : Panel.None);
            if (GameInput.Phone.WasPressedThisFrame() && panel != Panel.Pause) Open(panel == Panel.Phone ? Panel.None : Panel.Phone);
            if (GameInput.Map.WasPressedThisFrame() && panel != Panel.Pause && (panel != Panel.Map || !atlasSearchFocused)) Open(panel == Panel.Map ? Panel.None : Panel.Map);
            if(panel==Panel.Map&&Mouse.current!=null)
            {
                var mouse = Mouse.current;
                float uiScale = Mathf.Max(.1f, Screen.height / 900f);
                var pointer = mouse.position.ReadValue() / uiScale;
                if (pointer.y > 46 && pointer.y < 828)
                {
                    float wheel = mouse.scroll.ReadValue().y;
                    if (Mathf.Abs(wheel) > .01f)
                    {
                        float next = Mathf.Clamp(targetMapZoom * Mathf.Exp(wheel * .00125f), 1f, 64f);
                        var anchor = new Vector2(pointer.x - Screen.width / uiScale / 2, 450 - pointer.y);
                        targetMapPan = anchor + (targetMapPan - anchor) * (next / targetMapZoom);
                        targetMapZoom = next;
                    }
                    if (mouse.middleButton.isPressed || (mouse.leftButton.isPressed && (!SearchPanelOpen || pointer.x > 370)))
                    {
                        Vector2 delta = mouse.delta.ReadValue() / uiScale;
                        targetMapPan += new Vector2(delta.x, -delta.y);
                    }
                }
                float blend = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
                mapZoom = Mathf.Lerp(mapZoom, targetMapZoom, blend);
                mapPan = Vector2.Lerp(mapPan, targetMapPan, blend);
            }
            if (waypoint.HasValue && Time.unscaledTime >= nextRouteCheck)
            {
                nextRouteCheck = Time.unscaledTime + .7f;
                RefreshRoute(pc.transform.position, pc.Flying || PlayerVehicle.Driving || Traffic.HoverTour.Riding);
            }
            var kb0 = Keyboard.current; if (kb0 != null && kb0.oKey.wasPressedThisFrame && panel == Panel.None && !riding && !Traffic.HoverTour.Riding) Diagnostics.Skydeck();
            if (kb0 != null && kb0.f1Key.wasPressedThisFrame) { help = !help; helpTouched = true; }
            if (!helpTouched && help && Time.timeSinceLevelLoad > 45f) help = false;   // the controls card gets out of the way once you are playing (F1 brings it back)
            bool open = panel != Panel.None;
            var me = pc.GetComponent<Actor>(); if (!riding && !(me && me.dead)) pc.InputLocked = open; pc.LookLocked = open;
            Time.timeScale = panel == Panel.Pause ? 0 : 1;
            if (open) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            else if (Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }

        void Open(Panel p) { if (p == Panel.Pause) pausePage = PausePage.Main; panel = p; Sfx.Ui(p == Panel.None ? 500 : 800); }

        void Bar(Rect r, float k, Color c) { GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(r, white); GUI.color = c; GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(k), r.height - 4), white); GUI.color = Color.white; }

        void OnGUI()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return; var pc = gb.Player;
            if (Story.MainMenu.Open || Story.Cinematics.Playing || Story.Dialogue.Active) return;   // dialogue draws its own box; keep the frame clean
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold }; big.normal.textColor = new Color(1f, 0.85f, 0.2f);
                mid = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold }; mid.normal.textColor = Color.white;
                small = new GUIStyle(GUI.skin.label) { fontSize = 13 }; small.normal.textColor = new Color(0.85f, 0.95f, 1f);
                box = new GUIStyle(GUI.skin.box); box.normal.background = white;
                streetMini = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow }; streetMini.normal.textColor = new Color(1f, 1f, 0.92f);
                streetMap = new GUIStyle(streetMini) { fontSize = 11 }; streetMap.normal.textColor = new Color(0.95f, 0.97f, 1f);
            }
            float k = Screen.height / 900f; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k, H = 900;
            if (panel == Panel.Pause) { Pause(); return; }
            if (panel == Panel.Creator) { creator.Draw(() => { creator.Close(); Open(Panel.Pause); }); return; }
            var p = pc.transform.position; var actor = pc.GetComponent<Actor>(); var wp = pc.GetComponent<PlayerWeapons>();
            if (Time.unscaledTime > nextZone) { nextZone = Time.unscaledTime + 0.5f; district = world.ZoneName(p.x, p.z); }

            var ocean = Underwater.SeaDwellerCityManager.CurrentSite;
            var mirror = MirrorCity.ActiveStreet;
            // ---- minimap (north up; the arrow turns with the character) ----
            GUI.Label(new Rect(20, 3, 325, 18), WorldTimeManager.ClockLabel, small);
            if (walkingRoute.Count > 1 && !mirror && ocean == null)
                GUI.Label(new Rect(246, 26, 220, 22),
                    $"Walk · {routeDistance / 1609.344f:0.00} mi · {Mathf.CeilToInt(routeDistance / 84f)} min", small);
            var mr = new Rect(20, 24, 220, 220); GUI.color = new Color(0, 0, 0, 0.8f); GUI.DrawTexture(new Rect(mr.x - 4, mr.y - 4, mr.width + 8, mr.height + 8), white); GUI.color = Color.white;
            if (mirror) DistrictChart(mr, p, null, mirror, false);
            else if (ocean?.IsSouthBeach == true) DistrictChart(mr, p, ocean, null, false);
            else if (ocean != null) UnderwaterChart(mr, p, ocean, false);
            else if (Time.unscaledTime > nextMini) { nextMini = Time.unscaledTime + 0.15f; DrawMini(p); }
            if (ocean == null && !mirror && mini)
            {
                GUI.DrawTexture(mr, mini);
                { var pp = p; var c0 = mr.center; GUI.BeginGroup(mr); StreetNames.DrawLabels(new Rect(8, 8, mr.width - 16, mr.height - 16), q => new Vector2(mr.width / 2 + (q.x - pp.x) * MiniScale, mr.height / 2 - (q.y - pp.z) * MiniScale), 5, false, streetMini); GUI.EndGroup(); }
                var centre = mr.center; float ya = pc.transform.eulerAngles.y * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Sin(ya), -Mathf.Cos(ya)); var side = new Vector2(-dir.y, dir.x);
                if (waypoint.HasValue)
                {
                    Vector3 delta = waypoint.Value - p;
                    var marker = centre + new Vector2(delta.x, -delta.z) * MiniScale;
                    marker.x = Mathf.Clamp(marker.x, mr.x + 8, mr.xMax - 8);
                    marker.y = Mathf.Clamp(marker.y, mr.y + 8, mr.yMax - 8);
                    MapPip(marker, WaypointColor, 9);
                }
                var mm = Story.Missions.Instance ? Story.Missions.Instance.Marker : null;
                if (mm.HasValue) { var dd = (mm.Value - p) * MiniScale; var c = new Vector2(Mathf.Clamp(centre.x + dd.x, mr.x + 8, mr.xMax - 8), Mathf.Clamp(centre.y - dd.z, mr.y + 8, mr.yMax - 8)); GUI.color = Color.black; GUI.DrawTexture(new Rect(c.x - 8, c.y - 8, 16, 16), white); GUI.color = new Color(1f, 0.8f, 0.1f); GUI.DrawTexture(new Rect(c.x - 6, c.y - 6, 12, 12), white); }
                // jobs on offer: story starts (gold) clamp to the edge so you can always head for one; side jobs (cyan) show when in range
                if (Story.Missions.Instance) foreach (var j in Story.Missions.Instance.Jobs)
                {
                    var dd = (j.at - p) * MiniScale; var raw = new Vector2(centre.x + dd.x, centre.y - dd.z);
                    if ((!j.story || j.lead != null) && !mr.Contains(raw)) continue;   // only your own story clamps to the edge
                    var c = new Vector2(Mathf.Clamp(raw.x, mr.x + 8, mr.xMax - 8), Mathf.Clamp(raw.y, mr.y + 8, mr.yMax - 8));
                    GUI.color = Color.black; GUI.DrawTexture(new Rect(c.x - 7, c.y - 7, 14, 14), white); GUI.color = !j.story ? new Color(0.3f, 0.95f, 1f) : j.lead == null ? new Color(1f, 0.75f, 0.1f) : new Color(1f, 0.5f, 0.85f); GUI.DrawTexture(new Rect(c.x - 5, c.y - 5, 10, 10), white);
                    GUI.color = Color.black; GUI.DrawTexture(new Rect(c.x - 1, c.y - 3, 2, 4), white); GUI.DrawTexture(new Rect(c.x - 1, c.y + 2, 2, 2), white);
                }
                var cabPos = Uzer.Instance ? Uzer.Instance.CabPosition : null;
                if (cabPos.HasValue) { var dd = (cabPos.Value - p) * MiniScale; var c = new Vector2(Mathf.Clamp(centre.x + dd.x, mr.x + 7, mr.xMax - 7), Mathf.Clamp(centre.y - dd.z, mr.y + 7, mr.yMax - 7)); GUI.color = Color.black; GUI.DrawTexture(new Rect(c.x - 7, c.y - 6, 14, 12), white); GUI.color = new Color(1f, 0.83f, 0f); GUI.DrawTexture(new Rect(c.x - 5, c.y - 4, 10, 8), white); }
                var airlock = Underwater.SeaDwellerCityManager.SurfaceAirlock;
                if (airlock.HasValue)
                {
                    var access = centre + new Vector2(airlock.Value.x - p.x, p.z - airlock.Value.y) * MiniScale;
                    if (mr.Contains(access)) MapPip(access, new Color(.18f, .94f, .78f), 8);
                }
                // Player arrow: a triangle built from rows, pointing where the character faces.
                for (int pass = 0; pass < 2; pass++)
                {
                    GUI.color = pass == 0 ? Color.black : new Color(0f, 0.95f, 1f); float grow = pass == 0 ? 1.5f : 0;
                    for (int i = 0; i <= 12; i++) { float tt = i / 12f, half = (tt * 6.5f + grow); var mid = centre + dir * (9 - tt * 16); for (float o = -half; o <= half; o += 1.5f) { var q = mid + side * o; GUI.DrawTexture(new Rect(q.x - 1.2f, q.y - 1.2f, 2.4f, 2.4f), white); } }
                }
                GUI.color = Color.white; GUI.Label(new Rect(mr.xMax - 18, mr.y + 2, 20, 20), "N", mid);
            }
            GUI.Label(new Rect(20, 246, 400, 30), mirror ? "Mirror City" : ocean?.Name ?? SecureSites.SecureSiteManager.Location ?? district, big);
            if (ocean != null) GUI.Label(new Rect(20, 272, 400, 22), $"{-p.y:F0} m deep · {ocean.Region}", small);
            else if (!mirror && Time.unscaledTime > nextStreet) { nextStreet = Time.unscaledTime + 0.5f; street = StreetNames.Nearest(p); }
            if (ocean == null && !mirror && !string.IsNullOrEmpty(street)) GUI.Label(new Rect(20, 272, 400, 22), street, small);

            // ---- vitals ----
            if (actor) Bar(new Rect(20, H - 46, 240, 18), actor.health / actor.maxHealth, new Color(0.2f, 0.9f, 0.4f));
            GUI.Label(new Rect(270, H - 52, 200, 30), "$" + GameState.Cash, big);
            if (wp)
            {
                var d = wp.Def; string ammo = wp.Current == 0 ? "" : wp.Reloading ? "RELOADING" : $"{wp.ammo[wp.Current]} / {wp.reserve[wp.Current]}";
                GUI.Label(new Rect(W - 330, H - 78, 310, 30), d.name, new GUIStyle(big) { alignment = TextAnchor.MiddleRight });
                GUI.Label(new Rect(W - 330, H - 48, 310, 26), ammo, new GUIStyle(mid) { alignment = TextAnchor.MiddleRight });
                if (wp.Current > 0 && panel == Panel.None && !pc.InputLocked && !pc.Frozen &&
                    Cursor.lockState == CursorLockMode.Locked && !PlayerVehicle.Driving && actor && !actor.dead)
                {
                    float size = pc.Aiming ? 4f : 3f;
                    GUI.color = Color.black;
                    GUI.DrawTexture(new Rect((W - size) / 2 - 1, (H - size) / 2 - 1, size + 2, size + 2), white);
                    GUI.color = wp.RecentHit ? new Color(1f, .68f, .28f) : Color.white;
                    GUI.DrawTexture(new Rect((W - size) / 2, (H - size) / 2, size, size), white);
                    if (wp.RecentHit)
                    {
                        GUI.DrawTexture(new Rect(W / 2 - 12, H / 2 - 1, 5, 2), white);
                        GUI.DrawTexture(new Rect(W / 2 + 7, H / 2 - 1, 5, 2), white);
                    }
                    GUI.color = Color.white;
                }
            }
            if (Police.Wanted > 0)
            {
                // stars flash while the police have lost sight of you and are searching your last known position
                bool search = Police.Searching; GUI.color = search ? new Color(1, 1, 1, 0.45f + 0.45f * Mathf.PingPong(Time.unscaledTime * 2, 1)) : Color.white;
                GUI.Label(new Rect(W - 330, 20, 310, 34), new string('★', Police.Wanted) + new string('☆', 5 - Police.Wanted), new GUIStyle(big) { alignment = TextAnchor.MiddleRight, fontSize = 30 }); GUI.color = Color.white;
                if (search) GUI.Label(new Rect(W - 330, 54, 310, 22), "SEARCHING · stay out of sight", new GUIStyle(small) { alignment = TextAnchor.MiddleRight });
            }
            string mode = PlayerVehicle.Driving
                ? PlayerVehicle.Instance.Airborne
                    ? "FLIGHT · Space / A up · Ctrl / B down · X / D-pad Down land"
                    : "GROUND HOVER · S / stick back reverse · X / D-pad Down fly"
                : pc.Flying ? "FLYING · Space up · Ctrl down · X land" : pc.Crouching ? "CROUCHED" : "";
            string uz = Uzer.Instance ? Uzer.Instance.Status : "";
            GUI.Label(new Rect(20, H - 74, 900, 22), (uz != "" ? uz : mode), small);
            if (GameState.Prompt != "")
            {
                var ps = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter, wordWrap = true, clipping = TextClipping.Overflow };
                float pw = Mathf.Min(W - 60, Mathf.Max(440, ps.CalcSize(new GUIContent(GameState.Prompt)).x + 40)); float ph = Mathf.Max(34, ps.CalcHeight(new GUIContent(GameState.Prompt), pw - 24) + 8);
                var pr = new Rect(W / 2 - pw / 2, H - 116 - ph, pw, ph);
                GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(pr, white); GUI.color = Color.white; GUI.Label(new Rect(pr.x + 12, pr.y, pr.width - 24, pr.height), GameState.Prompt, ps);
            }
            if (help && panel == Panel.None)
            {
                GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(W - 300, 70, 284, 250), white); GUI.color = Color.white;
                GUI.Label(new Rect(W - 290, 74, 270, 228), "CONTROLS  (F1 hides)\nWASD move · Shift sprint · Space jump\nX fly (Space up, Ctrl down)\nB phone: Uzer taxi, travel, play as\nQ draw / holster · 2, 4-9 guns\nLeft click fire · Right click aim · R reload\nJ punch · K kick · C crouch · N dance · V class ability\n1 first person · 3 third person\nE talk / use · G elevator · T leave ride\nTab journal · O Skydeck · M map · P / Esc pause", small);
            }
            string banner = GameState.CurrentBanner;
            if (banner != "")
            {   // sized to the text: wraps onto more lines and grows instead of cutting words off
                var st = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter, fontSize = 30, wordWrap = true, clipping = TextClipping.Overflow };
                float bw = Mathf.Min(W - 60, Mathf.Max(660, st.CalcSize(new GUIContent(banner)).x + 60)); float bh = Mathf.Max(50, st.CalcHeight(new GUIContent(banner), bw - 40) + 16);
                var br = new Rect(W / 2 - bw / 2, 90, bw, bh);
                GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(br, white); GUI.color = Color.white; GUI.Label(new Rect(br.x + 20, br.y, br.width - 40, br.height), banner, st);
            }
            if (gb.City && !gb.City.InitialAreaReady) GUI.Label(new Rect(W / 2 - 90, H / 2 + 40, 300, 30), "Loading Miami…", big);

            if (panel == Panel.Phone) Phone(W, H, gb);
            else if (panel == Panel.Map) FullMap(W, H, p);
        }

        void Frame(Rect r, string title) { GUI.color = new Color(0.03f, 0.04f, 0.07f, 0.94f); GUI.DrawTexture(r, white); GUI.color = Color.white; GUI.Label(new Rect(r.x + 16, r.y + 10, r.width, 30), title, big); }

        void Phone(float W, float H, GameBootstrap gb)
        {
            var r = new Rect(W - 380, 110, 350, 640); Frame(r, "PHONE");
            string[] tabs = { "Uzer", "Travel", "Play as" };
            for (int i = 0; i < 3; i++) { GUI.color = phoneTab == i ? new Color(1f, 0.85f, 0.2f) : Color.white; if (GUI.Button(new Rect(r.x + 14 + i * 108, r.y + 50, 104, 30), tabs[i])) { phoneTab = i; Sfx.Ui(); } }
            GUI.color = Color.white; var area = new Rect(r.x + 14, r.y + 92, r.width - 28, r.height - 106);
            GUILayout.BeginArea(area); scroll = GUILayout.BeginScrollView(scroll);
            var uz = Uzer.Instance;
            if (phoneTab == 0 && uz)
            {
                GUILayout.Label(uz.Free ? "UZER · driverless rides · FREE for Proph (testing)" : "UZER · driverless rides · $4 + $3/km", small);
                if (uz.phase != Uzer.Phase.Idle) GUILayout.Label(uz.Status, mid);
                else for (int i = 0; i < uz.Places.Count; i++) if (GUILayout.Button($"{uz.Places[i].name}   ·   {(uz.Free ? "free" : "$" + uz.FareTo(i))}", GUILayout.Height(36))) { var err = uz.Call(i); if (err != null) GameState.ShowBanner(err); else panel = Panel.None; }
            }
            else if (phoneTab == 1)
            {
                GUILayout.Label("Fast travel (testing)", small);
                if (GUILayout.Button("Skydeck", GUILayout.Height(34))) { Diagnostics.Skydeck(); panel = Panel.None; }
                for (int z = 1; z <= 6; z++) if (GUILayout.Button(world.districts[z], GUILayout.Height(34))) { Diagnostics.District(z); panel = Panel.None; }
            }
            else if (phoneTab == 2)
            {
                var cat = CharacterCatalog.Instance;
                if (cat) foreach (var c in cat.characters) { if (!c.playable || c.prefab == null) continue; GUI.color = c.id == gb.CharacterId ? new Color(1f, 0.85f, 0.2f) : Factions.Colour(c.faction); if (GUILayout.Button($"{c.displayName}  ·  {Factions.Name(c.faction)}", GUILayout.Height(28))) { PlayerPrefs.SetString("playAs", c.id); PlayerPrefs.Save(); Time.timeScale = 1; UnityEngine.SceneManagement.SceneManager.LoadScene(0); } }
                GUI.color = Color.white;
            }
            GUILayout.EndScrollView(); GUILayout.EndArea();
        }

        void Pause()
        {
            pauseMenu.Draw();
            NeonMenu.Title(pausePage is PausePage.Settings ? "SETTINGS" : pausePage is PausePage.Saves ? "SAVE / LOAD" : "PAUSED");
            if (pausePage == PausePage.Settings)
            {
                NeonMenu.Settings();
                if (NeonMenu.Link(new Rect(106,785,442,27),"BACK")) pausePage = PausePage.Main;
                return;
            }
            if (pausePage == PausePage.Saves)
            {
                GUILayout.BeginArea(new Rect(107,355,442,345));
                for (int slot=0;slot<=3;slot++)
                {
                    var saved = GameState.Read(slot);
                    GUILayout.Label(slot == 0 ? "Autosave" : $"Slot {slot}",mid);
                    GUILayout.BeginHorizontal();
                    if (slot != 0 && GUILayout.Button("Save",GUILayout.Height(32))) GameState.Save(slot);
                    GUI.enabled = saved != null;
                    if (GUILayout.Button("Load",GUILayout.Height(32))) GameState.Load(slot);
                    GUI.enabled = true;
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndArea();
                if (NeonMenu.Link(new Rect(106,785,442,27),"BACK")) pausePage = PausePage.Main;
                return;
            }
            if (pauseMenu.Button(0,"RESUME",primary:true)) Open(Panel.None);
            if (pauseMenu.Button(1,"SAVE / LOAD")) pausePage = PausePage.Saves;
            if (pauseMenu.Button(2,"SETTINGS")) pausePage = PausePage.Settings;
            if (pauseMenu.Button(3,"QUIT",danger:true)) { GameState.SaveSettings(); Application.Quit(); }
            if (NeonMenu.Link(new Rect(106,785,218,27),"CHARACTER CREATOR"))
            {
                creator ??= gameObject.AddComponent<CharacterCreator>();
                creator.Begin();
                Open(Panel.Creator);
            }
            if (NeonMenu.Link(new Rect(330,785,218,27),"MAIN MENU")) Story.MainMenu.BackToMenu();
            if (Story.Missions.Instance && Story.Missions.Instance.Current != null &&
                NeonMenu.Link(new Rect(106,820,218,25),"ABANDON MISSION"))
            {
                Story.Missions.Instance.Abandon();
                Open(Panel.None);
            }
        }

        void MapPip(Vector2 point, Color color, float size)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(point.x - size / 2, point.y - size / 2, size, size), white);
            GUI.color = Color.white;
        }

        void UnderwaterChart(Rect area, Vector3 player, Underwater.SeaSettlement ocean, bool full)
        {
            GUI.color = new Color(.021f, .12f, .16f, 1);
            GUI.DrawTexture(area, white);
            float scale = area.width / (ocean.Radius * 2.4f);
            Vector2 Project(Vector3 at) => area.center + new Vector2(at.x - ocean.Floor.x, ocean.Floor.z - at.z) * scale;
            for (int r = 1; r <= ocean.Rings; r++)
            {
                float radius = Mathf.Lerp(75, ocean.Radius * .85f, r / (float)ocean.Rings);
                for (int j = 0; j < ocean.Spokes; j++)
                {
                    float angle = (j + (r - 1) * .28f) * Mathf.PI * 2 / ocean.Spokes;
                    var tower = ocean.Floor + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * radius;
                    MapPip(Project(tower), new Color(.19f,.44f,.48f), full ? 7 : 3);
                }
            }
            MapPip(Project(ocean.Plaza), ocean.Glow, full ? 12 : 5);
            MapPip(Project(ocean.Landmark), Color.white, full ? 8 : 4);
            MapPip(Project(ocean.Berth(2)), new Color(.25f,1,.76f), full ? 9 : 5);
            MapPip(Project(player), new Color(1,.72f,.24f), full ? 10 : 6);
            if (!full) return;
            GUI.Label(new Rect(area.x+16,area.y+12,area.width-32,32), ocean.Name, big);
            GUI.Label(new Rect(area.x+16,area.y+48,area.width-32,22), ocean.Region + " · " + ocean.Depth + " m", small);
            GUI.Label(new Rect(area.x+16,area.yMax-45,area.width-32,24), "Gold · You    White · Landmark    Green · Transit berths", small);
        }

        void DistrictChart(Rect area, Vector3 player, Underwater.SeaSettlement ocean, MirrorCity mirror, bool full)
        {
            bool reflection = mirror;
            var info = reflection ? null : Underwater.SouthBeach.Data;
            var bounds = reflection ? world.bounds : info.bounds;
            var roads = reflection ? world.roads : info.roads;
            const int pixels = 1024;
            float span = Mathf.Max(bounds[2]-bounds[0],bounds[3]-bounds[1]);
            float px = pixels/span;
            float left = reflection ? -bounds[2] : bounds[0];
            float bottom = bounds[1];
            Vector2 Project(float x, float z) => new(((reflection ? -x : x)-left)*px,(z-bottom)*px);
            var chart = reflection ? mirrorChart : southChart;
            if (!chart)
            {
                var data = new Color32[pixels*pixels];
                System.Array.Fill(data, reflection ? new Color32(11,9,28,255) : new Color32(7,27,39,255));
                foreach (var road in roads)
                {
                    bool main = road.highway is "primary" or "secondary" or "trunk" or "tertiary" or "motorway";
                    var tint = main ? new Color32(104,224,233,255) : new Color32(75,112,139,255);
                    for (int i=2;i<road.pts.Length;i+=2)
                    {
                        var a=Project(road.pts[i-2],road.pts[i-1]);
                        var b=Project(road.pts[i],road.pts[i+1]);
                        Line(data,pixels,a.x,a.y,b.x,b.y,tint,main);
                    }
                }
                if (info != null)
                    for (int i=2;i<info.shoreline.Length;i+=2)
                    {
                        var a=Project(info.shoreline[i-2],info.shoreline[i-1]);
                        var b=Project(info.shoreline[i],info.shoreline[i+1]);
                        Line(data,pixels,a.x,a.y,b.x,b.y,new Color32(42,137,132,255),false);
                    }
                chart=new Texture2D(pixels,pixels,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp };
                chart.SetPixels32(data);
                chart.Apply(false,true);
                if (reflection) mirrorChart=chart; else southChart=chart;
            }
            Vector3 Source(Vector3 at) => reflection ? mirror.SourcePosition(at) : at-ocean.Floor;
            var current=Source(player);
            var pos=Project(current.x,current.z)/pixels;
            var radius=full ? .5f : Mathf.Min(.5f,240f/span);
            var centre=full ? Vector2.one*.5f : pos;
            var uv=new Rect(centre.x-radius,centre.y-radius,radius*2,radius*2);
            GUI.color=Color.white;
            GUI.DrawTextureWithTexCoords(area,chart,uv);
            Vector2 ScreenPoint(Vector2 source) => new(area.x+(source.x-uv.xMin)/uv.width*area.width,
                area.yMax-(source.y-uv.yMin)/uv.height*area.height);
            var dock=Source(reflection ? mirror.ReturnMarker : Underwater.SouthBeach.Dock(ocean));
            var stop=ScreenPoint(Project(dock.x,dock.z)/pixels);
            if (area.Contains(stop)) MapPip(stop,new Color(.28f,1,.66f),full ? 9:6);
            var me=ScreenPoint(pos);
            MapPip(me,new Color(1,.72f,.24f),full ? 10:6);
            if (!full) return;
            if (info != null && info.landmarks != null)
                foreach (var landmark in info.landmarks)
                {
                    var point=ScreenPoint(Project(landmark.x,landmark.z)/pixels);
                    if (!area.Contains(point)) continue;
                    MapPip(point,Color.white,5);
                    GUI.Label(new Rect(point.x+6,point.y-10,150,20),landmark.name,small);
                }
            GUI.Label(new Rect(area.x+16,area.y+12,area.width-32,35),reflection ? "Mirror City" : "South Beach · Submerged",big);
            GUI.Label(new Rect(area.x+16,area.yMax-31,area.width-32,22),
                reflection ? "Green · Mothership gate    Gold · You" : "Green · Submarine    Gold · You    © OpenStreetMap contributors",small);
        }

        void OnDestroy()
        {
            if (map) Destroy(map);
            if (mini) Destroy(mini);
            if (atlasDetail) Destroy(atlasDetail);
            if (aerialTexture) Destroy(aerialTexture);
            if (southChart) Destroy(southChart);
            if (mirrorChart) Destroy(mirrorChart);
        }

        void FullMap(float W, float H, Vector3 p)
        {
            var ocean = Underwater.SeaDwellerCityManager.CurrentSite;
            var mirror = MirrorCity.ActiveStreet;
            if (mirror || ocean?.IsSouthBeach == true)
            {
                float size = Mathf.Min(W, H) - 80f;
                DistrictChart(new Rect((W-size)/2f,40,size,size),p,ocean,mirror,true);
                return;
            }
            if (ocean != null)
            {
                float span = Mathf.Min(W,H)-80;
                UnderwaterChart(new Rect((W-span)/2,40,span,span),p,ocean,true);
                return;
            }
            if (!map) return;
            float fit = Mathf.Min((W - 24) / (world.ChartBounds[2] - mx0),
                (H - 104) / (world.ChartBounds[3] - mz0));
            float kx = fit * mapZoom;
            float textureSpan = map.width / mScale * kx;
            float mapWidth = (world.ChartBounds[2] - mx0) * kx;
            float mapHeight = (world.ChartBounds[3] - mz0) * kx;
            var r = new Rect((W - mapWidth) / 2 + mapPan.x,
                (H + mapHeight) / 2 - textureSpan + mapPan.y, textureSpan, textureSpan);
            GUI.color = AtlasWater;
            GUI.DrawTexture(new Rect(0, 0, W, H), white);
            GUI.color = Color.white;
            GUI.DrawTexture(r, map);
            Vector2 M(Vector3 q) => new(r.x + (q.x - mx0) * kx, r.yMax - (q.z - mz0) * kx);
            var viewport = new Rect(0, 70, W, H - 118);
            DrawAtlasDetail(viewport, M, kx, mx0 + (viewport.center.x - r.x) / kx,
                mz0 + (r.yMax - viewport.center.y) / kx);
            DrawAtlasImagery(viewport, M);
            if (mapZoom >= 3 && mapMode != 3)
                StreetNames.DrawLabels(viewport, q => M(new Vector3(q.x, 0, q.y)), 42, mapZoom < 8, streetMap);
            for (int i = 1; i < walkingRoute.Count; i++)
            {
                Vector2 first = M(walkingRoute[i - 1]), last = M(walkingRoute[i]);
                if (ClipLine(viewport, ref first, ref last)) DrawMapStroke(first, last, WaypointColor, 3);
            }
            var labels = new List<Rect>();
            if (MiamiRegions.Data?.municipalities is { } municipalities && mapZoom < 9)
                foreach (var city in municipalities)
                    if (city.label?.Length == 2)
                        AtlasLabel(M(new Vector3(city.label[0], 0, city.label[1])), city.DisplayName, viewport, labels);
            if (mapZoom >= 2 && mapZoom < 14)
                for (int i = 1; i <= 6 && i < world.districts.Length; i++)
                    AtlasLabel(M(world.ZoneCentre(i)), world.districts[i], viewport, labels);
            foreach (var destination in destinations)
            {
                bool address = destination.Name.Length > 0 && char.IsDigit(destination.Name[0]);
                if (mapMode == 3 ? destination.Position.y <= 2 : mapZoom < (address ? 18 : 5)) continue;
                var at = M(destination.Position);
                if (!viewport.Contains(at)) continue;
                if (MapButton(at, new Color(.61f, .84f, .82f))) selectedDestination = destination;
                AtlasLabel(at + new Vector2(8, 0), destination.Name, viewport, labels);
            }
            if (Story.Missions.Instance is { } missions)
            {
                if (mapZoom >= 3)
                    foreach (var job in missions.Jobs)
                    {
                        var at = M(job.at);
                        if (!viewport.Contains(at)) continue;
                        if (MapButton(at, job.story ? new Color(1f, .8f, .35f) : Color.cyan))
                            selectedDestination = new MapDestination(job.title, "Mission", job.at);
                    }
                if (missions.Marker is { } objective && viewport.Contains(M(objective))
                    && MapButton(M(objective), new Color(1f, .8f, .35f)))
                    selectedDestination = new MapDestination("Current objective", "Mission", objective);
            }
            var tour = Traffic.HoverTour.Instance;
            if (tour && tour.Stops != null && mapZoom >= 3)
                foreach (var stop in tour.Stops)
                    if (viewport.Contains(M(stop.curb)) && MapButton(M(stop.curb), new Color(.53f, .9f, .56f)))
                        selectedDestination = new MapDestination("Hover bus stop", "Free city tour", stop.curb);
            if (selectedDestination is { } detail)
            {
                if (mapZoom >= 8 && detail.Footprint is { Length: >= 6 } polygon)
                    for (int i = 0, previous = polygon.Length - 2; i + 1 < polygon.Length; previous = i, i += 2)
                    {
                        Vector2 from = M(new Vector3(polygon[previous], 0, polygon[previous + 1]));
                        Vector2 to = M(new Vector3(polygon[i], 0, polygon[i + 1]));
                        if (ClipLine(viewport, ref from, ref to)) DrawMapStroke(from, to, Color.cyan, 2);
                    }
                if (viewport.Contains(M(detail.Position))) MapPip(M(detail.Position), Color.white, 12);
            }
            if (waypoint.HasValue && viewport.Contains(M(waypoint.Value)))
                MapPip(M(waypoint.Value), WaypointColor, 12);
            MapPip(M(p), new Color(.4f, .95f, 1f), 9);
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 1 && viewport.Contains(e.mousePosition)
                && (!SearchPanelOpen || e.mousePosition.x > 370))
            {
                var point = e.mousePosition;
                SetWaypoint(new Vector3(mx0 + (point.x - r.x) / kx, 0, mz0 + (r.yMax - point.y) / kx));
                e.Use();
            }
            DrawAtlasControls(W, H, p, fit);
        }

        bool MapButton(Vector2 at, Color color)
        {
            MapPip(at, color, 8);
            return GUI.Button(new Rect(at.x - 8, at.y - 8, 16, 16), GUIContent.none, GUIStyle.none);
        }

        void DrawMapStroke(Vector2 first, Vector2 last, Color color, float thickness)
        {
            Vector2 direction = last - first;
            if (direction.sqrMagnitude < .01f) return;
            Matrix4x4 prior = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, first);
            GUI.color = color;
            GUI.DrawTexture(new Rect(first.x, first.y - thickness / 2, direction.magnitude + 1, thickness), white);
            GUI.color = Color.white;
            GUI.matrix = prior;
        }

        static bool ClipLine(Rect bounds, ref Vector2 first, ref Vector2 last)
        {
            Vector2 delta = last - first;
            float enter = 0, leave = 1;
            if (!ClipAxis(first.x, delta.x, bounds.xMin, bounds.xMax, ref enter, ref leave)
                || !ClipAxis(first.y, delta.y, bounds.yMin, bounds.yMax, ref enter, ref leave)) return false;
            last = first + delta * leave;
            first += delta * enter;
            return true;
        }

        static bool ClipAxis(float start, float delta, float low, float high, ref float enter, ref float leave)
        {
            if (Mathf.Abs(delta) < .001f) return start >= low && start <= high;
            float a = (low - start) / delta, b = (high - start) / delta;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            leave = Mathf.Min(leave, Mathf.Max(a, b));
            return enter <= leave;
        }

        void RefreshRoute(Vector3 player, bool riding)
        {
            if (riding || MirrorCity.ActiveStreet || Underwater.SeaDwellerCityManager.CurrentSite != null)
            {
                walkingRoute.Clear();
                lastRouteStart = -2;
                return;
            }
            footways ??= new FootwayNavigation(world.paths);
            int start = footways.Nearest(player);
            int goal = footways.Nearest(waypoint.Value);
            if (start == lastRouteStart && goal == lastRouteGoal) return;
            lastRouteStart = start;
            lastRouteGoal = goal;
            footways.TryRoute(start, goal, walkingRoute, out routeDistance);
            nextMini = 0;
        }

        bool SearchPanelOpen => mapSearch.Trim().Length > 0 || selectedDestination.HasValue;

        void AtlasLabel(Vector2 at, string title, Rect viewport, List<Rect> occupied)
        {
            var bounds = new Rect(at.x, at.y - 10, streetMap.CalcSize(new GUIContent(title)).x + 10, 20);
            if (!viewport.Contains(bounds.min) || !viewport.Contains(bounds.max) ||
                occupied.Exists(rect => rect.Overlaps(bounds))) return;
            occupied.Add(bounds);
            GUI.Label(bounds, title, streetMap);
        }

        void DrawAtlasControls(float width, float height, Vector3 player, float fit)
        {
            atlasButton ??= new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            atlasButton.hover.textColor = Color.cyan;
            atlasField ??= new GUIStyle(small) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(9, 9, 2, 2) };
            GUI.color = new Color(.013f, .032f, .05f, .97f);
            GUI.DrawTexture(new Rect(0, 0, width, 67), white);
            GUI.DrawTexture(new Rect(0, height - 44, width, 44), white);
            if (SearchPanelOpen) GUI.DrawTexture(new Rect(12, 65, 358, 249), white);
            GUI.color = Color.white;
            GUI.Label(new Rect(18, 7, 255, 24), "GREATER MIAMI", mid);
            GUI.Label(new Rect(385, 7, width - 485, 24), WorldTimeManager.ClockLabel, mid);
            var searchRect = new Rect(18, 32, 302, 23);
            GUI.color = new Color(.033f, .064f, .086f);
            GUI.DrawTexture(searchRect, white);
            GUI.color = Color.white;
            GUI.SetNextControlName("Atlas search");
            mapSearch = GUI.TextField(searchRect, mapSearch, 100, atlasField);
            atlasSearchFocused = GUI.GetNameOfFocusedControl() == "Atlas search";
            if (!atlasSearchFocused && mapSearch.Length == 0)
                GUI.Label(new Rect(26, 32, 290, 23), "Search addresses, businesses and landmarks", small);
            if (AtlasButton(new Rect(326, 32, 33, 23), "×"))
            {
                mapSearch = "";
                selectedDestination = null;
                GUI.FocusControl(null);
            }
            string[] modes = MapModes;
            float modeWidth = Mathf.Clamp((width - 390) / modes.Length, 45, 120);
            int mode = mapMode;
            for (int i = 0; i < modes.Length; i++)
                if (AtlasButton(new Rect(378 + i * (modeWidth + 5), 31, modeWidth, 25), modes[i], i == mapMode)) mode = i;
            if (mode != mapMode)
            {
                mapMode = mode;
                BuildWorldChart();
            }
            if (AtlasButton(new Rect(width - 86, 5, 70, 23), "Close")) Open(Panel.None);
            if (waypoint.HasValue)
            {
                float miles = Vector2.Distance(new Vector2(player.x, player.z),
                    new Vector2(waypoint.Value.x, waypoint.Value.z)) / 1609.344f;
                string guidance = walkingRoute.Count > 0
                    ? $"Walking · {routeDistance / 1609.344f:0.00} mi · {Mathf.CeilToInt(routeDistance / 84f)} min"
                    : $"Waypoint · {miles:0.00} mi straight-line · No connected footway";
                GUI.Label(new Rect(18, height - 34, width - 168, 25), guidance, small);
                if (AtlasButton(new Rect(width - 140, height - 35, 124, 25), "Clear waypoint")) SetWaypoint(null);
            }
            else GUI.Label(new Rect(18, height - 34, width - 40, 25),
                "Scroll to zoom   ·   Drag to pan   ·   Right-click to set waypoint   ·   © OpenStreetMap contributors", small);
            if (width > 710)
            {
                const float mile = 1609.344f;
                float length = fit * mapZoom * mile;
                float units = length > 140 ? (length > 600 ? .1f : .25f) : length < 35 ? 5f : 1f;
                length *= units;
                var scale = new Rect(width - 152 - length, height - 16, length, 2);
                GUI.color = new Color(.62f, .82f, .87f, .9f);
                GUI.DrawTexture(scale, white);
                GUI.color = Color.white;
                GUI.Label(new Rect(scale.x, scale.y - 19, 120, 18), units + " mi", small);
                GUI.Label(new Rect(width - 113, height - 36, 80, 24), "↑ N", small);
            }
            if (mapMode == 0 && aerialTexture && width > 950)
                GUI.Label(new Rect(width - 245, 42, 230, 22), "Historical aerial imagery · USGS / USDA NAIP", small);
            if (!SearchPanelOpen) return;
            var query = NormalizeMapSearch(mapSearch).Trim();
            int y = 75;
            if (selectedDestination is { } selected)
            {
                GUI.Label(new Rect(22, y, 332, 25), selected.Name + " · " + selected.Detail, small);
                if (AtlasButton(new Rect(22, y + 26, 140, 25), "Set waypoint", true)) SetWaypoint(selected.Position);
                y += 63;
            }
            if (query.Length == 0) return;
            var terms = query.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
            int count = 0;
            foreach (var destination in destinations)
            {
                var candidate = NormalizeMapSearch(destination.Name + " " + destination.Detail)
                    .Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
                if (!System.Array.TrueForAll(terms, term => System.Array.Exists(candidate,
                    token => token.StartsWith(term, System.StringComparison.Ordinal)))) continue;
                if (AtlasButton(new Rect(22, y, 332, 25), destination.Name + " · " + destination.Detail))
                {
                    selectedDestination = destination;
                    targetMapZoom = 22;
                    var centre = new Vector2((world.ChartBounds[2] + mx0) / 2, (world.ChartBounds[3] + mz0) / 2);
                    targetMapPan = new Vector2(centre.x - destination.Position.x, destination.Position.z - centre.y)
                        * (targetMapZoom * fit);
                }
                y += 28;
                if (++count == 6) break;
            }
            if (count == 0) GUI.Label(new Rect(22, y, 332, 25), "No verified location found", small);
        }

        bool AtlasButton(Rect rect, string title, bool selected = false)
        {
            GUI.color = selected ? new Color(.06f, .16f, .20f) : new Color(.025f, .052f, .068f);
            GUI.DrawTexture(rect, white);
            if (selected)
            {
                GUI.color = new Color(.29f, .73f, .8f);
                GUI.DrawTexture(new Rect(rect.x, rect.yMax - 2, rect.width, 2), white);
            }
            GUI.color = Color.white;
            return GUI.Button(rect, title, atlasButton);
        }

        static string NormalizeMapSearch(string value)
        {
            var normalized = value.ToLowerInvariant().Replace(".", "").Replace(",", " ").Replace("’", "").Replace("'", "");
            return (" " + normalized.Trim() + " ").Replace(" boulevard ", " blvd ")
                .Replace(" southwest ", " sw ").Replace(" avenue ", " ave ").Replace(" street ", " st ").Replace(" drive ", " dr ");
        }

        void SetWaypoint(Vector3? position)
        {
            waypoint = position;
            walkingRoute.Clear();
            nextRouteCheck = 0;
            nextMini = 0;
            lastRouteStart = -2;
            if (position is { } point)
            {
                PlayerPrefs.SetFloat("WorldMap.Waypoint.X", point.x);
                PlayerPrefs.SetFloat("WorldMap.Waypoint.Y", point.y);
                PlayerPrefs.SetFloat("WorldMap.Waypoint.Z", point.z);
            }
            else
            {
                PlayerPrefs.DeleteKey("WorldMap.Waypoint.X");
                PlayerPrefs.DeleteKey("WorldMap.Waypoint.Y");
                PlayerPrefs.DeleteKey("WorldMap.Waypoint.Z");
            }
            PlayerPrefs.Save();
        }
    }
}
