// Named places in the real city that story data refers to. Every anchor resolves to a position and a frame
// (offsets in story data are metres in that frame: x right, y up, z forward).
//   spawn · player · zone:<1-6> · store:<business name> (forward = out of the shop toward the street)
//   inside:<business name> (middle of the shop floor)
//   skydeck · skydeck:bar · skydeck:helipad · skydeck:dance · tower · yacht · port · xz:<x>,<z> · outskirts
// Add "~" in front of any anchor to snap it to the nearest footway (somewhere people can stand).
using UnityEngine;
using ScallywagNights.World;

namespace ScallywagNights.Story
{
    public static class Anchors
    {
        public static bool Resolve(string anchor, out Vector3 pos, out Quaternion frame)
        {
            pos = Vector3.zero; frame = Quaternion.identity; if (string.IsNullOrEmpty(anchor)) return false;
            var w = WorldData.Load(); bool snap = anchor.StartsWith("~"); if (snap) anchor = anchor.Substring(1);
            var lm = Landmarks.Instance; var gb = GameBootstrap.Instance;
            if (anchor == "spawn") pos = w.SpawnPoint;
            else if (anchor == "player" && gb && gb.Player) { pos = gb.Player.transform.position; frame = Quaternion.Euler(0, gb.Player.Yaw, 0); }
            else if (anchor.StartsWith("zone:")) pos = w.ZoneCentre(int.Parse(anchor.Substring(5)));
            else if (anchor.StartsWith("inside:"))   // the middle of a business's shop floor, facing the door
            {
                var name = anchor.Substring(7).ToLowerInvariant(); StoreData s = null;
                foreach (var x in w.stores) if (x.name.ToLowerInvariant() == name) { s = x; break; }
                if (s == null) foreach (var x in w.stores) if (x.name.ToLowerInvariant().Contains(name)) { s = x; break; }
                if (s == null) return false;
                var inw = new Vector3(s.inward[0], 0, s.inward[1]).normalized;
                pos = new Vector3(s.origin[0], 0.1f, s.origin[1]) + inw * Mathf.Min(s.depth * 0.55f, 6f); frame = Quaternion.LookRotation(-inw);   // origin = middle of the shopfront
                return true;
            }
            else if (anchor.StartsWith("store:"))
            {
                var name = anchor.Substring(6).ToLowerInvariant(); StoreData s = null;
                foreach (var x in w.stores) if (x.name.ToLowerInvariant() == name) { s = x; break; }
                if (s == null) foreach (var x in w.stores) if (x.name.ToLowerInvariant().Contains(name)) { s = x; break; }
                if (s == null) return false;
                pos = new Vector3(s.origin[0], 0.1f, s.origin[1]); frame = Quaternion.LookRotation(-new Vector3(s.inward[0], 0, s.inward[1]));
            }
            else if (anchor.StartsWith("skydeck") && lm != null && w.skydeck != null)
            {
                var d = w.skydeck; frame = lm.Tower ? lm.Tower.rotation : Quaternion.identity;
                pos = anchor switch
                {
                    "skydeck:bar" => lm.TowerLocal(d.bar[0] + 3f, d.deck + 0.2f, d.bar[1]),
                    "skydeck:helipad" => lm.TowerLocal(d.helipad[0], d.helipad[1] + 0.2f, d.helipad[2]),
                    "skydeck:dance" => lm.TowerLocal((d.dance[0] + d.dance[1]) / 2, d.deck + 0.2f, (d.dance[2] + d.dance[3]) / 2),
                    _ => lm.SkydeckCentre + Vector3.up * 0.2f
                };
            }
            else if (anchor.StartsWith("cemetery:"))   // an outbreak site (OutbreakSettings.cemeteries): cemetery:forgotten · cemetery:overtown · cemetery:crypt
            {
                var c = ScallywagNights.Outbreak.OutbreakManager.Instance ? ScallywagNights.Outbreak.OutbreakManager.Instance.Cemetery(anchor.Substring(9)) : null;
                if (c == null) return false; pos = c.Centre; frame = c.transform.rotation;
            }
            else if (anchor == "tower" && lm != null) pos = lm.TowerLocal(156, 0, 0);
            else if (anchor == "yacht" && World.ProphYacht.Instance != null) { var y = World.ProphYacht.Instance; pos = y.AftDeck; frame = y.transform.rotation; }
            else if (anchor == "yacht" && lm != null) { pos = lm.TowerLocal(199, 3.2f, 18.5f); frame = lm.Tower ? lm.Tower.rotation : Quaternion.identity; }
            else if (anchor == "port") pos = PortHQ.Instance && PortHQ.Instance.HQ != Vector3.zero ? PortHQ.Instance.HQ + new Vector3(40, 0, 0) : w.ZoneCentre(6);
            else if (anchor == "portgate")   // just outside police territory, on the city side of the Port fence
            {
                var hq = PortHQ.Instance && PortHQ.Instance.HQ != Vector3.zero ? PortHQ.Instance.HQ : w.ZoneCentre(6);
                var toward = (lm != null ? lm.TowerLocal(156, 0, 0) : w.SpawnPoint) - hq; toward.y = 0; toward.Normalize(); pos = hq;
                for (int i = 0; i < 600; i++) { int z = w.Zone(pos.x, pos.z); if (z >= 1 && z <= 5) break; pos += toward * 5; }   // across the water to the first city district
                pos += toward * 25; frame = Quaternion.LookRotation(-toward);
            }
            else if (anchor == "truck" && BoxTruck.Instance) { pos = BoxTruck.Instance.Tailgate; frame = BoxTruck.Instance.transform.rotation; return true; }
            else if (anchor == "outskirts") pos = new Vector3(w.bounds[0] + 320, 0, w.SpawnPoint.z + 120);
            else if (anchor.StartsWith("xz:")) { var p = anchor.Substring(3).Split(','); pos = new Vector3(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), 0, float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture)); }
            else return false;
            if (snap) pos = Footway(pos);
            return true;
        }

        public static Vector3 At(string anchor, float[] offset)
        {
            if (!Resolve(anchor, out var p, out var f)) return Vector3.zero;
            return offset != null && offset.Length >= 3 ? p + f * new Vector3(offset[0], offset[1], offset[2]) : p;
        }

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
