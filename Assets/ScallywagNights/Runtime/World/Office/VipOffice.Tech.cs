// The office's discreet technology: a security command centre behind a swinging bookcase (live city surveillance
// feeds from cameras over Brickell and Downtown, a territory map, operations and intelligence displays), a
// holographic New Miami floating over the conference table, the silver map of the city on the feature wall, and the
// desk's operations pane. Feed cameras render only while someone is in or at the door of the command centre, one
// camera per frame at low resolution.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Game;
using ScallywagNights.Player;

namespace ScallywagNights.World
{
    internal sealed partial class VipOffice
    {
        Transform command; Vector3 commandInside;
        readonly List<Camera> feeds = new(); readonly List<Material> feedScreens = new(); int feedTurn; bool feedsBuilt;
        string ownPrompt;

        void CommandCentre()
        {
            // the bookcase on the entrance wall east of the doors; bay 4 is the door
            Bookcase(Group("Entrance bookcase", new(7.7f, 0, -9f)), "Bookcase entrance", Vector3.zero, 9.6f, 8, 404, 4);
            var c = Group("Security command centre", new(8.0f, 0, -11.65f)); command = c;   // x -4.7 … 4.7, z -2.35 … 2.35
            commandInside = room.TransformPoint(new Vector3(8.3f, 0, -10.2f));
            B(c, "South wall", new(0, 1.7f, -2.5f), new(9.7f, 3.4f, .3f), OfficeKit.Lacquer, 0, true);
            B(c, "East wall", new(4.85f, 1.7f, 0), new(.3f, 3.4f, 5.3f), OfficeKit.Lacquer, 0, true);
            B(c, "Ceiling", new(0, 3.55f, 0), new(9.7f, .3f, 5.3f), OfficeKit.Ceiling, 0, true);
            B(c, "Carpet", new(0, .008f, 0), new(9.3f, .016f, 4.6f), OfficeKit.Lit("Charcoal carpet", new Color(.035f, .035f, .038f), .05f, 0, null, null, null, null), .004f);
            for (int i = -4; i <= 4; i++) if (i != 0) B(c, "Acoustic panel", new(i * 1.0f, 1.7f, 2.33f), new(.92f, 3.0f, .04f), OfficeKit.Velvet, .01f);
            for (int i = -1; i <= 1; i++) B(c, "Acoustic panel", new(4.68f, 1.7f, i * 1.5f), new(.04f, 3.0f, 1.42f), OfficeKit.Velvet, .01f);
            B(c, "Cove", new(0, 3.38f, 0), new(8.6f, .02f, 3.8f), OfficeKit.Glow("command cove", new Color(1f, .7f, .45f) * .8f), 0, false, 0, null, false);

            // the video wall: 4 x 3 screens on the south wall
            const float sw = 1.0f, sh = .5625f, gap = .025f;
            B(c, "Video wall frame", new(0, 1.92f, -2.33f), new(4 * sw + 5 * gap + .04f, 3 * sh + 4 * gap + .04f, .05f), OfficeKit.Iron, .006f);
            var scan = OfficeKit.Glow("scanlines", new Color(.05f, .055f, .06f), true); scan.SetTexture("_UnlitColorMap", ScanTex());
            int n = 0;
            for (int r = 0; r < 3; r++) for (int col = 0; col < 4; col++, n++)
            {
                var at = new Vector3((col - 1.5f) * (sw + gap), 1.92f + (1 - r) * (sh + gap), -2.3f);
                Material m;
                if (n == 5) m = OfficeKit.Screen("territories", TerritoryTex(512, 288, false), 1.2f);
                else if (n == 6) m = OfficeKit.Screen("operations", OpsTex(), 1.2f);
                else if (n == 9) m = OfficeKit.Screen("intelligence", IntelTex(), 1.2f);
                else { m = OfficeKit.Screen("feed " + n, Texture2D.blackTexture, 1.35f); feedScreens.Add(m); }
                S(c, "Screen", OfficeKit.Quad(sw, sh), m, at, Yaw(180), null, false).gameObject.AddComponent<Keep>();
                S(c, "Scan", OfficeKit.Quad(sw, sh), scan, at + new Vector3(0, 0, .002f), Yaw(180), null, false).gameObject.AddComponent<Keep>();
            }
            Header(c, "NEW MIAMI  ·  LIVE SURVEILLANCE", new(0, 2.98f, -2.29f), 0, .085f);
            // east wall: a large territory map
            B(c, "Map screen frame", new(4.64f, 1.75f, 0), new(.04f, 1.45f, 2.5f), OfficeKit.Iron, .006f);
            S(c, "Map screen", OfficeKit.Quad(2.4f, 1.35f), OfficeKit.Screen("territory wall", TerritoryTex(1024, 576, true), 1.15f), new(4.615f, 1.75f, 0), Yaw(90), null, false).gameObject.AddComponent<Keep>();
            Header(c, "FACTION TERRITORIES", new(4.6f, 2.62f, 0), -90, .07f);
            // the console: three ebony desks in a shallow arc with glass touch surfaces, the operator's chair
            foreach (var (pos, yaw) in new[] { (new Vector3(0, 0, -1.25f), 0f), (new Vector3(-1.45f, 0, -1.0f), -24f), (new Vector3(1.45f, 0, -1.0f), 24f) })
            {
                var d = Group("Console desk", pos, yaw, c);
                B(d, "Desk body", new(0, .36f, -.05f), new(1.32f, .72f, .56f), OfficeKit.Lacquer, .01f, true);
                B(d, "Desk top", new(0, .745f, 0), new(1.4f, .04f, .72f), OfficeKit.Ebony, .01f);
                var touch = S(d, "Touch surface", OfficeKit.Quad(.9f, .32f), OfficeKit.Screen("console", OpsTex(), .5f), new(0, .767f, .12f), Quaternion.Euler(90, 180, 0), null, false);
                touch.gameObject.AddComponent<Keep>();
                B(d, "Monitor", new(0, 1.06f, -.22f), new(.62f, .36f, .025f), OfficeKit.Iron, .006f);
                S(d, "Monitor screen", OfficeKit.Quad(.58f, .32f), yaw == 0 ? OfficeKit.Screen("intel small", IntelTex(), 1f) : OfficeKit.Screen("territory small", TerritoryTex(512, 288, false), 1f), new(0, 1.06f, -.206f), Yaw(180), null, false).gameObject.AddComponent<Keep>();
                S(d, "Monitor arm", OfficeKit.Tube("monitor arm", new List<Vector3> { new(0, .765f, -.25f), new(0, .9f, -.25f), new(0, .95f, -.24f) }, .015f, 8), OfficeKit.Iron, Vector3.zero);
            }
            ExecChair(c, "Operator chair", new(0, 0, -.25f), 180, OfficeKit.BlackTuft, OfficeKit.BlackHide, .7f, true);
            // the doorway casing on the command side and lighting
            var arch = new List<Vector3> { new(.9f, 0, 0), new(.9f, 2.7f, 0), new(-.3f, 2.7f, 0), new(-.3f, 0, 0) };
            S(c, "Door casing", OfficeKit.Sweep("command casing", arch, new[] { P(0, 0), P(0, .03f), P(.08f, .03f), P(.1f, 0) }, Vector3.back, false), OfficeKit.Ebony, new(0, 0, 2.2f));
            OfficeKit.Lamp(c, new(0, 3.1f, .6f), 900, 7, OfficeKit.Warm);
            OfficeKit.Lamp(c, new(-3.2f, 3.0f, .4f), 420, 5, OfficeKit.Warm);
            OfficeKit.Lamp(c, new(0, 2.2f, -1.4f), 260, 4.5f, new Color(.7f, .82f, 1f));
            OfficeKit.Lamp(c, new(3.6f, 2.6f, 0), 160, 3.5f, OfficeKit.Warm);
        }
        void Header(Transform p, string text, Vector3 at, float yaw, float h)
        {
            var t = Lettering.Build(text, h, OfficeKit.Brass, null); t.SetParent(p, false); t.localPosition = at; t.localRotation = Yaw(yaw); t.gameObject.AddComponent<Keep>();
        }

