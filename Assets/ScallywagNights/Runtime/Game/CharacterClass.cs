using UnityEngine;

namespace ScallywagNights.Game
{
    internal enum CharacterClass
    {
        Shooter, Brawler, Necro, Caster, ShapeShifter, Healer, Stealthy, GodTier, Conventional
    }

    internal static class CharacterClasses
    {
        internal static CharacterClass Assign(string id, string faction)
        {
            if (Factions.Invincible(id)) return CharacterClass.GodTier;
            if (faction == Factions.Dogs || id == "ninja") return CharacterClass.Stealthy;
            if (faction != Factions.Scallywags && Story.Canon.Character(id)?.ascended != true)
                return CharacterClass.Conventional;
            // Stable across platforms, sessions, and streaming. Shared archetypes retain the
            // same assignment until they have their own persistent character identifiers.
            uint hash = 2166136261;
            unchecked
            {
                foreach (char c in faction ?? "") hash = (hash ^ c) * 16777619;
                hash = (hash ^ '/') * 16777619;
                foreach (char c in id ?? "") hash = (hash ^ c) * 16777619;
            }
            return (CharacterClass)(hash % 6);
        }

        internal static float Visibility(Actor actor) =>
            actor && actor.Class == CharacterClass.Stealthy && actor.characterId != "ninja" ? .63f : 1f;

        internal static string Display(CharacterClass value) => value switch
        {
            CharacterClass.ShapeShifter => "Shape Shifter",
            CharacterClass.GodTier => "God Tier",
            CharacterClass.Conventional => "Conventional",
            _ => value.ToString()
        };

        internal static bool TryAbility(Actor user, Actor enemy)
        {
            if (!user || user.dead || Time.time < user.NextClassAbility) return false;
            var type = user.Class;
            if (type == CharacterClass.Healer)
            {
                Actor target = user.health < user.maxHealth * .78f ? user : null;
                foreach (var ally in Actor.All)
                {
                    if (!ally || ally.dead || (ally.Chest - user.Chest).sqrMagnitude > 36 ||
                        !Factions.Allied(user.faction, ally.faction) || ally.health >= ally.maxHealth * .78f) continue;
                    if (ally != user && !ClearLine(user, ally)) continue;
                    if (!target || ally.health / ally.maxHealth < target.health / target.maxHealth) target = ally;
                }
                if (!target) return false;
                target.health = Mathf.Min(target.maxHealth, target.health + 30);
                Fx.Tracer(user.Chest, target == user ? target.Chest + Vector3.up : target.Chest, false);
            }
            else if (type == CharacterClass.Caster)
            {
                if (!enemy || enemy.dead || Factions.Allied(user.faction, enemy.faction) ||
                    (enemy.Chest - user.Chest).sqrMagnitude > 256 || !ClearLine(user, enemy)) return false;
                user.ClassShieldUntil = Time.time + 4;
                Fx.Tracer(user.Chest, enemy.Chest, false);
                enemy.Damage(20, user);
                if (user.isPlayer) Police.Crime(enemy, enemy.dead);
                Traffic.Pedestrians.Alarm(user.transform.position, 22);
            }
            else return false;

            user.NextClassAbility = Time.time + 14;
            return true;
        }

        static bool ClearLine(Actor user, Actor target)
        {
            Vector3 start = user.Chest + (target.Chest - user.Chest).normalized * .45f;
            return !Physics.Linecast(start, target.Chest, out var hit, ~(1 << 2 | 1 << 4),
                       QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<Actor>() == target;
        }
    }
}
