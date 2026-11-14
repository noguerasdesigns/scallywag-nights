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
        public Actor lastAttacker; public float lastHitTime = -99;
        public System.Action<Actor, float> onDamaged; public System.Action<Actor> onDied;
        public static readonly List<Actor> All = new List<Actor>();

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static bool TestGodPlayer;   // test hook (Diagnostics.God): survives scene reloads
        public void Setup(string id, string fac, float hp) { characterId = id; faction = fac; maxHealth = health = hp; dead = false; invincible = Factions.Invincible(id); lastAttacker = null; }

        public void Damage(float amount, Actor from)
        {
            if (dead) return;
            lastAttacker = from; lastHitTime = Time.time;
            if (!invincible && !(TestGodPlayer && GameBootstrap.Instance && GameBootstrap.Instance.Player && gameObject == GameBootstrap.Instance.Player.gameObject)) health -= amount;
            onDamaged?.Invoke(from, amount);
            if (health <= 0) { health = 0; dead = true; onDied?.Invoke(from); }
        }

        public Vector3 Chest => transform.position + Vector3.up * 1.25f;
    }
}
