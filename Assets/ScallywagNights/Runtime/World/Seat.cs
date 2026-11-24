using System.Collections.Generic;
using ScallywagNights.Game;
using ScallywagNights.Player;
using UnityEngine;

namespace ScallywagNights.World
{
    public enum SeatPose { Chair, Stool, Sofa, Bench, Recliner, Lounge }

    // One shared reservation table for player and NPC occupants. Coordinates are furniture-local.
    public sealed class Seat : MonoBehaviour
    {
        public SeatPose pose;
        public Vector3[] positions = { new Vector3(0, .46f, 0) };
        public Vector3 entry = new Vector3(0, 0, .9f), exit = new Vector3(0, 0, .9f);
        public float interactionDistance = 1.65f;
        public float facing;
        readonly Dictionary<int, Transform> occupants = new();
        internal static readonly HashSet<Seat> Active = new();
        public int Capacity => positions?.Length ?? 0;
        public Vector3 Position(int slot) => transform.TransformPoint(positions[slot]);
        public Quaternion Heading => transform.rotation * Quaternion.Euler(0, facing, 0);
        public Vector3 Entry => transform.TransformPoint(entry);
        public Vector3 Exit => transform.TransformPoint(exit);
        public Vector3 EntryFor(int slot) => transform.TransformPoint(entry + Vector3.right * (positions[slot].x - positions[Capacity / 2].x));
        public Vector3 ExitFor(int slot) => transform.TransformPoint(exit + Vector3.right * (positions[slot].x - positions[Capacity / 2].x));
        internal Vector3 Approach(int slot,int option)
        {
            if(option==0)return EntryFor(slot);
            var floor=transform.TransformPoint(new Vector3(positions[slot].x,entry.y,positions[slot].z));
            return floor + Heading * (option==1 ? Vector3.left*.9f : option==2 ? Vector3.right*.9f : Vector3.back*.9f);
        }
        internal static bool StandingSpace(Vector3 candidate,Transform actor,float radius,float height,out Vector3 point)
        {
            point=candidate;
            if(!Physics.Raycast(candidate+Vector3.up*.65f,Vector3.down,out var floor,1.5f,PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore)||floor.normal.y<.65f)return false;
            var surface=floor.collider;
            bool furniture=surface.GetComponentInParent<Seat>() || surface.name.StartsWith("Residential furniture") || surface.name.StartsWith("Imported furnishing") || surface.name.StartsWith("Poly Haven") || BodegaInterior.Get(surface.name)!=null;
            if(furniture)return false;
            point=floor.point+Vector3.up*.035f;
            foreach(var hit in Physics.OverlapCapsule(point+Vector3.up*(radius+.04f),point+Vector3.up*(height-radius),radius,PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore))
                if(!actor||!hit.transform.IsChildOf(actor))return false;
            return true;
        }
        public Transform Occupant(int slot)
        {
            if (!occupants.TryGetValue(slot, out var actor)) return null;
            if (actor && actor.gameObject.activeInHierarchy) return actor;
            occupants.Remove(slot); return null;
        }
        public bool TryClaim(Transform actor, int slot)
        {
            if (!actor || !isActiveAndEnabled || slot < 0 || slot >= Capacity || Occupant(slot)) return false;
            // An actor cannot reserve two slots on the same piece of furniture.
            for (int i = 0; i < Capacity; i++) if (Occupant(i) == actor) return false;
            occupants[slot] = actor; return true;
        }
        public void Release(Transform actor)
        {
            for (int i = 0; i < Capacity; i++) if (Occupant(i) == actor) occupants.Remove(i);
        }
        void OnEnable() { Active.Add(this); SeatInteraction.Ensure(); }
        void OnDisable() { Active.Remove(this); occupants.Clear(); }

