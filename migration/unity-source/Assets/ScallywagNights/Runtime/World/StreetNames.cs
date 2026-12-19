// Real Miami street names (from the OpenStreetMap data the city was built from) everywhere the player looks for
// them: green blade signs on poles at named intersections near the player, labels on the minimap and the full map,
// and the current street under the district name in the HUD.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ScallywagNights.Game;

namespace ScallywagNights.World
{
    public static class StreetNames
    {
        // "Southwest 12th Street" -> "SW 12th St", "Northeast 2nd Avenue" -> "NE 2nd Ave"
        static readonly (string, string)[] Words = {
            ("Northwest ", "NW "), ("Northeast ", "NE "), ("Southwest ", "SW "), ("Southeast ", "SE "), ("North ", "N "), ("South ", "S "), ("East ", "E "), ("West ", "W "),
            (" Street", " St"), (" Avenue", " Ave"), (" Boulevard", " Blvd"), (" Road", " Rd"), (" Drive", " Dr"), (" Court", " Ct"), (" Place", " Pl"),
            (" Terrace", " Ter"), (" Causeway", " Cswy"), (" Expressway", " Expy"), (" Highway", " Hwy"), (" Lane", " Ln"), (" Parkway", " Pkwy"), (" Way", " Wy") };
        static readonly Dictionary<string, string> shortCache = new Dictionary<string, string>();
        public static string Short(string name)
        {
            if (string.IsNullOrEmpty(name)) return name; if (shortCache.TryGetValue(name, out var s)) return s;
            // only the leading direction ("Northwest") and the trailing type ("Avenue") are abbreviated, so
            // "Northwest North River Drive" becomes "NW North River Dr", never "NW N River Dr"
            s = name;
            foreach (var (a, b) in Words) if (a.EndsWith(" ") && s.StartsWith(a)) { s = b + s.Substring(a.Length); break; }
            foreach (var (a, b) in Words) if (a.StartsWith(" ") && s.EndsWith(a)) { s = s.Substring(0, s.Length - a.Length) + b; break; }
            shortCache[name] = s; return s;
        }

        // Per named road: the midpoint and direction of its longest segment, for map labels.
        public struct Label { public string name; public Vector2 at; public float angle, length; public bool main; }
        static List<Label> labels;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLabels(){labels=null;shortCache.Clear();}
        public static List<Label> Labels
        {
            get
            {
                if (labels != null) return labels; labels = new List<Label>(); var w = WorldData.Load(); if (w?.roads == null) return labels;
                foreach (var r in w.ChartRoads)
                {
                    if (string.IsNullOrEmpty(r.name) || r.pts == null || r.pts.Length < 4) continue;
                    float best = 0; Vector2 a = default, b = default, total = Vector2.zero; float len = 0;
                    for (int i = 2; i < r.pts.Length; i += 2) { var p0 = new Vector2(r.pts[i - 2], r.pts[i - 1]); var p1 = new Vector2(r.pts[i], r.pts[i + 1]); float l = (p1 - p0).magnitude; len += l; if (l > best) { best = l; a = p0; b = p1; } }
                    if (best < 12) continue;
                    var d = b - a; float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    bool main = r.highway == "primary" || r.highway == "secondary" || r.highway == "trunk" || r.highway == "tertiary" || r.highway == "motorway";
                    labels.Add(new Label { name = Short(r.name), at = (a + b) / 2, angle = ang, length = len, main = main });
                }
                labels.Sort((x, y) => y.length.CompareTo(x.length));
                return labels;
            }
        }

        static readonly HashSet<RoadData> nearestCandidates = new();

        // Nearest named road within `range` metres (for "you are on ..." in the HUD).
        public static string Nearest(Vector3 p, float range = 18)
        {
            var w = WorldData.Load(); if (w?.roads == null) return null; string best = null; float bd = range * range;
            w.RoadIndex.Collect(p, range, nearestCandidates);
            foreach (var r in nearestCandidates)
            {
                if (string.IsNullOrEmpty(r.name) || r.pts == null) continue;
                for (int i = 2; i < r.pts.Length; i += 2)
                {
                    float ax = r.pts[i - 2], az = r.pts[i - 1], bx = r.pts[i], bz = r.pts[i + 1]; float dx = bx - ax, dz = bz - az, L = dx * dx + dz * dz; if (L < 0.01f) continue;
                    float t = Mathf.Clamp01(((p.x - ax) * dx + (p.z - az) * dz) / L); float ex = ax + dx * t - p.x, ez = az + dz * t - p.z, d2 = ex * ex + ez * ez;
                    if (d2 < bd) { bd = d2; best = r.name; }
                }
            }
            return best;
        }

