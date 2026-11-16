// HUD and menus: health, cash, weapon and ammo, wanted stars, district, a north-up minimap whose arrow turns
// with the character, the phone (Uzer, fast travel for testing, character select), the full map (M) and
// the pause menu (resume, save, load, settings, quit).
using UnityEngine;
using UnityEngine.InputSystem;
using ScallywagNights.Characters;
using ScallywagNights.Player;
using ScallywagNights.World;

namespace ScallywagNights.Game
{
    public class GameUI : MonoBehaviour
    {
        enum Panel { None, Phone, Pause, Map, Creator }
        CharacterCreator creator;
        Panel panel; int phoneTab; Vector2 scroll; bool help = true;
        GUIStyle big, small, mid, box, streetMini, streetMap; string street; float nextStreet; Texture2D map, white, southChart, mirrorChart; WorldData world; string district = ""; float nextZone;
        float mx0, mz0, mScale;   // map: pixels per metre
        const int MiniPx = 220; const float MiniScale = 0.62f;   // minimap pixels per metre
        Texture2D mini; Color32[] miniPx; float nextMini; float[] roadBox;
        // Territory colours from the directive: Scallywags olive/yellow, Dogs purple, OT Boys green, Dragons red, Ocho Kings orange, Police blue.
        static readonly Color[] ZoneTint = { new Color(0.07f, 0.08f, 0.1f), new Color(0.3f, 0.29f, 0.07f), new Color(0.22f, 0.09f, 0.36f), new Color(0.07f, 0.3f, 0.1f), new Color(0.36f, 0.06f, 0.06f), new Color(0.38f, 0.2f, 0.03f), new Color(0.05f, 0.13f, 0.38f) };

        void Start()
        {
            world = WorldData.Load(); white = Texture2D.whiteTexture;
            const int S = 1024; var b = world.bounds; float w = b[2] - b[0], h = b[3] - b[1]; mScale = S / Mathf.Max(w, h); mx0 = b[0]; mz0 = b[1];
            var px = new Color32[S * S];
            for (int y = 0; y < S; y += 2) for (int x = 0; x < S; x += 2) { Color32 c = ZoneTint[world.Zone(mx0 + x / mScale, mz0 + y / mScale)]; px[y * S + x] = px[y * S + x + 1] = px[(y + 1) * S + x] = px[(y + 1) * S + x + 1] = c; }
            foreach (var r in world.roads)
            {
                bool main = r.highway == "primary" || r.highway == "secondary" || r.highway == "trunk" || r.highway == "motorway" || r.highway == "tertiary";
                Color32 c = main ? new Color32(200, 205, 215, 255) : new Color32(105, 110, 120, 255);
                for (int i = 2; i < r.pts.Length; i += 2) Line(px, S, (r.pts[i - 2] - mx0) * mScale, (r.pts[i - 1] - mz0) * mScale, (r.pts[i] - mx0) * mScale, (r.pts[i + 1] - mz0) * mScale, c, main);
            }
            map = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; map.SetPixels32(px); map.Apply();
        }

