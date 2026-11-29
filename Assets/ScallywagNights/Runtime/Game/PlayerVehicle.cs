// Driving New Miami's hover cars. F near any car gets in (a stranger's car is stolen: a police cruiser always brings heat,
// a civilian car only if someone or a camera saw it). Cars hover five feet (1.5 m) over the pavement on a spring, bank into
// turns, pitch under throttle and brakes, slide a little on hard turns, and stop against buildings and other traffic (hard
// hits damage the car). Hover fields need solid ground: over open water the car loses lift and sinks, and you're put back on
// the last bit of road. F again powers it down: it lowers onto the pavement, you step out of the driver's door, and it
// stays parked there for you. Chase camera with mouse orbit and collision; V switches to the cockpit view.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Player;
using ScallywagNights.Story;
using ScallywagNights.World;

namespace ScallywagNights.Game
{
    public class PlayerVehicle : MonoBehaviour
    {
        public static PlayerVehicle Instance { get; private set; }
        public static bool Driving => Instance != null && Instance.inside && Instance.car != null;
        public const float Hover = 1.5f, MaxFwd = 38f, MaxRev = 9f;   // 1.5 m ≈ five feet; 38 m/s ≈ 85 mph
        // test hooks
        public static bool TestToggle; public static Vector2 TestInput; public static float TestInputUntil;

        Transform car, parked, bike; BoxCollider box; bool inside, cockpit, sinking, wrecked, braking, police;
        Handling handling, parkedHandling;
        bool airborne;
        float liftSpeed, nextBikeSearch, bikeHealth = 100;
        bool RidingBike => handling == Handling.Bike;
        bool RidingBoard => handling == Handling.Board;
        bool RidingSmall => RidingBike || RidingBoard;
        float speed, steer, yawCar, y, health = 100, sinkT, settle, camYaw, camPitch = 8, nextSafe, roll, pitch;
        Vector3 vel, lastSafe; float lastSafeYaw, cameraDistance; string myPrompt;
        readonly RaycastHit[] cameraHits = new RaycastHit[12];
        readonly List<Renderer> hidden = new List<Renderer>(); readonly List<Renderer> tails = new List<Renderer>();
        Material tailOff, tailOn; AudioSource hum;
        readonly Light[] headlamps = new Light[2];

        internal enum Handling { Luxury, Lowrider, Sport, Military, Police, Heavy, Utility, Bike, Board }

        internal static (float top, float accel, float brake, float grip, float turn) Profile(Handling type) => type switch
        {
            // GTA-style speeds (m/s; ×2.237 for mph): sports cars reach about 180 mph, everything accelerates and brakes harder.
            Handling.Board => (40, 22, 34, 9, 1.4f),
            Handling.Bike => (72, 30, 38, 9, 1.26f),
            Handling.Sport => (80, 30, 40, 8, 1.10f),
            Handling.Military => (54, 18, 34, 6, 0.88f),
            Handling.Police => (74, 27, 40, 9, 1.04f),
            Handling.Heavy => (44, 13, 28, 5, 0.75f),
            Handling.Lowrider => (58, 20, 32, 6, 1.06f),
            Handling.Utility => (52, 18, 30, 5, 0.92f),
            _ => (66, 24, 36, 8, 1)
        };

        internal static float StepSpeed(float current, float input, float limit, float accel, float brake, bool handbrake, float dt)
        {
            if (handbrake) return Mathf.MoveTowards(current, 0, 30 * dt);
            if (Mathf.Abs(input) < 0.05f) return Mathf.MoveTowards(current, 0, 2.2f * dt);
            if (current * input < 0) return Mathf.MoveTowards(current, 0, brake * Mathf.Abs(input) * dt);
            float desired = input > 0 ? limit * input : MaxRev * input;
            return Mathf.MoveTowards(current, desired, (input > 0 ? accel : 7f) * dt);
        }