        // The nearest named intersection to a point, as "SW 8th St & SW 17th Ave" (for directions in missions).
        public static string CrossStreets(Vector3 p, float range = 260)
        {
            var w = WorldData.Load(); if (w?.junctions == null) return null; Junction best = null; float bd = range * range;
            foreach (var j in w.junctions) { if (j.names == null || j.names.Length < 2) continue; float dx = j.x - p.x, dz = j.z - p.z, d = dx * dx + dz * dz; if (d < bd) { bd = d; best = j; } }
            return best == null ? null : Short(best.names[0]) + " & " + Short(best.names[1]);
        }

        // Draws road-name labels into a GUI rect. toScreen maps a world (x, z) to a GUI point; up to `max` labels,
        // never two with the same name, never overlapping.
        public static void DrawLabels(Rect area, System.Func<Vector2, Vector2> toScreen, int max, bool mainOnly, GUIStyle style)
        {
            var used = new HashSet<string>(); var boxes = new List<Rect>(); int n = 0;
            foreach (var l in Labels)
            {
                if (n >= max) break; if (mainOnly && !l.main) continue; if (used.Contains(l.name)) continue;
                var sp = toScreen(l.at); if (!area.Contains(sp)) continue;
                var size = style.CalcSize(new GUIContent(l.name)); var box = new Rect(sp.x - size.x / 2, sp.y - size.y / 2, size.x, size.y);
                bool clash = false; foreach (var o in boxes) if (o.Overlaps(box)) { clash = true; break; } if (clash) continue;
                float ang = -l.angle; if (ang > 90) ang -= 180; if (ang < -90) ang += 180;   // screen y is down; keep text upright
                var m = GUI.matrix; GUIUtility.RotateAroundPivot(ang, sp);
                var c = GUI.color; GUI.color = new Color(0, 0, 0, 0.85f); GUI.Label(new Rect(box.x + 1, box.y + 1, box.width, box.height), l.name, style);
                GUI.color = c; GUI.Label(box, l.name, style); GUI.matrix = m;
                used.Add(l.name); boxes.Add(box); n++;
            }
        }
    }

    // Green street-name blade signs at the named intersections around the player (kept to the nearest few dozen).
    public class StreetSigns : MonoBehaviour
    {
        readonly Dictionary<int, GameObject> live = new Dictionary<int, GameObject>(); float next; Material pole;
        static readonly Color Green = new Color(0.04f, 0.36f, 0.2f), Text = new Color(0.95f, 0.97f, 0.95f);

        void Update()
        {
            if (Time.time < next) return; next = Time.time + 1f;
            var gb = GameBootstrap.Instance; var w = WorldData.Load(); if (gb == null || gb.Player == null || w?.junctions == null) return;
            var p = gb.Player.transform.position; const float R = 140;
            var want = new HashSet<int>();
            for (int i = 0; i < w.junctions.Length; i++) { var j = w.junctions[i]; float dx = j.x - p.x, dz = j.z - p.z; if (dx * dx + dz * dz < R * R && j.names != null && j.names.Length >= 1) want.Add(i); }
            foreach (var k in new List<int>(live.Keys)) if (!want.Contains(k)) { Destroy(live[k]); live.Remove(k); }
            int budget = 6;
            foreach (var i in want) { if (live.ContainsKey(i)) continue; if (budget-- <= 0) break; if (CityStreamer.Instance && !CityStreamer.Instance.HasGroundNear(new Vector3(w.junctions[i].x, 0, w.junctions[i].z))) continue; live[i] = Build(w, w.junctions[i]); }
        }

