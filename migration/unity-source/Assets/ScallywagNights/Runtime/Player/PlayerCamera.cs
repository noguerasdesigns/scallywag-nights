// Cinemachine camera rig: collision-aware third-person follow,
// a tighter aim camera, and first person at the eyes. V toggles first/third person.
using Unity.Cinemachine;
using UnityEngine;

namespace ScallywagNights.Player
{
    public class PlayerCamera : MonoBehaviour
    {
        public static PlayerCamera Instance { get; private set; }
        public PlayerController player;
        public CinemachineCamera thirdPerson, aim, firstPerson;
        public bool FirstPerson { get; private set; }
        // True while something else drives the camera (the Uzer passenger view).
        public bool Override { get => over; set { over = value; if (brain) brain.enabled = !value; } }
        bool over;
        CinemachineBrain brain;
        CinemachineThirdPersonFollow follow, aimFollow;
        static readonly Vector3 WalkingDamping = new(.07f, .12f, .09f);
        internal const float VerticalLookLimit = 90f;
        float standingHeight;
        [SerializeField, Min(.08f)] float collisionRadius=.24f;
        [SerializeField, Min(.005f)] float collisionSurfaceOffset=.035f;
        [SerializeField, Min(.05f)] float collisionRecoveryTime=.45f;
        CameraObstruction obstruction;
        readonly System.Collections.Generic.Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode> hidden = new();
        internal const int WorldMask = ~(1 << 2 | 1 << 4);
        public Camera Main { get; private set; }

        void Awake() { Instance = this; }
        void OnDestroy() { obstruction?.Dispose(); if(Instance==this)Instance=null; }
        void OnEnable() => CinemachineCore.CameraUpdatedEvent.AddListener(ConstrainOutput);
        void OnDisable()
        {
            CinemachineCore.CameraUpdatedEvent.RemoveListener(ConstrainOutput);
            RestoreBody();
            obstruction?.Reset();
        }

        public static PlayerCamera Create(PlayerController player, Transform eyes)
        {
            var root = new GameObject("Player Camera Rig");
            var rig = root.AddComponent<PlayerCamera>();
            rig.player = player;
            var main = Camera.main;
            if (main == null) { var go = new GameObject("Main Camera") { tag = "MainCamera" }; main = go.AddComponent<Camera>(); go.AddComponent<AudioListener>(); }
            main.nearClipPlane = 0.08f; main.farClipPlane = 4000f;
            rig.brain = main.GetComponent<CinemachineBrain>();
            if (!rig.brain) rig.brain = main.gameObject.AddComponent<CinemachineBrain>();
            rig.brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.22f);
            rig.Main = main;
            rig.standingHeight = eyes ? Mathf.Clamp(eyes.position.y - player.transform.position.y, 1.45f, 1.72f) : player.cameraTarget.localPosition.y;

            rig.thirdPerson = MakeThirdPerson(root.transform, "TP Camera", player.cameraTarget, 3.6f, new Vector3(0.55f, 0.25f, 0), 10, 62);
            rig.follow = rig.thirdPerson.GetComponent<CinemachineThirdPersonFollow>();
            rig.aim = MakeThirdPerson(root.transform, "Aim Camera", player.cameraTarget, 1.7f, new Vector3(0.7f, 0.2f, 0), 20, 48);
            rig.aimFollow = rig.aim.GetComponent<CinemachineThirdPersonFollow>();
            rig.aim.gameObject.SetActive(false);

            var fpGo = new GameObject("FP Camera"); fpGo.transform.SetParent(root.transform);
            rig.firstPerson = fpGo.AddComponent<CinemachineCamera>();
            // Use eye height with player look rotation, independent of animated head bob and facing lag.
            rig.firstPerson.Target.TrackingTarget = player.cameraTarget;
            rig.firstPerson.Lens = Lens(70, 0.05f);
            fpGo.AddComponent<CinemachineHardLockToTarget>();
            fpGo.AddComponent<CinemachineRotateWithFollowTarget>();
            rig.firstPerson.Priority.Value = 30;
            fpGo.SetActive(false);
            return rig;
        }

        static CinemachineCamera MakeThirdPerson(Transform parent, string name, Transform target, float distance, Vector3 shoulder, int priority, float fov)
        {
            var go = new GameObject(name); go.transform.SetParent(parent);
            var cam = go.AddComponent<CinemachineCamera>();
            cam.Target.TrackingTarget = target;
            cam.Lens = Lens(fov, 0.08f);
            cam.Priority.Value = priority;
            var tp = go.AddComponent<CinemachineThirdPersonFollow>();
            tp.ShoulderOffset = shoulder; tp.VerticalArmLength = 0.35f; tp.CameraSide = 1; tp.CameraDistance = distance;
            tp.Damping = WalkingDamping;
            tp.AvoidObstacles.Enabled = true;
            tp.AvoidObstacles.CollisionFilter = WorldMask;
            tp.AvoidObstacles.CameraRadius = 0.22f;
            tp.AvoidObstacles.IgnoreTag = "Player"; tp.AvoidObstacles.DampingIntoCollision = 0.05f; tp.AvoidObstacles.DampingFromCollision = 0.6f;
            return cam;
        }

