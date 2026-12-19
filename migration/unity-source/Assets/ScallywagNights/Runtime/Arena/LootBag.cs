// What a fighter carried, dropped where they fell: their weapons with the ammo left for them, and their frags.
// Walk over it to take it all (weapons you don't have become yours, ammo for ones you do tops you up). Bots grab the
// frags. A bag lasts 60 s; a glowing marker shows where it is.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ScallywagNights.Game;

namespace ScallywagNights.Arena
{
    public sealed class LootBag : MonoBehaviour
    {
        public static readonly List<LootBag> All = new List<LootBag>();
        public readonly List<(int slot, int rounds)> weapons = new List<(int, int)>();
        public int grenades; public string owner; float expires; Transform spin;
        public const float Reach = 1.8f;

        public string Summary
        {
            get
            {
                var parts = weapons.Select(w => PlayerWeapons.Defs[w.slot].name).ToList();
                if (grenades > 0) parts.Add(grenades == 1 ? "1 frag" : $"{grenades} frags");
                return string.Join(" · ", parts);
            }
        }

        public static LootBag Drop(Vector3 at, string owner, IEnumerable<(int slot, int rounds)> weapons, int grenades)
        {
            var list = weapons.Where(w => w.slot > 0).ToList(); if (list.Count == 0 && grenades <= 0) return null;
            var go = new GameObject($"Loot ({owner})"); go.transform.position = at + Vector3.up * .05f;
            var bag = go.AddComponent<LootBag>(); bag.owner = owner; bag.weapons.AddRange(list); bag.grenades = grenades; bag.expires = Time.time + 60;
            var wa = World.WorldAssets.Instance;
            if (wa && wa.cube)
            {
                var box = Explosives.Ball(PrimitiveType.Cube, at + Vector3.up * .2f, 1, wa.metalDark); box.transform.SetParent(go.transform, true); box.transform.localScale = new Vector3(.55f, .3f, .35f);
                var strip = Explosives.Ball(PrimitiveType.Cube, at + Vector3.up * .36f, 1, Explosives.Glow(new Color(1f, .8f, .2f), .8f)); strip.transform.SetParent(go.transform, true); strip.transform.localScale = new Vector3(.57f, .03f, .37f);
                var ring = Explosives.Ball(PrimitiveType.Cylinder, at + Vector3.up * .02f, 1, Explosives.Glow(new Color(1f, .8f, .2f), .5f)); ring.transform.SetParent(go.transform, true); ring.transform.localScale = new Vector3(1.6f, .01f, 1.6f);
                bag.spin = box.transform.parent;
            }
            All.Add(bag); return bag;
        }

        void Update()
        {
            if (Time.time > expires) { Destroy(gameObject); return; }
            transform.Rotate(0, 40 * Time.deltaTime, 0);
        }
        void OnDestroy() => All.Remove(this);

        // The player takes everything; returns what was taken for the banner.
        public string TakeAll(PlayerWeapons w)
        {
            var got = new List<string>();
            foreach (var (slot, rounds) in weapons)
            {
                var d = PlayerWeapons.Defs[slot];
                if (!w.owned[slot]) { w.owned[slot] = true; w.ammo[slot] = Mathf.Min(d.mag, rounds); w.reserve[slot] = Mathf.Max(0, rounds - d.mag); got.Add(d.name); }
                else if (!d.melee && rounds > 0) { w.reserve[slot] += rounds; got.Add($"{d.name} ammo"); }
            }
            if (grenades > 0) { int take = Mathf.Min(grenades, 6 - w.grenades); if (take > 0) { w.grenades += take; got.Add(take == 1 ? "1 frag" : $"{take} frags"); } }
            Destroy(gameObject);
            return got.Count == 0 ? null : string.Join(", ", got);
        }
    }
}
