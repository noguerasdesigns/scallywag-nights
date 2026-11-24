// Unscripted free-roam events (Phase 4): OT Boys hitting an Ocho Kings shipment, the Dogs raiding a Dragons weapons stash,
// Dragons on a covert job, Outlanders ambushing a traveller (and raising the dead to fight for them), police drones
// probing, and gang couriers moving product. One event at a time, only between missions, placed ahead of the player on
// real footway and announced with the cross streets. The player can join in, walk away, or find the aftermath; helping a
// side moves reputation. Nothing here touches authored mission outcomes, and every object is cleaned up afterwards.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Game;
using ScallywagNights.Story;
using ScallywagNights.Characters;

namespace ScallywagNights.World
{
    public class FactionEvents : MonoBehaviour
    {
        public static FactionEvents Instance { get; private set; }
        public static string TestForce;   // test hook: start this kind next frame
        float nextEvent; Ev active;

        class Ev
        {
            public string kind, banner, sideA, sideB; public Vector3 at; public float started, ended = -1; public bool announced;
            public readonly List<Brawler> a = new List<Brawler>(), b = new List<Brawler>(); public readonly List<GameObject> props = new List<GameObject>();
            public readonly HashSet<string> playerHit = new HashSet<string>();
        }

        void Awake() { Instance = this; nextEvent = Time.time + 30f; }

        public string Status()
        {
            if (active == null) return $"none (next in {Mathf.Max(0, nextEvent - Time.time):F0}s)";
            int la = 0, lb = 0; foreach (var x in active.a) if (x && !x.Dead) la++; foreach (var x in active.b) if (x && !x.Dead) lb++;
            var pp = GameBootstrap.Instance.Player.transform.position;
            return $"{active.kind} at {active.at} ({(active.at - pp).magnitude:F0} m) {active.sideA} {la}/{active.a.Count} vs {active.sideB} {lb}/{active.b.Count} ended {active.ended >= 0} '{active.banner}'";
        }

