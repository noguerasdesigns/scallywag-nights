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

namespace ScallywagNights.Traffic
{
    public class Pedestrians : MonoBehaviour
    {
        public int maxWalkers = 46;
        public float radius = 170;
        static Pedestrians instance;
        static readonly List<Vector3> positions = new List<Vector3>();

        static readonly string[] Anywhere = { "bobbybeyond", "fi", "finley", "spy", "bigmama", "ingrid", "joshua", "bigbro", "twerker", "dex", "scallywag" };
        static readonly Dictionary<int, string[]> Turf = new Dictionary<int, string[]>
        {
            [2] = new[] { "dog1", "dog2", "dog3", "dog4" }, [3] = new[] { "otboy1", "otboy4", "otgirl2", "otgirl3" },
            [4] = new[] { "dragon1", "dragon2", "dragon3", "dragon4" }, [5] = new[] { "ochoking1", "ochoking2", "ochoking3", "ochoking4" },
        };
        static readonly string[] Roamers = { "outlander1", "outlander2", "outlander3", "outlander4" };

        enum Mode { Walk, Fight, Flee, Dead }
        class Walker { public GameObject go; public Animator anim; public Actor actor; public int path; public float s, dir, speed, wait, nextShot, until; public bool active, unique; public string id; public Vector3 pos; public Mode mode; public Actor target; }
        readonly List<Walker> walkers = new List<Walker>();
        readonly HashSet<string> inUse = new HashSet<string>();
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
            if (Turf.TryGetValue(zone, out var gang) && r < 0.5) return gang[rnd.Next(gang.Length)];
            if (r > 0.9) return Roamers[rnd.Next(Roamers.Length)];
            // Named characters are unique: never two of the same person on the street.
            for (int k = 0; k < 6; k++) { var id = Anywhere[rnd.Next(Anywhere.Length)]; if (!inUse.Contains(id) && id != GameBootstrap.Instance.CharacterId) { unique = true; return id; } }
            return Roamers[rnd.Next(Roamers.Length)];
        }