        // Redraws the minimap around the player straight from the street data, so it is sharp at any zoom:
        // district colour, building blocks, then streets (wide for main roads).
        void DrawMini(Vector3 p)
        {
            if (mini == null) { mini = new Texture2D(MiniPx, MiniPx, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; miniPx = new Color32[MiniPx * MiniPx]; }
            if (roadBox == null)
            {
                roadBox = new float[world.roads.Length * 4];
                for (int r = 0; r < world.roads.Length; r++) { var pts = world.roads[r].pts; float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; for (int i = 0; i < pts.Length; i += 2) { x0 = Mathf.Min(x0, pts[i]); x1 = Mathf.Max(x1, pts[i]); z0 = Mathf.Min(z0, pts[i + 1]); z1 = Mathf.Max(z1, pts[i + 1]); } roadBox[r * 4] = x0; roadBox[r * 4 + 1] = z0; roadBox[r * 4 + 2] = x1; roadBox[r * 4 + 3] = z1; }
            }
            float half = MiniPx / 2f / MiniScale; const int B = 22;
            for (int by = 0; by < MiniPx; by += B) for (int bx = 0; bx < MiniPx; bx += B)
            {
                Color32 c = ZoneTint[world.Zone(p.x + (bx + B / 2 - MiniPx / 2) / MiniScale, p.z + (by + B / 2 - MiniPx / 2) / MiniScale)];
                for (int y = by; y < by + B && y < MiniPx; y++) for (int x = bx; x < bx + B && x < MiniPx; x++) miniPx[y * MiniPx + x] = c;
            }
            var bc = new Color32(18, 20, 28, 255);
            foreach (var b in world.buildings)
            {
                if (Mathf.Abs(b.x - p.x) > half || Mathf.Abs(b.z - p.z) > half) continue;
                int cx = (int)((b.x - p.x) * MiniScale + MiniPx / 2), cy = (int)((b.z - p.z) * MiniScale + MiniPx / 2), r = b.h > 40 ? 5 : 3;
                for (int y = cy - r; y <= cy + r; y++) for (int x = cx - r; x <= cx + r; x++) if (x >= 0 && y >= 0 && x < MiniPx && y < MiniPx) miniPx[y * MiniPx + x] = bc;
            }
            for (int pass = 0; pass < 2; pass++) for (int r = 0; r < world.roads.Length; r++)
            {
                if (roadBox[r * 4] > p.x + half || roadBox[r * 4 + 2] < p.x - half || roadBox[r * 4 + 1] > p.z + half || roadBox[r * 4 + 3] < p.z - half) continue;
                var rd = world.roads[r]; bool main = rd.highway == "primary" || rd.highway == "secondary" || rd.highway == "trunk" || rd.highway == "motorway" || rd.highway == "tertiary";
                if (main != (pass == 1)) continue;
                Color32 c = main ? new Color32(235, 238, 245, 255) : new Color32(120, 126, 138, 255); int w = main ? 2 : 1;
                for (int i = 2; i < rd.pts.Length; i += 2)
                {
                    float x0 = (rd.pts[i - 2] - p.x) * MiniScale + MiniPx / 2, y0 = (rd.pts[i - 1] - p.z) * MiniScale + MiniPx / 2, x1 = (rd.pts[i] - p.x) * MiniScale + MiniPx / 2, y1 = (rd.pts[i + 1] - p.z) * MiniScale + MiniPx / 2;
                    int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))) + 1; if (n > 2000) continue;
                    for (int k = 0; k <= n; k++) { int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, k / (float)n)), y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, k / (float)n)); for (int oy = -w + 1; oy < w; oy++) for (int ox = -w + 1; ox < w; ox++) { int X = x + ox, Y = y + oy; if (X >= 0 && Y >= 0 && X < MiniPx && Y < MiniPx) miniPx[Y * MiniPx + X] = c; } }
                }
            }
            mini.SetPixels32(miniPx); mini.Apply(false);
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
            if (GameInput.Map.WasPressedThisFrame() && panel != Panel.Pause) Open(panel == Panel.Map ? Panel.None : Panel.Map);
            var kb0 = Keyboard.current; if (kb0 != null && kb0.oKey.wasPressedThisFrame && panel == Panel.None && !riding) Diagnostics.Skydeck();
            if (kb0 != null && kb0.f1Key.wasPressedThisFrame) help = !help;
            bool open = panel != Panel.None;
            var me = pc.GetComponent<Actor>(); if (!riding && !(me && me.dead)) pc.InputLocked = open; pc.LookLocked = open;
            Time.timeScale = panel == Panel.Pause ? 0 : 1;
            if (open) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            else if (Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }

        void Open(Panel p) { panel = p; Sfx.Ui(p == Panel.None ? 500 : 800); }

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
            var p = pc.transform.position; var actor = pc.GetComponent<Actor>(); var wp = pc.GetComponent<PlayerWeapons>();
            if (Time.unscaledTime > nextZone) { nextZone = Time.unscaledTime + 0.5f; district = world.ZoneName(p.x, p.z); }

            var ocean = Underwater.SeaDwellerCityManager.CurrentSite;
            var mirror = MirrorCity.ActiveStreet;
            // ---- minimap (north up; the arrow turns with the character) ----
            var mr = new Rect(20, 20, 220, 220); GUI.color = new Color(0, 0, 0, 0.8f); GUI.DrawTexture(new Rect(mr.x - 4, mr.y - 4, mr.width + 8, mr.height + 8), white); GUI.color = Color.white;
            if (mirror) DistrictChart(mr, p, null, mirror, false);
            else if (ocean?.IsSouthBeach == true) DistrictChart(mr, p, ocean, null, false);
            else if (ocean != null) UnderwaterChart(mr, p, ocean, false);
            else if (Time.unscaledTime > nextMini) { nextMini = Time.unscaledTime + 0.15f; DrawMini(p); }
            if (ocean == null && !mirror && mini)
            {
                GUI.DrawTexture(mr, mini);
                { var pp = p; var c0 = mr.center; GUI.BeginGroup(mr); StreetNames.DrawLabels(new Rect(8, 8, mr.width - 16, mr.height - 16), q => new Vector2(mr.width / 2 + (q.x - pp.x) * MiniScale, mr.height / 2 - (q.y - pp.z) * MiniScale), 5, false, streetMini); GUI.EndGroup(); }
                var centre = mr.center; float ya = pc.transform.eulerAngles.y * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Sin(ya), -Mathf.Cos(ya)); var side = new Vector2(-dir.y, dir.x);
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
            if (GameState.Prompt != "") { var ps = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter }; GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(new Rect(W / 2 - 220, H - 150, 440, 34), white); GUI.color = Color.white; GUI.Label(new Rect(W / 2 - 220, H - 150, 440, 34), GameState.Prompt, ps); }
            if (help && panel == Panel.None)
            {
                GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(W - 300, 70, 284, 250), white); GUI.color = Color.white;
                GUI.Label(new Rect(W - 290, 74, 270, 228), "CONTROLS  (F1 hides)\nWASD move · Shift sprint · Space jump\nX fly (Space up, Ctrl down)\nB phone: Uzer taxi, travel, play as\nQ draw / holster · 2, 4-9 guns\nLeft click fire · Right click aim · R reload\nJ punch · K kick · C crouch · N dance\n1 first person · 3 third person\nE talk / use · G elevator · T leave ride\nTab journal · O Skydeck · M map · P / Esc pause", small);
            }
            string banner = GameState.CurrentBanner;
            if (banner != "") { var st = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter, fontSize = 30 }; GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(W / 2 - 330, 90, 660, 50), white); GUI.color = Color.white; GUI.Label(new Rect(W / 2 - 330, 90, 660, 50), banner, st); }
            if (gb.City && !gb.City.InitialAreaReady) GUI.Label(new Rect(W / 2 - 90, H / 2 + 40, 300, 30), "Loading Miami…", big);

            if (panel == Panel.Creator) creator.Draw(W, () => { creator.Close(); Open(Panel.Pause); });
            else if (panel == Panel.Phone) Phone(W, H, gb);
            else if (panel == Panel.Pause) Pause(W, H);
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

        void Pause(float W, float H)
        {
            var r = new Rect(W / 2 - 220, 150, 440, 600); Frame(r, "SCALLYWAG NIGHTS · PAUSED");
            GUILayout.BeginArea(new Rect(r.x + 24, r.y + 60, r.width - 48, r.height - 80));
            if (GUILayout.Button("Resume", GUILayout.Height(40))) Open(Panel.None);
            if (GUILayout.Button("Character Creator", GUILayout.Height(32)))
            {
                creator ??= gameObject.AddComponent<CharacterCreator>();
                creator.Begin();
                Open(Panel.Creator);
            }
            GUILayout.BeginHorizontal(); for (int s = 1; s <= 3; s++) if (GUILayout.Button($"Save slot {s}", GUILayout.Height(36))) GameState.Save(s); GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); for (int s = 0; s <= 3; s++) { GUI.enabled = System.IO.File.Exists(GameState.SlotPath(s)); if (GUILayout.Button(s == 0 ? "Load auto" : $"Load {s}", GUILayout.Height(30))) { GameState.Load(s); } } GUI.enabled = true; GUILayout.EndHorizontal();
            if (GUILayout.Button("Main menu", GUILayout.Height(32))) Story.MainMenu.BackToMenu();
            if (Story.Missions.Instance && Story.Missions.Instance.Current != null && GUILayout.Button("Abandon mission", GUILayout.Height(28))) { Story.Missions.Instance.Abandon(); Open(Panel.None); }
            GUILayout.Space(10); GUILayout.Label($"Mouse sensitivity  {GameState.Sensitivity:F2}", small); GameState.Sensitivity = GUILayout.HorizontalSlider(GameState.Sensitivity, 0.03f, 0.4f);
            GUILayout.Label($"Volume  {Mathf.RoundToInt(GameState.Volume * 100)}%", small); GameState.Volume = GUILayout.HorizontalSlider(GameState.Volume, 0, 1);
            GameState.InvertY = GUILayout.Toggle(GameState.InvertY, " Invert look Y");
            bool fs = GUILayout.Toggle(Screen.fullScreen, " Fullscreen"); if (fs != Screen.fullScreen) Screen.fullScreen = fs;
            GUILayout.Label("Graphics: " + QualitySettings.names[QualitySettings.GetQualityLevel()], small);
            GUILayout.BeginHorizontal(); for (int i = 0; i < QualitySettings.names.Length; i++) if (GUILayout.Button(QualitySettings.names[i])) QualitySettings.SetQualityLevel(i, true); GUILayout.EndHorizontal();
            GUILayout.Label("Render scale", small); float rs = GUILayout.HorizontalSlider(PlayerPrefs.GetFloat("renderScale", 1f), 0.5f, 1f); if (Mathf.Abs(rs - PlayerPrefs.GetFloat("renderScale", 1f)) > 0.01f) { PlayerPrefs.SetFloat("renderScale", rs); GameBootstrap.ApplyRenderScale(); }
            bool noir = GUILayout.Toggle(World.MiamiNoir.Enabled, " Miami Noir color grade");
            if (noir != World.MiamiNoir.Enabled) World.MiamiNoir.Enabled = noir;
            GUILayout.Space(8); GUILayout.Label("WASD move · Shift sprint · Space jump · X fly · B phone · Q draw/holster · 2, 4-9 guns\nLMB fire · RMB aim · R reload · J punch · K kick · 1 / 3 view · G use · O Skydeck · M map", small);
            if (GUI.changed) GameState.SaveSettings();
            GUILayout.FlexibleSpace(); if (GUILayout.Button("Quit", GUILayout.Height(34))) { GameState.SaveSettings(); Application.Quit(); }
            GUILayout.EndArea();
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
            float s = H - 80; var r = new Rect(W / 2 - s / 2, 40, s, s); GUI.color = new Color(0, 0, 0, 0.85f); GUI.DrawTexture(new Rect(0, 0, W, H), white); GUI.color = Color.white; if (map) GUI.DrawTexture(r, map);
            float kx = s / map.width * mScale;
            for (int z = 1; z <= 6; z++) { var c = world.ZoneCentre(z); GUI.Label(new Rect(r.x + (c.x - mx0) * kx - 60, r.y + s - (c.z - mz0) * kx - 10, 200, 24), world.districts[z].ToUpperInvariant(), mid); }
            StreetNames.DrawLabels(r, q => new Vector2(r.x + (q.x - mx0) * kx, r.y + s - (q.y - mz0) * kx), 70, true, streetMap);   // main roads by name
            Vector2 M(Vector3 q) => new Vector2(r.x + (q.x - mx0) * kx, r.y + s - (q.z - mz0) * kx);
            var airlock = Underwater.SeaDwellerCityManager.SurfaceAirlock;
            if (airlock.HasValue)
            {
                var at = M(new Vector3(airlock.Value.x,0,airlock.Value.y));
                MapPip(at,new Color(.18f,.94f,.78f),10);
                GUI.Label(new Rect(at.x+10,at.y-9,170,20),"Rivermouth airlock",streetMap);
            }
            var ms = Story.Missions.Instance; var jl = new GUIStyle(streetMap) { fontSize = 13, alignment = TextAnchor.MiddleLeft };
            if (ms) foreach (var j in ms.Jobs)
            {
                var c = M(j.at); GUI.color = Color.black; GUI.DrawTexture(new Rect(c.x - 8, c.y - 8, 16, 16), white); GUI.color = !j.story ? new Color(0.3f, 0.95f, 1f) : j.lead == null ? new Color(1f, 0.75f, 0.1f) : new Color(1f, 0.5f, 0.85f); GUI.DrawTexture(new Rect(c.x - 6, c.y - 6, 12, 12), white);
                GUI.color = new Color(0, 0, 0, 0.7f); GUI.DrawTexture(new Rect(c.x + 10, c.y - 10, 260, 20), white); GUI.color = Color.white;
                GUI.Label(new Rect(c.x + 14, c.y - 10, 260, 20), (!j.story ? "JOB · " : j.lead == null ? "STORY · " : "PLAY AS " + j.who.ToUpperInvariant() + " · ") + j.title + (string.IsNullOrEmpty(j.who) || j.lead != null ? "" : "  (" + j.who + ")"), jl);
            }
            if (Megacity.Data != null && Megacity.Data.All.Find(t => t.id == SkyportTower.Site) is { } skyport)
            {
                var point = M(skyport.At(SkyportTower.Deck));
                MapPip(point, new Color(.27f, .94f, 1f), 9);
                GUI.Label(new Rect(point.x + 8, point.y - 10, 220, 20), "SKYPORT TOWER · 210 M", jl);
            }
            if (ms && ms.Marker.HasValue) { var c = M(ms.Marker.Value); GUI.color = Color.black; GUI.DrawTexture(new Rect(c.x - 9, c.y - 9, 18, 18), white); GUI.color = new Color(1f, 0.8f, 0.1f); GUI.DrawTexture(new Rect(c.x - 7, c.y - 7, 14, 14), white); GUI.color = Color.white; GUI.Label(new Rect(c.x + 12, c.y - 10, 300, 20), "OBJECTIVE · " + (ms.Current != null ? ms.Current.title : ""), jl); }
            GUI.color = new Color(0f, 0.95f, 1f); GUI.DrawTexture(new Rect(r.x + (p.x - mx0) * kx - 5, r.y + s - (p.z - mz0) * kx - 5, 10, 10), white); GUI.color = Color.white;
            GUI.Label(new Rect(W - 420, H - 34, 400, 24), "Gold = story start · Cyan = side job · Yellow = current objective", small);
            GUI.Label(new Rect(20, H - 34, 400, 24), "M to close", small);
        }
    }
}
