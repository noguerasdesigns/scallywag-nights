using UnityEngine;

namespace ScallywagNights.Underwater
{
    internal enum SeaArchitecture { Royal, Military, Reef, Ruins, Trade, SouthBeach }

    internal sealed class SeaSettlement
    {
        internal readonly string Name, Region;
        internal readonly Vector2 MapAnchor;
        internal readonly float Depth, Radius;
        internal readonly int Rings, Spokes;
        internal readonly Color Glow;
        internal readonly SeaArchitecture Style;

        SeaSettlement(string name, string region, Vector2 mapAnchor, float depth, float radius,
            int rings, int spokes, Color glow, SeaArchitecture style)
        {
            Name = name; Region = region; MapAnchor = mapAnchor; Depth = depth; Radius = radius;
            Rings = rings; Spokes = spokes; Glow = glow; Style = style;
        }

        internal static readonly SeaSettlement[] Chart =
        {
            new("Rivermouth", "Miami River mouth", new(3300, 490), 120, 125, 2, 7, new(.12f, 1f, .77f), SeaArchitecture.Trade),
            new("Nerevath", "Biscayne Bay", new(4200, 540), 520, 420, 4, 14, new(.26f, .77f, 1f), SeaArchitecture.Royal),
            new("The Trench", "East Atlantic", new(6400, 1400), 1050, 310, 3, 10, new(1f, .46f, .16f), SeaArchitecture.Military),
            new("Coralis", "Southern Biscayne Bay", new(4100, -1100), 330, 280, 3, 11, new(.65f, .39f, 1f), SeaArchitecture.Reef),
            new("The Drowned District", "Submerged Miami ruins", new(3600, 790), 270, 240, 3, 10, new(.46f, .91f, .68f), SeaArchitecture.Ruins),
            new("South Beach", "Drowned Miami Beach · Ocean Drive", new(8450, 1950), 165, 2550, 0, 0, new(.28f, .79f, .85f), SeaArchitecture.SouthBeach)
        };

        // A dedicated streamable environment. MapAnchor labels its geographic approach.
        internal Vector3 Floor => new(16000, -Depth, 500);
        internal bool IsSouthBeach => Style == SeaArchitecture.SouthBeach;
        internal Vector3 Arrival => IsSouthBeach ? SouthBeach.Dock(this) + Vector3.up * 1.35f + Vector3.forward * 2.7f
            : Floor + new Vector3(0, 2, -26);
        internal Vector3 Berth(int index) => Floor + new Vector3((index - 2) * 4.6f, 0.8f, -35f);
        internal Vector3 Plaza => Floor + Vector3.forward * 14;
        internal Vector3 Landmark => Floor + Vector3.forward * 44;
    }
}
