// The mechanised Miami police. They never act on their own: crimes, gunfire and theft no longer bring them. They come
// only when someone snitches (the Snitch button, H): a raid of cyborg units (and a drone for bigger crews) hunts the
// people snitched on for 40 seconds, then withdraws. In a match that is the other team; on the street, the gang members
// around you. The raid never turns on the snitch's own side. One snitch every 45 seconds.
// The wanted-level machinery below (heat, cameras, search) is kept for a future "snitched on" case but stays at zero.
// Original notes: a wanted level (0-5) rises with crimes and decays when the player lies low.
// Responders scale with the level: cyborg units first, then drones (level 2+), then a mech (level 4+).
// The Port of Miami is police territory: anyone who is not police is treated as wanted the moment they enter.
// Police don't know where you are by magic: units, patrol drones and fixed surveillance cameras have to see you. When
// contact is lost they converge on the last known position and search; out of sight long enough, the heat dies down.
// The Scallywags own the Commissioner's goodwill (om_side, "How We Got the Police"): their people cool off twice as fast
// and Brickell's cameras look the other way.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Characters;
using ScallywagNights.World;

namespace ScallywagNights.Game
{
    public class Police : MonoBehaviour
    {
        public static Police Instance { get; private set; }
        public static float Heat; static float lastCrime = -99;
        public static int Wanted => Mathf.Clamp(Mathf.FloorToInt(Heat + 0.001f), 0, 5);

        enum Kind { Cyborg, Drone, Mech }
        class Unit { public Kind kind; public GameObject go; public Actor actor; public CharacterController cc; public float nextShot, bob, until; public bool patrol, sentry, raid; public Vector3 post; public Actor target; }
        public static Vector3? LastKnown; public static float LastSeen = -99;
        public static bool Searching => Wanted > 0 && Time.time - LastSeen > 4f;
        public static void Spotted(Vector3 at) { LastKnown = at; LastSeen = Time.time; }
        class Cam { public GameObject go; public Transform head; public Actor actor; public Light lamp; public float baseYaw, t; public Vector3 pos; }
        readonly List<Cam> cams = new List<Cam>(); float nextCamPlace, nextCamScan, nextPatrol; public int CameraCount => cams.Count;
        static float lastInvestigate = -99;
        // Gunfire between gangs: a patrol drone goes to have a look (one at a time, and not constantly).
        public static void Investigate(Vector3 at) { if (Instance == null || Instance.PatrolCount >= 3 || Time.time - lastInvestigate < 25f) return; lastInvestigate = Time.time; Instance.SpawnPatrol(at, 30f); }
        public static string Status() => $"heat {Heat:F2} wanted {Wanted} searching {Searching} lastKnown {(LastKnown.HasValue ? LastKnown.Value.ToString() : "-")} seenAgo {Time.time - LastSeen:F1} units {(Instance ? Instance.units.Count : 0)} patrols {(Instance ? Instance.PatrolCount : 0)} cams {(Instance ? Instance.cams.Count : 0)}";
        public int PatrolCount { get { int n = 0; foreach (var u in units) if (u.patrol) n++; return n; } }
        readonly List<Unit> units = new List<Unit>();
        Actor player; float nextSpawn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Heat = 0; lastCrime = -99; }
        void Awake() { Instance = this; Heat = 0; lastCrime = -99; LastKnown = null; LastSeen = -99; lastInvestigate = -99; }   // statics survive play sessions when domain reload is off

        public static void Gunfire(Vector3 at) { if (Arena.ArenaMatch.Active) return; Add(0.12f);
            var gb = GameBootstrap.Instance; if (gb && gb.Player && Instance && Instance.Witnessed(gb.Player.transform.position)) Spotted(gb.Player.transform.position); }
        // Someone else's shooting near the player: the machines respond, but it never climbs past one star on its own.
        public static void Disturbance(Vector3 at) { }   // police only come when snitched to
        public static void Crime(Actor victim, bool killed)
        {
            if (victim == null || victim.isPlayer || victim.faction == Factions.Undead || victim.characterId == "resurrection-rig") return;   // putting down the dead is not a crime
            float h = victim.faction == Factions.Police ? 1.2f : victim.faction == Factions.Civilian ? 0.6f : 0.25f;
            Add(killed ? h * 2 : h); Spotted(victim.transform.position);   // a crime puts the police on that spot, not on you
        }
        // Stealing a hover car: a cruiser is a serious crime; a civilian car only matters if someone (or a camera) saw it.
        public static void Theft(Vector3 at, bool policeCar) { bool seen = Instance && Instance.Witnessed(at); if (policeCar) Add(1.5f); else if (seen) Add(0.4f); if (seen) Spotted(at); }
        static void Add(float h) { }   // crimes no longer raise heat: police come only when someone snitches (Snitch)
        public static void Clear() { Heat = 0; LastKnown = null; }
        public int UnitCount => units.Count;

