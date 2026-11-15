// City-wide hover traffic on the real Miami street network (port of tools/geo-traffic.js):
//  * directed lanes on every mapped road (both directions unless one-way), right-hand traffic;
//  * cars hover ~1.5 m (five feet) over the pavement and settle onto the road when parked;
//  * signals at junctions of main roads, cycling by heading; cars stop at the line on red/amber;
//  * a spacing guard keeps cars from ever occupying the same space, and cars yield to pedestrians and the player;
//  * the Port of Miami is police territory: only police cruisers drive there; elsewhere one car in seven is police;
//  * cars never leave the road network, so they cannot drive off unfinished roads into the water.
// Cars are simulated within `simRadius` of the player and recycled as the player moves.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.World;

namespace ScallywagNights.Traffic
{
    public class TrafficSystem : MonoBehaviour
    {
        public int maxCars = 150;
        public float simRadius = 380, hover = 1.5f;
        public static TrafficSystem Instance { get; private set; }

        public class Lane { public int id; public Vector3[] pts; public float[] cum; public float length, speed; public int startNode, endNode; public List<int> next = new List<int>(); public bool police, main; public int zone; public float heading; }
        public class Car { public List<int> route; public int routeAt; public float stopS = -1; public bool arrived, cab, hold; public int lane; public float s, v, wait; public Transform t; public bool police, active; public Vector3 pos, fwd; public float len = 4.6f; internal Game.PlayerVehicle.Handling handling; }
        public class Signal { public Vector3 pos; public float offset; public List<int> lanesIn = new List<int>(); }

        readonly List<Lane> lanes = new List<Lane>();
        readonly List<Car> cars = new List<Car>();
        readonly Dictionary<int, Signal> signals = new Dictionary<int, Signal>();
        readonly Dictionary<long, List<Car>> grid = new Dictionary<long, List<Car>>();
        readonly List<Transform> poolCivil = new List<Transform>(), poolPolice = new List<Transform>();
        WorldData world; WorldAssets assets; System.Random rnd = new System.Random(7);
        static readonly HashSet<string> Drivable = new HashSet<string> { "motorway", "trunk", "primary", "secondary", "tertiary", "unclassified", "residential", "living_street", "service", "motorway_link", "trunk_link", "primary_link", "secondary_link", "tertiary_link" };
        static readonly HashSet<string> MainRoads = new HashSet<string> { "motorway", "trunk", "primary", "secondary", "tertiary" };
        public int LaneCount => lanes.Count;
        public int ActiveCars { get { int n = 0; foreach (var c in cars) if (c.active) n++; return n; } }
        public int SignalCount => signals.Count;
        public int Overlaps { get; private set; }
        public IEnumerable<Signal> Signals => signals.Values;

        void Awake() { Instance = this; }

        void Start()
        {
            world = WorldData.Load(); assets = WorldAssets.Instance;
            BuildGraph();
            for (int i = 0; i < maxCars; i++) cars.Add(new Car());
            Debug.Log($"[traffic] {lanes.Count} lanes, {signals.Count} signals");
        }

        static int Key(float x, float z) => (Mathf.RoundToInt(x * 2) * 73856093) ^ (Mathf.RoundToInt(z * 2) * 19349663);