        internal Transform DrivenVehicle=>car;
        internal bool BrakeLights=>braking;
        public bool Airborne => airborne;
        public float Speed => speed; public float Health => health; public bool OverWater { get; private set; }
        public string Info() => car == null && parked == null ? "on foot" : $"{(inside ? "driving" : "parked")} speed {speed:F1} m/s ({speed * 2.237f:F0} mph) flight {airborne} hover {(car ? car.position.y - Ground(car.position, out _, out _) : 0):F2} m health {health:F0} water {OverWater} sinking {sinking} braking {braking} cockpit {cockpit} pos {(car ? car.position : parked ? parked.position : Vector3.zero)}";

        void Awake() { Instance = this; }
        // A mission hands the player a vehicle of their own (Joshua's box truck): parked, theirs, F to get in.
        public void GiveVehicle(Transform t, bool heavy) { if (parked && parked != bike && parked != t) Destroy(parked.gameObject); parked = t; parkedHandling = heavy ? Handling.Heavy : Handling.Utility; police = false; settle = 0; }
        internal bool BoardMarine(Transform vehicle)
        {
            var marker=vehicle?vehicle.GetComponent<MarinaPhantom>():null;
            if(inside||!marker||!marker.CanBoard(GameBootstrap.Instance.Player.GetComponent<Actor>()))return false;
            handling=Handling.Luxury;health=100;wrecked=false;Enter(vehicle,false);return true;
        }
        internal void SettleMarine(Transform vehicle,ref float progress,float dt)
        {
            if(!vehicle)return;
            progress=Mathf.Min(1,progress+dt*.7f);
            float ground=Ground(vehicle.position,out bool unsupported,out _,vehicle.GetComponent<BoxCollider>(),probeAbove:.12f);
            if(unsupported||Mathf.Abs(ground-vehicle.position.y)>2)return;
            var p=vehicle.position;p.y=Mathf.Lerp(p.y,ground+.05f,progress);
            vehicle.SetPositionAndRotation(p,Quaternion.Euler(0,vehicle.eulerAngles.y,0));
        }
        public void TestPlace(Vector3 p, float yaw) { if (!inside || car == null) return; yawCar = yaw; y = p.y + Hover; speed = 0; vel = Vector3.zero; car.SetPositionAndRotation(new Vector3(p.x, y, p.z), Quaternion.Euler(0, yaw, 0)); sinking = false; }

        void Update()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return;
            if (!bike && Time.time >= nextBikeSearch) TrySpawnBike(gb.City);
            if (inside) { Drive(gb.Player, Time.deltaTime); return; }
            if (parked) Settle(Time.deltaTime);
            if (parked && parked != bike && (parked.position - gb.Player.transform.position).sqrMagnitude > 600 * 600) { Destroy(parked.gameObject); parked = null; }
            OfferEntry(gb.Player);
        }