        void Update()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null || paths == null) return;
            var focus = gb.Player.transform.position; float dt = Time.deltaTime; var player = gb.Player.GetComponent<Actor>();
            int budget = 6;
            foreach (var w in walkers)
            {
                if (w.active && (w.pos - focus).sqrMagnitude > (radius + 40) * (radius + 40)) Release(w);
                if (!w.active) { if (budget-- > 0) TrySpawn(w, focus); continue; }
                if (w.mode == Mode.Dead) { if (Time.time > w.until) Release(w); else w.go.transform.rotation = Quaternion.Slerp(w.go.transform.rotation, Quaternion.Euler(-88, w.go.transform.eulerAngles.y, 0), 6 * dt); continue; }
                // Turf rule and retaliation.
                if (w.mode == Mode.Walk && player && !player.dead && w.actor.faction != Factions.Civilian && w.actor.faction != Factions.Police)
                {
                    float d2 = (w.pos - focus).sqrMagnitude;
                    if (d2 < 24 * 24 && Factions.AttacksIntruder(w.actor.faction, world.Zone(w.pos.x, w.pos.z), player.faction) && !gb.Player.InputLocked) { w.mode = Mode.Fight; w.target = player; }
                }
                if (w.mode == Mode.Fight) { Fight(w, dt); continue; }
                var path = paths[w.path]; var cum = cums[w.path]; float len = cum[cum.Length - 1];
                float target = w.mode == Mode.Flee ? 4.4f : w.speed;
                if (w.mode == Mode.Flee && Time.time > w.until) w.mode = Mode.Walk;
                // Kerb check: if a car is close to the next few metres of the route, wait (at most 25 s).
                var ahead = At(w.path, Mathf.Clamp(w.s + w.dir * 4, 0, len), out _);
                bool carNear = w.mode == Mode.Walk && TrafficSystem.Instance != null && TrafficSystem.Instance.CarsNear(ahead, 9);
                if (carNear && w.wait < 25) { target = 0; w.wait += dt; } else if (!carNear) w.wait = 0;
                w.s += w.dir * target * dt;
                if (w.s < 0 || w.s > len) { w.dir = -w.dir; w.s = Mathf.Clamp(w.s, 0, len); }
                w.pos = At(w.path, w.s, out var f);
                var face = f * w.dir;
                w.go.transform.SetPositionAndRotation(w.pos, face.sqrMagnitude > 0.001f ? Quaternion.Slerp(w.go.transform.rotation, Quaternion.LookRotation(face), 1 - Mathf.Exp(-6 * dt)) : w.go.transform.rotation);
                if (w.anim) w.anim.SetFloat(SpeedId, target, 0.15f, dt);
            }
        }

        void Fight(Walker w, float dt)
        {
            var t = w.target; if (t == null || t.dead) { w.mode = Mode.Walk; return; }
            var to = t.transform.position - w.pos; float dist = to.magnitude; to.y = 0;
            if (dist > 55) { w.mode = Mode.Walk; return; }
            if (to.sqrMagnitude > 0.01f) w.go.transform.rotation = Quaternion.Slerp(w.go.transform.rotation, Quaternion.LookRotation(to), 1 - Mathf.Exp(-8 * dt));
            if (w.anim) w.anim.SetFloat(SpeedId, 0, 0.1f, dt);
            if (Time.time < w.nextShot) return;
            w.nextShot = Time.time + Random.Range(0.55f, 1.2f);
            var muzzle = w.actor.Chest + w.go.transform.forward * 0.5f;
            if (Physics.Linecast(muzzle, t.Chest, out var hit, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore) && hit.distance < dist - 1.5f && hit.collider.GetComponentInParent<Actor>() != w.actor) return;
            bool lands = Random.value < Mathf.Lerp(0.6f, 0.15f, dist / 45f);
            Fx.Tracer(muzzle, lands ? t.Chest : t.Chest + Random.insideUnitSphere * 1.5f, true); Sfx.At(Sfx.Shot(1.2f, 0.28f), muzzle, 0.6f, 160);
            if (lands) t.Damage(5, w.actor);
        }

        Vector3 At(int pi, float s, out Vector3 f)
        {
            var p = paths[pi]; var c = cums[pi];
            int i = System.Array.BinarySearch(c, s); if (i < 0) i = ~i; i = Mathf.Clamp(i, 1, p.Length - 1);
            float seg = c[i] - c[i - 1], t = seg > 0 ? (s - c[i - 1]) / seg : 0;
            f = (p[i] - p[i - 1]).normalized;
            return Vector3.Lerp(p[i - 1], p[i], t);
        }

        void TrySpawn(Walker w, Vector3 focus)
        {
            // Choose a footway from the grid cells around the player, so walkers appear where the player is.
            if (!pathCells.TryGetValue(CellKey(focus.x + (float)(rnd.NextDouble() * 2 - 1) * radius, focus.z + (float)(rnd.NextDouble() * 2 - 1) * radius), out var near) || near.Count == 0) return;
            int pi = near[rnd.Next(near.Count)]; var p = paths[pi]; if (p.Length < 2) return;
            float len = cums[pi][cums[pi].Length - 1]; if (len < 10) return;
            float s = (float)rnd.NextDouble() * len; var pos = At(pi, s, out _);
            float d = (pos - focus).magnitude; if (d > radius || d < 30) return;
            if (CityStreamer.Instance && !CityStreamer.Instance.HasGroundNear(pos)) return;
            var id = Pick(world.Zone(pos.x, pos.z), out bool unique);
            var go = cast ? cast.Spawn(id, pos, Quaternion.identity, transform) : null; if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var col = go.AddComponent<CapsuleCollider>(); col.height = 1.8f; col.radius = 0.3f; col.center = new Vector3(0, 0.9f, 0);
            var entry = cast.Get(id);
            w.actor = go.AddComponent<Actor>(); w.actor.Setup(id, entry != null ? entry.faction : Factions.Civilian, id == "cyborg" ? 120 : 100);
            var me = w; w.actor.onDamaged = (from, amt) => { if (me.mode == Mode.Dead) return; if (me.actor.faction == Factions.Civilian) { me.mode = Mode.Flee; me.until = Time.time + 12; } else if (from != null) { me.mode = Mode.Fight; me.target = from; } };
            w.actor.onDied = from => { me.mode = Mode.Dead; me.until = Time.time + 12; if (me.anim) me.anim.enabled = false; col.enabled = false; if (from != null && from.isPlayer) GameState.Cash += 5 + rnd.Next(30); };
            w.id = id; w.unique = unique; if (unique) inUse.Add(id); w.go = go; w.anim = go.GetComponentInChildren<Animator>();
            w.path = pi; w.s = s; w.dir = rnd.NextDouble() < 0.5 ? 1 : -1; w.speed = 1.25f + (float)rnd.NextDouble() * 0.45f; w.wait = 0; w.pos = pos; w.active = true; w.mode = Mode.Walk; w.target = null;
        }

        void Release(Walker w) { w.active = false; if (w.unique) inUse.Remove(w.id); if (w.go) Destroy(w.go); w.go = null; }

        public int Active { get { int n = 0; foreach (var w in walkers) if (w.active) n++; return n; } }
    }
}