        void Update()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null || MainMenu.Open) return; var pp = gb.Player.transform.position;
            if (active != null) { Tick(active, pp); return; }
            bool calm = (Missions.Instance == null || Missions.Instance.Current == null) && !Cinematics.Playing && !Dialogue.Active && Police.Wanted == 0 && pp.y < 25f;
            if (TestForce != null || calm && Time.time > nextEvent && CityStreamer.Instance && CityStreamer.Instance.InitialAreaReady)
            {
                var k = TestForce; TestForce = null; nextEvent = Time.time + Random.Range(75f, 140f);
                Begin(k ?? Pick(WorldData.Load().Zone(pp.x, pp.z)), pp, gb.Player.Yaw);
            }
        }

        static string Pick(int zone)
        {
            float r = Random.value;
            switch (zone)
            {
                case 3: case 5: return r < 0.6f ? "shipment" : r < 0.8f ? "courier" : "probe";
                case 2: return r < 0.55f ? "raid" : r < 0.75f ? "courier" : "probe";
                case 4: return r < 0.45f ? "covert" : r < 0.75f ? "raid" : "courier";
                case 6: return "probe";
                default: return r < 0.4f ? "ambush" : r < 0.7f ? "courier" : "probe";
            }
        }

        void Begin(string kind, Vector3 pp, float yaw)
        {
            // somewhere ahead of the player, out of immediate sight, on a real footway that has streamed in
            Vector3 at = pp; bool ok = false;
            for (int i = 0; i < 8 && !ok; i++)
            {
                var dir = Quaternion.Euler(0, yaw + Random.Range(-70f, 70f), 0) * Vector3.forward; var c = Anchors.Footway(pp + dir * Random.Range(60f, 95f));
                if ((c - pp).magnitude > 40 && (CityStreamer.Instance == null || CityStreamer.Instance.HasGroundNear(c))) { at = c; ok = true; }
            }
            if (!ok) return;
            var e = new Ev { kind = kind, at = at, started = Time.time }; string where = StreetNames.CrossStreets(at) ?? "nearby";
            switch (kind)
            {
                case "shipment":
                    e.sideA = Factions.OchoKings; e.sideB = Factions.OTBoys; e.banner = $"OT Boys are hitting an Ocho Kings shipment · {where}";
                    e.props.Add(Crate(at)); Crew(e.a, e.sideA, new[] { "ochoking1", "ochoking2", "ochoking3" }, at, 2.5f); Crew(e.b, e.sideB, new[] { "otboy1", "otboy4", "otgirl2" }, at + Away(at, pp) * 14f, 3f);
                    break;
                case "raid":
                    e.sideA = Factions.Dragons; e.sideB = Factions.Dogs; e.banner = $"The Dogs are raiding a Dragons weapons stash · {where}";
                    e.props.Add(Crate(at)); e.props.Add(Crate(at + Vector3.right * 1.1f)); Crew(e.a, e.sideA, new[] { "dragon1", "dragon2" }, at, 2f); Crew(e.b, e.sideB, new[] { "dog1", "dog2", "dog3" }, at + Away(at, pp) * 15f, 2.5f);
                    break;
                case "covert":
                    e.sideA = Factions.Dragons; e.banner = $"Dragons are moving quietly · {where}";
                    Crew(e.a, e.sideA, new[] { "dragon3", "dragon4" }, at, 1.5f); foreach (var d in e.a) { d.stealthy = true; d.walkTo = Anchors.Footway(at + Away(at, pp) * 40f); d.passive = true; }
                    break;
                case "ambush":
                    e.sideA = Factions.Civilian; e.sideB = Factions.Outlanders; e.banner = $"Outlanders are jumping a traveller · {where}";
                    Crew(e.a, e.sideA, new[] { "ingrid" }, at, 0); Crew(e.b, e.sideB, new[] { "outlander2", "outlander3" }, at + Away(at, pp) * 9f, 2f);
                    foreach (var v in e.a) v.passive = true;
                    break;
                case "courier":
                    {
                        int z = WorldData.Load().Zone(at.x, at.z); string f = z == 3 ? Factions.OTBoys : z == 5 ? Factions.OchoKings : z == 2 ? Factions.Dogs : z == 4 ? Factions.Dragons : Factions.Outlanders;
                        string id = f == Factions.OTBoys ? "otboy1" : f == Factions.OchoKings ? "ochoking2" : f == Factions.Dogs ? "dog2" : f == Factions.Dragons ? "dragon2" : "outlander3";
                        e.sideA = f; e.banner = $"{Factions.Name(f)} courier on the move · {where}";
                        Crew(e.a, f, new[] { id, id }, at, 1.2f); var to = Anchors.Footway(at + Away(at, pp) * 90f); foreach (var c in e.a) { c.walkTo = to; c.passive = true; }
                        if (e.a.Count > 0) { var box = Crate(e.a[0].transform.position); box.transform.SetParent(e.a[0].transform, true); box.transform.localPosition = new Vector3(0, 1.0f, 0.45f); box.transform.localScale = new Vector3(0.5f, 0.35f, 0.4f); e.props.Add(box); }
                    }
                    break;
                case "probe":
                    e.banner = $"Police drone sweeping the block · {where}"; Police.Investigate(at);
                    break;
                default: return;
            }
            // the two sides are at war; anyone the player shoots answers back
            foreach (var x in e.a) { x.enemies.Add(e.sideB ?? "-"); x.ev = e; }
            foreach (var x in e.b) { x.enemies.Add(e.sideA ?? "-"); x.ev = e; }
            if (kind is "covert" or "raid" && HologramNetwork.Instance)
                HologramNetwork.Instance.Hijack(WorldData.Load().Zone(at.x, at.z),
                    kind == "covert" ? Factions.Dragons : Factions.Dogs, 18f);
            active = e; Debug.Log($"[events] {kind} at {at} ({e.banner})");
        }

        static Vector3 Away(Vector3 at, Vector3 pp) { var d = at - pp; d.y = 0; d = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward; return Quaternion.Euler(0, Random.Range(-35f, 35f), 0) * d; }

        GameObject Crate(Vector3 at)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube); c.name = "Shipment"; c.transform.position = Anchors.Ground(at) + Vector3.up * 0.45f; c.transform.localScale = new Vector3(1.0f, 0.9f, 0.8f);
            var wa = WorldAssets.Instance; if (wa) c.GetComponent<Renderer>().sharedMaterial = wa.containerB ? wa.containerB : wa.metalDark; return c;
        }

        void Crew(List<Brawler> list, string faction, string[] ids, Vector3 at, float spread)
        {
            for (int i = 0; i < ids.Length; i++)
            {
                var p = Anchors.Footway(at + Quaternion.Euler(0, i * 360f / ids.Length, 0) * Vector3.forward * spread); if (spread <= 0) p = at;
                var br = Brawler.Spawn(ids[i], p, Random.Range(0, 360f), faction, transform); if (br) list.Add(br);
            }
        }

        void Tick(Ev e, Vector3 pp)
        {
            float d = (e.at - pp).magnitude;
            if (!e.announced && d < 65) { e.announced = true; if (!string.IsNullOrEmpty(e.banner)) GameState.ShowBanner(e.banner.ToUpperInvariant(), 5); }
            int la = 0, lb = 0; foreach (var x in e.a) if (x && !x.Dead) la++; foreach (var x in e.b) if (x && !x.Dead) lb++;
            bool fight = e.a.Count > 0 && e.b.Count > 0;
            if (e.ended < 0)
            {
                bool over = fight ? la == 0 || lb == 0 : (e.kind == "probe" ? Time.time - e.started > 35 : la == 0 || Arrived(e.a));
                if (over || Time.time - e.started > 150) { e.ended = Time.time; Resolve(e, la, lb); }
            }
            // gone: once the player is far away, or a while after it ended (bodies and crates stay as the aftermath until then)
            if (d > 230 || e.ended >= 0 && Time.time - e.ended > 75) { Cleanup(e); active = null; }
        }

        static bool Arrived(List<Brawler> l) { foreach (var x in l) if (x && !x.Dead && x.walkTo.HasValue) return false; return true; }

        void Resolve(Ev e, int la, int lb)
        {
            string winner = e.a.Count > 0 && e.b.Count > 0 ? (la > 0 && lb == 0 ? e.sideA : lb > 0 && la == 0 ? e.sideB : null) : null;
            // helping: the player hurt the side that lost while the winners were still standing
            if (winner != null && Factions.IsGang(winner)) { string loser = winner == e.sideA ? e.sideB : e.sideA; if (e.playerHit.Contains(loser) && !e.playerHit.Contains(winner)) { GameState.AddRep(winner, 8); GameState.ShowBanner($"{Factions.Name(winner)} saw you back them up · reputation +8", 4); } }
            if (winner != null) Debug.Log($"[events] {e.kind} resolved: {Factions.Name(winner)} held"); else Debug.Log($"[events] {e.kind} resolved");
        }

        void Cleanup(Ev e)
        {
            foreach (var x in e.a) if (x) Destroy(x.gameObject); foreach (var x in e.b) if (x) Destroy(x.gameObject); foreach (var g in e.props) if (g) Destroy(g);
            foreach (var r in raised) if (r) Destroy(r.gameObject); raised.Clear();
        }

        // Outlanders are necromancers: whoever they kill gets back up a few seconds later and fights for them, with the class
        // they had in life (a shooter keeps shooting; the Ninja would keep his blades).
        readonly List<Brawler> raised = new List<Brawler>();
        public void Raise(Brawler dead)
        {
            if (active == null || dead == null || Factions.Invincible(dead.actor.characterId)) return;
            bool necromancer = false; foreach (var o in active.b) if (o && !o.Dead && o.faction == Factions.Outlanders && (o.transform.position - dead.transform.position).magnitude < 25) necromancer = true;
            if (!necromancer) return;
            StartCoroutine(RaiseLater(dead));
        }
        System.Collections.IEnumerator RaiseLater(Brawler dead)
        {
            yield return new WaitForSeconds(3f); if (dead == null || active == null) yield break;
            var br = Brawler.Spawn(dead.actor.characterId, dead.transform.position, dead.transform.eulerAngles.y, Factions.Outlanders, transform); if (br == null) yield break;
            br.name = "Raised " + br.name; br.raised = true; br.ev = active; br.hatesPlayer = true; br.enemies.Add(Factions.Civilian);
            foreach (var rend in br.GetComponentsInChildren<Renderer>()) foreach (var m in rend.materials) if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * new Color(0.55f, 0.85f, 0.6f));
            Destroy(dead.gameObject); raised.Add(br); active.b.Add(br); GameState.ShowBanner("THE DEAD GET BACK UP · Outlander necromancy", 3);
        }

        public void PlayerHit(Brawler who) { if (active != null && who.faction != null) active.playerHit.Add(who.faction); }
    }

    // A fighter for free-roam events: walks, stands guard, fights the other side and anyone who shoots them. Same shooting
    // model as street gangs, so combat stays consistent; capped by the event system, not simulated when nobody is near.
    public class Brawler : MonoBehaviour
    {
        public Actor actor; public string faction; public readonly HashSet<string> enemies = new HashSet<string>();
        public bool hatesPlayer, stealthy, passive, raised; public Vector3? walkTo; internal object ev;
        Animator anim; CharacterController cc; Actor target; float nextShot, nextThink, deadAt, phase; static readonly int SpeedId = Animator.StringToHash("Speed");
        public bool Dead => actor == null || actor.dead;

        public static Brawler Spawn(string id, Vector3 at, float yaw, string faction, Transform parent)
        {
            var cast = CharacterCatalog.Instance; if (cast == null) return null;
            if (Factions.Invincible(id)) return null;   // God Tier never fight in street events
            var root = new GameObject(cast.Get(id)?.displayName ?? id); root.transform.SetParent(parent, false); root.transform.SetPositionAndRotation(Anchors.Ground(at) + Vector3.up * 0.05f, Quaternion.Euler(0, yaw, 0));
            var model = cast.Spawn(id, root.transform.position, root.transform.rotation, root.transform); if (model == null) { Destroy(root); return null; }
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var b = root.AddComponent<Brawler>(); b.faction = faction;
            b.cc = root.AddComponent<CharacterController>(); b.cc.height = 1.8f; b.cc.radius = 0.3f; b.cc.center = new Vector3(0, 0.9f, 0); b.cc.stepOffset = 0.4f;
            b.actor = root.AddComponent<Actor>(); b.actor.Setup(id, faction, 100);
            b.anim = model.GetComponentInChildren<Animator>(); if (b.anim) { b.anim.SetBool("Grounded", true); b.anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms; }
            b.actor.onDamaged = (from, amt) => { if (from == null) return; if (from.isPlayer) { b.hatesPlayer = true; b.passive = false; if (FactionEvents.Instance) FactionEvents.Instance.PlayerHit(b); } if (!b.passive) b.target = from; };
            b.actor.onDied = from =>
            {
                b.deadAt = Time.time; if (b.anim) b.anim.enabled = false; b.cc.enabled = false;
                if (from != null && from.isPlayer) { Police.Crime(b.actor, true); if (Factions.IsGang(faction)) GameState.AddRep(faction, -6); }
                if (from != null && from.faction == Factions.Outlanders && FactionEvents.Instance) FactionEvents.Instance.Raise(b);
            };
            b.phase = Random.value * 6.28f; b.nextThink = Time.time + Random.Range(0f, 0.4f); b.nextShot = Time.time + Random.Range(0.8f, 1.6f);
            return b;
        }

        void Update()
        {
            if (Dead) { if (Time.time - deadAt < 1 && !actor.ragdolled) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(-88, transform.eulerAngles.y, 0), 5 * Time.deltaTime); return; }
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return; float dt = Time.deltaTime; var pos = transform.position;
            if ((gb.Player.transform.position - pos).sqrMagnitude > 200 * 200) return;   // nobody near: don't simulate
            if (Time.time > nextThink) { nextThink = Time.time + 0.4f; Think(gb); }
            Vector3 move = Vector3.zero;
            if (target != null && !target.dead)
            {
                var to = target.transform.position - pos; float dist = to.magnitude; to.y = 0;
                if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1 - Mathf.Exp(-8 * dt));
                if (dist > 14) move = to.normalized * 3.4f; else if (dist < 6) move = -to.normalized * 2.2f;
                else move = Quaternion.Euler(0, 90, 0) * to.normalized * Mathf.Sin(Time.time * 0.8f + phase) * 1.6f;   // strafe a little instead of standing still
                if (Time.time > nextShot && dist < 40) Shoot(target, dist);
            }
            else if (walkTo.HasValue)
            {
                var to = walkTo.Value - pos; to.y = 0; if (to.magnitude < 1.5f) walkTo = null;
                else { move = to.normalized * (stealthy ? 1.1f : 1.5f); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1 - Mathf.Exp(-6 * dt)); }
            }
            var beforeMove = transform.position;
            if (cc.enabled) cc.Move((move + Vector3.down * 9f) * dt);
            if (anim)
            {
                var displacement = transform.position - beforeMove;
                float speed = Mathf.Min(new Vector2(move.x, move.z).magnitude,
                    new Vector2(displacement.x, displacement.z).magnitude / Mathf.Max(dt, .001f));
                if (speed < .025f) anim.SetFloat(SpeedId, 0);
                else anim.SetFloat(SpeedId, speed, .15f, dt);
            }
            if (anim) anim.SetBool("Crouch", stealthy && target == null);
        }

        void Think(GameBootstrap gb)
        {
            if (target != null && !target.dead && (target.transform.position - transform.position).sqrMagnitude < 50 * 50) return;
            target = null; var player = gb.Player.GetComponent<Actor>(); float best = 32;
            if (hatesPlayer && player && !player.dead) { float d = (player.transform.position - transform.position).magnitude; if (d < 45) { target = player; best = d; } }
            if (passive) return;
            foreach (var a in Actor.All)
            {
                if (a == null || a.dead || a == actor || a.isPlayer || !enemies.Contains(a.faction) || Factions.Invincible(a.characterId)) continue;
                float d = (a.transform.position - transform.position).magnitude; if (d < best) { best = d; target = a; }
            }
        }

        void Shoot(Actor t, float dist)
        {
            nextShot = Time.time + Random.Range(0.6f, 1.25f);
            var muzzle = actor.Chest + transform.forward * 0.5f;
            if (Physics.Linecast(muzzle, t.Chest, out var hit, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore) && hit.distance < dist - 1.5f && hit.collider.GetComponentInParent<Actor>() != actor && hit.collider.GetComponentInParent<Actor>() != t) return;
            bool lands = Random.value < Mathf.Lerp(0.5f, 0.12f, dist / 40f);
            Fx.Tracer(muzzle, lands ? t.Chest : t.Chest + Random.insideUnitSphere * 1.5f, true); Sfx.At(Sfx.Shot(1.15f, 0.28f), muzzle, 0.6f, 160);
            Traffic.Pedestrians.Alarm(muzzle, 35);
            if (!t.isPlayer) Police.Investigate(muzzle);
            if (lands) t.Damage(t.isPlayer ? 4 : 12, actor);
        }
    }
}
