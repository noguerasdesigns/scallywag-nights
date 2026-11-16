// Street dressing drawn with GPU instancing: royal palms along the main streets, signal masts whose lamps
// follow the live traffic-light state, and slow ripples on the bay and river.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ScallywagNights.Traffic;

namespace ScallywagNights.World
{
    public class StreetProps : MonoBehaviour
    {
        readonly Dictionary<long, List<Matrix4x4>> palms = new Dictionary<long, List<Matrix4x4>>();
        readonly List<(Matrix4x4 pole, Vector3 head, Quaternion rot, TrafficSystem.Signal sig, int lane)> masts = new List<(Matrix4x4, Vector3, Quaternion, TrafficSystem.Signal, int)>();
        readonly List<Matrix4x4> buf = new List<Matrix4x4>(), red = new List<Matrix4x4>(), amber = new List<Matrix4x4>(), green = new List<Matrix4x4>(), off = new List<Matrix4x4>(), poles = new List<Matrix4x4>();
        readonly List<(Vector3 position, Matrix4x4 transform)> stopLines = new(), signs = new(), signPosts = new();
        readonly List<Matrix4x4> nearbyLines = new(), nearbySigns = new(), nearbyPosts = new();
        Mesh stopSign;
        Material lineMaterial;
        WorldAssets a; bool mastsBuilt;
        static readonly HashSet<string> Main = new HashSet<string> { "trunk", "primary", "secondary", "tertiary" };
        public int PalmCount { get; private set; }

