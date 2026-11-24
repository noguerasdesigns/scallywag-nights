// People spawned by missions, with real behaviour:
//  Hostile  , fights the player and companions: keeps a fighting distance, strafes, falls back when hurt,
//              only shoots with line of sight, and calls out.
//  Guard    , patrols around a post; sees with a cone (range, field of view, line of sight). A detection meter
//              fills while the player is seen (faster when close, slower when crouched); full = alarm.
//  Target   , like a guard but the mission's mark; Damien sedates them from behind (G) while unseen.
//  Companion, follows the player, fights hostiles in sight, regroups when the player moves on.
//  Neutral  , stands and talks (mission contacts).
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Characters;
using ScallywagNights.Game;

namespace ScallywagNights.Story
{
    public class MissionNPC : MonoBehaviour
    {
        public enum Role { Neutral, Hostile, Guard, Target, Companion }
        public Role role; public string displayName, faction; public Actor actor; public Animator anim;
        public float detection; public bool alerted, sedated, takenDown, held; public Vector3? runTo; public System.Action<MissionNPC> onAlarm;   // held: in someone's grip, not moving   // runTo: a robber heading for the loot rather than the fight
        public static readonly List<MissionNPC> All = new List<MissionNPC>();
        public bool stationary;
        float homeYaw, fidgetYaw, nextFidget; CharacterController cc; Vector3 home; float nextShot, strafe, nextThink, barkAt, deadAt, patrolAngle; Vector3 goal; Actor enemy;
        static readonly int SpeedId = Animator.StringToHash("Speed");

