// One arena match: 1v1, 2v2 or 4v4 team deathmatch in Brickell or Downtown. Non-canon: nothing here touches the
// story, factions' standing, money or saves.
//   Preparing  the player is moved to the arena so the city streams in, then the street-level NavMesh for the arena is
//              baked (bots walk on it) and both teams take their spawns.
//   Countdown  3, 2, 1: everyone frozen at their spawn.
//   Live       first team to the score limit, or the most kills when the clock runs out. 4 s respawns, 2 s spawn shield.
//   Results    scoreboard, then Rematch or Main menu.
// The fight is held inside a ring of light posts; leaving it hurts. Police heat is off for the whole match.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using ScallywagNights.Characters;
using ScallywagNights.Game;
using ScallywagNights.Player;
using ScallywagNights.World;

namespace ScallywagNights.Arena
{
    public sealed class ArenaMatch : MonoBehaviour
    {
        public enum Phase { Preparing, Countdown, Live, Results }
        public static ArenaMatch Instance { get; private set; }
        public static bool Active => Instance != null;
        public static bool Blocking => Instance != null && (Instance.phase == Phase.Preparing || Instance.phase == Phase.Results);
        public const int WorldMask = PlayerCamera.WorldMask;

        public Phase phase { get; private set; } = Phase.Preparing;
        public bool Live => phase == Phase.Live;
        public readonly List<Slot> Slots = new List<Slot>();
        readonly int[] score = new int[2];
        readonly Dictionary<Actor, Slot> byActor = new Dictionary<Actor, Slot>();
        readonly List<(string text, Color a, Color b, float at)> feed = new List<(string, Color, Color, float)>();
        readonly Vector3[] spawn = new Vector3[2];
        Vector3 centre; float radius, countdownEnd, endsAt, outsideSince = -1, nextBurn;
        string prepStatus = "Loading the city…", winner = "";
        NavMeshData navData; NavMeshDataInstance navHandle; AsyncOperation bake;
        PlayerController pc; Actor me; Slot mine; Transform ring;
        readonly System.Random rnd = new System.Random();
        GUIStyle big, mid, small, huge; Texture2D white;

        void Awake()
        {
            Instance = this; ArenaSetup.Pending = false;
            centre = new Vector3(ArenaSetup.Site.centre.x, 0, ArenaSetup.Site.centre.y); radius = ArenaSetup.Site.Radius(ArenaSetup.Format);
            Actor.Shield = (victim, from) => byActor.TryGetValue(victim, out var a) && byActor.TryGetValue(from, out var b) && a.team == b.team;   // no friendly fire
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Actor.Shield = null; navHandle.Remove(); if (navData) Destroy(navData);
        }

        IEnumerator Start()
        {
            var gb = GameBootstrap.Instance;
            while (gb == null || gb.Player == null) { yield return null; gb = GameBootstrap.Instance; }
            pc = gb.Player; me = pc.GetComponent<Actor>();
            pc.InputLocked = true;
            // stand on the nearest footway to the arena centre so the city streams in around it
            var start = NearestFootway(centre); pc.Teleport(start + Vector3.up * .3f, 0); gb.City.focus = pc.transform;
            float until = Time.time + 30;
            while (Time.time < until && (!gb.City.InitialAreaReady || !GroundAround())) { prepStatus = "Loading the arena…"; yield return null; }
            yield return new WaitForSeconds(.5f);
            prepStatus = "Mapping the streets…";
            yield return Bake();
            prepStatus = "Ready";
            ChooseSpawns();
            BuildRing();
            SeatTeams();
            phase = Phase.Countdown; countdownEnd = Time.time + 3.5f;
            Sfx.Ui(660);
        }

        bool GroundAround()
        {
            var city = CityStreamer.Instance; if (!city) return false;
            if (!city.HasGroundNear(centre)) return false;
            for (int i = 0; i < 8; i++) { var p = centre + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * radius * .8f; if (!city.HasGroundNear(p)) return false; }
            return true;
        }

        static Vector3 NearestFootway(Vector3 near)
        {
            var w = WorldData.Load(); float best = 1e12f; var at = near;
            if (w.paths != null) foreach (var path in w.paths) for (int i = 0; i < path.pts.Length; i += 2) { float dx = path.pts[i] - near.x, dz = path.pts[i + 1] - near.z, d = dx * dx + dz * dz; if (d < best) { best = d; at = new Vector3(path.pts[i], 0.3f, path.pts[i + 1]); } }
            return at;
        }

