// Cinemachine camera rig: third-person over-the-shoulder (with collision so it never clips into buildings),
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
        public bool Override { get => over; set { over = value; var b = Main ? Main.GetComponent<CinemachineBrain>() : null; if (b) b.enabled = !value; } }
        bool over;
        public Camera Main { get; private set; }

        void Awake() { Instance = this; }

        public static PlayerCamera Create(PlayerController player, Transform eyes)
        {
            var root = new GameObject("Player Camera Rig");
            var rig = root.AddComponent<PlayerCamera>();
            rig.player = player;
            var main = Camera.main;
            if (main == null) { var go = new GameObject("Main Camera") { tag = "MainCamera" }; main = go.AddComponent<Camera>(); go.AddComponent<AudioListener>(); }
            main.nearClipPlane = 0.08f; main.farClipPlane = 4000f;
            if (!main.GetComponent<CinemachineBrain>()) main.gameObject.AddComponent<CinemachineBrain>();
            main.GetComponent<CinemachineBrain>().DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.25f);
            rig.Main = main;

            rig.thirdPerson = MakeThirdPerson(root.transform, "TP Camera", player.cameraTarget, 3.6f, new Vector3(0.55f, 0.25f, 0), 10, 62);
            rig.aim = MakeThirdPerson(root.transform, "Aim Camera", player.cameraTarget, 1.7f, new Vector3(0.7f, 0.2f, 0), 20, 48);
            rig.aim.gameObject.SetActive(false);

            var fpGo = new GameObject("FP Camera"); fpGo.transform.SetParent(root.transform);
            rig.firstPerson = fpGo.AddComponent<CinemachineCamera>();
            rig.firstPerson.Target.TrackingTarget = eyes != null ? eyes : player.cameraTarget;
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
            tp.Damping = new Vector3(0.04f, 0.1f, 0.08f);   // tight: the camera stays glued to the character, also in flight
            tp.AvoidObstacles.Enabled = true;
            tp.AvoidObstacles.CollisionFilter = ~(1 << 2 | 1 << 4);   // ignore "Ignore Raycast" and water
            tp.AvoidObstacles.CameraRadius = 0.22f;
            tp.AvoidObstacles.IgnoreTag = "Player"; tp.AvoidObstacles.DampingIntoCollision = 0.05f; tp.AvoidObstacles.DampingFromCollision = 0.6f;
            return cam;
        }

        static LensSettings Lens(float fov, float near) { var l = LensSettings.Default; l.FieldOfView = fov; l.NearClipPlane = near; l.FarClipPlane = 4000; return l; }

        void Update()
        {
            if (GameInput.ToggleView != null && GameInput.ToggleView.WasPressedThisFrame() && !player.InputLocked) SetFirstPerson(!FirstPerson);
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && !player.InputLocked) { if (kb.digit1Key.wasPressedThisFrame) SetFirstPerson(true); if (kb.digit3Key.wasPressedThisFrame) SetFirstPerson(false); }
            if (aim) aim.gameObject.SetActive(player.Aiming && !FirstPerson);
            // Pull back and widen in flight so the city is visible around the character.
            if (thirdPerson) { var f = thirdPerson.GetComponent<CinemachineThirdPersonFollow>(); float want = player.Flying ? 6.5f : 3.6f; f.CameraDistance = Mathf.Lerp(f.CameraDistance, want, 1 - Mathf.Exp(-3 * Time.deltaTime)); var l = thirdPerson.Lens; float sprintKick = !player.Flying && player.Velocity.magnitude > player.runSpeed + 0.5f ? 5 : 0; l.FieldOfView = Mathf.Lerp(l.FieldOfView, (player.Flying ? 72 : 62) + sprintKick, 1 - Mathf.Exp(-3 * Time.deltaTime)); thirdPerson.Lens = l; }
        }

        public void SetFirstPerson(bool fp)
        {
            FirstPerson = fp;
            if (firstPerson) firstPerson.gameObject.SetActive(fp);
            // Hide the player's own head and body meshes from the first-person view.
            foreach (var r in player.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = fp ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
        }

        // The point under the screen centre, for aiming weapons exactly where the crosshair is.
        public Vector3 AimPoint(float range, LayerMask mask, out RaycastHit hit, out bool didHit)
        {
            var cam = Main ? Main.transform : Camera.main.transform;
            didHit = Physics.Raycast(cam.position, cam.forward, out hit, range, mask, QueryTriggerInteraction.Ignore);
            return didHit ? hit.point : cam.position + cam.forward * range;
        }
    }
}