        void TrySpawnBike(CityStreamer city)
        {
            nextBikeSearch = Time.time + 1f;
            var world = WorldData.Load();
            var spawn = world.StreetSpawn;
            if (!city || !city.HasGroundNear(spawn)) return;

            for (int radius = 4; radius <= 14; radius += 2)
            {
                for (int direction = 0; direction < 8; direction++)
                {
                    var facing = Quaternion.Euler(0, direction * 45f, 0);
                    var position = spawn + facing * Vector3.forward * radius;
                    float ground = Ground(position, out bool water, out var normal);
                    if (water || normal.y < .8f) continue;
                    position.y = ground + .05f;
                    if (Physics.CheckBox(position + Vector3.up * 1.14f, new Vector3(.65f, 1.11f, 1.5f),
                        facing, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                    var assets = WorldAssets.Instance;
                    if (!assets) return;
                    bike = HoverMotorcycle.Build(position, facing, assets);
                    return;
                }
            }
        }

        bool Pressed() { if (TestToggle) { TestToggle = false; return true; } return GameInput.Vehicle != null && GameInput.Vehicle.WasPressedThisFrame(); }
        void SetPrompt(string p) { if (string.IsNullOrEmpty(p)) { if (GameState.Prompt == myPrompt) GameState.Prompt = ""; myPrompt = null; return; } if (string.IsNullOrEmpty(GameState.Prompt) || GameState.Prompt == myPrompt) GameState.Prompt = myPrompt = p; }

        void OfferEntry(PlayerController pc)
        {
            if (MainMenu.Open || pc.InputLocked || pc.Frozen || pc.Flying) { SetPrompt(null); return; }
            var p = pc.transform.position; var ts = Traffic.TrafficSystem.Instance;
            Traffic.TrafficSystem.Car tc = null;
            bool nearBike = bike && (bike.position - p).sqrMagnitude < 4.5f * 4.5f;
            bool mine = parked && (parked.position - p).sqrMagnitude < 4.5f * 4.5f;
            if (nearBike && (!mine || (bike.position - p).sqrMagnitude <= (parked.position - p).sqrMagnitude))
            {
                SetPrompt("F / D-pad Right · Ride the hover motorcycle");
                if (!Pressed()) return;
                SetPrompt(null);
                handling = Handling.Bike;
                health = bikeHealth;
                wrecked = health <= 0;
                Enter(bike, false);
                if (parked == bike) parked = null;
                return;
            }
            if (!mine && ts) tc = ts.NearestCar(p, 4.5f);
            if (!mine && tc == null) { SetPrompt(null); return; }
            SetPrompt(mine ? "F · Get in" : tc.police ? "F · Steal the police cruiser" :
                tc.handling == Handling.Bike ? "F / D-pad Right · Ride the hover motorcycle" :
                tc.handling == Handling.Board ? "F / D-pad Right · Ride the hover board" : "F · Take this hover car");
            if (!Pressed()) return;
            SetPrompt(null);
            if (mine) { handling = parkedHandling; Enter(parked, police); parked = null; return; }
            police = tc.police; handling = tc.handling; var t = ts.Detach(tc); if (t == null) return;
            Police.Theft(t.position, police); Traffic.Pedestrians.Alarm(t.position, 15);
            GameState.ShowBanner(police ? "STOLEN POLICE CRUISER" : "Car taken", 2.5f);
            health = 100; wrecked = false; Enter(t, police);
        }

        void Enter(Transform t, bool isPolice)
        {
            var pc = GameBootstrap.Instance.Player; car = t; box = t.GetComponent<BoxCollider>(); inside = true; police = isPolice; settle = 0;
            airborne = false; liftSpeed = 0;
            yawCar = t.eulerAngles.y; y = t.position.y; speed = 0; vel = Vector3.zero; steer = 0; camYaw = 0; sinking = false; cockpit = false;
            camPitch = 8f; cameraDistance = RidingSmall ? 4.8f : 7.5f;
            hidden.Clear(); foreach (var r in pc.GetComponentsInChildren<Renderer>()) if (r.enabled && !RidingBoard) { r.enabled = false; hidden.Add(r); }
            var cc = pc.GetComponent<CharacterController>(); if (cc) cc.enabled = false; pc.Frozen = true;
            if (PlayerCamera.Instance) PlayerCamera.Instance.Override = true;
            // brake lights: the car's tail-light pieces
            tails.Clear(); var wa = WorldAssets.Instance; tailOff = wa ? wa.taillight : null; if (tailOn == null && wa && wa.signalRed) tailOn = wa.signalRed;
            foreach (var r in t.GetComponentsInChildren<Renderer>()) if (tailOff && r.sharedMaterial == tailOff) tails.Add(r);
            if (hum == null) { hum = gameObject.AddComponent<AudioSource>(); hum.clip = HumClip(); hum.loop = true; hum.spatialBlend = 0; }
            hum.volume = 0.28f * GameState.Volume; hum.Play();
            UpdateHeadlamps(true);
            lastSafe = t.position; lastSafeYaw = yawCar;
            GameState.ShowBanner("W/S forward & reverse · X / D-pad Down fly · Space brake · F get out", 5);
        }

        /// <summary>Gets the player out of the car where it is (Open Roam's boundary).</summary>
        public void ForceExit() { if (Driving) Exit(); }

        void Exit(bool sank = false)
        {
            var pc = GameBootstrap.Instance.Player;
            var at = lastSafe + Vector3.up * .3f;
            float yaw = sank ? lastSafeYaw : yawCar;
            float g = 0;
            if (!sank)
            {
                g = Ground(car.position, out _, out _, probeAbove: .02f);
                if (!ExitSpot(g, out at))
                {
                    GameState.ShowBanner("Move to a clear spot to get out", 2f);
                    return;
                }
            }

            inside = false;
            if (hum) hum.Stop();
            SetBrake(false);
            UpdateHeadlamps(false);
            bool wasBike = bike && car == bike;
            if (wasBike) bikeHealth = health;
            airborne = false;
            liftSpeed = 0;
            if (sank) { if (wasBike) bikeHealth = 100; if (car) Destroy(car.gameObject); car = null; }
            else
            {
                if (wasBike)
                {
                    car.SetPositionAndRotation(new Vector3(car.position.x, g + .05f, car.position.z), Quaternion.Euler(0, yawCar, 0));
                }
                else if(car.GetComponent<MarinaPhantom>() is MarinaPhantom marine) marine.Parked();
                else
                {
                    if (parked && parked != car) Destroy(parked.gameObject);
                    parked = car;
                    parkedHandling = handling;
                    settle = 0;
                }
                car = null;
            }
            foreach (var r in hidden) if (r) r.enabled = true; hidden.Clear();
            pc.Frozen = false; pc.Teleport(at, yaw); pc.Yaw = yaw; pc.Pitch = 5;
            if (PlayerCamera.Instance) { PlayerCamera.Instance.Override = false; if (PlayerCamera.Instance.FirstPerson) PlayerCamera.Instance.SetFirstPerson(true); }
            speed = 0; vel = Vector3.zero;
        }
        bool ExitSpot(float floor, out Vector3 spot)
        {
            var rotation = Quaternion.Euler(0, yawCar, 0);
            var half = box ? Vector3.Scale(box.size, car.lossyScale) * .5f : Vector3.one;
            return TryDismount(new Vector3(car.position.x, floor, car.position.z), rotation,
                half.x + .9f, half.z + .9f, out spot);
        }

        internal static bool TryDismount(Vector3 floor, Quaternion rotation, float sideOffset, float endOffset, out Vector3 spot)
        {
            for (int door = 0; door < 4; door++)
            {
                var offset = door switch
                {
                    0 => Vector3.left * sideOffset,
                    1 => Vector3.right * sideOffset,
                    2 => Vector3.back * endOffset,
                    _ => Vector3.forward * endOffset
                };
                var probe = floor + rotation * offset;
                if (!Physics.Raycast(probe + Vector3.up * .75f, Vector3.down, out var hit, 1.5f,
                        PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < .7f ||
                    hit.point.y < WorldData.Load().waterLevels.bay + .05f) continue;
                var candidate = hit.point + Vector3.up * .12f;
                if (Physics.CheckCapsule(candidate + Vector3.up * .36f, candidate + Vector3.up * 1.4f, .35f,
                    PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                spot = candidate;
                return true;
            }
            spot = default;
            return false;
        }

        bool CanTouchDown()
        {
            float surface = Ground(car.position, out bool water, out var normal, probeAbove: .02f);
            float gap = car.position.y - surface;
            return !water && normal.y > .7f && gap >= 0 && gap <= Hover + .55f &&
                GameBootstrap.Instance.City.HasGroundNear(car.position);
        }

        // Parked: the hover field powers down and the car lowers onto the road.
        void Settle(float dt)
        {
            if (settle >= 1) return; settle = Mathf.Min(1, settle + dt / 1.2f);
            float g = Ground(parked.position, out _, out _, parked.GetComponent<BoxCollider>(), probeAbove: .02f); var p = parked.position; p.y = Mathf.Lerp(p.y, g + 0.05f, settle);
            var e = parked.eulerAngles; parked.SetPositionAndRotation(p, Quaternion.Euler(0, e.y, 0));
        }

        float Ground(Vector3 p, out bool water, out Vector3 normal, BoxCollider ignore = null, float probeAbove = 3f)
        {
            water = false;
            normal = Vector3.up;
            if (!ignore) ignore = box;
            bool had = ignore && ignore.enabled;
            if (had) ignore.enabled = false;
            bool hit = Physics.Raycast(p + Vector3.up * probeAbove, Vector3.down, out var h, 60f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            if (had) ignore.enabled = true;
            var sea = WorldData.Load().waterLevels.bay;
            if (!hit) { water = true; return sea; }
            if (h.collider.gameObject.layer == 4 || h.collider.name.ToLowerInvariant().Contains("water") || h.point.y < sea + 0.05f) water = true;
            normal = h.normal; return h.point.y;
        }

        void Drive(PlayerController pc, float dt)
        {
            if (!car) { inside = false; UpdateHeadlamps(false); return; }
            bool input = !pc.LookLocked && Cursor.lockState == CursorLockMode.Locked;
            if (input && Pressed() && !sinking)
            {
                if (Mathf.Abs(speed) > 7f) GameState.ShowBanner("Slow down to get out", 1.5f);
                else if (airborne && !CanTouchDown()) GameState.ShowBanner("Descend to a solid surface to land", 2f);
                else { Exit(); return; }
            }
            if (input && !sinking && (!wrecked || airborne) && GameInput.Fly.WasPressedThisFrame())
            {
                if (!airborne)
                {
                    airborne = true;
                    GameState.ShowBanner("FLIGHT · Space / A up · Ctrl / B down · S reverse · X / D-pad Down land", 5f);
                }
                else
                {
                    if (CanTouchDown())
                    {
                        airborne = false;
                        liftSpeed = 0;
                        GameState.ShowBanner("Ground hover · F / D-pad Right exit", 2f);
                    }
                    else GameState.ShowBanner("Descend to a solid surface to land", 2f);
                }
            }
            Vector2 mv = Time.time < TestInputUntil ? TestInput : (input ? GameInput.Move.ReadValue<Vector2>() : Vector2.zero);
            bool boost = input && GameInput.Sprint.IsPressed(), hand = input && !airborne && GameInput.Jump.IsPressed();
            float lift = input && airborne
                ? (GameInput.Jump.IsPressed() ? 1f : 0f) - (GameInput.Descend.IsPressed() || GameInput.Crouch.IsPressed() ? 1f : 0f)
                : 0f;
            liftSpeed = Mathf.MoveTowards(liftSpeed, lift * 12f, dt * 26f);
            if (!pc.LookLocked && Cursor.lockState == CursorLockMode.Locked && GameInput.ToggleView.WasPressedThisFrame()) cockpit = !cockpit;
            if (sinking || wrecked) mv = Vector2.zero;
            if (wrecked && airborne) liftSpeed = Mathf.Min(0, liftSpeed);

            var profile = Profile(handling);
            float thr = mv.y;
            braking = hand || speed * thr < -0.01f;
            float top = profile.top * (boost ? 1.22f : 1f);
            if (airborne && lift < 0f && Mathf.Abs(thr) < .05f && SkyportTower.OverLandingPad(car.position))
                speed = Mathf.MoveTowards(speed, 0f, profile.brake * dt);
            else
                speed = StepSpeed(speed, thr, top, profile.accel * (boost ? 1.25f : 1f), profile.brake, hand, dt);

            steer = Mathf.MoveTowards(steer, mv.x, (Mathf.Abs(mv.x) > 0.05f ? 4f : 5f) * dt);
            float turn = Mathf.Lerp(76f, 25f, Mathf.Clamp01(Mathf.Abs(speed) / top)) * profile.turn;
            float oldYaw = yawCar;
            yawCar += steer * turn * (airborne && Mathf.Abs(speed) < .2f ? 1f : Mathf.Clamp(speed / 3.5f, -1f, 1f)) * dt;
            var fwd = Quaternion.Euler(0, yawCar, 0) * Vector3.forward;
            float lateral = Vector3.Dot(vel, Vector3.Cross(Vector3.up, fwd));
            lateral *= Mathf.Exp(-(hand ? 2.6f : profile.grip) * dt);
            vel = fwd * speed + Vector3.Cross(Vector3.up, fwd) * lateral;
            if (Mathf.Abs(speed) < 0.05f) vel = Vector3.zero;

            // collisions: buildings, props and other traffic stop the car (box sweep along the move)
            var pos = car.position;
            var step = (vel + Vector3.up * liftSpeed) * dt;
            if (airborne)
            {
                float ceiling = Megacity.Data?.Empire != null ? 585f : Megacity.Data?.Count > 0 ? 445f : 150f;
                step.y = Mathf.Min(step.y, Mathf.Max(0, ceiling - pos.y));
                if (step.y < 0)
                {
                    float floor = Ground(pos + new Vector3(step.x, 0, step.z), out bool ocean, out _, probeAbove: .02f);
                    float minimum = ocean ? WorldData.Load().waterLevels.bay + Hover : floor + Hover;
                    step.y = Mathf.Max(step.y, Mathf.Min(0, minimum - pos.y));
                }
                if (!GameBootstrap.Instance.City.HasGroundNear(pos + step))
                {
                    step.x = step.z = 0;
                    speed = 0;
                    vel = Vector3.zero;
                }
            }
            float dist = step.magnitude;
            if (!sinking && box && (dist > 0.0001f || yawCar != oldYaw))
            {
                var half = Vector3.Scale(box.size, car.lossyScale) * 0.5f; if (!airborne) half.y *= 0.6f;
                var centre = car.TransformPoint(box.center); box.enabled = false;
                RaycastHit h = default;
                bool hit = dist > 0.0001f && Physics.BoxCast(centre, half, step / dist, out h,
                    Quaternion.Euler(0, oldYaw, 0), dist + 0.05f, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore);
                var rotation = Quaternion.Euler(0, yawCar, 0);
                if (yawCar != oldYaw && Physics.CheckBox(pos + step + rotation * Vector3.Scale(box.center, car.lossyScale), half * 0.98f, rotation,
                        PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore))
                    yawCar = oldYaw;
                box.enabled = true;
                if (hit && (airborne || h.normal.y < 0.6f))
                {
                    float impact = Mathf.Max(0, -Vector3.Dot(vel + Vector3.up * liftSpeed, h.normal));
                    liftSpeed = 0f;
                    if (impact > 5f) { health -= (impact - 5f) * 3.2f; Sfx.At(Sfx.Shot(0.35f, 0.25f), h.point, 0.8f, 60); var a = h.collider.GetComponentInParent<Actor>(); if (a && !a.dead) { a.Damage(impact * 6f, pc.GetComponent<Actor>()); Police.Crime(a, a.dead); } }
                    step = step / dist * Mathf.Max(0, h.distance - 0.05f);
                    vel = Vector3.ProjectOnPlane(vel, h.normal) * 0.45f; vel.y = 0; speed = Vector3.Dot(vel, fwd) * 0.8f;
                    if (health <= 0 && !wrecked) { wrecked = true; GameState.ShowBanner("WRECKED · F to get out", 3); }
                }
            }
            if (!airborne && !sinking && step.sqrMagnitude > 0f)
            {
                Ground(pos + step, out bool unsupported, out _, probeAbove: pos.y > 10f ? .02f : 3f);
                if (unsupported)
                {
                    Ground(pos, out bool alreadyUnsupported, out _, probeAbove: pos.y > 10f ? .02f : 3f);
                    if (!alreadyUnsupported) { step = Vector3.zero; vel = Vector3.zero; speed = 0f; braking = true; }
                }
            }
            pos += step;

            // hover suspension over the ground; no lift over water
            float g = Ground(pos, out bool water, out var n, probeAbove: airborne || pos.y > 10f ? .02f : 3f); OverWater = water;
            if (!airborne && water && !sinking) { sinking = true; sinkT = 0; GameState.ShowBanner("NO GROUND · hover cars can't run on water", 3); }
            if (sinking)
            {
                sinkT += dt; speed = Mathf.MoveTowards(speed, 0, 6 * dt); y -= (1.5f + sinkT * 2f) * dt;
                if (sinkT > 3f) { Exit(true); GameState.ShowBanner("The car sank · you swam back to the road", 3); return; }
            }
            else if (airborne) y = pos.y;
            else
            {
                float bob = Mathf.Sin(Time.time * 2.1f) * 0.05f * (1 - Mathf.Clamp01(Mathf.Abs(speed) / 12f));
                float target = g + Hover + bob; y = Mathf.Lerp(y, target, 1 - Mathf.Exp(-7f * dt));
                if (y < g + 0.6f) y = g + 0.6f;   // never scrape through the road on a sudden rise
                if (Time.time > nextSafe && Mathf.Abs(speed) < 25) { nextSafe = Time.time + 0.5f; lastSafe = pos; lastSafe.y = g; lastSafeYaw = yawCar; }
            }
            pos.y = y;

            // body: bank into turns, nose lifts under throttle and dips under braking, follows the road's slope
            float slope = airborne ? 0f : Mathf.Asin(Mathf.Clamp(Vector3.Dot(n, -fwd), -0.5f, 0.5f)) * Mathf.Rad2Deg;
            roll = Mathf.Lerp(roll, -steer * Mathf.Clamp01(Mathf.Abs(speed) / 14f) * (RidingSmall ? 25f : 12f), 1 - Mathf.Exp(-5 * dt));
            pitch = Mathf.Lerp(pitch, slope + (braking ? 3.5f : thr > 0.05f ? -2f : 0) + (sinking ? 10f : 0), 1 - Mathf.Exp(-4 * dt));
            car.SetPositionAndRotation(pos, Quaternion.Euler(pitch, yawCar, roll));

            // the driver rides along (traffic and pedestrians see the player where the car is)
            pc.transform.SetPositionAndRotation(pos + Vector3.up * (RidingBoard ? .29f : .2f), Quaternion.Euler(0, yawCar + (RidingBoard ? 65f : 0), 0)); pc.Yaw = yawCar;
            SetBrake(braking);
            UpdateHeadlamps(!wrecked && !sinking);
            if (hum) { float k = Mathf.Min(1.35f, Mathf.Abs(speed) / MaxFwd); hum.pitch = 0.55f + k * 1.25f + (boost ? 0.15f : 0); hum.volume = (0.18f + k * 0.22f) * GameState.Volume * (sinking ? 0.3f : 1); }
            Camera(dt, pc.LookLocked);
        }

        void UpdateHeadlamps(bool powered)
        {
            for (int i = 0; i < headlamps.Length; i++)
            {
                bool active = powered && car && box && (!RidingSmall || i == 0);
                var lamp = headlamps[i];
                if (!active)
                {
                    if (lamp && lamp.enabled) lamp.enabled = false;
                    continue;
                }

                if (!lamp)
                {
                    var source = new GameObject("Vehicle headlamp beam");
                    source.transform.SetParent(transform, false);
                    lamp = headlamps[i] = source.AddComponent<Light>();
                    lamp.type = LightType.Spot;
                    lamp.spotAngle = 56f;
                    lamp.innerSpotAngle = 23f;
                    lamp.color = new Color(.90f, .95f, 1f);
                    lamp.lightUnit = UnityEngine.Rendering.LightUnit.Lumen;
                    lamp.shadows = LightShadows.None;
                    source.AddComponent<HDAdditionalLightData>();
                }

                float spread = RidingSmall ? 0f : (i == 0 ? -1f : 1f) * box.size.x * .33f;
                var lens = box.center + new Vector3(spread, box.size.y * .03f, box.size.z * .5f + .04f);
                var rotation = Quaternion.Euler(11f, yawCar + spread * 2.2f, 0f);
                lamp.transform.SetPositionAndRotation(car.TransformPoint(lens), rotation);
                lamp.range = RidingBoard ? 12f : RidingBike ? 22f : 31f;
                lamp.intensity = RidingBoard ? 185f : RidingBike ? 680f : 850f;
                if (!lamp.enabled) lamp.enabled = true;
            }
        }

        void SetBrake(bool on) { if (tailOn == null) return; foreach (var r in tails) if (r) r.sharedMaterial = on ? tailOn : tailOff; }

        void Camera(float dt, bool lookLocked)
        {
            var cam = PlayerCamera.Instance ? PlayerCamera.Instance.Main : UnityEngine.Camera.main; if (cam == null) return;
            bool canLook = !lookLocked && Cursor.lockState == CursorLockMode.Locked;
            var look = canLook ? GameInput.ReadLookDelta(dt) * GameState.Sensitivity : Vector2.zero;
            camYaw = Mathf.Repeat(camYaw + look.x, 360f);
            camPitch = Mathf.Clamp(camPitch - look.y * (GameState.InvertY ? -1 : 1),
                -PlayerCamera.VerticalLookLimit, PlayerCamera.VerticalLookLimit);
            if (cockpit && box)
            {
                var seat = car.TransformPoint(new Vector3(box.center.x - box.size.x * (RidingBike ? 0 : 0.18f), box.center.y + box.size.y * 0.32f, box.center.z + box.size.z * 0.05f));
                if (RidingBoard) seat = car.position + Vector3.up * 1.98f + car.forward * .35f;
                cam.transform.SetPositionAndRotation(seat, Quaternion.Euler(camPitch, yawCar + camYaw, roll * 0.5f)); cam.fieldOfView = 70; return;
            }
            var rot = Quaternion.Euler(camPitch, yawCar + camYaw, 0); var pivot = car.position + Vector3.up * (RidingSmall ? 1f : 1.4f);
            float distance = RidingSmall ? 4.8f : 7.5f;
            var back = rot * Vector3.back;
            int count = Physics.SphereCastNonAlloc(pivot, 0.3f, back, cameraHits, distance, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore);
            var hits = cameraHits;
            if (count == hits.Length)
            {
                hits = Physics.SphereCastAll(pivot, 0.3f, back, distance, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore);
                count = hits.Length;
            }
            for (int i = 0; i < count; i++)
                if (!hits[i].collider.transform.IsChildOf(car))
                    distance = Mathf.Min(distance, Mathf.Max(0f, hits[i].distance - 0.05f));
            // Pull in immediately to clear a wall. Ease out along the verified path.
            cameraDistance = Mathf.Min(distance, Mathf.Lerp(cameraDistance, distance, 1 - Mathf.Exp(-11 * dt)));
            cam.transform.SetPositionAndRotation(pivot + back * cameraDistance, rot);
            cam.fieldOfView = 60f;
        }

        // A low hover-turbine hum (generated, loops cleanly).
        static AudioClip HumClip()
        {
            int rate = 44100, n = rate; var d = new float[n]; var rnd = new System.Random(3); float lp = 0;
            for (int i = 0; i < n; i++) { float t = (float)i / rate; lp += ((float)rnd.NextDouble() * 2 - 1 - lp) * 0.02f; d[i] = 0.35f * Mathf.Sin(2 * Mathf.PI * 60 * t) + 0.2f * Mathf.Sin(2 * Mathf.PI * 120 * t) + 0.12f * Mathf.Sin(2 * Mathf.PI * 181 * t) + 0.5f * lp; }
            var c = AudioClip.Create("hover hum", n, 1, rate, false); c.SetData(d, 0); return c;
        }
    }
}