        void BuildGraph()
        {
            var nodes = new Dictionary<int, int>(); var degree = new Dictionary<int, int>(); var mainDeg = new Dictionary<int, int>(); var nodePos = new Dictionary<int, Vector3>();
            int NodeOf(float x, float z) { int k = Key(x, z); if (!nodes.TryGetValue(k, out var id)) { id = nodes.Count; nodes[k] = id; nodePos[id] = new Vector3(x, 0, z); } return id; }
            foreach (var r in world.roads)
            {
                if (r.tunnel || r.highway == null || !Drivable.Contains(r.highway) || r.pts == null || r.pts.Length < 4) continue;
                var pts = new Vector3[r.pts.Length / 2];
                float y = r.bridge || r.deck > 0 ? Mathf.Max(r.deck, 0) : 0;
                for (int i = 0; i < pts.Length; i++) pts[i] = new Vector3(r.pts[i * 2], y, r.pts[i * 2 + 1]);
                int a = NodeOf(pts[0].x, pts[0].z), b = NodeOf(pts[pts.Length - 1].x, pts[pts.Length - 1].z);
                bool main = MainRoads.Contains(r.highway);
                foreach (var n in new[] { a, b }) { degree[n] = degree.TryGetValue(n, out var d) ? d + 1 : 1; if (main) mainDeg[n] = mainDeg.TryGetValue(n, out var m) ? m + 1 : 1; }
                int lanesPerDir = Mathf.Max(1, (r.oneway != 0 ? r.lanes : r.lanes / 2));
                float laneW = Mathf.Clamp((r.width > 0 ? r.width : 6.6f) / Mathf.Max(1, r.oneway != 0 ? r.lanes : r.lanes), 2.6f, 3.6f);
                float speed = main ? 13.5f : r.highway == "service" ? 6 : 9.5f;
                int zone = world.Zone(pts[0].x, pts[0].z);
                AddLane(pts, a, b, laneW, r.oneway != 0 ? (lanesPerDir > 1 ? -laneW * 0.5f : 0) : laneW * 0.5f, speed, main, zone);
                if (r.oneway == 0) { var rev = (Vector3[])pts.Clone(); System.Array.Reverse(rev); AddLane(rev, b, a, laneW, laneW * 0.5f, speed, main, zone); }
            }
            // Connect lanes end-to-start at shared nodes (no U-turns unless it is a dead end).
            var byStart = new Dictionary<int, List<int>>();
            foreach (var l in lanes) { if (!byStart.TryGetValue(l.startNode, out var list)) byStart[l.startNode] = list = new List<int>(); list.Add(l.id); }
            foreach (var l in lanes)
            {
                if (!byStart.TryGetValue(l.endNode, out var outs)) continue;
                foreach (var o in outs) if (lanes[o].endNode != l.startNode || outs.Count == 1) l.next.Add(o);
            }
            // Signals where at least three main-road ends meet.
            foreach (var kv in mainDeg) if (kv.Value >= 3) signals[kv.Key] = new Signal { pos = nodePos[kv.Key], offset = (float)rnd.NextDouble() * 40 };
            foreach (var l in lanes) if (signals.TryGetValue(l.endNode, out var s)) s.lanesIn.Add(l.id);
        }

        void AddLane(Vector3[] centre, int a, int b, float laneW, float offset, float speed, bool main, int zone)
        {
            var pts = new Vector3[centre.Length];
            for (int i = 0; i < centre.Length; i++)
            {
                var d = (centre[Mathf.Min(i + 1, centre.Length - 1)] - centre[Mathf.Max(i - 1, 0)]); d.y = 0; d.Normalize();
                var right = new Vector3(d.z, 0, -d.x);
                pts[i] = centre[i] + right * offset;
            }
            var cum = new float[pts.Length]; for (int i = 1; i < pts.Length; i++) cum[i] = cum[i - 1] + Vector3.Distance(pts[i - 1], pts[i]);
            if (cum[cum.Length - 1] < 1) return;
            var dir = pts[pts.Length - 1] - pts[Mathf.Max(0, pts.Length - 2)];
            lanes.Add(new Lane { id = lanes.Count, pts = pts, cum = cum, length = cum[cum.Length - 1], speed = speed, startNode = a, endNode = b, main = main, zone = zone, police = zone == 6, heading = Mathf.Atan2(dir.x, dir.z) });
        }

        public void PointAt(Lane l, float s, out Vector3 p, out Vector3 f)
        {
            s = Mathf.Clamp(s, 0, l.length);
            int i = System.Array.BinarySearch(l.cum, s); if (i < 0) i = ~i; i = Mathf.Clamp(i, 1, l.pts.Length - 1);
            float seg = l.cum[i] - l.cum[i - 1], t = seg > 0 ? (s - l.cum[i - 1]) / seg : 0;
            p = Vector3.Lerp(l.pts[i - 1], l.pts[i], t); f = (l.pts[i] - l.pts[i - 1]).normalized;
        }

        // Green for headings within ±45° of north-south during the first half of a 46 s cycle, east-west in the second.
        public bool Green(Signal s, Lane l, out bool amber)
        {
            float t = (Time.time + s.offset) % 46f; bool ns = Mathf.Abs(Mathf.Cos(l.heading)) > 0.7071f;
            bool phaseNS = t < 23; float inPhase = t % 23;
            amber = inPhase > 19 && (phaseNS == ns);
            return phaseNS == ns && inPhase < 19;
        }

