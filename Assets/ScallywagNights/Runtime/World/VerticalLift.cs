// Shared moving platform. Gates open only at the docked floor; legacy two-stop lifts use the same path.
using UnityEngine;
using UnityEngine.AI;
using ScallywagNights.Game;
using ScallywagNights.Player;

namespace ScallywagNights.World
{
    internal sealed class VerticalLift : MonoBehaviour
    {
        Transform platform;
        Collider[] gates;
        Renderer[] gateMeshes;
        string[] labels; float[] levels;
        Vector3 bottom;
        Quaternion heading;
        float height, goal, position, velocity;
        string prompt; int selected = -1, selectedFloor = -1;
        PlayerController rider;
        bool requiresStreamedGround = true;
        Vector3 riderOffset;

        NavMeshAgent passenger; int passengerFrom, passengerTo, passengerPhase, playerCall=-1;
        Vector3 passengerOffset; float passengerDeadline;
        internal float[] StopHeights => (float[])levels.Clone();
        internal Vector3 CabinAt(float floor) => bottom + Vector3.up*floor;
        internal Vector3 WaitingAt(int floor) => CabinAt(levels[floor]) + heading*new Vector3(0,.04f,-2.25f);
        internal bool IsUsing(NavMeshAgent agent) => passenger==agent;
        internal bool TryJourney(NavMeshAgent agent,int from,int to)
        {
            if(!agent || !agent.enabled || !agent.isOnNavMesh || from<0 || to<0 || from>=levels.Length || to>=levels.Length || from==to)return false;
            if(passenger)return passenger==agent;
            var gb=GameBootstrap.Instance;
            if(rider || gb&&gb.Player&&(gb.Player.transform.position-WaitingAt(from)).sqrMagnitude<16)return false;
            if((agent.transform.position-WaitingAt(from)).sqrMagnitude>1)return false;
            passenger=agent;passengerFrom=from;passengerTo=to;passengerPhase=0;passengerDeadline=Time.time+45;
            return true;
        }
        internal void CancelJourney(NavMeshAgent agent){if(passenger==agent)FinishPassenger(true);}
        void FinishPassenger(bool cancelled=false)
        {
            if(cancelled && passenger && passenger.enabled && passenger.isOnNavMesh && passengerPhase<2)passenger.SetDestination(WaitingAt(passengerFrom));
            if(passenger && !passenger.enabled && NavMesh.SamplePosition(passenger.transform.position,out var dock,.35f,NavMesh.AllAreas))
            {passenger.enabled=true;if(passenger.isOnNavMesh)passenger.Warp(dock.position);}
            passenger=null;passengerPhase=0;
        }
        void QueuePlayerCall(PlayerController player)
        {
            if(rider||player.Frozen||player.InputLocked||player.Flying)return;
            var local=Quaternion.Inverse(heading)*(player.transform.position-bottom);
            for(int floor=0;floor<levels.Length;floor++)
            {
                if(Mathf.Abs(local.y-levels[floor])>1.1f || local.x*local.x+(local.z+.7f)*(local.z+.7f)>2.3f*2.3f)continue;
                prompt=playerCall==floor?"Elevator requested · waiting for cabin":"E / Y · Call elevator · cabin in use";
                if(string.IsNullOrEmpty(GameState.Prompt))GameState.Prompt=prompt;
                if(GameInput.Interact.WasPressedThisFrame()){playerCall=floor;Sfx.Ui(700);}
                return;
            }
        }
        void PassengerAtDock(PlayerController player)
        {
            if(!passenger)return;
            if(!passenger.gameObject.activeInHierarchy){FinishPassenger(true);return;}
            if(passengerPhase!=2 && Time.time>passengerDeadline){FinishPassenger(true);return;}
            if(passengerPhase==0)
            {
                if((player.transform.position-WaitingAt(passengerFrom)).sqrMagnitude<16){FinishPassenger(true);return;}
                goal=levels[passengerFrom];
                if(Mathf.Abs(position-goal)<.05f && passenger.enabled && passenger.isOnNavMesh)
                {passenger.SetDestination(CabinAt(goal));passengerPhase=1;}
            }
            else if(passengerPhase==1)
            {
                if((passenger.transform.position-CabinAt(position)).sqrMagnitude<.36f)
                {
                    passengerOffset=passenger.transform.position-CabinAt(position);passenger.enabled=false;
                    goal=levels[passengerTo];passengerPhase=2;
                }
            }
            else if(passengerPhase==2 && Mathf.Abs(position-levels[passengerTo])<.05f)
            {
                passenger.transform.position=CabinAt(position)+passengerOffset;
                passenger.enabled=true;
                if(passenger.isOnNavMesh){passenger.Warp(passenger.transform.position);passenger.SetDestination(WaitingAt(passengerTo));passengerPhase=3;passengerDeadline=Time.time+15;}
                else FinishPassenger();
            }
            else if(passengerPhase==3 && (passenger.transform.position-WaitingAt(passengerTo)).sqrMagnitude<.25f)FinishPassenger();
        }

