// Inspector-editable outbreak configuration: difficulty presets, timing, caps, cemetery sites and the variant list.
// Lives at Assets/ScallywagNights/Resources/OutbreakSettings.asset (Scallywag ▸ Outbreak ▸ Create Default Assets).
using System;
using UnityEngine;

namespace ScallywagNights.Outbreak
{
    public enum OutbreakDifficulty { Low, Normal, High, Apocalypse }

    [Serializable] public class OutbreakPreset
    {
        public OutbreakDifficulty difficulty;
        public int zombiesPerRitual = 8;
        [Tooltip("Game minutes between scheduled outbreak events.")] public float intervalGameMinutes = 15;
        public int maxActive = 60;
        [Range(0, 1), Tooltip("Chance that an eligible scheduled event is a major one (Dead Zone, Cemetery Siege, Black Resurrection). Rolled once per event.")] public float majorChance = 0.25f;
    }

    [Serializable] public class CemeterySite
    {
        public string id, displayName; public Vector2 position; public float radius = 18; public bool primary;
        [TextArea] public string note;
    }

    [CreateAssetMenu(menuName = "Scallywag Nights/Outbreak Settings", fileName = "OutbreakSettings")]
    public class OutbreakSettings : ScriptableObject
    {
        public bool enabledInFreeRoam = true;
        public OutbreakDifficulty difficulty = OutbreakDifficulty.Normal;
        public OutbreakPreset[] presets = DefaultPresets();
        [Tooltip("Real seconds per game minute (the game has no clock of its own; 8 s makes a Normal interval two real minutes).")] public float secondsPerGameMinute = 8f;
        [Tooltip("First event after this many game minutes of free roam.")] public float firstEventGameMinutes = 10;
        public float ritualSeconds = 20f;
        [Tooltip("Zombies further than this from the player are kept as numbers, not simulated.")] public float simulationRadius = 170f;
        [Tooltip("Hard cap on zombies that exist as GameObjects at once (the rest stay virtual).")] public int maxSimulated = 36;
        public CemeterySite[] cemeteries = DefaultSites();
        public ZombieDefinition[] variants;

        public OutbreakPreset Preset { get { foreach (var p in presets) if (p.difficulty == difficulty) return p; return presets.Length > 1 ? presets[1] : new OutbreakPreset(); } }

        public static OutbreakPreset[] DefaultPresets() => new[]
        {
            new OutbreakPreset { difficulty = OutbreakDifficulty.Low, zombiesPerRitual = 5, intervalGameMinutes = 30, maxActive = 30, majorChance = 0.10f },
            new OutbreakPreset { difficulty = OutbreakDifficulty.Normal, zombiesPerRitual = 8, intervalGameMinutes = 15, maxActive = 60, majorChance = 0.25f },
            new OutbreakPreset { difficulty = OutbreakDifficulty.High, zombiesPerRitual = 15, intervalGameMinutes = 8, maxActive = 100, majorChance = 0.45f },
            new OutbreakPreset { difficulty = OutbreakDifficulty.Apocalypse, zombiesPerRitual = 25, intervalGameMinutes = 4, maxActive = 150, majorChance = 0.75f },
        };

        // Open ground next to walkable footway, chosen from the map data (no building within ~38 m, a footpath within 60 m).
        public static CemeterySite[] DefaultSites() => new[]
        {
            new CemeterySite { id = "forgotten", displayName = "Forgotten Graves", position = new Vector2(1225, 125), radius = 20, primary = true, note = "Outskirts west of Little Havana: the Outlanders' main resurrection site." },
            new CemeterySite { id = "overtown", displayName = "Overtown Memorial Grounds", position = new Vector2(1380, 1630), radius = 16, note = "Open ground inside OT Boys territory. The real Miami City Cemetery (NE 2nd Ave & NE 18th St) lies north of the mapped area." },
            new CemeterySite { id = "crypt", displayName = "Drowned Crypt", position = new Vector2(2400, 1230), radius = 14, note = "Downtown lot with the crypt's surface mausoleum. The underground vault interior is NOT built: zombies emerge from the entrance." },
        };

        public static OutbreakSettings Load()
        {
            var s = Resources.Load<OutbreakSettings>("OutbreakSettings");
            if (s != null) s = Instantiate(s);   // play on a copy: dev toggles at runtime never rewrite the Inspector asset
            if (s == null) { s = CreateInstance<OutbreakSettings>(); s.name = "OutbreakSettings (defaults)"; }
            if (s.variants == null || s.variants.Length == 0)
            {
                var found = Resources.LoadAll<ZombieDefinition>("Zombies");
                s.variants = found != null && found.Length > 0 ? found : ZombieDefinition.Defaults();
            }
            return s;
        }
    }
}
