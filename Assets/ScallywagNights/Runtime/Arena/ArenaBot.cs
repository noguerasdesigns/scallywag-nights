// An arena fighter. Moves on the arena's baked NavMesh, picks the nearest enemy it can see (or last heard of), keeps
// the range its weapon likes, strafes while it shoots and reloads when the magazine runs dry. It holds a real kit
// weapon with both hands (WeaponGrip.Holder, the same grip as the player) and plays the same Mixamo combat set as
// playable characters (Resources/Animation/PlayerCombat). Shots use the player's weapon table, so a bot's AK hits
// like the player's AK; accuracy, reaction time and headshot chance come from the bot skill.
using UnityEngine;
using UnityEngine.AI;
using ScallywagNights.Characters;
using ScallywagNights.Game;

namespace ScallywagNights.Arena
{
    public sealed class ArenaBot : MonoBehaviour
    {
        public Slot slot; public Actor actor; public int weapon;
        NavMeshAgent agent; Animator anim; readonly WeaponGrip.Holder held = new WeaponGrip.Holder();
        Actor target; Vector3? lastSeen; float nextThink, nextShot, reloadUntil, reactUntil, strafeSign = 1, nextStrafe, lastShotAt = -9; int ammo;
        bool hasCombatSet; int gunLayer = -1; float gunWeight;
        static readonly int SpeedId = Animator.StringToHash("Speed"), ArmedId = Animator.StringToHash("Armed"), PistolId = Animator.StringToHash("Pistol"),
            FiringId = Animator.StringToHash("Firing"), ShotId = Animator.StringToHash("Shot"), DieId = Animator.StringToHash("Die"), GroundedId = Animator.StringToHash("Grounded");
        WeaponDef Def => PlayerWeapons.Defs[weapon];
        BotSkill skill => ArenaSetup.Skill;

        public static ArenaBot Spawn(Slot s, Vector3 at, float yaw, Transform parent, string faction)
        {
            var cast = CharacterCatalog.Instance; if (!cast) return null;
            var root = new GameObject($"{s.Name} (bot, team {s.team + 1})"); root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            var model = cast.Spawn(s.character, at, root.transform.rotation, root.transform); if (!model) { Destroy(root); return null; }
            var bot = root.AddComponent<ArenaBot>(); bot.slot = s; s.bot = bot;
            bot.actor = root.AddComponent<Actor>(); bot.actor.Setup(s.character, faction, 100); bot.actor.invincible = false; s.actor = bot.actor;
            if (ArenaSetup.GodTier(s.character)) { bot.actor.maxHealth = bot.actor.health = 300; }   // unrestricted ruleset: God Tier are tough, not immortal
            var cap = root.AddComponent<CapsuleCollider>(); cap.height = 1.8f; cap.radius = .3f; cap.center = new Vector3(0, .9f, 0);
            bot.agent = root.AddComponent<NavMeshAgent>(); bot.agent.radius = .32f; bot.agent.height = 1.8f; bot.agent.speed = 4.6f; bot.agent.acceleration = 22; bot.agent.angularSpeed = 540;
            bot.agent.updateRotation = false; bot.agent.autoBraking = true; bot.agent.stoppingDistance = .4f; bot.agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            bot.anim = model.GetComponentInChildren<Animator>();
            if (bot.anim)
            {
                bot.anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; bot.anim.applyRootMotion = false;
                var combat = Resources.Load<RuntimeAnimatorController>("Animation/PlayerCombat");
                if (combat && bot.anim.isHuman) { bot.anim.runtimeAnimatorController = combat; bot.gunLayer = bot.anim.GetLayerIndex("Gun"); bot.hasCombatSet = bot.gunLayer >= 0; }
                bot.anim.SetBool(GroundedId, true);
            }
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = false;
            bot.Arm(PickWeapon());
            return bot;
        }

        // Bots carry a mix of guns; snipers are rare and only in the bigger maps.
        static int PickWeapon()
        {
            int[] pool = ArenaSetup.Format == ArenaFormat.FourVsFour ? new[] { 1, 2, 3, 4, 4, 5, 6, 3, 7 } : new[] { 1, 2, 3, 4, 6, 3, 4 };
            return pool[Random.Range(0, pool.Length)];
        }
        public void Arm(int w) { weapon = w; ammo = Def.mag; reloadUntil = 0; }

