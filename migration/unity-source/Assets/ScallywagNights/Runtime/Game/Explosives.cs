// Explosions, frag grenades and rockets.
//   Explode     damage falls off with distance from the blast; walls between the blast and a body soak most of it.
//               Bodies are thrown (ragdoll blast), loose rigidbodies are pushed, people nearby scatter. A fireball,
//               flash, smoke, sparks and a scorch mark, and a low boom that carries.
//   Grenade     a bouncing frag on a 2.6 s fuse.
//   Rocket      flies straight at 60 m/s with a smoke trail and bursts on whatever it meets (or brushes past a body).
// Friendly fire follows Actor.Shield, so in an arena match your own blasts don't hurt your team.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Player;

namespace ScallywagNights.Game
{
    public static class Explosives
    {
        public const float GrenadeRadius = 7f, GrenadeDamage = 130f, RocketRadius = 6f, RocketDamage = 150f, RocketSpeed = 60f;
        static readonly Collider[] near = new Collider[64];

        public static void Explode(Vector3 at, float radius, float damage, Actor by, Actor direct = null)
        {
            // people
            foreach (var a in new List<Actor>(Actor.All))
            {
                if (!a || a.dead || World.SafeHavens.Contains(a.transform.position)) continue;   // blasts stop at a safe haven's line
                var to = a.Chest - at; float d = to.magnitude; if (d > radius) continue;
                float k = Mathf.Lerp(1f, .12f, Mathf.Pow(d / radius, 1.2f));
                var from = at + Vector3.up * .4f;
                if (Physics.Linecast(from, a.Chest, out var hit, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<Actor>() != a) k *= .25f;   // cover soaks most of it
                float dmg = damage * k + (a == direct ? damage * .4f : 0);
                a.Hit(dmg, by, a.Chest, to.sqrMagnitude > .01f ? to.normalized : Vector3.up, Mathf.Lerp(14f, 4f, d / radius));
                if (by && by.isPlayer) Police.Crime(a, a.dead);
            }
            // loose things
            int n = Physics.OverlapSphereNonAlloc(at, radius * 1.5f, near, ~0, QueryTriggerInteraction.Ignore);
            var pushed = new HashSet<Rigidbody>();
            for (int i = 0; i < n; i++) { var rb = near[i].attachedRigidbody; if (rb && !rb.isKinematic && pushed.Add(rb)) rb.AddExplosionForce(rb.mass * 9f, at, radius * 1.5f, .8f, ForceMode.Impulse); }
            // scorch on the ground (or the wall it hit)
            if (Physics.Raycast(at + Vector3.up * .5f, Vector3.down, out var ground, 3f, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore)) BuildingDamage.Mark(ground);
            ExplosionFx.Spawn(at, radius);
            Sfx.At(Sfx.Shot(.16f, 1.8f), at, 1.4f, 600); Sfx.At(Sfx.Shot(.4f, .7f), at, 1f, 250);
            Traffic.Pedestrians.Alarm(at, 90);
            if (!Arena.ArenaMatch.Active) Police.Gunfire(at);
        }

        public static Grenade Throw(Vector3 from, Vector3 velocity, Actor by, float fuse = 2.6f) => Grenade.Spawn(from, velocity, by, fuse);
        public static Rocket Fire(Vector3 from, Vector3 dir, Actor by) => Rocket.Spawn(from, dir, by);

        // Launch speed that lands a lob near `target` at a 35° angle (clamped to a throwable arm).
        public static Vector3 Lob(Vector3 from, Vector3 target, float maxSpeed = 22f)
        {
            var d = target - from; var flat = new Vector3(d.x, 0, d.z); float x = flat.magnitude, y = d.y, ang = 35 * Mathf.Deg2Rad, g = -Physics.gravity.y;
            float den = 2 * Mathf.Cos(ang) * Mathf.Cos(ang) * (x * Mathf.Tan(ang) - y);
            float v = den > .01f ? Mathf.Sqrt(g * x * x / den) : maxSpeed; v = Mathf.Min(v, maxSpeed);
            var dir = flat.sqrMagnitude > .01f ? flat.normalized : Vector3.forward;
            return dir * v * Mathf.Cos(ang) + Vector3.up * v * Mathf.Sin(ang);
        }

        // Glowing effects use the city's neon shader (HDRP Unlit, HDR colour): k 1 is about as bright as a neon sign.
        static readonly Dictionary<int, Material> glows = new Dictionary<int, Material>();
        internal static Material Glow(Color c, float k)
        {
            int key = (c.GetHashCode() * 31) ^ k.GetHashCode(); if (glows.TryGetValue(key, out var m) && m) return m;
            var wa = World.WorldAssets.Instance;
            m = wa && wa.neonCyan ? new Material(wa.neonCyan) : new Material(Shader.Find("HDRP/Unlit"));
            m.name = "Fx glow"; m.SetColor("_UnlitColor", c * 5 * k);
            return glows[key] = m;
        }
        static Material smoke;
        internal static Material Smoke()
        {
            if (smoke) return smoke;
            var sh = Shader.Find("HDRP/Lit"); smoke = new Material(sh) { name = "Fx smoke" };
            smoke.SetColor("_BaseColor", new Color(.34f, .33f, .33f, .75f)); smoke.SetFloat("_Smoothness", 0); smoke.SetFloat("_Metallic", 0);
            try { smoke.SetFloat("_SurfaceType", 1); smoke.SetFloat("_BlendMode", 0); UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(smoke); } catch { }
            return smoke;
        }
        static MaterialPropertyBlock mpb;
        // Per-puff opacity (the smoke material is transparent).
        internal static void Fade(Renderer r, float alpha)
        {
            if (!r) return; mpb ??= new MaterialPropertyBlock(); r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", new Color(.34f, .33f, .33f, Mathf.Clamp01(alpha) * .75f)); r.SetPropertyBlock(mpb);
        }
        internal static GameObject Ball(PrimitiveType t, Vector3 at, float size, Material m)
        {
            var g = GameObject.CreatePrimitive(t); Object.Destroy(g.GetComponent<Collider>()); g.layer = 2;
            g.transform.position = at; g.transform.localScale = Vector3.one * size;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g;
        }
    }