        // ---------- snitching ----------
        public const float SnitchCooldown = 45f, RaidLength = 40f;
        public static float SnitchReadyAt;
        public static bool CanSnitch => Time.time >= SnitchReadyAt;
        static readonly List<Actor> raidTargets = new List<Actor>(); static Actor raidSnitch; static float raidUntil;
        public static bool RaidActive => Time.time < raidUntil;

        // Who a snitch gives up: in a match, the other team; on the street, gang members near the snitch who are not on
        // the snitch's side (allies are spared too).
        static List<Actor> GivenUp(Actor snitch)
        {
            var list = new List<Actor>();
            var m = Arena.ArenaMatch.Instance;
            if (m) { foreach (var s in m.Slots) if (s.actor && s.actor != snitch && s.team != m.TeamOf(snitch)) list.Add(s.actor); return list; }
            foreach (var a in Actor.All)
            {
                if (!a || a == snitch || a.dead || a.isPlayer || !Factions.IsGang(a.faction) || a.faction == snitch.faction || Factions.Allied(a.faction, snitch.faction)) continue;
                if ((a.transform.position - snitch.transform.position).sqrMagnitude < 80 * 80) list.Add(a);
            }
            return list;
        }

        public static string Snitch(Actor snitch)
        {
            if (!Instance || !snitch || snitch.dead) return "no police";
            if (!CanSnitch) return $"wait {SnitchReadyAt - Time.time:F0}s";
            var targets = GivenUp(snitch); if (targets.Count == 0) { GameState.ShowBanner("SNITCH · nobody around to give up", 2.5f); return "nobody to snitch on"; }
            SnitchReadyAt = Time.time + SnitchCooldown; raidUntil = Time.time + RaidLength;
            raidTargets.Clear(); raidTargets.AddRange(targets); raidSnitch = snitch;
            var c = Vector3.zero; foreach (var t in targets) c += t.transform.position; c /= targets.Count;
            int cyborgs = Mathf.Clamp(2 + targets.Count / 2, 2, 5);
            for (int i = 0; i < cyborgs; i++) { var u = Instance.Spawn(Kind.Cyborg, c); u.raid = true; u.until = raidUntil; }
            if (targets.Count >= 3) { var d = Instance.Spawn(Kind.Drone, c); d.raid = true; d.until = raidUntil; }
            GameState.ShowBanner($"SNITCHED · police raid on {(Arena.ArenaMatch.Instance ? "the other team" : targets.Count + " gang members")}", 3);
            Sfx.Ui(520);
            return $"raid: {cyborgs} units on {targets.Count} targets";
        }