        void Update()
        {
            var cam = Camera.main; if (cam == null || lanes.Count == 0) return;
            var focus = GameBootstrap.Instance && GameBootstrap.Instance.Player ? GameBootstrap.Instance.Player.transform.position : cam.transform.position;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Spawn(focus);
            // spatial hash
            grid.Clear();
            foreach (var c in cars) if (c.active) { var k = Cell(c.pos); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<Car>(4); l.Add(c); }
            int overlaps = 0;
            for (int i = 0; i < cars.Count; i++)
            {
                var c = cars[i]; if (!c.active) continue;
                var lane = lanes[c.lane];
                float target = lane.speed;
                // Red light: stop at the line 7 m before the junction.
                float toEnd = lane.length - c.s;
                if (signals.TryGetValue(lane.endNode, out var sig) && toEnd < 40)
                {
                    bool green = Green(sig, lane, out bool amber);
                    if (!green && !(amber && toEnd < 9)) target = Mathf.Min(target, Mathf.Max(0, (toEnd - 7) * 0.8f));
                }
                // Spacing guard: anything in the corridor ahead (cars, pedestrians, the player) brakes us.
                float gap = Ahead(c, i, out bool tooClose, ref overlaps);
                if (gap < 1e5f) target = Mathf.Min(target, Mathf.Max(0, (gap - 2.5f) * 0.9f));
                if (tooClose) target = 0;
                if (c.route != null)
                {
                    bool last = c.routeAt >= c.route.Count - 1;
                    if (c.hold) target = 0;
                    else if (last && c.stopS >= 0) { float left = c.stopS - c.s; target = Mathf.Min(target, Mathf.Max(0, left * 0.7f)); if (left < 0.6f) { c.arrived = true; target = 0; c.v = 0; } }
                }
                c.v = Mathf.MoveTowards(c.v, target, (target < c.v ? 9f : 2.6f) * dt);
                if (c.v < 0.05f) c.wait += dt; else c.wait = 0;
                // A car stuck for 25 s far from the player is recycled (gridlock breaker the player never sees).
                if (c.route == null && c.wait > 25 && (c.pos - focus).sqrMagnitude > 120 * 120) { Despawn(c); continue; }
                c.s += c.v * dt;
                while (c.s > lane.length)
                {
                    c.s -= lane.length;
                    if (c.route != null) { if (c.routeAt >= c.route.Count - 1) { c.s = lane.length; c.arrived = true; c.v = 0; break; } c.lane = c.route[++c.routeAt]; lane = lanes[c.lane]; continue; }
                    if (lane.next.Count == 0) { Despawn(c); break; }
                    int pick = PickNext(lane, c.police); if (pick < 0) { Despawn(c); break; }
                    c.lane = pick; lane = lanes[pick];
                }
                if (!c.active) continue;
                PointAt(lane, c.s, out var p, out var f);
                c.pos = p; c.fwd = Vector3.Slerp(c.fwd, f, 1 - Mathf.Exp(-8 * dt));
                if (c.t)
                {
                    float bob = Mathf.Sin(Time.time * 1.7f + i) * 0.05f;
                    c.t.SetPositionAndRotation(p + Vector3.up * (hover + bob), Quaternion.LookRotation(c.fwd.sqrMagnitude > 0.01f ? c.fwd : f, Vector3.up) * Quaternion.Euler(-Mathf.Clamp(c.v - target, -2, 2) * 1.2f, 0, 0));
                }
            }
            Overlaps = overlaps;
        }

        int PickNext(Lane lane, bool police)
        {
            int n = lane.next.Count;
            for (int tries = 0; tries < 4; tries++)
            {
                int o = lane.next[rnd.Next(n)];
                if (lanes[o].police && !police) continue;           // civilians never enter the port
                return o;
            }
            foreach (var o in lane.next) if (!lanes[o].police || police) return o;
            return -1;
        }

        static long Cell(Vector3 p) => ((long)Mathf.FloorToInt(p.x / 10f) << 32) ^ (uint)Mathf.FloorToInt(p.z / 10f);