        void Update()
        {
            UpdateLook();
            if (ownPrompt != null && GameState.Prompt == ownPrompt) GameState.Prompt = "";
            ownPrompt = null;
            var gb = GameBootstrap.Instance; if (!gb || !gb.Player) return;
            var pl = gb.Player; var at = pl.transform.position;
            bool nearOffice = (at - room.position).sqrMagnitude < 70 * 70;
            if (!holo && holoAnchor && nearOffice && Megacity.Data != null && Megacity.Data.All.Count > 0) BuildHolo();
            if (holo) AnimateHolo();
            bool atCommand = false;
            if (hiddenDoor)
            {
                float outside = (at - hiddenDoor.centre).sqrMagnitude, inside = (at - commandInside).sqrMagnitude;
                bool inRoom = command && InCommand(at);
                atCommand = inRoom || hiddenDoor.Openness > .05f && outside < 7 * 7;
                if ((outside < 1.9f * 1.9f || inside < 1.7f * 1.7f) && !pl.InputLocked && !pl.Frozen && !pl.Flying && Cursor.lockState == CursorLockMode.Locked && string.IsNullOrEmpty(GameState.Prompt))
                {
                    ownPrompt = hiddenDoor.wantOpen ? "E / Y · Close the security centre" : "E / Y · Open the security centre"; GameState.Prompt = ownPrompt;
                    if (GameInput.Interact.WasPressedThisFrame()) { hiddenDoor.wantOpen = !hiddenDoor.wantOpen; Sfx.Ui(hiddenDoor.wantOpen ? 620 : 480); }
                }
                if (hiddenDoor.wantOpen && !inRoom && outside > 14 * 14) hiddenDoor.wantOpen = false;   // it closes once everyone has gone
            }
            TickFeeds(atCommand);
        }
        internal void TestCommandDoor(bool open) { if (hiddenDoor) hiddenDoor.wantOpen = open; }
        bool InCommand(Vector3 p) { var l = command.InverseTransformPoint(p); return Mathf.Abs(l.x) < 4.75f && Mathf.Abs(l.z) < 2.4f && l.y > -.5f && l.y < 3.5f; }