        internal static void Create(Transform parent, Vector3 lower, float travel, Quaternion rotation,
            string floorA, string floorB, bool requiresStreamedGround = true)
            => CreateStops(parent, lower, new[] { 0f, travel }, rotation, new[] { floorA, floorB }, requiresStreamedGround);

        internal static void CreateStops(Transform parent, Vector3 lower, float[] levels, Quaternion rotation,
            string[] labels, bool requiresStreamedGround = true)
        {
            if (levels == null || labels == null || levels.Length < 2 || labels.Length != levels.Length || levels[0] != 0) throw new System.ArgumentException("Lift stops require matching labels and a zero lower stop");
            for (int i = 1; i < levels.Length; i++) if (levels[i] <= levels[i - 1]) throw new System.ArgumentException("Lift stops must rise in order");
            var root = new GameObject(levels.Length == 2 ? "Two-stop elevator" : "Shared sky city elevator");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(lower, rotation);
            var lift = root.AddComponent<VerticalLift>();
            lift.bottom = lower;
            lift.requiresStreamedGround = requiresStreamedGround;
            lift.heading = rotation;
            lift.levels = (float[])levels.Clone(); lift.labels = (string[])labels.Clone();
            lift.height = levels[levels.Length - 1];
            lift.gates = new Collider[levels.Length]; lift.gateMeshes = new Renderer[levels.Length];
            var art = WorldAssets.Instance;
            lift.platform = Part(root.transform, "Elevator platform", new Vector3(0, -0.08f, 0), new Vector3(2.4f, 0.16f, 2.9f), art.metalDark);
            Part(lift.platform, "Cabin back rail", new Vector3(0, 5.75f, 0.47f), new Vector3(0.99f, 6.8f, 0.028f), art.storeTrim);
            for (int i = 0; i < levels.Length; i++)
            {
                float y = levels[i];
                var door = Part(root.transform, "Elevator gate", new Vector3(0, y + 0.7f, -1.45f),
                    new Vector3(2.4f, 1.4f, 0.09f), art.metalDark);
                lift.gates[i] = door.GetComponent<Collider>();
                lift.gateMeshes[i] = door.GetComponent<Renderer>();
                Part(root.transform, "Call light", new Vector3(-1.27f, y + 0.75f, -1.61f),
                    new Vector3(0.16f, 0.12f, 0.22f), art.neonCyan);
            }
            lift.SyncGates();
        }

        static Transform Part(Transform parent, string title, Vector3 local, Vector3 size, Material material)
        {
            var go = new GameObject(title);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = WorldAssets.Instance.cube;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            go.AddComponent<BoxCollider>();
            return go.transform;
        }

