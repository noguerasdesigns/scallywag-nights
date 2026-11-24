// A resurrected corpse. State machine: Resurrect → Roam → (Detect) → Chase → Attack → Search → Dead.
// Attacks anyone alive — civilians, the player, every gang, the police, the Outlanders who raised it — and ignores
// faction borders. Moves with a CharacterController (walls, floors and other bodies block it; no NavMesh exists in this
// project, so it steers directly, side-steps obstacles and remembers where it last saw its prey). Only sees through
// clear lines of sight and only hits what it can reach. Gaits: walkers shamble, runners sprint, crawlers drag themselves,
// climbers scale a wall that blocks the chase and carry on across the roof. Never infects anyone. God Tier characters
// (Bully, Papo) take the hits and never die: Actor.Damage enforces that, nothing here overrides it.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Game;
using ScallywagNights.Characters;

namespace ScallywagNights.Outbreak
{
    public class Zombie : MonoBehaviour
    {
        public enum State { Resurrect, Roam, Chase, Attack, Search, Climb, Dead }
        public ZombieDefinition def; public Actor actor; public State state; public OutbreakManager.Outbreak owner;
        public Vector3 home; public Vector3? drift;          // roam around home, or head toward drift (a sprinting pack)
        public string modelId; public bool PlayerKilled { get; private set; }
        public static readonly List<Zombie> Live = new List<Zombie>();
        public static int Mask => ~(1 << 2 | 1 << 4);

        CharacterController cc; Animator anim; Transform model; Actor target; Vector3 lastSeen, roamTo, climbNormal; float seenAt, nextThink, nextAttack, stateAt, riseFrom, deadAt, vy, sidestep, stuckFor, nextGroan, attackLand = -1, pounce;
        string[] attackTrig; static readonly int SpeedId = Animator.StringToHash("Speed"), CrouchId = Animator.StringToHash("Crouch"), GroundedId = Animator.StringToHash("Grounded"), FallId = Animator.StringToHash("Fall");
        MaterialPropertyBlock mpb; static readonly HashSet<string> warnedParams = new HashSet<string>();

        public bool Dead => state == State.Dead;

        // Built once per pooled body; Reset() re-arms it for each rising.
        public static Zombie Create(ZombieDefinition d, string modelId, Transform parent)
        {
            var cast = CharacterCatalog.Instance; if (cast == null) return null;
            if (cast.Get(modelId) == null) modelId = "outlander1";
            var root = new GameObject("Zombie (" + d.displayName + ")"); root.transform.SetParent(parent, false);
            var m = cast.Spawn(modelId, root.transform.position, root.transform.rotation, root.transform); if (m == null) { Destroy(root); return null; }
            var z = root.AddComponent<Zombie>(); z.model = m.transform; z.modelId = modelId; z.def = d;
            foreach (var r in m.GetComponentsInChildren<SkinnedMeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            z.cc = root.AddComponent<CharacterController>(); z.cc.height = 1.8f; z.cc.radius = 0.32f; z.cc.center = new Vector3(0, 0.9f, 0); z.cc.stepOffset = 0.45f; z.cc.slopeLimit = 50;
            z.actor = root.AddComponent<Actor>();
            z.anim = m.GetComponentInChildren<Animator>(); if (z.anim) z.anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            z.mpb = new MaterialPropertyBlock();
            z.actor.onDamaged = (from, amt) => z.Hurt(from);
            z.actor.onDied = from => z.Die(from);
            return z;
        }

        public void Rise(Vector3 at, float yaw, OutbreakManager.Outbreak o, float delay)
        {
            owner = o; home = at; drift = null; target = null; gameObject.SetActive(true); PlayerKilled = false;
            actor.Setup("zombie-" + def.id, Factions.Undead, def.health); actor.invincible = false;
            transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); transform.localScale = Vector3.one * def.scale;
            cc.enabled = false; model.localPosition = new Vector3(0, -1.9f, 0); model.localRotation = Quaternion.identity;
            if (anim) { anim.enabled = true; anim.Rebind(); anim.SetBool(GroundedId, true); }
            Tint(def.tint); attackTrig = def.attackTriggers.Split(','); state = State.Resurrect; stateAt = Time.time + delay; riseFrom = Time.time + delay;
            vy = 0; stuckFor = 0; pounce = 0; nextThink = Time.time + delay + Random.Range(0.1f, 0.6f); nextGroan = Time.time + Random.Range(3, 9);
            if (!Live.Contains(this)) Live.Add(this);
        }