    // The look of a blast: flash, fireball, sparks thrown out under gravity, smoke that rises and thins.
    public sealed class ExplosionFx : MonoBehaviour
    {
        public static ExplosionFx Last;
        float t0, radius; Light flash; Transform fire, core;
        readonly List<(Transform t, Vector3 from, Vector3 v)> sparks = new List<(Transform, Vector3, Vector3)>();
        readonly List<(Transform t, Vector3 from, Vector3 v, float size, Renderer r)> puffs = new List<(Transform, Vector3, Vector3, float, Renderer)>();

        public static void Spawn(Vector3 at, float radius)
        {
            var go = new GameObject("Explosion"); go.transform.position = at;
            var fx = go.AddComponent<ExplosionFx>(); fx.t0 = Time.time; fx.radius = radius; Last = fx;
            var l = new GameObject("Flash"); l.transform.SetParent(go.transform, false); l.transform.localPosition = Vector3.up * .8f;
            fx.flash = l.AddComponent<Light>(); fx.flash.type = LightType.Point; fx.flash.range = radius * 5; fx.flash.color = new Color(1f, .62f, .3f); fx.flash.intensity = 30000;
            l.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            fx.fire = Explosives.Ball(PrimitiveType.Sphere, at + Vector3.up * .5f, .2f, Explosives.Glow(new Color(1f, .45f, .12f), 3f)).transform; fx.fire.SetParent(go.transform, true);
            fx.core = Explosives.Ball(PrimitiveType.Sphere, at + Vector3.up * .5f, .2f, Explosives.Glow(new Color(1f, .9f, .6f), 5f)).transform; fx.core.SetParent(go.transform, true);
            for (int i = 0; i < 16; i++)
            {
                var from = at + Vector3.up * .4f;
                var s = Explosives.Ball(PrimitiveType.Cube, from, .06f, Explosives.Glow(new Color(1f, .7f, .3f), 4f)).transform; s.SetParent(go.transform, true);
                fx.sparks.Add((s, from, (Random.onUnitSphere + Vector3.up * .9f).normalized * Random.Range(8f, 18f)));
            }
            for (int i = 0; i < 9; i++)
            {
                var from = at + Random.insideUnitSphere * radius * .25f + Vector3.up * .6f; from.y = Mathf.Max(from.y, at.y + .3f);
                var p = Explosives.Ball(PrimitiveType.Sphere, from, .5f, Explosives.Smoke()).transform; p.SetParent(go.transform, true);
                fx.puffs.Add((p, from, new Vector3(Random.Range(-.6f, .6f), Random.Range(.8f, 1.8f), Random.Range(-.6f, .6f)), Random.Range(.35f, .55f) * radius, p.GetComponent<Renderer>()));
            }
            fx.Pose(0);
            Destroy(go, 4.5f);
        }

