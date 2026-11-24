using System;
using System.Collections.Generic;
using System.IO;
using ScallywagNights.Characters;
using ScallywagNights.Game;
using ScallywagNights.Player;
using ScallywagNights.Story;
using ScallywagNights.World;
using UnityEngine;

namespace ScallywagNights.Traffic
{
    // The street circuit follows mapped road centerlines. Visiting the Port starts the upper circuit.
    internal sealed class HoverTour : MonoBehaviour
    {
        [Serializable] internal sealed class Stop
        {
            public string name;
            public Vector3 berth, curb, forward;
            public Vector3[] road;
        }

        [Serializable] sealed class Circuit
        {
            public Stop[] stops;
            public Vector3[] skyline;
        }

        sealed class Passenger
        {
            internal Animator animator;
            internal Transform body;
            internal int seat;
            internal Vector3[] path;
            internal int step;
            internal bool leaving, seated;
        }

        // Metres per second. Match city traffic on streets and use a sightseeing pace aloft.
        const float StreetSpeed = 11f, SkySpeed = 18f, LiftSpeed = 5f;
        const float Acceleration = 3f, Braking = 4f;
        const float StopSeconds = 16f, InitialStopSeconds = 45f;
        static readonly Vector3 HullCenter = new(0, .72f, 0);
        static readonly Vector3 HullHalf = new(1.31f, 1.11f, 5.25f);
        static readonly Vector3 RiderSpot = new(-.65f, .24f, 2.35f);
        static string[] Civilians => CharacterCatalog.StreetCivilians;
        readonly List<Vector3> route = new();
        readonly List<Passenger> passengers = new();
        readonly RaycastHit[] hits = new RaycastHit[24];
        readonly List<Renderer> hidden = new();
        Transform bus;
        Material clearGlass, stopLabel, livery, trim;
        Circuit circuit;
        PlayerController rider;
        int stop, nextStop, waypoint, skylineStart, skylineEnd;
        float dwell, speed, viewYaw, viewPitch, readyToExit;
        float detourHeight, boardingClock;
        bool parked, exitRequested, exterior, doorQueued;
        string prompt;
        Stop At => circuit.stops[stop];
        internal static HoverTour Instance { get; private set; }
        internal static bool Riding => Instance && Instance.rider;
        internal IReadOnlyList<Stop> Stops => circuit?.stops;
        internal Vector3 Position => bus ? bus.position : transform.position;
        internal static Vector3 SavePosition(Vector3 fallback) => Riding ? Instance.At.curb + Vector3.up*.22f : fallback;

        void Awake() => Instance = this;

        void Start()
        {
            var file = Path.Combine(WorldData.CityFolder, "hover-tour.json");
            if (!File.Exists(file)) return;
            circuit = JsonUtility.FromJson<Circuit>(File.ReadAllText(file));
            if (circuit?.stops == null || circuit.stops.Length < 2) return;
            var art = WorldAssets.Instance;
            stopLabel = new Material(art.portBlue) { name = "Hover bus boarding marker" };
            stopLabel.SetColor("_UnlitColor",Color.white*.75f);
            stopLabel.SetTexture("_UnlitColorMap",PixelFont.Texture("HOVER BUS",new Color(.54f,.95f,1),new Color(.012f,.025f,.06f)));
            livery = new Material(art.metalDark) { name = "Hover bus midnight teal" };
            livery.SetColor("_BaseColor",new Color(.024f,.13f,.155f));
            livery.SetFloat("_Metallic",.5f);
            livery.SetFloat("_Smoothness",.69f);
            trim = new Material(art.portBlue) { name = "Hover bus running lights" };
            trim.SetColor("_UnlitColor",new Color(.06f,.95f,1.28f));
            BuildBus(art);
            foreach (var site in circuit.stops) BuildStop(site,art);
            Arrive(0);
            dwell = InitialStopSeconds;
        }