        public static MissionNPC Spawn(string character, Vector3 at, float yaw, Role role, string faction, string name, Transform parent)
        {
            var cast = CharacterCatalog.Instance; if (cast == null) return null;
            // Canon: God Tier characters can never be made into enemies or marks, whatever the mission data says.
            if (Canon.GodTier(character) && role != Role.Neutral && role != Role.Companion) { Debug.LogError($"[canon] refused to spawn God Tier '{character}' as {role}"); role = Role.Neutral; }
            var root = new GameObject(name ?? character); root.transform.SetParent(parent, false); root.transform.SetPositionAndRotation(Anchors.Ground(at) + Vector3.up * 0.05f, Quaternion.Euler(0, yaw, 0));
            var model = cast.Spawn(character, root.transform.position, root.transform.rotation, root.transform);
            var n = root.AddComponent<MissionNPC>(); n.role = role; n.faction = faction; n.displayName = name ?? ((role == Role.Guard || role == Role.Hostile) ? Factions.Name(faction) : (cast.Get(character)?.displayName ?? character));   // rank-and-file never borrow a named character's identity
            n.cc = root.AddComponent<CharacterController>(); n.cc.height = 1.8f; n.cc.radius = 0.3f; n.cc.center = new Vector3(0, 0.9f, 0); n.cc.stepOffset = 0.4f;
            n.actor = root.AddComponent<Actor>(); n.actor.Setup(character, faction, role == Role.Companion ? 160 : role == Role.Target ? 120 : 100);
            n.anim = model ? model.GetComponentInChildren<Animator>() : null; if (n.anim) { n.anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; n.anim.SetBool("Grounded", true); }
            n.home = root.transform.position; n.homeYaw = n.fidgetYaw = yaw; n.nextFidget = Time.time + Random.Range(2f, 6f); n.patrolAngle = Random.value * 6.28f;
            n.actor.onDamaged = (from, amt) => { if (from != null && from != n.actor) { n.enemy = from; if (role == Role.Guard || role == Role.Target) n.Alarm(); } };
            n.actor.onDied = from => { n.deadAt = Time.time; if (n.anim) n.anim.enabled = false; n.cc.enabled = false; if (from != null && from.isPlayer) Police.Crime(n.actor, true); };
            return n;
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public bool Dead => actor != null && actor.dead;
        public void Rehome() { home = transform.position; homeYaw = fidgetYaw = transform.eulerAngles.y; }
        public void Alarm() { if (alerted || sedated || Dead) return; alerted = true; detection = 1; onAlarm?.Invoke(this); Bark("alarm"); }

        void Bark(string set)
        {
            if (Time.time < barkAt) return; barkAt = Time.time + 6;
            var line = StoryFile.Load().Bark(set); if (line != null && Missions.Instance) Missions.Instance.ShowBark(displayName, line);
        }

        public void Sedate()
        {
            sedated = true; actor.dead = true; if (anim) anim.enabled = false; cc.enabled = false; deadAt = Time.time;
            // they go limp and fold down where they stand
            if (Ragdoll.Kill(actor, actor.Chest, -transform.forward * .3f, 0)) actor.ragdolled = true;
            else { transform.rotation = Quaternion.Euler(-85, transform.eulerAngles.y, 0); transform.position += Vector3.up * 0.25f; }
        }

        // A silent takedown from behind: the target drops without a shot fired, so nobody calls the police.
        public void Takedown() { if (Factions.Invincible(actor.characterId)) return; takenDown = true; actor.invincible = false; actor.health = 0; actor.dead = true; if (anim) anim.enabled = false; cc.enabled = false; deadAt = Time.time; if (Ragdoll.Kill(actor, transform.position + Vector3.up * 1.3f, -transform.forward * 0.8f, 0)) actor.ragdolled = true; else { transform.rotation = Quaternion.Euler(-85, transform.eulerAngles.y, 0); transform.position += Vector3.up * 0.25f; } }

        void Update()
        {
            if (Dead || sedated)
            {
                if (!sedated && Time.time - deadAt < 1 && !actor.ragdolled) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(-88, transform.eulerAngles.y, 0), 5 * Time.deltaTime);
                return;
            }
            if (held) { detection = 0; return; }
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return; var player = gb.Player.GetComponent<Actor>(); var pp = gb.Player.transform.position;
            float dt = Time.deltaTime; Vector3 move = Vector3.zero; var pos = transform.position;
            if (Time.time > nextThink) { nextThink = Time.time + 0.2f; Think(player, pp); }
            switch (role)
            {
                case Role.Neutral:
                    if (Dialogue.Active) break;
                    {
                        // waiting for the player: turn to face them as they come close; otherwise glance around and shift weight now and then
                        var to = pp - pos; to.y = 0; float want;
                        if (to.magnitude < 6f) want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                        else { if (Time.time > nextFidget) { nextFidget = Time.time + Random.Range(3.5f, 8f); fidgetYaw = homeYaw + Random.Range(-50f, 50f); } want = fidgetYaw; }
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0, want, 0), 140 * dt);
                    }
                    break;
                case Role.Companion:
                    if (enemy != null && !enemy.dead && Visible(enemy.Chest, 40)) { Face(enemy.transform.position); move = Keep(enemy.transform.position, 9, 4.2f); Shoot(enemy, 0.55f, 9, 0.5f); }
                    else { enemy = null; var d = (pp - pos); d.y = 0; if (d.magnitude > 3.5f) { move = d.normalized * Mathf.Min(6, d.magnitude * 1.4f); Face(pp); } }
                    if ((pp - pos).sqrMagnitude > 60 * 60) { cc.enabled = false; transform.position = pp - gb.Player.transform.forward * 2; cc.enabled = true; }   // catch up after a ride
                    break;
                case Role.Hostile:
                    if (runTo.HasValue && (enemy == null || enemy.dead || (enemy.transform.position - pos).magnitude > 14f))
                    {   // going for the goods: run to them, ignore anyone who isn't in the way
                        var d = runTo.Value - pos; d.y = 0;
                        if (d.magnitude > 1.2f) { move = d.normalized * 5.6f; Face(runTo.Value); } else Face(runTo.Value + d.normalized);
                        break;
                    }
                    if (enemy != null && !enemy.dead)
                    {
                        Face(enemy.transform.position); float hp = actor.health / actor.maxHealth;
                        move = hp < 0.35f ? (pos - enemy.transform.position).normalized * 4f : Keep(enemy.transform.position, 11, 3.6f);   // fall back when hurt
                        Shoot(enemy, 1.3f, 5, 0.3f); Bark("combat");   // a crew of five should take ~10 s to drop a player standing in the open
                    }
                    break;
                case Role.Guard:
                case Role.Target:
                    if (alerted && player != null && !player.dead) { enemy = player; Face(pp); move = Keep(pp, 10, 3.6f); Shoot(player, 1.25f, 5, 0.3f); }
                    else
                    {
                        if (stationary) break;   // people mid-conversation stay put, facing each other
                        // patrol a slow circuit around the post
                        patrolAngle += dt * 0.12f; var target = home + new Vector3(Mathf.Cos(patrolAngle), 0, Mathf.Sin(patrolAngle)) * 4f; var d = target - pos; d.y = 0;
                        if (d.magnitude > 0.4f) { move = d.normalized * 1.2f; Face(pos + d); }
                    }
                    break;
            }
            var beforeMove = transform.position;
            // Never fall through the city: when the cell under us has no colliders (streamed out, or not in yet), hold height,
            // and anyone who already dropped below the street goes back to where they were placed once the ground is there.
            bool ground = Physics.Raycast(transform.position + Vector3.up * 1.2f, Vector3.down, 6f, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore);
            if (role != Role.Companion && transform.position.y < home.y - 4f && Physics.Raycast(home + Vector3.up * 3f, Vector3.down, 8f, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore)) { cc.enabled = false; transform.position = Anchors.Ground(home) + Vector3.up * 0.05f; cc.enabled = true; }
            if (cc.enabled) cc.Move((move + (ground ? Vector3.down * 9f : Vector3.zero)) * dt);
            if (anim)
            {
                var displacement = transform.position - beforeMove;
                float speed = Mathf.Min(new Vector2(move.x, move.z).magnitude,
                    new Vector2(displacement.x, displacement.z).magnitude / Mathf.Max(dt, .001f));
                if (speed < .025f) anim.SetFloat(SpeedId, 0);
                else anim.SetFloat(SpeedId, speed, .15f, dt);
            }
        }

        void Think(Actor player, Vector3 pp)
        {
            if (role == Role.Companion)
            {
                float best = 35; enemy = null;
                foreach (var n in All) if (n != this && !n.Dead && (n.role == Role.Hostile || n.alerted)) { float d = (n.transform.position - transform.position).magnitude; if (d < best && Visible(n.actor.Chest, 40)) { best = d; enemy = n.actor; } }
                if (enemy != null) Bark("companion");
            }
            else if (role == Role.Hostile && (enemy == null || enemy.dead))
            {
                float best = 45; enemy = null;
                if (player != null && !player.dead && (pp - transform.position).magnitude < best && Visible(player.Chest, 45)) { enemy = player; best = (pp - transform.position).magnitude; }
                foreach (var n in All) if (n.role == Role.Companion && !n.Dead) { float d = (n.transform.position - transform.position).magnitude; if (d < best && Visible(n.actor.Chest, 45)) { best = d; enemy = n.actor; } }
            }
            else if ((role == Role.Guard || role == Role.Target) && !alerted && player != null && !player.dead)
            {
                // Vision cone: 22 m, 110 degrees, needs line of sight. Closer and standing up fills the meter faster.
                var to = player.Chest - (transform.position + Vector3.up * 1.6f); float dist = to.magnitude;
                bool inCone = dist < 22 && Vector3.Angle(transform.forward, new Vector3(to.x, 0, to.z)) < 55 && Visible(player.Chest, 22);
                var gbp = GameBootstrap.Instance; bool silent = Canon.Silent(gbp.CharacterId);
                bool heard = dist < 2.2f * CharacterClasses.Visibility(player) && !gbp.Player.Crouching && !silent;   // Ninja makes no sound
                if (inCone || heard)
                {
                    // Meter per second: about 1.5 s to fill standing right in front of them, ~3 s crouched, ~6-12 s at the edge of sight.
                    float rate = (heard ? 2 : 1) * Mathf.Lerp(0.7f, 0.16f, dist / 22f) * (gbp.Player.Crouching ? 0.5f : 1f) * Canon.Stealth(gbp.CharacterId) * CharacterClasses.Visibility(player);   // per-character stealth from the canon registry
                    detection = Mathf.Min(1, detection + rate * 0.2f); if (detection >= 1) Alarm();
                    else if (detection > 0.3f) Face(player.transform.position);
                }
                else detection = Mathf.Max(0, detection - 0.03f);   // ~1.3 s to cool off from a near miss
            }
        }

        bool Visible(Vector3 target, float range)
        {
            var eye = transform.position + Vector3.up * 1.6f; var d = target - eye; if (d.magnitude > range) return false;
            if (Physics.Raycast(eye, d.normalized, out var hit, d.magnitude, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore))
            { var a = hit.collider.GetComponentInParent<Actor>(); return a != null && a != actor; }
            return true;
        }

        void Face(Vector3 p) { var d = p - transform.position; d.y = 0; if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-8 * Time.deltaTime)); }

        Vector3 Keep(Vector3 target, float distance, float speed)
        {
            var d = target - transform.position; d.y = 0; float m = d.magnitude; var dir = m > 0.01f ? d / m : transform.forward; var side = new Vector3(dir.z, 0, -dir.x);
            if (Time.time > strafe) strafe = Time.time + Random.Range(1.5f, 3f);
            float s = Mathf.Sin(strafe * 3.1f) > 0 ? 1 : -1;
            return (m > distance * 1.25f ? dir : m < distance * 0.6f ? -dir : Vector3.zero) * speed + side * s * speed * 0.5f;
        }

        void Shoot(Actor target, float rate, float dmg, float accuracy)
        {
            if (Time.time < nextShot) return; nextShot = Time.time + rate * Random.Range(0.8f, 1.3f);
            var muzzle = actor.Chest + transform.forward * 0.5f; if (!Visible(target.Chest, 50)) return;
            float dist = (target.Chest - muzzle).magnitude; bool lands = Random.value < Mathf.Lerp(accuracy + 0.2f, accuracy * 0.4f, dist / 40f);
            Fx.Tracer(muzzle, lands ? target.Chest : target.Chest + Random.insideUnitSphere * 1.4f, role != Role.Companion);
            Sfx.At(Sfx.Shot(role == Role.Companion ? 1.05f : 1.2f, 0.26f), muzzle, 0.6f, 160);
            if (lands) target.Damage(dmg, actor);
            if (role == Role.Hostile) Police.Disturbance(muzzle);
        }
    }
}