        public float hold = -1;   // test: show this moment of the blast and stay there
        void Update() => Pose(hold >= 0 ? hold : Time.time - t0);

        // Everything is a function of the time since the blast (so a test can show any moment of it).
        public void Pose(float t)
        {
            flash.intensity = 30000 * Mathf.Exp(-t * 9); flash.enabled = t < .7f;
            float grow = Mathf.Clamp01(.15f + t / .18f), fade = Mathf.Clamp01((t - .18f) / .45f);
            if (fire) { fire.localScale = Vector3.one * radius * .75f * grow * (1 - fade * .85f); fire.gameObject.SetActive(t < .65f); }
            if (core) { core.localScale = Vector3.one * radius * .4f * grow * (1 - fade); core.gameObject.SetActive(t < .5f); }
            foreach (var (s, from, v0) in sparks) if (s) { s.gameObject.SetActive(t < 1.1f); s.position = from + v0 * t + .5f * Physics.gravity * t * t; }
            foreach (var (p, from, v, size, r) in puffs) if (p)
            {
                float k = Mathf.Clamp01(t / 4f);
                p.position = from + v * (t - .35f * t * k); p.localScale = Vector3.one * size * Mathf.Lerp(.45f, 1.3f, Mathf.Sqrt(k));
                Explosives.Fade(r, Mathf.Clamp01(t / .3f) * (1 - k));
            }
        }
    }

    public sealed class Grenade : MonoBehaviour
    {
        Actor by; float explodeAt; bool done;
        static PhysicsMaterial bounce;

        public static Grenade Spawn(Vector3 from, Vector3 velocity, Actor by, float fuse)
        {
            var src = ProceduralWeapons.Template("FRAG");
            var go = src ? Instantiate(src.gameObject) : Explosives.Ball(PrimitiveType.Sphere, from, .08f, Explosives.Smoke());
            go.name = "Frag grenade"; go.transform.position = from; go.transform.rotation = Random.rotation; go.layer = 2;
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            var col = go.AddComponent<SphereCollider>(); col.radius = .045f;
            if (!bounce) bounce = new PhysicsMaterial("Grenade") { bounciness = .35f, dynamicFriction = .6f, staticFriction = .6f, bounceCombine = PhysicsMaterialCombine.Maximum };
            col.sharedMaterial = bounce;
            var rb = go.AddComponent<Rigidbody>(); rb.mass = .4f; rb.linearDamping = .05f; rb.angularDamping = .4f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = velocity; rb.angularVelocity = Random.insideUnitSphere * 12;
            if (by) foreach (var c in by.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(col, c);
            var g = go.AddComponent<Grenade>(); g.by = by; g.explodeAt = Time.time + fuse;
            Sfx.At(Sfx.Tone(520, .12f), from, .5f, 30);
            return g;
        }

        void Update()
        {
            if (done || Time.time < explodeAt) return;
            done = true; Explosives.Explode(transform.position + Vector3.up * .1f, Explosives.GrenadeRadius, Explosives.GrenadeDamage, by);
            Destroy(gameObject);
        }
        void OnCollisionEnter(Collision c) { if (c.relativeVelocity.magnitude > 3) Sfx.At(Sfx.Tone(900, .05f), transform.position, .35f, 25); }
    }