        internal static Seat Configure(Transform root, string id, Bounds bounds)
        {
            if (!root || root.GetComponent<Seat>()) return root ? root.GetComponent<Seat>() : null;
            SeatPose kind;
            switch (id)
            {
                case "chair_bistro": case "chair_diner": case "modern_arm_chair_01": case "lounge_chair": kind = SeatPose.Chair; break;
                case "bar_stool": case "metal_stool_01": kind = SeatPose.Stool; break;
                case "lounge_sofa": case "sofa_02": kind = SeatPose.Sofa; break;
                case "bench_ottoman": kind = SeatPose.Bench; break;
                default: return null;
            }
            var seat = root.gameObject.AddComponent<Seat>(); seat.pose = kind;
            float cushion = kind == SeatPose.Stool ? .91f : kind is SeatPose.Sofa or SeatPose.Bench ? .46f : .50f;
            int count = kind is SeatPose.Sofa or SeatPose.Bench ? Mathf.Clamp(Mathf.FloorToInt(bounds.size.x / .67f), 1, 4) : 1;
            seat.positions = new Vector3[count];
            for (int i = 0; i < count; i++) seat.positions[i] = new Vector3(bounds.center.x + (i - (count - 1) * .5f) * bounds.size.x / count,
                bounds.min.y + bounds.size.y * cushion, bounds.max.z - Mathf.Min(.25f, bounds.size.z * .25f));
            seat.entry = seat.exit = new Vector3(bounds.center.x, bounds.min.y, kind is SeatPose.Chair or SeatPose.Stool ? bounds.min.z - .65f : bounds.max.z + .65f);
            return seat;
        }
    }

