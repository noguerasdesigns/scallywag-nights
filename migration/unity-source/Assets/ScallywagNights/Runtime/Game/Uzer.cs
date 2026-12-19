// Uzer: the driverless taxi (port of tools/uzer.js). Summon it from the phone, it drives the real streets to
// you, the character walks to the rear door, the door opens, you ride as a passenger and watch the city go
// by, and you pay on boarding. No teleporting. Fare = $4 + $3 per km. T gets out early.
// TESTING: Proph rides free (owner's request "for now").
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ScallywagNights.Player;
using ScallywagNights.Traffic;
using ScallywagNights.World;

namespace ScallywagNights.Game
{
    public class Uzer : MonoBehaviour
    {
        public static Uzer Instance { get; private set; }
        public enum Phase { Idle, Arriving, Waiting, Walk, Open, Riding, Exit }
        public Phase phase { get; private set; }
        public class Place { public string name; public Vector3 pos; }
        public readonly List<Place> Places = new List<Place>();
        TrafficSystem.Car cab; Vector3 destPos; float destS, t0, door, yaw, pitch; int fare; string destName; Transform doorL, doorR, cabin; float removeAt, seatY = 0.9f;
        TrafficSystem.Car leaving;

        void Awake() { Instance = this; }
        void Start()
        {
            var w = WorldData.Load();
            for (int z = 1; z <= 6; z++) Places.Add(new Place { name = w.districts[z], pos = w.ZoneCentre(z) });
            Places.Add(new Place { name = "Scallywag Tower", pos = new Vector3(w.tower.x, 0, w.tower.z) });
            Places.RemoveAll(p => !OpenRoam.Allows(p.pos));   // Open Roam: only Brickell and Downtown
        }

        public bool Free => GameBootstrap.Instance && GameBootstrap.Instance.CharacterId == "proph";
        public Vector3? CabPosition => cab != null && phase != Phase.Riding && phase != Phase.Exit ? cab.pos : (Vector3?)null;
        public string Status => phase switch { Phase.Arriving => "Your Uzer is on its way", Phase.Waiting => "Your Uzer is here: walk to it", Phase.Walk => "Boarding…", Phase.Open => "Boarding…", Phase.Riding => $"Riding to {destName}  ·  T to get out", _ => "" };

        public int FareTo(int place)
        {
            var ts = TrafficSystem.Instance; var gb = GameBootstrap.Instance; if (ts == null || gb == null) return 0;
            return Mathf.CeilToInt(4 + 3 * (Places[place].pos - gb.Player.transform.position).magnitude * 1.3f / 1000f);
        }

        public string Call(int place)
        {
            var ts = TrafficSystem.Instance; var gb = GameBootstrap.Instance; if (ts == null || ts.LaneTotal == 0) return "Uzer is offline";
            if (phase != Phase.Idle) return "You already have a ride";
            fare = FareTo(place); if (!Free && GameState.Cash < fare) return $"You need ${fare}";
            var pp = gb.Player.transform.position;
            int pick = ts.NearestLane(pp, out float ps); if (pick < 0) return "No street nearby";
            destPos = Places[place].pos; destName = Places[place].name;
            // Start a few blocks away on a lane that can reach the pickup.
            List<int> route = null; float startS = 0; var rnd = new System.Random();
            for (int k = 0; k < 60 && route == null; k++)
            {
                var a = Random.insideUnitCircle.normalized * Random.Range(140f, 240f); int li = ts.NearestLane(pp + new Vector3(a.x, 0, a.y), out startS);
                if (li < 0 || li == pick) continue; var r = ts.Route(li, pick); if (r != null && ts.RouteLength(r) < 900) route = r;
            }
            if (route == null) { route = new List<int> { pick }; startS = Mathf.Max(0, ps - 60); }
            cab = ts.AddRouted(route, startS, Mathf.Max(0.5f, ps - 3.5f), true); Dress(cab.t);
            phase = Phase.Arriving; GameState.ShowBanner($"Uzer to {destName} · {(Free ? "FREE" : "$" + fare)}"); Sfx.Ui(990);
            return null;
        }

