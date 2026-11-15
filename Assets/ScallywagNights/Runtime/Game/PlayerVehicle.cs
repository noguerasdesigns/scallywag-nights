// Driving New Miami's hover cars. F near any car gets in (a stranger's car is stolen: a police cruiser always brings heat,
// a civilian car only if someone or a camera saw it). Cars hover five feet (1.5 m) over the pavement on a spring, bank into
// turns, pitch under throttle and brakes, slide a little on hard turns, and stop against buildings and other traffic (hard
// hits damage the car). Hover fields need solid ground: over open water the car loses lift and sinks, and you're put back on
// the last bit of road. F again powers it down: it lowers onto the pavement, you step out of the driver's door, and it
// stays parked there for you. Chase camera with mouse orbit and collision; V switches to the cockpit view.
using System.Collections.Generic;
using UnityEngine;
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

        Transform car, parked; BoxCollider box; bool inside, cockpit, sinking, wrecked, braking, police;
        Handling handling, parkedHandling;
        float speed, steer, yawCar, y, health = 100, sinkT, settle, camYaw, camPitch = 8, lastLook, nextSafe, roll, pitch;
        Vector3 vel, lastSafe; float lastSafeYaw, cameraDistance; string myPrompt;
        readonly RaycastHit[] cameraHits = new RaycastHit[12];
        readonly List<Renderer> hidden = new List<Renderer>(); readonly List<Renderer> tails = new List<Renderer>();
        Material tailOff, tailOn; AudioSource hum;

        internal enum Handling { Luxury, Lowrider, Sport, Military, Police, Heavy, Utility }

        internal static (float top, float accel, float brake, float grip, float turn) Profile(Handling type) => type switch
        {
            Handling.Sport => (43, 14, 25, 7, 1.10f),
            Handling.Military => (32, 10, 24, 6, 0.88f),
            Handling.Police => (40, 13, 27, 8, 1.04f),
            Handling.Heavy => (27, 8, 20, 5, 0.75f),
            Handling.Lowrider => (34, 11, 22, 6, 1.06f),
            Handling.Utility => (31, 10, 21, 5, 0.92f),
            _ => (MaxFwd, 11, 24, 7, 1)
        };

        internal static float StepSpeed(float current, float input, float limit, float accel, float brake, bool handbrake, float dt)
        {
            if (handbrake) return Mathf.MoveTowards(current, 0, 30 * dt);
            if (Mathf.Abs(input) < 0.05f) return Mathf.MoveTowards(current, 0, 2.2f * dt);
            if (current * input < 0) return Mathf.MoveTowards(current, 0, brake * Mathf.Abs(input) * dt);
            float desired = input > 0 ? limit * input : MaxRev * input;
            return Mathf.MoveTowards(current, desired, (input > 0 ? accel : 7f) * dt);
        }

        public float Speed => speed; public float Health => health; public bool OverWater { get; private set; }
        public string Info() => car == null && parked == null ? "on foot" : $"{(inside ? "driving" : "parked")} speed {speed:F1} m/s ({speed * 2.237f:F0} mph) hover {(car ? car.position.y - Ground(car.position, out _, out _) : 0):F2} m health {health:F0} water {OverWater} sinking {sinking} braking {braking} cockpit {cockpit} pos {(car ? car.position : parked ? parked.position : Vector3.zero)}";

        void Awake() { Instance = this; }
        public void TestPlace(Vector3 p, float yaw) { if (!inside || car == null) return; yawCar = yaw; y = p.y + Hover; speed = 0; vel = Vector3.zero; car.SetPositionAndRotation(new Vector3(p.x, y, p.z), Quaternion.Euler(0, yaw, 0)); sinking = false; }

        void Update()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return;
            if (inside) { Drive(gb.Player, Time.deltaTime); return; }
            if (parked) Settle(Time.deltaTime);
            if (parked && (parked.position - gb.Player.transform.position).sqrMagnitude > 600 * 600) { Destroy(parked.gameObject); parked = null; }
            OfferEntry(gb.Player);
        }

        bool Pressed() { if (TestToggle) { TestToggle = false; return true; } return GameInput.Vehicle != null && GameInput.Vehicle.WasPressedThisFrame(); }
        void SetPrompt(string p) { if (string.IsNullOrEmpty(p)) { if (GameState.Prompt == myPrompt) GameState.Prompt = ""; myPrompt = null; return; } if (string.IsNullOrEmpty(GameState.Prompt) || GameState.Prompt == myPrompt) GameState.Prompt = myPrompt = p; }

        void OfferEntry(PlayerController pc)
        {
            if (MainMenu.Open || Cinematics.Playing || Dialogue.Active || pc.InputLocked || pc.Frozen || pc.Flying) { SetPrompt(null); return; }
            var p = pc.transform.position; var ts = Traffic.TrafficSystem.Instance;
            Traffic.TrafficSystem.Car tc = null; bool mine = parked && (parked.position - p).sqrMagnitude < 4.5f * 4.5f;
            if (!mine && ts) tc = ts.NearestCar(p, 4.5f);
            if (!mine && tc == null) { SetPrompt(null); return; }
            SetPrompt(mine ? "F · Get in" : tc.police ? "F · Steal the police cruiser" : "F · Take this hover car");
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
            yawCar = t.eulerAngles.y; y = t.position.y; speed = 0; vel = Vector3.zero; steer = 0; camYaw = 0; sinking = false; cockpit = false;
            camPitch = 8f; lastLook = Time.time; cameraDistance = 7.5f;
            hidden.Clear(); foreach (var r in pc.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
            var cc = pc.GetComponent<CharacterController>(); if (cc) cc.enabled = false; pc.Frozen = true;
            if (PlayerCamera.Instance) PlayerCamera.Instance.Override = true;
            // brake lights: the car's tail-light pieces
            tails.Clear(); var wa = WorldAssets.Instance; tailOff = wa ? wa.taillight : null; if (tailOn == null && wa && wa.signalRed) tailOn = wa.signalRed;
            foreach (var r in t.GetComponentsInChildren<Renderer>()) if (tailOff && r.sharedMaterial == tailOff) tails.Add(r);
            if (hum == null) { hum = gameObject.AddComponent<AudioSource>(); hum.clip = HumClip(); hum.loop = true; hum.spatialBlend = 0; }
            hum.volume = 0.28f * GameState.Volume; hum.Play();
            lastSafe = t.position; lastSafeYaw = yawCar;
            GameState.ShowBanner("W/S drive · A/D steer · Shift boost · Space brake · V cockpit · F get out", 5);
        }

        void Exit(bool sank = false)
        {
            var pc = GameBootstrap.Instance.Player; inside = false; if (hum) hum.Stop(); SetBrake(false);
            Vector3 at; float yaw = yawCar;
            if (sank) { at = lastSafe + Vector3.up * 0.3f; yaw = lastSafeYaw; if (car) Destroy(car.gameObject); car = null; }
            else
            {
                // driver's door is on the left; use the right if the left is blocked
                var half = box ? box.size.x * 0.5f * car.lossyScale.x : 1f; var g = Ground(car.position, out _, out _);
                Vector3 l = car.position - car.right * (half + 0.9f), r = car.position + car.right * (half + 0.9f);
                at = Free(l) ? l : Free(r) ? r : car.position + car.forward * 3.5f; at.y = Ground(at, out _, out _) + 0.2f;
                if (parked && parked != car) Destroy(parked.gameObject);
                parked = car; parkedHandling = handling; car = null; settle = 0;
            }
            foreach (var r in hidden) if (r) r.enabled = true; hidden.Clear();
            pc.Frozen = false; pc.Teleport(at, yaw); pc.Yaw = yaw; pc.Pitch = 5;
            if (PlayerCamera.Instance) { PlayerCamera.Instance.Override = false; if (PlayerCamera.Instance.FirstPerson) PlayerCamera.Instance.SetFirstPerson(true); }
            speed = 0; vel = Vector3.zero;
        }
        static bool Free(Vector3 p) => !Physics.CheckCapsule(p + Vector3.up * 0.5f, p + Vector3.up * 1.6f, 0.35f, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore);

        // Parked: the hover field powers down and the car lowers onto the road.
        void Settle(float dt)
        {
            if (settle >= 1) return; settle = Mathf.Min(1, settle + dt / 1.2f);
            float g = Ground(parked.position, out _, out _, parked.GetComponent<BoxCollider>()); var p = parked.position; p.y = Mathf.Lerp(p.y, g + 0.05f, settle);
            var e = parked.eulerAngles; parked.SetPositionAndRotation(p, Quaternion.Euler(0, e.y, 0));
        }

        float Ground(Vector3 p, out bool water, out Vector3 normal, BoxCollider ignore = null)
        {
            water = false;
            normal = Vector3.up;
            if (!ignore) ignore = box;
            bool had = ignore && ignore.enabled;
            if (had) ignore.enabled = false;
            bool hit = Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var h, 60f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            if (had) ignore.enabled = true;
            var sea = WorldData.Load().waterLevels.bay;
            if (!hit) { water = true; return sea; }
            if (h.collider.gameObject.layer == 4 || h.collider.name.ToLowerInvariant().Contains("water") || h.point.y < sea + 0.05f) water = true;
            normal = h.normal; return h.point.y;
        }

        void Drive(PlayerController pc, float dt)
        {
            if (car == null) { inside = false; return; }
            if (Pressed() && !sinking) { if (Mathf.Abs(speed) > 7f) GameState.ShowBanner("Slow down to get out", 1.5f); else { Exit(); return; } }
            Vector2 mv = Time.time < TestInputUntil ? TestInput : (GameInput.Move != null ? GameInput.Move.ReadValue<Vector2>() : Vector2.zero);
            bool boost = GameInput.Sprint != null && GameInput.Sprint.IsPressed(), hand = GameInput.Jump.IsPressed();
            if (!pc.LookLocked && Cursor.lockState == CursorLockMode.Locked && GameInput.ToggleView.WasPressedThisFrame()) cockpit = !cockpit;
            if (sinking || wrecked) mv = Vector2.zero;

            var profile = Profile(handling);
            float thr = mv.y;
            braking = hand || speed * thr < -0.01f;
            float top = profile.top * (boost ? 1.22f : 1f);
            speed = StepSpeed(speed, thr, top, profile.accel * (boost ? 1.25f : 1f), profile.brake, hand, dt);

            steer = Mathf.MoveTowards(steer, mv.x, (Mathf.Abs(mv.x) > 0.05f ? 4f : 5f) * dt);
            float turn = Mathf.Lerp(76f, 25f, Mathf.Clamp01(Mathf.Abs(speed) / top)) * profile.turn;
            float oldYaw = yawCar;
            yawCar += steer * turn * Mathf.Clamp(speed / 3.5f, -1f, 1f) * dt;
            var fwd = Quaternion.Euler(0, yawCar, 0) * Vector3.forward;
            float lateral = Vector3.Dot(vel, Vector3.Cross(Vector3.up, fwd));
            lateral *= Mathf.Exp(-(hand ? 2.6f : profile.grip) * dt);
            vel = fwd * speed + Vector3.Cross(Vector3.up, fwd) * lateral;
            if (Mathf.Abs(speed) < 0.05f) vel = Vector3.zero;

            // collisions: buildings, props and other traffic stop the car (box sweep along the move)
            var pos = car.position; var step = vel * dt; float dist = step.magnitude;
            if (!sinking && box && (dist > 0.0001f || yawCar != oldYaw))
            {
                var half = Vector3.Scale(box.size, car.lossyScale) * 0.5f; half.y *= 0.6f;
                var centre = car.TransformPoint(box.center); box.enabled = false;
                RaycastHit h = default;
                bool hit = dist > 0.0001f && Physics.BoxCast(centre, half, step / dist, out h,
                    Quaternion.Euler(0, oldYaw, 0), dist + 0.05f, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore);
                var rotation = Quaternion.Euler(0, yawCar, 0);
                if (yawCar != oldYaw && Physics.CheckBox(pos + step + rotation * box.center, half * 0.98f, rotation,
                        PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore))
                    yawCar = oldYaw;
                box.enabled = true;
                if (hit && h.normal.y < 0.6f)
                {
                    float impact = Mathf.Max(0, -Vector3.Dot(vel, h.normal));
                    if (impact > 5f) { health -= (impact - 5f) * 3.2f; Sfx.At(Sfx.Shot(0.35f, 0.25f), h.point, 0.8f, 60); var a = h.collider.GetComponentInParent<Actor>(); if (a && !a.dead) { a.Damage(impact * 6f, pc.GetComponent<Actor>()); Police.Crime(a, a.dead); } }
                    step = step / dist * Mathf.Max(0, h.distance - 0.05f);
                    vel = Vector3.ProjectOnPlane(vel, h.normal) * 0.45f; vel.y = 0; speed = Vector3.Dot(vel, fwd) * 0.8f;
                    if (health <= 0 && !wrecked) { wrecked = true; GameState.ShowBanner("WRECKED · F to get out", 3); }
                }
            }
            if (!sinking && step.sqrMagnitude > 0f)
            {
                Ground(pos + step, out bool unsupported, out _);
                if (unsupported)
                {
                    Ground(pos, out bool alreadyUnsupported, out _);
                    if (!alreadyUnsupported) { step = Vector3.zero; vel = Vector3.zero; speed = 0f; braking = true; }
                }
            }
            pos += step;

            // hover suspension over the ground; no lift over water
            float g = Ground(pos, out bool water, out var n); OverWater = water;
            if (water && !sinking) { sinking = true; sinkT = 0; GameState.ShowBanner("NO GROUND · hover cars can't run on water", 3); }
            if (sinking)
            {
                sinkT += dt; speed = Mathf.MoveTowards(speed, 0, 6 * dt); y -= (1.5f + sinkT * 2f) * dt;
                if (sinkT > 3f) { Exit(true); GameState.ShowBanner("The car sank · you swam back to the road", 3); return; }
            }
            else
            {
                float bob = Mathf.Sin(Time.time * 2.1f) * 0.05f * (1 - Mathf.Clamp01(Mathf.Abs(speed) / 12f));
                float target = g + Hover + bob; y = Mathf.Lerp(y, target, 1 - Mathf.Exp(-7f * dt));
                if (y < g + 0.6f) y = g + 0.6f;   // never scrape through the road on a sudden rise
                if (Time.time > nextSafe && Mathf.Abs(speed) < 25) { nextSafe = Time.time + 0.5f; lastSafe = pos; lastSafe.y = g; lastSafeYaw = yawCar; }
            }
            pos.y = y;

            // body: bank into turns, nose lifts under throttle and dips under braking, follows the road's slope
            float slope = Mathf.Asin(Mathf.Clamp(Vector3.Dot(n, -fwd), -0.5f, 0.5f)) * Mathf.Rad2Deg;
            roll = Mathf.Lerp(roll, -steer * Mathf.Clamp01(Mathf.Abs(speed) / 14f) * 12f, 1 - Mathf.Exp(-5 * dt));
            pitch = Mathf.Lerp(pitch, slope + (braking ? 3.5f : thr > 0.05f ? -2f : 0) + (sinking ? 10f : 0), 1 - Mathf.Exp(-4 * dt));
            car.SetPositionAndRotation(pos, Quaternion.Euler(pitch, yawCar, roll));

            // the driver rides along (traffic and pedestrians see the player where the car is)
            pc.transform.SetPositionAndRotation(pos + Vector3.up * 0.2f, Quaternion.Euler(0, yawCar, 0)); pc.Yaw = yawCar;
            SetBrake(braking);
            if (hum) { float k = Mathf.Abs(speed) / MaxFwd; hum.pitch = 0.55f + k * 1.25f + (boost ? 0.15f : 0); hum.volume = (0.18f + k * 0.22f) * GameState.Volume * (sinking ? 0.3f : 1); }
            Camera(dt, pc.LookLocked);
        }

        void SetBrake(bool on) { if (tailOn == null) return; foreach (var r in tails) if (r) r.sharedMaterial = on ? tailOn : tailOff; }

        void Camera(float dt, bool lookLocked)
        {
            var cam = PlayerCamera.Instance ? PlayerCamera.Instance.Main : UnityEngine.Camera.main; if (cam == null) return;
            bool canLook = !lookLocked && Cursor.lockState == CursorLockMode.Locked;
            var look = canLook ? GameInput.ReadLookDelta(dt) * GameState.Sensitivity : Vector2.zero;
            if (look.sqrMagnitude > 0.000001f) { camYaw = Mathf.Repeat(camYaw + look.x, 360f); camPitch = Mathf.Clamp(camPitch - look.y * (GameState.InvertY ? -1 : 1), -10, 45); lastLook = Time.time; }
            else if (canLook && Time.time - lastLook > 1.6f) { camYaw = Mathf.LerpAngle(camYaw, 0, 1 - Mathf.Exp(-2.5f * dt)); camPitch = Mathf.Lerp(camPitch, 8, 1 - Mathf.Exp(-2f * dt)); }
            if (cockpit && box)
            {
                var seat = car.TransformPoint(new Vector3(box.center.x - box.size.x * 0.18f, box.center.y + box.size.y * 0.32f, box.center.z + box.size.z * 0.05f));
                cam.transform.SetPositionAndRotation(seat, Quaternion.Euler(camPitch - 8 + pitch, yawCar + camYaw, roll * 0.5f)); cam.fieldOfView = 70; return;
            }
            var rot = Quaternion.Euler(camPitch, yawCar + camYaw, 0); var pivot = car.position + Vector3.up * 1.4f;
            float distance = 7.5f + Mathf.Abs(speed) * 0.06f;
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
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 60 + Mathf.Abs(speed) * 0.35f, 1 - Mathf.Exp(-3 * dt));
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
