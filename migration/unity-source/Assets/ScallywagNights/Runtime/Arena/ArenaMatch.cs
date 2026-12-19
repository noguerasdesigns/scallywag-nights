// One arena match over a whole district (all of Brickell or all of Downtown), 1v1, 2v2 or 4v4.
//   Territory        flags appear at random street spots across the district every match (3 / 4 / 5 by format). Stand
//                    at a flag to capture it; enemies at the flag stall it. Each team's control clock runs at the
//                    number of flags it holds; first to 10:00 of control wins (or the most control after 30 min).
//   Team deathmatch  first team to the kill limit, or the most kills when the clock runs out.
// Phases:
//   Preparing  every block of the district is streamed in and kept loaded with its colliders, the street-level NavMesh
//              is baked over the whole district, then spawns and flags are placed on reachable streets.
//   Countdown  3, 2, 1: everyone frozen at their spawn.
//   Live       respawns after 5 s at the spawn point furthest from enemies, near your own flags; 2 s spawn shield.
//   Results    scoreboard, then Rematch or Main menu.
// The district's edge is lit with posts; leaving it hurts. Police heat is off for the whole match (snitch raids only).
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
    public sealed class ArenaFlag
    {
        public int id; public Vector3 pos; public int owner = -1; public float progress; public bool contested; public int[] present = new int[2];
        public string Letter => ((char)('A' + id)).ToString();
        public Transform root; public Renderer cloth, beacon; public Renderer[] marks; public Material mat, beamMat;
    }

    public sealed class ArenaMatch : MonoBehaviour
    {
        public enum Phase { Preparing, Countdown, Live, Results }
        public static ArenaMatch Instance { get; private set; }
        public static bool Active => Instance != null;
        public static bool Blocking => Instance != null && (Instance.phase == Phase.Preparing || Instance.phase == Phase.Results);
        public const int WorldMask = PlayerCamera.WorldMask;
        public const float FlagRadius = 12f, RespawnDelay = 5f;

        public Phase phase { get; private set; } = Phase.Preparing;
        public bool Live => phase == Phase.Live;
        public bool Territory => ArenaSetup.Mode == ArenaMode.Territory;
        public readonly List<Slot> Slots = new List<Slot>();
        public readonly List<ArenaFlag> Flags = new List<ArenaFlag>();
        public readonly List<Vector3> Spawns = new List<Vector3>();
        readonly int[] score = new int[2]; readonly float[] control = new float[2]; readonly int[] home = new int[2];
        readonly Dictionary<Actor, Slot> byActor = new Dictionary<Actor, Slot>();
        readonly List<(string text, Color a, Color b, float at)> feed = new List<(string, Color, Color, float)>();
        float[] ring; Vector2 bbMin, bbMax; float area; Vector3 anchor; readonly List<Vector3> street = new List<Vector3>();
        float countdownEnd, startedAt, endsAt, outsideSince = -1, nextBurn, nextCount;
        string prepStatus = "Loading the city…", winner = "";
        NavMeshData navData; NavMeshDataInstance navHandle; AsyncOperation bake; public float loadSeconds, bakeSeconds;
        PlayerController pc; Actor me; Slot mine; Transform props;
        readonly System.Random rnd = new System.Random();
        GUIStyle big, mid, small, huge, tag; Texture2D white, mapTex; bool bigMap;

        void Awake()
        {
            Instance = this; ArenaSetup.Pending = false;
            ring = ArenaSetup.Site.Ring;
            Actor.Shield = (victim, from) => byActor.TryGetValue(victim, out var a) && byActor.TryGetValue(from, out var b) && a.team == b.team;   // no friendly fire
            if (ring == null) { Debug.LogError($"[arena] no territory ring for zone {ArenaSetup.Site.zone}"); return; }
            int n = ring.Length / 2; bbMin = new Vector2(1e9f, 1e9f); bbMax = -bbMin;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                var p = new Vector2(ring[i * 2], ring[i * 2 + 1]); bbMin = Vector2.Min(bbMin, p); bbMax = Vector2.Max(bbMax, p);
                area += ring[j * 2] * ring[i * 2 + 1] - ring[i * 2] * ring[j * 2 + 1];
            }
            area = Mathf.Abs(area) * .5f;
            // keep every block of the district (and a strip around its edge) loaded with colliders for the whole match
            CityStreamer.Pin = (x, z) => WorldData.InRing(ring, x, z) || EdgeDistance(x, z) < 60;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            CityStreamer.Pin = null; Actor.Shield = null; navHandle.Remove(); if (navData) Destroy(navData);
            foreach (var f in Flags) { if (f.mat) Destroy(f.mat); if (f.beamMat) Destroy(f.beamMat); }
            if (mapTex) Destroy(mapTex);
        }

        // ---------- the district ----------
        public float EdgeDistance(float x, float z)
        {
            float best = float.MaxValue; int n = ring.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float ax = ring[j * 2], az = ring[j * 2 + 1], bx = ring[i * 2], bz = ring[i * 2 + 1], dx = bx - ax, dz = bz - az;
                float t = Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / Mathf.Max(1e-4f, dx * dx + dz * dz));
                float ex = ax + dx * t - x, ez = az + dz * t - z, d = ex * ex + ez * ez; if (d < best) best = d;
            }
            return Mathf.Sqrt(best);
        }
        public bool Inside(Vector3 p, float margin = 0) => ring != null && WorldData.InRing(ring, p.x, p.z) && (margin <= 0 || EdgeDistance(p.x, p.z) >= margin);

        IEnumerator Start()
        {
            var gb = GameBootstrap.Instance;
            while (gb == null || gb.Player == null) { yield return null; gb = GameBootstrap.Instance; }
            pc = gb.Player; me = pc.GetComponent<Actor>();
            pc.InputLocked = true;
            if (ring == null) { prepStatus = "This district has no boundary data"; yield break; }
            CollectStreets();
            pc.Teleport(anchor + Vector3.up * .3f, 0); gb.City.focus = pc.transform;
            // every block of the district streams in
            float t0 = Time.realtimeSinceStartup, until = Time.time + 150;
            var city = CityStreamer.Instance;
            while (Time.time < until && (city == null || city.PinnedTotal == 0 || city.PinnedReady < city.PinnedTotal))
            {
                city = CityStreamer.Instance;
                prepStatus = city && city.PinnedTotal > 0 ? $"Loading {ArenaSetup.Site.name}… {city.PinnedReady}/{city.PinnedTotal} blocks" : $"Loading {ArenaSetup.Site.name}…";
                yield return null;
            }
            yield return new WaitForSeconds(.5f);
            loadSeconds = Time.realtimeSinceStartup - t0; t0 = Time.realtimeSinceStartup;
            prepStatus = "Mapping the streets…";
            yield return Bake();
            bakeSeconds = Time.realtimeSinceStartup - t0;
            prepStatus = "Placing spawns and flags…"; yield return null;
            if (NavMesh.SamplePosition(anchor, out var ah, 15, NavMesh.AllAreas)) anchor = ah.position;
            PlaceSpawns();
            if (Territory) PlaceFlags();
            BuildBoundary(); BuildMap();
            SeatTeams();
            phase = Phase.Countdown; countdownEnd = Time.time + 3.5f;
            Debug.Log($"[arena] {ArenaSetup.Site.id} ready: load {loadSeconds:0.0}s bake {bakeSeconds:0.0}s, {Spawns.Count} spawns, {Flags.Count} flags");
            Sfx.Ui(660);
        }

        // Footway points inside the district, away from its edge; the anchor is the one nearest the district's middle.
        void CollectStreets()
        {
            var w = WorldData.Load(); var mid = (bbMin + bbMax) * .5f; float best = float.MaxValue; anchor = new Vector3(mid.x, .3f, mid.y);
            Vector2 cen = Vector2.zero; int n = ring.Length / 2; for (int i = 0; i < n; i++) cen += new Vector2(ring[i * 2], ring[i * 2 + 1]); cen /= n;
            if (w.paths != null) foreach (var path in w.paths) for (int i = 0; i < path.pts.Length; i += 2)
            {
                float x = path.pts[i], z = path.pts[i + 1];
                if (!WorldData.InRing(ring, x, z) || EdgeDistance(x, z) < 20) continue;
                var p = new Vector3(x, .3f, z); street.Add(p);
                float d = (new Vector2(x, z) - cen).sqrMagnitude; if (d < best) { best = d; anchor = p; }
            }
        }

        // Street-level NavMesh over the whole district: the city's colliders, minus anything that moves or is a person.
        IEnumerator Bake()
        {
            var size = bbMax - bbMin + Vector2.one * 30; var c = (bbMin + bbMax) * .5f;
            var bounds = new Bounds(new Vector3(c.x, 6, c.y), new Vector3(size.x, 34, size.y));
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(bounds, WorldMask, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            sources.RemoveAll(s => s.component == null || s.component.GetComponentInParent<Actor>() || s.component.GetComponentInParent<Rigidbody>() ||
                s.component.GetComponentInParent<CharacterController>() || s.component.GetComponentInParent<NavMeshAgent>());
            var settings = NavMesh.GetSettingsByIndex(0);
            settings.agentRadius = .32f; settings.agentHeight = 1.8f; settings.agentClimb = .45f; settings.agentSlope = 40;
            settings.overrideVoxelSize = true; settings.voxelSize = .22f; settings.overrideTileSize = true; settings.tileSize = 256;
            navData = new NavMeshData(settings.agentTypeID); navHandle = NavMesh.AddNavMeshData(navData);
            bake = NavMeshBuilder.UpdateNavMeshDataAsync(navData, settings, sources, bounds);
            while (!bake.isDone) { prepStatus = $"Mapping the streets of {ArenaSetup.Site.name}… {Mathf.RoundToInt(bake.progress * 100)}%"; yield return null; }
        }

        // A street point on the NavMesh at ground level, reachable from the district's middle.
        bool Usable(Vector3 p, out Vector3 at, NavMeshPath path, bool reach = true)
        {
            at = p;
            if (!NavMesh.SamplePosition(p, out var h, 3, NavMesh.AllAreas) || h.position.y > 4 || h.position.y < -3) return false;
            if (reach && !NavMesh.CalculatePath(anchor, h.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            at = h.position; return true;
        }

        // Points spread over the district by picking random streets that keep a minimum gap, shrinking the gap until
        // enough fit. `avoid` keeps them clear of other points (spawns stay off the flags).
        List<Vector3> Spread(int count, float gap, float edge, IList<Vector3> avoid, float avoidGap)
        {
            var path = new NavMeshPath(); var got = new List<Vector3>();
            var order = street.OrderBy(_ => rnd.Next()).ToList();
            for (int round = 0; round < 7 && got.Count < count; round++, gap *= .8f)
            {
                bool reach = round < 6;   // last resort: any street on the NavMesh
                int tries = 0;
                foreach (var p in order)
                {
                    if (got.Count >= count || tries > 500) break;
                    if (EdgeDistance(p.x, p.z) < edge) continue;
                    if (got.Any(q => (q - p).sqrMagnitude < gap * gap)) continue;
                    if (avoid != null && avoid.Any(q => (q - p).sqrMagnitude < avoidGap * avoidGap)) continue;
                    tries++;
                    if (Usable(p, out var at, path, reach)) got.Add(at);
                }
            }
            return got;
        }

        void PlaceFlags()
        {
            int k = ArenaSetup.FlagCount; float gap = Mathf.Clamp(Mathf.Sqrt(area / k) * .75f, 180, 420);
            var pts = Spread(k, gap, 45, null, 0);
            props = props ? props : new GameObject("Arena props").transform;
            for (int i = 0; i < pts.Count; i++) { var f = new ArenaFlag { id = i, pos = pts[i] }; BuildFlag(f); Flags.Add(f); }
        }

        void PlaceSpawns()
        {
            Spawns.AddRange(Spread(14, Mathf.Clamp(Mathf.Sqrt(area / 14) * .8f, 120, 300), 25, null, 0));
            if (Spawns.Count == 0) Spawns.Add(anchor);
            // the two home spawns: the pair furthest apart
            float best = -1;
            for (int a = 0; a < Spawns.Count; a++) for (int b = a + 1; b < Spawns.Count; b++)
            { float d = (Spawns[a] - Spawns[b]).sqrMagnitude; if (d > best) { best = d; home[0] = a; home[1] = b; } }
        }

        // Respawn point for a team: never within 80 m of a living enemy, then the one closest to the team's own flags
        // (Territory) or teammates (deathmatch); the team's home spawn when it has neither.
        Vector3 ChooseSpawn(Slot s)
        {
            var enemies = Slots.Where(o => o.team != s.team && o.actor && !o.actor.dead && o.respawnAt < 0).Select(o => o.actor.transform.position).ToList();
            var friends = Territory ? Flags.Where(f => f.owner == s.team).Select(f => f.pos).ToList()
                                    : Slots.Where(o => o != s && o.team == s.team && o.actor && !o.actor.dead && o.respawnAt < 0).Select(o => o.actor.transform.position).ToList();
            if (friends.Count == 0) friends.Add(Spawns[home[s.team]]);
            int pick = -1; float bestScore = float.MaxValue, safest = -1; int safestAt = 0;
            for (int i = 0; i < Spawns.Count; i++)
            {
                var p = Spawns[i];
                float dEnemy = enemies.Count == 0 ? 1e6f : enemies.Min(e => (e - p).magnitude);
                if (dEnemy > safest) { safest = dEnemy; safestAt = i; }
                if (dEnemy < 80) continue;
                if (Territory && Flags.Any(f => (f.pos - p).sqrMagnitude < 30 * 30)) continue;
                float sc = friends.Min(q => (q - p).magnitude) + (float)rnd.NextDouble() * 60;
                if (sc < bestScore) { bestScore = sc; pick = i; }
            }
            return Spawns[pick >= 0 ? pick : safestAt];
        }

        Vector3 Around(Vector3 baseAt, int index)
        {
            for (int i = 0; i < 10; i++)
            {
                var p = baseAt + Quaternion.Euler(0, index * 47 + i * 31, 0) * Vector3.forward * (2 + index * 1.4f + i * .7f);
                if (NavMesh.SamplePosition(p, out var h, 3, NavMesh.AllAreas) && Mathf.Abs(h.position.y - baseAt.y) < 2.5f) return h.position;
            }
            return baseAt;
        }
        float Facing(Vector3 p, int team)
        {
            Vector3 to = Territory && Flags.Count > 0 ? Flags.OrderBy(f => (f.pos - p).sqrMagnitude).First().pos : Spawns[home[1 - team]];
            var d = to - p; return d.sqrMagnitude < 1 ? 0 : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        public int TeamOf(Actor a) => a && byActor.TryGetValue(a, out var s) ? s.team : -1;

        public Vector3 RoamPoint(int team)
        {
            for (int i = 0; i < 6; i++)
            {
                var p = street[rnd.Next(street.Count)];
                if (NavMesh.SamplePosition(p, out var h, 4, NavMesh.AllAreas) && h.position.y < 4) return h.position;
            }
            return Spawns[home[1 - team]];
        }

        // Where a bot should go in Territory: mostly the nearest flag its team doesn't hold (spreading out so the whole
        // team isn't on one flag), sometimes back to defend one of its own that is being taken.
        public ArenaFlag ObjectiveFor(Slot s, Vector3 from)
        {
            if (Flags.Count == 0) return null;
            var threatened = Flags.Where(f => f.owner == s.team && (f.present[1 - s.team] > 0 || f.contested)).ToList();
            if (threatened.Count > 0 && rnd.NextDouble() < .45) return threatened.OrderBy(f => (f.pos - from).sqrMagnitude).First();
            var wanted = Flags.Where(f => f.owner != s.team).ToList();
            if (wanted.Count == 0) return Flags[rnd.Next(Flags.Count)];   // holding everything: guard one
            return wanted.OrderBy(f => (f.pos - from).magnitude + 220 * Slots.Count(o => o != s && o.team == s.team && o.objective == f.id) + (float)rnd.NextDouble() * 120).First();
        }

        public Actor NearestEnemy(Slot s, Vector3 from)
        {
            Actor best = null; float bd = float.MaxValue;
            foreach (var o in Slots) { if (o.team == s.team || !o.actor || o.actor.dead || o.respawnAt >= 0) continue; float d = (o.actor.transform.position - from).sqrMagnitude; if (d < bd) { bd = d; best = o.actor; } }
            return best;
        }

        public bool Protected(Slot s) => phase != Phase.Live || s.respawnAt < 0 && Time.time < s.shieldUntil || s.actor == null || s.actor.dead;

        // ---------- teams ----------
        void SeatTeams()
        {
            int size = (int)ArenaSetup.Format;
            var homeIds = ArenaSetup.Lineup(ArenaSetup.Home, size, true, rnd, null, ArenaSetup.Away.faction);
            var awayIds = ArenaSetup.Lineup(ArenaSetup.Away, size, false, rnd, homeIds, ArenaSetup.Home.faction);
            var parent = new GameObject("Arena fighters").transform;
            for (int t = 0; t < 2; t++)
            {
                var ids = t == 0 ? homeIds : awayIds; var pick = t == 0 ? ArenaSetup.Home : ArenaSetup.Away;
                for (int i = 0; i < ids.Count; i++)
                {
                    var s = new Slot { team = t, index = i, character = ids[i], kind = t == 0 && i == 0 ? SeatKind.LocalHuman : SeatKind.Bot };
                    s.cls = s.kind == SeatKind.LocalHuman ? ArenaSetup.PlayerClass : ArenaSetup.RandomClass(rnd);
                    string faction = pick.Mixed ? CharacterCatalog.Instance?.Get(ids[i])?.faction ?? Factions.Rogue : pick.faction;
                    var at = Around(Spawns[home[t]], i);
                    if (s.kind == SeatKind.LocalHuman)
                    {
                        s.actor = me; s.character = GameBootstrap.Instance.CharacterId; mine = s;
                        me.Setup(s.character, faction, 100); me.isPlayer = true;
                        pc.Teleport(at + Vector3.up * .2f, Facing(at, t)); Refill();
                    }
                    else
                    {
                        var bot = ArenaBot.Spawn(s, at + Vector3.up * .05f, Facing(at, t), parent, faction);
                        if (!bot) continue;
                        var slot = s; bot.actor.onDied = from => SlotDied(slot, from);
                    }
                    s.shieldUntil = Time.time + 6;
                    Slots.Add(s); if (s.actor) byActor[s.actor] = s;
                }
            }
        }

        // The player's class loadout, fresh at every spawn: only the class's weapons, full magazines and spares.
        void Refill()
        {
            var w = pc.GetComponent<PlayerWeapons>(); if (!w || mine == null) return; var c = mine.cls ?? ArenaSetup.PlayerClass;
            for (int i = 0; i < PlayerWeapons.Defs.Length; i++)
            {
                var d = PlayerWeapons.Defs[i]; w.owned[i] = i == 0 || System.Array.IndexOf(c.Weapons, i) >= 0;
                w.ammo[i] = w.owned[i] ? d.mag : 0; w.reserve[i] = !w.owned[i] ? 0 : d.rocket ? Mathf.Max(0, c.rockets - 1) : d.mag * 4;
            }
            w.grenades = c.grenades; w.bladeDamage = c.bladeDamage; me.maxArmor = me.armor = 50;
            if (c.health > 1) { me.maxHealth *= c.health; me.health = me.maxHealth; }
            w.Select(c.primary);
        }

        // What a fighter had on them goes on the ground where they fell.
        void DropGear(Slot s)
        {
            if (!s.actor) return; var at = s.actor.transform.position;
            if (NavMesh.SamplePosition(at, out var h, 2, NavMesh.AllAreas)) at = h.position;
            if (s.kind == SeatKind.LocalHuman)
            {
                var w = pc.GetComponent<PlayerWeapons>(); if (!w) return;
                var gear = new List<(int, int)>();
                for (int i = 1; i < PlayerWeapons.Defs.Length; i++) if (w.owned[i]) gear.Add((i, PlayerWeapons.Defs[i].melee ? 0 : w.ammo[i] + w.reserve[i]));
                LootBag.Drop(at, s.Name, gear, w.grenades); w.grenades = 0;
            }
            else if (s.bot) { LootBag.Drop(at, s.Name, s.bot.Gear(), s.bot.grenades); s.bot.grenades = 0; }
        }

        void Pickups()
        {
            for (int i = LootBag.All.Count - 1; i >= 0; i--)
            {
                var bag = LootBag.All[i]; if (!bag) continue; var p = bag.transform.position;
                if (mine != null && me && !me.dead && mine.respawnAt < 0 && Time.time > mine.shieldUntil - 1.5f && (pc.transform.position - p).sqrMagnitude < LootBag.Reach * LootBag.Reach)
                {
                    var got = bag.TakeAll(pc.GetComponent<PlayerWeapons>());
                    if (got != null) { GameState.ShowBanner($"TOOK {bag.owner.ToUpper()}'S GEAR · {got}", 2.5f); Sfx.Ui(1250); }
                    continue;
                }
                foreach (var s in Slots)   // bots help themselves to frags
                    if (s.bot && s.actor && !s.actor.dead && bag.grenades > 0 && (s.actor.transform.position - p).sqrMagnitude < LootBag.Reach * LootBag.Reach)
                    { int take = Mathf.Min(bag.grenades, 4 - s.bot.grenades); if (take > 0) { s.bot.grenades += take; bag.grenades -= take; } }
            }
        }

        public void PlayerDied(Actor by) { if (mine != null) SlotDied(mine, by); }

        void SlotDied(Slot s, Actor by)
        {
            if (phase != Phase.Live && phase != Phase.Countdown) return;
            s.deaths++; s.respawnAt = Time.time + RespawnDelay; DropGear(s);
            if (s.bot) s.bot.Died();
            if (s.kind == SeatKind.LocalHuman) { pc.InputLocked = true; GameState.ShowBanner($"ELIMINATED · back in {RespawnDelay:0}", RespawnDelay - .5f); }
            byActor.TryGetValue(by ? by : s.actor, out var killer);
            bool head = Time.time - Actor.LastHeadshot < .05f;
            if (killer != null && killer != s && killer.team != s.team)
            {
                killer.kills++; score[killer.team]++;
                Feed($"{killer.Name}  {(head ? "⊕ HEADSHOT" : "×")}  {s.Name}", TeamColour(killer.team), TeamColour(s.team));
                if (killer.kind == SeatKind.LocalHuman) Sfx.Ui(head ? 1320 : 990);
                if (!Territory && score[killer.team] >= ArenaSetup.ScoreLimit) End();
            }
            else Feed($"{s.Name} went down", TeamColour(s.team), TeamColour(s.team));
        }

        void Feed(string text, Color a, Color b) { feed.Add((text, a, b, Time.time)); if (feed.Count > 6) feed.RemoveAt(0); }

        void Respawn(Slot s)
        {
            s.respawnAt = -1; s.shieldUntil = Time.time + 2; s.objective = -1;
            var at = Around(ChooseSpawn(s), s.index);
            if (s.kind == SeatKind.LocalHuman)
            {
                me.Setup(s.character, me.faction, 100); me.isPlayer = true;
                if (pc.animator) pc.animator.enabled = true;
                pc.Teleport(at + Vector3.up * .2f, Facing(at, s.team)); pc.InputLocked = false; Refill();
            }
            else if (s.bot) s.bot.Respawn(at + Vector3.up * .05f, Facing(at, s.team));
        }

        void End()
        {
            if (phase == Phase.Results) return;
            phase = Phase.Results;
            float a = Territory ? control[0] : score[0], b = Territory ? control[1] : score[1];
            winner = Mathf.Approximately(a, b) ? "DRAW" : a > b ? (mine != null ? "VICTORY" : "TEAM 1 WINS") : "DEFEAT";
            pc.InputLocked = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            Sfx.Ui(winner == "VICTORY" ? 1180 : 420);
        }

        void Update()
        {
            if (!pc) return;
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame && phase != Phase.Preparing) bigMap = !bigMap;
            if (phase == Phase.Countdown)
            {
                pc.InputLocked = true;
                if (Time.time >= countdownEnd)
                {
                    phase = Phase.Live; startedAt = Time.time; endsAt = Time.time + (Territory ? ArenaSetup.TerritoryCap : ArenaSetup.TimeLimit); pc.InputLocked = false;
                    GameState.ShowBanner(Territory ? $"TAKE THE FLAGS · hold them for {ArenaSetup.HoldTarget / 60:0} minutes" : "FIGHT", 2.5f);
                }
                return;
            }
            if (phase != Phase.Live) { if (phase == Phase.Results) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } return; }
            if (Time.time >= endsAt) { End(); return; }
            foreach (var s in Slots) if (s.respawnAt > 0 && Time.time >= s.respawnAt) Respawn(s);
            if (Territory) UpdateFlags(Time.deltaTime);
            Pickups(); Boundary();
        }

        // ---------- flags ----------
        void UpdateFlags(float dt)
        {
            if (Time.time >= nextCount)
            {
                nextCount = Time.time + .2f;
                foreach (var f in Flags)
                {
                    f.present[0] = f.present[1] = 0;
                    foreach (var s in Slots)
                    {
                        if (!s.actor || s.actor.dead || s.respawnAt >= 0) continue;
                        var d = s.actor.transform.position - f.pos; if (Mathf.Abs(d.y) > 5) continue; d.y = 0;
                        if (d.sqrMagnitude < FlagRadius * FlagRadius) f.present[s.team]++;
                    }
                    f.contested = f.present[0] > 0 && f.present[1] > 0;
                }
            }
            foreach (var f in Flags)
            {
                int before = f.owner;
                if (f.contested) { }
                else if (f.present[0] > 0 || f.present[1] > 0)
                {
                    int t = f.present[0] > 0 ? 0 : 1, n = Mathf.Min(3, f.present[t]);
                    f.progress = Mathf.Clamp(f.progress + (t == 0 ? 1 : -1) * 10f * (1 + .5f * (n - 1)) * dt, -100, 100);   // 10 s to take a neutral flag alone
                }
                else f.progress = Mathf.MoveTowards(f.progress, f.owner == 0 ? 100 : f.owner == 1 ? -100 : 0, 4 * dt);
                if (f.progress >= 100) f.owner = 0; else if (f.progress <= -100) f.owner = 1;
                else if (f.owner == 0 && f.progress <= 0 || f.owner == 1 && f.progress >= 0) f.owner = -1;
                if (f.owner != before)
                {
                    if (f.owner >= 0) { Feed($"{TeamName(f.owner)} took flag {f.Letter}", TeamColour(f.owner), TeamColour(f.owner)); Sfx.Ui(f.owner == mine?.team ? 1040 : 380); }
                    else Feed($"Flag {f.Letter} neutralised", TeamColour(before), Color.white);
                    if (f.owner >= 0 && mine != null) GameState.ShowBanner(f.owner == mine.team ? $"FLAG {f.Letter} CAPTURED" : $"FLAG {f.Letter} LOST", 2);
                }
                PaintFlag(f);
            }
            for (int t = 0; t < 2; t++) control[t] += dt * Flags.Count(f => f.owner == t);
            if (control[0] >= ArenaSetup.HoldTarget || control[1] >= ArenaSetup.HoldTarget) End();
        }

        // Flags glow like the city's neon (HDRP Unlit, HDR colour about 5x): `strength` 1 is a neon sign.
        Material Glow(Color c, float strength)
        {
            var a = WorldAssets.Instance; var m = a && a.neonCyan ? new Material(a.neonCyan) : new Material(Shader.Find("HDRP/Unlit")); m.name = "Arena glow";
            m.SetColor("_UnlitColor", c * 5 * strength); return m;
        }

        GameObject Box(string name, Transform parent, Vector3 at, Vector3 scale, Material mat)
        {
            var a = WorldAssets.Instance; var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.transform.position = at; go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = a.cube; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return go;
        }

        // A flag: a pole with a coloured banner, a ring of ground markers at the capture radius and a tall beam of light
        // so it can be found from across the district.
        void BuildFlag(ArenaFlag f)
        {
            var a = WorldAssets.Instance; if (!a || !a.cube) return;
            f.root = new GameObject($"Flag {f.Letter}").transform; f.root.SetParent(props, false); f.root.position = f.pos;
            f.mat = Glow(Color.white, .8f); f.beamMat = Glow(Color.white, .35f);
            Box("Pole", f.root, f.pos + Vector3.up * 3.5f, new Vector3(.12f, 7, .12f), a.metalDark);
            f.cloth = Box("Banner", f.root, f.pos + new Vector3(.8f, 6.2f, 0), new Vector3(1.5f, 1f, .05f), f.mat).GetComponent<Renderer>();
            f.beacon = Box("Beacon", f.root, f.pos + Vector3.up * 78, new Vector3(.3f, 140, .3f), f.beamMat).GetComponent<Renderer>();
            var marks = new List<Renderer>();
            for (int i = 0; i < 20; i++)
            {
                var p = f.pos + Quaternion.Euler(0, i * 18, 0) * Vector3.forward * FlagRadius;
                float y = Physics.Raycast(new Vector3(p.x, f.pos.y + 6, p.z), Vector3.down, out var hit, 12, WorldMask, QueryTriggerInteraction.Ignore) ? hit.point.y : f.pos.y;
                marks.Add(Box("Mark", f.root, new Vector3(p.x, y + .15f, p.z), new Vector3(.35f, .3f, 1.6f), f.mat).GetComponent<Renderer>());
                marks[i].transform.rotation = Quaternion.Euler(0, i * 18, 0);
            }
            f.marks = marks.ToArray(); PaintFlag(f);
        }

        void PaintFlag(ArenaFlag f)
        {
            if (!f.mat) return;
            var c = f.owner >= 0 ? TeamColour(f.owner) : Color.white;
            if (f.contested && Mathf.Repeat(Time.time, .5f) < .25f) c = new Color(1, .85f, .2f);
            else if (f.owner < 0 && Mathf.Abs(f.progress) > 1) c = Color.Lerp(Color.white, TeamColour(f.progress > 0 ? 0 : 1), Mathf.Abs(f.progress) / 100f);
            f.mat.SetColor("_UnlitColor", c * 5 * .8f); f.beamMat.SetColor("_UnlitColor", c * 5 * .35f);
        }

        // ---------- the boundary ----------
        void BuildBoundary()
        {
            var a = WorldAssets.Instance; props = props ? props : new GameObject("Arena props").transform;
            if (!a || !a.cube) return;
            var glow = a.neonCyan ? a.neonCyan : a.metalDark; int n = ring.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                var p0 = new Vector3(ring[j * 2], 0, ring[j * 2 + 1]); var p1 = new Vector3(ring[i * 2], 0, ring[i * 2 + 1]);
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(p0, p1) / 22f));
                for (int k = 0; k < steps; k++)
                {
                    var p = Vector3.Lerp(p0, p1, k / (float)steps);
                    float y = Physics.Raycast(new Vector3(p.x, 60, p.z), Vector3.down, out var hit, 90, WorldMask, QueryTriggerInteraction.Ignore) ? hit.point.y : 0;
                    if (y > 12) continue;   // inside a building: no post on the roof
                    Box("Boundary post", props, new Vector3(p.x, y + 2.5f, p.z), new Vector3(.2f, 5f, .2f), glow);
                }
            }
        }

        void Boundary()
        {
            if (!me || me.dead) return;
            var p = pc.transform.position;
            if (!Inside(p))
            {
                if (outsideSince < 0) outsideSince = Time.time;
                GameState.Prompt = $"LEAVING {ArenaSetup.Site.name.ToUpper()} · get back inside the district";
                if (Time.time - outsideSince > 4 && Time.time > nextBurn) { nextBurn = Time.time + .5f; me.Damage(10, null); }
                if (EdgeDistance(p.x, p.z) > 80) { var at = Around(ChooseSpawn(mine), mine.index); pc.Teleport(at + Vector3.up * .2f, Facing(at, mine.team)); }
            }
            else if (outsideSince >= 0) { outsideSince = -1; if (GameState.Prompt.StartsWith("LEAVING")) GameState.Prompt = ""; }
        }

        Color TeamColour(int t) => ArenaSetup.SideColour(t == 0 ? ArenaSetup.Home : ArenaSetup.Away, t);
        string TeamName(int t) => ArenaSetup.SideName(t == 0 ? ArenaSetup.Home : ArenaSetup.Away);

        // ---------- the district map ----------
        float mapScale; Vector2 mapOrigin;
        void BuildMap()
        {
            var span = bbMax - bbMin; mapScale = 300f / Mathf.Max(span.x, span.y);
            int w = Mathf.Max(8, Mathf.CeilToInt(span.x * mapScale)), h = Mathf.Max(8, Mathf.CeilToInt(span.y * mapScale));
            mapOrigin = bbMin; mapTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float wx = bbMin.x + (x + .5f) / mapScale, wz = bbMin.y + (y + .5f) / mapScale;
                px[y * w + x] = WorldData.InRing(ring, wx, wz) ? new Color32(18, 30, 44, 220) : new Color32(0, 0, 0, 0);
            }
            foreach (var p in street)
            {
                int x = (int)((p.x - bbMin.x) * mapScale), y = (int)((p.z - bbMin.y) * mapScale);
                if (x >= 0 && y >= 0 && x < w && y < h) px[y * w + x] = new Color32(90, 120, 150, 255);
            }
            int n = ring.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
                for (float t = 0; t <= 1; t += .002f)
                {
                    float wx = Mathf.Lerp(ring[j * 2], ring[i * 2], t), wz = Mathf.Lerp(ring[j * 2 + 1], ring[i * 2 + 1], t);
                    int x = (int)((wx - bbMin.x) * mapScale), y = (int)((wz - bbMin.y) * mapScale);
                    if (x >= 0 && y >= 0 && x < w && y < h) px[y * w + x] = new Color32(0, 230, 255, 255);
                }
            mapTex.SetPixels32(px); mapTex.Apply();
        }

        void DrawMap(Rect area)
        {
            if (!mapTex) return;
            float s = Mathf.Min(area.width / mapTex.width, area.height / mapTex.height);
            var r = new Rect(area.x, area.y, mapTex.width * s, mapTex.height * s);
            GUI.color = new Color(0, 0, 0, .7f); GUI.DrawTexture(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), white); GUI.color = Color.white;
            GUI.DrawTexture(r, mapTex);   // texture rows run south→north; GUI draws row 0 at the bottom, so north is up
            Vector2 To(Vector3 p) => new Vector2(r.x + (p.x - mapOrigin.x) * mapScale * s, r.yMax - (p.z - mapOrigin.y) * mapScale * s);
            float big2 = Mathf.Max(1, s * .45f), px = Screen.height / 900f;
            foreach (var f in Flags)
            {
                var q = To(f.pos); var c = f.owner >= 0 ? TeamColour(f.owner) : Color.white;
                if (f.contested && Mathf.Repeat(Time.time, .5f) < .25f) c = new Color(1, .85f, .2f);
                Dot(q, 15 * big2, Color.black); Dot(q, 12 * big2, c);
                GUI.color = Color.black; GUI.Label(new Rect(q.x - 10, q.y - 11, 20, 22), f.Letter, tag); GUI.color = Color.white;
            }
            foreach (var o in Slots)
            {
                if (o == mine || !o.actor || o.actor.dead || o.respawnAt >= 0) continue;
                bool friend = mine != null && o.team == mine.team;
                if (!friend && !Spotted(o)) continue;
                Dot(To(o.actor.transform.position), 8, Color.black); Dot(To(o.actor.transform.position), 6, TeamColour(o.team));
            }
            if (me && !me.dead)
            {
                var q = To(pc.transform.position); var yaw = pc.transform.eulerAngles.y;
                var m = GUI.matrix; GUIUtility.RotateAroundPivot(yaw, q * px);
                GUI.color = Color.black; GUI.Label(new Rect(q.x - 11, q.y - 13, 22, 24), "▲", tag); GUI.color = new Color(0, .95f, 1f);
                GUI.Label(new Rect(q.x - 10, q.y - 12, 20, 22), "▲", tag); GUI.matrix = m; GUI.color = Color.white;
            }
            GUI.Label(new Rect(r.x + 4, r.yMax + 4, 300, 20), bigMap ? "M · close map" : "M · district map", small);
        }

        // Enemies show on the map when they are close to you or a teammate (seen or heard).
        bool Spotted(Slot o)
        {
            if (mine == null) return true;
            foreach (var f in Slots) if (f.team == mine.team && f.actor && !f.actor.dead && f.respawnAt < 0 && (f.actor.transform.position - o.actor.transform.position).sqrMagnitude < 55 * 55) return true;
            return false;
        }

        void Dot(Vector2 at, float size, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(at.x - size / 2, at.y - size / 2, size, size), white); GUI.color = Color.white; }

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
                tag = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; tag.normal.textColor = Color.white;
            }
            float k = Screen.height / 900f; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k, H = 900;
            if (phase == Phase.Preparing)
            {
                GUI.color = new Color(0, 0, 0, .85f); GUI.DrawTexture(new Rect(0, 0, W, H), white); GUI.color = Color.white;
                GUI.Label(new Rect(0, H / 2 - 130, W, 80), ArenaSetup.Site.name.ToUpper(), huge);
                GUI.Label(new Rect(0, H / 2 - 50, W, 40), $"{ArenaSetup.ModeName.ToUpper()}  ·  {FormatName()}  ·  {TeamName(0)}  vs  {TeamName(1)}", big);
                GUI.Label(new Rect(0, H / 2 + 10, W, 30), prepStatus, new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 18 });
                GUI.Label(new Rect(0, H / 2 + 44, W, 30), Territory ? $"{ArenaSetup.FlagCount} flags will appear somewhere in the district. Hold them: first team to {ArenaSetup.HoldTarget / 60:0}:00 of control wins."
                    : $"The whole district is the arena. First team to {ArenaSetup.ScoreLimit} kills.", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
                return;
            }
            if (bigMap) { DrawMap(new Rect(W / 2 - 330, 90, 660, 700)); }
            else DrawMap(new Rect(20, 24, 220, 220));
            ScoreBar(W);
            if (Territory) { FlagStrip(W); FlagMarkers(W, H); }
            Compass(W); LootMarkers(W, H);
            // kill feed
            for (int i = 0; i < feed.Count; i++)
            {
                var f = feed[i]; float age = Time.time - f.at; if (age > 7) continue;
                GUI.color = new Color(0, 0, 0, .55f); GUI.DrawTexture(new Rect(W - 420, 90 + i * 30, 400, 26), white);
                GUI.color = f.a; GUI.DrawTexture(new Rect(W - 420, 90 + i * 30, 4, 26), white); GUI.color = Color.white;
                GUI.Label(new Rect(W - 410, 90 + i * 30, 390, 26), f.text, small);
            }
            if (phase == Phase.Countdown) { int c = Mathf.CeilToInt(countdownEnd - Time.time); GUI.Label(new Rect(0, H / 2 - 120, W, 120), c > 0 ? c.ToString() : "GO", huge); }
            if (mine != null && mine.respawnAt > 0 && phase == Phase.Live) GUI.Label(new Rect(0, H / 2 + 60, W, 40), $"Respawning in {Mathf.CeilToInt(mine.respawnAt - Time.time)}", big);
            if (phase == Phase.Live && mine != null && mine.respawnAt < 0 && Time.time < mine.shieldUntil) GUI.Label(new Rect(0, H - 140, W, 26), "SPAWN SHIELD", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            bool tab = Keyboard.current != null && Keyboard.current.tabKey.isPressed;
            if (tab || phase == Phase.Results) Scoreboard(W, H);
        }

        static string Clock(float s) => $"{(int)s / 60}:{(int)s % 60:00}";

        void ScoreBar(float W)
        {
            float cw = 500, x0 = W / 2 - cw / 2;
            GUI.color = new Color(0, 0, 0, .6f); GUI.DrawTexture(new Rect(x0, 12, cw, 58), white);
            GUI.color = TeamColour(0); GUI.DrawTexture(new Rect(x0, 12, 6, 58), white); GUI.color = TeamColour(1); GUI.DrawTexture(new Rect(x0 + cw - 6, 12, 6, 58), white); GUI.color = Color.white;
            string a = Territory ? Clock(control[0]) : score[0].ToString(), b = Territory ? Clock(control[1]) : score[1].ToString();
            GUI.Label(new Rect(x0 + 12, 12, 170, 34), a, new GUIStyle(big) { alignment = TextAnchor.MiddleLeft, fontSize = 32 });
            GUI.Label(new Rect(x0 + cw - 182, 12, 170, 34), b, new GUIStyle(big) { alignment = TextAnchor.MiddleRight, fontSize = 32 });
            float left = phase == Phase.Live ? Mathf.Max(0, endsAt - Time.time) : Territory ? ArenaSetup.TerritoryCap : ArenaSetup.TimeLimit;
            GUI.Label(new Rect(x0, 12, cw, 34), Clock(left), new GUIStyle(big) { fontSize = 22 });
            string rule = Territory ? $"first to {Clock(ArenaSetup.HoldTarget)} held" : $"first to {ArenaSetup.ScoreLimit}";
            GUI.Label(new Rect(x0 + 10, 44, cw - 20, 24), $"{TeamName(0)}   ·   {rule}   ·   {TeamName(1)}", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            if (Territory)
            {
                for (int t = 0; t < 2; t++)
                {
                    float fill = Mathf.Clamp01(control[t] / ArenaSetup.HoldTarget);
                    GUI.color = new Color(1, 1, 1, .15f); GUI.DrawTexture(new Rect(x0 + (t == 0 ? 6 : cw / 2), 66, cw / 2 - 6, 4), white);
                    GUI.color = TeamColour(t); GUI.DrawTexture(t == 0 ? new Rect(x0 + 6, 66, (cw / 2 - 6) * fill, 4) : new Rect(x0 + cw - 6 - (cw / 2 - 6) * fill, 66, (cw / 2 - 6) * fill, 4), white);
                }
                GUI.color = Color.white;
            }
        }

        void FlagStrip(float W)
        {
            float w = 54, x = W / 2 - Flags.Count * w / 2;
            foreach (var f in Flags)
            {
                var c = f.owner >= 0 ? TeamColour(f.owner) : new Color(.8f, .8f, .8f);
                if (f.contested && Mathf.Repeat(Time.time, .5f) < .25f) c = new Color(1, .85f, .2f);
                GUI.color = new Color(0, 0, 0, .6f); GUI.DrawTexture(new Rect(x + 4, 78, w - 8, 36), white);
                GUI.color = c; GUI.DrawTexture(new Rect(x + 4, 78, w - 8, 3), white); GUI.color = Color.white;
                GUI.Label(new Rect(x + 4, 80, w - 8, 26), f.Letter, new GUIStyle(tag) { fontSize = 20 });
                float pr = Mathf.Abs(f.progress) / 100f; GUI.color = TeamColour(f.progress >= 0 ? 0 : 1);
                GUI.DrawTexture(new Rect(x + 8, 108, (w - 16) * pr, 3), white); GUI.color = Color.white;
                x += w;
            }
        }

        // Each flag's letter and distance floats over it on screen; flags behind you sit on the screen's edge.
        void FlagMarkers(float W, float H)
        {
            var cam = Camera.main; if (!cam) return; float k = Screen.height / 900f;
            foreach (var f in Flags)
            {
                var sp = cam.WorldToScreenPoint(f.pos + Vector3.up * 8); bool behind = sp.z < 0;
                var q = new Vector2(sp.x / k, H - sp.y / k); if (behind) q = new Vector2(W - q.x, H - 40);
                q.x = Mathf.Clamp(q.x, 30, W - 30); q.y = Mathf.Clamp(q.y, 130, H - 40);
                var c = f.owner >= 0 ? TeamColour(f.owner) : Color.white;
                float dist = me ? Vector3.Distance(pc.transform.position, f.pos) : 0;
                Dot(q, 26, new Color(0, 0, 0, .6f)); GUI.color = c; GUI.Label(new Rect(q.x - 13, q.y - 13, 26, 26), f.Letter, new GUIStyle(tag) { fontSize = 18 });
                GUI.color = Color.white; GUI.Label(new Rect(q.x - 40, q.y + 12, 80, 18), dist < FlagRadius ? (f.contested ? "CONTESTED" : "HERE") : $"{dist:0} m", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 13 });
            }
        }

        // Dropped gear near you: what's in it, floating over the bag (only when it's in view, not through walls).
        void LootMarkers(float W, float H)
        {
            var cam = Camera.main; if (!cam || !me) return; float k = Screen.height / 900f;
            foreach (var bag in LootBag.All)
            {
                if (!bag) continue; var p = bag.transform.position + Vector3.up * .9f; float d = Vector3.Distance(pc.transform.position, p); if (d > 35) continue;
                var sp = cam.WorldToScreenPoint(p); if (sp.z < 0) continue;
                if (Physics.Linecast(cam.transform.position, p, WorldMask, QueryTriggerInteraction.Ignore)) continue;
                var q = new Vector2(sp.x / k, H - sp.y / k);
                GUI.color = new Color(1f, .82f, .25f); GUI.Label(new Rect(q.x - 150, q.y - 30, 300, 20), $"◆ {bag.owner}'s gear · {d:0} m", new GUIStyle(tag) { fontSize = 13 });
                GUI.color = Color.white; GUI.Label(new Rect(q.x - 150, q.y - 12, 300, 18), bag.Summary, new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 12 });
            }
        }

        // The nearest enemy: direction (relative to where the camera faces) and distance.
        void Compass(float W)
        {
            if (mine == null || !me || me.dead || phase != Phase.Live) return;
            var e = NearestEnemy(mine, pc.transform.position); var cam = Camera.main; if (!e || !cam) return;
            var d = e.transform.position - pc.transform.position; float dist = new Vector2(d.x, d.z).magnitude;
            float ang = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - cam.transform.eulerAngles.y;
            float y0 = Territory ? 122 : 78; var at = new Vector2(W / 2 - 70, y0 + 14);
            GUI.color = new Color(0, 0, 0, .55f); GUI.DrawTexture(new Rect(W / 2 - 90, y0, 180, 28), white); GUI.color = TeamColour(1 - mine.team);
            var m = GUI.matrix; GUIUtility.RotateAroundPivot(ang, at * (Screen.height / 900f)); GUI.Label(new Rect(at.x - 10, at.y - 11, 20, 22), "▲", tag); GUI.matrix = m;
            GUI.color = Color.white; GUI.Label(new Rect(W / 2 - 52, y0 + 3, 140, 22), $"ENEMY  {dist:0} m", new GUIStyle(small) { fontStyle = FontStyle.Bold });
        }

        string FormatName() => ArenaSetup.Format == ArenaFormat.OneVsOne ? "1 v 1" : ArenaSetup.Format == ArenaFormat.TwoVsTwo ? "2 v 2" : "4 v 4";

        void Scoreboard(float W, float H)
        {
            float bw = 820, bh = 140 + Slots.Count * 34, bx = W / 2 - bw / 2, by = 150;
            GUI.color = new Color(0, 0, 0, .82f); GUI.DrawTexture(new Rect(bx, by, bw, bh + (phase == Phase.Results ? 70 : 0)), white); GUI.color = Color.white;
            GUI.Label(new Rect(bx, by + 10, bw, 50), phase == Phase.Results ? winner : $"{ArenaSetup.Site.name.ToUpper()} · {ArenaSetup.ModeName.ToUpper()} · {FormatName()}", big);
            float y = by + 70;
            for (int t = 0; t < 2; t++)
            {
                string total = Territory ? $"{Clock(control[t])} held · {Flags.Count(f => f.owner == t)} flags · {score[t]} kills" : score[t].ToString();
                GUI.color = TeamColour(t); GUI.Label(new Rect(bx + 24, y, 600, 26), $"{TeamName(t)}   {total}", mid); GUI.color = Color.white;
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
        public string Status => $"{phase} {ArenaSetup.Site.id} {ArenaSetup.Mode} {FormatName()} kills {score[0]}-{score[1]} control {control[0]:0}-{control[1]:0} slots {Slots.Count} " +
            $"alive {Slots.Count(s => s.actor && !s.actor.dead)} on navmesh {Slots.Count(s => s.bot && s.bot.GetComponent<NavMeshAgent>().isOnNavMesh)} " +
            $"spawns {Spawns.Count} flags [{string.Join(" ", Flags.Select(f => $"{f.Letter}:{f.owner}/{f.progress:0}{(f.contested ? "!" : "")}@{f.pos.x:0},{f.pos.z:0}"))}] " +
            $"load {loadSeconds:0.0}s bake {bakeSeconds:0.0}s · {prepStatus}";
        public void TestEnd() => End();
        public string TestGoFlag(int i)
        {
            if (i < 0 || i >= Flags.Count) return "no flag " + i;
            var at = Around(Flags[i].pos, 0); pc.Teleport(at + Vector3.up * .2f, 0); return $"at flag {Flags[i].Letter}";
        }
        public void TestControl(int team, float seconds) { control[team] = seconds; }
    }
}