    // Interaction only: all locomotion, camera and animation stay with the existing player controller.
    [DefaultExecutionOrder(200)]
    internal sealed class SeatInteraction : MonoBehaviour
    {
        static SeatInteraction instance;
        Seat current; int slot; PlayerController player; HumanPoser poser;
        bool ownsPoser, oldController; Vector3 returnPoint; string prompt; float seatedAt;
        internal static bool IsSeated(PlayerController actor) => instance && instance.player == actor && instance.current;
        internal static float EyeHeight(PlayerController actor,float standing)
        {
            if(!IsSeated(actor)||!instance.poser)return standing;
            float scale=actor.animator?actor.animator.humanScale:1;
            return instance.poser.seatHeight+Mathf.Clamp(.78f*scale,.60f,1.1f);
        }
        internal static void Ensure()
        {
            if (instance) return;
            instance = new GameObject("Shared seating interaction").AddComponent<SeatInteraction>();
        }
        internal static void BeforeTransfer(PlayerController actor)
        {
            if (instance && instance.player == actor) instance.Leave(false);
        }
        void ClearPrompt() { if (prompt != null && GameState.Prompt == prompt) GameState.Prompt = ""; prompt = null; }
        void Update()
        {
            ClearPrompt();
            if (player)
            {
                if (!current || !current.isActiveAndEnabled || current.Occupant(slot) != player.transform) { Leave(true); return; }
                if (!player.InputLocked && Cursor.lockState == CursorLockMode.Locked)
                {
                    prompt = "E / Y · Stand up"; if (string.IsNullOrEmpty(GameState.Prompt)) GameState.Prompt = prompt;
                    if (Time.unscaledTime - seatedAt > .25f && (GameInput.Interact.WasPressedThisFrame() || GameInput.Move.ReadValue<Vector2>().sqrMagnitude > .12f || GameInput.Jump.WasPressedThisFrame())) Leave(true);
                }
                return;
            }
            var gb = GameBootstrap.Instance; var pc = gb ? gb.Player : null;
            if (!pc || pc.Frozen || pc.Flying || pc.InputLocked || Cursor.lockState != CursorLockMode.Locked || !string.IsNullOrEmpty(GameState.Prompt)) return;
            Seat nearest = null; int free = -1; float distance = float.MaxValue;
            foreach (var seat in Seat.Active)
            {
                if((seat.transform.position-pc.transform.position).sqrMagnitude>16f)continue;
                for(int i=0;i<seat.Capacity;i++)
                {
                    if(seat.Occupant(i))continue;
                    for(int approach=0;approach<4;approach++)
                    {
                        var entry=seat.Approach(i,approach);float d=(entry-pc.transform.position).sqrMagnitude;
                        if(d>seat.interactionDistance*seat.interactionDistance||d>=distance)continue;
                        if(!Seat.StandingSpace(entry,pc.transform,.32f,1.75f,out _))continue;
                        bool blocked=false;
                        foreach(var hit in Physics.RaycastAll(pc.transform.position+Vector3.up*.9f,(entry-pc.transform.position).normalized,Mathf.Sqrt(d),PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore))
                            if(!hit.transform.IsChildOf(pc.transform)){blocked=true;break;}
                        if(blocked)continue;
                        nearest=seat;free=i;distance=d;
                    }
                }
            }
            if (!nearest) return;
            prompt = "E / Y · Sit down"; GameState.Prompt = prompt;
            if (GameInput.Interact.WasPressedThisFrame()) Sit(pc, nearest, free);
        }
        internal bool Sit(PlayerController pc, Seat seat, int index)
        {
            if (!pc || pc.Frozen || pc.Flying || !pc.animator || !pc.animator.isHuman || !seat.TryClaim(pc.transform, index)) return false;
            player = pc; current = seat; slot = index; returnPoint = pc.transform.position; seatedAt = Time.unscaledTime;
            var cc = pc.GetComponent<CharacterController>(); oldController = cc.enabled; cc.enabled = false; cc.height=1.75f;cc.center=Vector3.up*.875f;
            pc.SetSeated(true);
            poser = pc.GetComponent<HumanPoser>(); ownsPoser = !poser;
            if (!poser) poser = pc.gameObject.AddComponent<HumanPoser>();
            Align(); return true;
        }
        void LateUpdate() { if (player && current) Align(); }
        void Align()
        {
            var surface = current.Position(slot); var floor = current.transform.TransformPoint(new Vector3(current.positions[slot].x, current.entry.y, current.positions[slot].z));
            player.transform.SetPositionAndRotation(floor, current.Heading);
            poser.seatHeight = surface.y - floor.y;
            bool reclining = current.pose is SeatPose.Recliner or SeatPose.Lounge;
            poser.kneeForward = reclining ? .76f : current.pose == SeatPose.Stool ? .27f : .43f;
            poser.footHeight = reclining ? poser.seatHeight + .08f : current.pose == SeatPose.Stool ? Mathf.Max(0, poser.seatHeight - .5f) : 0;
            poser.recline = current.pose is SeatPose.Recliner or SeatPose.Lounge ? 26 : current.pose == SeatPose.Sofa ? 9 : 0;
        }
        bool SafeExit(Vector3 candidate, out Vector3 point)
        {
            var cc=player.GetComponent<CharacterController>();
            return Seat.StandingSpace(candidate,player.transform,cc.radius+.035f,Mathf.Max(1.75f,cc.height),out point);
        }
        internal bool Leave(bool move)
        {
            if (!player) return true;
            var pc = player; var point = pc.transform.position;
            if (move)
            {
                bool found = false;
                var forward = current ? current.Heading * Vector3.forward : pc.transform.forward;
                var right = Vector3.Cross(Vector3.up, forward);
                var candidates = new[] { current ? current.ExitFor(slot) : returnPoint, returnPoint, point + forward * 1.2f, point - forward * 1.2f, point + right * 1.2f, point - right * 1.2f };
                foreach (var p in candidates) if (SafeExit(p, out point)) { found = true; break; }
                if (!found && current && current.isActiveAndEnabled) { prompt = "Exit blocked · Clear space to stand"; GameState.Prompt = prompt; return false; }
                if (!found) point = returnPoint;
            }
            if (current) current.Release(pc.transform);
            if (poser) { poser.seatHeight = -1; poser.recline = 0; if (ownsPoser) Destroy(poser); }
            player = null; current = null; poser = null; ClearPrompt();
            pc.SetSeated(false);
            if (move) pc.transform.position = point;
            pc.GetComponent<CharacterController>().enabled = oldController;
            return true;
        }
        void OnDestroy() { Leave(true); if (instance == this) instance = null; }
    }
}
