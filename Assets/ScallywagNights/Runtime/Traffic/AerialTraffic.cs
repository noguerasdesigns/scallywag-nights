// Air navigation shares geographic source coordinates with the city, but owns its graph,
// traffic reservations, vehicle bodies and pilot state independently of road traffic.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Game;
using ScallywagNights.Player;
using ScallywagNights.World;

namespace ScallywagNights.Traffic
{
    public sealed class AerialTraffic : MonoBehaviour
    {
        enum Role { Commuter, Luxury, Taxi, Cargo, Police, Security }
        sealed class Node
        {
            public int id, band, zone;
            public bool executive;
            public Vector3 at;
            public List<Node> exits;
            public Plane reserved;
        }
        sealed class Plane
        {
            public Role role;
            public Transform body;
            public Node from, to;
            public float progress, speed, wait;
            public Pad garage;
            public Queue<Node> garageRoute;
            public int parkingPhase, waypoint;
            public float parkedUntil;
        }
        sealed class Pad
        {
            public int zone;
            public Vector3 at;
            public Transform deck;
            public Node connection;
            public Megacity.Tower tower;
            public string[] shops;
            public Plane parked;
            public Plane appointment;
            public bool manualSkyport;
        }

        const int AircraftCap = 14;
        const float Radius = 330f, Separation = 13f, Clearance = 3f;
        const float PadClearance = 3.65f;
        float[] Bands => Megacity.Data?.Count > 0 ? HighBands : OriginalBands;
        static readonly float[] OriginalBands = { 52f, 76f, 100f };
        static readonly float[] HighBands = { 52f, 76f, 100f, 128f, 155f, 188f, 222f, 270f, 320f, 370f, 420f, 468f, 516f, 562f };
        static readonly HashSet<string> Major = new() { "primary", "secondary", "trunk", "tertiary", "motorway", "primary_link", "secondary_link" };
        readonly Dictionary<Vector2Int, List<Node>> graphCells = new();
        readonly Dictionary<string, Node> executiveApproaches = new();
        readonly Dictionary<(Node, Node), Plane> occupied = new();
        readonly HashSet<Node> cachedExits = new();
        readonly List<Node> expiredExits = new();
        readonly List<Plane> aircraft = new();
        readonly Stack<Plane>[] pools = { new(), new(), new(), new(), new(), new() };
        readonly List<Pad> pads = new();
        readonly Dictionary<int, int> padZones = new();
        readonly Dictionary<Vector2Int, int> roofCursor = new();
        readonly Dictionary<Vector2Int, List<BuildingInfo>> roofs = new();
        readonly List<Renderer> hidden = new();
        WorldData world;
        WorldAssets art;
        AudioSource engine;
        AudioClip engineLoop;
        Plane piloted;
        Pad departure, taxiTarget;
        readonly Queue<Node> taxiPath = new();
        Node taxiPrevious;
        float taxiWait, taxiBlocked;
        Vector3 flightVelocity;
        float yaw, viewYaw, viewPitch, pilotHealth, chaseDistance, nextSpawn, nextPads, nextEviction, tickTime, noticeAfter, nextParking;
        bool cockpit;
        public static AerialTraffic Instance { get; private set; }
        public int ActiveAircraft => aircraft.Count;
        public int LandingPads => pads.Count;
        public static bool Piloting => Instance && Instance.piloted != null;
        public string Status => $"aircraft {aircraft.Count}; corridors {corridors}; pads {pads.Count}; piloting {Piloting}";
        int corridors;
        string prompt;

        static Vector2Int Cell(Vector3 p) => new(Mathf.FloorToInt(p.x / 110f), Mathf.FloorToInt(p.z / 110f));
        static float PlanarDistance(Vector3 p, Vector3 q) => new Vector2(p.x - q.x, p.z - q.z).sqrMagnitude;
        static bool Loaded(Vector3 point) => CityStreamer.Instance && CityStreamer.Instance.HasGroundNear(point);
        static bool Clear(Vector3 from, Vector3 to, float radius)
        {
            Vector3 step = to - from;
            return (Megacity.Data == null || Megacity.Data.ClearFlight(from, to, radius)) &&
                (FloodDefenses.Data == null || FloodDefenses.Data.ClearFlight(from, to, radius)) &&
                !Physics.CheckSphere(from, radius, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) &&
                (step.sqrMagnitude < 0.001f || !Physics.SphereCast(from, radius, step.normalized, out _, step.magnitude,
                    PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore));
        }
        static bool ClearHull(Vector3 from, Vector3 to, Quaternion rotation)
        {
            var half = new Vector3(1.68f, 0.66f, 2.6f);
            var step = to - from;
            return (Megacity.Data == null || Megacity.Data.ClearFlight(from, to, 0.64f)) &&
                (FloodDefenses.Data == null || FloodDefenses.Data.ClearFlight(from, to, 0.64f)) &&
                !Physics.CheckBox(to, half, rotation, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) &&
                (step.sqrMagnitude < 0.00001f || !Physics.BoxCast(from, half, step.normalized, out _, rotation,
                    step.magnitude, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore));
        }

        static (Node, Node) Edge(Node a, Node b) => a.id < b.id ? (a, b) : (b, a);

        void Awake()
        {
            Instance = this;
            world = WorldData.Load();
            art = WorldAssets.Instance;
            BuildCorridors();
            if (world.buildings != null) foreach (var b in world.buildings)
            {
                if (b.h < 9 || b.h > 70 || b.zone < 1 || b.zone > 6) continue;
                var cell = Cell(new Vector3(b.x, 0, b.z));
                if (!roofs.TryGetValue(cell, out var list)) roofs[cell] = list = new List<BuildingInfo>();
                list.Add(b);
            }
            Debug.Log($"[air traffic] {corridors} candidate nodes; physical admission required");
        }