    public sealed class Rocket : MonoBehaviour
    {
        Actor by; Vector3 vel; float born, nextPuff; bool done; Light glow;

        public static Rocket Spawn(Vector3 from, Vector3 dir, Actor by)
        {
            var go = new GameObject("Rocket"); go.transform.position = from; go.transform.rotation = Quaternion.LookRotation(dir); go.layer = 2;
            var body = Explosives.Ball(PrimitiveType.Capsule, from, 1, Explosives.Smoke()).transform; body.SetParent(go.transform, false);
            body.localPosition = Vector3.zero; body.localRotation = Quaternion.Euler(90, 0, 0); body.localScale = new Vector3(.09f, .32f, .09f);
            var tail = Explosives.Ball(PrimitiveType.Sphere, from, 1, Explosives.Glow(new Color(1f, .6f, .25f), 4f)).transform; tail.SetParent(go.transform, false);
            tail.localPosition = new Vector3(0, 0, -.38f); tail.localScale = new Vector3(.12f, .12f, .3f);
            var l = new GameObject("Motor"); l.transform.SetParent(go.transform, false); l.transform.localPosition = new Vector3(0, 0, -.5f);
            var light = l.AddComponent<Light>(); light.type = LightType.Point; light.range = 8; light.intensity = 2500; light.color = new Color(1f, .65f, .35f);
            l.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            var r = go.AddComponent<Rocket>(); r.by = by; r.vel = dir.normalized * Explosives.RocketSpeed; r.born = Time.time; r.glow = light;
            Sfx.At(Sfx.Shot(.3f, .9f), from, 1.1f, 260);
            return r;
        }

        void Update()
        {
            if (done) return;
            float dt = Time.deltaTime; var p = transform.position; var step = vel * dt; var next = p + step;
            Actor direct = null; Vector3? burst = null;
            if (Physics.Raycast(p, step.normalized, out var hit, step.magnitude + .1f, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore))
            {
                var a = hit.collider.GetComponentInParent<Actor>();
                if (a != by || Time.time - born > .3f) { burst = hit.point - step.normalized * .15f; direct = a; }
            }
            if (burst == null)   // brushing past a body (the player isn't hit by rays)
                foreach (var a in Actor.All)
                {
                    if (!a || a.dead || a == by) continue; var c = a.Chest; var t = Mathf.Clamp01(Vector3.Dot(c - p, step) / Mathf.Max(1e-4f, step.sqrMagnitude));
                    if ((p + step * t - c).sqrMagnitude < 1f) { burst = p + step * t; direct = a; break; }
                }
            if (burst == null && Time.time - born > 6f) burst = p;
            if (burst != null)
            {
                done = true; Explosives.Explode(burst.Value, Explosives.RocketRadius, Explosives.RocketDamage, by, direct);
                Destroy(gameObject); return;
            }
            transform.position = next;
            if (Time.time >= nextPuff)
            {
                nextPuff = Time.time + .035f;
                var puff = Explosives.Ball(PrimitiveType.Sphere, p - vel.normalized * .5f, .25f, Explosives.Smoke()); puff.AddComponent<Puff>();
            }
        }
    }

    // One puff of a rocket's trail: swells and fades out.
    public sealed class Puff : MonoBehaviour
    {
        float t0; void Start() { t0 = Time.time; Destroy(gameObject, 1.2f); }
        Renderer r;
        void Update() { float k = (Time.time - t0) / 1.2f; transform.localScale = Vector3.one * Mathf.Lerp(.25f, 1.1f, k); transform.position += Vector3.up * Time.deltaTime * .4f; if (!r) r = GetComponent<Renderer>(); Explosives.Fade(r, .8f * (1 - k)); }
    }
}