        void Update()
        {
            var game = GameBootstrap.Instance;
            if (!bus || !game || !game.Player) return;
            ClearPrompt();
            if (MainMenu.Open || Cinematics.Playing || Dialogue.Active || !game.City.InitialAreaReady) return;
            var player = game.Player;
            if (rider && (rider != player || rider.GetComponent<Actor>().dead)) Release();
            float dt = Mathf.Min(Time.deltaTime,.1f);
            UpdatePassengers(dt,player.transform.position);
            if (parked)
            {
                if (rider && exitRequested) TryExit(game.City);
                if (Time.timeScale > 0)
                {
                    HandleInteraction(player);
                    dwell -= dt;
                    if (dwell <= 0 && (!exitRequested || dwell <= -4f)) Depart();
                }
            }
            else
            {
                if (Time.timeScale > 0) HandleInteraction(player);
                Advance(dt);
            }
            if (rider) rider.transform.position = bus.TransformPoint(RiderSpot);
        }

        void HandleInteraction(PlayerController player)
        {
            bool input = !player.InputLocked && !player.LookLocked && Cursor.lockState == CursorLockMode.Locked;
            if (rider)
            {
                if (!input) return;
                if (GameInput.ToggleView.WasPressedThisFrame()) exterior = !exterior;
                if (Time.time >= readyToExit && GameInput.Interact.WasPressedThisFrame())
                {
                    exitRequested = parked || !exitRequested;
                    if (parked) TryExit(GameBootstrap.Instance.City);
                }
                if (!rider) return;
                string leg = parked ? At.name : waypoint >= skylineStart && waypoint < skylineEnd ? "Upper city" : "Street level";
                Offer(parked ? "E / Y · Step off at " + At.name :
                    exitRequested ? "E / Y · Cancel stop at " + circuit.stops[nextStop].name :
                    leg + " · Next: " + circuit.stops[nextStop].name + " · E / Y to exit");
                return;
            }
            if (!input || player.Frozen || player.Flying || PlayerVehicle.Driving || !parked ||
                player.GetComponent<Actor>().dead || (player.transform.position - At.curb).sqrMagnitude > 4.5f * 4.5f) return;
            Offer("E / Y · Board the free hover bus");
            if (GameInput.Interact.WasPressedThisFrame()) Board(player);
        }

        void Board(PlayerController player)
        {
            var camera = PlayerCamera.Instance;
            if (!camera || camera.Override) return;
            rider = player;
            rider.SetCrouching(false);
            rider.Frozen = true;
            rider.GetComponent<CharacterController>().enabled = false;
            foreach (var renderer in rider.GetComponentsInChildren<Renderer>())
                if (renderer.enabled) { hidden.Add(renderer);renderer.enabled = false; }
            rider.transform.position = bus.TransformPoint(RiderSpot);
            viewYaw = 0;
            viewPitch = 6;
            exitRequested = exterior = false;
            readyToExit = Time.time + .6f;
            camera.Override = true;
            dwell = Mathf.Clamp(dwell,6,9);
            GameState.ShowBanner("FREE TOUR · V changes view",3);
        }

        bool TryExit(CityStreamer city)
        {
            if (!city.HasGroundNear(At.curb) || !TryPavement(At.curb,out var point)) return false;
            var player = rider;
            Release();
            player.Pitch = 0;
            player.Teleport(point, bus.eulerAngles.y + 90);
            return true;
        }

        void Release()
        {
            foreach (var renderer in hidden) if (renderer) renderer.enabled = true;
            hidden.Clear();
            if (rider)
            {
                rider.Frozen = false;
                rider.GetComponent<CharacterController>().enabled = true;
            }
            rider = null;
            exitRequested = false;
            var camera = PlayerCamera.Instance;
            if (camera) camera.Override = false;
        }