        void BuildCorridors()
        {
            // Two samples less than 37 m apart share a column; the original road
            // sample is retained as the column's world position.
            var columns = new Dictionary<Vector2Int, Vector3>();
            foreach (var road in world.roads)
            {
                if (road.tunnel || road.pts == null || !Major.Contains(road.highway)) continue;
                for (int i = 2; i < road.pts.Length; i += 2)
                {
                    Vector3 from = new(road.pts[i - 2], 0, road.pts[i - 1]);
                    Vector3 to = new(road.pts[i], 0, road.pts[i + 1]);
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to) / 40f));
                    for (int j = 0; j <= steps; j++)
                    {
                        var p = Vector3.Lerp(from, to, j / (float)steps);
                        columns.TryAdd(new Vector2Int(Mathf.RoundToInt(p.x / 37f), Mathf.RoundToInt(p.z / 37f)), p);
                    }
                }
            }
            foreach (var p in columns.Values)
            {
                var cell = Cell(p);
                if (!graphCells.TryGetValue(cell, out var list)) graphCells[cell] = list = new List<Node>();
                int zone = world.Zone(p.x, p.z);
                foreach (float height in Bands)
                    list.Add(new Node { id = corridors++, band = list.Count % Bands.Length, zone = zone, at = p + Vector3.up * height });
            }
        }

        List<Node> Exits(Node node)
        {
            if (node.exits != null) return node.exits;
            var cell = Cell(node.at);
            // Pick the nearest useful exit in each compass sector. Adjacent bands
            // can connect through a sloped ascent or descent without a hard altitude snap.
            var options = new Node[10];
            var distances = new float[10];
            System.Array.Fill(distances, float.PositiveInfinity);
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
            {
                if (!graphCells.TryGetValue(cell + new Vector2Int(x, z), out var neighbors)) continue;
                foreach (var next in neighbors)
                {
                    if (next == node) continue;
                    var delta = next.at - node.at;
                    float planar = delta.x * delta.x + delta.z * delta.z;
                    if (planar > 100f * 100f || Mathf.Abs(next.band - node.band) > 1) continue;
                    int slot;
                    if (node.band == next.band)
                    {
                        if (planar < 23f * 23f) continue;
                        slot = Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(delta.z, delta.x) * Mathf.Rad2Deg + 22.5f, 360) / 45f);
                    }
                    else
                    {
                        if (planar < 28f * 28f) continue;
                        slot = delta.y > 0 ? 8 : 9;
                    }
                    if (delta.sqrMagnitude >= distances[slot] ||
                        Megacity.Data != null && !Megacity.Data.ClearFlight(node.at, next.at, Clearance)) continue;
                    distances[slot] = delta.sqrMagnitude;
                    options[slot] = next;
                }
            }
            node.exits = new List<Node>(options.Length);
            foreach (var next in options) if (next != null) node.exits.Add(next);
            foreach (var executive in executiveApproaches.Values)
                if (executive.exits[0] == node) node.exits.Add(executive);
            cachedExits.Add(node);
            return node.exits;
        }

        void EvictExits(Vector3 focus)
        {
            expiredExits.Clear();
            foreach (var node in cachedExits)
                if (node.reserved == null && PlanarDistance(node.at, focus) > 510f * 510f) expiredExits.Add(node);
            foreach (var node in expiredExits) { node.exits = null; cachedExits.Remove(node); }
        }

        bool Restricted(Node n, Role role)
        {
            if (n.executive && role is not (Role.Police or Role.Security)) return true;
            if (n.zone == 6 && role != Role.Police && role != Role.Cargo) return true;
            if (world.tower == null || role is Role.Police or Role.Security) return false;
            return PlanarDistance(n.at, new Vector3(world.tower.x, 0, world.tower.z)) < 120f * 120f;
        }

        bool CanEnter(Plane plane, Node from, Node to)
        {
            if (to.reserved != null || occupied.ContainsKey(Edge(from, to)) || Restricted(to, plane.role) ||
                !Loaded(from.at) || !Loaded(to.at)) return false;
            foreach (var other in aircraft)
            {
                if (other == plane || !other.body) continue;
                if ((other.body.position - to.at).sqrMagnitude < Separation * Separation) return false;
                if (plane.role != Role.Police && Piloting && Police.Wanted >= 2 && other.role == Role.Police &&
                    other.to == from && (other.body.position - from.at).sqrMagnitude < 24f * 24f) return false;
            }
            return Clear(from.at, to.at, Clearance);
        }

        bool Assign(Plane plane, Node at, Vector3 preference)
        {
            Node best = null;
            float score = float.NegativeInfinity;
            foreach (var next in Exits(at))
            {
                float candidate = Vector3.Dot((next.at - at.at).normalized, preference) + Random.value * 0.35f;
                if (candidate <= score || !CanEnter(plane, at, next)) continue;
                score = candidate;
                best = next;
            }
            if (best == null) return false;
            ReserveLink(plane, at, best);
            return true;
        }

        void ReserveLink(Plane plane, Node at, Node best)
        {
            Release(plane);
            plane.from = at;
            plane.to = best;
            plane.progress = 0;
            plane.wait = 0;
            best.reserved = plane;
            occupied[Edge(at, best)] = plane;
        }

        void Release(Plane plane)
        {
            if (plane.to == null) return;
            if (plane.to.reserved == plane) plane.to.reserved = null;
            var key = Edge(plane.from, plane.to);
            if (occupied.TryGetValue(key, out var occupant) && occupant == plane) occupied.Remove(key);
        }

        void Update()
        {
            var gb = GameBootstrap.Instance;
            if (!gb || !gb.Player || !gb.City || !gb.City.InitialAreaReady || Story.MainMenu.Open) return;
            var focus = gb.Player.transform.position;
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            if (Time.time >= nextEviction) { nextEviction = Time.time + 3f; EvictExits(focus); }
            if (Time.time >= nextPads) { nextPads = Time.time + 1.35f; RefreshPads(focus); }
            if (piloted != null) Fly(gb.Player, dt);
            else OfferAircraft(gb.Player);

            if (Time.time >= nextSpawn)
            {
                nextSpawn = Time.time + 0.55f;
                bool emergency = Piloting && Police.Wanted >= 2 && !aircraft.Exists(p => p.role == Role.Police);
                if (aircraft.Count < AircraftCap || emergency) Spawn(focus, emergency);
            }
            tickTime += dt;
            if (tickTime < 0.04f) return;
            dt = Mathf.Min(tickTime, 0.10f);
            tickTime = 0;
            for (int i = aircraft.Count - 1; i >= 0; i--)
                if (!Advance(aircraft[i], focus, dt)) { Recycle(aircraft[i]); aircraft.RemoveAt(i); }
        }

        Role RoleFor(int zone) => zone switch
        {
            1 => Random.value < 0.65f ? Role.Luxury : Role.Security,
            2 => Random.value < 0.5f ? Role.Commuter : Role.Cargo,
            4 => Random.value < 0.5f ? Role.Luxury : Role.Taxi,
            5 => Random.value < 0.65f ? Role.Commuter : Role.Taxi,
            6 => Random.value < 0.6f ? Role.Police : Role.Cargo,
            _ => Random.value < 0.2f ? Role.Cargo : Role.Commuter
        };

        void Spawn(Vector3 focus, bool emergency)
        {
            int replace = -1;
            if (aircraft.Count >= AircraftCap)
            {
                float furthest = 180f * 180f;
                for (int i = 0; i < aircraft.Count; i++)
                {
                    var current = aircraft[i];
                    float distance = PlanarDistance(current.body.position, focus);
                    if (current.role == Role.Police || distance <= furthest) continue;
                    if (PlayerCamera.Instance && PlayerCamera.Instance.Main)
                    {
                        var view = PlayerCamera.Instance.Main.WorldToViewportPoint(current.body.position);
                        if (view.z > 0 && view.x > -0.1f && view.x < 1.1f && view.y > -0.1f && view.y < 1.1f) continue;
                    }
                    furthest = distance;
                    replace = i;
                }
                if (replace < 0) return;
            }
            var key = Cell(focus);
            for (int i = 0; i < 8; i++)
            {
                var offset = new Vector2Int(Random.Range(-2, 3), Random.Range(-2, 3));
                if (!graphCells.TryGetValue(key + offset, out var nodes)) continue;
                var node = nodes[Random.Range(0, nodes.Count)];
                float d = PlanarDistance(node.at, focus);
                if (Mathf.Abs(node.at.y - focus.y) > 150f && Random.value > 0.08f) continue;
                if (d < 105f * 105f || d > Radius * Radius || node.reserved != null ||
                    node.zone == 3 && Random.value < 0.7f ||
                    !Loaded(node.at)) continue;
                var role = emergency ? Role.Police : RoleFor(node.zone);
                if (Restricted(node, role)) continue;
                if (aircraft.Exists(p => (p.body.position - node.at).sqrMagnitude < Separation * Separation)) continue;
                var plane = Take(role);
                plane.body.position = node.at;
                if (!Assign(plane, node, (focus - node.at).normalized)) { Recycle(plane); continue; }
                plane.body.rotation = Quaternion.LookRotation(plane.to.at - node.at);
                if (replace >= 0) { Recycle(aircraft[replace]); aircraft.RemoveAt(replace); }
                aircraft.Add(plane);
                return;
            }
        }

        bool Advance(Plane plane, Vector3 focus, float dt)
        {
            if (PlanarDistance(plane.body.position, focus) > (Radius + 95f) * (Radius + 95f) ||
                !Loaded(plane.body.position)) return false;
            if (plane.parkingPhase != 0) return ManeuverAtGarage(plane, dt);
            var direction = (plane.to.at - plane.from.at).normalized;
            float length = Vector3.Distance(plane.from.at, plane.to.at);
            float speed = plane.role == Role.Police ? 24f : plane.role == Role.Cargo ? 13f : 18f;
            if (length - plane.progress < 18f) speed *= 0.63f;
            plane.speed = Mathf.MoveTowards(plane.speed, speed, dt * 10f);
            float nextS = Mathf.Min(length, plane.progress + plane.speed * dt);
            var next = plane.from.at + direction * nextS;
            if (!Clear(plane.body.position, next, Clearance) || !SeparationClear(plane, next))
            {
                plane.speed = 0;
                plane.wait += dt;
                // A moving conflict waits for separation. A blocked path is released
                // after a bounded wait, so it cannot accumulate queued aircraft.
                if (plane.wait > 2f && plane.from.reserved == null && Clear(plane.body.position, plane.from.at, Clearance))
                {
                    var reverseFrom = plane.to;
                    var reverseTo = plane.from;
                    if (reverseFrom.reserved == plane) reverseFrom.reserved = null;
                    reverseTo.reserved = plane;
                    plane.from = reverseFrom;
                    plane.to = reverseTo;
                    plane.progress = length - plane.progress;
                    plane.wait = 0;
                }
                return plane.wait < 7f;
            }
            plane.progress = nextS;
            float bank = Mathf.Clamp(Vector3.Cross(plane.body.forward, direction).y * -24f, -18f, 18f);
            plane.body.SetPositionAndRotation(next, Quaternion.Slerp(plane.body.rotation,
                Quaternion.LookRotation(direction) * Quaternion.Euler(0, 0, bank), 1f - Mathf.Exp(-5f * dt)));
            if (nextS < length - 0.02f) { plane.wait = 0; return true; }
            if (plane.garage == null && Time.time >= nextParking && plane.role is Role.Taxi or Role.Cargo)
            {
                nextParking = Time.time + 4f;
                FindGarage(plane);
            }
            if (plane.garage != null && !plane.garage.deck) CancelGarage(plane);
            if (plane.garage != null)
            {
                if (plane.to == plane.garage.connection)
                {
                    Release(plane);
                    plane.from = plane.to = null;
                    plane.parkingPhase = 1;
                    plane.waypoint = 0;
                    plane.wait = 0;
                    return true;
                }
                if (plane.garageRoute.Count > 0 && CanEnter(plane, plane.to, plane.garageRoute.Peek()))
                {
                    ReserveLink(plane, plane.to, plane.garageRoute.Dequeue());
                    return true;
                }
                plane.wait += dt;
                if (plane.wait < 5f) return true;
                CancelGarage(plane);
            }
            var bias = plane.role == Role.Police && Piloting && Police.Wanted >= 2
                ? (focus - next).normalized : direction;
            if (Assign(plane, plane.to, bias)) return true;
            plane.wait += dt;
            return plane.wait < 5f;
        }

        void FindGarage(Plane plane)
        {
            foreach (var pad in pads)
            {
                if (pad.tower == null || pad.tower.landmark || pad.parked != null || pad.appointment != null ||
                    pad == taxiTarget || (pad.connection.at - plane.body.position).sqrMagnitude > 185f * 185f) continue;
                var route = FindRoute(plane.to, pad.connection, plane.role, 95);
                if (route == null) continue;
                if (route.Count > 0) route.Dequeue(); // first node is the aircraft's current endpoint
                plane.garage = pad;
                plane.garageRoute = route;
                pad.appointment = plane;
                return;
            }
        }

        Queue<Node> FindRoute(Node start, Node goal, Role role, int budget)
        {
            var previous = new Dictionary<Node, Node> { [start] = null };
            var frontier = new Queue<Node>();
            frontier.Enqueue(start);
            while (frontier.Count > 0 && previous.Count < budget && !previous.ContainsKey(goal))
            {
                var node = frontier.Dequeue();
                foreach (var exit in Exits(node))
                {
                    if (previous.ContainsKey(exit) || Restricted(exit, role) || !Loaded(exit.at) ||
                        !Clear(node.at, exit.at, Clearance)) continue;
                    previous.Add(exit, node);
                    frontier.Enqueue(exit);
                }
            }
            if (!previous.ContainsKey(goal)) return null;
            var traced = new Stack<Node>();
            for (var node = goal; node != null; node = previous[node]) traced.Push(node);
            return new Queue<Node>(traced);
        }

        bool ManeuverAtGarage(Plane plane, float dt)
        {
            var garage = plane.garage;
            if (garage == null || !garage.deck) return false;
            if (plane.parkingPhase == 2)
            {
                if (Time.time < plane.parkedUntil) return true;
                plane.parkingPhase = 3;
                plane.waypoint = 0;
            }
            var inside = garage.at + Vector3.up * 2f;
            var mouth = garage.tower.GarageMouth + Vector3.up * 2f;
            var approach = PadApproach(garage);
            bool inbound = plane.parkingPhase == 1;
            Vector3 target = inbound ? plane.waypoint == 0 ? approach : plane.waypoint == 1 ? mouth : inside
                : plane.waypoint == 0 ? mouth : plane.waypoint == 1 ? approach : garage.connection.at;
            Vector3 next = Vector3.MoveTowards(plane.body.position, target, (plane.waypoint == 2 && inbound ? 4f : 8f) * dt);
            Quaternion facing = garage.tower.Rotation;
            if (!Loaded(next) || !ClearHull(plane.body.position, next, facing) || !SeparationClear(plane, next))
            {
                plane.wait += dt;
                return plane.wait < 9f;
            }
            plane.body.SetPositionAndRotation(next, Quaternion.Slerp(plane.body.rotation, facing, 1f - Mathf.Exp(-4f * dt)));
            if ((next - target).sqrMagnitude > 0.005f) { plane.wait = 0; return true; }
            if (plane.waypoint < 2) { plane.wait = 0; plane.waypoint++; return true; }
            if (inbound)
            {
                plane.parkingPhase = 2;
                plane.parkedUntil = Time.time + 7f;
                return true;
            }
            if (!Assign(plane, garage.connection, facing * Vector3.forward * -1f))
            {
                plane.wait += dt;
                return plane.wait < 7f;
            }
            CancelGarage(plane);
            return true;
        }

        static void CancelGarage(Plane plane)
        {
            if (plane.garage != null && plane.garage.appointment == plane) plane.garage.appointment = null;
            plane.garage = null;
            plane.garageRoute = null;
            plane.parkingPhase = plane.waypoint = 0;
        }

        bool SeparationClear(Plane plane, Vector3 next)
        {
            foreach (var other in aircraft)
            {
                if (other == plane) continue;
                Vector3 offset = other.body.position - plane.body.position;
                if ((next - other.body.position).sqrMagnitude < Separation * Separation &&
                    Vector3.Dot(offset, next - plane.body.position) > 0) return false;
            }
            return piloted == null || piloted == plane || (piloted.body.position - next).sqrMagnitude >= Separation * Separation;
        }

        Plane Take(Role role)
        {
            var pool = pools[(int)role];
            if (pool.Count > 0)
            {
                var cached = pool.Pop();
                cached.body.gameObject.SetActive(true);
                return cached;
            }
            var holder = new GameObject(role + " air vehicle").transform;
            holder.SetParent(transform, false);
            if (art && art.hoverCar)
            {
                string kind=role==Role.Cargo?"van":role==Role.Luxury||role==Role.Security?"executive":role==Role.Police?"suv":role==Role.Taxi?"sedan":"coupe";
                var body = RetroCoupeVisual.Create(holder,kind,true)??Instantiate(art.hoverCar, holder).transform;
                bool modern=holder.GetComponent<RetroCoupeVisual>();
                if(!modern)body.localScale = role == Role.Cargo ? new Vector3(1.25f, 1.15f, 1.35f) : Vector3.one * 0.91f;
                foreach (var collider in body.GetComponentsInChildren<Collider>()) collider.enabled = false;
                foreach (var renderer in body.GetComponentsInChildren<Renderer>())
                {
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if(modern)continue;
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        string id = materials[i] ? materials[i].name.ToUpperInvariant() : "";
                        if (id.Contains("GLASS") || id.Contains("WINDOW")) materials[i] = art.glassOpaque;
                        else if (id.Contains("BODY") || id.Contains("PAINT")) materials[i] = Livery(role);
                        if (materials[i]) materials[i] = TrafficSystem.TwoSided(materials[i]);
                    }
                    renderer.sharedMaterials = materials;
                }
                var renderers = body.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    var bounds = renderers[0].bounds;
                    foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    body.position += holder.position - bounds.center;
                }
            }
            else Part(holder, "Hull", Vector3.zero, new Vector3(2.2f, 1.3f, 4.4f), art ? art.metalDark : null);
            if(!holder.GetComponent<RetroCoupeVisual>())for (int side = -1; side <= 1; side += 2)
            {
                Part(holder, "Lift nacelle", new Vector3(side * 1.25f, -0.18f, -0.36f),
                    new Vector3(0.48f, 0.36f, role == Role.Cargo ? 3.0f : 2.25f), art ? art.metalDark : null);
                Part(holder, "Air navigation lamp", new Vector3(side * 1.47f, -0.3f, -0.5f),
                    new Vector3(0.15f, 0.10f, 0.58f), art ? side < 0 ? art.signalRed : art.signalGreen : null);
            }
            if(!holder.GetComponent<RetroCoupeVisual>())Part(holder, "Rear propulsion", new Vector3(0, -0.35f, -1.55f),
                new Vector3(0.85f, 0.16f, 0.36f), art ? art.hoverGlow : null);
            if(holder.TryGetComponent<RetroCoupeVisual>(out var visual))visual.ApplyFaction(role==Role.Police?Factions.Police:role==Role.Security?Factions.Scallywags:Factions.Civilian,role==Role.Taxi);
            return new Plane { role = role, body = holder };
        }

        Material Livery(Role role)
        {
            if (role == Role.Police) return art.policeLivery;
            if (role == Role.Taxi) return art.cabLivery;
            if (art.carLiveries == null || art.carLiveries.Length == 0) return art.metalDark;
            return art.carLiveries[(int)role % art.carLiveries.Length];
        }

        static void Part(Transform parent, string name, Vector3 at, Vector3 scale, Material material)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = at;
            child.transform.localScale = scale;
            var assets = WorldAssets.Instance;
            if (!assets || !assets.cube || !material) return;
            child.AddComponent<MeshFilter>().sharedMesh = assets.cube;
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Recycle(Plane plane)
        {
            CancelGarage(plane);
            Release(plane);
            plane.from = plane.to = null;
            plane.progress = plane.speed = plane.wait = 0;
            plane.body.gameObject.SetActive(false);
            pools[(int)plane.role].Push(plane);
        }

        void RefreshPads(Vector3 focus)
        {
            for (int i = pads.Count - 1; i >= 0; i--)
            {
                var pad = pads[i];
                if (pad == departure || pad == taxiTarget || PlanarDistance(focus, pad.at) < 455f * 455f) continue;
                if (pad.parked != null) Recycle(pad.parked);
                Destroy(pad.deck.gameObject);
                if (pad.tower == null && !pad.manualSkyport) padZones[pad.zone]--;
                else if (Stores.Instance && pad.shops != null)
                    foreach (var shop in pad.shops) Stores.Instance.RemoveElevated(shop);
                pads.RemoveAt(i);
            }
            RefreshSkyportPads(focus);
            RefreshCommerce(focus);
            var key = Cell(focus);
            int budget = 38;
            for (int x = -2; x <= 2 && budget > 0; x++) for (int z = -2; z <= 2 && budget > 0; z++)
            {
                var cell = key + new Vector2Int(x, z);
                if (!roofs.TryGetValue(cell, out var list) || list.Count == 0) continue;
                int cursor = roofCursor.GetValueOrDefault(cell);
                for (int attempt = 0; attempt < Mathf.Min(6, list.Count) && budget > 0; attempt++)
                {
                    var candidate = list[cursor++ % list.Count];
                    if (padZones.GetValueOrDefault(candidate.zone) >= 2) continue;
                    var estimate = new Vector3(candidate.x, candidate.h, candidate.z);
                    if (PlanarDistance(estimate, focus) > 270f * 270f || !Loaded(estimate) || TooNearPad(estimate)) continue;
                    budget--;
                    if (Roof(estimate, out var point)) CreatePad(point, candidate.zone);
                }
                roofCursor[cell] = cursor % list.Count;
            }

            // Ground terminals use clear existing land well away from sidewalks, road
            // colliders and props. Keep one reachable terminal even if every nearby roof fails.
            int zone = world.Zone(focus.x, focus.z);
            if (zone < 1 || padZones.GetValueOrDefault(zone) >= 2) return;
            for (int i = 0; i < 14; i++)
            {
                float angle = Random.value * Mathf.PI * 2f;
                var estimate = new Vector3(focus.x, 0, focus.z) +
                    new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * Random.Range(35f, 175f);
                if (world.Zone(estimate.x, estimate.z) != zone || TooNearPad(estimate) || !Loaded(estimate) ||
                    !TerminalSurface(estimate, out var point)) continue;
                if (CreatePad(point, zone)) break;
            }
        }

        void RefreshSkyportPads(Vector3 focus)
        {
            for (int index = 0; index < 2; index++)
            {
                if (!SkyportTower.TryLandingPad(index, out var point) ||
                    PlanarDistance(focus, point) > 320f * 320f || !Loaded(point) ||
                    pads.Exists(pad => pad.manualSkyport && PlanarDistance(pad.at, point) < 1f)) continue;
                var marker = new GameObject("Skyport aircraft pad").transform;
                marker.SetParent(transform, false);
                marker.position = point;
                pads.Add(new Pad { at = point, deck = marker, manualSkyport = true });
            }
        }

        bool TooNearPad(Vector3 at)
        {
            foreach (var pad in pads) if (PlanarDistance(pad.at, at) < 65f * 65f) return true;
            return false;
        }

        bool TerminalSurface(Vector3 estimate, out Vector3 point)
        {
            point = estimate;
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
            {
                var sample = estimate + new Vector3(x * 4.3f, 1.2f, z * 4.3f);
                if (!Physics.Raycast(sample, Vector3.down, out var floor, 1.6f, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) ||
                    !floor.collider.name.StartsWith("Land ", System.StringComparison.Ordinal) || floor.normal.y < 0.95f) return false;
                if (x == 0 && z == 0) point = floor.point;
            }
            if (Physics.CheckBox(point + Vector3.up * 1.6f, new Vector3(4.2f, 1.5f, 4.2f),
                    Quaternion.identity, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            foreach (var pedestrian in Pedestrians.Walkers(false))
                if ((pedestrian - point).sqrMagnitude < 9f * 9f) return false;
            return true;
        }

        bool CreatePad(Vector3 point, int zone, Megacity.Tower tower = null)
        {
            Role role = tower != null && tower.landmark ? Role.Security : zone == 6 ? Role.Police : zone == 1 ? Role.Luxury : Role.Taxi;
            var connection = PadConnection(point, role, tower);
            if (connection == null) return false;
            var deck = new GameObject(tower == null ? "Air landing pad" : "Interior aircraft parking").transform;
            deck.SetParent(transform, false);
            deck.position = point;
            if (art)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Part(deck, "Pad edge", new Vector3(side * 3.5f, 0.024f, 0), new Vector3(0.13f, 0.03f, 7f), art.neonCyan);
                    Part(deck, "Pad edge", new Vector3(0, 0.024f, side * 3.5f), new Vector3(7f, 0.03f, 0.13f), art.neonCyan);
                    Part(deck, "Pad center", new Vector3(side * 0.8f, 0.025f, 0), new Vector3(0.19f, 0.03f, 2.35f), art.signalAmber);
                }
                Part(deck, "Pad center", Vector3.up * 0.025f, new Vector3(1.6f, 0.03f, 0.19f), art.signalAmber);
            }
            var pad = new Pad { zone = zone, at = point, deck = deck, connection = connection, tower = tower };
            if (tower != null)
            {
                if (tower.id != "scallywag-playground" && tower.id != SkyCity.PortId) RegisterShops(pad);
                pads.Add(pad);
                return true;
            }
            int count = padZones.GetValueOrDefault(zone);
            if (count == 0)
            {
                pad.parked = Take(role);
                pad.parked.body.SetPositionAndRotation(point + Vector3.up * 2f, Quaternion.identity);
            }
            pads.Add(pad);
            padZones[zone] = count + 1;
            return true;
        }

        void RefreshCommerce(Vector3 focus)
        {
            if (Megacity.Data == null || !Stores.Instance) return;
            var privateGarage = TwinTowers.Instance ? TwinTowers.Instance.PlaygroundGarage : null;
            if (privateGarage != null && TryCommercialPad(privateGarage, focus)) return;
            if (SkyCity.Port != null && TryCommercialPad(SkyCity.Port, focus)) return;
            foreach (var tower in Megacity.Data.Commerce)
                if (TryCommercialPad(tower, focus)) return;
        }

        bool TryCommercialPad(Megacity.Tower tower, Vector3 focus)
        {
                if (PlanarDistance(tower.Dock, focus) > 320f * 320f || !Loaded(tower.Dock) ||
                    pads.Exists(p => p.tower == tower)) return false;
                // Prove the actual deck supports the docking point before announcing a business.
                if (!Physics.Raycast(tower.Dock + Vector3.up, Vector3.down, out var floor, 1.3f,
                    PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) ||
                    !floor.collider.name.StartsWith(tower.id == "scallywag-playground" ? "Playground garage floor" :
                        "Tower · " + tower.id, System.StringComparison.Ordinal)) return false;
                return CreatePad(floor.point, tower.zone, tower);
        }

        void RegisterShops(Pad pad)
        {
            var tower = pad.tower;
            var forward = tower.Rotation * Vector3.forward;
            var right = tower.Rotation * Vector3.right;
            var primary = tower.commerce == 1 ? "cafeteria" : tower.commerce == 2 ? "restaurant" : "bar";
            string primaryName = tower.commerce == 1 ? "Cloudline Cafe" :
                tower.commerce == 2 ? "High Table Restaurant" : "Crown Lantern Lounge";
            pad.shops = new string[tower.HasGallery ? 3 : 2];
            for (int i = 0; i < pad.shops.Length; i++)
            {
                bool upper = i == 2;
                var entry = upper ? -forward : forward;
                var position = upper
                    ? tower.Deck + right * 6.2f + forward * 6.25f + Vector3.up * Megacity.Tower.GalleryRise
                    : tower.Deck + right * (i == 0 ? -5.4f : 5.4f) + forward * 2f;
                var store = new StoreData
                {
                    id = $"sky/{tower.id}/{i}", buildingId = tower.id,
                    name = tower.landmark ? (i == 0 ? "Scallywag Executive Services" : "Scallywag Technology Office")
                        : upper ? "Upper Gallery Lounge" : i == 0 ? primaryName : "Sky Exchange",
                    category = tower.landmark ? (i == 0 ? "clinic" : "electronics") :
                        upper ? "bar" : i == 0 ? primary : "convenience", width = 8.4f, depth = 7.7f, height = 3.6f,
                    inward = new[] { entry.x, entry.z }, u = new[] { right.x, right.z },
                    origin = new[] { position.x, position.z }, seed = tower.seed + i, zone = tower.zone
                };
                Stores.Instance.RegisterElevated(store, position.y);
                pad.shops[i] = store.id;
            }
        }

        Node PadConnection(Vector3 at, Role role, Megacity.Tower tower = null)
        {
            Node best = null;
            float nearest = 95f * 95f;
            var mouth = tower == null ? at : tower.GarageMouth;
            var approach = Approach(mouth);
            if (!Clear(mouth + Vector3.up * (PadClearance + 0.08f), approach, PadClearance)) return null;
            if (tower != null && (!Loaded(mouth) ||
                !ClearHull(at + Vector3.up * 2f, mouth + Vector3.up * 2f, tower.Rotation))) return null;
            var cell = Cell(mouth);
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
            {
                if (!graphCells.TryGetValue(cell + new Vector2Int(x, z), out var list)) continue;
                foreach (var node in list)
                {
                    float distance = (node.at - approach).sqrMagnitude;
                    if (distance >= nearest || Mathf.Abs(node.at.y - approach.y) > 28f ||
                        Exits(node).Count == 0 || Restricted(node, role) || !Loaded(node.at)) continue;
                    if (!Clear(approach, node.at, PadClearance)) continue;
                    if (tower != null && !Exits(node).Exists(exit => Loaded(exit.at) && !Restricted(exit, role) &&
                        Clear(node.at, exit.at, Clearance))) continue;
                    best = node;
                    nearest = distance;
                }
            }
            if (best == null && tower != null && tower.landmark) return ExecutiveConnector(tower, approach, role);
            return best;
        }

        Node ExecutiveConnector(Megacity.Tower tower, Vector3 approach, Role role)
        {
            if (executiveApproaches.TryGetValue(tower.id, out var known))
                return Loaded(known.at) && Clear(approach, known.at, PadClearance) ? known : null;
            // The existing riverway has no road-derived nodes next to the VIP doors.
            // Use a dedicated vertical lead and connect it only above verified clearance.
            var lead = new Vector3(approach.x, Mathf.Max(567f, approach.y + 9f), approach.z);
            if (lead.y > 582f || !Loaded(lead) || !Clear(approach, lead, PadClearance)) return null;
            var key = Cell(lead);
            Node best = null;
            float distance = 155f * 155f;
            for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++)
            {
                if (!graphCells.TryGetValue(key + new Vector2Int(x, z), out var nodes)) continue;
                foreach (var n in nodes)
                {
                    float gap = (lead - n.at).sqrMagnitude;
                    if (gap >= distance || n.at.y < 515f || n.executive || Restricted(n, role) ||
                        !Loaded(n.at) || !Clear(lead, n.at, PadClearance) ||
                        !Exits(n).Exists(e => Loaded(e.at) && Clear(n.at, e.at, Clearance))) continue;
                    distance = gap;
                    best = n;
                }
            }
            if (best == null) return null;
            var node = new Node { id = corridors++, zone = 1, band = Bands.Length - 1, executive = true,
                at = lead, exits = new List<Node> { best } };
            Exits(best).Add(node);
            executiveApproaches.Add(tower.id, node);
            return node;
        }

        bool Roof(Vector3 estimate, out Vector3 point)
        {
            point = default;
            var focus = GameBootstrap.Instance.Player.transform.position;
            if ((estimate - focus).sqrMagnitude < 18f * 18f ||
                !Physics.Raycast(estimate + Vector3.up * 5f, Vector3.down, out var hit, 11f, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) ||
                hit.normal.y < 0.9f || !hit.collider.name.StartsWith("Roofs ", System.StringComparison.Ordinal)) return false;
            point = hit.point;
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
            {
                var sample = point + new Vector3(x * 3.6f, 0, z * 3.6f);
                if (!Physics.Raycast(sample + Vector3.up, Vector3.down, out var neighbor, 1.25f, PlayerCamera.WorldMask,
                    QueryTriggerInteraction.Ignore) || neighbor.collider != hit.collider || Mathf.Abs(neighbor.point.y - point.y) > 0.15f) return false;
            }
            return Clear(point + Vector3.up * 3.05f, point + Vector3.up * 13f, Clearance);
        }

        void OfferAircraft(PlayerController player)
        {
            if (player.Frozen || player.InputLocked || PlayerVehicle.Driving || Story.Cinematics.Playing || Story.Dialogue.Active)
            {
                SetPrompt(null);
                return;
            }
            foreach (var pad in pads)
            {
                if (pad.parked == null || !AllowedAt(pad, player) ||
                    (player.transform.position - pad.at).sqrMagnitude > 4.7f * 4.7f) continue;
                SetPrompt("F / D-pad Right · Board aircraft");
                if (GameInput.Vehicle.WasPressedThisFrame()) Board(player, pad);
                return;
            }
            SetPrompt(null);
        }

        static bool AllowedAt(Pad pad, PlayerController player) =>
            pad.tower == null || !pad.tower.landmark || Factions.Allied(player.GetComponent<Actor>().faction, Factions.Scallywags);

        void SetPrompt(string next)
        {
            if (prompt != null && GameState.Prompt == prompt) GameState.Prompt = "";
            if (next != null && string.IsNullOrEmpty(GameState.Prompt)) GameState.Prompt = next;
            prompt = next;
        }

        void Board(PlayerController player, Pad pad)
        {
            piloted = pad.parked;
            departure = pad;
            pad.parked = null;
            var body = piloted.body;
            flightVelocity = Vector3.zero;
            yaw = body.eulerAngles.y;
            viewYaw = 0;
            viewPitch = 12f;
            chaseDistance = 8f;
            pilotHealth = 100f;
            cockpit = false;
            player.Frozen = true;
            player.GetComponent<CharacterController>().enabled = false;
            foreach (var renderer in player.GetComponentsInChildren<Renderer>())
                if (renderer.enabled) { renderer.enabled = false; hidden.Add(renderer); }
            PlayerCamera.Instance.Override = true;
            StartEngine();
            SetPrompt(null);
            GameState.ShowBanner(piloted.role == Role.Taxi
                ? "AIR TAXI · E / Y starts autopilot from the pad"
                : "AIRCRAFT · Space / A ascend · Ctrl / B descend · V / stick click view", 5f);
        }

        void Fly(PlayerController player, float dt)
        {
            var body = piloted.body;
            bool input = !player.LookLocked && Cursor.lockState == CursorLockMode.Locked;
            var move = input ? GameInput.Move.ReadValue<Vector2>() : Vector2.zero;
            float lift = input ? (GameInput.Jump.IsPressed() ? 1f : 0f) -
                (GameInput.Descend.IsPressed() || GameInput.Crouch.IsPressed() ? 1f : 0f) : 0f;
            if (input && GameInput.ToggleView.WasPressedThisFrame()) cockpit = !cockpit;
            yaw = Mathf.Repeat(yaw + move.x * 70f * dt, 360f);
            var facing = Quaternion.Euler(0, yaw, 0);
            var desired = facing * Vector3.forward * (move.y >= 0 ? 31f : 12f) * move.y + Vector3.up * lift * 12f;
            if (input && piloted.role == Role.Taxi && GameInput.Interact.WasPressedThisFrame())
            {
                if (taxiTarget != null) StopTaxi();
                else StartTaxi();
            }
            if (taxiTarget != null)
            {
                desired = TaxiVelocity(body, dt);
                facing = Quaternion.Euler(0, yaw, 0);
            }
            // Slow a straight-in approach to a clear interior stand. Reverse thrust
            // and a deliberate turn still let the player leave under their own control.
            foreach (var pad in pads)
            {
                if (pad.tower == null || pad.parked != null) continue;
                Vector3 offset = Quaternion.Inverse(pad.tower.Rotation) * (body.position - pad.at);
                if (Mathf.Abs(offset.x) > 2.2f || offset.y < 1.4f || offset.y > 3.6f ||
                    offset.z > 0.2f || offset.z < -13f) continue;
                Vector3 inward = pad.tower.Rotation * Vector3.forward;
                float forwardSpeed = Vector3.Dot(desired, inward);
                if (forwardSpeed <= 0f) continue;
                float limit = Mathf.Min(10f, Mathf.Sqrt(2f * 12f * Mathf.Max(0f, -offset.z - 0.14f)));
                desired -= inward * Mathf.Max(0f, forwardSpeed - limit);
                break;
            }
            if (pilotHealth <= 0f) { StopTaxi(); desired *= 0.35f; }
            flightVelocity = Vector3.MoveTowards(flightVelocity, desired, dt * 16f);
            if (engine)
            {
                engine.pitch = 0.86f + Mathf.Clamp01(flightVelocity.magnitude / 34f) * 0.42f;
                engine.volume = (0.12f + Mathf.Clamp01(flightVelocity.magnitude / 24f) * 0.12f) * GameState.Volume;
            }
            var next = body.position + flightVelocity * dt;
            if (lift <= 0f && flightVelocity.y < 0f)
            {
                foreach (var pad in pads)
                {
                    if (pad.parked != null || PlanarDistance(next, pad.at) > Mathf.Pow(pad.manualSkyport ? 3f : 1.35f, 2) ||
                        body.position.y < pad.at.y + 1.95f || next.y > pad.at.y + 2f) continue;
                    next.y = pad.at.y + 2f;
                    flightVelocity.y = 0;
                    break;
                }
            }
            next.y = Mathf.Min(next.y, Megacity.Data?.Empire != null ? 585f : Megacity.Data?.Count > 0 ? 445f : 150f);
            if (Loaded(next) && ClearHull(body.position, next, facing) &&
                !aircraft.Exists(p => (p.body.position - next).sqrMagnitude < 5f * 5f))
            {
                body.position = next;
                taxiBlocked = Mathf.Max(0, taxiBlocked - dt * 0.33f);
            }
            else if ((next - body.position).sqrMagnitude > 0.0001f)
            {
                if (taxiTarget != null)
                {
                    taxiBlocked += dt;
                    if (taxiBlocked > 5f)
                    {
                        StopTaxi();
                        GameState.ShowBanner("TAXI AUTOPILOT · Path blocked, manual control", 3f);
                    }
                }
                pilotHealth = Mathf.Max(0, pilotHealth - Mathf.Max(0f, flightVelocity.magnitude - 4f) * 2f);
                flightVelocity = Vector3.zero;
                if (Time.time >= noticeAfter)
                {
                    noticeAfter = Time.time + 2f;
                    GameState.ShowBanner(pilotHealth <= 0 ? "AIRCRAFT DAMAGED · Reduced power" : $"FLIGHT PATH BLOCKED · Hull {pilotHealth:F0}%", 2f);
                }
            }
            body.rotation = Quaternion.Slerp(body.rotation, facing * Quaternion.Euler(move.y * 7f, 0, -move.x * 13f),
                1 - Mathf.Exp(-7f * dt));
            player.transform.SetPositionAndRotation(body.position, facing);
            int zone = world.Zone(body.position.x, body.position.z);
            bool port = zone == 6 && piloted.role != Role.Police && piloted.role != Role.Cargo;
            bool corporate = world.tower != null && piloted.role != Role.Security && piloted.role != Role.Police &&
                PlanarDistance(body.position, new Vector3(world.tower.x, 0, world.tower.z)) < 120f * 120f;
            if ((port || corporate) && Time.time >= noticeAfter)
            {
                noticeAfter = Time.time + 5f;
                GameState.ShowBanner(port ? "RESTRICTED · PORT AIRSPACE" : "RESTRICTED · SCALLYWAG INDUSTRIES AIRSPACE", 3f);
                if (port) Police.Investigate(body.position);
            }
            Pad landing = null;
            foreach (var pad in pads)
                if (pad.parked == null && pad.appointment == null && AllowedAt(pad, player) && PlanarDistance(body.position, pad.at) < Mathf.Pow(pad.manualSkyport ? 3f : 1.3f, 2) &&
                    body.position.y - pad.at.y < 3.6f && body.position.y >= pad.at.y + 1.5f &&
                    flightVelocity.magnitude < 3f) { landing = pad; break; }
            if (landing != null && ((input && GameInput.Vehicle.WasPressedThisFrame()) ||
                (taxiTarget == landing && taxiPath.Count == 0)))
            {
                Land(player, landing);
                return;
            }
            float distance = float.PositiveInfinity;
            Pad nearest = null;
            foreach (var pad in pads)
            {
                if (pad.parked != null) continue;
                float gap = Vector3.Distance(body.position, pad.at);
                if (gap >= distance) continue;
                distance = gap;
                nearest = pad;
            }
            SetPrompt(landing != null ? (landing.tower != null ? "F / D-pad Right · Park and exit" : "F / D-pad Right · Land and exit")
                : float.IsInfinity(distance) ? "Approach a landing pad to exit"
                : $"{(nearest.tower != null ? "SKY GARAGE" : "LANDING PAD")} · {distance:F0} m");
            FlightCamera(body, input, dt);
        }

        static Vector3 Approach(Vector3 point) => new(point.x, Mathf.Max(42f, point.y + 13f), point.z);
        static Vector3 PadApproach(Pad pad) => Approach(pad.tower == null ? pad.at : pad.tower.GarageMouth);

        void StartTaxi()
        {
            if (departure == null || PlanarDistance(piloted.body.position, departure.at) > 4f * 4f ||
                piloted.body.position.y - departure.at.y > 4f)
            {
                GameState.ShowBanner("TAXI AUTOPILOT · Start from the departure pad", 3f);
                return;
            }
            var origin = departure.connection;
            if (origin == null)
            {
                GameState.ShowBanner("SKYPORT · Use manual flight from this pad", 3f);
                return;
            }
            var destinations = new List<Pad>(pads);
            destinations.Sort((a, b) =>
            {
                int commercial = (b.tower != null).CompareTo(a.tower != null);
                return commercial != 0 ? commercial : PlanarDistance(a.at, departure.at).CompareTo(PlanarDistance(b.at, departure.at));
            });
            foreach (var destination in destinations)
            {
                if (destination.connection == null || destination == departure || destination.parked != null || destination.appointment != null || destination.zone == 6 ||
                    destination.tower != null && destination.tower.landmark) continue;
                var legs = FindRoute(origin, destination.connection, Role.Taxi, 180);
                if (legs == null) continue;
                if (departure.tower != null)
                    taxiPath.Enqueue(new Node { id = -4, at = departure.tower.GarageMouth + Vector3.up * 2f });
                taxiPath.Enqueue(new Node { id = -1, at = PadApproach(departure) });
                while (legs.Count > 0) taxiPath.Enqueue(legs.Dequeue());
                taxiPath.Enqueue(new Node { id = -2, at = PadApproach(destination) });
                if (destination.tower != null)
                    taxiPath.Enqueue(new Node { id = -5, at = destination.tower.GarageMouth + Vector3.up * 2f });
                taxiPath.Enqueue(new Node { id = -3, at = destination.at + Vector3.up * 2f });
                taxiTarget = destination;
                taxiWait = taxiBlocked = 0;
                GameState.ShowBanner("TAXI AUTOPILOT · E / Y cancels", 3f);
                return;
            }
            GameState.ShowBanner("TAXI AUTOPILOT · No clear station route", 3f);
        }

        Vector3 TaxiVelocity(Transform body, float dt)
        {
            if (taxiPath.Count == 0) return Vector3.zero;
            var next = taxiPath.Peek();
            var delta = next.at - body.position;
            float tolerance = next.id is -1 or -2 or -4 or -5 ? 0.18f : 0.65f;
            if (delta.sqrMagnitude < tolerance * tolerance)
            {
                Release(piloted);
                piloted.from = piloted.to = null;
                taxiPrevious = taxiPath.Dequeue();
                taxiWait = taxiBlocked = 0;
                return Vector3.zero;
            }
            if (taxiPrevious != null && taxiPrevious.id >= 0 && next.id >= 0 && piloted.to != next)
            {
                if (!CanEnter(piloted, taxiPrevious, next))
                {
                    taxiWait += dt;
                    if (taxiWait > 8f)
                    {
                        StopTaxi();
                        GameState.ShowBanner("TAXI AUTOPILOT · Traffic hold, manual control", 3f);
                    }
                    return Vector3.zero;
                }
                piloted.from = taxiPrevious;
                piloted.to = next;
                next.reserved = piloted;
                occupied[Edge(taxiPrevious, next)] = piloted;
            }
            var planar = new Vector2(delta.x, delta.z);
            if (planar.sqrMagnitude > 0.25f)
                yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(planar.x, planar.y) * Mathf.Rad2Deg, 100f * dt);
            return delta.normalized * Mathf.Min(14f, delta.magnitude * 1.85f);
        }

        void StopTaxi()
        {
            if (taxiTarget == null) return;
            Release(piloted);
            piloted.from = piloted.to = null;
            taxiTarget = null;
            taxiPrevious = null;
            taxiPath.Clear();
            taxiWait = taxiBlocked = 0;
        }

        void FlightCamera(Transform body, bool input, float dt)
        {
            var camera = PlayerCamera.Instance.Main;
            if (!camera) return;
            var look = input ? GameInput.ReadLookDelta(dt) * GameState.Sensitivity : Vector2.zero;
            viewYaw = Mathf.Repeat(viewYaw + look.x, 360f);
            viewPitch = Mathf.Clamp(viewPitch - look.y * (GameState.InvertY ? -1 : 1), -PlayerCamera.VerticalLookLimit, PlayerCamera.VerticalLookLimit);
            var rotation = Quaternion.Euler(viewPitch, yaw + viewYaw, 0);
            if (cockpit)
            {
                camera.transform.SetPositionAndRotation(body.TransformPoint(new Vector3(0, 0.55f, 0.48f)), rotation);
                camera.fieldOfView = 72;
                return;
            }
            var pivot = body.position + Vector3.up * 1.3f;
            var back = rotation * Vector3.back;
            float allowed = 8f;
            if (Physics.SphereCast(pivot, 0.22f, back, out var hit, allowed, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore))
                allowed = Mathf.Max(0, hit.distance - 0.05f);
            chaseDistance = Mathf.Min(allowed, Mathf.Lerp(chaseDistance, allowed, 1 - Mathf.Exp(-9f * dt)));
            camera.transform.SetPositionAndRotation(pivot + back * chaseDistance, rotation);
            camera.fieldOfView = 62;
        }

        void Land(PlayerController player, Pad pad)
        {
            var rotation = Quaternion.Euler(0, yaw, 0);
            var touchdown = pad.at + Vector3.up * 2f;
            if (!Loaded(pad.at) || !Physics.Raycast(pad.at + Vector3.up * .2f, Vector3.down, out var floor, .4f,
                    PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) || floor.normal.y < .7f ||
                !ClearHull(piloted.body.position, touchdown, rotation) ||
                !PlayerVehicle.TryDismount(pad.at, rotation, 2.5f, 3.3f, out var at))
            {
                if (Time.time >= noticeAfter)
                {
                    noticeAfter = Time.time + 2f;
                    GameState.ShowBanner("Landing area or exit blocked", 2f);
                }
                return;
            }
            piloted.body.SetPositionAndRotation(touchdown, rotation);
            pad.parked = piloted;
            StopTaxi();
            piloted = null;
            departure = null;
            foreach (var renderer in hidden) if (renderer) renderer.enabled = true;
            hidden.Clear();
            player.Teleport(at, yaw);
            player.Frozen = false;
            PlayerCamera.Instance.Override = false;
            if (engine) engine.Stop();
            SetPrompt(null);
        }

        void StartEngine()
        {
            if (!engine)
            {
                engine = gameObject.AddComponent<AudioSource>();
                engine.loop = true;
                engine.spatialBlend = 0f;
                const int rate = 22050;
                var samples = new float[rate / 2];
                for (int i = 0; i < samples.Length; i++)
                {
                    float t = i * (2f * Mathf.PI / rate);
                    samples[i] = Mathf.Sin(t * 68f) * 0.38f + Mathf.Sin(t * 136f) * 0.19f +
                        Mathf.Sin(t * 218f + Mathf.Sin(t * 4f) * 0.6f) * 0.08f;
                }
                engineLoop = AudioClip.Create("Aircraft lift engine", samples.Length, 1, rate, false);
                engineLoop.SetData(samples, 0);
                engine.clip = engineLoop;
            }
            engine.Play();
        }

        void OnDestroy()
        {
            if (engineLoop) Destroy(engineLoop);
            if (Instance == this) Instance = null;
        }
    }
}
