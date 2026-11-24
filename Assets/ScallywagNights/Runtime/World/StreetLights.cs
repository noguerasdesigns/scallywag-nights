// Street lamps along every mapped street, placed by the original game's rules (tools/geo-traffic.js
// buildLighting): main roads every 48 m, side streets every 62 m, spacing scaled per district, alternating
// kerbs; Brickell and the port run cold LED, Overtown and Little Havana old sodium, a quarter of Overtown's
// lamps are out. Poles and heads are GPU-instanced; the nearest lamps get real HDRP spot lights.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    public class StreetLights : MonoBehaviour
    {
        public int realLights = 36;
        public float lumen = 9000;
        struct Lamp { public Vector3 pos; public float yaw; public bool main, cool, dead, brickell; public Matrix4x4 m; }
        readonly List<Lamp> lamps = new List<Lamp>();
        readonly List<Light> pool = new List<Light>();
        Matrix4x4[] batch = new Matrix4x4[1023];
        RenderParams poleRP, headRP;
        WorldAssets assets;
        float nextAssign;
        static readonly HashSet<string> Main = new HashSet<string> { "motorway", "trunk", "primary", "secondary", "tertiary" };
        static readonly float[] StepScale = { 1, 0.85f, 1, 1.45f, 0.95f, 0.9f, 1.5f };
        static readonly float[] CoolShare = { 0.15f, 0.88f, 0.4f, 0, 0.6f, 0.04f, 1 };

        const float RoadCellSize = 48f;
        static Dictionary<Vector2Int, List<(Vector2 start, Vector2 end, float width)>> roadCells;

        static Vector2Int RoadCell(Vector2 p) =>
            new(Mathf.FloorToInt(p.x / RoadCellSize), Mathf.FloorToInt(p.y / RoadCellSize));

        internal static bool InTravelLane(Vector3 point)
        {
            if (roadCells == null)
            {
                roadCells = new();
                var world = WorldData.Load();
                foreach (var road in world.roads)
                    if (!road.tunnel && Mathf.Abs(road.deck) < 2f) AddRoad(road.pts, road.width);
                if (world.portRoads != null)
                    foreach (var road in world.portRoads) AddRoad(road.pts, road.width);
            }

            var position = new Vector2(point.x, point.z);
            if (!roadCells.TryGetValue(RoadCell(position), out var segments)) return false;
            foreach (var (start, end, width) in segments)
            {
                Vector2 edge = end - start;
                float t = Mathf.Clamp01(Vector2.Dot(position - start, edge) / edge.sqrMagnitude);
                if ((position - (start + edge * t)).sqrMagnitude < width * width) return true;
            }
            return false;
        }

        static void AddRoad(float[] points, float width)
        {
            float clearance = (width > 0f ? width : 6.6f) * .5f + .55f;
            for (int i = 0; i + 3 < points.Length; i += 2)
            {
                var start = new Vector2(points[i], points[i + 1]);
                var end = new Vector2(points[i + 2], points[i + 3]);
                if ((end - start).sqrMagnitude < .0001f) continue;
                var lo = RoadCell(Vector2.Min(start, end) - Vector2.one * clearance);
                var hi = RoadCell(Vector2.Max(start, end) + Vector2.one * clearance);
                for (int x = lo.x; x <= hi.x; x++)
                for (int z = lo.y; z <= hi.y; z++)
                {
                    var key = new Vector2Int(x, z);
                    if (!roadCells.TryGetValue(key, out var list)) roadCells[key] = list = new();
                    list.Add((start, end, clearance));
                }
            }
        }

        void Start()
        {
            var w = WorldData.Load(); assets = WorldAssets.Instance;
            var rnd = new System.Random(20990);
            foreach (var r in w.roads)
            {
                if (r.highway == null || r.highway.EndsWith("_link") || r.highway.Contains("motorway") || r.deck != 0 || r.bridge || r.tunnel) continue;
                var p = r.pts; if (p.Length < 4) continue;
                int zone = w.Zone(p[0], p[1]); bool main = Main.Contains(r.highway);
                float step = (main ? 48 : 62) * StepScale[zone]; int side0 = rnd.NextDouble() < 0.5 ? 1 : -1;
                float carry = Mathf.Min(step, 4) + step * (float)rnd.NextDouble() * 0.5f; int k = 0;
                for (int i = 2; i < p.Length; i += 2)
                {
                    float ax = p[i - 2], az = p[i - 1], bx = p[i], bz = p[i + 1], l = Mathf.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
                    if (l < 0.01f) continue; float dx = (bx - ax) / l, dz = (bz - az) / l;
                    while (carry < l)
                    {
                        int side = (k++ % 2 == 1 ? 1 : -1) * side0; float off = (r.width > 0 ? r.width : 6.6f) / 2 + 1.1f;
                        // Unity is left-handed: the right-hand normal of (dx, dz) is (dz, -dx).
                        float x = ax + dx * carry + dz * off * side, z = az + dz * carry - dx * off * side;
                        var dir = new Vector3(-dz * side, 0, dx * side);                    // from the lamp toward the road centre
                        var lamp = new Lamp { pos = new Vector3(x, 0, z), main = main, brickell = zone == 1, cool = rnd.NextDouble() < CoolShare[zone], dead = zone == 3 && rnd.NextDouble() < 0.28 };
                        lamp.yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                        lamp.m = Matrix4x4.TRS(lamp.pos, Quaternion.Euler(0, lamp.yaw, 0), Vector3.one);
                        if (!InTravelLane(lamp.pos)) lamps.Add(lamp);
                        carry += step;
                    }
                    carry -= l;
                }
            }
            if (assets && assets.lampPoleMat) poleRP = new RenderParams(assets.lampPoleMat) { shadowCastingMode = ShadowCastingMode.On, worldBounds = new Bounds(Vector3.zero, Vector3.one * 20000) };
            if (assets && assets.lampHeadMat) headRP = new RenderParams(assets.lampHeadMat) { shadowCastingMode = ShadowCastingMode.Off, worldBounds = new Bounds(Vector3.zero, Vector3.one * 20000) };
            for (int i = 0; i < realLights; i++)
            {
                var go = new GameObject("Street Light " + i); go.transform.SetParent(transform);
                var l = go.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 125; l.innerSpotAngle = 60; l.range = 34; l.shadows = LightShadows.None;
                l.lightUnit = LightUnit.Lumen; l.intensity = lumen; l.useColorTemperature = true;
                if (!go.GetComponent<HDAdditionalLightData>()) go.AddComponent<HDAdditionalLightData>();
                go.transform.rotation = Quaternion.Euler(90, 0, 0);
                go.SetActive(false); pool.Add(l);
            }
            Debug.Log($"[lights] {lamps.Count} street lamps");
        }

        public int Count => lamps.Count;

        void Update()
        {
            var cam = Camera.main; if (cam == null || lamps.Count == 0) return;
            var c = cam.transform.position;
            // Instanced poles and heads within 700 m.
            if (assets && assets.lampPole && assets.lampHead)
            {
                int n = 0;
                foreach (var l in lamps)
                {
                    if ((l.pos - c).sqrMagnitude > 700 * 700) continue;
                    batch[n++] = l.m;
                    if (n == batch.Length) { Draw(n); n = 0; }
                }
                if (n > 0) Draw(n);
            }
            if (Time.unscaledTime < nextAssign) return;
            nextAssign = Time.unscaledTime + 0.3f;
            float night = WorldTimeManager.NightWeight;
            if (night < .02f)
            {
                foreach (var light in pool) if (light.gameObject.activeSelf) light.gameObject.SetActive(false);
                return;
            }
            lamps.Sort((a, b) => (a.pos - c).sqrMagnitude.CompareTo((b.pos - c).sqrMagnitude));
            int k = 0;
            for (int i = 0; i < lamps.Count && k < pool.Count; i++)
            {
                var l = lamps[i]; if (l.dead) continue;
                var li = pool[k++];
                li.transform.position = l.pos + Quaternion.Euler(0, l.yaw, 0) * new Vector3(0, 7.9f, 1.9f);
                li.intensity = night * (l.brickell ? lumen * (l.main ? .72f : .55f) : lumen);
                li.colorTemperature = l.cool ? (l.brickell ? 5100f : 6200f) : 2300f;
                li.color = l.cool ? new Color(0.85f, 0.93f, 1f) : new Color(1f, 0.7f, 0.38f);
                li.gameObject.SetActive(true);
            }
            for (; k < pool.Count; k++) pool[k].gameObject.SetActive(false);
        }

        void Draw(int n)
        {
            Graphics.RenderMeshInstanced(poleRP, assets.lampPole, 0, batch, n);
            Graphics.RenderMeshInstanced(headRP, assets.lampHead, 0, batch, n);
        }
    }
}
