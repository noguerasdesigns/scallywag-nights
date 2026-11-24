// Ambient people on the mapped footways (port of tools/geo-peds.js) with faction behaviour.
// Casting: the "anywhere" cast walks every district; gang members only walk their own turf; outlanders roam;
// the port is police territory where only cyborg units patrol. Blondie and Coco stay on the Skydeck.
// Walkers wait at the kerb while traffic is near. Gang members attack rival gang intruders on their turf
// (Scallywags and Ocho Kings are allies); anyone shot at fights back if armed, civilians run.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Characters;
using ScallywagNights.Game;
using ScallywagNights.World;
using ScallywagNights.Player;

namespace ScallywagNights.Traffic
{
    public class Pedestrians : MonoBehaviour
    {
        public int maxWalkers = 58;
        public float radius = 170;
        static Pedestrians instance;
        static readonly List<Vector3> positions = new List<Vector3>();

        static readonly string[] Anywhere = { "bobbybeyond", "fi", "finley", "spy", "bigmama", "ingrid", "joshua", "twerker", "dex", "scallywag" };
        static readonly Dictionary<int, string[]> Turf = new Dictionary<int, string[]>
        {
            [1] = new[] { "bodyguard" },   // Scallywag Industries security keeps Brickell
            [2] = new[] { "dog1", "dog2", "dog3", "dog4" }, [3] = new[] { "otboy1", "otboy4", "otgirl2", "otgirl3" },
            [4] = new[] { "dragon1", "dragon2", "dragon3", "dragon4" }, [5] = new[] { "ochoking1", "ochoking2", "ochoking3", "ochoking4" },
        };
        static string[] Civilians => CharacterCatalog.StreetCivilians;
        static readonly string[] Roamers = { "outlander1", "outlander2", "outlander3", "outlander4" };

        enum Mode { Walk, Fight, Flee, Dead }
        class Walker { public GameObject go; public Animator anim; public Actor actor; public int path; public float s, dir, speed, wait, nextShot, until, side = 0.7f, idleUntil, nextIdle, nextScan; public bool active, unique, hurtByPlayer; public string id; public Vector3 pos; public Mode mode; public Actor target; }
        // Trespass: a gang that doesn't want you on its turf warns once, then moves on you if you stay.
        static string warnedBy; static float warnedAt = -99;
        public static string Nearest(string faction)
        {
            if (instance == null) return "none"; var p = GameBootstrap.Instance.Player.transform.position; Walker best = null; float bd = 1e9f;
            foreach (var w in instance.walkers) if (w.active && w.actor && w.actor.faction == faction) { float d = (w.pos - p).magnitude; if (d < bd) { bd = d; best = w; } }
            var bv = best == null ? Vector3.zero : best.pos - p; return best == null ? "none" : $"{best.id} {bd:F0} m yaw {Mathf.Atan2(bv.x, bv.z) * Mathf.Rad2Deg:F0} {best.mode} hanging {Time.time < best.idleUntil} warned {warnedBy}@{Time.time - warnedAt:F0}s ago notice {NoticeRange(GameBootstrap.Instance.Player):F0} m";
        }
        public static int Fights { get { int n = 0; if (instance != null) foreach (var w in instance.walkers) if (w.active && w.mode == Mode.Fight) n++; return n; } }
        public static int Fleeing { get { int n = 0; if (instance != null) foreach (var w in instance.walkers) if (w.active && w.mode == Mode.Flee) n++; return n; } }
        public static string Census() { if (instance == null) return "none"; var d = new Dictionary<string, int>(); foreach (var w in instance.walkers) if (w.active && w.actor) { var k = w.actor.faction + ":" + w.mode; d[k] = d.TryGetValue(k, out var v) ? v + 1 : 1; } var sb = new System.Text.StringBuilder(); foreach (var kv in d) sb.Append(kv.Key + "=" + kv.Value + " "); return sb.ToString(); }
        // How far away a gang notices the player: crouching and stealthy characters (Ninja) get much closer.
        static float NoticeRange(PlayerController pc) => 24f * (pc.Crouching ? 0.55f : 1f)
            * Mathf.Clamp(Story.Canon.Stealth(GameBootstrap.Instance.CharacterId), 0.3f, 1.2f)
            * CharacterClasses.Visibility(pc.GetComponent<Actor>());
        readonly List<Walker> walkers = new List<Walker>(), crewNow = new List<Walker>();
        readonly HashSet<string> inUse = new HashSet<string>();
        MirrorCity realm;
        WorldData world; CharacterCatalog cast; System.Random rnd = new System.Random(5);
        Vector3[][] paths; float[][] cums;
        readonly Dictionary<long, List<int>> pathCells = new Dictionary<long, List<int>>();
        static long CellKey(float x, float z) => ((long)Mathf.FloorToInt(x / 120f) << 32) ^ (uint)Mathf.FloorToInt(z / 120f);
        static readonly int SpeedId = Animator.StringToHash("Speed");

