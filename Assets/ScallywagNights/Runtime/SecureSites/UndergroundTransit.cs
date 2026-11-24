using System.Collections;
using ScallywagNights.Game;
using ScallywagNights.Player;
using ScallywagNights.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.SecureSites
{
    internal sealed class UndergroundTransit : MonoBehaviour
    {
        sealed class Station
        {
            internal readonly string Name;
            internal readonly Vector3 Surface;
            internal Vector3? Entrance;
            internal Vector3 Vault => Surface + new Vector3(52000, -135, 0);
            internal Vector3 Bay => Vault + Vector3.forward * 8;
            internal Vector3 Lift => Vault + Vector3.left * 8;
            internal Station(string name, float x, float z) { Name = name; Surface = new Vector3(x, 0, z); }
        }

        readonly Station[] stations = {
            new("Bobby's HQ", 1054.6f, 77), new("Brickell", 2585, -491),
            new("Downtown", 2840.824f, 934.761f), new("Overtown", 1606.394f, 2130.684f),
            new("Edgewater", 3238.641f, 2797.609f), new("Miami Beach", 8578, 2471),
            new("Hialeah", -6112, 10114), new("Coconut Grove", -1904, -4178)
        };

        static UndergroundTransit instance;
        internal static bool Inside => instance && instance.rider &&
            instance.rider.transform.position.x > 44000 && instance.rider.transform.position.y < -100;
        internal static Vector3 SavePosition(Vector3 fallback) =>
            Inside && instance.origin.HasValue ? instance.origin.Value : fallback;

        PlayerController rider;
        Vector3? origin;
        Transform network, shuttle, beacon;
        WorldAssets art;
        int current, selected;
        bool travelling;
        float nextLookup;
        string ownedPrompt;

        void Awake() => instance = this;
        void OnDestroy() { if (instance == this) instance = null; }

        internal static bool Access(Actor actor) => actor && !actor.dead && actor.faction == Factions.Scallywags;

        void Update()
        {
            ClearPrompt();
            if (beacon) beacon.gameObject.SetActive(false);
            var game = GameBootstrap.Instance;
            if (!game || !game.Player || !game.City || Story.MainMenu.Open || travelling) return;
            var pc = game.Player;
            if (!Inside && rider) { rider = null; origin = null; }
            if (Inside && !Access(pc.GetComponent<Actor>()))
            {
                StartCoroutine(Surface(current, true));
                return;
            }
            if (!Access(pc.GetComponent<Actor>()) || pc.InputLocked || pc.Frozen || pc.Flying ||
                PlayerVehicle.Driving || Cursor.lockState != CursorLockMode.Locked || Story.Dialogue.Active || Story.Cinematics.Playing) return;
            if (Inside)
            {
                var station = stations[current];
                Vector3 at = pc.transform.position;
                if (at.y < station.Vault.y - 4) { pc.Teleport(station.Vault + Vector3.up * .08f, 0); return; }
                if ((at - station.Lift).sqrMagnitude < 7f)
                {
                    Offer("E / Y · Return to street");
                    if (GameInput.Interact.WasPressedThisFrame()) StartCoroutine(Surface(current, false));
                }
                else if ((at - station.Bay).sqrMagnitude < 18f)
                {
                    var keyboard = Keyboard.current;
                    if (keyboard?.leftArrowKey.wasPressedThisFrame == true) Cycle(-1);
                    if (keyboard?.rightArrowKey.wasPressedThisFrame == true) Cycle(1);
                    Offer("← / → · Select destination   E / Y · Board tunnel shuttle to " + stations[selected].Name);
                    if (GameInput.Interact.WasPressedThisFrame()) StartCoroutine(Ride(selected));
                }
                return;
            }
            if (SecureSiteManager.Inside || Underwater.SeaDwellerCityManager.Away || MirrorCity.ActiveStreet) return;
            for (int i = 1; i < stations.Length; i++)
            {
                var station = stations[i];
                if ((pc.transform.position - station.Surface).sqrMagnitude > 80 * 80) continue;
                if (!station.Entrance.HasValue && Time.unscaledTime >= nextLookup)
                {
                    nextLookup = Time.unscaledTime + .6f;
                    if (TryLift(station, game.City, out var point)) station.Entrance = point;
                }
                if (!station.Entrance.HasValue) continue;
                ShowBeacon(station.Entrance.Value);
                if ((pc.transform.position - station.Entrance.Value).sqrMagnitude >= 6f) continue;
                Offer("E / Y · Scallywag covert lift");
                if (GameInput.Interact.WasPressedThisFrame()) Enter(pc, i, station.Entrance.Value);
                break;
            }
        }

        void ShowBeacon(Vector3 point)
        {
            if (!beacon)
            {
                art = WorldAssets.Instance;
                if (!art || !art.cube) return;
                beacon = new GameObject("Scallywag lift trace").transform;
                beacon.SetParent(transform, false);
                Part(beacon, "Concealed lift border", new(0, .012f, 0), new(1.25f, .02f, 1.25f), art.metalDark, false);
                Part(beacon, "Scallywag clearance indicator", new(0, .032f, -.49f), new(.75f, .016f, .045f), art.neonCyan, false);
            }
            beacon.position = point - Vector3.up * .07f;
            beacon.gameObject.SetActive(true);
        }

        internal static void FromNexus()
        {
            var pc = GameBootstrap.Instance?.Player;
            if (instance && SecureSiteManager.Inside && pc && Access(pc.GetComponent<Actor>()))
                instance.Enter(pc, 0, SecureSiteManager.SavePosition(pc.transform.position));
        }

        void Enter(PlayerController pc, int station, Vector3 entry)
        {
            if (!Access(pc.GetComponent<Actor>()) || travelling || !Prepare()) return;
            rider = pc;
            origin = entry;
            current = station;
            selected = (current + 1) % stations.Length;
            ClearPrompt();
            pc.Teleport(stations[station].Vault + Vector3.up * .1f, 0);
            GameState.ShowBanner("SCALLYWAG TRANSIT · " + stations[station].Name, 3);
        }

        void Cycle(int direction)
        {
            do { selected = (selected + direction + stations.Length) % stations.Length; }
            while (selected == current);
            Sfx.Ui(720);
        }

        bool Prepare()
        {
            if (network) return true;
            art = WorldAssets.Instance;
            if (!art || !art.cube) return false;
            network = new GameObject("Scallywag restricted underground network").transform;
            network.SetParent(transform, false);
            foreach (var station in stations) BuildStation(station);
            for (int i = 1; i < stations.Length; i++) Tunnel(stations[0].Bay, stations[i].Bay);
            return true;
        }

        void BuildStation(Station station)
        {
            var root = new GameObject(station.Name + " · covert headquarters").transform;
            root.SetParent(network, true);
            root.position = station.Vault;
            Part(root, "Sealed vault floor", new(0, -.26f, 0), new(26, .52f, 26), art.storeFloor);
            Part(root, "Blast ceiling", new(0, 6, 0), new(26, .4f, 26), art.metalDark);
            Part(root, "Service wall", new(0, 3f, -13), new(26, 6, .55f), art.metalDark);
            foreach (float side in new float[] { -1, 1 })
            {
                Part(root, "Armored equipment bank", new(side * 12.5f, 2, -2), new(.65f, 4, 16), art.metalDark);
                Part(root, "Vault canopy", new(side * 6, 5.6f, -2), new(.22f, .13f, 19), art.neonCyan, false);
            }
            Part(root, "Street lift landing", new(-8, .015f, 0), new(3.5f, .025f, 3.5f), art.storeTrim, false);
            Part(root, "Shuttle boarding stripe", new(0, .015f, 8), new(5.2f, .025f, 3), art.neonCyan, false);
            Part(root, "Dispatch desk", new(2.5f, .49f, 8), new(1.15f, .96f, .85f), art.metalDark);
            Part(root, "Dispatch display", new(2.5f, .99f, 8), new(.91f, .07f, .71f), art.neonCyan, false);
            foreach (var point in new[] { new Vector3(0, 4.6f, -5), new Vector3(0, 4.6f, 7) })
            {
                var lamp = new GameObject("Vault light").AddComponent<Light>();
                lamp.transform.SetParent(root, false);
                lamp.transform.localPosition = point;
                lamp.type = LightType.Point;
                lamp.lightUnit = UnityEngine.Rendering.LightUnit.Lumen;
                lamp.intensity = 2100;
                lamp.range = 19;
                lamp.color = new Color(.6f, .86f, 1);
                if (!lamp.GetComponent<HDAdditionalLightData>()) lamp.gameObject.AddComponent<HDAdditionalLightData>();
            }
        }

        void Tunnel(Vector3 from, Vector3 to)
        {
            var root = new GameObject("Armored transit conduit").transform;
            root.SetParent(network, true);
            root.SetPositionAndRotation((from + to) / 2, Quaternion.LookRotation(to - from));
            float length = Vector3.Distance(from, to);
            Part(root, "Trackbed", new(0, -.45f, 0), new(6.5f, .7f, length), art.storeFloor);
            Part(root, "Vault roof", new(0, 4.4f, 0), new(6.5f, .35f, length), art.metalDark);
            foreach (float sign in new float[] { -1, 1 })
            {
                Part(root, "Pressure shell", new(sign * 3.2f, 2.1f, 0), new(.35f, 4.6f, length), art.metalDark);
                Part(root, "Guide light strip", new(sign * 2.94f, 1.2f, 0), new(.09f, .07f, length), art.neonCyan, false);
            }
            for (float z = -length / 2 + 32; z < length / 2 - 32; z += 124)
                Part(root, "Overhead signal", new(0, 4.17f, z), new(3.9f, .07f, .42f), art.storePanel, false);
        }

        void Part(Transform parent, string label, Vector3 at, Vector3 size, Material material, bool solid = true) =>
            SkydeckDestinations.Box(parent, label, at, size, material, art, solid);

        IEnumerator Ride(int destination)
        {
            travelling = true;
            ClearPrompt();
            var pc = rider;
            var controller = pc.GetComponent<CharacterController>();
            pc.Frozen = true;
            controller.enabled = false;
            shuttle = new GameObject("Scallywag shielded tunnel shuttle").transform;
            shuttle.SetParent(network, false);
            Part(shuttle, "Maglev belly", new(0, .34f, 0), new(2.8f, .55f, 5.8f), art.metalDark, false);
            Part(shuttle, "Cabin sides", new(0, .56f, -1.92f), new(2.7f, .89f, .45f), art.metalDark, false);
            Part(shuttle, "Concealed field rail", new(0, .22f, 2.5f), new(2.45f, .16f, .32f), art.neonCyan, false);
            var route = current == 0 || destination == 0
                ? new[] { stations[current].Bay, stations[destination].Bay }
                : new[] { stations[current].Bay, stations[0].Bay, stations[destination].Bay };
            GameState.ShowBanner("Shielded shuttle · " + stations[destination].Name, 3);
            Sfx.Ui(335);
            bool cleared = true;
            for (int i = 1; i < route.Length && cleared; i++)
            {
                Vector3 from = route[i - 1], to = route[i];
                var heading = Quaternion.LookRotation(to - from);
                float duration = Mathf.Max(4, Vector3.Distance(from, to) / 120);
                for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
                {
                    if (!pc || !Access(pc.GetComponent<Actor>())) { cleared = false; break; }
                    shuttle.SetPositionAndRotation(Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, elapsed / duration)), heading);
                    pc.transform.position = shuttle.position + Vector3.up * .72f;
                    yield return null;
                }
            }
            Destroy(shuttle.gameObject);
            shuttle = null;
            if (pc)
            {
                if (cleared) current = destination;
                selected = (current + 1) % stations.Length;
                pc.Teleport(stations[current].Vault + Vector3.up * .1f, 0);
                pc.Frozen = false;
                if (cleared) GameState.ShowBanner("Arrived · " + stations[current].Name, 3);
            }
            travelling = false;
        }

        IEnumerator Surface(int station, bool revoke)
        {
            travelling = true;
            ClearPrompt();
            var pc = rider;
            pc.Frozen = true;
            var city = GameBootstrap.Instance.City;
            var target = revoke && origin.HasValue ? origin.Value : stations[station].Surface;
            var focus = new GameObject("Private lift surface preload").transform;
            focus.position = target;
            city.focus = focus;
            var stop = Time.unscaledTime + 12;
            var landing = target;
            bool ready = false;
            while (pc && Time.unscaledTime < stop)
            {
                ready = revoke && origin.HasValue ? Ground(city, target, out landing) :
                    TryLift(stations[station], city, out landing);
                if (ready) break;
                yield return null;
            }
            city.focus = pc ? pc.transform : null;
            Destroy(focus.gameObject);
            if (pc)
            {
                pc.Frozen = false;
                if (ready)
                {
                    stations[station].Entrance = landing;
                    pc.Teleport(landing, pc.Yaw);
                    rider = null;
                    origin = null;
                }
                else GameState.ShowBanner("Surface lift unavailable · choose another station", 3);
            }
            travelling = false;
        }

        static bool TryLift(Station station, CityStreamer city, out Vector3 landing)
        {
            if (station.Entrance is { } located && Ground(city, located, out landing)) return true;
            foreach (var offset in LiftOffsets)
                if (Ground(city, station.Surface + offset, out landing)) return true;
            landing = default;
            return false;
        }

        static readonly Vector3[] LiftOffsets = {
            Vector3.zero, new(3,0,0), new(-3,0,0), new(0,0,3), new(0,0,-3),
            new(5,0,5), new(-5,0,5), new(5,0,-5), new(-5,0,-5),
            new(10,0,0), new(-10,0,0), new(0,0,10), new(0,0,-10),
            new(16,0,16), new(16,0,-16), new(-16,0,16), new(-16,0,-16)
        };

        static bool Ground(CityStreamer city, Vector3 point, out Vector3 at)
        {
            at = default;
            if (!city.HasGroundNear(point) || !Physics.Raycast(point + Vector3.up * 3, Vector3.down,
                out var hit, 4.5f, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) ||
                hit.normal.y < .86f || hit.point.y < -.03f ||
                hit.collider.name.Contains("Road") || hit.collider.name.Contains("Water")) return false;
            at = hit.point + Vector3.up * .08f;
            return !Physics.CheckCapsule(at + Vector3.up * .42f, at + Vector3.up * 1.48f, .32f,
                PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore);
        }

        void Offer(string text)
        {
            if (!string.IsNullOrEmpty(GameState.Prompt)) return;
            GameState.Prompt = ownedPrompt = text;
        }
        void ClearPrompt()
        {
            if (ownedPrompt != null && GameState.Prompt == ownedPrompt) GameState.Prompt = "";
            ownedPrompt = null;
        }
    }
}
