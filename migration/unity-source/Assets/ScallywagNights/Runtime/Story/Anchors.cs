// Street geometry helpers: the nearest footway (somewhere people can stand) and the ground under a point.
using UnityEngine;
using ScallywagNights.World;

namespace ScallywagNights.Story
{
    public static class Anchors
    {


        // Up to `count` footway points within `radius` of `near`, at least `gap` metres apart, nearest first.
        public static System.Collections.Generic.List<Vector3> FootwaySpots(Vector3 near, float radius, int count, float gap)
        {
            var w = WorldData.Load(); var cand = new System.Collections.Generic.List<(float d, Vector3 p)>();
            foreach (var path in w.paths) for (int i = 0; i < path.pts.Length; i += 2) { float dx = path.pts[i] - near.x, dz = path.pts[i + 1] - near.z, d = dx * dx + dz * dz; if (d < radius * radius) cand.Add((d, new Vector3(path.pts[i], 0.2f, path.pts[i + 1]))); }
            cand.Sort((a, b) => a.d.CompareTo(b.d)); var outp = new System.Collections.Generic.List<Vector3>();
            foreach (var c in cand) { bool ok = true; foreach (var o in outp) if ((o - c.p).sqrMagnitude < gap * gap) { ok = false; break; } if (ok) { outp.Add(c.p); if (outp.Count >= count) break; } }
            return outp;
        }

        // Nearest point on a mapped footway (keeps people out of buildings and off the road).
        public static Vector3 Footway(Vector3 near)
        {
            var w = WorldData.Load(); float best = 1e12f; var at = near;
            foreach (var path in w.paths) for (int i = 0; i < path.pts.Length; i += 2) { float dx = path.pts[i] - near.x, dz = path.pts[i + 1] - near.z, d = dx * dx + dz * dz; if (d < best) { best = d; at = new Vector3(path.pts[i], 0.2f, path.pts[i + 1]); } }
            return at;
        }

        // Ground height under a point once its cell has colliders (else the given y).
        public static Vector3 Ground(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hit, 8f, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore))
            {
                // an awning, planter or ledge above street level: look again from just above the street, so people stand on the pavement
                if (hit.point.y - p.y > 1.0f && Physics.Raycast(p + Vector3.up * 0.9f, Vector3.down, out var low, 4f, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore)) return low.point;
                return hit.point;
            }
            return p;
        }
    }
}
