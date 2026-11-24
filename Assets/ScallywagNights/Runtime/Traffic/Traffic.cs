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
        public int maxCars = 105;
        bool civilianTraffic;
        const int PolicePatrolCap = 12;
        public int OrdinaryStreetCars
        {
            get { int count = 0; foreach (var car in cars) if (car.active && !car.police && !car.cab) count++; return count; }
        }
        public float simRadius = 380, hover = 1.5f;
        public static TrafficSystem Instance { get; private set; }

        public class Lane { public int id; public Vector3[] pts; public float[] cum; public float length, speed; public int startNode, endNode; public List<int> next = new List<int>(); public bool police, main, surveyed; public int zone; public float heading, deck; public int layer; public string road; }
        public class Car { public string faction=Game.Factions.Civilian; public List<int> route; public int routeAt; public float stopS = -1; public bool arrived, cab, hold; public int lane; public float s, v, wait; public Transform t; public GameObject rider; public bool police, active; public Vector3 pos, fwd; public float len = 4.6f;
            internal int planned = -1;
            internal float turnS, stoppedAt = -1, recoveryLeft, nextRecovery, parkedAt, pendingTime, ground;
            internal bool emergency, parking;
            internal readonly Queue<int> destinations = new();
            internal int previous = -1;
            internal Link turn;
            internal BoxCollider hull; internal Game.PlayerVehicle.Handling handling; }
        public class Signal
        {
            public Vector3 pos;
            public float offset, primaryHeading;
            public bool stop;
            public readonly List<int> lanesIn = new List<int>();
            internal readonly Dictionary<int, int> approachPhases = new();
            internal int phaseCount;
        }
        internal sealed class Link
        {
            public int from, to, node;
            public float enter, exit, speed;
            public Vector3[] points;
            public float[] distances;
            public float Length => distances[distances.Length - 1];
        }
        readonly Dictionary<(int from, int to), Link> links = new();
        readonly Dictionary<int, Car> junctionOwners = new();
        readonly Dictionary<(int, int), List<int>> laneCells = new();
        readonly Stack<List<Car>> gridLists = new();
        readonly RaycastHit[] roadHits = new RaycastHit[12];
        readonly RaycastHit[] obstacles = new RaycastHit[16];
        readonly Collider[] occupied = new Collider[16];
        Car pursuit;
        float nextPursuitRoute;

        readonly List<Lane> lanes = new List<Lane>();
        readonly List<Car> cars = new List<Car>();
        readonly Dictionary<int, Signal> signals = new Dictionary<int, Signal>();
        readonly Dictionary<long, List<Car>> grid = new Dictionary<long, List<Car>>();
        readonly List<Transform> poolCivil = new List<Transform>(), poolPolice = new List<Transform>();
        readonly List<Transform> poolBikes = new(), poolBoards = new();
        WorldData world; WorldAssets assets; System.Random rnd = new System.Random(7);
        static readonly HashSet<string> Drivable = new HashSet<string> { "motorway", "trunk", "primary", "secondary", "tertiary", "unclassified", "residential", "living_street", "service", "motorway_link", "trunk_link", "primary_link", "secondary_link", "tertiary_link" };
        static readonly HashSet<string> MainRoads = new HashSet<string> { "motorway", "trunk", "primary", "secondary", "tertiary" };
        public int LaneCount => lanes.Count;
        public int ActiveCars { get { int n = 0; foreach (var c in cars) if (c.active) n++; return n; } }
        public int SignalCount { get { int n = 0; foreach (var s in signals.Values) if (!s.stop) n++; return n; } }
        public int Overlaps { get; private set; }
        public IEnumerable<Signal> Signals => signals.Values;

        void Awake() { Instance = this; }

        void Start()
        {
            world = WorldData.Load(); assets = WorldAssets.Instance;
            string trafficMode = System.Environment.GetEnvironmentVariable("SCALLYWAG_ROAD_TRAFFIC");
            civilianTraffic = trafficMode != "police-only";
            int fleetSize = trafficMode == "legacy" ? maxCars : Mathf.Min(maxCars, 64);
            BuildGraph();
            for (int i = 0; i < (civilianTraffic ? fleetSize : PolicePatrolCap); i++) cars.Add(new Car());
            Debug.Log($"[traffic] {lanes.Count} lanes, {SignalCount} signals, {signals.Count - SignalCount} stop-controlled nodes");
        }

        static (int, int) Key(float x, float z) => (Mathf.RoundToInt(x * 10), Mathf.RoundToInt(z * 10));

        static (int, int) LaneCell(Vector3 position) =>
            (Mathf.FloorToInt(position.x / 100f), Mathf.FloorToInt(position.z / 100f));

        void BuildGraph()
        {
            var roads = new List<RoadData>();
            var shared = new Dictionary<((int, int), int), int>();
            foreach (var r in world.roads)
            {
                if (r.tunnel || r.highway == null || !Drivable.Contains(r.highway) || r.pts == null || r.pts.Length < 4) continue;
                roads.Add(r);
                var seen = new HashSet<(int, int)>();
                for (int i = 0; i < r.pts.Length; i += 2)
                {
                    var key = Key(r.pts[i], r.pts[i + 1]);
                    if (seen.Add(key)) shared[(key, r.layer)] = shared.GetValueOrDefault((key, r.layer)) + 1;
                }
            }

            var nodes = new Dictionary<(int, int), int>();
            var nodePos = new List<Vector3>();
            int NodeOf(Vector3 pos)
            {
                var key = Key(pos.x, pos.z);
                if (nodes.TryGetValue(key, out int id)) return id;
                nodes[key] = nodePos.Count;
                nodePos.Add(pos);
                return nodePos.Count - 1;
            }
            foreach (var r in roads)
            {
                int first = 0, last = r.pts.Length / 2 - 1;
                for (int i = 1; i <= last; i++)
                {
                    if (i != last && shared[(Key(r.pts[i * 2], r.pts[i * 2 + 1]), r.layer)] < 2 && !CoastalInfrastructure.MappedJunction(r.pts[i*2],r.pts[i*2+1])) continue;
                    var pts = new Vector3[i - first + 1];
                    // The Unity converter writes all drivable road surfaces at 0.04 m.
                    // Preserve the source deck and layer separately for topology.
                    for (int j = first; j <= i; j++)
                        pts[j - first] = new Vector3(r.pts[j * 2], r.elevations!=null&&j<r.elevations.Length?r.elevations[j]:.04f, r.pts[j * 2 + 1]);
                    first = i;
                    int a = NodeOf(pts[0]), b = NodeOf(pts[pts.Length - 1]);
                    bool main = MainRoads.Contains(r.highway);
                    float laneWidth = Mathf.Clamp((r.width > 0 ? r.width : 6.6f) / Mathf.Max(1, r.lanes), 2.6f, 3.6f);
                    float speed = r.highway is "motorway" or "trunk" ? 23f : main ? 13.5f : r.highway == "service" ? 6f : 9.5f;
                    var mid = (pts[0] + pts[pts.Length - 1]) * 0.5f;
                    int zone = world.Zone(mid.x, mid.z);
                    if (r.oneway < 0) { System.Array.Reverse(pts); (a, b) = (b, a); }
                    AddLane(pts, a, b, r.oneway == 0 ? laneWidth * 0.5f : 0f, speed, main, zone, r);
                    if (r.oneway != 0) continue;
                    System.Array.Reverse(pts);
                    AddLane(pts, b, a, laneWidth * 0.5f, speed, main, zone, r);
                }
            }

            foreach (var lane in lanes)
            {
                for (float s = 0; s <= lane.length + 20f; s += 35f)
                {
                    PointAt(lane, s, out var point, out _);
                    var cell = LaneCell(point);
                    if (!laneCells.TryGetValue(cell, out var list)) laneCells[cell] = list = new List<int>();
                    if (list.Count == 0 || list[list.Count - 1] != lane.id) list.Add(lane.id);
                }
            }
            var byStart = new Dictionary<int, List<Lane>>();
            var byEnd = new Dictionary<int, List<Lane>>();
            foreach (var l in lanes)
            {
                if (!byStart.TryGetValue(l.startNode, out var exits)) byStart[l.startNode] = exits = new List<Lane>();
                if (!byEnd.TryGetValue(l.endNode, out var entries)) byEnd[l.endNode] = entries = new List<Lane>();
                exits.Add(l);
                entries.Add(l);
            }
            foreach (var l in lanes)
            {
                if (!byStart.TryGetValue(l.endNode, out var exits)) continue;
                Lane reverse = null;
                foreach (var exit in exits)
                {
                    float step = Mathf.Abs(l.deck - exit.deck);
                    // A shared coordinate is insufficient at a grade separation. Only named
                    // continuations or mapped ramps may connect different elevations.
                    bool ramp = l.road.EndsWith("_link") || exit.road.EndsWith("_link") ||
                        l.road.Length > 0 && l.road == exit.road && exits.Count <= 2;
                    if(l.surveyed||exit.surveyed) { if(Mathf.Abs(l.pts[l.pts.Length-1].y-exit.pts[0].y)>.5f)continue; }
                    else if (step > 0.5f && (!ramp || step > 7f) || step <= 0.5f && l.layer != exit.layer) continue;
                    if (exit.endNode == l.startNode) { if (exit.id != l.id) reverse = exit; continue; }
                    if (exit.id != l.id) Connect(l, exit);
                }
                if (l.next.Count == 0 && reverse != null && l.length > 12f && reverse.length > 12f) Connect(l, reverse);
            }

            if (!civilianTraffic) return;
            foreach (var pair in byEnd)
            {
                if (!byStart.TryGetValue(pair.Key, out var exits)) continue;
                var unique = new HashSet<int>();
                foreach (var l in pair.Value) unique.Add(l.startNode);
                foreach (var l in exits) unique.Add(l.endNode);
                if (unique.Count < 3 || pair.Value.Exists(l => l.speed > 20f)) continue;
                Lane major = null;
                var mainArms = new HashSet<int>();
                foreach (var l in pair.Value) if (l.main) { mainArms.Add(l.startNode); if (major == null) major = l; }
                foreach (var l in exits) if (l.main) mainArms.Add(l.endNode);
                var control = new Signal
                {
                    pos = nodePos[pair.Key],
                    offset = (float)rnd.NextDouble() * 44f,
                    stop = mainArms.Count < 3,
                    primaryHeading = major != null ? major.heading : pair.Value[0].heading
                };
                var headings = new List<float>();
                foreach (var l in pair.Value)
                {
                    if (l.next.Count == 0) continue;
                    control.lanesIn.Add(l.id);
                    if (control.stop) continue;
                    int group = headings.FindIndex(heading => Mathf.Abs(Mathf.Cos(heading - l.heading)) > 0.94f);
                    if (group < 0) { group = headings.Count; headings.Add(l.heading); }
                    control.approachPhases[l.id] = group;
                }
                control.phaseCount = headings.Count;
                if (control.phaseCount < 2) control.stop = true;
                signals[pair.Key] = control;
            }
        }

        void AddLane(Vector3[] centre, int a, int b, float offset, float speed, bool main, int zone, RoadData road)
        {
            var pts = new Vector3[centre.Length];
            for (int i = 0; i < centre.Length; i++)
            {
                var d = centre[Mathf.Min(i + 1, centre.Length - 1)] - centre[Mathf.Max(0, i - 1)];
                d.y = 0;
                d.Normalize();
                pts[i] = centre[i] + new Vector3(d.z, 0, -d.x) * offset;
            }
            var cum = new float[pts.Length];
            for (int i = 1; i < pts.Length; i++) cum[i] = cum[i - 1] + Vector3.Distance(pts[i - 1], pts[i]);
            if (cum[cum.Length - 1] < 1f) return;
            var dir = pts[pts.Length - 1] - pts[pts.Length - 2];
            lanes.Add(new Lane { id = lanes.Count, pts = pts, cum = cum, length = cum[cum.Length - 1], speed = speed,
                startNode = a, endNode = b, main = main, zone = zone, police = zone == 6, layer = road.layer, deck = road.deck, surveyed=road.elevations!=null,
                road = road.highway.EndsWith("_link") ? road.highway : road.name ?? "", heading = Mathf.Atan2(dir.x, dir.z) });
        }

        void Connect(Lane from, Lane to)
        {
            float enter = from.length - Mathf.Min(5f, from.length * 0.35f);
            float exit = Mathf.Min(5f, to.length * 0.35f);
            PointAt(from, enter, out var a, out var inDir);
            PointAt(to, exit, out var b, out var outDir);
            float reach = Mathf.Min(6f, Vector3.Distance(a, b) * 0.55f);
            var c = a + inDir * reach;
            var d = b - outDir * reach;
            var link = new Link { from = from.id, to = to.id, node = from.endNode, enter = enter, exit = exit,
                points = new Vector3[9], distances = new float[9],
                speed = Mathf.Min(Mathf.Min(from.speed, to.speed), Vector3.Dot(inDir, outDir) > 0.92f ? 13f : 5.5f) };
            for (int i = 0; i < link.points.Length; i++)
            {
                float t = i / (float)(link.points.Length - 1), k = 1 - t;
                link.points[i] = k * k * k * a + 3 * k * k * t * c + 3 * k * t * t * d + t * t * t * b;
                if (i > 0) link.distances[i] = link.distances[i - 1] + Vector3.Distance(link.points[i - 1], link.points[i]);
            }
            if (link.Length < 0.05f) return;
            from.next.Add(to.id);
            links[(from.id, to.id)] = link;
        }

        public void PointAt(Lane l, float s, out Vector3 p, out Vector3 f)
        {
            s = Mathf.Clamp(s, 0, l.length);
            int i = System.Array.BinarySearch(l.cum, s); if (i < 0) i = ~i; i = Mathf.Clamp(i, 1, l.pts.Length - 1);
            float seg = l.cum[i] - l.cum[i - 1], t = seg > 0 ? (s - l.cum[i - 1]) / seg : 0;
            p = Vector3.Lerp(l.pts[i - 1], l.pts[i], t); f = (l.pts[i] - l.pts[i - 1]).normalized;
        }

        public bool Green(Signal signal, Lane lane, out bool amber) => GreenAt(signal, lane, Time.time, out amber);

        internal static bool GreenAt(Signal signal, Lane lane, float clock, out bool amber)
        {
            amber = false;
            if (signal.stop) return false;
            int count = signal.phaseCount > 0 ? signal.phaseCount : 2;
            float time = Mathf.Repeat(clock + signal.offset, count * 22f);
            int phaseId = signal.approachPhases.TryGetValue(lane.id, out var group)
                ? group : Mathf.Abs(Mathf.Cos(lane.heading - signal.primaryHeading)) >= 0.7071068f ? 0 : 1;
            bool served = (int)(time / 22f) == phaseId;
            float phase = time % 22f;
            amber = served && phase >= 17f && phase < 20f;
            return served && phase < 17f;
        }

        public float StopLine(Lane lane) => Mathf.Max(0f, lane.length - Mathf.Min(5f, lane.length * 0.35f) - 3f);

        MirrorCity realm;

        Vector3 RoadPoint(Vector3 source) => realm ? realm.StreetPosition(source) : source;
        Vector3 RoadDirection(Vector3 direction) => realm ? MirrorCity.ReflectDirection(direction) : direction;
        void LivePointAt(Lane lane,float distance,out Vector3 point,out Vector3 forward)
        {
            PointAt(lane,distance,out point,out forward);
            point=RoadPoint(point);
            forward=RoadDirection(forward);
        }

        void Update()
        {
            var activeRealm=MirrorCity.ActiveStreet;
            if(realm!=activeRealm)
            {
                for(int i=cars.Count-1;i>=0;i--)
                {
                    var car=cars[i];
                    if(car.active)Despawn(car);
                    if(car.cab)cars.RemoveAt(i);
                }
                pursuit=null;
                realm=activeRealm;
            }
            var cam = Camera.main;
            if (!cam || lanes.Count == 0) return;
            var gb = GameBootstrap.Instance;
            var focus = gb && gb.Player ? gb.Player.transform.position : cam.transform.position;
            float frameTime = Mathf.Min(Time.deltaTime, 0.05f);
            if (frameTime <= 0f) return;
            Spawn(focus, cam);
            UpdatePursuit(gb, focus);
            foreach (var list in grid.Values) { list.Clear(); gridLists.Push(list); }
            grid.Clear();
            foreach (var c in cars)
            {
                if (!c.active) continue;
                var key = Cell(c.pos);
                if (!grid.TryGetValue(key, out var list))
                    grid[key] = list = gridLists.Count > 0 ? gridLists.Pop() : new List<Car>(4);
                list.Add(c);
            }
            var people = Pedestrians.Walkers(false);
            Vector3? playerObstacle = gb && gb.Player && !gb.Player.Frozen ? gb.Player.transform.position : null;
            int overlaps = 0;
            for (int i = 0; i < cars.Count; i++)
            {
                var c = cars[i];
                if (!c.active) continue;
                float dt = frameTime;
                if (c.route == null && !c.emergency && (c.pos - focus).sqrMagnitude > 200f * 200f)
                {
                    c.pendingTime += frameTime;
                    if (c.pendingTime < 0.075f) continue;
                    dt = Mathf.Min(c.pendingTime, 0.12f);
                }
                c.pendingTime = 0;
                var lane = lanes[c.lane];
                if (c.turn != null)
                {
                    UpdateTurn(c, people, c.cab ? null : playerObstacle, dt);
                    if (c.route == null && c.wait > 20f && (c.pos - focus).sqrMagnitude > 95f * 95f) Despawn(c);
                    continue;
                }
                if (c.parking)
                {
                    Place(c, c.pos, c.fwd, dt);
                    if (Time.time - c.parkedAt > 65f && (c.pos - focus).sqrMagnitude > 95f * 95f) Despawn(c);
                    continue;
                }
                if (c.recoveryLeft > 0f)
                {
                    Recover(c, lane, dt);
                    continue;
                }
                bool last = c.route != null && c.routeAt >= c.route.Count - 1;
                if (c.planned < 0 && !last)
                    c.planned = c.route != null ? c.route[c.routeAt + 1] : NextDestination(c, lane);
                links.TryGetValue((c.lane, c.planned), out var link);
                float stop = StopLine(lane);
                float limit = link != null ? link.enter : Mathf.Max(0f, lane.length - c.len * 0.5f);
                var profile = Game.PlayerVehicle.Profile(c.handling);
                float target = lane.speed * (c.emergency ? 1.32f : c.handling == Game.PlayerVehicle.Handling.Heavy ? 0.82f : 1f);
                if (c.handling is Game.PlayerVehicle.Handling.Bike or Game.PlayerVehicle.Handling.Board)
                    target = Mathf.Min(target, profile.top * .75f);
                float gap = Ahead(c, i, people, c.cab ? null : playerObstacle, out bool tooClose, ref overlaps);
                if (gap < 1e5f) target = Mathf.Min(target, BrakingSpeed(gap - 1.8f - c.v * 0.65f));
                if (tooClose || c.hold) target = 0;


                bool pass = false;
                if (link != null && c.s > stop - 36f && !c.hold)
                {
                    signals.TryGetValue(lane.endNode, out var signal);
                    if (signal != null && signal.stop && c.stoppedAt < 0f && c.s >= stop - 0.35f && c.v < 0.15f) c.stoppedAt = Time.time;
                    bool alreadyCommitted = junctionOwners.TryGetValue(link.node, out var owner) && owner == c;
                    bool allowed = signal == null || (signal.stop
                        ? c.stoppedAt >= 0f && Time.time - c.stoppedAt >= 0.85f && FirstArrival(c, link.node)
                        : Green(signal, lane, out bool amber) || amber && stop - c.s <= c.v * c.v / 16f + 0.3f);
                    bool priority = c.emergency || pursuit == null || !pursuit.active || pursuit == c ||
                        lanes[pursuit.lane].endNode != link.node || pursuit.lane == c.lane ||
                        StopLine(lanes[pursuit.lane]) - pursuit.s > 13f || pursuit.v < 0.2f;
                    bool clear = priority && owner == null && ExitClear(c, link);
                    bool emergencyRelease = c.emergency && !allowed && c.s >= stop - 0.45f && c.v < 0.2f &&
                        IntersectionClear(c, link);
                    pass = alreadyCommitted || ((allowed || emergencyRelease) && c.s >= stop - Mathf.Max(3f, c.v * 0.65f) &&
                        clear && TurnSupported(link, c.t));
                    if (pass) junctionOwners[link.node] = c;
                    else if (c.wait > 5f && Time.time >= c.nextRecovery && (allowed || signal == null))
                    {
                        c.nextRecovery = Time.time + 8f;
                        RecoverRoute(c, lane, link);
                    }
                    limit = pass ? link.enter : stop;
                    if (pass) target = Mathf.Min(target, link.speed);
                }
                else if (link != null) limit = stop;

                if (last && c.stopS >= 0f)
                {
                    limit = Mathf.Min(lane.length, c.stopS);
                    if (!c.hold && limit - c.s < 0.18f && c.v < 0.2f) c.arrived = true;
                }
                else if (last && lane.length - c.s < c.len * 0.5f + 0.15f) c.arrived = true;

                if (!pass) target = Mathf.Min(target, BrakingSpeed(limit - c.s));
                c.v = Mathf.MoveTowards(c.v, target, (target < c.v ? profile.brake * 0.38f : profile.accel * 0.28f) * dt);
                if (c.v < 0.07f) c.wait += dt; else c.wait = 0;
                float next = Mathf.Max(c.s, Mathf.Min(limit, c.s + c.v * dt));
                LivePointAt(lane, next, out var position, out var forward);
                if (next > c.s && !RoadStepClear(c, position, forward))
                {
                    c.v = 0f;
                    if (pass && link != null && c.s <= stop + 0.1f) junctionOwners.Remove(link.node);
                    if (c.route == null && c.wait > 2.2f && Time.time >= c.nextRecovery && c.s > 3f && c.s < stop)
                    {
                        c.nextRecovery = Time.time + 12f;
                        c.recoveryLeft = 2f;
                    }
                }
                else
                {
                    c.s = next;
                    Place(c, position, forward, dt);
                    if (c.s >= limit - 0.01f && !pass) c.v = 0f;
                    if (pass && link != null && c.s >= link.enter - 0.01f) { c.turn = link; c.turnS = 0; }
                }
                if (c.arrived && c.cab) continue;
                if (c.route == null && link == null && lane.speed <= 6f && !lane.main && c.wait > 2f &&
                    c.s >= limit - 0.15f && !c.police)
                {
                    c.parking = true;
                    c.parkedAt = Time.time;
                }
                if (c.route == null && c.wait > 18f && (c.pos - focus).sqrMagnitude > 95f * 95f) Despawn(c);
            }
            Overlaps = overlaps;
        }

        static float BrakingSpeed(float gap) => Mathf.Sqrt(2f * 7f * Mathf.Max(0f, gap));

        void UpdateTurn(Car c, List<Vector3> people, Vector3? playerObstacle, float dt)
        {
            var link = c.turn;
            c.v = Mathf.MoveTowards(c.v, link.speed, 4.5f * dt);
            float next = Mathf.Min(link.Length, c.turnS + c.v * dt);
            int i = System.Array.BinarySearch(link.distances, next);
            if (i < 0) i = ~i;
            i = Mathf.Clamp(i, 1, link.points.Length - 1);
            float delta = link.distances[i] - link.distances[i - 1];
            var position = RoadPoint(Vector3.Lerp(link.points[i - 1], link.points[i], delta > 0 ? (next - link.distances[i - 1]) / delta : 0));
            var forward = RoadDirection((link.points[i] - link.points[i - 1]).normalized);
            bool Crosses(Vector3 person) => (person - position).sqrMagnitude < 3.5f * 3.5f &&
                Vector3.Dot(person - c.pos, forward) > 0f;
            bool blocked = playerObstacle.HasValue && Crosses(playerObstacle.Value);
            foreach (var person in people) if (!blocked && Crosses(person)) { blocked = true; break; }
            if (blocked || !RoadStepClear(c, position, forward))
            {
                c.v = 0;
                c.wait += dt;
                return;
            }
            c.wait = 0;
            c.turnS = next;
            Place(c, position, forward, dt);
            if (next < link.Length - 0.01f) return;
            c.s = link.exit;
            c.previous = c.lane;
            c.lane = link.to;
            c.turn = null;
            c.planned = -1;
            c.stoppedAt = -1;
            if (c.route != null) c.routeAt++;
            junctionOwners.Remove(link.node);
        }

        bool FirstArrival(Car self, int node)
        {
            foreach (var car in cars)
                if (car != self && car.active && car.stoppedAt >= 0f && car.stoppedAt < self.stoppedAt &&
                    lanes[car.lane].endNode == node && car.planned >= 0 &&
                    links.TryGetValue((car.lane, car.planned), out var next) && ExitClear(car, next) && TurnSupported(next, car.t))
                    return false;
            return true;
        }

        bool IntersectionClear(Car self, Link link)
        {
            var center = RoadPoint(link.points[link.points.Length / 2]);
            foreach (var car in cars)
                if (car != self && car.active && Mathf.Abs(car.pos.y - center.y) < 3f &&
                    (car.pos - center).sqrMagnitude < 14f * 14f &&
                    (car.turn != null || car.v > 1.2f && Vector3.Dot(car.fwd, center - car.pos) > 0f))
                    return false;
            return true;
        }

        void RecoverRoute(Car c, Lane lane, Link blocked)
        {
            if (c.route != null)
            {
                int destination = c.route[c.route.Count - 1];
                var replacement = FindRoute(c.lane, destination, blocked.to);
                if (replacement != null && replacement.Count > 1)
                {
                    c.route = replacement;
                    c.routeAt = 0;
                    c.planned = replacement[1];
                }
                return;
            }
            foreach (int id in lane.next)
            {
                if (id == blocked.to || lanes[id].police && !c.police) continue;
                var alternative = links[(lane.id, id)];
                if (!ExitClear(c, alternative) || !TurnSupported(alternative, c.t)) continue;
                c.destinations.Clear();
                c.planned = id;
                return;
            }
        }

        void Recover(Car c, Lane lane, float dt)
        {
            float step = Mathf.Min(c.recoveryLeft, 1.3f * dt);
            float next = Mathf.Max(0, c.s - step);
            LivePointAt(lane, next, out var p, out var f);
            if (next >= c.s || !RoadStepClear(c, p, f))
            {
                c.recoveryLeft = 0;
                return;
            }
            c.s = next;
            c.recoveryLeft -= step;
            Place(c, p, f, dt);
            if (c.recoveryLeft <= 0.01f)
            {
                c.planned = -1;
                c.destinations.Clear();
            }
        }

        bool ExitClear(Car self, Link link)
        {
            var end = RoadPoint(link.points[link.points.Length - 1]);
            foreach (var car in cars)
                if (car != self && car.active && (car.pos - end).sqrMagnitude < 7f * 7f) return false;
            return true;
        }

        bool TurnSupported(Link link, Transform body)
        {
            // Short, streamed lane connectors may not cut across water or missing decks.
            for (int i = 1; i < link.points.Length; i += 2)
                if (!RoadSurface(RoadPoint(link.points[i]), out _, body)) return false;
            return true;
        }

        bool RoadSurface(Vector3 point, out float height, Transform ignore = null)
        {
            height = point.y;
            int count = Physics.RaycastNonAlloc(point + Vector3.up * 1.2f, Vector3.down, roadHits, 2.8f,
                ~(1 << 2), QueryTriggerInteraction.Ignore);
            if (count == roadHits.Length) return false;
            RaycastHit floor = default;
            float distance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = roadHits[i];
                if (hit.distance >= distance || (ignore && hit.collider.transform.IsChildOf(ignore))) continue;
                floor = hit;
                distance = hit.distance;
            }
            if (!floor.collider || floor.collider.gameObject.layer == 4 || floor.normal.y < .65f ||
                floor.collider.attachedRigidbody ||
                !floor.collider.name.StartsWith("Roads ", System.StringComparison.Ordinal) ||
                floor.point.y <= world.waterLevels.bay - .02f) return false;
            height = floor.point.y;
            return true;
        }

        bool RoadStepClear(Car c, Vector3 position, Vector3 forward)
        {
            if (!RoadSurface(position, out var height, c.t)) return false;
            var step = position - c.pos;
            float distance = step.magnitude;
            if (!c.hull || distance < 0.001f) { c.ground = height; return true; }
            var rotation = c.t.rotation;
            var centre = c.t.TransformPoint(c.hull.center);
            var half = Vector3.Scale(c.hull.size * 0.5f, c.t.lossyScale) * 0.88f;
            int count = Physics.BoxCastNonAlloc(centre, half, step / distance, obstacles, rotation, distance + 0.12f,
                ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore);
            if (count == obstacles.Length) return false;
            for (int i = 0; i < count; i++)
                if (!obstacles[i].collider.transform.IsChildOf(c.t) && obstacles[i].normal.y < 0.65f) return false;
            if (Vector3.Angle(forward, c.fwd) < 4f || forward.sqrMagnitude < 0.001f) { c.ground = height; return true; }
            Quaternion turned = Quaternion.LookRotation(forward);
            count = Physics.OverlapBoxNonAlloc(centre + step, half, occupied, turned,
                ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore);
            if (count == occupied.Length) return false;
            for (int i = 0; i < count; i++)
                if (!occupied[i].transform.IsChildOf(c.t)) return false;
            c.ground = height;
            return true;
        }

        void Place(Car c, Vector3 p, Vector3 f, float dt)
        {
            c.pos = p;
            if (!c.t || f.sqrMagnitude < 0.001f) return;
            c.fwd = Vector3.Slerp(c.fwd, f, 1 - Mathf.Exp(-12f * dt));
            float bob = Mathf.Sin(Time.time * 1.7f + c.lane) * 0.04f;

            float cruiseHeight = c.handling == Game.PlayerVehicle.Handling.Board ? .35f :
                c.handling == Game.PlayerVehicle.Handling.Bike ? .72f : hover;
            float offset = c.parking ? Mathf.Lerp(cruiseHeight, 0.07f, Mathf.Clamp01((Time.time - c.parkedAt) / 2f)) : cruiseHeight + bob;
            c.t.SetPositionAndRotation(new Vector3(p.x, c.ground + offset, p.z), Quaternion.LookRotation(c.fwd, Vector3.up));
        }

        int NextDestination(Car car, Lane lane)
        {
            if (car.destinations.Count > 0) return car.destinations.Dequeue();
            var current = lane;
            int lastNode = car.previous >= 0 ? lanes[car.previous].startNode : -1;
            int legs = 4 + rnd.Next(5);
            for (int i = 0; i < legs; i++)
            {
                int picked = -1;
                float best = -1f;
                foreach (int id in current.next)
                {
                    var candidate = lanes[id];
                    if (candidate.police && !car.police) continue;
                    float score = (float)rnd.NextDouble();
                    if (candidate.endNode == lastNode || candidate.next.Count == 0) score *= 0.15f;
                    if (candidate.id == lane.id) score *= 0.1f;
                    if (score > best) { best = score; picked = id; }
                }
                if (picked < 0) break;
                car.destinations.Enqueue(picked);
                lastNode = current.startNode;
                current = lanes[picked];
            }
            return car.destinations.Count > 0 ? car.destinations.Dequeue() : -1;
        }

        void UpdatePursuit(GameBootstrap game, Vector3 focus)
        {
            bool active = game && game.Player && Game.PlayerVehicle.Driving && Game.Police.Wanted >= 2;
            if (!active)
            {
                if (pursuit != null) { pursuit.emergency = false; pursuit.route = null; pursuit.stopS = -1; pursuit = null; }
                return;
            }
            if (pursuit == null || !pursuit.active)
            {
                float best = 105f * 105f;
                pursuit = null;
                foreach (var car in cars)
                {
                    float distance = (car.pos - focus).sqrMagnitude;
                    if (car.active && car.police && car.route == null && distance < best && distance > 18f * 18f)
                    { pursuit = car; best = distance; }
                }
                if (pursuit == null) return;
                pursuit.emergency = true;
                nextPursuitRoute = 0;
            }
            if (Time.time < nextPursuitRoute || pursuit.turn != null) return;
            nextPursuitRoute = Time.time + 3f;
            int destination = NearestLane(focus - Vector3.up * hover, out float stop);
            if (destination < 0 || destination == pursuit.lane && stop < pursuit.s) return;
            var route = Route(pursuit.lane, destination);
            if (route != null) Reroute(pursuit, route, Mathf.Max(0, stop - 5f));
        }

        static long Cell(Vector3 p) => ((long)Mathf.FloorToInt(p.x / 10f) << 32) ^ (uint)Mathf.FloorToInt(p.z / 10f);

        float Ahead(Car c, int index, List<Vector3> people, Vector3? playerObstacle, out bool tooClose, ref int overlaps)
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
                    var d = o.pos - c.pos; if (Mathf.Abs(d.y) > 3f) continue; d.y = 0; float along = Vector3.Dot(d, f), side = Vector3.Dot(d, new Vector3(f.z, 0, -f.x));
                    if (d.magnitude < 3.2f && Vector3.Dot(o.fwd, f) > -0.5f) { overlaps++; if (along > 0 || (along == 0 && cars.IndexOf(o) < index)) tooClose = true; }
                    if (along <= 0 || along > reach || Mathf.Abs(side) > 1.9f) continue;
                    if (Vector3.Dot(o.fwd, f) < -0.6f) continue;    // oncoming in the other lane
                    best = Mathf.Min(best, along - o.len);
                }
            }
            // People: pedestrians crossing and the player.
            foreach (var w in people) CheckPerson(w);
            if (playerObstacle.HasValue) CheckPerson(playerObstacle.Value);
            return best;

            void CheckPerson(Vector3 w)
            {
                var d = w - c.pos; if (Mathf.Abs(d.y) > 2.5f) return; d.y = 0; float along = Vector3.Dot(d, f), side = Vector3.Dot(d, new Vector3(f.z, 0, -f.x));
                if (along > 0 && along < reach + 3 && Mathf.Abs(side) < 2.2f) best = Mathf.Min(best, along - 1.5f);
            }
        }

        void Spawn(Vector3 focus, Camera camera)
        {
            foreach (var c in cars)
            {
                if (c.active && (c.route == null || c.emergency) && (c.pos - focus).sqrMagnitude > (simRadius + 60) * (simRadius + 60)) Despawn(c);
            }
            int budget = 4;
            int ambient = 0;
            foreach (var car in cars)
                if (car.active && !car.emergency && car.route == null) ambient++;
            int target = Mathf.CeilToInt(cars.Count * WorldTimeManager.TrafficShare);
            foreach (var c in cars)
            {
                if (c.active || budget <= 0 || ambient >= target) continue;
                budget--;
                float distance = Mathf.Lerp(65f, simRadius, Mathf.Pow((float)rnd.NextDouble(), 1.5f));
                float angle = (float)rnd.NextDouble() * Mathf.PI * 2f;
                var sourceFocus = realm ? realm.SourcePosition(focus) : focus;
                var cell = LaneCell(sourceFocus + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance);
                if (!laneCells.TryGetValue(cell, out var nearby)) continue;
                var lane = lanes[nearby[rnd.Next(nearby.Count)]];
                float s = (float)rnd.NextDouble() * lane.length;
                LivePointAt(lane, s, out var p, out var f);
                float d = (p - focus).magnitude;
                if (d > simRadius || d < 60 || s > StopLine(lane) || !RoadSurface(p, out var ground)) continue;
                if (d < 180f)
                {
                    var point = p + Vector3.up * (hover + 0.5f);
                    var pixel = camera.WorldToViewportPoint(point);
                    if (pixel.z > 0 && pixel.x > -0.1f && pixel.x < 1.1f && pixel.y > -0.1f && pixel.y < 1.1f &&
                        !Physics.Linecast(camera.transform.position, point, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore)) continue;
                }           // appear out of the player's immediate view
                bool clear = true;
                foreach (var o in cars) if (o.active && (o.pos - p).sqrMagnitude < 12 * 12) { clear = false; break; }
                if (!clear) continue;
                c.police = !civilianTraffic || lane.police || rnd.Next(7) == 0;
                c.handling = c.police ? Game.PlayerVehicle.Handling.Police : lane.zone switch
                {
                    1 => Game.PlayerVehicle.Handling.Luxury,
                    2 => Game.PlayerVehicle.Handling.Military,
                    3 => Game.PlayerVehicle.Handling.Sport,
                    4 => Game.PlayerVehicle.Handling.Luxury,
                    5 => Game.PlayerVehicle.Handling.Lowrider,
                    _ => rnd.Next(3) == 0 ? Game.PlayerVehicle.Handling.Heavy : Game.PlayerVehicle.Handling.Utility
                };
                ambient++;
                c.lane = lane.id; c.s = s; c.v = lane.speed * 0.6f; c.pos = p; c.fwd = f; c.wait = 0; c.active = true; c.pendingTime = 0; c.ground = ground; c.parking = false; c.recoveryLeft = 0; c.nextRecovery = 0; c.previous = -1;
                if (!c.police && assets && lane.deck < 2f && lane.speed < 17f)
                {
                    int choice = rnd.Next(10);
                    if (choice < 2) c.handling = Game.PlayerVehicle.Handling.Bike;
                    else if (choice == 2) c.handling = Game.PlayerVehicle.Handling.Board;
                }
                c.t = SmallPool(c.handling) != null ? TakeSmall(c) : Take(c.police, false);
                c.faction=c.police?Game.Factions.Police:rnd.Next(7)==0&&Game.Factions.Owner(lane.zone)!=Game.Factions.Police?Game.Factions.Owner(lane.zone)??Game.Factions.Civilian:Game.Factions.Civilian;
                if(c.t.TryGetComponent<RetroCoupeVisual>(out var modern))modern.ApplyFaction(c.faction);
                c.hull = c.t.GetComponent<BoxCollider>(); c.len = c.hull.size.z;
                Place(c, p, f, 1f);
            }
        }

        List<Transform> SmallPool(Game.PlayerVehicle.Handling type) => type switch
        {
            Game.PlayerVehicle.Handling.Bike => poolBikes,
            Game.PlayerVehicle.Handling.Board => poolBoards,
            _ => null
        };

        Transform TakeSmall(Car car)
        {
            var pool = SmallPool(car.handling);
            bool board = car.handling == Game.PlayerVehicle.Handling.Board;
            Transform body;
            if (pool.Count > 0)
            {
                int last = pool.Count - 1;
                body = pool[last];
                pool.RemoveAt(last);
                body.gameObject.SetActive(true);
            }
            else
            {
                body = board ? Game.HoverMotorcycle.BuildBoard(assets) :
                    Game.HoverMotorcycle.Build(Vector3.zero, Quaternion.identity, assets);
                body.SetParent(transform, false);
                body.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            }
            var catalog = Characters.CharacterCatalog.Instance;
            var id = catalog?.PickCivilianStaff(rnd);
            if (id != null)
            {
                var offset = new Vector3(0, board ? .29f : .52f, board ? 0 : -.32f);
                var facing = body.rotation * Quaternion.Euler(0, board ? 65f : 0, 0);
                car.rider = catalog.Spawn(id, body.TransformPoint(offset), facing, body);
                if (car.rider)
                {
                    foreach (var renderer in car.rider.GetComponentsInChildren<SkinnedMeshRenderer>())
                        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (car.rider.GetComponentInChildren<Animator>() is Animator anim)
                        anim.SetBool("Grounded", true);
                }
            }
            return body;
        }

        void ReleaseRider(Car car)
        {
            if (!car.rider) return;
            car.rider.SetActive(false);
            Destroy(car.rider);
            car.rider = null;
        }

        Transform Take(bool police, bool cab)
        {
            var pool = police ? poolPolice : poolCivil;
            Transform t;
            if (!cab && pool.Count > 0) { t = pool[pool.Count - 1]; pool.RemoveAt(pool.Count - 1); t.gameObject.SetActive(true);if(t.TryGetComponent<RetroCoupeVisual>(out var recycled))recycled.RejoinTraffic(); return t; }
            // A unit-scale holder whose origin is the bottom centre of the hull, with the nose along +z.
            t = new GameObject("car").transform; Bounds hull = new Bounds(new Vector3(0, 0.6f, 0), new Vector3(2, 1.2f, 4.6f));
            if (assets == null || assets.hoverCar == null) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(t, false); g.transform.localScale = hull.size; g.transform.localPosition = hull.center; }
            else
            {
                var model = (police ? RetroCoupeVisual.Create(t,"suv") : cab ? RetroCoupeVisual.Create(t,"sedan") : RetroCoupeVisual.CreateShowcase(t)) ?? Instantiate(assets.hoverCar, t).transform;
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
            if(t.TryGetComponent<RetroCoupeVisual>(out var modern)) { if(!police&&!cab)t.name="Scallywag Motors · "+modern.VehicleClass;modern.ApplyFaction(police?Game.Factions.Police:Game.Factions.Civilian,cab);return t; }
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
            if (realm && p.x > 23000) p = realm.SourcePosition(p);
            int best = -1; float bd = 1e12f; s = 0;
            foreach (var l in lanes)
            {
                if (l.police && !allowPolice) continue;
                for (int i = 1; i < l.pts.Length; i++)
                {
                    var a = l.pts[i - 1];
                    var ab = l.pts[i] - a;
                    float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                    var q = a + ab * t;
                    float height = Mathf.Min(18f, Mathf.Abs(q.y - p.y));
                    q.y = p.y;
                    float d = (q - p).sqrMagnitude + height * height * 2f;
                    if (d < bd) { bd = d; best = l.id; s = l.cum[i - 1] + ab.magnitude * t; }
                }
            }
            return best;
        }

        // Shortest lane sequence from one lane to another (Dijkstra on lane length).
        public List<int> Route(int from, int to) => FindRoute(from, to, -1);

        List<int> FindRoute(int from, int to, int bypass)
        {
            var dist = new Dictionary<int, float> { [from] = 0 }; var prev = new Dictionary<int, int>(); var open = new SortedSet<(float, int)> { (0, from) };
            while (open.Count > 0)
            {
                var (d, u) = open.Min; open.Remove(open.Min);
                if (u == to) break;
                foreach (var v in lanes[u].next)
                {
                    if (u == from && v == bypass) continue;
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
            LivePointAt(lanes[c.lane], c.s, out c.pos, out c.fwd); c.t = Take(false, cab); c.hull = c.t.GetComponent<BoxCollider>(); c.len = c.hull.size.z; c.ground = RoadSurface(c.pos, out var height) ? height : c.pos.y; Place(c, c.pos, c.fwd, 1f); cars.Add(c); return c;
        }

        public void Reroute(Car c, List<int> route, float stopS) { ReleaseJunction(c); c.route = route; c.routeAt = 0; c.stopS = stopS; c.arrived = false; if (route[0] != c.lane) { c.lane = route[0]; c.s = 0; } }
        public void Remove(Car c) { ReleaseJunction(c); c.active = false; if (c.t) Destroy(c.t.gameObject); c.t = null; cars.Remove(c); }

        void ReleaseJunction(Car c)
        {
            int node = c.turn != null ? c.turn.node : lanes[c.lane].endNode;
            if (junctionOwners.TryGetValue(node, out var owner) && owner == c) junctionOwners.Remove(node);
            c.turn = null;
            c.planned = -1;
            c.stoppedAt = -1;
            c.destinations.Clear();
        }

        void Despawn(Car c)
        {
            ReleaseJunction(c); c.active = false; c.v = 0; c.route = null; c.stopS = -1; c.emergency = false; c.arrived = false;
            ReleaseRider(c);
            if (c.t)
            {
                c.t.gameObject.SetActive(false);
                (SmallPool(c.handling) ?? (c.police ? poolPolice : poolCivil)).Add(c.t);
                c.t = null;
            }
        }

        public IEnumerable<Car> Cars() { foreach (var c in cars) if (c.active) yield return c; }
        public Car NearestCar(Vector3 p, float r) { Car best = null; float bd = r * r; foreach (var c in cars) if (c.active && c.t && !c.cab) { float d = (c.t.position - p).sqrMagnitude; if (d < bd) { bd = d; best = c; } } return best; }
        // Take a car out of the traffic simulation (the player is getting in): it keeps its body, lights and collider.
        public Transform Detach(Car c) { if (c == null) return null; ReleaseRider(c); ReleaseJunction(c); c.active = false; if (c.cab) cars.Remove(c); else { c.route = null; c.emergency = false; } var t = c.t; c.t = null; return t; }
        public bool CarsNear(Vector3 p, float r) { foreach (var c in cars) if (c.active && (c.pos - p).sqrMagnitude < r * r) return true; return false; }
        public Lane GetLane(int i) => lanes[i];
        public int LaneTotal => lanes.Count;
    }
}