        void Dress(Transform t)
        {
            var wa = WorldAssets.Instance; if (wa == null || wa.cube == null) return;
            Transform Box(string n, Vector3 p, Vector3 s, Material m, Transform parent) { var g = new GameObject(n); g.transform.SetParent(parent, false); g.transform.localPosition = p; g.transform.localScale = s; g.AddComponent<MeshFilter>().sharedMesh = wa.cube; g.AddComponent<MeshRenderer>().sharedMaterial = m; return g.transform; }
            var hull = t.GetComponent<BoxCollider>(); float h = hull ? hull.size.y : 1.2f, hw = hull ? hull.size.x / 2 : 1f, hl = hull ? hull.size.z / 2 : 2.3f; seatY = h * 0.72f;
            var sign = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(sign.GetComponent<Collider>()); sign.transform.SetParent(t, false); sign.transform.localPosition = new Vector3(0, h + 0.22f, -0.2f); sign.transform.localScale = new Vector3(1.2f, 0.32f, 1);
            var m2 = new Material(wa.headlight); m2.SetTexture("_UnlitColorMap", PixelFont.Texture("UZER", Color.black, new Color(1f, 0.8f, 0f))); m2.SetColor("_UnlitColor", Color.white * 3f); sign.GetComponent<Renderer>().sharedMaterial = m2;
            var back = Instantiate(sign, t); back.transform.localRotation = Quaternion.Euler(0, 180, 0);
            // Rear doors hinge at their front edge.
            var pl = new GameObject("DoorL").transform; pl.SetParent(t, false); pl.localPosition = new Vector3(-hw - 0.02f, h * 0.5f, -0.1f); Box("panel", new Vector3(0, 0, -0.55f), new Vector3(0.05f, h * 0.7f, 1.1f), wa.cabLivery, pl); doorL = pl;
            var pr = new GameObject("DoorR").transform; pr.SetParent(t, false); pr.localPosition = new Vector3(hw + 0.02f, h * 0.5f, -0.1f); Box("panel", new Vector3(0, 0, -0.55f), new Vector3(0.05f, h * 0.7f, 1.1f), wa.cabLivery, pr); doorR = pr;
            // What the passenger sees of the car: bonnet, dash and pillars, with large open windows. No front seats, no driver.
            cabin = new GameObject("Cabin").transform; cabin.SetParent(t, false); cabin.gameObject.SetActive(false); float y0 = seatY - 0.42f;
            Box("bonnet", new Vector3(0, y0 - 0.12f, hl * 0.72f), new Vector3(hw * 1.9f, 0.1f, hl * 0.55f), wa.cabLivery, cabin); Box("dash", new Vector3(0, y0, hl * 0.42f), new Vector3(hw * 1.9f, 0.2f, 0.3f), wa.metalDark, cabin);
            Box("pillarL", new Vector3(-hw + 0.03f, y0 + 0.5f, hl * 0.4f), new Vector3(0.06f, 1.0f, 0.06f), wa.metalDark, cabin); Box("pillarR", new Vector3(hw - 0.03f, y0 + 0.5f, hl * 0.4f), new Vector3(0.06f, 1.0f, 0.06f), wa.metalDark, cabin);
            Box("header", new Vector3(0, y0 + 1.0f, hl * 0.4f), new Vector3(hw * 2, 0.05f, 0.1f), wa.metalDark, cabin); Box("sillL", new Vector3(-hw, y0 - 0.1f, 0), new Vector3(0.08f, 0.25f, hl * 1.2f), wa.metalDark, cabin); Box("sillR", new Vector3(hw, y0 - 0.1f, 0), new Vector3(0.08f, 0.25f, hl * 1.2f), wa.metalDark, cabin);
            Box("meter", new Vector3(hw * 0.45f, y0 + 0.16f, hl * 0.41f), new Vector3(0.14f, 0.05f, 0.02f), wa.signalGreen, cabin);
        }