        void LateUpdate()
        {
            if (!rider || Cinematics.Playing) return;
            var camera = PlayerCamera.Instance.Main;
            if (!camera) return;
            if (!rider.LookLocked && Cursor.lockState == CursorLockMode.Locked)
            {
                var look = GameInput.ReadLookDelta(Time.unscaledDeltaTime) * GameState.Sensitivity;
                viewYaw = Mathf.Repeat(viewYaw + look.x,360);
                viewPitch = Mathf.Clamp(viewPitch + look.y * (GameState.InvertY ? 1 : -1),-90,90);
            }
            var rotation = Quaternion.Euler(viewPitch,bus.eulerAngles.y + viewYaw,0);
            var eye = exterior ? bus.TransformPoint(new Vector3(0,2.45f,0)) : bus.TransformPoint(new Vector3(-.65f,1.69f,2.35f));
            if (exterior)
            {
                var back = rotation * Vector3.back;
                eye += back * Mathf.Max(0,Clearance(eye,back,8f,new Vector3(.2f,.2f,.2f),Quaternion.identity) - .07f);
            }
            camera.transform.SetPositionAndRotation(eye,rotation);
            camera.fieldOfView = exterior ? 63 : 75;
        }

        void ClearPrompt()
        {
            if (prompt != null && GameState.Prompt == prompt) GameState.Prompt = "";
            prompt = null;
        }

        void Offer(string text)
        {
            if (!string.IsNullOrEmpty(GameState.Prompt)) return;
            GameState.Prompt = prompt = text;
        }

        void Arrive(int index)
        {
            stop = index;
            bus.SetPositionAndRotation(At.berth,Quaternion.LookRotation(At.forward));
            speed = detourHeight = 0;
            parked = true;
            doorQueued = true;
            boardingClock = Time.time + 1f;
            dwell = StopSeconds;
            if (rider) GameState.ShowBanner(At.name + " · Hover bus stop",2);
        }

        void Depart()
        {
            parked = false;
            var leaving = At;
            nextStop = (stop + 1) % circuit.stops.Length;
            var arrival = circuit.stops[nextStop];
            route.Clear();
            waypoint = 0;
            skylineStart = skylineEnd = int.MaxValue;
            route.Add(leaving.berth + Vector3.up * 6.4f);
            route.AddRange(leaving.road);
            if (nextStop == 0)
            {
                // Climb at the Port first. The final street connection resumes only after the skyline circuit.
                route.RemoveRange(1,route.Count - 1);
                skylineStart = route.Count;
                route.AddRange(circuit.skyline);
                skylineEnd = route.Count;
                if (rider) GameState.ShowBanner("UPPER CITY · Skyline circuit",4);
            }
            route.Add(arrival.berth + Vector3.up * 6.4f);
            route.Add(arrival.berth);
        }

        void Advance(float dt)
        {
            if (dt <= 0 || waypoint >= route.Count) return;
            var next = route[waypoint];
            var position = bus.position;
            var flat = Vector3.ProjectOnPlane(next - position,Vector3.up);
            var travel = flat;
            bool landing = waypoint == route.Count - 1;
            if (landing) travel = circuit.stops[nextStop].forward;
            else if (flat.sqrMagnitude < 1f && waypoint + 1 < route.Count)
                travel = Vector3.ProjectOnPlane(route[waypoint + 1] - position,Vector3.up);
            if (travel.sqrMagnitude > .08f)
                bus.rotation = Quaternion.RotateTowards(bus.rotation,Quaternion.LookRotation(travel),110f * dt);

            if (detourHeight > 0)
            {
                // Temporary clearance above an unexpected obstruction, such as a raised flood barrier.
                if (landing) detourHeight = 0;
                else if (flat.magnitude <= .3f) detourHeight = 0;
                else next.y = Mathf.Max(next.y,detourHeight);
            }
            var delta = next - position;
            float distance = delta.magnitude;
            if (distance <= .09f)
            {
                waypoint++;
                if (waypoint == route.Count) Arrive(nextStop);
                return;
            }
            var direction = delta / distance;
            bool skyline = waypoint >= skylineStart && waypoint < skylineEnd;
            float limit = Mathf.Abs(direction.y) > .7f ? LiftSpeed : skyline ? SkySpeed : StreetSpeed;
            float arrivalSpeed = 0;
            if (waypoint + 1 < route.Count && !landing)
            {
                var onward = (route[waypoint+1] - route[waypoint]).normalized;
                arrivalSpeed = Mathf.Lerp(0,limit,Mathf.InverseLerp(.25f,.99f,Vector3.Dot(direction,onward)));
            }
            float targetSpeed = Mathf.Min(limit,Mathf.Sqrt(arrivalSpeed*arrivalSpeed + 2f*Braking*distance));
            speed = Mathf.MoveTowards(speed,targetSpeed,(targetSpeed < speed ? Braking : Acceleration)*dt);
            float step = Mathf.Min(distance,speed*dt);
            if (step <= 0) return;
            float clearance = Clearance(position + HullCenter,direction,step + .9f,HullHalf,bus.rotation);
            if (clearance <= step + .12f)
            {
                if (!landing && direction.y < .6f &&
                    Clearance(position + HullCenter,Vector3.up,5f,HullHalf,bus.rotation) >= 4.9f)
                {
                    detourHeight = Mathf.Max(detourHeight,position.y + 4);
                    bus.position += Vector3.up * Mathf.Min(4f*dt,step);
                }
                else speed = 0;
                return;
            }
            bus.position = position + direction * step;
        }