        // Street-level NavMesh over the arena only: the city's colliders, minus anything that moves or is a person.
        IEnumerator Bake()
        {
            var bounds = new Bounds(centre + Vector3.up * 6, new Vector3(radius * 2 + 30, 34, radius * 2 + 30));
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(bounds, WorldMask, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            sources.RemoveAll(s => s.component == null || s.component.GetComponentInParent<Actor>() || s.component.GetComponentInParent<Rigidbody>() ||
                s.component.GetComponentInParent<CharacterController>() || s.component.GetComponentInParent<NavMeshAgent>());
            var settings = NavMesh.GetSettingsByIndex(0);
            settings.agentRadius = .32f; settings.agentHeight = 1.8f; settings.agentClimb = .45f; settings.agentSlope = 40;
            settings.overrideVoxelSize = true; settings.voxelSize = .16f; settings.overrideTileSize = true; settings.tileSize = 128;
            navData = new NavMeshData(settings.agentTypeID); navHandle = NavMesh.AddNavMeshData(navData);
            bake = NavMeshBuilder.UpdateNavMeshDataAsync(navData, settings, sources, bounds);
            while (!bake.isDone) { prepStatus = $"Mapping the streets… {Mathf.RoundToInt(bake.progress * 100)}%"; yield return null; }
        }

        // Two spawns on opposite sides of the centre, both on the NavMesh and joined by a walkable route.
        void ChooseSpawns()
        {
            float bestScore = -1; spawn[0] = spawn[1] = centre; var path = new NavMeshPath();
            for (int a = 0; a < 12; a++)
            {
                var dir = Quaternion.Euler(0, a * 30 + 7, 0) * Vector3.forward;
                if (!NavMesh.SamplePosition(centre + dir * radius * .62f, out var h0, 10, NavMesh.AllAreas)) continue;
                if (!NavMesh.SamplePosition(centre - dir * radius * .62f, out var h1, 10, NavMesh.AllAreas)) continue;
                if (h0.position.y > centre.y + 4 || h1.position.y > centre.y + 4) continue;   // street level, not a rooftop
                if (!NavMesh.CalculatePath(h0.position, h1.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                float s = Vector3.Distance(h0.position, h1.position);
                if (s > bestScore) { bestScore = s; spawn[0] = h0.position; spawn[1] = h1.position; }
            }
            if (bestScore < 0 && NavMesh.SamplePosition(centre, out var c, 30, NavMesh.AllAreas)) spawn[0] = spawn[1] = c.position;
        }

        Vector3 SpawnSpot(int team, int index)
        {
            var baseAt = spawn[team];
            for (int i = 0; i < 10; i++)
            {
                var p = baseAt + Quaternion.Euler(0, index * 47 + i * 31, 0) * Vector3.forward * (2 + index * 1.4f + i * .7f);
                if (NavMesh.SamplePosition(p, out var h, 3, NavMesh.AllAreas) && Mathf.Abs(h.position.y - baseAt.y) < 2.5f) return h.position;
            }
            return baseAt;
        }
        float FacingCentre(Vector3 p) { var d = centre - p; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        public bool Inside(Vector3 p, float margin = 0) { var d = p - centre; d.y = 0; return d.magnitude <= radius - margin; }

        public Vector3 RoamPoint(int team)
        {
            for (int i = 0; i < 6; i++)
            {
                var r = Random.insideUnitCircle * radius * .75f; var p = centre + new Vector3(r.x, 0, r.y);
                if (NavMesh.SamplePosition(p, out var h, 6, NavMesh.AllAreas) && h.position.y < centre.y + 4) return h.position;
            }
            return spawn[1 - team];
        }

        public bool Protected(Slot s) => phase != Phase.Live || s.respawnAt < 0 && Time.time < s.shieldUntil || s.actor == null || s.actor.dead;

        // ---------- teams ----------
        void SeatTeams()
        {
            int size = (int)ArenaSetup.Format;
            var home = ArenaSetup.Lineup(ArenaSetup.Home, size, true, rnd, null, ArenaSetup.Away.faction);
            var away = ArenaSetup.Lineup(ArenaSetup.Away, size, false, rnd, home, ArenaSetup.Home.faction);
            var parent = new GameObject("Arena fighters").transform;
            for (int t = 0; t < 2; t++)
            {
                var ids = t == 0 ? home : away; var pick = t == 0 ? ArenaSetup.Home : ArenaSetup.Away;
                for (int i = 0; i < ids.Count; i++)
                {
                    var s = new Slot { team = t, index = i, character = ids[i], kind = t == 0 && i == 0 ? SeatKind.LocalHuman : SeatKind.Bot };
                    string faction = pick.Mixed ? CharacterCatalog.Instance?.Get(ids[i])?.faction ?? Factions.Rogue : pick.faction;
                    var at = SpawnSpot(t, i);
                    if (s.kind == SeatKind.LocalHuman)
                    {
                        s.actor = me; s.character = GameBootstrap.Instance.CharacterId; mine = s;
                        me.faction = faction; me.invincible = false; me.maxHealth = me.health = ArenaSetup.GodTier(s.character) ? 300 : 100;
                        pc.Teleport(at + Vector3.up * .2f, FacingCentre(at)); Refill();
                    }
                    else
                    {
                        var bot = ArenaBot.Spawn(s, at + Vector3.up * .05f, FacingCentre(at), parent, faction);
                        if (!bot) continue;
                        var slot = s; bot.actor.onDied = from => SlotDied(slot, from);
                    }
                    s.shieldUntil = Time.time + 6;
                    Slots.Add(s); if (s.actor) byActor[s.actor] = s;
                }
            }
        }

        void Refill()
        {
            var w = pc.GetComponent<PlayerWeapons>(); if (!w) return;
            for (int i = 0; i < PlayerWeapons.Defs.Length; i++) { w.owned[i] = true; w.ammo[i] = PlayerWeapons.Defs[i].mag; w.reserve[i] = PlayerWeapons.Defs[i].mag * 5; }
            if (w.Current == 0) w.Select(3);
        }

        public void PlayerDied(Actor by) { if (mine != null) SlotDied(mine, by); }

        void SlotDied(Slot s, Actor by)
        {
            if (phase != Phase.Live && phase != Phase.Countdown) return;
            s.deaths++; s.respawnAt = Time.time + 4;
            if (s.bot) s.bot.Died();
            if (s.kind == SeatKind.LocalHuman) { pc.InputLocked = true; GameState.ShowBanner("ELIMINATED · back in 4", 3.5f); }
            byActor.TryGetValue(by ? by : s.actor, out var killer);
            bool head = Time.time - Actor.LastHeadshot < .05f;
            if (killer != null && killer != s && killer.team != s.team)
            {
                killer.kills++; score[killer.team]++;
                feed.Add(($"{killer.Name}  {(head ? "⊕ HEADSHOT" : "×")}  {s.Name}", TeamColour(killer.team), TeamColour(s.team), Time.time));
                if (killer.kind == SeatKind.LocalHuman) Sfx.Ui(head ? 1320 : 990);
                if (score[killer.team] >= ArenaSetup.ScoreLimit) End();
            }
            else feed.Add(($"{s.Name} went down", TeamColour(s.team), TeamColour(s.team), Time.time));
            if (feed.Count > 6) feed.RemoveAt(0);
        }

        void Respawn(Slot s)
        {
            s.respawnAt = -1; s.shieldUntil = Time.time + 2;
            var at = SpawnSpot(s.team, s.index);
            if (s.kind == SeatKind.LocalHuman)
            {
                me.Setup(s.character, me.faction, ArenaSetup.GodTier(s.character) ? 300 : 100); me.isPlayer = true; me.invincible = false;
                if (pc.animator) pc.animator.enabled = true;
                pc.Teleport(at + Vector3.up * .2f, FacingCentre(at)); pc.InputLocked = false; Refill();
            }
            else if (s.bot) s.bot.Respawn(at + Vector3.up * .05f, FacingCentre(at));
        }

        void End()
        {
            if (phase == Phase.Results) return;
            phase = Phase.Results;
            winner = score[0] == score[1] ? "DRAW" : score[0] > score[1] ? (mine != null ? "VICTORY" : "TEAM 1 WINS") : "DEFEAT";
            pc.InputLocked = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            Sfx.Ui(winner == "VICTORY" ? 1180 : 420);
        }

        void Update()
        {
            if (!pc) return;
            if (phase == Phase.Countdown)
            {
                pc.InputLocked = true;
                if (Time.time >= countdownEnd) { phase = Phase.Live; endsAt = Time.time + ArenaSetup.TimeLimit; pc.InputLocked = false; GameState.ShowBanner("FIGHT", 1.2f); }
                return;
            }
            if (phase != Phase.Live) { if (phase == Phase.Results) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } return; }
            if (Time.time >= endsAt) { End(); return; }
            foreach (var s in Slots) if (s.respawnAt > 0 && Time.time >= s.respawnAt) Respawn(s);
            // the ring: a warning, then it burns; far outside you are put back in
            if (me && !me.dead)
            {
                var d = pc.transform.position - centre; d.y = 0;
                if (d.magnitude > radius)
                {
                    if (outsideSince < 0) outsideSince = Time.time;
                    GameState.Prompt = "OUT OF THE ARENA · get back inside the ring";
                    if (Time.time - outsideSince > 3 && Time.time > nextBurn) { nextBurn = Time.time + .5f; me.Damage(8, null); }
                    if (d.magnitude > radius + 40) { var at = SpawnSpot(mine.team, mine.index); pc.Teleport(at + Vector3.up * .2f, FacingCentre(at)); }
                }
                else if (outsideSince >= 0) { outsideSince = -1; if (GameState.Prompt.StartsWith("OUT OF THE ARENA")) GameState.Prompt = ""; }
            }
        }

        Color TeamColour(int t) => ArenaSetup.SideColour(t == 0 ? ArenaSetup.Home : ArenaSetup.Away, t);
        string TeamName(int t) => ArenaSetup.SideName(t == 0 ? ArenaSetup.Home : ArenaSetup.Away);

        // ---------- the ring ----------
        void BuildRing()
        {
            var a = WorldAssets.Instance; ring = new GameObject("Arena ring").transform;
            if (!a || !a.cube) return;
            var glow = a.neonCyan ? a.neonCyan : a.metalDark;
            int n = Mathf.CeilToInt(2 * Mathf.PI * radius / 9f);
            for (int i = 0; i < n; i++)
            {
                var p = centre + Quaternion.Euler(0, i * 360f / n, 0) * Vector3.forward * radius;
                float y = Physics.Raycast(new Vector3(p.x, 40, p.z), Vector3.down, out var hit, 60, WorldMask, QueryTriggerInteraction.Ignore) ? hit.point.y : centre.y;
                var post = new GameObject("Ring post"); post.transform.SetParent(ring, false);
                post.transform.position = new Vector3(p.x, y + 2.2f, p.z); post.transform.localScale = new Vector3(.18f, 4.4f, .18f);
                post.AddComponent<MeshFilter>().sharedMesh = a.cube; var r = post.AddComponent<MeshRenderer>(); r.sharedMaterial = glow;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // ---------- HUD ----------
        void OnGUI()
        {
            if (big == null)
            {
                white = Texture2D.whiteTexture;
                huge = new GUIStyle(GUI.skin.label) { fontSize = 72, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; huge.normal.textColor = Color.white;
                big = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; big.normal.textColor = Color.white;
                mid = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold }; mid.normal.textColor = Color.white;
                small = new GUIStyle(GUI.skin.label) { fontSize = 15 }; small.normal.textColor = new Color(.85f, .92f, 1f);
            }
            float k = Screen.height / 900f; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k, H = 900;
            if (phase == Phase.Preparing)
            {
                GUI.color = new Color(0, 0, 0, .82f); GUI.DrawTexture(new Rect(0, 0, W, H), white); GUI.color = Color.white;
                GUI.Label(new Rect(0, H / 2 - 120, W, 80), ArenaSetup.Site.name.ToUpper(), huge);
                GUI.Label(new Rect(0, H / 2 - 40, W, 40), $"{FormatName()}  ·  {TeamName(0)}  vs  {TeamName(1)}", big);
                GUI.Label(new Rect(0, H / 2 + 20, W, 30), prepStatus, new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 18 });
                return;
            }
            // score bar
            float cw = 460, x0 = W / 2 - cw / 2;
            GUI.color = new Color(0, 0, 0, .6f); GUI.DrawTexture(new Rect(x0, 12, cw, 58), white);
            GUI.color = TeamColour(0); GUI.DrawTexture(new Rect(x0, 12, 6, 58), white); GUI.color = TeamColour(1); GUI.DrawTexture(new Rect(x0 + cw - 6, 12, 6, 58), white); GUI.color = Color.white;
            GUI.Label(new Rect(x0 + 10, 12, 150, 34), score[0].ToString(), new GUIStyle(big) { alignment = TextAnchor.MiddleLeft, fontSize = 34 });
            GUI.Label(new Rect(x0 + cw - 160, 12, 150, 34), score[1].ToString(), new GUIStyle(big) { alignment = TextAnchor.MiddleRight, fontSize = 34 });
            float left = phase == Phase.Live ? Mathf.Max(0, endsAt - Time.time) : ArenaSetup.TimeLimit;
            GUI.Label(new Rect(x0, 12, cw, 34), $"{(int)left / 60}:{(int)left % 60:00}", big);
            GUI.Label(new Rect(x0 + 10, 44, cw - 20, 24), $"{TeamName(0)}   ·   first to {ArenaSetup.ScoreLimit}   ·   {TeamName(1)}", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            // kill feed
            for (int i = 0; i < feed.Count; i++)
            {
                var f = feed[i]; float age = Time.time - f.at; if (age > 7) continue;
                GUI.color = new Color(0, 0, 0, .55f); GUI.DrawTexture(new Rect(W - 420, 90 + i * 30, 400, 26), white);
                GUI.color = f.a; GUI.DrawTexture(new Rect(W - 420, 90 + i * 30, 4, 26), white); GUI.color = Color.white;
                GUI.Label(new Rect(W - 410, 90 + i * 30, 390, 26), f.text, small);
            }
            if (phase == Phase.Countdown) { int c = Mathf.CeilToInt(countdownEnd - Time.time); GUI.Label(new Rect(0, H / 2 - 120, W, 120), c > 0 ? c.ToString() : "FIGHT", huge); }
            if (mine != null && mine.respawnAt > 0 && phase == Phase.Live) GUI.Label(new Rect(0, H / 2 + 60, W, 40), $"Respawning in {Mathf.CeilToInt(mine.respawnAt - Time.time)}", big);
            if (phase == Phase.Live && mine != null && mine.respawnAt < 0 && Time.time < mine.shieldUntil) GUI.Label(new Rect(0, H - 140, W, 26), "SPAWN SHIELD", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            bool tab = Keyboard.current != null && Keyboard.current.tabKey.isPressed;
            if (tab || phase == Phase.Results) Scoreboard(W, H);
        }

        string FormatName() => ArenaSetup.Format == ArenaFormat.OneVsOne ? "1 v 1" : ArenaSetup.Format == ArenaFormat.TwoVsTwo ? "2 v 2" : "4 v 4";

        void Scoreboard(float W, float H)
        {
            float bw = 820, bh = 140 + Slots.Count * 34, bx = W / 2 - bw / 2, by = 150;
            GUI.color = new Color(0, 0, 0, .82f); GUI.DrawTexture(new Rect(bx, by, bw, bh + (phase == Phase.Results ? 70 : 0)), white); GUI.color = Color.white;
            GUI.Label(new Rect(bx, by + 10, bw, 50), phase == Phase.Results ? winner : $"{ArenaSetup.Site.name.ToUpper()} · {FormatName()}", big);
            float y = by + 70;
            for (int t = 0; t < 2; t++)
            {
                GUI.color = TeamColour(t); GUI.Label(new Rect(bx + 24, y, 400, 26), $"{TeamName(t)}   {score[t]}", mid); GUI.color = Color.white;
                GUI.Label(new Rect(bx + bw - 200, y, 180, 26), "K      D", new GUIStyle(small) { alignment = TextAnchor.MiddleRight }); y += 28;
                foreach (var s in Slots.Where(s => s.team == t).OrderByDescending(s => s.kills))
                {
                    var style = s.kind == SeatKind.LocalHuman ? mid : small;
                    GUI.Label(new Rect(bx + 40, y, 500, 24), s.Name + (s.kind == SeatKind.LocalHuman ? "  (you)" : s.kind == SeatKind.Bot ? "  · bot" : ""), style);
                    GUI.Label(new Rect(bx + bw - 200, y, 180, 24), $"{s.kills,2}     {s.deaths,2}", new GUIStyle(style) { alignment = TextAnchor.MiddleRight });
                    y += 24;
                }
                y += 10;
            }
            if (phase != Phase.Results) return;
            if (GUI.Button(new Rect(bx + bw / 2 - 250, by + bh + 8, 240, 48), "REMATCH")) Rematch();
            if (GUI.Button(new Rect(bx + bw / 2 + 10, by + bh + 8, 240, 48), "MAIN MENU")) Story.MainMenu.BackToMenu();
        }

        public static void Rematch()
        {
            ArenaSetup.Pending = true; Session.Started = true; Time.timeScale = 1;
            UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }

        // Test hooks (editor bridge)
        public string Status => $"{phase} {ArenaSetup.Site.id} {FormatName()} score {score[0]}-{score[1]} slots {Slots.Count} alive {Slots.Count(s => s.actor && !s.actor.dead)} " +
            $"bots on navmesh {Slots.Count(s => s.bot && s.bot.GetComponent<NavMeshAgent>().isOnNavMesh)} spawn {spawn[0]} / {spawn[1]} {prepStatus}";
        public void TestEnd() => End();
    }
}