        float Ahead(Car c, int index, out bool tooClose, ref int overlaps)
        {
            tooClose = false; float best = 1e6f; var f = c.fwd.sqrMagnitude > 0.01f ? c.fwd : Vector3.forward;
            float reach = c.len + 4 + c.v * 1.2f;
            int cx = Mathf.FloorToInt(c.pos.x / 10f), cz = Mathf.FloorToInt(c.pos.z / 10f), r = Mathf.CeilToInt(reach / 10f);
            for (int x = cx - r; x <= cx + r; x++) for (int z = cz - r; z <= cz + r; z++)
            {
                if (!grid.TryGetValue(((long)x << 32) ^ (uint)z, out var list)) continue;
                foreach (var o in list)
                {
                    if (o == c) continue;
                    var d = o.pos - c.pos; d.y = 0; float along = Vector3.Dot(d, f), side = Vector3.Dot(d, new Vector3(f.z, 0, -f.x));
                    if (d.magnitude < 3.2f && Vector3.Dot(o.fwd, f) > -0.5f) { overlaps++; if (along > 0 || (along == 0 && cars.IndexOf(o) < index)) tooClose = true; }
                    if (along <= 0 || along > reach || Mathf.Abs(side) > 1.9f) continue;
                    if (Vector3.Dot(o.fwd, f) < -0.6f) continue;    // oncoming in the other lane
                    best = Mathf.Min(best, along - o.len);
                }
            }
            // People: pedestrians crossing and the player.
            foreach (var w in Pedestrians.Walkers(!c.cab))
            {
                var d = w - c.pos; d.y = 0; float along = Vector3.Dot(d, f), side = Vector3.Dot(d, new Vector3(f.z, 0, -f.x));
                if (along > 0 && along < reach + 3 && Mathf.Abs(side) < 2.2f) best = Mathf.Min(best, along - 1.5f);
            }
            return best;
        }

        void Spawn(Vector3 focus)
        {
            foreach (var c in cars)
            {
                if (c.active && c.route == null && (c.pos - focus).sqrMagnitude > (simRadius + 60) * (simRadius + 60)) Despawn(c);
            }
            int budget = 4;
            foreach (var c in cars)
            {
                if (c.active || budget <= 0) continue;
                budget--;
                var lane = lanes[rnd.Next(lanes.Count)];
                float s = (float)rnd.NextDouble() * lane.length;
                PointAt(lane, s, out var p, out var f);
                float d = (p - focus).magnitude;
                if (d > simRadius || d < 60) continue;           // appear out of the player's immediate view
                bool clear = true;
                foreach (var o in cars) if (o.active && (o.pos - p).sqrMagnitude < 12 * 12) { clear = false; break; }
                if (!clear) continue;
                c.police = lane.police || rnd.Next(7) == 0;
                c.handling = c.police ? Game.PlayerVehicle.Handling.Police : lane.zone switch
                {
                    1 => Game.PlayerVehicle.Handling.Luxury,
                    2 => Game.PlayerVehicle.Handling.Military,
                    3 => Game.PlayerVehicle.Handling.Sport,
                    4 => Game.PlayerVehicle.Handling.Luxury,
                    5 => Game.PlayerVehicle.Handling.Lowrider,
                    _ => rnd.Next(3) == 0 ? Game.PlayerVehicle.Handling.Heavy : Game.PlayerVehicle.Handling.Utility
                };
                if (lane.police && !c.police) continue;
                c.lane = lane.id; c.s = s; c.v = lane.speed * 0.6f; c.pos = p; c.fwd = f; c.wait = 0; c.active = true;
                c.t = Take(c.police, false);
            }
        }