        void Awake() { instance = this; }

        // Everyone a car must not hit: walkers plus the player.
        public static List<Vector3> Walkers(bool includePlayer = true)
        {
            positions.Clear();
            if (instance != null) foreach (var w in instance.walkers) if (w.active && w.mode != Mode.Dead) positions.Add(w.pos);
            var gb = GameBootstrap.Instance; if (includePlayer && gb && gb.Player && !gb.Player.Frozen) positions.Add(gb.Player.transform.position);
            return positions;
        }

        // Gunfire nearby: civilians run, and anyone the player has wronged turns on them.
        public static void Alarm(Vector3 at, float range)
        {
            if (instance == null) return;
            foreach (var w in instance.walkers) if (w.active && w.mode == Mode.Walk && (w.pos - at).sqrMagnitude < range * range && w.actor.faction == Factions.Civilian) { w.mode = Mode.Flee; w.until = Time.time + 9; w.dir = Vector3.Dot(instance.Forward(w), w.pos - at) >= 0 ? w.dir : -w.dir; }
        }

        void Start()
        {
            world = WorldData.Load(); cast = CharacterCatalog.Instance;
            paths = new Vector3[world.paths.Length][]; cums = new float[world.paths.Length][];
            for (int i = 0; i < world.paths.Length; i++)
            {
                var p = world.paths[i].pts; var v = new Vector3[p.Length / 2]; var c = new float[v.Length];
                for (int k = 0; k < v.Length; k++) { v[k] = new Vector3(p[k * 2], 0.16f, p[k * 2 + 1]); if (k > 0) c[k] = c[k - 1] + Vector3.Distance(v[k - 1], v[k]); }
                paths[i] = v; cums[i] = c;
                for (int k = 0; k < v.Length; k++) { long key = CellKey(v[k].x, v[k].z); if (!pathCells.TryGetValue(key, out var list)) pathCells[key] = list = new List<int>(); if (list.Count == 0 || list[list.Count - 1] != i) list.Add(i); }
            }
            for (int i = 0; i < maxWalkers; i++) walkers.Add(new Walker());
        }

        Vector3 Forward(Walker w) { At(w.path, w.s, out var f); return f * w.dir; }

        string Pick(int zone, out bool unique)
        {
            unique = false;
            if (zone == 6) return "cyborg";
            double r = rnd.NextDouble();
            if (Turf.TryGetValue(zone, out var gang) && r < (zone == 1 ? 0.08 : 0.17)) return gang[rnd.Next(gang.Length)];   // crews add 1-2 more each, so this lands near a third
            // Gang leaders stay on their own turf: Big Bro only ever walks Overtown.
            if (zone == 3 && r < 0.2 && !inUse.Contains("bigbro") && GameBootstrap.Instance.CharacterId != "bigbro") { unique = true; return "bigbro"; }
            if (r > 0.9) return Roamers[rnd.Next(Roamers.Length)];
            // Everyone else on the street is an ordinary citizen, picked at random; the same face twice in one block is avoided where possible.
            string pick = Civilians[rnd.Next(Civilians.Length)];
            for (int k = 0; k < 4 && Visible(pick); k++) pick = Civilians[rnd.Next(Civilians.Length)];
            return pick;
        }

