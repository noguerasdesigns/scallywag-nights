using System;
using System.Collections;
using UnityEngine;
using ScallywagNights.Game;
using ScallywagNights.Player;
using ScallywagNights.World;

namespace ScallywagNights.SecureSites
{
    public enum VeyrShip { ShroudedCrown, Sovereign, Obelisk, Harbinger, Watcher }

    public static class VeyrAuthorization
    {
        // Omar is an alias of canon ID bully. Display names and aliases are never accepted.
        public static bool Allows(string characterId) => characterId is "bobbybeyond" or "bob" or "bully" or "proph";

        public static bool Allows(Actor actor) => actor && !actor.dead && Allows(actor.characterId);
    }

    internal sealed class SecureSiteManager : MonoBehaviour
    {
        internal static SecureSiteManager Instance { get; private set; }
        static readonly Vector3[] AccessCandidates = {
            new(1055,0,84),new(1054.6f,0,77),new(1053.1f,0,84),new(1051.8f,0,72)
        };
        internal static readonly string[] FloorNames = {
            "Security and Access", "Hacker Operations", "Borg Engineering", "Scallywag Nexus", "Bobby's Command"
        };
        internal static readonly string[] ShipNames = {
            "The Shrouded Crown", "The Sovereign", "The Obelisk", "The Harbinger", "The Watcher"
        };

        internal static bool Inside => Instance && Instance.level && Instance.player &&
            Instance.player.transform.position.x > 18500 && Instance.player.transform.position.x < 19500;
        internal static Vector3 SavePosition(Vector3 at) => Inside ? Instance.returnAt : at;
        internal static string Location => Inside ? Instance.level.Title : null;

        SecureSiteLevel level;
        PlayerController player;
        Vector3 access, returnAt;
        float returnYaw, nextScan;
        bool accessReady, transferring, clearance;
        string prompt;
        int floor = -1;
        VeyrShip? ship;

        void Awake() => Instance = this;

        void Update()
        {
            var game = GameBootstrap.Instance;
            if (!game || !game.Player || !game.City || Story.MainMenu.Open || transferring) return;
            var current = game.Player;
            if (level && !Inside) Retire();
            if (current.InputLocked || current.Frozen || Cursor.lockState != CursorLockMode.Locked ||
                Underwater.SeaDwellerCityManager.Away)
            {
                Offer(null);
                return;
            }

            if (Inside)
            {
                var at = current.transform.position;
                if(at.y < level.transform.position.y-4)
                {
                    current.Teleport(level.Arrival,0);
                    return;
                }
                bool pressed = GameInput.Interact.WasPressedThisFrame();
                if (ship.HasValue && !VeyrAuthorization.Allows(current.GetComponent<Actor>()))
                {
                    StartCoroutine(ReturnToCity());
                    return;
                }
                Offer(level.Interact(at, pressed));
                return;
            }

            if (!accessReady && Time.unscaledTime >= nextScan &&
                (current.transform.position - AccessCandidates[0]).sqrMagnitude < 140 * 140)
                ResolveAccess(game.City);

            bool close = accessReady && (access - current.transform.position).sqrMagnitude < 2.5f * 2.5f;
            if (!close)
            {
                Offer(null);
                return;
            }
            if (!Staff(current))
            {
                Offer(null);
                if (GameInput.Interact.WasPressedThisFrame())
                    GameState.ShowBanner("Building service access · Biometric signature unrecognized", 3);
                return;
            }

            Offer("E / Y · Scan into building service elevator");
            if (!GameInput.Interact.WasPressedThisFrame()) return;
            player = current;
            returnAt = access;
            returnYaw = player.Yaw;
            StartCoroutine(Load(0, null));
        }

        static bool Staff(PlayerController candidate)
        {
            var actor = candidate.GetComponent<Actor>();
            return actor && !actor.dead && actor.faction == Factions.Scallywags;
        }

