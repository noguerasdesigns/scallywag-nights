// What the next match is: the arena, the format (1v1, 2v2, 4v4), who is on each side and how hard the bots are.
// Filled in by the main menu, read by ArenaMatch after the scene reloads. Each side is either a whole faction (its
// members fill the team) or a mix of individual characters. Every seat is a Slot, so an online player can later take
// a seat that a bot holds today without the match code changing.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ScallywagNights.Characters;
using ScallywagNights.Game;

namespace ScallywagNights.Arena
{
    public enum ArenaFormat { OneVsOne = 1, TwoVsTwo = 2, FourVsFour = 4 }
    public enum BotSkill { Easy, Normal, Hard }

    public enum ArenaMode { Territory, TeamDeathmatch }

    // An arena is a whole district: its territory polygon from the city data is the boundary.
    public sealed class ArenaSite
    {
        public string id, name, blurb; public int zone;
        public ArenaSite(string id, string name, string blurb, int zone) { this.id = id; this.name = name; this.blurb = blurb; this.zone = zone; }
        public float[] Ring { get { var w = World.WorldData.Load(); if (w.territories != null) foreach (var t in w.territories) if (t.zone == zone) return t.ring; return null; } }
    }

    // A class is a loadout: a main weapon, a sidearm, a blade, grenades. Slots index PlayerWeapons.Defs:
    // 1 pistol, 2 Uzi, 3 M4, 4 AK, 5 SAW, 6 AA-12, 7 Barrett, 8 RPG, 9 knife, 10 machete.
    public sealed class ArenaClass
    {
        public string id, name, blurb; public int primary, secondary, melee, grenades, rockets; public float health = 1, bladeDamage = 1;
        public int[] Weapons => new[] { primary, secondary, melee };
    }

    // One side of the match. Faction != null: the faction's own members. Otherwise the listed characters (or random ones).
    public sealed class TeamPick
    {
        public string faction;            // e.g. "the-dogs"; null for a mix of individuals
        public string character;          // the human's character on the player side; a featured character on the other side
        public bool Mixed => faction == null;
    }

    public enum SeatKind { LocalHuman, Bot, RemoteHuman }   // RemoteHuman: reserved for online play

    public sealed class Slot
    {
        public int team, index; public SeatKind kind; public string character;
        public Actor actor; public ArenaBot bot;
        public int kills, deaths; public float respawnAt = -1, shieldUntil;
        public int objective = -1;   // Territory: the flag a bot is working on
        public ArenaClass cls;
        public string Name => CharacterCatalog.Instance?.Get(character)?.displayName ?? character;
    }

    public static class ArenaSetup
    {
        public static readonly ArenaSite[] Sites =
        {
            new ArenaSite("brickell", "Brickell", "All of Brickell · glass towers, the bayfront, the Scallywag Tower overhead", 1),
            new ArenaSite("downtown", "Downtown", "All of Downtown · Flagler Street, Bayfront Park and the Downtown skyline", 2),
        };

        // Factions that can field a team, in menu order.
        public static string[] TeamFactions => Factions.PlayableSides;

        public static bool Pending;                    // a match is set up and the scene is (re)loading into it
        public static ArenaSite Site = Sites[0];
        public static ArenaFormat Format = ArenaFormat.TwoVsTwo;
        public static BotSkill Skill = BotSkill.Normal;
        public static bool Unrestricted;               // God Tier (Bully, Papo, Bob) may be picked and fielded
        public static TeamPick Home = new TeamPick { character = GameBootstrap.PlayerCharacter }, Away = new TeamPick();
        public static readonly ArenaClass[] Classes =
        {
            new ArenaClass { id = "assault", name = "Assault", blurb = "M4 carbine, pistol, knife, 2 frags. Good at every range.", primary = 3, secondary = 1, melee = 9, grenades = 2 },
            new ArenaClass { id = "enforcer", name = "Enforcer", blurb = "AK-47, pistol, machete, 2 frags. Hits hard, kicks hard.", primary = 4, secondary = 1, melee = 10, grenades = 2 },
            new ArenaClass { id = "breacher", name = "Breacher", blurb = "AA-12 shotgun, Uzi, machete, 3 frags. Clears rooms and corners.", primary = 6, secondary = 2, melee = 10, grenades = 3 },
            new ArenaClass { id = "gunner", name = "Gunner", blurb = "M249 SAW, pistol, knife, 1 frag. A hundred rounds to hold a flag.", primary = 5, secondary = 1, melee = 9, grenades = 1, health = 1.15f },
            new ArenaClass { id = "marksman", name = "Marksman", blurb = "Barrett M82, pistol, knife, 1 frag. Owns the long streets.", primary = 7, secondary = 1, melee = 9, grenades = 1 },
            new ArenaClass { id = "demolition", name = "Demolition", blurb = "RPG with 5 rockets, Uzi, knife, 3 frags. Blasts groups off a flag.", primary = 8, secondary = 2, melee = 9, grenades = 3, rockets = 5 },
            new ArenaClass { id = "blade", name = "Blade", blurb = "Machete, knife, pistol, 2 frags. Blades cut 50% deeper; 25% tougher.", primary = 10, secondary = 1, melee = 9, grenades = 2, health = 1.25f, bladeDamage = 1.5f },
        };
        public static ArenaClass PlayerClass = Classes[0];
        public static ArenaClass RandomClass(System.Random r) => Classes[r.Next(Classes.Length)];