        public void Arrive() { model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity; transform.position = Story.Anchors.Ground(transform.position) + Vector3.up * 0.12f; cc.enabled = true; PickRoam(); Go(State.Roam); }
        void Tint(Color c)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>()) { r.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", c); mpb.SetColor("_Color", c); r.SetPropertyBlock(mpb); }
        }

        void Update()
        {
            if (state == State.Dead) { DeadUpdate(); return; }
            float dt = Time.deltaTime; var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return;
            float toPlayer = (gb.Player.transform.position - transform.position).sqrMagnitude;
            if (state == State.Resurrect) { RiseUpdate(); return; }
            // safety net: a body that ever slips out of the world goes back to its outbreak's count (never seen to vanish)
            if (transform.position.y < -15f && !OutbreakManager.InView(transform.position)) { var o = owner; OutbreakManager.Instance?.Recycle(this); if (o != null) o.virtualCount++; return; }
            // distance-based simulation: far zombies think rarely and don't animate finely
            bool near = toPlayer < 90 * 90;
            if (Time.time > nextThink) { nextThink = Time.time + (near ? Random.Range(0.25f, 0.4f) : Random.Range(0.8f, 1.2f)); Think(); }
            if (Time.time > nextGroan && near) { nextGroan = Time.time + Random.Range(5f, 12f); Voice(def.groans, 0.25f, 0.5f); }
            Vector3 move = Vector3.zero; float speed = 0;
            switch (state)
            {
                case State.Roam:
                    {
                        var goal = drift ?? roamTo; var to = goal - transform.position; to.y = 0;
                        if (to.magnitude < 1.5f) { if (drift.HasValue) drift = null; PickRoam(); }
                        speed = drift.HasValue ? def.ChaseSpeed * 0.75f : def.roamSpeed; move = Steer(to.normalized) * speed; break;
                    }
                case State.Chase:
                case State.Search:
                    {
                        bool seeing = state == State.Chase && target != null && !target.dead && Time.time - seenAt < 0.6f;
                        var goal = seeing ? target.transform.position : lastSeen; var to = goal - transform.position; float flat = new Vector2(to.x, to.z).magnitude; to.y = 0;
                        if (state == State.Search && flat < 2f) { if (Time.time - stateAt > 4f) Go(State.Roam); speed = 0; break; }
                        speed = def.ChaseSpeed; if (def.ambush && seeing && flat > 9 && pounce < Time.time) speed *= 0.45f;   // stalkers creep, then burst
                        if (def.ambush && seeing && flat <= 9 && pounce < Time.time) pounce = Time.time + 3f;
                        if (state == State.Search) speed *= 0.7f;
                        move = Steer(to.normalized) * speed;
                        if (seeing && flat < def.attackRange && Mathf.Abs(goal.y - transform.position.y) < 1.8f) Go(State.Attack);
                        // blocked by a wall: climbers go up and over
                        if (def.gait == ZombieGait.Climb && stuckFor > 0.5f && TryClimb(to.normalized)) return;
                        break;
                    }
                case State.Attack:
                    {
                        if (target == null || target.dead) { Go(State.Search); break; }
                        var to = target.transform.position - transform.position; to.y = 0; float d = to.magnitude;
                        Face(to, dt, 10);
                        if (d > def.attackRange + 0.6f) { Go(State.Chase); break; }
                        if (Time.time > nextAttack) { nextAttack = Time.time + def.attackCooldown; attackLand = Time.time + 0.28f; Trigger(attackTrig[Random.Range(0, attackTrig.Length)]); Voice(def.attacks, 0.35f, 0.9f); }
                        if (attackLand > 0 && Time.time > attackLand) { attackLand = -1; Land(); }
                        break;
                    }
                case State.Climb: ClimbUpdate(dt); return;
            }
            if (move.sqrMagnitude > 0.01f) Face(move, dt, def.gait == ZombieGait.Run ? 9 : 5);
            // gravity and the move itself
            // Vertical: follow the floor under the feet (steps, kerbs, slopes), fall onto anything lower (off a roof or a
            // ledge), and if no collider is loaded underneath yet (the city cooks ground lazily) hold position, never sink.
            var before = transform.position; bool floor = Physics.Raycast(before + Vector3.up * 1.2f, Vector3.down, out var fh, 80f, Mask, QueryTriggerInteraction.Ignore);
            if (!floor) { vy = 0; move = Vector3.zero; if (before.y < -1f && !OutbreakManager.InView(before)) { var lost = owner; OutbreakManager.Instance?.Recycle(this); if (lost != null) lost.virtualCount++; return; } }
            else if (before.y - fh.point.y > 0.5f) vy -= 22f * dt; else vy = 0;
            if (cc.enabled) cc.Move((move + Vector3.up * vy) * dt);
            if (floor && vy == 0) { var p2 = transform.position; float gy = Physics.Raycast(p2 + Vector3.up * 1.2f, Vector3.down, out var g2, 3f, Mask, QueryTriggerInteraction.Ignore) ? g2.point.y : p2.y; if (Mathf.Abs(p2.y - gy) > 0.02f && Mathf.Abs(p2.y - gy) < 0.6f) transform.position = new Vector3(p2.x, Mathf.MoveTowards(p2.y, gy, 6f * dt), p2.z); }
            float moved = new Vector2(transform.position.x - before.x, transform.position.z - before.z).magnitude;
            stuckFor = speed > 0.3f && moved < speed * dt * 0.25f ? stuckFor + dt : 0;
            if (anim)
            {
                anim.SetFloat(SpeedId, speed < 0.05f ? 0 : def.gait == ZombieGait.Run || def.gait == ZombieGait.Climb ? Mathf.Max(speed, 4.5f) : speed, 0.15f, dt);
                anim.SetBool(CrouchId, def.gait == ZombieGait.Crawl || def.ambush && speed > 0 && pounce < Time.time);
                anim.SetBool(GroundedId, vy > -4);
            }
            // crawlers drag themselves along low to the ground (no crawl clip exists: crouch locomotion, body tipped forward)
            if (def.gait == ZombieGait.Crawl) { model.localRotation = Quaternion.Euler(55, 0, 0); model.localPosition = new Vector3(0, -0.55f, -0.3f); }
        }

