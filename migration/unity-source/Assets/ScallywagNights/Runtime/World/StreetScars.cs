// Permanent street-level art dressing on verified exterior faces in the two older districts.
using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.World
{
    internal sealed class StreetScars
    {
        readonly Dictionary<string, List<BuildingInfo>> byCell = new();
        readonly HashSet<string> businesses = new();

        internal StreetScars(WorldData world)
        {
            foreach (var business in world.stores) businesses.Add(business.buildingId);
            foreach (var b in world.buildings)
            {
                if (b.zone is not (3 or 5) || b.h < 5f || b.h > 24f || businesses.Contains(b.id)) continue;
                string key = $"{Mathf.FloorToInt(b.x / world.cellSize)}_{Mathf.FloorToInt(-b.z / world.cellSize)}";
                if (!byCell.TryGetValue(key, out var group)) byCell[key] = group = new List<BuildingInfo>();
                group.Add(b);
            }
        }

        internal void Build(string key, Transform parent, List<Mesh> owned)
        {
            if (!byCell.TryGetValue(key, out var list)) return;
            var art = WorldAssets.Instance;
            if (!art) return;
            var batch = new Megacity.Batches(parent, "Permanent facade scars", owned);
            int budget = 11;
            foreach (var b in list)
            {
                if (budget <= 0) break;
                int seed = 17;
                foreach (char ch in b.id) seed = unchecked(seed * 31 + ch);
                var random = new System.Random(seed);
                if (random.NextDouble() < 0.27) continue;
                Vector3 center = new(b.x, 2f, b.z);
                int degree = random.Next(360);
                for (int i = 0; i < 6; i++)
                {
                    var outward = Quaternion.Euler(0, degree + 60 * i, 0) * Vector3.forward;
                    var origin = center + outward * 29f;
                    if (!Physics.Raycast(origin, -outward, out var hit, 32f,
                        ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore) ||
                        !hit.collider.transform.IsChildOf(parent) ||
                        !hit.collider.name.StartsWith("Ground floors ", System.StringComparison.Ordinal) ||
                        Mathf.Abs(hit.normal.y) > 0.1f || (hit.point - center).sqrMagnitude > 18f * 18f)
                        continue;
                    var axis = Vector3.Cross(Vector3.up, hit.normal).normalized;
                    var rot = Quaternion.LookRotation(hit.normal);
                    var at = hit.point + hit.normal * 0.018f;
                    for (int j = 0; j < 9; j++)
                    {
                        float x = (float)(random.NextDouble() - 0.5) * 2.2f;
                        float y = (float)(random.NextDouble() - 0.5) * 1.2f;
                        var sample = at + axis * x + Vector3.up * y;
                        if (!Physics.Raycast(sample + hit.normal * 0.15f, -hit.normal, out var surface, 0.21f) ||
                            surface.collider != hit.collider || Vector3.Dot(surface.normal, hit.normal) < 0.97f) continue;
                        float diameter = 0.065f + (float)random.NextDouble() * 0.055f;
                        batch.Box(surface.point + hit.normal * 0.014f, rot * Quaternion.Euler(0, 0, random.Next(180)),
                            new Vector3(diameter, diameter * 0.72f, 0.025f), art.metalDark);
                    }
                    if (random.NextDouble() < 0.54 && CompletePanel(at, hit, axis))
                    {
                        // Charred, boarded upper glass band. The panel has no physical body.
                        batch.Box(at + Vector3.up * 0.63f, rot, new Vector3(1.55f, 0.72f, 0.028f), art.metalDark);
                        for (int board = -1; board <= 1; board++)
                            batch.Box(at + Vector3.up * (0.63f + board * 0.24f) + hit.normal * 0.04f,
                                rot * Quaternion.Euler(0, 0, board * 3), new Vector3(1.66f, 0.13f, 0.055f),
                                b.zone == 3 ? art.signalOff : art.concrete);
                    }
                    budget--;
                    if (budget <= 0) break;
                }
            }
            batch.Build();
        }

        static bool CompletePanel(Vector3 at, RaycastHit wall, Vector3 side)
        {
            for (int x = -1; x <= 1; x += 2) for (int y = 0; y <= 1; y++)
            {
                var o = at + side * (0.87f * x) + Vector3.up * (0.2f + y * 0.87f) + wall.normal * 0.20f;
                if (!Physics.Raycast(o, -wall.normal, out var sample, 0.26f) ||
                    sample.collider != wall.collider || Vector3.Dot(sample.normal, wall.normal) < 0.97f) return false;
            }
            return true;
        }
    }
}