        float Clearance(Vector3 origin,Vector3 direction,float distance,Vector3 half,Quaternion rotation)
        {
            int count = Physics.BoxCastNonAlloc(origin,half,direction,hits,rotation,distance,PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore);
            float closest = distance;
            for (int i=0;i<count;i++)
            {
                var hit = hits[i];
                if (!hit.collider || hit.collider.transform.IsChildOf(bus) || hit.collider.attachedRigidbody ||
                    hit.collider.GetComponentInParent<Actor>() || hit.collider.CompareTag("Player")) continue;
                // Street traffic occupies a separate flight level and may cross beneath the bus.
                if (hit.collider.GetComponentInParent<TrafficSystem>()) continue;
                closest = Mathf.Min(closest,hit.distance);
            }
            return closest;
        }

        static bool TryPavement(Vector3 at,out Vector3 point)
        {
            point = at;
            if (!Physics.Raycast(at+Vector3.up*2,Vector3.down,out var ground,3,
                    PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore) || ground.normal.y < .65f) return false;
            point = ground.point + Vector3.up*.12f;
            return !Physics.CheckCapsule(point+Vector3.up*.33f,point+Vector3.up*1.45f,.27f,
                PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore);
        }

        void UpdatePassengers(float dt,Vector3 observer)
        {
            if (!parked) return;
            bool visible = (observer - At.berth).sqrMagnitude < 100f * 100f;
            if (doorQueued && Time.time >= boardingClock)
            {
                doorQueued = false;
                if (passengers.Count > 0)
                {
                    var departing = passengers[0];
                    departing.leaving = true;
                    departing.seated = false;
                    departing.body.SetParent(transform,true);
                    var exit = CurbSide() * 2.15f;
                    exit.y = .12f;
                    departing.path = new[] { bus.TransformPoint(new Vector3(0,.24f,Seat(departing.seat).z)),
                        bus.TransformPoint(new Vector3(0,.24f,-3.7f)), BoardingStep(), At.curb + exit };
                    departing.step = 0;
                }
                if (visible)
                {
                    QueuePassenger();
                    if (stop % 2 == 0 || passengers.Count <= 1) QueuePassenger();
                }
            }
            for (int i=passengers.Count-1;i>=0;i--)
            {
                var passenger = passengers[i];
                if (!passenger.body) { passengers.RemoveAt(i);continue; }
                if (passenger.seated) continue;
                var position = passenger.body.position;
                var target = passenger.path[passenger.step];
                var delta = target - position;
                if (delta.sqrMagnitude <= .0225f)
                {
                    if (++passenger.step < passenger.path.Length) continue;
                    if (passenger.leaving)
                    {
                        Destroy(passenger.body.gameObject);
                        passengers.RemoveAt(i);
                    }
                    else
                    {
                        passenger.body.SetParent(bus,false);
                        passenger.body.SetLocalPositionAndRotation(Seat(passenger.seat),Quaternion.identity);
                        if (passenger.animator) passenger.animator.SetFloat("Speed",0);
                        passenger.seated = true;
                    }
                    continue;
                }
                var forward = Vector3.ProjectOnPlane(delta,Vector3.up);
                if (forward.sqrMagnitude > .01f) passenger.body.rotation = Quaternion.LookRotation(forward);
                passenger.body.position = Vector3.MoveTowards(position,target,3.1f*dt);
                if (passenger.animator) passenger.animator.SetFloat("Speed",1.7f);
            }
            if (dwell <= 1.5f)
                for (int i=passengers.Count-1;i>=0;i--)
                    if (!passengers[i].seated) { Destroy(passengers[i].body.gameObject);passengers.RemoveAt(i); }
        }