        GameObject Build(WorldData w, Junction j)
        {
            var root = new GameObject("Street Sign"); root.transform.SetParent(transform, false);
            // Stand the pole on a corner: the nearest spot around the junction that is clear of every road's
            // carriageway (road half-width + a kerb margin), never on a crosswalk or in a lane.
            var c = new Vector3(j.x, 0, j.z); var at = c; bool found = false;
            var near = new List<RoadData>(); foreach (var r in w.ChartRoads) { if (r.pts == null) continue; for (int i = 0; i < r.pts.Length; i += 2) { float dx = r.pts[i] - j.x, dz = r.pts[i + 1] - j.z; if (dx * dx + dz * dz < 80 * 80) { near.Add(r); break; } } }
            for (float rad = 5; rad <= 22 && !found; rad += 1.5f)
                for (int a = 0; a < 16 && !found; a++)
                {
                    float ang = (a * 22.5f + 45) * Mathf.Deg2Rad; var q = c + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * rad;
                    if (ClearOfRoads(near, q, 1.2f)) { at = q; found = true; }
                }
            if (!found) at = c + new Vector3(6, 0, 6);
            if (Physics.Raycast(at + Vector3.up * 20, Vector3.down, out var g, 40, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore)) at.y = g.point.y;
            root.transform.position = at;
            var wa = WorldAssets.Instance; if (pole == null && wa) pole = wa.metalDark;
            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(post.GetComponent<Collider>()); post.transform.SetParent(root.transform, false); post.transform.localPosition = new Vector3(0, 1.75f, 0); post.transform.localScale = new Vector3(0.08f, 1.75f, 0.08f); if (pole) post.GetComponent<Renderer>().sharedMaterial = pole;
            for (int k = 0; k < Mathf.Min(2, j.names.Length); k++)
            {
                // each blade runs along its own street
                string nm = j.names[k]; float yaw = RoadYaw(w, nm, c);
                var tex = PixelFont.Texture(StreetNames.Short(nm).ToUpperInvariant(), Text, Green, 4, 2);
                var blade = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(blade.GetComponent<Collider>()); blade.name = nm;
                blade.transform.SetParent(root.transform, false); blade.transform.localPosition = new Vector3(0, 3.35f + k * 0.32f, 0); blade.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                float h = 0.26f; blade.transform.localScale = new Vector3(h * tex.width / tex.height, h, 1);
                var back = Object.Instantiate(blade, root.transform); back.transform.localRotation = Quaternion.Euler(0, yaw + 180, 0);   // readable from both sides
                foreach (var q in new[] { blade, back })
                {
                    var r = q.GetComponent<Renderer>(); r.shadowCastingMode = ShadowCastingMode.Off;
                    if (wa && wa.portBlue) { var m = new Material(wa.portBlue); m.SetTexture("_UnlitColorMap", tex); m.SetColor("_UnlitColor", Color.white * 1.3f); r.sharedMaterial = m; }
                }
            }
            return root;
        }

        // True when q is outside every road's paved width (plus `margin` metres of kerb).
        static bool ClearOfRoads(List<RoadData> roads, Vector3 q, float margin)
        {
            foreach (var r in roads)
            {
                if (r.bridge || r.tunnel || r.layer != 0) continue; float half = Mathf.Max(r.width, 4f) * 0.5f + margin;
                for (int i = 2; i < r.pts.Length; i += 2)
                {
                    float ax = r.pts[i - 2], az = r.pts[i - 1], dx = r.pts[i] - ax, dz = r.pts[i + 1] - az, L = dx * dx + dz * dz; if (L < 0.01f) continue;
                    float t = Mathf.Clamp01(((q.x - ax) * dx + (q.z - az) * dz) / L); float ex = ax + dx * t - q.x, ez = az + dz * t - q.z;
                    if (ex * ex + ez * ez < half * half) return false;
                }
            }
            return true;
        }

        static float RoadYaw(WorldData w, string name, Vector3 near)
        {
            float bd = 1e9f, yaw = 0;
            foreach (var r in w.ChartRoads)
            {
                if (r.name != name || r.pts == null) continue;
                for (int i = 2; i < r.pts.Length; i += 2)
                {
                    float mx = (r.pts[i - 2] + r.pts[i]) / 2 - near.x, mz = (r.pts[i - 1] + r.pts[i + 1]) / 2 - near.z, d = mx * mx + mz * mz;
                    if (d < bd) { bd = d; float dx = r.pts[i] - r.pts[i - 2], dz = r.pts[i + 1] - r.pts[i - 1]; yaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg + 90; }
                }
            }
            return yaw;
        }
    }
}