        static LensSettings Lens(float fov, float near) { var l = LensSettings.Default; l.FieldOfView = fov; l.NearClipPlane = near; l.FarClipPlane = 4000; return l; }

        void Update()
        {
            if (Override || !brain || !brain.enabled) return;
            var pivot = player.cameraTarget;
            var offset = pivot.localPosition;
            offset.y = Mathf.Lerp(offset.y, ScallywagNights.World.SeatInteraction.IsSeated(player) ? ScallywagNights.World.SeatInteraction.EyeHeight(player, standingHeight) : player.Crouching ? standingHeight - 0.55f : standingHeight, 1 - Mathf.Exp(-18 * Time.deltaTime));
            pivot.localPosition = offset;
            if (GameInput.ToggleView != null && GameInput.ToggleView.WasPressedThisFrame() && !player.InputLocked) SetFirstPerson(!FirstPerson);
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && !player.InputLocked) { if (kb.digit1Key.wasPressedThisFrame) SetFirstPerson(true); if (kb.digit3Key.wasPressedThisFrame) SetFirstPerson(false); }
            if (aim) aim.gameObject.SetActive(player.Aiming && !FirstPerson);
            bool crouched = player.Crouching;
            float blend = 1f - Mathf.Exp(-9f * Time.deltaTime);
            follow.Damping = aimFollow.Damping = player.Flying ? Vector3.zero : WalkingDamping;
            follow.CameraDistance = Mathf.Lerp(follow.CameraDistance, crouched ? 2.65f : 3.6f, blend);
            aimFollow.CameraDistance = Mathf.Lerp(aimFollow.CameraDistance, crouched ? 1.45f : 1.7f, blend);
            EaseFieldOfView(thirdPerson, crouched ? 56f : 62f, blend);
            EaseFieldOfView(aim, crouched ? 42f : 48f, blend);
            // first person: the weapon presentation decides (the player's FOV setting, eased to the sight's FOV when aiming)
            if (firstPerson) { var lens = firstPerson.Lens; lens.FieldOfView = Game.FirstPersonWeapon.ViewFov - (crouched ? 3 : 0); firstPerson.Lens = lens; }
        }

        static void EaseFieldOfView(CinemachineCamera camera, float target, float blend)
        {
            var lens = camera.Lens;
            lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, target, blend);
            camera.Lens = lens;
        }

        public void SetFirstPerson(bool fp)
        {
            FirstPerson = fp;
            obstruction?.Reset();
            if (firstPerson) firstPerson.gameObject.SetActive(fp);
            if (fp) RefreshBodyVisibility();
            else RestoreBody();
        }

        internal void ResetAfterTransfer(Vector3 targetDelta)
        {
            obstruction?.Reset();
            Reset(thirdPerson);
            Reset(aim);
            Reset(firstPerson);

            void Reset(CinemachineCamera mode)
            {
                if (!mode) return;
                mode.OnTargetObjectWarped(player.cameraTarget, targetDelta);
                mode.PreviousStateIsValid = false;
            }
        }

        internal void RefreshBodyVisibility()
        {
            if (!FirstPerson) return;
            foreach (var renderer in player.GetComponentsInChildren<Renderer>(true))
                if (hidden.TryAdd(renderer, renderer.shadowCastingMode))
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }

        void RestoreBody()
        {
            foreach (var entry in hidden)
                if (entry.Key) entry.Key.shadowCastingMode = entry.Value;
            hidden.Clear();
        }

        void ConstrainOutput(CinemachineBrain updated)
        {
            if (updated != brain || Override || !Main || !player || !player.cameraTarget) return;
            if(FirstPerson) { obstruction?.Reset(); return; }
            obstruction ??=new CameraObstruction(player.transform);
            // Protect the near plane as well as the optical centre at both walking and aim FOVs.
            float halfHeight=Main.nearClipPlane*Mathf.Tan(Main.fieldOfView*Mathf.Deg2Rad*.5f);
            float nearRadius=Mathf.Sqrt(halfHeight*halfHeight*(1+Main.aspect*Main.aspect)+Main.nearClipPlane*Main.nearClipPlane);
            float radius=Mathf.Max(collisionRadius,nearRadius+collisionSurfaceOffset);
            Main.transform.position=obstruction.Solve(player.cameraTarget.position,Main.transform.position,
                radius,collisionSurfaceOffset,collisionRecoveryTime,Time.deltaTime);
        }
    }
}