        // ------------------------------------------------------------------ surveillance
        void TickFeeds(bool active)
        {
            if (!active) { foreach (var f in feeds) if (f) f.enabled = false; return; }
            if (!feedsBuilt) BuildFeeds();
            if (feeds.Count == 0) return;
            for (int i = 0; i < feeds.Count; i++) if (feeds[i]) feeds[i].enabled = i == feedTurn;
            feedTurn = (feedTurn + 1) % feeds.Count;
        }
        void BuildFeeds()
        {
            feedsBuilt = true; var world = WorldData.Load(); if (world?.junctions == null) return;
            var pool = new List<Junction>(); foreach (var j in world.junctions) { int z = world.Zone(j.x, j.z); if ((z == 1 || z == 2) && j.names != null && j.names.Length >= 2) pool.Add(j); }
            if (pool.Count == 0) return;
            // spread the cameras: start near the tower, then repeatedly take the junction farthest from those chosen
            var chosen = new List<Junction>(); var tower = room.position;
            Junction first = pool[0]; float best = float.MaxValue;
            foreach (var j in pool) { float d = (new Vector2(j.x, j.z) - new Vector2(tower.x, tower.z)).sqrMagnitude; if (d > 120 * 120 && d < best) { best = d; first = j; } }
            chosen.Add(first);
            while (chosen.Count < feedScreens.Count && chosen.Count < pool.Count)
            {
                Junction far = null; float farD = -1;
                foreach (var j in pool) { float m = float.MaxValue; foreach (var c in chosen) m = Mathf.Min(m, (j.x - c.x) * (j.x - c.x) + (j.z - c.z) * (j.z - c.z)); if (m > farD) { farD = m; far = j; } }
                chosen.Add(far);
            }
            var root = new GameObject("Surveillance cameras").transform; root.SetParent(transform, false);
            for (int i = 0; i < chosen.Count; i++)
            {
                var j = chosen[i]; float ground = 0;
                if (Physics.Raycast(new Vector3(j.x, 40, j.z), Vector3.down, out var hit, 80, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore)) ground = hit.point.y;
                // look down the street towards the nearest other junction
                Vector3 look = Vector3.forward; float nd = float.MaxValue;
                foreach (var o in pool) { float d = (o.x - j.x) * (o.x - j.x) + (o.z - j.z) * (o.z - j.z); if (d > 30 * 30 && d < nd) { nd = d; look = new Vector3(o.x - j.x, 0, o.z - j.z).normalized; } }
                var go = new GameObject("CCTV · " + string.Join(" & ", j.names)); go.transform.SetParent(root, false);
                go.transform.position = new Vector3(j.x, ground + 13f, j.z) - look * 9f;
                go.transform.rotation = Quaternion.LookRotation(look) * Quaternion.Euler(33, 0, 0);
                var cam = go.AddComponent<Camera>(); cam.fieldOfView = 62; cam.nearClipPlane = .3f; cam.farClipPlane = 900; cam.depth = -50;
                var rt = new RenderTexture(384, 216, 24, RenderTextureFormat.ARGBHalf) { name = go.name, useMipMap = false }; rt.Create();
                cam.targetTexture = rt; cam.enabled = false;
                var hd = go.AddComponent<HDAdditionalCameraData>(); hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;
                hd.customRenderingSettings = true;
                var fs = hd.renderingPathCustomFrameSettings; var mask = hd.renderingPathCustomFrameSettingsOverrideMask;
                foreach (var f in new[] { FrameSettingsField.Volumetrics, FrameSettingsField.SSR, FrameSettingsField.SSAO, FrameSettingsField.ContactShadows, FrameSettingsField.ShadowMaps, FrameSettingsField.MotionVectors, FrameSettingsField.Refraction, FrameSettingsField.Distortion, FrameSettingsField.SubsurfaceScattering })
                { mask.mask[(uint)f] = true; fs.SetEnabled(f, false); }
                hd.renderingPathCustomFrameSettings = fs; hd.renderingPathCustomFrameSettingsOverrideMask = mask;
                feeds.Add(cam);
                feedScreens[i].SetTexture("_UnlitColorMap", rt);
            }
        }
        static Texture2D scanTex;
        static Texture2D ScanTex()
        {
            if (scanTex) return scanTex; int w = 4, h = 216; scanTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color[w * h]; for (int y = 0; y < h; y++) { float k = y % 3 == 0 ? .6f : 0; if (y > h - 14) k = .9f; for (int x = 0; x < w; x++) px[y * w + x] = new Color(k, k, k, 1); }
            scanTex.SetPixels(px); scanTex.Apply(); return scanTex;
        }

