// The mechanised Miami police. A wanted level (0-5) rises with crimes and decays when the player lies low.
// Responders scale with the level: cyborg units first, then drones (level 2+), then a mech (level 4+).
// The Port of Miami is police territory: anyone who is not police is treated as wanted the moment they enter.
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
        class Unit { public Kind kind; public GameObject go; public Actor actor; public CharacterController cc; public float nextShot, bob; }
        readonly List<Unit> units = new List<Unit>();
        Actor player; float nextSpawn; bool inPort;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Heat = 0; lastCrime = -99; }
        void Awake() { Instance = this; Heat = 0; lastCrime = -99; }   // statics survive play sessions when domain reload is off

        public static void Gunfire(Vector3 at) { Add(0.12f); }
        // Someone else's shooting near the player: the machines respond, but it never climbs past one star on its own.
        public static void Disturbance(Vector3 at) { if (Heat < 1f) { Heat = Mathf.Min(1f, Heat + 0.05f); lastCrime = Time.time; } }
        public static void Crime(Actor victim, bool killed)
        {
            if (victim == null || victim.isPlayer) return;
            float h = victim.faction == Factions.Police ? 1.2f : victim.faction == Factions.Civilian ? 0.6f : 0.25f;
            Add(killed ? h * 2 : h);
        }
        static void Add(float h) { Heat = Mathf.Min(5.99f, Heat + h); lastCrime = Time.time; }
        public static void Clear() { Heat = 0; }
        public int UnitCount => units.Count;

        void Update()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return;
            if (player == null) player = gb.Player.GetComponent<Actor>(); if (player == null) return;
            var pp = gb.Player.transform.position; var w = WorldData.Load();
            bool port = w.Zone(pp.x, pp.z) == 6 && player.faction != Factions.Police;
            if (port && !inPort) GameState.ShowBanner("RESTRICTED · POLICE TERRITORY", 4);
            inPort = port; if (port) { Heat = Mathf.Max(Heat, 3.2f); lastCrime = Time.time; }
            if (Time.time - lastCrime > 14) Heat = Mathf.Max(0, Heat - Time.deltaTime * 0.12f);
            int level = Wanted;
            int wantCy = level == 0 ? 0 : 1 + level * 3 / 2, wantDr = level >= 2 ? level - 1 : 0, wantMe = level >= 4 ? 1 : 0;
            if (Time.time > nextSpawn && !player.dead)
            {
                nextSpawn = Time.time + 1.6f;
                if (Count(Kind.Cyborg) < wantCy) Spawn(Kind.Cyborg, pp); else if (Count(Kind.Drone) < wantDr) Spawn(Kind.Drone, pp); else if (Count(Kind.Mech) < wantMe) Spawn(Kind.Mech, pp);
            }
            for (int i = units.Count - 1; i >= 0; i--)
            {
                var u = units[i]; var pos = u.go.transform.position; var to = pp - pos; float dist = to.magnitude; to.y = 0;
                if (u.actor.dead || level == 0 && dist > 70 || dist > 260) { if (u.actor.dead) GameState.Cash += u.kind == Kind.Mech ? 120 : 15; Destroy(u.go, u.actor.dead ? 4 : 0); units.RemoveAt(i); continue; }
                var dir = to.sqrMagnitude > 0.01f ? to.normalized : u.go.transform.forward;
                u.go.transform.rotation = Quaternion.Slerp(u.go.transform.rotation, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-5 * Time.deltaTime));
                float keep = u.kind == Kind.Mech ? 16 : u.kind == Kind.Drone ? 12 : 9, speed = u.kind == Kind.Mech ? 3.2f : u.kind == Kind.Drone ? 9 : 4.6f;
                Vector3 move = level > 0 ? (dist > keep ? dir : dist < keep * 0.6f ? -dir : Vector3.zero) * speed : -dir * speed;
                if (u.kind == Kind.Drone) { u.bob += Time.deltaTime; var target = new Vector3(pos.x + move.x * Time.deltaTime, pp.y + 9 + Mathf.Sin(u.bob * 1.3f), pos.z + move.z * Time.deltaTime); u.go.transform.position = Vector3.Lerp(pos, target, 0.9f); }
                else if (u.cc) u.cc.Move((move + Vector3.down * 9f) * Time.deltaTime);
                if (level > 0 && !player.dead && Time.time > u.nextShot && dist < (u.kind == Kind.Mech ? 55 : 36))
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

        int Count(Kind k) { int n = 0; foreach (var u in units) if (u.kind == k) n++; return n; }

        void Spawn(Kind kind, Vector3 pp)
        {
            var ts = Traffic.TrafficSystem.Instance; var a = Random.insideUnitCircle.normalized * Random.Range(42f, 60f); var at = pp + new Vector3(a.x, 0, a.y);
            if (ts != null && ts.LaneTotal > 0) { int li = ts.NearestLane(at, out float s); if (li >= 0) { ts.PointAt(ts.GetLane(li), s, out var p, out _); if ((p - pp).magnitude > 25) at = p; } }
            at.y = Mathf.Max(0.3f, at.y + 0.3f);
            var root = new GameObject(kind == Kind.Mech ? "Police Mech" : kind == Kind.Drone ? "Police Drone" : "Cyborg Unit"); root.transform.position = kind == Kind.Drone ? at + Vector3.up * 10 : at;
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
            if (kind == Kind.Drone) { var sc = root.AddComponent<SphereCollider>(); sc.radius = Mathf.Max(0.5f, b.extents.magnitude * 0.6f); sc.center = Vector3.up * height * 0.5f; }
            else { u.cc = root.AddComponent<CharacterController>(); u.cc.height = height; u.cc.radius = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) * 0.7f, 0.3f, 1.6f); u.cc.center = Vector3.up * height * 0.5f; u.cc.stepOffset = Mathf.Min(0.5f, height * 0.3f); }
            var lightGo = new GameObject("Beacon"); lightGo.transform.SetParent(root.transform, false); lightGo.transform.localPosition = Vector3.up * (height + 0.2f);
            var l = lightGo.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(0.2f, 0.4f, 1f); l.range = 10; l.intensity = 600; lightGo.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            u.nextShot = Time.time + 2.5f; units.Add(u);
        }
    }
}
