using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.World
{
    // A street lookup stays local even when the full map contains county-scale data.
    internal sealed class ChartRoadIndex
    {
        const float TileSize = 250;
        readonly Dictionary<Vector2Int, List<RoadData>> cells = new();

        internal ChartRoadIndex(RoadData[] roads)
        {
            var occupied = new HashSet<Vector2Int>();
            foreach (var road in roads)
            {
                var points = road.pts;
                if (points == null) continue;
                occupied.Clear();
                for (int i = 2; i + 1 < points.Length; i += 2)
                {
                    var a = WorldData.CellOf(points[i - 2], points[i - 1], TileSize);
                    var b = WorldData.CellOf(points[i], points[i + 1], TileSize);
                    for (int x = Mathf.Min(a.x, b.x); x <= Mathf.Max(a.x, b.x); x++)
                        for (int z = Mathf.Min(a.y, b.y); z <= Mathf.Max(a.y, b.y); z++)
                            occupied.Add(new Vector2Int(x, z));
                }
                foreach (var key in occupied)
                {
                    if (!cells.TryGetValue(key, out var entries)) cells[key] = entries = new List<RoadData>();
                    entries.Add(road);
                }
            }
        }

        internal void Collect(Vector3 point, float radius, HashSet<RoadData> result)
        {
            result.Clear();
            var a = WorldData.CellOf(point.x - radius, point.z + radius, TileSize);
            var b = WorldData.CellOf(point.x + radius, point.z - radius, TileSize);
            for (int x = a.x; x <= b.x; x++)
                for (int z = a.y; z <= b.y; z++)
                    if (cells.TryGetValue(new Vector2Int(x, z), out var entries))
                        foreach (var road in entries) result.Add(road);
        }
    }
}
