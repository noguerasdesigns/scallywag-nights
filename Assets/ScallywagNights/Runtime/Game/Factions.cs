// The established faction rules of New Miami 2099.
//  Scallywags hold Brickell, Ocho Kings Little Havana, The Dogs Downtown, OT Boys Overtown, Dragons Edgewater,
//  the mechanised police the Port of Miami; Outlanders roam the outskirts with no turf.
//  Scallywags and Ocho Kings are allies and cross each other's territory freely. Every other gang attacks
//  gang intruders on its turf. Bully and Papo are God Tier and cannot be killed.
using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.Game
{
    public static class Factions
    {
        public const string Scallywags = "scallywags", OchoKings = "ocho-kings", Dogs = "the-dogs", OTBoys = "ot-boys", Dragons = "the-dragons", Police = "police", Outlanders = "outlanders", Civilian = "civilian";
        static readonly string[] ZoneOwner = { null, Scallywags, Dogs, OTBoys, Dragons, OchoKings, Police };
        static readonly HashSet<string> Unkillable = new HashSet<string> { "bully", "papo" };
        static readonly Dictionary<string, Color> Colours = new Dictionary<string, Color> {
            [Scallywags] = new Color(0.78f, 0.75f, 0.2f), [OchoKings] = new Color(1f, 0.55f, 0.1f), [Dogs] = new Color(0.6f, 0.25f, 1f), [OTBoys] = new Color(0.2f, 0.85f, 0.3f),
            [Dragons] = new Color(1f, 0.18f, 0.18f), [Police] = new Color(0.2f, 0.45f, 1f), [Outlanders] = new Color(0.8f, 0.8f, 0.8f), [Civilian] = new Color(0.7f, 0.7f, 0.7f) };

        public static string Owner(int zone) => zone >= 0 && zone < ZoneOwner.Length ? ZoneOwner[zone] : null;
        public static bool IsGang(string f) => f == Scallywags || f == OchoKings || f == Dogs || f == OTBoys || f == Dragons || f == Outlanders;
        public static bool Allied(string a, string b) => a == b || a == Scallywags && b == OchoKings || a == OchoKings && b == Scallywags;
        public static bool Invincible(string characterId) => Unkillable.Contains(characterId);
        public static Color Colour(string f) => f != null && Colours.TryGetValue(f, out var c) ? c : Color.white;
        public static string Name(string f) => f switch { Scallywags => "Scallywags", OchoKings => "Ocho Kings", Dogs => "The Dogs", OTBoys => "OT Boys", Dragons => "Dragons", Police => "Police", Outlanders => "Outlanders", _ => "Civilian" };

        // Does a member of `turfGang`, standing on its own turf (`zone`), attack `intruder` on sight?
        public static bool AttacksIntruder(string turfGang, int zone, string intruder)
        {
            if (turfGang == Police || !IsGang(turfGang) || turfGang == Outlanders) return false;
            if (Owner(zone) != turfGang) return false;                // only on home turf
            if (!IsGang(intruder)) return false;                      // civilians pass
            return !Allied(turfGang, intruder);
        }
    }
}