        Transform Take(bool police, bool cab)
        {
            var pool = police ? poolPolice : poolCivil;
            Transform t;
            if (!cab && pool.Count > 0) { t = pool[pool.Count - 1]; pool.RemoveAt(pool.Count - 1); t.gameObject.SetActive(true); return t; }
            // A unit-scale holder whose origin is the bottom centre of the hull, with the nose along +z.
            t = new GameObject("car").transform; Bounds hull = new Bounds(new Vector3(0, 0.6f, 0), new Vector3(2, 1.2f, 4.6f));
            if (assets == null || assets.hoverCar == null) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(t, false); g.transform.localScale = hull.size; g.transform.localPosition = hull.center; }
            else
            {
                var model = Instantiate(assets.hoverCar, t).transform;
                for (int pass = 0; pass < 2; pass++)
                {
                    var b = new Bounds(); bool any = false; foreach (var r in model.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                    if (!any) break;
                    if (pass == 0 && b.size.x > b.size.z * 1.15f) { model.Rotate(0, 90, 0, Space.World); continue; }
                    model.position -= new Vector3(b.center.x, b.min.y, b.center.z); hull = new Bounds(new Vector3(0, b.size.y / 2, 0), b.size); break;
                }
            }
            { var bc = t.gameObject.AddComponent<BoxCollider>(); bc.center = hull.center; bc.size = hull.size; var rb = t.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; }
            t.SetParent(transform, true);
            t.name = cab ? "Uzer" : police ? "Police Cruiser" : "Hover Car";
            var paint = cab ? assets?.cabLivery : police ? assets?.policeLivery : assets != null && assets.carLiveries != null && assets.carLiveries.Length > 0 ? assets.carLiveries[rnd.Next(assets.carLiveries.Length)] : null;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    // Every part gets one of the game's own opaque materials, so no car can ever render see-through.
                    var n = ms[i] ? ms[i].name.ToUpperInvariant() : "";
                    Material m = null;
                    if (assets != null)
                    {
                        if (n.Contains("GLASS") || n.Contains("WINDOW")) m = assets.glassOpaque;
                        else if (n.Contains("PAINT") || n.Contains("BODY")) m = paint;
                        else if (n.Contains("THRUST")) m = assets.hoverGlow;
                        else if (n.Contains("TAIL")) m = assets.taillight;
                        else if (n.Contains("HEAD") || n.Contains("DRL") || n.Contains("LENS")) m = assets.headlight;
                        else if (n.Contains("AMBER")) m = assets.signalAmber;
                        else if (n.Contains("CHROME") || n.Contains("PLATE")) m = assets.storeTrim;
                        else m = assets.metalDark;                 // trim, underside, gloss black, interior
                    }
                    if (m != null) ms[i] = TwoSided(m);
                }
                r.sharedMaterials = ms;
            }
            Dress(t, police);
            return t;
        }

        // The car models were authored with double-sided surfaces (thin body shells, roofs, canopies). A one-sided
        // replacement makes those panels vanish from behind, which reads as a see-through car, so every vehicle
        // material is drawn from both sides. One clone per source material, shared by all cars.
        static readonly Dictionary<Material, Material> twoSided = new Dictionary<Material, Material>();
        public static Material TwoSided(Material m)
        {
            if (m == null) return null; if (twoSided.TryGetValue(m, out var d) && d) return d;
            d = new Material(m) { name = m.name + " (2-sided)" };
            d.SetFloat("_DoubleSidedEnable", 1); d.SetFloat("_CullMode", 0); d.SetFloat("_CullModeForward", 0); d.EnableKeyword("_DOUBLESIDED_ON"); d.doubleSidedGI = true;
            if (d.HasProperty("_DoubleSidedNormalMode")) d.SetFloat("_DoubleSidedNormalMode", 1);   // mirror normals on the back side
            twoSided[m] = d; return d;
        }

        // Headlights, tail lights, the hover glow under the hull, and a light bar on police cruisers.
        void Dress(Transform t, bool police)
        {
            if (assets == null || assets.cube == null || t.Find("Lights")) return;
            var bc0 = t.GetComponent<BoxCollider>(); if (bc0 == null) return; var b = new Bounds(bc0.center, bc0.size);
            var root = new GameObject("Lights").transform; root.SetParent(t, false);
            void Box(Vector3 p, Vector3 s, Material m) { var g = new GameObject("l"); g.transform.SetParent(root, false); g.transform.localPosition = p; g.transform.localScale = s; g.AddComponent<MeshFilter>().sharedMesh = assets.cube; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            float hx = b.extents.x * 0.62f, y = b.center.y;
            Box(new Vector3(b.center.x - hx, y, b.max.z), new Vector3(0.34f, 0.07f, 0.06f), assets.headlight); Box(new Vector3(b.center.x + hx, y, b.max.z), new Vector3(0.34f, 0.07f, 0.06f), assets.headlight);
            Box(new Vector3(b.center.x - hx, y, b.min.z), new Vector3(0.4f, 0.06f, 0.06f), assets.taillight); Box(new Vector3(b.center.x + hx, y, b.min.z), new Vector3(0.4f, 0.06f, 0.06f), assets.taillight);
            Box(new Vector3(0, -0.03f, 0), new Vector3(b.size.x * 0.4f, 0.02f, b.size.z * 0.45f), assets.hoverGlow);
            if (police) { Box(new Vector3(b.center.x - 0.3f, b.max.y + 0.05f, b.center.z), new Vector3(0.5f, 0.08f, 0.2f), assets.signalRed); Box(new Vector3(b.center.x + 0.3f, b.max.y + 0.05f, b.center.z), new Vector3(0.5f, 0.08f, 0.2f), assets.portBlue); }
        }

        // ---------- routed cars (Uzer) ----------
        public int NearestLane(Vector3 p, out float s, bool allowPolice = true)
        {
            int best = -1; float bd = 1e12f; s = 0;
            foreach (var l in lanes)
            {
                if (l.police && !allowPolice) continue;
                for (int i = 1; i < l.pts.Length; i++)
                {
                    var a = l.pts[i - 1]; var ab = l.pts[i] - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude)); var q = a + ab * t; q.y = p.y;
                    float d = (q - p).sqrMagnitude; if (d < bd) { bd = d; best = l.id; s = l.cum[i - 1] + ab.magnitude * t; }
                }
            }
            return best;
        }

        // Shortest lane sequence from one lane to another (Dijkstra on lane length).
        public List<int> Route(int from, int to)
        {
            var dist = new Dictionary<int, float> { [from] = 0 }; var prev = new Dictionary<int, int>(); var open = new SortedSet<(float, int)> { (0, from) };
            while (open.Count > 0)
            {
                var (d, u) = open.Min; open.Remove(open.Min);
                if (u == to) break;
                foreach (var v in lanes[u].next)
                {
                    float nd = d + lanes[u].length;
                    if (dist.TryGetValue(v, out var od) && od <= nd) continue;
                    if (dist.ContainsKey(v)) open.Remove((dist[v], v));
                    dist[v] = nd; prev[v] = u; open.Add((nd, v));
                }
            }
            if (from != to && !prev.ContainsKey(to)) return null;
            var path = new List<int> { to }; while (path[0] != from) path.Insert(0, prev[path[0]]);
            return path;
        }

        // Route to the reachable lane closest to a world position (some mapped lanes are dead ends or islands).
        public List<int> RouteToward(int from, Vector3 target, out float stopS)
        {
            var dist = new Dictionary<int, float> { [from] = 0 }; var prev = new Dictionary<int, int>(); var open = new SortedSet<(float, int)> { (0, from) };
            int best = from; float bd = 1e12f; stopS = 0;
            while (open.Count > 0)
            {
                var (d, u) = open.Min; open.Remove(open.Min);
                var l = lanes[u]; var mid = l.pts[l.pts.Length / 2]; float md = (mid.x - target.x) * (mid.x - target.x) + (mid.z - target.z) * (mid.z - target.z);
                if (md < bd && (u != from || lanes.Count == 1)) { bd = md; best = u; }
                foreach (var v in l.next)
                {
                    float nd = d + l.length; if (dist.TryGetValue(v, out var od) && od <= nd) continue;
                    if (dist.ContainsKey(v)) open.Remove((dist[v], v)); dist[v] = nd; prev[v] = u; open.Add((nd, v));
                }
            }
            if (best == from) return null;
            var path = new List<int> { best }; while (path[0] != from) path.Insert(0, prev[path[0]]);
            stopS = lanes[best].length * 0.5f; return path;
        }

        public float RouteLength(List<int> route) { float d = 0; foreach (var i in route) d += lanes[i].length; return d; }

        public Car AddRouted(List<int> route, float startS, float stopS, bool cab)
        {
            var c = new Car { route = route, routeAt = 0, lane = route[0], s = startS, stopS = stopS, cab = cab, active = true, v = 0 };
            PointAt(lanes[c.lane], c.s, out c.pos, out c.fwd); c.t = Take(false, cab); cars.Add(c); return c;
        }

        public void Reroute(Car c, List<int> route, float stopS) { c.route = route; c.routeAt = 0; c.stopS = stopS; c.arrived = false; if (route[0] != c.lane) { c.lane = route[0]; c.s = 0; } }
        public void Remove(Car c) { c.active = false; if (c.t) Destroy(c.t.gameObject); c.t = null; cars.Remove(c); }

        void Despawn(Car c)
        {
            c.active = false; c.v = 0;
            if (c.t) { c.t.gameObject.SetActive(false); (c.police ? poolPolice : poolCivil).Add(c.t); c.t = null; }
        }

        public IEnumerable<Car> Cars() { foreach (var c in cars) if (c.active) yield return c; }
        public Car NearestCar(Vector3 p, float r) { Car best = null; float bd = r * r; foreach (var c in cars) if (c.active && c.t && !c.cab) { float d = (c.pos - p).sqrMagnitude; if (d < bd) { bd = d; best = c; } } return best; }
        // Take a car out of the traffic simulation (the player is getting in): it keeps its body, lights and collider.
        public Transform Detach(Car c) { if (c == null) return null; c.active = false; cars.Remove(c); var t = c.t; c.t = null; return t; }
        public bool CarsNear(Vector3 p, float r) { foreach (var c in cars) if (c.active && (c.pos - p).sqrMagnitude < r * r) return true; return false; }
        public Lane GetLane(int i) => lanes[i];
        public int LaneTotal => lanes.Count;
    }
}