        public static ArenaMode Mode = ArenaMode.Territory;
        public static int FlagCount => Format == ArenaFormat.OneVsOne ? 3 : Format == ArenaFormat.TwoVsTwo ? 4 : 5;
        public const float HoldTarget = 10 * 60f;      // Territory: first team to ten minutes of control wins
        public const float TerritoryCap = 30 * 60f;    // ...or whoever has more when the half hour runs out
        public static string ModeName => Mode == ArenaMode.Territory ? "Territory" : "Team deathmatch";
        public static int ScoreLimit => Format == ArenaFormat.OneVsOne ? 10 : Format == ArenaFormat.TwoVsTwo ? 15 : 25;
        public const float TimeLimit = 12 * 60f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Pending = false; }   // a fresh Play never jumps straight into an old match

        public static string FactionName(string f) => Factions.Name(f);

        // Only the playable sides fight (Scallywags, OT Boys, Ocho Kings, Dogs, Dragons, Outlanders, Aliens, Rogues), as the
        // human or as bots; everyone else is a pedestrian. God Tier (Bully, Papo, Bob) only under the unrestricted ruleset.
        static bool Fields(CharacterEntry c) => c != null && c.prefab && c.avatar && c.avatar.isHuman && Factions.Playable(c.faction);
        public static bool GodTier(string id) => Story.Canon.GodTier(id) || id == "bully" || id == "papo";   // the Unrestricted-only picks (Bobby is unkillable but an ordinary pick)
        public static bool Pickable(CharacterEntry c) => Fields(c) && (Unrestricted || !GodTier(c.id));

        public static List<CharacterEntry> Roster(string faction, bool forHuman)
        {
            var cat = CharacterCatalog.Instance; var list = new List<CharacterEntry>(); if (!cat) return list;
            foreach (var c in cat.characters)
            {
                if (c.faction != faction || !Fields(c)) continue;
                if (forHuman ? !Pickable(c) : (!Unrestricted && GodTier(c.id))) continue;
                list.Add(c);
            }
            return list;
        }

        public static List<CharacterEntry> AllPickable()
        {
            var cat = CharacterCatalog.Instance; return cat ? cat.characters.Where(Pickable).OrderBy(c => c.displayName).ToList() : new List<CharacterEntry>();
        }

        static List<CharacterEntry> AnyFighters()
        {
            var cat = CharacterCatalog.Instance; if (!cat) return new List<CharacterEntry>();
            return cat.characters.Where(Pickable).ToList();
        }

        // The seats for a side: the human first (home side only), then bots drawn from the faction (repeating members when
        // the faction is smaller than the team) or, for a mixed side, from everyone.
        public static List<string> Lineup(TeamPick pick, int size, bool home, System.Random rnd, ICollection<string> avoid = null, string avoidFaction = null)
        {
            var ids = new List<string>();
            if (!string.IsNullOrEmpty(pick.character)) ids.Add(pick.character);
            // free agents never include the other side's gang or anyone already fielded there
            var pool = pick.Mixed ? AnyFighters().Where(c => c.faction != avoidFaction && (avoid == null || !avoid.Contains(c.id))).ToList() : Roster(pick.faction, false);
            if (pool.Count == 0) pool = AnyFighters();
            var order = pool.OrderBy(_ => rnd.Next()).Select(c => c.id).ToList();
            order.Remove(pick.character);
            int k = 0;
            while (ids.Count < size && order.Count > 0) { ids.Add(order[k % order.Count]); k++; }
            while (ids.Count < size) ids.Add(ids.Count > 0 ? ids[0] : "dex");
            if (ids.Count > size) ids.RemoveRange(size, ids.Count - size);
            return ids;
        }

        public static string SideName(TeamPick pick) => pick.Mixed ? "Free agents" : FactionName(pick.faction);
        public static Color SideColour(TeamPick pick, int team) => pick.Mixed ? (team == 0 ? new Color(.3f, .85f, 1f) : new Color(1f, .45f, .35f)) : Factions.Colour(pick.faction);
    }
}
