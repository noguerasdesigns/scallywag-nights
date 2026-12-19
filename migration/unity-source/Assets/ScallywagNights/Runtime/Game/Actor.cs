// Anything that can be shot: the player, pedestrians, gang members, police units.
using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.Game
{
    public class Actor : MonoBehaviour
    {
        public string characterId, faction = Factions.Civilian;
        public float health = 100, maxHealth = 100;
        public bool isPlayer, invincible, dead;
        internal CharacterClass Class => CharacterClasses.Assign(characterId, faction);
        internal float NextClassAbility, ClassShieldUntil;
        public Actor lastAttacker; public float lastHitTime = -99;
        public bool ragdolled;                                   // died into a physics body (Ragdoll)
        Vector3 hitPoint, hitDir; float hitBlast; int hitFrame = -1; int bleeds = -1;
        // Damage with where it landed: blood comes out of the wound and the body falls the way it was pushed.
        public void Hit(float amount, Actor from, Vector3 point, Vector3 dir, float blast = 0)
        {
            hitPoint = point; hitDir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward; hitBlast = blast; hitFrame = Time.frameCount;
            // a bullet to the head kills outright, police included (only the story's God Tier characters survive it)
            if ((!isPlayer || Arena.ArenaMatch.Active) && !dead && blast <= 0 && IsHeadshot(point))
            {
                LastHeadshot = Time.time;
                if (Factions.HeadshotProof(characterId, faction)) amount *= 3;   // Scallywags (and elite Proph) take a headshot, they are not killed by one
                else if (!Factions.Invincible(characterId)) { invincible = false; amount = Mathf.Max(amount, health + 1); }
            }
            Damage(amount, from);
        }
        public static float LastHeadshot = -99;
        Transform headBone; bool headLooked;
        public bool IsHeadshot(Vector3 point)
        {
            if (!headLooked) { headLooked = true; var an = GetComponentInChildren<Animator>(true); if (an != null && an.isHuman) headBone = an.GetBoneTransform(HumanBodyBones.Head); }
            float s = Mathf.Max(.3f, transform.lossyScale.y);
            if (headBone != null)
            {   // the skull: a sphere round the head bone (which sits at the base of the skull), reaching up to the crown
                var centre = headBone.position + Vector3.up * .08f * s;
                return (point - centre).sqrMagnitude < (.16f * s) * (.16f * s);
            }
            var local = point - transform.position; return local.y > 1.52f * s && new Vector2(local.x, local.z).sqrMagnitude < .3f * .3f * s * s;
        }
        public System.Action<Actor, float> onDamaged; public System.Action<Actor> onDied;
        public static readonly List<Actor> All = new List<Actor>();

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static bool TestGodPlayer;   // test hook (Diagnostics.God): survives scene reloads
        public void Setup(string id, string fac, float hp) { characterId = id; faction = fac; maxHealth = health = hp * Factions.Toughness(id, fac); dead = false; NextClassAbility = ClassShieldUntil = 0; invincible = Factions.Invincible(id); lastAttacker = null; if (ragdolled || GetComponent<Ragdoll>()) Ragdoll.Restore(gameObject); ragdolled = false; bleeds = -1; }

        // Who may not hurt whom (arena teammates). Returns true to ignore the damage.
        public static System.Func<Actor, Actor, bool> Shield;
        // Every hit that landed, for the combat HUD (hit markers, kill confirms, damage direction).
        public enum DamageKind { Kinetic, Blast, Blade, Headshot }
        public struct DamageEvent { public Actor victim, from; public float amount, armorAbsorbed; public Vector3 point, dir; public DamageKind kind; public bool fatal; }
        public static event System.Action<DamageEvent> Damaged;
        // Body armour (arena): soaks 60% of each hit until it is gone.
        public float armor, maxArmor;
        public void Damage(float amount, Actor from)
        {
            if (dead) return;
            if (from != null && from != this && Shield != null && Shield(this, from)) return;
            if (from != null && from != this && World.SafeHavens.Blocks(transform.position, from.transform.position)) return;   // neutral ground
            bool explicitLethalHit = hitFrame == Time.frameCount && amount > health && hitBlast <= 0 && IsHeadshot(hitPoint);
            if (!explicitLethalHit && Time.time < ClassShieldUntil) amount *= .55f;
            lastAttacker = from; lastHitTime = Time.time;
            bool playerSpared = isPlayer && GameState.Invincible && !Arena.ArenaMatch.Active;   // Options > Invincible (never in a match)
            float absorbed = 0;
            if (armor > 0 && !explicitLethalHit) { absorbed = Mathf.Min(armor, amount * .6f); armor -= absorbed; amount -= absorbed; }
            DamageKind kind = hitFrame != Time.frameCount ? DamageKind.Blade : hitBlast > 0 ? DamageKind.Blast : Time.time - LastHeadshot < .001f ? DamageKind.Headshot : DamageKind.Kinetic;
            if (!invincible && !playerSpared && !(TestGodPlayer && GameBootstrap.Instance && GameBootstrap.Instance.Player && gameObject == GameBootstrap.Instance.Player.gameObject)) health -= amount;
            onDamaged?.Invoke(from, amount);
            // where it landed: the caller said (Hit), or centre mass, coming from the attacker
            bool known = hitFrame == Time.frameCount; var at = known ? hitPoint : Chest + Random.insideUnitSphere * 0.15f;
            var dir = known ? hitDir : (from != null && from != this ? (Chest - from.Chest).normalized : -transform.forward); float blast = known ? hitBlast : 0; hitFrame = -1;
            bool fatal = health <= 0;
            Damaged?.Invoke(new DamageEvent { victim = this, from = from, amount = amount, armorAbsorbed = absorbed, point = at, dir = dir, kind = kind, fatal = fatal });
            if (!isPlayer && !(invincible && !fatal) && Bleeds && (health < maxHealth || fatal)) Gore.Hit(at, dir, amount, fatal);
            if (fatal)
            {
                health = 0; dead = true; onDied?.Invoke(from);
                if (!isPlayer)
                {
                    var an = GetComponentInChildren<Animator>();
                    // whoever handled the death let go of the animator (or it was a blast): the body falls for real
                    if ((an == null || !an.enabled || blast > 0) && Ragdoll.Kill(this, at, dir * (blast > 0 ? 0 : 1), blast)) { ragdolled = true; if (Bleeds) Gore.Bleed(this); }
                }
            }
        }
        bool Bleeds { get { if (bleeds < 0) { var an = GetComponentInChildren<Animator>(true); bleeds = an != null && an.isHuman ? 1 : 0; } return bleeds == 1; } }

        public Vector3 Chest => transform.position + Vector3.up * 1.25f;
    }
}