        // Resurrect: climbs out of the ground over ~2.5 s (in place, never popping in mid-street).
        void RiseUpdate()
        {
            float t = Mathf.Clamp01((Time.time - riseFrom) / 2.5f); if (Time.time < riseFrom) return;
            model.localPosition = new Vector3(0, Mathf.Lerp(-1.9f, 0, 1 - (1 - t) * (1 - t)), 0);
            model.localRotation = Quaternion.Euler(Mathf.Lerp(-35, 0, t), 0, 0);
            if (t >= 1) { transform.position = Story.Anchors.Ground(transform.position) + Vector3.up * 0.12f; cc.enabled = true; model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity; if (!string.IsNullOrEmpty(def.riseTrigger)) Trigger(def.riseTrigger); Voice(def.groans, 0.4f, 0.6f); PickRoam(); Go(State.Roam); }
        }

        void Think()
        {
            // keep chasing what we can see; otherwise look for the nearest living thing in sight
            if (target != null && !target.dead && Visible(target)) { seenAt = Time.time; lastSeen = target.transform.position; if (state == State.Roam || state == State.Search) Go(State.Chase); return; }
            if (target != null && state == State.Chase && Time.time - seenAt > (def.advancedPursuit ? 0.6f : 0.3f))
            {
                if (Time.time - seenAt < def.memorySeconds && def.advancedPursuit && !target.dead) lastSeen = target.transform.position;   // revenants track round corners for a while
                Go(State.Search);
            }
            if (target != null && (target.dead || Time.time - seenAt > def.memorySeconds)) target = null;
            var a = OutbreakManager.NearestPrey(transform.position, def.detectRange, actor);
            if (a != null && a != target && Visible(a)) { target = a; seenAt = Time.time; lastSeen = a.transform.position; if (state != State.Attack && state != State.Climb) Go(State.Chase); }
        }