        void QueuePassenger()
        {
            int seat = 0;
            while (passengers.Exists(p=>p.seat == seat)) seat++;
            var curb = At.curb - bus.forward*(.9f + seat*.46f);
            if (seat >= 5 || !TryPavement(curb,out var ground)) return;
            var catalog = CharacterCatalog.Instance;
            if (!catalog) return;
            var body = catalog.Spawn(Civilians[UnityEngine.Random.Range(0,Civilians.Length)],ground,
                Quaternion.LookRotation(Vector3.ProjectOnPlane(bus.position-ground,Vector3.up)),transform);
            if (!body) return;
            var animator = body.GetComponentInChildren<Animator>();
            if (animator) animator.SetBool("Grounded",true);
            passengers.Add(new Passenger { animator = animator, body = body.transform,
                seat = seat, path = new[] { BoardingStep(), bus.TransformPoint(new Vector3(0,.24f,-3.7f)),
                    bus.TransformPoint(new Vector3(0,.24f,Seat(seat).z)), bus.TransformPoint(Seat(seat)) } });
        }

        Vector3 CurbSide() => Vector3.Dot(At.curb-At.berth,bus.right) > 0 ? bus.right : -bus.right;

        Vector3 BoardingStep() => bus.TransformPoint(new Vector3(0,-.17f,-3.7f)) + CurbSide()*1.63f;

        static Vector3 Seat(int i) => new(i%2 == 0 ? .69f : -.69f,.24f,1.05f-1.25f*(i/2));

