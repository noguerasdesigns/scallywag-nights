using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.World
{
    // The same footway polylines used by city pedestrians. A connection requires a
    // shared source vertex, so adjacent paths and crossing decks cannot invent shortcuts.
    internal sealed class FootwayNavigation
    {
        const float SnapRadius = 35f;
        readonly List<Vector2> points = new();
        readonly List<List<int>> edges = new();
        readonly Dictionary<Vector2, int> index = new();
        readonly Dictionary<Vector2Int, List<int>> cells = new();

        internal FootwayNavigation(PathData[] paths)
        {
            if (paths == null) return;
            foreach (var path in paths)
            {
                if (path.pts == null) continue;
                int previous = -1;
                for (int i = 0; i + 1 < path.pts.Length; i += 2)
                {
                    int next = Vertex(new Vector2(path.pts[i], path.pts[i + 1]));
                    if (previous >= 0 && previous != next)
                    {
                        edges[previous].Add(next);
                        edges[next].Add(previous);
                    }
                    previous = next;
                }
            }
        }

        int Vertex(Vector2 point)
        {
            if (index.TryGetValue(point, out int id)) return id;
            id = points.Count;
            points.Add(point);
            edges.Add(new List<int>());
            index.Add(point, id);
            var cell = Cell(point);
            if (!cells.TryGetValue(cell, out var list)) cells.Add(cell, list = new List<int>());
            list.Add(id);
            return id;
        }

        static Vector2Int Cell(Vector2 point) => new(Mathf.FloorToInt(point.x / SnapRadius),
            Mathf.FloorToInt(point.y / SnapRadius));

        internal int Nearest(Vector3 position)
        {
            if (Mathf.Abs(position.y) > 2f) return -1;
            var point = new Vector2(position.x, position.z);
            var centre = Cell(point);
            float best = SnapRadius * SnapRadius;
            int nearest = -1;
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    if (cells.TryGetValue(centre + new Vector2Int(x, y), out var list))
                        foreach (int id in list)
                        {
                            float distance = (points[id] - point).sqrMagnitude;
                            if (distance >= best) continue;
                            best = distance;
                            nearest = id;
                        }
            return nearest;
        }

        internal bool TryRoute(int start, int goal, List<Vector3> route, out float distance)
        {
            route.Clear();
            distance = 0;
            if (start < 0 || goal < 0) return false;
            var previous = new Dictionary<int, int>();
            var costs = new Dictionary<int, float> { [start] = 0 };
            var queue = new SortedSet<(float priority, int id)> {
                (Vector2.Distance(points[start], points[goal]), start)
            };
            while (queue.Count > 0)
            {
                var current = queue.Min;
                queue.Remove(current);
                if (current.id == goal)
                {
                    distance = costs[goal];
                    for (int id = goal; ; id = previous[id])
                    {
                        route.Add(new Vector3(points[id].x, 0, points[id].y));
                        if (id == start) break;
                    }
                    route.Reverse();
                    return true;
                }
                foreach (int next in edges[current.id])
                {
                    float cost = costs[current.id] + Vector2.Distance(points[current.id], points[next]);
                    float remaining = Vector2.Distance(points[next], points[goal]);
                    if (costs.TryGetValue(next, out float oldCost))
                    {
                        if (oldCost <= cost) continue;
                        queue.Remove((oldCost + remaining, next));
                    }
                    previous[next] = current.id;
                    costs[next] = cost;
                    queue.Add((cost + remaining, next));
                }
            }
            return false;
        }
    }
}