        void ResolveAccess(CityStreamer city)
        {
            nextScan = Time.unscaledTime + 1f;
            foreach (var sample in AccessCandidates)
            {
                if (!city.HasGroundNear(sample)) continue;
                if (!Physics.Raycast(sample + Vector3.up * 2, Vector3.down, out var hit, 3,
                    PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (!hit.collider.name.StartsWith("Land ", StringComparison.Ordinal) ||
                    hit.normal.y < .92f) continue;
                var at = hit.point + Vector3.up * .12f;
                if (Physics.CheckCapsule(at + Vector3.up * .36f, at + Vector3.up * 1.42f, .32f,
                    PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.Raycast(at + Vector3.up, Vector3.right, out var wall, 6,
                        PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) ||
                    !wall.collider.name.StartsWith("Ground floors ", StringComparison.Ordinal)) continue;
                access = at;
                accessReady = true;
                break;
            }
        }

        internal void SelectFloor(int selected)
        {
            if (!clearance) { GameState.ShowBanner("B1 biometric clearance required",3); return; }
            if (transferring || !Inside || ship.HasValue || !Staff(player) ||
                selected < 0 || selected >= FloorNames.Length || selected == floor) return;
            StartCoroutine(Load(selected, null));
        }

        internal void SetClearance(bool granted) => clearance=granted;

        internal void Leave()
        {
            if (!transferring && Inside) StartCoroutine(ReturnToCity());
        }

        // Used only by an authored locator below a real ship, or an isolated editor QA locator.
        internal bool TryBeam(VeyrBoardingPoint point, PlayerController candidate)
        {
            if (!point || !point.Available || transferring || Inside || !candidate || candidate.Frozen ||
                candidate.InputLocked || Underwater.SeaDwellerCityManager.Away ||
                candidate != GameBootstrap.Instance.Player ||
                (candidate.transform.position-point.transform.position).sqrMagnitude > point.AdmissionRadiusSquared ||
                !VeyrAuthorization.Allows(candidate.GetComponent<Actor>())) return false;

            player = candidate;
            returnAt = candidate.transform.position;
            returnYaw = candidate.Yaw;
            StartCoroutine(Board(point, candidate));
            return true;
        }

        IEnumerator Board(VeyrBoardingPoint point, PlayerController rider)
        {
            transferring = true;
            rider.Frozen = true;
            var body = rider.GetComponent<CharacterController>();
            Vector3 from = rider.transform.position;
            float rise = 4;
            if (Physics.SphereCast(from+Vector3.up*1.6f,.36f,Vector3.up,out var obstruction,5,
                PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore))
                rise = Mathf.Max(0,obstruction.distance-.38f);
            body.enabled = false;
            point.SetBeam(true);
            GameState.ShowBanner("Veyr neural signature verified", 2);
            for (float elapsed = 0; elapsed < 1.1f; elapsed += Time.unscaledDeltaTime)
            {
                if (!rider || !point) break;
                rider.transform.position = from + Vector3.up * (rise*Mathf.SmoothStep(0,1,elapsed/1.1f));
                yield return null;
            }
            if (point) point.SetBeam(false);
            if (!rider) { transferring=false; yield break; }
            body.enabled = true;
            if (!point || !point.Available || !VeyrAuthorization.Allows(rider.GetComponent<Actor>()))
            {
                rider.Teleport(returnAt,returnYaw);
                rider.Frozen=false;
                transferring=false;
                yield break;
            }
            yield return Load(-1,point.Ship);
        }

        IEnumerator Load(int selected, VeyrShip? destination)
        {
            transferring=true;
            player.Frozen=true;
            Offer(null);
            if (level)
            {
                level.gameObject.SetActive(false);
                Destroy(level.gameObject);
            }
            floor=selected;
            ship=destination;
            string title=ship.HasValue ? ShipNames[(int)ship.Value] : $"B{floor+1} · {FloorNames[floor]}";
            var root=new GameObject(title);
            root.transform.SetParent(transform,false);
            root.transform.position=new Vector3(19000,ship.HasValue ? 410 : -180-floor*23,520);
            level=root.AddComponent<SecureSiteLevel>();
            GameState.ShowBanner(ship.HasValue ? "Veyr transit · "+title : "Pressure lift · "+title,2.2f);
            Sfx.Ui(ship.HasValue ? 484 : 165);
            yield return level.Build(title,floor,ship);
            Physics.SyncTransforms();
            if (player)
            {
                player.Teleport(level.Arrival,0);
                player.Frozen=false;
            }
            transferring=false;
        }

        IEnumerator ReturnToCity()
        {
            transferring=true;
            player.Frozen=true;
            Offer(null);
            var streamer=GameBootstrap.Instance.City;
            var loading=new GameObject("Secure site return focus").transform;
            loading.position=returnAt;
            streamer.focus=loading;
            float limit=Time.unscaledTime+12;
            while (!streamer.HasGroundNear(returnAt) && Time.unscaledTime<limit && player)
                yield return null;
            if (player)
            {
                streamer.focus=player.transform;
                player.Frozen=false;
                if (streamer.HasGroundNear(returnAt))
                {
                    player.Teleport(returnAt,returnYaw);
                    Retire();
                }
                else GameState.ShowBanner("Return area still streaming · try again",3);
            }
            else streamer.focus=null;
            Destroy(loading.gameObject);
            transferring=false;
        }

        void Offer(string text)
        {
            if (prompt!=null && GameState.Prompt==prompt) GameState.Prompt="";
            prompt=text;
            if (text!=null && string.IsNullOrEmpty(GameState.Prompt)) GameState.Prompt=text;
        }

        void Retire()
        {
            if (level) { level.gameObject.SetActive(false); Destroy(level.gameObject); }
            level=null;
            ship=null;
            floor=-1;
            clearance=false;
            Offer(null);
        }

        void OnDestroy() { if (Instance==this) Instance=null; }

        public static string Status()
        {
            if (!Instance) return "Secure site manager inactive";
            return Inside ? $"{Instance.level.Title} • {Instance.level.Counts}" :
                $"Surface • 777 SW 9th Ave access admitted={Instance.accessReady}, position={Instance.access}";
        }
    }
}
