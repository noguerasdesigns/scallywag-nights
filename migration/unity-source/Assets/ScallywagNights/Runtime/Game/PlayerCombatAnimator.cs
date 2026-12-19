// Drives the default character's Mixamo combat animations (Resources/Animation/PlayerCombat.controller, built by
// EditorTools.PlayerCombatAnimSetup): the upper-body gun layer fades in when a weapon is out, picks the rifle or pistol
// stance, plays the firing loops and the pistol shot in time with the trigger, and the death plays when the player falls.
// The weapon grip IK (WeaponGrip) still places the hands on the gun afterwards, so the stance shapes the torso, shoulders
// and head while the hands stay exactly on the weapon.
using UnityEngine;
using ScallywagNights.Player;

namespace ScallywagNights.Game
{
    public sealed class PlayerCombatAnimator : MonoBehaviour
    {
        PlayerController pc; PlayerWeapons wp; Actor me; Animator an; int gunLayer = -1; float weight, lastShot = -9; bool wasDead;
        static readonly int Armed = Animator.StringToHash("Armed"), Pistol = Animator.StringToHash("Pistol"), Firing = Animator.StringToHash("Firing"), Shot = Animator.StringToHash("Shot"), Die = Animator.StringToHash("Die");
        public bool Active => gunLayer >= 0;
        public string Status => an ? $"controller {an.runtimeAnimatorController?.name} gun layer {gunLayer} weight {weight:0.00} armed {an.GetBool(Armed)} pistol {an.GetBool(Pistol)} firing {an.GetBool(Firing)} state {StateName()}" : "no animator";

        void Start()
        {
            pc = GetComponent<PlayerController>(); wp = GetComponent<PlayerWeapons>(); me = GetComponent<Actor>(); an = pc ? pc.animator : null;
            var ctrl = Resources.Load<RuntimeAnimatorController>("Animation/PlayerCombat");
            if (!an || !ctrl || !wp) { Debug.LogWarning("[combat anim] not set up: " + (ctrl ? "no animator" : "PlayerCombat controller missing")); enabled = false; return; }
            an.runtimeAnimatorController = ctrl; gunLayer = an.GetLayerIndex("Gun");
            wp.Fired += OnFired;
        }
        void OnDestroy() { if (wp) wp.Fired -= OnFired; }

        void OnFired() { lastShot = Time.time; if (an && an.GetBool(Pistol)) an.SetTrigger(Shot); }

        void Update()
        {
            if (!an || gunLayer < 0) return;
            bool armed = wp.Current > 0 && !wp.Def.melee && !me.dead && !PlayerVehicle.Driving && !PlayerActions.HidesWeapon && !pc.Flying;
            bool pistol = armed && WeaponGrip.TryGet(FirstPersonWeapon.ArtFor(wp.Current), out var spec) && spec.pistol;
            an.SetBool(Armed, armed); an.SetBool(Pistol, pistol); an.SetBool(Firing, armed && Time.time - lastShot < .22f);
            // a pistol at the low ready is just carried (the idle arms); raised to aim or fire, the two-handed stance takes over
            bool stance = armed && (!pistol || pc.Aiming || Time.time - lastShot < .6f);
            weight = Mathf.MoveTowards(weight, stance ? 1 : 0, Time.deltaTime * 6); an.SetLayerWeight(gunLayer, weight);
            if (me.dead && !wasDead) an.SetTrigger(Die);
            if (!me.dead && wasDead) { an.ResetTrigger(Die); an.Play("Locomotion", 0, 0); }   // back on your feet after a respawn
            wasDead = me.dead;
        }

        string StateName()
        {
            var ac = an.runtimeAnimatorController as RuntimeAnimatorController; if (!ac) return "?";
            var info = an.GetCurrentAnimatorStateInfo(gunLayer);
            foreach (var n in new[] { "Unarmed", "Rifle stance", "Rifle firing", "Rifle firing on the move", "Pistol stance", "Pistol firing", "Pistol shot" }) if (info.IsName(n)) return n;
            return "other";
        }
    }
}