        void BuildBus(WorldAssets a)
        {
            bus = new GameObject("Miami 2099 open-top hover bus").transform;
            bus.SetParent(transform,false);
            void Part(string name,Vector3 p,Vector3 s,Material m) => SkydeckDestinations.Box(bus,name,p,s,m,a,false);
            var hull = bus.gameObject.AddComponent<BoxCollider>();
            hull.center = new Vector3(0,.40f,0);hull.size = new Vector3(2.6f,1.36f,10.4f);
            Part("Hover chassis",new(0,-.13f,0),new(2.58f,.72f,10.45f),a.metalDark);
            Part("Open observation deck",new(0,.15f,0),new(2.4f,.18f,9.8f),a.storeFloor);
            Part("Front cowl",new(0,.49f,4.64f),new(2.48f,1f,1.04f),livery);
            Part("Rear bumper",new(0,.18f,-5.17f),new(2.67f,.44f,.19f),a.metalDark);
            Part("Rear railing",new(0,1.09f,-4.8f),new(2.56f,.12f,.12f),livery);

            clearGlass = new Material(a.storeGlass) { name = "Tour bus clear windows" };
            clearGlass.SetColor("_BaseColor",new Color(.86f,.96f,1,.12f));
            clearGlass.SetFloat("_Smoothness",.84f);
            Part("Clear windscreen",new(0,1.4f,4.7f),new(2.39f,.76f,.045f),clearGlass);
            Part("Windscreen sill",new(0,1.02f,4.7f),new(2.53f,.08f,.08f),a.metalDark);

            for (int side=-1;side<=1;side+=2)
            {
                float x = side*1.24f;
                Part("Tour livery",new(x,.19f,.66f),new(.15f,.49f,8.3f),livery);
                Part("Lower cyan stripe",new(x+side*.078f,.33f,.66f),new(.025f,.034f,8.25f),trim);
                Part("Boarding step",new(side*1.47f,-.19f,-3.72f),new(.49f,.09f,1.22f),a.metalDark);
                Part("Boarding step light",new(side*1.69f,-.18f,-3.72f),new(.026f,.029f,.88f),a.hoverGlow);
                Part("Observation glass",new(x,.93f,.60f),new(.034f,.62f,6.8f),clearGlass);
                Part("Observation handrail",new(x,1.24f,.60f),new(.085f,.07f,6.8f),livery);
                Part("Deck running light",new(x-side*.048f,.48f,.6f),new(.019f,.03f,6.78f),trim);
                for (int frame=0;frame<4;frame++)
                    Part("Window frame",new(x,.81f,-2.75f+frame*2.22f),new(.115f,.83f,.10f),a.metalDark);
                for (int engine=-1;engine<=1;engine+=2)
                {
                    Part("Hover nacelle",new(side*1.05f,-.39f,engine*3.48f),new(.69f,.41f,1.5f),a.metalDark);
                    Part("Thruster ribbon",new(side*1.05f,-.61f,engine*3.48f),new(.36f,.038f,1.26f),a.hoverGlow);
                }
                Part("Headlight",new(side*.87f,.49f,5.176f),new(.50f,.15f,.045f),a.headlight);
                Part("Brake light",new(side*.87f,.32f,-5.278f),new(.48f,.09f,.035f),a.taillight);
                for (int row=0;row<5;row++)
                {
                    float z = 3.65f-row*1.38f;
                    Part("Seat cushion",new(side*.67f,.39f,z),new(.63f,.21f,.58f),a.storeTrim);
                    Part("Seat back",new(side*.67f,.67f,z-.27f),new(.62f,.60f,.13f),a.metalDark);
                }
            }
        }

        void BuildStop(Stop site,WorldAssets a)
        {
            var marker = new GameObject("Hover bus stop · " + site.name).transform;
            marker.SetParent(transform,false);
            marker.SetPositionAndRotation(site.curb,Quaternion.LookRotation(site.forward));
            SkydeckDestinations.Box(marker,"Curb marker",new(0,.04f,0),new(1.18f,.05f,1.7f),livery,a,false);
            SkydeckDestinations.Box(marker,"Stop beacon",new(0,1,.85f),new(.065f,1.95f,.065f),a.hoverGlow,a,false);
            SkydeckDestinations.Box(marker,"Sign plate",new(0,2.04f,.85f),new(1.34f,.28f,.09f),a.metalDark,a,false);
            // A solid panel separates the two outward-facing labels.
            for (int face=-1;face<=1;face+=2)
            {
                var sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sign.name = "Hover bus boarding label";
                Destroy(sign.GetComponent<Collider>());
                sign.GetComponent<Renderer>().sharedMaterial = stopLabel;
                sign.transform.SetParent(marker,false);
                sign.transform.SetLocalPositionAndRotation(new Vector3(0,2.04f,.85f+face*.052f),
                    Quaternion.Euler(0,face < 0 ? 0 : 180,0));
                sign.transform.localScale = new Vector3(1.32f,.26f,1);
            }

        }

        void OnDestroy()
        {
            ClearPrompt();
            if (rider) Release();
            if (clearGlass) Destroy(clearGlass);
            if (stopLabel) Destroy(stopLabel);
            if (livery) Destroy(livery);
            if (trim) Destroy(trim);
            if (Instance == this) Instance = null;
        }
    }
}