        bool Visible(Actor a)
        {
            var eye = transform.position + Vector3.up * (def.gait == ZombieGait.Crawl ? 0.5f : 1.6f); var to = a.Chest - eye; float d = to.magnitude;
            if (d > def.detectRange * (state == State.Chase ? 1.6f : 1f)) return false;
            if (!Physics.Raycast(eye, to / d, out var h, d, Mask, QueryTriggerInteraction.Ignore)) return true;
            var hitActor = h.collider.GetComponentInParent<Actor>(); return hitActor == a || hitActor == actor;
        }

        // Look a little ahead; if something solid is in the way, try angling left or right around it.
        Vector3 Steer(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.01f) return Vector3.zero;
            var o = transform.position + Vector3.up * 0.9f;
            if (!Physics.SphereCast(o, 0.3f, dir, out var h, 1.6f, Mask, QueryTriggerInteraction.Ignore) || h.collider.GetComponentInParent<Actor>()) return dir;
            if (sidestep == 0) sidestep = Random.value < 0.5f ? 1 : -1;
            for (int k = 1; k <= 3; k++)
            {
                var alt = Quaternion.Euler(0, sidestep * 40 * k, 0) * dir;
                if (!Physics.SphereCast(o, 0.3f, alt, out _, 1.6f, Mask, QueryTriggerInteraction.Ignore)) return alt;
            }
            sidestep = -sidestep; return Quaternion.Euler(0, sidestep * 90, 0) * dir;
        }

        // Climbing: only up a real face with a reachable top (a roof within 45 m), then over the edge onto it.
        bool TryClimb(Vector3 dir)
        {
            var o = transform.position + Vector3.up * 1f;
            if (!Physics.Raycast(o, dir, out var wall, 1.2f, Mask, QueryTriggerInteraction.Ignore) || wall.normal.y > 0.3f || wall.collider.GetComponentInParent<Actor>()) return false;
            var over = wall.point - wall.normal * 0.8f;
            if (!Physics.Raycast(over + Vector3.up * 60, Vector3.down, out var top, 60, Mask, QueryTriggerInteraction.Ignore) || top.point.y - transform.position.y > 45 || top.point.y - transform.position.y < 1.2f) return false;
            climbNormal = wall.normal; roamTo = new Vector3(over.x, top.point.y, over.z); Go(State.Climb); cc.enabled = false;
            transform.rotation = Quaternion.LookRotation(-climbNormal); if (anim) anim.SetBool(GroundedId, false); return true;
        }

        void ClimbUpdate(float dt)
        {
            var p = transform.position; float topY = roamTo.y;
            if (p.y < topY + 0.1f) p += Vector3.up * def.climbSpeed * dt;
            else { p = Vector3.MoveTowards(p, roamTo + Vector3.up * 0.05f, 3f * dt); if ((p - roamTo).sqrMagnitude < 0.2f) { transform.position = p; cc.enabled = true; vy = 0; Go(target != null ? State.Chase : State.Roam); return; } }
            transform.position = p; if (anim) { anim.SetFloat(SpeedId, 0.5f, 0.1f, dt); anim.SetBool(GroundedId, false); }
            model.localRotation = Quaternion.Euler(-20, 0, 0);   // no climb clip: leaning into the wall on the falling pose
            if (Time.time - stateAt > 30) { cc.enabled = true; Go(State.Search); }
        }

        void Land()
        {
            if (target == null || target.dead) return;
            var to = target.transform.position - transform.position; if (to.magnitude > def.attackRange + 0.4f || !Visible(target)) return;   // never through walls
            target.Damage(def.damage, actor);
            if (def.knockback > 0) { var tcc = target.GetComponent<CharacterController>(); var push = to; push.y = 0; push = push.normalized * def.knockback; if (tcc && tcc.enabled) tcc.Move(push + Vector3.up * 0.2f); }
        }

        void Hurt(Actor from)
        {
            if (state == State.Dead) return;
            if (!string.IsNullOrEmpty(def.hitTrigger) && Random.value < 0.6f) Trigger(def.hitTrigger);
            if (from != null && from != actor && from.faction != Factions.Undead && (target == null || (from.transform.position - transform.position).sqrMagnitude < (target.transform.position - transform.position).sqrMagnitude))
            { target = from; seenAt = Time.time; lastSeen = from.transform.position; if (state == State.Roam || state == State.Search) Go(State.Chase); }
            if (state == State.Resurrect && Time.time > riseFrom) { transform.position = Story.Anchors.Ground(transform.position) + Vector3.up * 0.12f; model.localPosition = Vector3.zero; cc.enabled = true; Go(State.Chase); }
        }

        void Die(Actor from)
        {
            PlayerKilled = from != null && from.isPlayer; state = State.Dead; deadAt = Time.time; cc.enabled = false;
            if (!string.IsNullOrEmpty(def.deathTrigger) && anim && HasParam(def.deathTrigger)) Trigger(def.deathTrigger); else if (anim) anim.enabled = false;
            Voice(def.deaths, 0.5f, 0.45f); Live.Remove(this);
            if (OutbreakManager.Instance) OutbreakManager.Instance.Killed(this);
        }

        void DeadUpdate()
        {
            if (!(anim && anim.enabled) && Time.time - deadAt < 1 && !actor.ragdolled) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(-88, transform.eulerAngles.y, 0), 5 * Time.deltaTime);
            // bodies stay a while, then go back to the pool when nobody's looking
            if (Time.time - deadAt > 10 && (Time.time - deadAt > 40 || !OutbreakManager.InView(transform.position))) OutbreakManager.Instance?.Recycle(this);
        }

        public void Go(State s) { if (state == s) return; state = s; stateAt = Time.time; if (s != State.Climb && model && def.gait != ZombieGait.Crawl) model.localRotation = Quaternion.identity; }
        void PickRoam() { var r = Random.insideUnitCircle * 22f; roamTo = home + new Vector3(r.x, 0, r.y); }
        void Face(Vector3 dir, float dt, float rate) { dir.y = 0; if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-rate * dt)); }
        bool HasParam(string p) { if (anim == null) return false; foreach (var x in anim.parameters) if (x.name == p) return true; return false; }
        void Trigger(string p) { if (anim == null || string.IsNullOrEmpty(p)) return; if (HasParam(p)) anim.SetTrigger(p); else if (warnedParams.Add(p)) Debug.Log($"[outbreak] animator has no '{p}' trigger (hook unused)"); }
        void Voice(AudioClip[] clips, float vol, float pitch)
        {
            var clip = clips != null && clips.Length > 0 ? clips[Random.Range(0, clips.Length)] : Growl();
            Sfx.At(clip, transform.position + Vector3.up * 1.5f, vol, 35);
        }
        static AudioClip growl;
        // Placeholder voice (no zombie audio assets in the project): a short low, noisy growl.
        static AudioClip Growl()
        {
            if (growl) return growl; int rate = 22050, n = rate * 7 / 10; var d = new float[n]; var rnd = new System.Random(9); float lp = 0;
            for (int i = 0; i < n; i++) { float t = (float)i / rate, env = Mathf.Sin(Mathf.PI * t / 0.7f); lp += ((float)rnd.NextDouble() * 2 - 1 - lp) * 0.08f; d[i] = env * (0.6f * lp + 0.25f * Mathf.Sin(2 * Mathf.PI * (70 + 15 * Mathf.Sin(t * 9)) * t)); }
            growl = AudioClip.Create("zombie growl", n, 1, rate, false); growl.SetData(d, 0); return growl;
        }
        void OnDisable() { Live.Remove(this); }
    }
}
