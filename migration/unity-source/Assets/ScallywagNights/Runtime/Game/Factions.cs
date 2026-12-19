// The established faction rules of New Miami 2099.
//  Scallywags hold Brickell, Ocho Kings Little Havana, The Dogs Downtown, OT Boys Overtown, Dragons Edgewater,
//  the mechanised police the Port of Miami; Outlanders roam the outskirts with no turf.
//  Scallywags and Ocho Kings are allies and cross each other's territory freely. OT Boys/Ocho Kings and
//  Dragons/Dogs are rivals and fight on sight anywhere. Every other gang attacks gang intruders on its turf. Bully and Papo are God Tier and cannot be killed.
using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.Game
{
    public static class Factions
    {
        public const string Scallywags = "scallywags", OchoKings = "ocho-kings", Dogs = "the-dogs", OTBoys = "ot-boys", Dragons = "the-dragons", Police = "police", Outlanders = "outlanders", Civilian = "civilian", Rogue = "rogue", Federal = "federal", Undead = "undead", Aliens = "aliens";   // undead: the Outlanders' resurrected, hostile to everyone
        static readonly string[] ZoneOwner = { null, Scallywags, Dogs, OTBoys, Dragons, OchoKings, Police };
        static readonly HashSet<string> Unkillable = new HashSet<string> { "bully", "papo", "bob", "bobbybeyond" };   // Bob and Bobby can never be killed
        static readonly Dictionary<string, Color> Colours = new Dictionary<string, Color> {
            [Scallywags] = new Color(0.78f, 0.75f, 0.2f), [OchoKings] = new Color(1f, 0.55f, 0.1f), [Dogs] = new Color(0.6f, 0.25f, 1f), [OTBoys] = new Color(0.2f, 0.85f, 0.3f),
            [Dragons] = new Color(1f, 0.18f, 0.18f), [Police] = new Color(0.2f, 0.45f, 1f), [Outlanders] = new Color(0.8f, 0.8f, 0.8f), [Civilian] = new Color(0.7f, 0.7f, 0.7f),
            [Rogue] = new Color(0.95f, 0.3f, 0.75f), [Aliens] = new Color(0.25f, 1f, 0.75f) };

        public static string Owner(int zone) => zone >= 0 && zone < ZoneOwner.Length ? ZoneOwner[zone] : null;
        public static bool IsGang(string f) => f == Scallywags || f == OchoKings || f == Dogs || f == OTBoys || f == Dragons || f == Outlanders;
        // Relationships come from the canon registry (StreamingAssets/Story/canon.json); the built-in pair is a fallback.
        public static bool Allied(string a, string b) => a == b || Story.Canon.Allied(a, b) || a == Scallywags && b == OchoKings || a == OchoKings && b == Scallywags;
        public static bool Rivals(string a, string b) => a != null && b != null && (Story.Canon.Rivals(a, b) || Story.Canon.Rivals(b, a));
        // How hard someone is to kill, as a multiple of their base health. Proph is elite; every Scallywag is far tougher
        // than a street fighter, and a headshot only hurts them (triple damage) instead of killing outright.
        public static float Toughness(string characterId, string faction) => characterId == "proph" ? 5f : faction == Scallywags ? 2.5f : 1f;
        public static bool HeadshotProof(string characterId, string faction) => characterId == "proph" || faction == Scallywags;
        public static bool Invincible(string characterId) => Unkillable.Contains(characterId) || Story.Canon.GodTier(characterId);
        public static Color Colour(string f) => f != null && Colours.TryGetValue(f, out var c) ? c : Color.white;
        public static string Name(string f) => f switch { Scallywags => "Scallywags", OchoKings => "Ocho Kings", Dogs => "The Dogs", OTBoys => "OT Boys", Dragons => "Dragons", Police => "Police", Outlanders => "Outlanders", Rogue => "Rogues", Aliens => "Aliens", Federal => "Federal task force", Undead => "The dead", _ => "Civilian" };

        // Only these sides are playable; everyone else (civilians, police, feds, the dead) is a pedestrian.
        public static readonly string[] PlayableSides = { Scallywags, OTBoys, OchoKings, Dogs, Dragons, Outlanders, Aliens, Rogue };
        public static bool Playable(string f) => System.Array.IndexOf(PlayableSides, f) >= 0;

        // Characters with no rivalries: they work for everyone, so no gang starts on them for walking through its turf.
        public static bool Neutral(string characterId) => characterId == "joshua";   // Robert, the mover
        // Does a member of `turfGang`, standing on its own turf (`zone`), attack `intruder` on sight?
        public static bool AttacksIntruder(string turfGang, int zone, string intruder)
        {
            if (turfGang == Police || !IsGang(turfGang) || turfGang == Outlanders) return false;
            if (!IsGang(intruder) || Allied(turfGang, intruder)) return false;   // civilians, rogues and allies pass
            if (Rivals(turfGang, intruder)) return true;              // sworn rivals fight on sight, anywhere
            return Owner(zone) == turfGang;                           // anyone else only on home turf
        }
    }
}