        bool Visible(string id) { foreach (var w in walkers) if (w.active && w.id == id) return true; return false; }

        void Update()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null || paths == null) return;
            var focus = gb.Player.transform.position; float dt = Time.deltaTime; var player = gb.Player.GetComponent<Actor>();
            var activeRealm = MirrorCity.ActiveStreet;
            if (realm != activeRealm)
            {
                foreach (var walker in walkers) if (walker.active) Release(walker);
                realm = activeRealm;
            }
            int budget = 6;
            bool lateNight = WorldTimeManager.MiamiNow.Hour < 5;
            foreach (var w in walkers)
            {
                if (w.active && (w.pos - focus).sqrMagnitude > (radius + 40) * (radius + 40)) Release(w);
                if (!w.active) { if (budget-- > 0) TrySpawn(w, focus, lateNight); continue; }
                if (w.mode == Mode.Dead) { if (Time.time > w.until) Release(w); else if (!w.actor.ragdolled) w.go.transform.rotation = Quaternion.Slerp(w.go.transform.rotation, Quaternion.Euler(-88, w.go.transform.eulerAngles.y, 0), 6 * dt); continue; }
                // Turf rule and retaliation.
                if (w.mode == Mode.Walk && player && !player.dead && w.actor.faction != Factions.Civilian && w.actor.faction != Factions.Police)
                {
                    float d2 = (w.pos - focus).sqrMagnitude;
                    float range = NoticeRange(gb.Player); int rep = GameState.Rep(w.actor.faction); var gf = w.actor.faction;
                    bool hostile = !Factions.Neutral(gb.CharacterId) && (Factions.AttacksIntruder(gf, District(w.pos), player.faction) || rep <= -40 && Factions.IsGang(gf));
                    if (hostile && rep >= 30 && !Factions.Rivals(gf, player.faction)) hostile = false;   // earned respect: they let you through
                    if (d2 < range * range && hostile && !gb.Player.InputLocked && !Story.Cinematics.Playing)
                    {
                        bool sworn = Factions.Rivals(gf, player.faction) || rep <= -40;
                        if (sworn || warnedBy == gf && Time.time - warnedAt > 6f && Time.time - warnedAt < 90f) { Engage(w, player, true); }
                        else if (warnedBy != gf || Time.time - warnedAt > 90f)
                        {
                            warnedBy = gf; warnedAt = Time.time; w.idleUntil = Time.time + 6;
                            if (Story.Missions.Instance) Story.Missions.Instance.ShowBark(Factions.Name(gf), Warn[rnd.Next(Warn.Length)]);
                        }
                    }
                }
                // Rival crews who cross paths fight it out (OT Boys/Ocho Kings, Dragons/Dogs); everyone nearby reacts.
                if (w.mode == Mode.Walk && Factions.IsGang(w.actor.faction) && Time.time > w.nextScan)
                {
                    w.nextScan = Time.time + 0.6f + (float)rnd.NextDouble() * 0.4f;
                    foreach (var o in walkers) if (o != w && o.active && o.mode != Mode.Dead && o.actor && Factions.Rivals(w.actor.faction, o.actor.faction) && (o.pos - w.pos).sqrMagnitude < 22 * 22) { Engage(w, o.actor, false); Engage(o, w.actor, false); break; }
                }
                if (w.mode == Mode.Fight) { Fight(w, dt); continue; }
                // Small routines: stop now and then to look at a window or chat with someone nearby, then carry on.
                if (w.mode == Mode.Walk && Time.time > w.nextIdle) { w.nextIdle = Time.time + 20 + (float)rnd.NextDouble() * 40; if (rnd.NextDouble() < 0.35) w.idleUntil = Time.time + 4 + (float)rnd.NextDouble() * 9; }
                if (w.mode == Mode.Walk && Time.time < w.idleUntil)
                {
                    Walker mate = null; foreach (var o in walkers) if (o != w && o.active && o.mode == Mode.Walk && (o.pos - w.pos).sqrMagnitude < 3.2f * 3.2f) { mate = o; break; }
                    if (mate != null && mate.idleUntil < w.idleUntil) mate.idleUntil = w.idleUntil;   // the other person stops to talk too
                    var look = mate != null ? mate.pos - w.pos : (warnedBy == w.actor.faction && Time.time - warnedAt < 6 ? focus - w.pos : Vector3.zero); look.y = 0;
                    if (look.sqrMagnitude > 0.01f) w.go.transform.rotation = Quaternion.Slerp(w.go.transform.rotation, Quaternion.LookRotation(look), 1 - Mathf.Exp(-5 * dt));
                    if (w.anim) w.anim.SetFloat(SpeedId, 0); continue;
                }
                var path = paths[w.path]; var cum = cums[w.path]; float len = cum[cum.Length - 1];
                float target = w.mode == Mode.Flee ? 4.4f : w.speed;
                if (w.mode == Mode.Flee && Time.time > w.until) w.mode = Mode.Walk;
                // Kerb check: if a car is close to the next few metres of the route, wait (at most 25 s).
                var ahead = At(w.path, Mathf.Clamp(w.s + w.dir * 4, 0, len), out _);
                bool carNear = w.mode == Mode.Walk && TrafficSystem.Instance != null && TrafficSystem.Instance.CarsNear(ahead, 9);
                if (carNear && w.wait < 25) { target = 0; w.wait += dt; } else if (!carNear) w.wait = 0;
                // People don't walk through each other or shove anyone: keep to the right of the footway (so oncoming
                // walkers pass side by side), slow behind someone slower, and stop and step aside for whoever is in the way.
                var here = At(w.path, w.s, out var f0); var fwd = f0 * w.dir; fwd.y = 0; if (fwd.sqrMagnitude > 0.0001f) fwd.Normalize();
                bool blocked = false;
                if (player != null && !player.dead) { var d = gb.Player.transform.position - w.pos; d.y = 0; if (d.sqrMagnitude < 1.6f * 1.6f && Vector3.Dot(d, fwd) > 0.1f) blocked = true; }
                if (!blocked) foreach (var o in walkers)
                {
                    if (o == w || !o.active || o.mode == Mode.Dead) continue; var d = o.pos - w.pos; d.y = 0; float dd = d.sqrMagnitude;
                    if (dd > 1.3f * 1.3f) continue;
                    if (Vector3.Dot(d, fwd) > 0.15f && (o.path != w.path || o.dir == w.dir)) { blocked = true; break; }   // someone right in front, same way or crossing
                }
                if (blocked) { target = 0; w.side = Mathf.MoveTowards(w.side, 1.6f, dt * 1.2f); }
                else w.side = Mathf.MoveTowards(w.side, 0.7f, dt * 0.6f);
                w.s += w.dir * target * dt;
                if (w.s < 0 || w.s > len) { w.dir = -w.dir; w.s = Mathf.Clamp(w.s, 0, len); }
                w.pos = At(w.path, w.s, out var f);
                { var right = Vector3.Cross(Vector3.up, f * w.dir); right.y = 0; if (right.sqrMagnitude > 0.0001f) w.pos += right.normalized * w.side; }
                var face = f * w.dir;
                w.go.transform.SetPositionAndRotation(w.pos, face.sqrMagnitude > 0.001f ? Quaternion.Slerp(w.go.transform.rotation, Quaternion.LookRotation(face), 1 - Mathf.Exp(-6 * dt)) : w.go.transform.rotation);
                if (w.anim)
                {
                    if (target == 0) w.anim.SetFloat(SpeedId, 0);
                    else w.anim.SetFloat(SpeedId, target, 0.15f, dt);
                }
            }
        }

        void Fight(Walker w, float dt)
        {
            var t = w.target; if (t == null || t.dead) { w.mode = Mode.Walk; return; }
            var to = t.transform.position - w.pos; float dist = to.magnitude; to.y = 0;
            if (dist > 55) { w.mode = Mode.Walk; return; }
            if (to.sqrMagnitude > 0.01f) w.go.transform.rotation = Quaternion.Slerp(w.go.transform.rotation, Quaternion.LookRotation(to), 1 - Mathf.Exp(-8 * dt));
            if (w.anim) w.anim.SetFloat(SpeedId, 0);
            if (Time.time < w.nextShot) return;
            w.nextShot = Time.time + Random.Range(0.55f, 1.2f);
            var muzzle = w.actor.Chest + w.go.transform.forward * 0.5f;
            if (Physics.Linecast(muzzle, t.Chest, out var hit, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore) && hit.distance < dist - 1.5f && hit.collider.GetComponentInParent<Actor>() != w.actor) return;
            if (w.actor.faction != Factions.Civilian && CharacterClasses.TryAbility(w.actor, t)) return;
            if (dist < 1.7f && w.actor.Class == CharacterClass.Brawler)
            {
                t.Damage(11, w.actor);
                return;
            }
            float accuracy = w.actor.Class == CharacterClass.Shooter ? 1.2f : 1f;
            bool lands = Random.value < accuracy * Mathf.Lerp(0.6f, 0.15f, dist / 45f);
            Fx.Tracer(muzzle, lands ? t.Chest : t.Chest + Random.insideUnitSphere * 1.5f, true); Sfx.At(Sfx.Shot(1.2f, 0.28f), muzzle, 0.6f, 160);
            Alarm(muzzle, 35); if (!t.isPlayer) Police.Investigate(muzzle);
            if (lands) t.Damage(5, w.actor);
        }

        Vector3 At(int pi, float s, out Vector3 f)
        {
            var p = paths[pi]; var c = cums[pi];
            int i = System.Array.BinarySearch(c, s); if (i < 0) i = ~i; i = Mathf.Clamp(i, 1, p.Length - 1);
            float seg = c[i] - c[i - 1], t = seg > 0 ? (s - c[i - 1]) / seg : 0;
            f = (p[i] - p[i - 1]).normalized;
            var point = Vector3.Lerp(p[i - 1], p[i], t);
            if (!realm) return point;
            f = MirrorCity.ReflectDirection(f);
            return realm.StreetPosition(point);
        }

        int District(Vector3 at)
        {
            var source = realm ? realm.SourcePosition(at) : at;
            return world.Zone(source.x, source.z);
        }

        void TrySpawn(Walker w, Vector3 focus, bool lateNight)
        {
            // Choose a footway from the grid cells around the player, so walkers appear where the player is.
            // Most people appear within a block or two (30–110 m) so the street you're on feels lived in; the rest fill the wider ring.
            float ang = (float)rnd.NextDouble() * Mathf.PI * 2, rr = rnd.NextDouble() < 0.7 ? 30 + (float)rnd.NextDouble() * 80 : 30 + (float)rnd.NextDouble() * (radius - 30);
            var sourceFocus = realm ? realm.SourcePosition(focus) : focus;
            if (!pathCells.TryGetValue(CellKey(sourceFocus.x + Mathf.Cos(ang) * rr, sourceFocus.z + Mathf.Sin(ang) * rr), out var near) || near.Count == 0) return;
            int pi = near[rnd.Next(near.Count)]; var p = paths[pi]; if (p.Length < 2) return;
            float len = cums[pi][cums[pi].Length - 1]; if (len < 10) return;
            float s = (float)rnd.NextDouble() * len; var pos = At(pi, s, out _);
            float d = (pos - focus).magnitude; if (d > radius || d < 30) return;
            if (realm ? !realm.GroundReady(pos) : CityStreamer.Instance && !CityStreamer.Instance.HasGroundNear(pos)) return;
            if (realm && (!Physics.Raycast(pos + Vector3.up * .6f, Vector3.down, out var ground, 1.25f,
                PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) || ground.normal.y < .75f)) return;
            int district = District(pos);
            if (lateNight && (district == 0 || district == 3 || district == 5) && rnd.NextDouble() < .6) return;
            var id = Pick(district, out bool unique);
            var go = cast ? cast.Spawn(id, pos, Quaternion.identity, transform) : null; if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var col = go.AddComponent<CapsuleCollider>(); col.height = 1.8f; col.radius = 0.3f; col.center = new Vector3(0, 0.9f, 0);
            var entry = cast.Get(id);
            w.actor = go.AddComponent<Actor>(); w.actor.Setup(id, entry != null ? entry.faction : Factions.Civilian, id == "cyborg" ? 120 : 100);
            var me = w; w.actor.onDamaged = (from, amt) =>
            {
                if (me.mode == Mode.Dead) return;
                if (from != null && from.isPlayer && !me.hurtByPlayer && Factions.IsGang(me.actor.faction)) { me.hurtByPlayer = true; GameState.AddRep(me.actor.faction, -3); }
                if (me.actor.faction == Factions.Civilian) { me.mode = Mode.Flee; me.until = Time.time + 12; } else if (from != null) { Engage(me, from, true); }
            };
            w.actor.onDied = from =>
            {
                me.mode = Mode.Dead; me.until = Time.time + 30; if (me.anim) me.anim.enabled = false; col.enabled = false;
                if (from != null && from.isPlayer)
                {
                    GameState.Cash += 5 + rnd.Next(30);
                    if (Factions.IsGang(me.actor.faction)) { GameState.AddRep(me.actor.faction, -10); foreach (var g in new[] { Factions.Scallywags, Factions.OchoKings, Factions.Dogs, Factions.OTBoys, Factions.Dragons }) if (Factions.Rivals(g, me.actor.faction)) GameState.AddRep(g, 3); }
                }
            };
            w.id = id; w.unique = unique; if (unique) inUse.Add(id); w.go = go; w.anim = go.GetComponentInChildren<Animator>();
            w.path = pi; w.s = s; w.dir = rnd.NextDouble() < 0.5 ? 1 : -1; w.speed = 1.25f + (float)rnd.NextDouble() * 0.45f; w.wait = 0; w.pos = pos; w.active = true; w.mode = Mode.Walk; w.target = null;
            w.hurtByPlayer = false; w.idleUntil = 0; w.nextIdle = Time.time + 10 + (float)rnd.NextDouble() * 30; w.nextScan = Time.time + 1;
            if (id == "bodyguard") w.actor.faction = Factions.Scallywags;   // Scallywag Industries security
            // gangs move in crews of two or three, walking together
            if (Factions.IsGang(w.actor.faction) && !unique && Turf.TryGetValue(District(pos), out var crew))
            {
                int buddies = 1 + rnd.Next(2);
                foreach (var b in walkers)
                {
                    if (buddies == 0) break; if (b.active || b == w) continue;
                    float bs = Mathf.Clamp(s - w.dir * (1.4f + buddies * 0.9f), 0, len); var bpos = At(pi, bs, out _);
                    var bid = crew[rnd.Next(crew.Length)]; var bgo = cast.Spawn(bid, bpos, Quaternion.identity, transform); if (bgo == null) break;
                    Make(b, bgo, bid, false); if (bid == "bodyguard") b.actor.faction = Factions.Scallywags;
                    b.path = pi; b.s = bs; b.dir = w.dir; b.speed = w.speed; b.side = buddies == 1 ? 1.3f : 0.4f; b.pos = bpos; buddies--;
                    crewNow.Add(b);
                }
                // About half the crews are hanging out on their block (a corner, a shopfront) for a few minutes before moving
                // on: they stand facing each other, and they're who you run into when you walk onto their turf.
                if (rnd.NextDouble() < 0.5)
                {
                    float until = Time.time + 60 + (float)rnd.NextDouble() * 120; crewNow.Add(w);
                    foreach (var m in crewNow) { m.idleUntil = until; m.nextIdle = until + 20; }
                }
                crewNow.Clear();
            }
        }

        // Shared setup for a walker's body (used for crew members spawned alongside a leader).
        void Make(Walker w, GameObject go, string id, bool unique)
        {
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var col = go.AddComponent<CapsuleCollider>(); col.height = 1.8f; col.radius = 0.3f; col.center = new Vector3(0, 0.9f, 0);
            var entry = cast.Get(id); w.actor = go.AddComponent<Actor>(); w.actor.Setup(id, entry != null ? entry.faction : Factions.Civilian, 100);
            var me = w;
            w.actor.onDamaged = (from, amt) => { if (me.mode == Mode.Dead) return; if (from != null && from.isPlayer && !me.hurtByPlayer && Factions.IsGang(me.actor.faction)) { me.hurtByPlayer = true; GameState.AddRep(me.actor.faction, -3); } if (from != null) Engage(me, from, true); };
            w.actor.onDied = from => { me.mode = Mode.Dead; me.until = Time.time + 30; if (me.anim) me.anim.enabled = false; col.enabled = false; if (from != null && from.isPlayer) { GameState.Cash += 5 + rnd.Next(30); if (Factions.IsGang(me.actor.faction)) GameState.AddRep(me.actor.faction, -10); } };
            w.id = id; w.unique = unique; w.go = go; w.anim = go.GetComponentInChildren<Animator>(); w.active = true; w.mode = Mode.Walk; w.target = null; w.wait = 0; w.hurtByPlayer = false;
            w.idleUntil = 0; w.nextIdle = Time.time + 10 + (float)rnd.NextDouble() * 30; w.nextScan = Time.time + 1;
        }

        static readonly string[] Warn = { "Wrong block. Turn around.", "You lost? Keep walking, the other way.", "This is our street. Last warning.", "Nobody invited you here." };

        // Start a fight; the rest of the crew within shouting distance joins in. Combat is capped so the city never turns into a war zone.
        void Engage(Walker w, Actor target, bool callCrew)
        {
            if (w.mode == Mode.Dead || target == null || target.dead || target == w.actor) return;
            if (w.mode != Mode.Fight && Fights >= 12) return;
            w.mode = Mode.Fight; w.target = target;
            if (!callCrew) return;
            foreach (var o in walkers) if (o != w && o.active && o.mode == Mode.Walk && o.actor && o.actor.faction == w.actor.faction && (o.pos - w.pos).sqrMagnitude < 25 * 25) { o.mode = Mode.Fight; o.target = target; }
        }

        internal static Actor TakeForAbduction(Vector3 observer, float beamMouth, float[] hull, out System.Action retire)
        {
            retire = null;
            if (!instance || hull == null || hull.Length != 4) return null;
            Walker selected = null;
            int candidates = 0;
            foreach (var walker in instance.walkers)
            {
                if (!walker.active || walker.mode is not (Mode.Walk or Mode.Flee) || !walker.actor ||
                    walker.actor.dead || walker.actor.invincible || walker.actor.isPlayer) continue;
                var point = walker.go.transform.position;
                if (point.x < hull[0]+3 || point.x > hull[2]-3 || point.z < hull[1]+3 || point.z > hull[3]-3 ||
                    point.y > beamMouth-8 || (observer-point).sqrMagnitude > 140f*140f) continue;
                float distance = beamMouth - point.y - 2.25f;
                if (Physics.Raycast(point + Vector3.up * 2.2f, Vector3.up, distance,
                    PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (Random.Range(0, ++candidates) == 0) selected = walker;
            }
            if (selected == null) return null;
            var owner = instance;
            var actor = selected.actor;
            string id = selected.id;
            bool unique = selected.unique;
            selected.active = false;
            selected.go = null;
            selected.actor = null;
            retire = () =>
            {
                if (owner && unique) owner.inUse.Remove(id);
                if (actor) Destroy(actor.gameObject);
            };
            return actor;
        }

        void Release(Walker w) { w.active = false; if (w.unique) inUse.Remove(w.id); if (w.go) Destroy(w.go); w.go = null; }

        public int Active { get { int n = 0; foreach (var w in walkers) if (w.active) n++; return n; } }
    }
}