        void Update()
        {
            var gb = GameBootstrap.Instance;
            if (!gb || !gb.Player || !gb.City || (requiresStreamedGround && !gb.City.HasGroundNear(bottom))) return;
            var player = gb.Player;
            if(prompt!=null&&GameState.Prompt==prompt)GameState.Prompt="";prompt=null;
            bool moving = Mathf.Abs(goal - position) > 0.015f;
            if (moving)
            {
                position = Mathf.SmoothDamp(position, goal, ref velocity, 0.34f, Mathf.Clamp(height / 3.1f, 2.2f, 22f));
                platform.position = bottom + Vector3.up * (position - 0.08f);
                if (rider) rider.transform.position = bottom + Vector3.up * position + riderOffset;
                if(passenger && passengerPhase==2)passenger.transform.position=CabinAt(position)+passengerOffset;
                SyncGates();
                QueuePlayerCall(player);
                return;
            }
            position = goal; platform.position = bottom + Vector3.up * (goal - .08f); SyncGates();
            if (rider)
            {
                var at = bottom + Vector3.up * goal + riderOffset;
                rider.Frozen = false;
                rider.Teleport(at, rider.Yaw);
                rider = null;
                Sfx.Ui(1040);
            }
            PassengerAtDock(player);
            if(passenger){QueuePlayerCall(player);return;}
            if(playerCall>=0)
            {
                goal=levels[playerCall];playerCall=-1;SyncGates();
                if(Mathf.Abs(goal-position)>.015f)return;
            }
            var local = Quaternion.Inverse(heading) * (player.transform.position - bottom);
            int floor = -1;
            for (int i = 0; i < levels.Length; i++) if (Mathf.Abs(local.y - levels[i]) < 1.1f) { floor = i; break; }
            bool near = floor >= 0 && local.x * local.x + (local.z + 0.7f) * (local.z + 0.7f) < 2.3f * 2.3f;
            if (prompt != null && GameState.Prompt == prompt) GameState.Prompt = "";
            prompt = null;
            if (!near || player.Frozen || player.InputLocked || player.Flying) return;
            float level = levels[floor];
            if (selectedFloor != floor) { selectedFloor = floor; selected = (floor + 1) % levels.Length; }
            int destination = levels.Length > 2 ? selected : 1 - floor;
            bool docked = Mathf.Abs(position - level) < 0.1f;
            bool aboard = Mathf.Abs(local.x) < 0.9f && local.z > -1.2f && local.z < 1.1f;
            if (docked && !aboard) return;
            if (docked && levels.Length > 2)
            {
                var keyboard = UnityEngine.InputSystem.Keyboard.current;
                int direction = keyboard != null && keyboard.upArrowKey.wasPressedThisFrame ? 1 : keyboard != null && keyboard.downArrowKey.wasPressedThisFrame ? -1 : 0;
                if (direction != 0)
                {
                    do { selected = (selected + direction + levels.Length) % levels.Length; } while (selected == floor);
                    destination = selected;
                }
            }
            prompt = docked ? $"E / Y · Elevator to {labels[destination]}" + (levels.Length > 2 ? " · ↑↓ choose floor" : "") : "E / Y · Call elevator";
            if (string.IsNullOrEmpty(GameState.Prompt)) GameState.Prompt = prompt;
            if (!GameInput.Interact.WasPressedThisFrame()) return;
            goal = docked ? levels[destination] : level;
            if (docked)
            {
                rider = player;
                riderOffset = player.transform.position - bottom - Vector3.up * level;
                rider.Frozen = true;
                rider.GetComponent<CharacterController>().enabled = false;
            }
            if (GameState.Prompt == prompt) GameState.Prompt = "";
            Sfx.Ui(700);
        }

        void SyncGates()
        {
            for (int i = 0; i < levels.Length; i++)
            {
                bool closed = Mathf.Abs(position - levels[i]) > 0.1f || Mathf.Abs(goal - position) > 0.1f;
                gates[i].enabled = closed;
                gateMeshes[i].enabled = closed;
            }
        }

        void OnDestroy()
        {
            if (prompt != null && GameState.Prompt == prompt) GameState.Prompt = "";
            FinishPassenger();
            if (!rider) return;
            rider.Frozen = false;
            var body = rider.GetComponent<CharacterController>();
            if (body) body.enabled = true;
        }
    }
}
