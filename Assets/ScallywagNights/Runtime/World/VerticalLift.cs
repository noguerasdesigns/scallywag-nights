// Two-stop moving platform. Both call stations function and gates open only at the docked floor.
using UnityEngine;
using ScallywagNights.Game;
using ScallywagNights.Player;

namespace ScallywagNights.World
{
    internal sealed class VerticalLift : MonoBehaviour
    {
        Transform platform;
        readonly Collider[] gates = new Collider[2];
        readonly Renderer[] gateMeshes = new Renderer[2];
        readonly string[] labels = new string[2];
        Vector3 bottom;
        Quaternion heading;
        float height, goal, position, velocity;
        string prompt;
        PlayerController rider;
        bool requiresStreamedGround = true;
        Vector3 riderOffset;

        internal static void Create(Transform parent, Vector3 lower, float travel, Quaternion rotation,
            string floorA, string floorB, bool requiresStreamedGround = true)
        {
            var root = new GameObject("Two-stop elevator");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(lower, rotation);
            var lift = root.AddComponent<VerticalLift>();
            lift.bottom = lower;
            lift.requiresStreamedGround = requiresStreamedGround;
            lift.heading = rotation;
            lift.height = travel;
            lift.labels[0] = floorA;
            lift.labels[1] = floorB;
            var art = WorldAssets.Instance;
            lift.platform = Part(root.transform, "Elevator platform", new Vector3(0, -0.08f, 0), new Vector3(2.4f, 0.16f, 2.9f), art.metalDark);
            Part(lift.platform, "Cabin back rail", new Vector3(0, 5.75f, 0.47f), new Vector3(0.99f, 6.8f, 0.028f), art.storeTrim);
            for (int i = 0; i < 2; i++)
            {
                float y = i * travel;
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
            bool moving = Mathf.Abs(goal - position) > 0.015f;
            if (moving)
            {
                position = Mathf.SmoothDamp(position, goal, ref velocity, 0.34f, Mathf.Clamp(height / 3.1f, 2.2f, 22f));
                platform.position = bottom + Vector3.up * (position - 0.08f);
                if (rider) rider.transform.position = bottom + Vector3.up * position + riderOffset;
                SyncGates();
                return;
            }
            if (rider)
            {
                var at = bottom + Vector3.up * goal + riderOffset;
                rider.Frozen = false;
                rider.Teleport(at, rider.Yaw);
                rider = null;
                Sfx.Ui(1040);
            }
            var local = Quaternion.Inverse(heading) * (player.transform.position - bottom);
            int floor = Mathf.Abs(local.y - height) < 1.1f ? 1 : Mathf.Abs(local.y) < 1.1f ? 0 : -1;
            bool near = floor >= 0 && local.x * local.x + (local.z + 0.7f) * (local.z + 0.7f) < 2.3f * 2.3f;
            if (prompt != null && GameState.Prompt == prompt) GameState.Prompt = "";
            prompt = null;
            if (!near || player.Frozen || player.InputLocked || player.Flying) return;
            float level = floor * height;
            bool docked = Mathf.Abs(position - level) < 0.1f;
            bool aboard = Mathf.Abs(local.x) < 0.9f && local.z > -1.2f && local.z < 1.1f;
            if (docked && !aboard) return;
            prompt = docked ? $"E / Y · Elevator to {labels[1 - floor]}" : "E / Y · Call elevator";
            if (string.IsNullOrEmpty(GameState.Prompt)) GameState.Prompt = prompt;
            if (!GameInput.Interact.WasPressedThisFrame()) return;
            goal = docked ? (1 - floor) * height : level;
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
            for (int i = 0; i < 2; i++)
            {
                bool closed = Mathf.Abs(position - i * height) > 0.1f || Mathf.Abs(goal - position) > 0.1f;
                gates[i].enabled = closed;
                gateMeshes[i].enabled = closed;
            }
        }

        void OnDestroy()
        {
            if (!rider) return;
            rider.Frozen = false;
            var body = rider.GetComponent<CharacterController>();
            if (body) body.enabled = true;
        }
    }
}