        // Back in the fight after dying: full health, fresh magazine, standing at a spawn.
        public void Respawn(Vector3 at, float yaw)
        {
            actor.Setup(slot.character, actor.faction, ArenaSetup.GodTier(slot.character) ? 300 : 100); actor.invincible = false; actor.ragdolled = false;
            foreach (var rb in GetComponentsInChildren<Rigidbody>()) Destroy(rb);
            var model = anim ? anim.transform : null;
            if (model) { model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity; }
            if (anim) { anim.enabled = true; anim.Rebind(); anim.ResetTrigger(DieId); }
            agent.enabled = false; transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); agent.enabled = true; agent.Warp(at);
            target = null; lastSeen = null; Arm(PickWeapon()); gameObject.SetActive(true);
        }

        public void Died()
        {
            if (agent && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
            held.Hide();
            if (anim && hasCombatSet && !actor.ragdolled) anim.SetTrigger(DieId);
        }

        void Update()
        {
            var match = ArenaMatch.Instance; if (!match || !actor) return;
            if (actor.dead || !match.Live) { if (anim) anim.SetFloat(SpeedId, 0); if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true; return; }
            if (!agent.isOnNavMesh) { if (NavMesh.SamplePosition(transform.position, out var hit, 6, NavMesh.AllAreas)) agent.Warp(hit.position); else return; }
            agent.isStopped = false;
            if (Time.time > nextThink) { nextThink = Time.time + .25f; Think(match); }

            float dt = Time.deltaTime; var pos = transform.position;
            bool visible = false; float dist = 999;
            if (target && !target.dead)
            {
                dist = Vector3.Distance(pos, target.transform.position);
                visible = CanSee(target);
                if (visible) lastSeen = target.transform.position;
            }
            if (visible)
            {
                // hold the weapon's range band and circle a little; keep facing the target
                float near = Def.range < 30 ? 4f : Def.range > 200 ? 30f : 10f, far = Def.range < 30 ? 9f : Def.range > 200 ? 60f : Mathf.Min(32f, Def.range * .5f);
                var to = target.transform.position - pos; to.y = 0; var dir = to.normalized; var side = Vector3.Cross(Vector3.up, dir) * strafeSign;
                if (Time.time > nextStrafe) { nextStrafe = Time.time + Random.Range(1.2f, 2.8f); if (Random.value < .5f) strafeSign = -strafeSign; }
                Vector3 goal = dist > far ? target.transform.position - dir * (far * .8f) : dist < near ? pos - dir * 4f + side * 2f : pos + side * 3.5f;
                Go(goal);
                Face(to, dt, 10);
                if (Time.time > reactUntil) TryShoot(dist);
            }
            else
            {
                if (lastSeen.HasValue && (lastSeen.Value - pos).sqrMagnitude > 4) Go(lastSeen.Value);
                else { lastSeen = null; if (!agent.hasPath || agent.remainingDistance < 1.5f) Go(match.RoamPoint(slot.team)); }
                var v = agent.velocity; v.y = 0; if (v.sqrMagnitude > .2f) Face(v, dt, 6);
            }
            if (reloadUntil > 0 && Time.time > reloadUntil) { reloadUntil = 0; ammo = Def.mag; }
            Animate(dt, visible);
        }

        void LateUpdate()
        {
            if (!anim || !actor || actor.dead || !anim.isHuman) { held.Hide(); return; }
            var aim = target && !target.dead ? (target.Chest - (transform.position + Vector3.up * 1.4f)).normalized : transform.forward;
            float raise = target && lastSeen.HasValue && Time.time - lastShotAt < 2.5f || target && CanSeeCached ? 1f : .3f;
            held.trigger = Time.time - lastShotAt < .25f ? 1 : 0; held.reload = reloadUntil > 0 ? 1 - (reloadUntil - Time.time) / Def.reload : 0;
            held.Hold(anim, transform, aim, weapon, raise, null, false);
        }
        bool CanSeeCached;

        void Think(ArenaMatch match)
        {
            // keep a visible target; otherwise the nearest enemy in sight, then the nearest anywhere (by sound)
            if (target && !target.dead && CanSee(target)) { CanSeeCached = true; return; }
            CanSeeCached = false; Actor best = null; float bd = float.MaxValue; Actor heard = null; float hd = float.MaxValue;
            foreach (var s in match.Slots)
            {
                if (s.team == slot.team || !s.actor || s.actor.dead || match.Protected(s)) continue;
                float d = (s.actor.transform.position - transform.position).sqrMagnitude;
                if (d < bd && d < 140 * 140 && CanSee(s.actor)) { bd = d; best = s.actor; }
                if (d < hd) { hd = d; heard = s.actor; }
            }
            if (best && best != target) reactUntil = Time.time + (skill == BotSkill.Easy ? .7f : skill == BotSkill.Normal ? .4f : .2f);
            target = best ? best : heard; CanSeeCached = best;
            if (!best && heard && !lastSeen.HasValue) lastSeen = heard.transform.position;   // the arena is small: they know roughly where you are
        }

        bool CanSee(Actor a)
        {
            var eye = transform.position + Vector3.up * 1.55f; var to = a.Chest - eye;
            return !Physics.Raycast(eye, to.normalized, out var hit, to.magnitude - .4f, ArenaMatch.WorldMask, QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<Actor>() == a;
        }

        void Go(Vector3 goal)
        {
            if (NavMesh.SamplePosition(goal, out var hit, 4f, NavMesh.AllAreas) && ArenaMatch.Instance.Inside(hit.position, 2f)) agent.SetDestination(hit.position);
        }

        void Face(Vector3 dir, float dt, float rate)
        {
            dir.y = 0; if (dir.sqrMagnitude < .001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-rate * dt));
        }

        void TryShoot(float dist)
        {
            if (reloadUntil > 0 || Time.time < nextShot || dist > Def.range * 1.1f) return;
            if (ammo <= 0) { reloadUntil = Time.time + Def.reload * 1.1f; return; }
            // bursts: autos fire short strings then pause; semi-autos at a human cadence
            float cadence = Def.auto ? Def.rate * (skill == BotSkill.Hard ? 1.1f : 1.4f) : Mathf.Max(Def.rate, skill == BotSkill.Hard ? .3f : .45f);
            nextShot = Time.time + cadence; if (Def.auto && Random.value < .12f) nextShot += Random.Range(.35f, .8f);
            ammo--; lastShotAt = Time.time;
            Vector3 muzzle = held.MuzzlePoints(out var m, out _) ? m : actor.Chest + transform.forward * .6f;
            float baseHit = skill == BotSkill.Easy ? .28f : skill == BotSkill.Normal ? .42f : .6f;
            float moving = Mathf.Clamp01((target.TryGetComponent<CharacterController>(out var cc) ? cc.velocity.magnitude : target.TryGetComponent<NavMeshAgent>(out var ag) ? ag.velocity.magnitude : 0) / 7f);
            float chance = baseHit * Mathf.Lerp(1.1f, .45f, dist / Mathf.Max(20, Def.range)) * (1 - moving * .35f);
            int pellets = Mathf.Max(1, Def.pellets);
            for (int p = 0; p < pellets; p++)
            {
                bool lands = Random.value < chance;
                bool head = lands && Random.value < (skill == BotSkill.Hard ? .12f : skill == BotSkill.Normal ? .05f : .015f);
                var aimAt = head ? target.Chest + Vector3.up * .5f : target.Chest + Random.insideUnitSphere * .25f;
                var end = lands ? aimAt : aimAt + Random.insideUnitSphere * Mathf.Lerp(.8f, 2.5f, dist / 60f);
                var dir = (end - muzzle).normalized; float reach = Vector3.Distance(muzzle, end);
                // the world (and any body in the way) stops the round; the player is never hit by rays (Ignore Raycast
                // layer), so a clear line to the player lands on the player directly, as the street gangs' shots always have
                if (Physics.Raycast(muzzle, dir, out var hit, reach + .3f, ArenaMatch.WorldMask, QueryTriggerInteraction.Ignore))
                {
                    var who = hit.collider.GetComponentInParent<Actor>(); end = hit.point;
                    if (who && who != actor && (lands || who != target)) who.Hit(Def.dmg, actor, hit.point, dir);
                }
                else if (lands) target.Hit(Def.dmg * (target.isPlayer ? .85f : 1f), actor, end, dir);
                if (p == 0 || p % 3 == 0) Fx.Tracer(muzzle, end, true);
            }
            Sfx.At(Sfx.Shot(Def.pitch > 0 ? Def.pitch : 1f, .28f), muzzle, .7f, 160);
            Traffic.Pedestrians.Alarm(muzzle, 40);
            if (anim && hasCombatSet && WeaponGrip.TryGet(FirstPersonWeapon.ArtFor(weapon), out var spec) && spec.pistol) anim.SetTrigger(ShotId);
        }

        void Animate(float dt, bool engaging)
        {
            if (!anim) return;
            var v = agent.velocity; v.y = 0; float speed = v.magnitude;
            anim.SetFloat(SpeedId, speed < .05f ? 0 : speed, .12f, dt);
            if (!hasCombatSet) return;
            bool pistol = WeaponGrip.TryGet(FirstPersonWeapon.ArtFor(weapon), out var spec) && spec.pistol;
            anim.SetBool(ArmedId, true); anim.SetBool(PistolId, pistol); anim.SetBool(FiringId, Time.time - lastShotAt < .22f);
            gunWeight = Mathf.MoveTowards(gunWeight, engaging || !pistol ? 1 : 0, dt * 6); anim.SetLayerWeight(gunLayer, gunWeight);
        }

        void OnDestroy() { held.Dispose(); }
    }
}