        void Update()
        {
            var gb = GameBootstrap.Instance; var ts = TrafficSystem.Instance; if (gb == null || ts == null) return; var pc = gb.Player;
            if (leaving != null && Time.time > removeAt) { ts.Remove(leaving); leaving = null; }
            if (cab == null) return;
            bool kerbRight = true;
            Vector3 right = new Vector3(cab.fwd.z, 0, -cab.fwd.x), doorPos = cab.pos + right * (kerbRight ? 1.9f : -1.9f) - cab.fwd * 0.6f; doorPos.y = pc.transform.position.y;
            switch (phase)
            {
                case Phase.Arriving: if (cab.arrived) { phase = Phase.Waiting; cab.hold = true; GameState.ShowBanner("Your Uzer has arrived"); Sfx.Ui(1200); } break;
                case Phase.Waiting:
                    if ((pc.transform.position - cab.pos).magnitude < 22 && !pc.Flying) { phase = Phase.Walk; pc.InputLocked = true; pc.AutoTarget = doorPos; t0 = Time.time; }
                    break;
                case Phase.Walk:
                    pc.AutoTarget = doorPos; door = Mathf.MoveTowards(door, 1, Time.deltaTime * 1.8f);
                    if ((pc.transform.position - doorPos).magnitude < 0.9f || Time.time - t0 > 14) { phase = Phase.Open; t0 = Time.time; pc.AutoTarget = null; }
                    break;
                case Phase.Open:
                    door = Mathf.MoveTowards(door, 1, Time.deltaTime * 2.5f);
                    if (Time.time - t0 > 0.9f)
                    {
                        if (!Free) GameState.Cash -= fare;
                        var route = ts.RouteToward(cab.lane, destPos, out destS);
                        if (route == null) { Debug.LogWarning("[uzer] no route from lane " + cab.lane); GameState.ShowBanner("No route: ride cancelled"); if (!Free) GameState.Cash += fare; pc.InputLocked = false; Finish(ts); break; }
                        ts.Reroute(cab, route, destS); cab.hold = false;
                        pc.Frozen = true; foreach (var r in pc.GetComponentsInChildren<Renderer>()) r.enabled = false; pc.GetComponent<CharacterController>().enabled = false;
                        if (PlayerCamera.Instance) PlayerCamera.Instance.Override = true; cabin.gameObject.SetActive(true);
                        foreach (var r in cab.t.GetComponentsInChildren<MeshRenderer>()) r.enabled = r.transform.IsChildOf(cabin);
                        yaw = 0; pitch = 0; phase = Phase.Riding;
                    }
                    break;
                case Phase.Riding:
                    door = Mathf.MoveTowards(door, 0, Time.deltaTime * 2.5f);
                    pc.transform.position = cab.pos;
                    if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame) cab.hold = true;
                    if (cab.arrived || cab.hold && cab.v < 0.1f) { phase = Phase.Exit; t0 = Time.time; cab.hold = true; }
                    break;
                case Phase.Exit:
                    door = Mathf.MoveTowards(door, 1, Time.deltaTime * 2.5f);
                    if (Time.time - t0 > 0.8f)
                    {
                        cabin.gameObject.SetActive(false); foreach (var r in cab.t.GetComponentsInChildren<MeshRenderer>()) r.enabled = true;
                        if (PlayerCamera.Instance) PlayerCamera.Instance.Override = false;
                        pc.GetComponent<CharacterController>().enabled = true; pc.Teleport(new Vector3(doorPos.x, cab.pos.y + 0.4f, doorPos.z), Mathf.Atan2(cab.fwd.x, cab.fwd.z) * Mathf.Rad2Deg);
                        foreach (var r in pc.GetComponentsInChildren<Renderer>()) r.enabled = true; pc.Frozen = false; pc.InputLocked = false;
                        GameState.ShowBanner(cab.arrived ? $"Arrived: {destName}" : "Ride ended"); Finish(ts);
                    }
                    break;
            }
            if (doorL) { doorL.localRotation = Quaternion.Euler(0, -door * 70, 0); doorR.localRotation = Quaternion.Euler(0, door * 70, 0); }
        }

        void Finish(TrafficSystem ts) { door = 0; if (cab != null) { cab.hold = false; cab.route = null; leaving = cab; removeAt = Time.time + 20; } cab = null; phase = Phase.Idle; }

        // Passenger view from the rear seat; the camera is placed after the cab has moved this frame, so it never shakes.
        void LateUpdate()
        {
            if (phase != Phase.Riding && phase != Phase.Exit || cab == null || cab.t == null) return; var cam = Camera.main; if (cam == null) return;
            var d = GameInput.Look.ReadValue<Vector2>() * GameState.Sensitivity; if (Cursor.lockState == CursorLockMode.Locked) { yaw = Mathf.Clamp(yaw + d.x, -150, 150); pitch = Mathf.Clamp(pitch - d.y, -35, 40); }
            cam.transform.SetPositionAndRotation(cab.t.TransformPoint(new Vector3(0.36f, seatY, -0.55f)), cab.t.rotation * Quaternion.Euler(pitch, yaw, 0)); cam.fieldOfView = 68;
        }

        public string Test(int place) { var r = Call(place); return r ?? "called " + Places[place].name + " fare " + fare; }
        public string State() => $"{phase} cab {(cab != null ? cab.pos + " v " + cab.v.ToString("F1") + " arrived " + cab.arrived + " lane " + cab.routeAt + "/" + (cab.route != null ? cab.route.Count : 0) : "none")}";
    }
}