        void Start()
        {
            a = WorldAssets.Instance; var w = WorldData.Load(); var rnd = new System.Random(305);
            // Palms: both kerbs of main streets, closer together in Brickell, Edgewater and Little Havana; none in the port.
            float[] step = { 26, 16, 20, 34, 15, 18, 0 };
            foreach (var r in w.roads)
            {
                if (r.highway == null || !Main.Contains(r.highway) || r.bridge || r.tunnel || r.deck != 0) continue;
                var p = r.pts; int zone = w.Zone(p[0], p[1]); if (step[zone] <= 0) continue;
                float carry = 6 + (float)rnd.NextDouble() * 8; int k = 0;
                for (int i = 2; i < p.Length; i += 2)
                {
                    float ax = p[i - 2], az = p[i - 1], bx = p[i], bz = p[i + 1], l = Mathf.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az)); if (l < 0.01f) continue;
                    float dx = (bx - ax) / l, dz = (bz - az) / l;
                    while (carry < l)
                    {
                        int side = k++ % 2 == 0 ? 1 : -1; float o = (r.width > 0 ? r.width : 6.6f) / 2 + 2.3f;
                        var pos = new Vector3(ax + dx * carry + dz * o * side, 0.16f, az + dz * carry - dx * o * side);
                        float sc = 0.8f + (float)rnd.NextDouble() * 0.45f;
                        long key = Cell(pos); if (!palms.TryGetValue(key, out var list)) palms[key] = list = new List<Matrix4x4>();
                        list.Add(Matrix4x4.TRS(pos, Quaternion.Euler(0, (float)rnd.NextDouble() * 360, 0), new Vector3(sc, sc, sc))); PalmCount++;
                        carry += step[zone] * (0.8f + (float)rnd.NextDouble() * 0.4f);
                    }
                    carry -= l;
                }
            }
            // Landscaping across open land (from the converter): palms of varied height in clusters.
            if (w.trees != null) for (int i = 0; i + 2 < w.trees.Length; i += 3) AddTree(new Vector3(w.trees[i], 0.02f, w.trees[i + 1]), 0.7f + w.trees[i + 2] * 0.7f, w.trees[i + 2] * 720f);
        }

        void AddTree(Vector3 pos, float sc, float yaw) { long key = Cell(pos); if (!palms.TryGetValue(key, out var list)) palms[key] = list = new List<Matrix4x4>(); list.Add(Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), Vector3.one * sc)); PalmCount++; }

        static long Cell(Vector3 p) => ((long)Mathf.FloorToInt(p.x / 125f) << 32) ^ (uint)Mathf.FloorToInt(p.z / 125f);

        void BuildMasts()
        {
            var t = TrafficSystem.Instance; if (t == null || t.LaneTotal == 0) return; mastsBuilt = true;
            foreach (var s in t.Signals) foreach (var li in s.lanesIn)
            {
                var lane = t.GetLane(li); if (lane.length < 9f) continue;
                t.PointAt(lane, t.StopLine(lane) + 2.2f, out var p, out var f);
                f.y = 0;
                f.Normalize();
                if (f.sqrMagnitude < 0.01f) continue;
                var right = new Vector3(f.z, 0, -f.x);
                var rotation = Quaternion.LookRotation(f);
                var line = p + Vector3.up * 0.125f;
                stopLines.Add((line, Matrix4x4.TRS(line, rotation, new Vector3(2.6f, 0.018f, 0.22f))));
                if (s.stop)
                {
                    var post = p + right * 2.15f + Vector3.up * 1.35f;
                    signPosts.Add((post, Matrix4x4.TRS(post, rotation, new Vector3(0.07f, 2.5f, 0.07f))));
                    var face = post + Vector3.up * 1.05f;
                    signs.Add((face, Matrix4x4.TRS(face, rotation, Vector3.one * 0.48f)));
                    continue;
                }
                var basePos = p + Vector3.up * 0.16f + right * 3.4f; var rot = Quaternion.LookRotation(-right);
                if (StreetLights.InTravelLane(basePos) && lane.deck < 2f) continue;
                masts.Add((Matrix4x4.TRS(basePos, rot, Vector3.one), basePos + rot * new Vector3(0, 5.55f, 4.9f) - f * 0.18f, Quaternion.LookRotation(f), s, li));
            }
        }

        void DrawRoadControls(Vector3 viewer)
        {
            if (stopSign == null)
            {
                stopSign = new Mesh { name = "Traffic stop sign" };
                var vertices = new Vector3[9];
                var indices = new int[48];
                for (int i = 0; i < 8; i++)
                {
                    float angle = (i + 0.5f) * Mathf.PI * 0.25f;
                    vertices[i + 1] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    int current = i + 1, next = (i + 1) % 8 + 1;
                    indices[i * 6 + 1] = current;
                    indices[i * 6 + 2] = next;
                    indices[i * 6 + 4] = next;
                    indices[i * 6 + 5] = current;
                }
                stopSign.vertices = vertices;
                stopSign.triangles = indices;
                // The front and rear share the existing red street-signal material.
                stopSign.RecalculateNormals();
                stopSign.RecalculateBounds();
                var paint = a.storeTrim ? a.storeTrim : a.signalOff;
                if (paint) lineMaterial = new Material(paint) { enableInstancing = true, name = "Traffic stop-line paint" };
            }
            Filter(stopLines, nearbyLines);
            Filter(signs, nearbySigns);
            Filter(signPosts, nearbyPosts);
            Draw(a.cube, lineMaterial, nearbyLines, viewer);
            Draw(a.cube, a.lampPoleMat, nearbyPosts, viewer);
            Draw(stopSign, a.signalRed, nearbySigns, viewer);
            void Filter(List<(Vector3 position, Matrix4x4 transform)> entries, List<Matrix4x4> visible)
            {
                visible.Clear();
                foreach (var entry in entries)
                    if ((entry.position - viewer).sqrMagnitude < 230f * 230f) visible.Add(entry.transform);
            }
        }

        void OnDestroy() { if (stopSign) Destroy(stopSign); if (lineMaterial) Destroy(lineMaterial); }

        void Update()
        {
            if (a == null) return; var cam = Camera.main; if (cam == null) return; var c = cam.transform.position;
            if (a.palm && a.palmTrunk && a.palmFrond)
            {
                var rpT = new RenderParams(a.palmTrunk) { shadowCastingMode = ShadowCastingMode.On, worldBounds = new Bounds(c, Vector3.one * 2000) };
                var rpF = new RenderParams(a.palmFrond) { shadowCastingMode = ShadowCastingMode.On, worldBounds = new Bounds(c, Vector3.one * 2000) };
                int cx = Mathf.FloorToInt(c.x / 125f), cz = Mathf.FloorToInt(c.z / 125f);
                for (int x = cx - 4; x <= cx + 4; x++) for (int z = cz - 4; z <= cz + 4; z++)
                {
                    if (!palms.TryGetValue(((long)x << 32) ^ (uint)z, out var list)) continue;
                    for (int i = 0; i < list.Count; i += 1023) { int n = Mathf.Min(1023, list.Count - i); Graphics.RenderMeshInstanced(rpT, a.palm, 0, list, n, i); Graphics.RenderMeshInstanced(rpF, a.palm, 1, list, n, i); }
                }
            }
            if (!mastsBuilt) BuildMasts();
            if (mastsBuilt && a.cube) DrawRoadControls(c);
            var ts = TrafficSystem.Instance;
            if (ts != null && a.signalPole && a.cube)
            {
                poles.Clear(); red.Clear(); amber.Clear(); green.Clear(); off.Clear();
                foreach (var m in masts)
                {
                    if ((m.head - c).sqrMagnitude > 320 * 320) continue;
                    poles.Add(m.pole);
                    bool g = ts.Green(m.sig, ts.GetLane(m.lane), out bool am); int state = g ? 2 : am ? 1 : 0;
                    for (int k = 0; k < 3; k++) (k == state ? (k == 0 ? red : k == 1 ? amber : green) : off).Add(Matrix4x4.TRS(m.head + Vector3.up * (0.3f - k * 0.3f), m.rot, new Vector3(0.22f, 0.22f, 0.06f)));
                }
                Draw(a.signalPole, a.lampPoleMat, poles, c); Draw(a.cube, a.signalRed, red, c); Draw(a.cube, a.signalAmber, amber, c); Draw(a.cube, a.signalGreen, green, c); Draw(a.cube, a.signalOff, off, c);
            }
            var cm = CityMaterials.Instance;
            if (cm) { float t = Time.time; if (cm.bayWater) cm.bayWater.SetTextureOffset("_BaseColorMap", new Vector2(t * 0.006f, t * 0.004f)); if (cm.riverWater) cm.riverWater.SetTextureOffset("_BaseColorMap", new Vector2(t * 0.012f, t * 0.003f)); }
        }

        void Draw(Mesh mesh, Material mat, List<Matrix4x4> list, Vector3 c)
        {
            if (mat == null || list.Count == 0) return;
            var rp = new RenderParams(mat) { shadowCastingMode = ShadowCastingMode.Off, worldBounds = new Bounds(c, Vector3.one * 2000) };
            for (int i = 0; i < list.Count; i += 1023) Graphics.RenderMeshInstanced(rp, mesh, 0, list, Mathf.Min(1023, list.Count - i), i);
        }
    }
}