        // Raid units: hunt the nearest living person given up, shoot on sight, withdraw when the raid is over.
        void UpdateRaid(Unit u, int i)
        {
            var pos = u.go.transform.position;
            if (u.actor.dead || Time.time > u.until + 12) { Destroy(u.go, u.actor.dead ? 4 : 0); units.RemoveAt(i); return; }
            bool on = Time.time < u.until;
            if (on && (!u.target || u.target.dead || Time.frameCount % 30 == i % 30))
            {
                // the given-up list, refreshed in a match so respawned enemies are still wanted
                if (Arena.ArenaMatch.Instance && raidSnitch) { var fresh = GivenUp(raidSnitch); raidTargets.Clear(); raidTargets.AddRange(fresh); }
                Actor best = null; float bd = float.MaxValue;
                foreach (var t in raidTargets) if (t && !t.dead) { float d = (t.transform.position - pos).sqrMagnitude; if (d < bd) { bd = d; best = t; } }
                u.target = best;
            }
            var goal = on && u.target ? u.target.transform.position : pos + (pos - (raidSnitch ? raidSnitch.transform.position : pos)).normalized * 20;
            var to = goal - pos; float dist = to.magnitude; to.y = 0;
            var dir = to.sqrMagnitude > 0.01f ? to.normalized : u.go.transform.forward;
            u.go.transform.rotation = Quaternion.Slerp(u.go.transform.rotation, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-5 * Time.deltaTime));
            float keep = u.kind == Kind.Drone ? 12 : 9, speed = u.kind == Kind.Drone ? 9 : 4.8f;
            Vector3 move = on && u.target ? (dist > keep ? dir : dist < keep * .6f ? -dir : Vector3.zero) * speed : dir * speed;
            if (u.kind == Kind.Drone) { u.bob += Time.deltaTime; var tgt = new Vector3(pos.x + move.x * Time.deltaTime, goal.y + 9 + Mathf.Sin(u.bob * 1.3f), pos.z + move.z * Time.deltaTime); u.go.transform.position = Vector3.Lerp(pos, tgt, .9f); }
            else if (u.cc) u.cc.Move((move + Vector3.down * 9f) * Time.deltaTime);
            if (!on || !u.target || u.target.dead || Time.time < u.nextShot || dist > 40 || !Sees(u.actor.Chest, u.target)) return;
            u.nextShot = Time.time + (u.kind == Kind.Drone ? .45f : .7f) * Random.Range(.8f, 1.3f);
            var muzzle = u.actor.Chest; bool lands = Random.value < Mathf.Lerp(.55f, .15f, dist / 40f);
            var end = lands ? u.target.Chest : u.target.Chest + Random.insideUnitSphere * 1.4f;
            Fx.Tracer(muzzle, end, true); Sfx.At(Sfx.Shot(1.3f, .25f), muzzle, .6f, 160);
            if (lands) u.target.Damage(u.kind == Kind.Drone ? 4 : 7, u.actor);
        }

        void Update()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return;
            if (player == null) player = gb.Player.GetComponent<Actor>(); if (player == null) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.hKey.wasPressedThisFrame && !player.dead && !gb.Player.InputLocked && !Story.MainMenu.Open) Snitch(player);
            for (int i = units.Count - 1; i >= 0; i--) if (units[i].raid) UpdateRaid(units[i], i);
            if (Arena.ArenaMatch.Active) { Heat = 0; LastKnown = null; return; }   // matches: no heat or patrols, only snitch raids
            var pp = gb.Player.transform.position; var w = WorldData.Load();
            bool scally = player.faction == Factions.Scallywags;
            if (Time.time - lastCrime > 14 && Time.time - LastSeen > 10) Heat = Mathf.Max(0, Heat - Time.deltaTime * 0.06f * (scally ? 2f : 1f) * (Searching ? 0.6f : 1f));   // an active search keeps the heat on longer
            if (Wanted == 0) LastKnown = null;
            UpdateCameras(pp, w, scally);
            if (!Story.MainMenu.Open && pp.y < 30f && Time.time > nextPatrol)
            {
                nextPatrol = Time.time + Random.Range(8f, 15f);
                int zone = w.Zone(pp.x, pp.z);
                if (Wanted < 4 && PatrolCount < 2)
                {
                    var heading = Random.insideUnitCircle.normalized * 70f;
                    var post = Story.Anchors.Footway(pp + new Vector3(heading.x, 0, heading.y));
                    if (CityStreamer.Instance && CityStreamer.Instance.HasGroundNear(post)) SpawnPatrol(post, 50f);
                }
            }
            int level = Wanted;
            int wantCy = level == 0 ? 0 : 1 + level * 3 / 2, wantDr = level >= 2 ? level - 1 : 0, wantMe = level >= 4 ? 1 : 0;
            if (Time.time > nextSpawn && !player.dead && level > 0)
            {
                nextSpawn = Time.time + 1.6f;
                if (Count(Kind.Cyborg) < wantCy) Spawn(Kind.Cyborg, pp); else if (Count(Kind.Drone) < wantDr) Spawn(Kind.Drone, pp); else if (Count(Kind.Mech) < wantMe) Spawn(Kind.Mech, pp);
            }
            for (int i = units.Count - 1; i >= 0; i--)
            {
                var u = units[i]; if (u.raid) continue;
                var pos = u.go.transform.position; var to = pp - pos; float dist = to.magnitude; to.y = 0;
                if (u.sentry)
                {
                    if (u.actor.dead || dist > 205f || level >= 4) { Destroy(u.go); units.RemoveAt(i); }
                    continue;
                }
                if (u.patrol)
                {
                    // a patrol drone: fly to its post, circle and scan; anyone wanted it sees is reported
                    if (u.actor.dead || Time.time > u.until || dist > 260) { Destroy(u.go, u.actor.dead ? 4 : 0); units.RemoveAt(i); continue; }
                    u.bob += Time.deltaTime; var orbit = u.post + new Vector3(Mathf.Cos(u.bob * 0.4f), 0, Mathf.Sin(u.bob * 0.4f)) * 10f; orbit.y = u.post.y + 12 + Mathf.Sin(u.bob * 1.3f);
                    var next = Vector3.MoveTowards(pos, orbit, 10f * Time.deltaTime);
                    if (!Physics.SphereCast(pos, .8f, (next - pos).normalized, out _, (next - pos).magnitude,
                        Player.PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore)) u.go.transform.position = next;
                    var fw = orbit - pos; fw.y = 0; if (fw.sqrMagnitude > 0.01f) u.go.transform.rotation = Quaternion.Slerp(u.go.transform.rotation, Quaternion.LookRotation(fw), 3 * Time.deltaTime);
                    if (dist < 40 && Sees(u.actor.Chest, player)) { if (level > 0) Spotted(pp); else if (gb.Player.GetComponent<PlayerWeapons>() is PlayerWeapons pw && pw.Current != 0 && pw.Firing) { Add(0.6f); Spotted(pp); } }
                    continue;
                }
                bool sees = dist < 45 && Sees(u.actor.Chest, player); if (sees && level > 0) Spotted(pp);
                // without contact, units head for the last place you were seen and search there
                if (!sees && level > 0 && LastKnown.HasValue) { to = LastKnown.Value - pos; dist = Mathf.Max(to.magnitude, 0.01f); to.y = 0; if (dist < 6) to = Quaternion.Euler(0, Time.time * 40 % 360, 0) * Vector3.forward * 8; }
                if (u.actor.dead || level == 0 && dist > 70 || dist > 260) { if (u.actor.dead) GameState.Cash += u.kind == Kind.Mech ? 120 : 15; Destroy(u.go, u.actor.dead ? 4 : 0); units.RemoveAt(i); continue; }
                var dir = to.sqrMagnitude > 0.01f ? to.normalized : u.go.transform.forward;
                u.go.transform.rotation = Quaternion.Slerp(u.go.transform.rotation, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-5 * Time.deltaTime));
                float keep = u.kind == Kind.Mech ? 16 : u.kind == Kind.Drone ? 12 : 9, speed = u.kind == Kind.Mech ? 3.2f : u.kind == Kind.Drone ? 9 : 4.6f;
                Vector3 move = level > 0 ? (dist > keep ? dir : dist < keep * 0.6f ? -dir : Vector3.zero) * speed : -dir * speed;
                if (u.kind == Kind.Drone) { u.bob += Time.deltaTime; var target = new Vector3(pos.x + move.x * Time.deltaTime, pp.y + 9 + Mathf.Sin(u.bob * 1.3f), pos.z + move.z * Time.deltaTime); u.go.transform.position = Vector3.Lerp(pos, target, 0.9f); }
                else if (u.cc) u.cc.Move((move + Vector3.down * 9f) * Time.deltaTime);
                if (level > 0 && sees && !player.dead && (u.kind != Kind.Mech || !scally) && Time.time > u.nextShot && dist < (u.kind == Kind.Mech ? 55 : 36))
                {
                    float rate = u.kind == Kind.Mech ? 1.1f : u.kind == Kind.Drone ? 0.45f : 0.75f; u.nextShot = Time.time + rate * Random.Range(0.8f, 1.3f);
                    var muzzle = u.actor.Chest + (u.kind == Kind.Mech ? Vector3.up * 1.6f : Vector3.zero);
                    if (Physics.Linecast(muzzle, player.Chest, out var hit, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<Actor>() != u.actor && hit.distance < dist - 1.5f) continue;   // no line of sight
                    bool lands = Random.value < Mathf.Lerp(0.5f, 0.12f, dist / 40f);
                    var end = lands ? player.Chest : player.Chest + Random.insideUnitSphere * 1.4f;
                    Fx.Tracer(muzzle, end, true); Sfx.At(Sfx.Shot(u.kind == Kind.Mech ? 0.5f : 1.3f, 0.25f), muzzle, 0.6f, 160);
                    if (lands) player.Damage(u.kind == Kind.Mech ? 14 : u.kind == Kind.Drone ? 3 : 4, u.actor);
                }
            }
        }

        int Count(Kind k) { int n = 0; foreach (var u in units) if (u.kind == k && !u.patrol && !u.sentry) n++; return n; }

        static bool Sees(Vector3 eye, Actor target)
        {
            if (target == null) return false; var to = target.Chest - eye; float d = to.magnitude;
            return !Physics.Raycast(eye, to / d, out var hit, d - 0.6f, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<Actor>() == target;
        }
        // Does any police eye (unit, patrol drone, camera) have the player in view right now?
        bool Witnessed(Vector3 pp)
        {
            if (player == null) return false;
            foreach (var u in units) if (!u.actor.dead && (u.go.transform.position - pp).sqrMagnitude < 45 * 45 && Sees(u.actor.Chest, player)) return true;
            foreach (var c in cams) if (c.go && !c.actor.dead && InCone(c, pp)) return true;
            return false;
        }
        bool InCone(Cam c, Vector3 pp) { var to = pp - c.head.position; if (to.magnitude > 30) return false; var f = c.head.forward; f.y = 0; var t2 = to; t2.y = 0; return Vector3.Angle(f, t2) < 38 && Sees(c.head.position, player); }

        public void SpawnPatrol(Vector3 at, float seconds)
        {
            if (PatrolCount >= 3 || !Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down,
                    out var floor, 4f, Player.PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore)) return;
            var home = floor.point + Vector3.up * 12f;
            if (Physics.CheckSphere(home, 1.4f, Player.PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore)) return;
            var u = Spawn(Kind.Drone, home, true);
            u.patrol = true;
            u.post = floor.point;
            u.until = Time.time + seconds;
            u.go.name = "Patrol Drone";
        }

        void TryPortSentry(Vector3 focus)
        {
            int cyborgs = 0;
            bool mech = false;
            foreach (var unit in units)
            {
                if (!unit.sentry) continue;
                if (unit.kind == Kind.Mech) mech = true;
                else cyborgs++;
            }
            if (mech && cyborgs >= 2) return;
            var kind = mech ? Kind.Cyborg : Kind.Mech;
            float radius = kind == Kind.Mech ? 2.2f : .45f;
            float halfHeight = kind == Kind.Mech ? 2.6f : .95f;
            var traffic = Traffic.TrafficSystem.Instance;
            if (!traffic || !CityStreamer.Instance) return;
            for (int i = 0; i < 8; i++)
            {
                var offset = Random.insideUnitCircle.normalized * Random.Range(40f, 115f);
                var sample = focus + new Vector3(offset.x, 0, offset.y);
                int id = traffic.NearestLane(sample, out float s);
                if (id < 0 || !traffic.GetLane(id).police) continue;
                traffic.PointAt(traffic.GetLane(id), s, out var road, out var forward);
                var site = road + Vector3.Cross(Vector3.up, forward).normalized * 8f;
                if (!CityStreamer.Instance.HasGroundNear(site) || StreetLights.InTravelLane(site) ||
                    !Physics.Raycast(site + Vector3.up * 1.5f, Vector3.down, out var floor, 3f,
                        Player.PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) || floor.normal.y < .85f ||
                    floor.point.y <= WorldData.Load().waterLevels.bay) continue;
                site = floor.point + Vector3.up * .06f;
                if (Physics.CheckBox(site + Vector3.up * (halfHeight + .05f), new Vector3(radius, halfHeight, radius),
                    Quaternion.identity, Player.PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                var sentry = Spawn(kind, site, true);
                sentry.sentry = true;
                sentry.go.name = kind == Kind.Mech ? "Port security mech" : "Port cyborg sentry";
                sentry.go.transform.rotation = Quaternion.LookRotation(forward);
                break;
            }
        }

        // Fixed surveillance cameras on junction poles in Downtown, Overtown and around the Port (and Brickell, which the
        // Scallywags have switched to "maintenance" for their own people). A handful are kept near the player, pooled.
        void UpdateCameras(Vector3 pp, WorldData w, bool scally)
        {
            if (Time.time > nextCamPlace && w.junctions != null)
            {
                nextCamPlace = Time.time + 3f;
                for (int i = cams.Count - 1; i >= 0; i--) if (cams[i].go == null || (cams[i].pos - pp).sqrMagnitude > 200 * 200) { if (cams[i].go) Destroy(cams[i].go, cams[i].actor && cams[i].actor.dead ? 5 : 0); cams.RemoveAt(i); }
                if (cams.Count < 6)
                {
                    Junction best = null; float bd = 1e9f;
                    foreach (var j in w.junctions)
                    {
                        float dx = j.x - pp.x, dz = j.z - pp.z, d = dx * dx + dz * dz; if (d < 50 * 50 || d > 160 * 160 || d > bd) continue;
                        int z = w.Zone(j.x, j.z); if (z != 1 && z != 2 && z != 3 && z != 6) continue;
                        bool taken = false; foreach (var c in cams) if ((c.pos - new Vector3(j.x, 0, j.z)).sqrMagnitude < 60 * 60) { taken = true; break; }
                        if (!taken && ((int)(j.x * 7 + j.z * 13) & 3) == 0) { best = j; bd = d; }   // only some junctions have one
                    }
                    if (best != null) cams.Add(MakeCam(new Vector3(best.x, 0, best.z)));
                }
            }
            if (Time.time < nextCamScan || player == null) return; nextCamScan = Time.time + 0.3f;
            var pw = GameBootstrap.Instance.Player.GetComponent<PlayerWeapons>();
            foreach (var c in cams)
            {
                if (c.go == null || c.actor.dead) continue;
                c.t += 0.3f; c.head.localRotation = Quaternion.Euler(18, c.baseYaw + Mathf.Sin(c.t * 0.35f) * 55f, 0);
                bool blind = scally && w.Zone(c.pos.x, c.pos.z) == 1;
                bool see = !blind && InCone(c, pp);
                c.lamp.color = see ? new Color(1f, 0.15f, 0.1f) : new Color(1f, 0.6f, 0.2f);
                if (!see) continue;
                if (Wanted > 0) Spotted(pp);
                else if (pw && pw.Current != 0 && pw.Firing) { Add(0.8f); Spotted(pp); GameState.ShowBanner("SURVEILLANCE · armed suspect logged", 3); }
            }
        }

        Cam MakeCam(Vector3 at)
        {
            var root = new GameObject("Surveillance Camera"); root.transform.position = at;
            var wa = WorldAssets.Instance; var a = Random.insideUnitCircle.normalized * 4f; var foot = at + new Vector3(a.x, 0, a.y);
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder); pole.transform.SetParent(root.transform); pole.transform.position = foot + Vector3.up * 3.3f; pole.transform.localScale = new Vector3(0.14f, 3.3f, 0.14f);
            var head = new GameObject("Head").transform; head.SetParent(root.transform); head.position = foot + Vector3.up * 6.4f;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(body.GetComponent<Collider>()); body.transform.SetParent(head, false); body.transform.localPosition = new Vector3(0, 0, 0.25f); body.transform.localScale = new Vector3(0.28f, 0.24f, 0.6f);
            var lens = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(lens.GetComponent<Collider>()); lens.transform.SetParent(head, false); lens.transform.localPosition = new Vector3(0, 0, 0.58f); lens.transform.localScale = Vector3.one * 0.16f;
            if (wa) { pole.GetComponent<Renderer>().sharedMaterial = wa.metalDark; body.GetComponent<Renderer>().sharedMaterial = wa.metalDark; lens.GetComponent<Renderer>().sharedMaterial = wa.signalRed ? wa.signalRed : wa.metalDark; }
            var lg = new GameObject("Lamp"); lg.transform.SetParent(head, false); lg.transform.localPosition = new Vector3(0, 0.2f, 0.6f);
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 3; l.intensity = 80; l.color = new Color(1f, 0.6f, 0.2f); l.shadows = LightShadows.None; lg.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            var act = root.AddComponent<Actor>(); act.Setup("police-camera", Factions.Police, 25);
            var box = root.AddComponent<BoxCollider>(); box.center = head.localPosition; box.size = new Vector3(0.6f, 0.6f, 1.2f);
            var to = at - foot; float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            var c = new Cam { go = root, head = head, actor = act, lamp = l, baseYaw = yaw, pos = at };
            act.onDied = from => { if (from != null && from.isPlayer) Add(0.4f); l.enabled = false; head.localRotation = Quaternion.Euler(70, yaw, 0); };
            return c;
        }

        // The Snitch button: bottom right, above the weapon. H, or click it when the cursor is free (pause, scoreboard).
        GUIStyle snitchStyle;
        void OnGUI()
        {
            var gb = GameBootstrap.Instance; if (!gb || !gb.Player || Story.MainMenu.Open || player == null || player.dead) return;
            if (Arena.ArenaMatch.Active && !Arena.ArenaMatch.Instance.Live || Arena.ShootingRange.Active) return;
            float k = Screen.height / 900f; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k;
            snitchStyle ??= new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold };
            var r = new Rect(W - 210, 900 - 150, 190, 38);
            bool ready = CanSnitch; string label = RaidActive ? $"POLICE RAID {raidUntil - Time.time:F0}s" : ready ? "[H]  SNITCH" : $"SNITCH  {SnitchReadyAt - Time.time:F0}s";
            var was = GUI.color; GUI.color = RaidActive ? new Color(.45f, .65f, 1f) : ready ? new Color(1f, .85f, .3f) : new Color(.6f, .6f, .6f);
            GUI.enabled = ready; if (GUI.Button(r, label, snitchStyle)) Snitch(player); GUI.enabled = true; GUI.color = was;
        }

        Unit Spawn(Kind kind, Vector3 pp, bool exact = false)
        {
            var ts = Traffic.TrafficSystem.Instance; var a = Random.insideUnitCircle.normalized * Random.Range(42f, 60f); var at = pp + new Vector3(a.x, 0, a.y);
            if (ts != null && ts.LaneTotal > 0) { int li = ts.NearestLane(at, out float s); if (li >= 0) { ts.PointAt(ts.GetLane(li), s, out var p, out _); if ((p - pp).magnitude > 25) at = p; } }
            if (exact) at = pp;
            else at.y = Mathf.Max(.3f, at.y + .3f);
            var root = new GameObject(kind == Kind.Mech ? "Police Mech" : kind == Kind.Drone ? "Police Drone" : "Cyborg Unit"); root.transform.position = !exact && kind == Kind.Drone ? at + Vector3.up * 10 : at;
            var wa = WorldAssets.Instance; GameObject model = null;
            if (kind == Kind.Cyborg) model = CharacterCatalog.Instance ? CharacterCatalog.Instance.Spawn("cyborg", root.transform.position, Quaternion.identity, root.transform) : null;
            else { var prefab = kind == Kind.Mech ? wa?.policeMech : wa?.policeDrone; if (prefab) model = Instantiate(prefab, root.transform); }
            if (model == null) { model = GameObject.CreatePrimitive(PrimitiveType.Capsule); Destroy(model.GetComponent<Collider>()); model.transform.SetParent(root.transform, false); model.transform.localPosition = Vector3.up; }
            // Stand the model on the unit's origin whatever its pivot is.
            var b = new Bounds(root.transform.position, Vector3.zero); bool any = false; foreach (var r in model.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            float height = Mathf.Max(0.5f, b.size.y);
            if (any) model.transform.position += new Vector3(root.transform.position.x - b.center.x, root.transform.position.y - b.min.y, root.transform.position.z - b.center.z);
            var u = new Unit { kind = kind, go = root, actor = root.AddComponent<Actor>() };
            u.actor.Setup(kind == Kind.Mech ? "police-mech" : kind == Kind.Drone ? "police-drone" : "cyborg", Factions.Police, kind == Kind.Mech ? 900 : kind == Kind.Drone ? 60 : 120);
            if (kind == Kind.Mech) u.actor.invincible = true;
            if (kind == Kind.Drone) { var sc = root.AddComponent<SphereCollider>(); sc.radius = Mathf.Max(0.5f, b.extents.magnitude * 0.6f); sc.center = Vector3.up * height * 0.5f; }
            else { u.cc = root.AddComponent<CharacterController>(); u.cc.height = height; u.cc.radius = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) * 0.7f, 0.3f, 1.6f); u.cc.center = Vector3.up * height * 0.5f; u.cc.stepOffset = Mathf.Min(0.5f, height * 0.3f); }
            var lightGo = new GameObject("Beacon"); lightGo.transform.SetParent(root.transform, false); lightGo.transform.localPosition = Vector3.up * (height + 0.2f);
            var l = lightGo.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(0.2f, 0.4f, 1f); l.range = 10; l.intensity = 600; lightGo.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            u.nextShot = Time.time + 2.5f; units.Add(u); return u;
        }
    }
}
