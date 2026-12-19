// An arena fighter. Moves on the arena's baked NavMesh, picks the nearest enemy it can see (or last heard of), keeps
// the range its weapon likes, strafes while it shoots and reloads when the magazine runs dry. It holds a real kit
// weapon with both hands (WeaponGrip.Holder, the same grip as the player) and plays the same Mixamo combat set as
// playable characters (Resources/Animation/PlayerCombat). Shots use the player's weapon table, so a bot's AK hits
// like the player's AK; accuracy, reaction time and headshot chance come from the bot skill.
using System.Collections.Generic;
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
        Actor target; Vector3? lastSeen; float lastSeenAt; Vector3 goalSet = new Vector3(1e9f, 0, 0); float nextObjective; ArenaFlag flag; Vector3 flagSpot; float nextThink, nextShot, reloadUntil, reactUntil, strafeSign = 1, nextStrafe, lastShotAt = -9; int ammo;
        bool hasCombatSet; int gunLayer = -1; float gunWeight;
        public ArenaClass cls; public int grenades, rockets; float nextGrenade, nextSwap; int combo; readonly MeleeBlade blade = new MeleeBlade();
        static readonly int[] Swings = { Animator.StringToHash("Jab"), Animator.StringToHash("Cross"), Animator.StringToHash("Hook") };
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
            bot.actor = root.AddComponent<Actor>(); bot.actor.Setup(s.character, faction, 100); s.actor = bot.actor;   // toughness and the unkillable few come from Factions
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
            bot.Kit();
            return bot;
        }

        // The class loadout: main weapon in hand, frags and rockets counted. Bots have spare magazines for their guns.
        void Kit()
        {
            cls ??= slot.cls ?? ArenaSetup.Classes[0]; slot.cls = cls;
            grenades = cls.grenades; rockets = cls.rockets; actor.maxArmor = actor.armor = 50; nextGrenade = Time.time + Random.Range(4f, 10f);
            if (cls.health > 1) { actor.maxHealth *= cls.health; actor.health = actor.maxHealth; }
            Arm(cls.primary);
        }
        public void Arm(int w) { weapon = w; ammo = Def.mag; reloadUntil = 0; }

        // What the bot drops when it dies: its three weapons (two spare magazines each, the rockets left) and its frags.
        public IEnumerable<(int slot, int rounds)> Gear()
        {
            foreach (var w in cls.Weapons)
            {
                var d = PlayerWeapons.Defs[w];
                yield return (w, d.melee ? 0 : d.rocket ? Mathf.Max(1, rockets) : d.mag * 2);
            }
        }

        // Pick the weapon for the fight in front of it: the blade up close, the sidearm when the launcher is empty or
        // the target is too close to rocket, the main weapon otherwise.
        void ChooseWeapon(float dist)
        {
            if (Time.time < nextSwap) return;
            var main = PlayerWeapons.Defs[cls.primary]; int want = cls.primary;
            if (dist < 2.6f) want = main.melee ? cls.primary : cls.melee;
            else if (main.rocket && (rockets <= 0 || dist < 12)) want = cls.secondary;
            else if (main.melee && dist > 14) want = cls.secondary;
            if (want != weapon) { Arm(want); nextSwap = Time.time + .8f; reactUntil = Mathf.Max(reactUntil, Time.time + .35f); }
        }

        // Back in the fight after dying: full health, fresh magazine, standing at a spawn.
        public void Respawn(Vector3 at, float yaw)
        {
            actor.Setup(slot.character, actor.faction, 100); actor.ragdolled = false;
            foreach (var rb in GetComponentsInChildren<Rigidbody>()) Destroy(rb);
            var model = anim ? anim.transform : null;
            if (model) { model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity; }
            if (anim) { anim.enabled = true; anim.Rebind(); anim.ResetTrigger(DieId); }
            agent.enabled = false; transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); agent.enabled = true; agent.Warp(at);
            target = null; lastSeen = null; flag = null; nextObjective = 0; goalSet = new Vector3(1e9f, 0, 0); Kit(); gameObject.SetActive(true);
        }

        public void Died()
        {
            if (agent && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
            held.Hide(); blade.Hide();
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
                if (visible) { lastSeen = target.transform.position; lastSeenAt = Time.time; }
            }
            if (visible)
            {
                // hold the weapon's range band and circle a little; keep facing the target
                ChooseWeapon(dist);
                if (grenades > 0 && Time.time > nextGrenade && dist > 10 && dist < 34 && !Def.melee) Lob();
                float near = Def.melee ? .6f : Def.range < 30 ? 4f : Def.range > 200 ? 30f : 10f, far = Def.melee ? 1.4f : Def.range < 30 ? 9f : Def.range > 200 ? 60f : Mathf.Min(32f, Def.range * .5f);
                var to = target.transform.position - pos; to.y = 0; var dir = to.normalized; var side = Vector3.Cross(Vector3.up, dir) * strafeSign;
                if (Time.time > nextStrafe) { nextStrafe = Time.time + Random.Range(1.2f, 2.8f); if (Random.value < .5f) strafeSign = -strafeSign; }
                Vector3 goal = dist > far ? target.transform.position - dir * (far * .8f) : dist < near ? pos - dir * 4f + side * 2f : pos + side * 3.5f;
                Go(goal);
                Face(to, dt, 10);
                if (Time.time > reactUntil) TryShoot(dist);
            }
            else
            {
                if (lastSeen.HasValue && (lastSeen.Value - pos).sqrMagnitude > 4 && Time.time - lastSeenAt < 10) GoFar(lastSeen.Value, 3);
                else { lastSeen = null; Objective(match, pos); }
                var v = agent.velocity; v.y = 0; if (v.sqrMagnitude > .2f) Face(v, dt, 6);
            }
            if (reloadUntil > 0 && Time.time > reloadUntil) { reloadUntil = 0; ammo = Def.mag; }
            Animate(dt, visible);
        }

        void LateUpdate()
        {
            if (!anim || !actor || actor.dead || !anim.isHuman) { held.Hide(); blade.Hide(); return; }
            if (Def.melee) { held.Hide(); blade.Show(anim, weapon); return; }
            blade.Hide();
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
            CanSeeCached = false; Actor best = null; float bd = float.MaxValue; Actor heard = null; float hd = 45 * 45;   // gunfire and footsteps carry ~45 m
            foreach (var s in match.Slots)
            {
                if (s.team == slot.team || !s.actor || s.actor.dead || match.Protected(s) || World.SafeHavens.Contains(s.actor.transform.position)) continue;
                float d = (s.actor.transform.position - transform.position).sqrMagnitude;
                if (d < bd && d < 140 * 140 && CanSee(s.actor)) { bd = d; best = s.actor; }
                if (d < hd) { hd = d; heard = s.actor; }
            }
            if (best && best != target) reactUntil = Time.time + (skill == BotSkill.Easy ? .7f : skill == BotSkill.Normal ? .4f : .2f);
            target = best ? best : heard; CanSeeCached = best;
            if (!best && heard && !lastSeen.HasValue) { lastSeen = heard.transform.position; lastSeenAt = Time.time; }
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

        // Long trips across the district: only re-path when the goal has really moved, so paths aren't rebuilt every frame.
        void GoFar(Vector3 goal, float slack)
        {
            if (agent.pathPending) return;
            if ((goal - goalSet).sqrMagnitude < slack * slack && agent.hasPath) return;
            if (NavMesh.SamplePosition(goal, out var hit, 6f, NavMesh.AllAreas)) { agent.SetDestination(hit.position); goalSet = goal; }
        }

        // Nobody in sight. Territory: work a flag (take one the team doesn't hold, or defend one being taken), and once
        // on it keep moving about inside the ring. Deathmatch: hunt the nearest enemy across the district.
        void Objective(ArenaMatch match, Vector3 pos)
        {
            if (match.Territory)
            {
                bool done = flag != null && flag.owner == slot.team && !flag.contested && flag.present[1 - slot.team] == 0 && Mathf.Abs(flag.progress) >= 99;
                if (flag == null || Time.time > nextObjective || done)
                {
                    var next = match.ObjectiveFor(slot, pos);
                    if (next != flag) { flag = next; flagSpot = Vector3.zero; }
                    nextObjective = Time.time + (done ? 4 : Random.Range(14f, 24f));
                    slot.objective = flag?.id ?? -1;
                }
                if (flag == null) { GoFar(match.RoamPoint(slot.team), 4); return; }
                var d = flag.pos - pos; d.y = 0;
                if (flagSpot == Vector3.zero || d.magnitude < ArenaMatch.FlagRadius * .7f && (!agent.hasPath || agent.remainingDistance < 1f))
                { var r = Random.insideUnitCircle * ArenaMatch.FlagRadius * .6f; flagSpot = flag.pos + new Vector3(r.x, 0, r.y); }
                GoFar(flagSpot, 2);
                return;
            }
            var e = match.NearestEnemy(slot, pos);
            if (e) GoFar(e.transform.position, 15); else GoFar(match.RoamPoint(slot.team), 4);
        }

        void Face(Vector3 dir, float dt, float rate)
        {
            dir.y = 0; if (dir.sqrMagnitude < .001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-rate * dt));
        }

        // A frag lobbed at the target, a little off by skill, fuse cut short so it doesn't get thrown back.
        void Lob()
        {
            if (World.SafeHavens.Blocks(transform.position, target.transform.position)) { nextGrenade = Time.time + 5; return; }
            grenades--; nextGrenade = Time.time + Random.Range(9f, 18f);
            float miss = ArenaSetup.Skill == BotSkill.Hard ? 1.5f : ArenaSetup.Skill == BotSkill.Normal ? 3f : 5f;
            var at = target.transform.position + Random.insideUnitSphere * miss; at.y = target.transform.position.y;
            var from = transform.position + Vector3.up * 1.7f + transform.forward * .5f;
            Explosives.Throw(from, Explosives.Lob(from, at), actor, 2.2f);
            if (anim && hasCombatSet) anim.SetTrigger(Swings[1]);
        }

        void TryShoot(float dist)
        {
            if (World.SafeHavens.Blocks(transform.position, target.transform.position)) return;   // neutral ground: no business here
            if (Def.melee)
            {   // a swing when in reach; damage lands if the target is still there
                if (Time.time < nextShot || dist > Def.range) return;
                nextShot = Time.time + Def.rate * (skill == BotSkill.Hard ? 1.1f : skill == BotSkill.Normal ? 1.35f : 1.7f); lastShotAt = Time.time;
                if (anim && hasCombatSet) anim.SetTrigger(Swings[combo++ % 3]);
                if (Random.value < (skill == BotSkill.Easy ? .55f : skill == BotSkill.Normal ? .7f : .85f)) target.Damage(Def.dmg * cls.bladeDamage * (target.isPlayer ? .85f : 1f), actor);
                Sfx.At(Sfx.Shot(2.6f, .06f), actor.Chest, .4f, 20);
                return;
            }
            if (Def.rocket)
            {
                if (Time.time < nextShot || rockets <= 0 || dist > Def.range || dist < 12) return;
                rockets--; nextShot = Time.time + Def.reload * 1.2f; lastShotAt = Time.time;
                Vector3 m0 = held.MuzzlePoints(out var mz, out _) ? mz : actor.Chest + transform.forward * .8f;
                float err = skill == BotSkill.Hard ? .015f : skill == BotSkill.Normal ? .03f : .05f;
                var aim = (target.transform.position + Vector3.up * .6f - m0).normalized + Random.insideUnitSphere * err;   // at the feet-to-waist: splash does the rest
                Explosives.Fire(m0 + aim.normalized * .3f, aim.normalized, actor);
                return;
            }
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
            if (Def.melee) { anim.SetBool(ArmedId, false); anim.SetBool(FiringId, false); gunWeight = 0; anim.SetLayerWeight(gunLayer, 0); return; }
            anim.SetBool(ArmedId, true); anim.SetBool(PistolId, pistol); anim.SetBool(FiringId, Time.time - lastShotAt < .22f);
            gunWeight = Mathf.MoveTowards(gunWeight, engaging || !pistol ? 1 : 0, dt * 6); anim.SetLayerWeight(gunLayer, gunWeight);
        }

        void OnDestroy() { held.Dispose(); blade.Dispose(); }
    }
}