        // ------------------------------------------------------------------ maps and displays
        // The city from the street data: land inside the territories, streets as fine lines; tinted by faction or silver.
        static Texture2D Chart(string key, int W, int H, float[] bounds, bool silver, bool borders, bool rotate)
        {
            var world = WorldData.Load(); var px = new Color[W * H];
            float x0 = bounds[0], z0 = bounds[1], x1 = bounds[2], z1 = bounds[3];
            float spanU = rotate ? z1 - z0 : x1 - x0, spanV = rotate ? x1 - x0 : z1 - z0;
            float k = Mathf.Min(W / spanU, H / spanV) * .94f; float ou = (W - spanU * k) / 2, ov = (H - spanV * k) / 2;
            Vector2 Map(float x, float z) => rotate ? new Vector2(ou + (z - z0) * k, ov + (x1 - x) * k) : new Vector2(ou + (x - x0) * k, ov + (z - z0) * k);
            var zone = new int[W * H];
            if (world.territories != null)
                foreach (var t in world.territories)
                {
                    int m = t.ring.Length / 2; var pts = new Vector2[m]; for (int i = 0; i < m; i++) pts[i] = Map(t.ring[2 * i], t.ring[2 * i + 1]);
                    for (int y = 0; y < H; y++)
                    {
                        var xs = new List<float>(); float fy = y + .5f;
                        for (int i = 0, j = m - 1; i < m; j = i++) if ((pts[i].y > fy) != (pts[j].y > fy)) xs.Add(pts[i].x + (fy - pts[i].y) / (pts[j].y - pts[i].y) * (pts[j].x - pts[i].x));
                        xs.Sort(); for (int s = 0; s + 1 < xs.Count; s += 2) for (int x = Mathf.Max(0, (int)xs[s]); x < Mathf.Min(W, (int)xs[s + 1]); x++) zone[y * W + x] = t.zone;
                    }
                }
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int z = zone[y * W + x]; float n = Mathf.PerlinNoise(x * .05f, y * .05f) * .5f + Mathf.PerlinNoise(x * .21f, y * .21f) * .5f;
                Color c;
                if (z == 0) c = silver ? new Color(.012f, .013f, .016f) * (.8f + n * .4f) : new Color(.01f, .018f, .03f);
                else if (silver) c = new Color(.2f, .21f, .22f) * (.7f + n * .5f);
                else c = Color.Lerp(new Color(.04f, .05f, .06f), Factions.Colour(Factions.Owner(z)), .28f) * (.85f + n * .2f);
                px[y * W + x] = c;
            }
            if (borders)
                for (int y = 1; y < H - 1; y++) for (int x = 1; x < W - 1; x++)
                {
                    int z = zone[y * W + x]; if (z != zone[y * W + x + 1] || z != zone[(y + 1) * W + x]) px[y * W + x] = Color.Lerp(px[y * W + x], Factions.Colour(Factions.Owner(Mathf.Max(z, zone[y * W + x + 1]))), .7f);
                }
            var road = silver ? new Color(.62f, .63f, .64f) : new Color(.45f, .5f, .55f);
            if (world.roads != null)
                foreach (var r in world.roads)
                {
                    bool main = r.highway == "primary" || r.highway == "secondary" || r.highway == "trunk" || r.highway == "motorway";
                    float a = main ? .9f : .45f;
                    for (int i = 2; i + 1 < r.pts.Length; i += 2)
                    {
                        var p0 = Map(r.pts[i - 2], r.pts[i - 1]); var p1 = Map(r.pts[i], r.pts[i + 1]);
                        int steps = Mathf.CeilToInt((p1 - p0).magnitude * 1.5f) + 1;
                        for (int s = 0; s <= steps; s++)
                        {
                            var p = Vector2.Lerp(p0, p1, s / (float)steps); int x = (int)p.x, y = (int)p.y; if (x < 0 || y < 0 || x >= W || y >= H) continue;
                            px[y * W + x] = Color.Lerp(px[y * W + x], road, a);
                        }
                    }
                }
            // the Scallywag tower: a warm glow
            var tw = Landmarks.Instance ? Landmarks.Instance.SkydeckCentre : new Vector3(3150, 0, 540); var tp = Map(tw.x, tw.z);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float d = (new Vector2(x, y) - tp).magnitude / (W * .02f); if (d > 3) continue;
                px[y * W + x] += new Color(1f, .55f, .2f) * (Mathf.Exp(-d * d) * 1.2f + Mathf.Exp(-d * d * 12) * 2);
            }
            var t2 = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = key, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            t2.SetPixels(px); t2.Apply(true); return t2;
        }
        static float[] RoamBounds()
        {
            var world = WorldData.Load(); float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            foreach (var t in world.territories) if (t.zone == 1 || t.zone == 2) for (int i = 0; i + 1 < t.ring.Length; i += 2)
                    { x0 = Mathf.Min(x0, t.ring[i]); x1 = Mathf.Max(x1, t.ring[i]); z0 = Mathf.Min(z0, t.ring[i + 1]); z1 = Mathf.Max(z1, t.ring[i + 1]); }
            return new[] { x0, z0, x1, z1 };
        }
        static Material mapArt;
        static Material MapArt()
        {
            if (mapArt) return mapArt;
            var t = Chart("New Miami silver", 1536, 960, WorldData.Load().bounds, true, false, false);
            return mapArt = OfficeKit.Lit("Map of New Miami", Color.white, .35f, 0, t);
        }
        static readonly Dictionary<string, Texture2D> charts = new();
        static Texture2D TerritoryTex(int w, int h, bool borders)
        {
            string key = $"territory {w} {h} {borders}"; if (charts.TryGetValue(key, out var t) && t) return t;
            return charts[key] = Chart(key, w, h, WorldData.Load().bounds, false, borders, false);
        }
        // Operations: amber line graphs, bar columns and rows of figures on near-black.
        static Texture2D ops;
        static Texture2D OpsTex()
        {
            if (ops) return ops; int W = 512, H = 288; var px = new Color[W * H]; var rng = new System.Random(9);
            var amber = new Color(1f, .62f, .25f); var dim = new Color(.35f, .3f, .24f); var bg = new Color(.012f, .012f, .016f);
            for (int i = 0; i < px.Length; i++) px[i] = bg;
            void Rect(int x0, int y0, int x1, int y1, Color c) { for (int y = Mathf.Max(0, y0); y < Mathf.Min(H, y1); y++) for (int x = Mathf.Max(0, x0); x < Mathf.Min(W, x1); x++) px[y * W + x] = c; }
            Rect(0, H - 22, W, H - 20, dim); Rect(12, H - 15, 140, H - 8, amber * .9f);
            // line graph
            float v = .5f; int prevY = 0;
            for (int x = 16; x < 300; x++) { v = Mathf.Clamp01(v + ((float)rng.NextDouble() - .46f) * .06f); int y = 120 + (int)(v * 120); if (x > 16) Rect(x, Mathf.Min(y, prevY), x + 1, Mathf.Max(y, prevY) + 2, amber); prevY = y; Rect(x, 118, x + 1, 119, dim * .6f); }
            for (int g = 0; g < 5; g++) Rect(16, 120 + g * 30, 300, 121 + g * 30, dim * .35f);
            // bars
            for (int b = 0; b < 12; b++) { int h = 20 + rng.Next(80); Rect(330 + b * 14, 120, 340 + b * 14, 120 + h, b % 4 == 0 ? amber : dim * 1.6f); }
            // rows of figures
            for (int r = 0; r < 8; r++) for (int cc = 0; cc < 6; cc++) { int w = 10 + rng.Next(40); Rect(16 + cc * 82, 92 - r * 11, 16 + cc * 82 + w, 97 - r * 11, cc == 0 ? amber * .8f : dim * 1.3f); }
            // ring gauge
            for (int y = 150; y < 260; y++) for (int x = 330; x < 500; x++) { float dx = x - 440, dy = y - 200, d = Mathf.Sqrt(dx * dx + dy * dy); float a = Mathf.Atan2(dy, dx); if (d > 40 && d < 46) px[y * W + x] = a < 1.9f ? amber : dim * .8f; }
            ops = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "operations", wrapMode = TextureWrapMode.Clamp }; ops.SetPixels(px); ops.Apply(true); return ops;
        }
        // Intelligence: faction strength, one bar per gang in its colour.
        static Texture2D intel;
        static Texture2D IntelTex()
        {
            if (intel) return intel; int W = 512, H = 288; var px = new Color[W * H]; var rng = new System.Random(21);
            for (int i = 0; i < px.Length; i++) px[i] = new Color(.012f, .012f, .016f);
            string[] gangs = { Factions.Scallywags, Factions.OchoKings, Factions.Dogs, Factions.OTBoys, Factions.Dragons, Factions.Police };
            for (int g = 0; g < gangs.Length; g++)
            {
                var col = Factions.Colour(gangs[g]) * .85f; int y0 = H - 40 - g * 40, len = g == 0 ? 440 : 120 + rng.Next(250);
                for (int y = y0; y < y0 + 18; y++) for (int x = 24; x < 24 + len; x++) px[y * W + x] = col * (x % 6 < 5 ? 1 : .5f);
                for (int y = y0 + 22; y < y0 + 25; y++) for (int x = 24; x < 24 + 60 + rng.Next(80); x++) px[y * W + x] = new Color(.3f, .28f, .25f);
            }
            intel = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "intelligence", wrapMode = TextureWrapMode.Clamp }; intel.SetPixels(px); intel.Apply(true); return intel;
        }

        // An oil study of the bay at dusk: a dark sky, an amber band on the horizon, the sea, worked in broad strokes.
        static readonly Dictionary<int, Material> dusks = new();
        static Material Dusk(int seed)
        {
            if (dusks.TryGetValue(seed, out var m) && m) return m;
            int W = 768, H = 512; var px = new Color[W * H]; var rng = new System.Random(seed); float horizon = .38f + (float)rng.NextDouble() * .12f, sun = .2f + (float)rng.NextDouble() * .6f;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float u = x / (float)W, v = y / (float)H;
                float stroke = Mathf.PerlinNoise(u * 3 + seed, v * 40) * .5f + Mathf.PerlinNoise(u * 18 + seed * 3, v * 6) * .5f;
                Color c;
                if (v > horizon)
                {   // sky: amber at the horizon into deep umber-black above
                    float t = Mathf.Clamp01((v - horizon) / (1 - horizon)); float glow = Mathf.Exp(-((u - sun) * (u - sun)) * 18) * Mathf.Exp(-t * 7);
                    c = Color.Lerp(new Color(.55f, .28f, .1f), new Color(.035f, .03f, .03f), Mathf.Pow(t, .45f)) + new Color(.9f, .55f, .22f) * glow * .8f;
                }
                else
                {   // sea: dark, with a broken reflection of the light
                    float t = Mathf.Clamp01((horizon - v) / horizon); float refl = Mathf.Exp(-((u - sun) * (u - sun)) * 60) * (Mathf.PerlinNoise(u * 40, v * 90 + seed) > .55f ? 1 : .15f) * (1 - t);
                    c = Color.Lerp(new Color(.08f, .06f, .045f), new Color(.015f, .016f, .018f), Mathf.Pow(t, .6f)) + new Color(.8f, .45f, .18f) * refl * .6f;
                }
                c *= .78f + stroke * .44f;
                // a dark distant skyline on the horizon
                float sk = horizon + .02f + Mathf.Floor(Mathf.PerlinNoise(Mathf.Floor(u * 60) * .37f, seed) * 6) * .012f * Mathf.Clamp01(1 - Mathf.Abs(u - .6f) * 2.2f);
                if (v > horizon && v < sk) c = Color.Lerp(c, new Color(.02f, .018f, .016f), .85f);
                float frame = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v)); if (frame < .012f) c *= .3f;
                px[y * W + x] = c;
            }
            var t2 = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Dusk " + seed, wrapMode = TextureWrapMode.Clamp }; t2.SetPixels(px); t2.Apply(true);
            return dusks[seed] = OfficeKit.Lit("Oil · dusk " + seed, Color.white, .45f, 0, t2);
        }

        // ------------------------------------------------------------------ the holographic city
        Transform holo; Material holoTowers, holoPlate; Transform holoScan;
        void BuildHolo()
        {
            var b = RoamBounds(); float x0 = b[0], z0 = b[1], x1 = b[2], z1 = b[3];
            float k = Mathf.Min(2.4f / (z1 - z0), 1.05f / (x1 - x0)); float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
            Vector3 Map(float x, float y, float z) => new((z - cz) * k, y, -(x - cx) * k);
            var v = new List<Vector3>(); var t = new List<int>();
            var world = WorldData.Load();
            foreach (var tw in Megacity.Data.All)
            {
                int zn = world.Zone(tw.x, tw.z); if (zn != 1 && zn != 2) continue;
                float h = Mathf.Clamp((tw.top - tw.baseY) * k * 1.7f, .01f, .34f);
                var c = new Vector3[4]; int i = 0;
                foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) { var w = tw.Rotation * new Vector3(sx * tw.hw, 0, sz * tw.hd) + new Vector3(tw.x, 0, tw.z); c[i++] = Map(w.x, 0, w.z); }
                int s = v.Count;
                for (int j = 0; j < 4; j++) { v.Add(c[j]); v.Add(c[j] + Vector3.up * h); }
                for (int j = 0; j < 4; j++) { int a = s + j * 2, bb = s + ((j + 1) % 4) * 2; t.AddRange(new[] { a, bb, a + 1, bb, bb + 1, a + 1 }); }
                t.AddRange(new[] { s + 1, s + 3, s + 5, s + 1, s + 5, s + 7 });
            }
            var mesh = new Mesh { name = "Holo towers", indexFormat = IndexFormat.UInt32 }; mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            holo = Group("Holographic New Miami", Vector3.zero, 0, holoAnchor);
            holoTowers = new Material(OfficeKit.Holo) { name = "Holo towers" };
            S(holo, "Towers", mesh, holoTowers, new(0, .02f, 0), null, null, false);
            holoPlate = new Material(OfficeKit.Glow("holo plate", new Color(.6f, .75f, .9f) * .5f, true)) { name = "Holo plate" };
            holoPlate.SetTexture("_UnlitColorMap", Chart("holo plate", 1024, 448, b, false, true, true));
            S(holo, "Plate", OfficeKit.Quad((z1 - z0) * k / .94f, (x1 - x0) * k / .94f), holoPlate, new(0, .01f, 0), Quaternion.Euler(90, 0, 0), null, false);
            var tower = Landmarks.Instance ? Landmarks.Instance.SkydeckCentre : room.position; var tp = Map(tower.x, 0, tower.z);
            S(holo, "Scallywag beacon", OfficeKit.Tube("beacon", new List<Vector3> { Vector3.zero, Vector3.up * .5f }, .006f, 8), OfficeKit.HoloWarm, tp, null, null, false);
            S(holo, "Beacon halo", OfficeKit.Ring(.03f, .003f, 24, 6), OfficeKit.HoloWarm, tp + Vector3.up * .36f, null, null, false);
            holoScan = S(holo, "Scan plane", OfficeKit.Quad((z1 - z0) * k, (x1 - x0) * k), OfficeKit.Glow("holo scan", new Color(.4f, .6f, .75f) * .08f, true), new(0, .1f, 0), Quaternion.Euler(90, 0, 0), null, false);
            foreach (var r in holo.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }
        void AnimateHolo()
        {
            float t = Time.time; float flicker = .9f + .06f * Mathf.Sin(t * 1.7f) + .03f * Mathf.Sin(t * 13.1f);
            if (holoTowers) holoTowers.SetColor("_UnlitColor", new Color(.55f, .8f, .95f) * .55f * flicker);
            if (holoScan) holoScan.localPosition = new Vector3(0, .02f + Mathf.Repeat(t * .12f, .36f), 0);
        }
    }
}
