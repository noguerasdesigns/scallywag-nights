// Third/first-person player movement: camera-relative WASD with smooth acceleration, sprint, crouch, jump,
// strafing while aiming, and the original game's flight (F to take off/land, Space up, Ctrl down).
// A CharacterController keeps the player out of buildings in every mode, including flight.
using UnityEngine;
using ScallywagNights.World;

namespace ScallywagNights.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float walkSpeed = 1.85f, runSpeed = 4.2f, sprintSpeed = 6.6f, crouchSpeed = 1.3f, flySpeed = 20f, flyBoost = 55f;
        public float acceleration = 10f, deceleration = 14f, turnSpeed = 720f, jumpHeight = 1.15f, gravity = -22f;
        public Transform cameraTarget;      // pivot the Cinemachine cameras follow; its rotation is the look direction
        public Animator animator;
        public float lookSensitivity = 0.11f;
        public bool invertY;

        public float Yaw { get; set; }
        public float Pitch { get; set; }
        public bool Flying { get; private set; }
        public bool Crouching { get; private set; }
        public void SetCrouching(bool on) { Crouching = on && !Flying; }
        public bool Aiming { get; private set; }
        public static float TestAimUntil;   // test hook (Diagnostics.Arm): hold the aim button until this time
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetTestHooks() { TestAimUntil = 0; }   // never carried into the next Play session
        public bool InputLocked { get; set; }
        public bool LookLocked { get; set; }
        public bool Frozen { get; set; }
        public bool FaceLook { get; set; }   // an action (fishing, hacking, a takedown) wants the body turned to the look direction even standing still      // no movement at all (riding as a passenger)
        public Vector3 Velocity => velocity;
        public float TestSpeed = -1;     // test hook: forces the animator's speed
        public Vector3? AutoTarget;
        public bool Dancing { get; private set; }      // when set, the character walks itself to this point (boarding an Uzer)

        CharacterController cc;
        Game.PlayerWeapons weapons;
        Vector3 velocity;
        float waitForGround = 6f;
        static readonly int SpeedId = Animator.StringToHash("Speed"), GroundedId = Animator.StringToHash("Grounded"), JumpId = Animator.StringToHash("Jump"),
            CrouchId = Animator.StringToHash("Crouch"), FlyId = Animator.StringToHash("Flying"), AimId = Animator.StringToHash("Aim"), StrafeXId = Animator.StringToHash("StrafeX"), StrafeZId = Animator.StringToHash("StrafeZ");

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            GameInput.Ensure();
            Yaw = transform.eulerAngles.y;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!Frozen || SeatInteraction.IsSeated(this)) Look(dt);
            Aiming = !Frozen && !InputLocked && (Cursor.lockState == CursorLockMode.Locked && GameInput.Aim.IsPressed() || Time.time < TestAimUntil);
            if (Frozen) return;
            if (Underwater.SeaDwellerCityManager.ControlsSwimming(this))
            {
                Swim(dt);
                return;
            }
            if (!weapons) TryGetComponent(out weapons);
            // Never fall through the world: hold still while the streamed ground here has no collider yet.
            var mirror = World.MirrorCity.ActiveStreet;
            if (mirror && transform.position.y < -12 && World.MirrorCity.Recover(this)) return;
            if (!SecureSites.SecureSiteManager.Inside && !Flying && transform.position.y < 3)
            {
                if (mirror && !mirror.GroundReady(transform.position)) return;
                if (!mirror && !LuxuryMarina.OnVessel(transform.position) && CityStreamer.Instance != null && !CityStreamer.Instance.HasGroundNear(transform.position)) return;
            }
            Vector2 move = InputLocked ? Vector2.zero : GameInput.Move.ReadValue<Vector2>();
            if (!SecureSites.SecureSiteManager.Inside && !InputLocked && GameInput.Fly.WasPressedThisFrame()) SetFlying(!Flying);
            if (!InputLocked && GameInput.Crouch.WasPressedThisFrame() && !Flying) Crouching = !Crouching;
            bool sprintHeld = !InputLocked && GameInput.Sprint.IsPressed();
            var kbd = UnityEngine.InputSystem.Keyboard.current;
            if (!InputLocked && kbd != null && kbd.nKey.wasPressedThisFrame && !Flying) { Dancing = !Dancing; if (animator) animator.SetFloat("DanceStyle", Random.Range(0, 3)); }
            if (move.sqrMagnitude > 0.04f || Flying || InputLocked) Dancing = false;
            bool sprint = !InputLocked && GameInput.Sprint.IsPressed() && !Aiming;
            if (sprint && Crouching) Crouching = false;

            var camYaw = Quaternion.Euler(0, Yaw, 0);
            Vector3 wish = camYaw * new Vector3(move.x, 0, move.y);
            if (wish.sqrMagnitude > 1) wish.Normalize();
            if (AutoTarget.HasValue) { var to = AutoTarget.Value - transform.position; to.y = 0; if (to.magnitude < 0.5f) AutoTarget = null; else { wish = to.normalized * 0.5f; move = new Vector2(0, 0.5f); Flying = false; } }
            float target = Flying ? (sprint ? flyBoost : flySpeed) : Crouching ? crouchSpeed : sprint ? sprintSpeed : move.magnitude > 0.6f ? runSpeed : walkSpeed * 1.4f;
            var previousHorizontal = new Vector3(velocity.x, 0, velocity.z);
            var desiredHorizontal = wish * target;
            bool releasing = wish.sqrMagnitude <= .0001f;
            bool braking = releasing || Vector3.Dot(previousHorizontal, desiredHorizontal) < 0f ||
                desiredHorizontal.sqrMagnitude < previousHorizontal.sqrMagnitude;
            float rate = braking ? deceleration * (Flying ? 1.6f : 1f) : acceleration * (Flying ? 1.4f : 1f);
            float scale = releasing && !Flying ? 2f : Mathf.Max(1f, target * .25f);
            // Limit changes to the velocity vector so reversals brake through zero.
            var horizontal = Vector3.MoveTowards(previousHorizontal, desiredHorizontal, rate * scale * dt);

            bool strafe = Aiming || FaceLook || (weapons && !InputLocked && weapons.FiringStance) ||
                (PlayerCamera.Instance && PlayerCamera.Instance.FirstPerson);
            var facing = Flying && horizontal.sqrMagnitude > .25f ? horizontal : wish;
            if (strafe || facing.sqrMagnitude > .001f)
            {
                float faceYaw = strafe ? Yaw : Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
                float running = Mathf.InverseLerp(runSpeed * .6f, sprintSpeed, horizontal.magnitude);
                float turnRate = strafe ? turnSpeed : Flying ? 360f : Mathf.Lerp(turnSpeed, turnSpeed * .45f, running);
                TurnBody(faceYaw, turnRate, dt);
            }

            if (Flying)
            {
                // Original flight: WASD fly, Space up, C (or Ctrl) down, Shift boost, land on any roof, X drops.
                float up = InputLocked ? 0 : (GameInput.Jump.IsPressed() ? 1 : 0) - (GameInput.Descend.IsPressed() || GameInput.Crouch.IsPressed() ? 1 : 0);
                if (takeoff > 0) { takeoff -= dt; up = Mathf.Max(up, 1); }               // lift off clear of the ground first
                velocity.y = Mathf.MoveTowards(velocity.y, up * (sprintHeld ? 26 : 13), 60 * dt);
                if (cc.isGrounded && up < 0 && takeoff <= 0) SetFlying(false);              // touch down on the street or any roof
            }
            else
            {
                if (cc.isGrounded)
                {
                    if (velocity.y < 0) velocity.y = -2f;
                    if (!InputLocked && GameInput.Jump.WasPressedThisFrame() && !Crouching) { velocity.y = Mathf.Sqrt(2 * -gravity * jumpHeight); if (animator) animator.SetTrigger(JumpId); }
                }
                velocity.y += gravity * dt;
            }
            velocity.x = horizontal.x; velocity.z = horizontal.z;
            cc.height = Crouching ? 1.15f : 1.75f; cc.center = new Vector3(0, cc.height * 0.5f, 0);
            var beforeMove = transform.position;
            cc.Move(velocity * dt);

            // Fell into the bay or off the map: back to the nearest safe ground (the original respawns at the kerb).
            if (!SecureSites.SecureSiteManager.Inside && transform.position.y < -12 && !World.MirrorCity.Recover(this)) { cc.enabled = false; transform.position = WorldData.Load().StreetSpawn + Vector3.up; cc.enabled = true; velocity = Vector3.zero; }

            if (animator)
            {
                // Lean into flight like the original: upright when hovering, nearly level at full boost.
                var local = transform.InverseTransformDirection(horizontal);
                float lean = Flying ? Mathf.Clamp(local.z / flyBoost, -1f, 1f) * 62f + Mathf.Clamp(-velocity.y, -10, 10) : 0;
                float bank = Flying ? Mathf.Clamp(-local.x / flySpeed, -1f, 1f) * 18f : 0;
                var mt = animator.transform;
                mt.localRotation = Quaternion.Slerp(mt.localRotation, Quaternion.Euler(lean, 0, bank), 1 - Mathf.Exp(-6 * dt));
                var displacement = transform.position - beforeMove;
                float animationSpeed = TestSpeed >= 0 ? TestSpeed : Flying ? 0 :
                    Mathf.Min(horizontal.magnitude, new Vector2(displacement.x, displacement.z).magnitude / Mathf.Max(dt, 0.001f));
                // A residual walk blend can still move the feet after the body stops.
                if (animationSpeed < 0.025f) animator.SetFloat(SpeedId, 0);
                else animator.SetFloat(SpeedId, animationSpeed, 0.08f, dt);
                animator.SetFloat(StrafeXId, local.x, 0.1f, dt); animator.SetFloat(StrafeZId, local.z, 0.1f, dt);
                animator.SetBool(GroundedId, cc.isGrounded || Flying);
                animator.SetBool(CrouchId, Crouching); animator.SetBool("Dance", Dancing); animator.SetBool(FlyId, Flying); animator.SetBool(AimId, Aiming);
            }
        }

        void Swim(float dt)
        {
            Flying = false;
            Crouching = false;
            Dancing = false;
            Vector2 input = InputLocked ? Vector2.zero : GameInput.Move.ReadValue<Vector2>();
            float vertical = InputLocked ? 0 : (GameInput.Jump.IsPressed() ? 1 : 0) -
                (GameInput.Descend.IsPressed() || GameInput.Crouch.IsPressed() ? 1 : 0);
            var direction = Quaternion.Euler(Pitch * 0.65f, Yaw, 0) * new Vector3(input.x, 0, input.y);
            direction = Vector3.ClampMagnitude(direction + Vector3.up * vertical, 1);
            float speed = !InputLocked && GameInput.Sprint.IsPressed() ? 11f : 6.7f;
            var target = direction * speed;
            velocity = Vector3.MoveTowards(velocity, target, dt * (target.sqrMagnitude < .01f ? 9f : 6.5f));
            var before = transform.position;
            var next = Underwater.SeaDwellerCityManager.Instance.Confine(before + velocity * dt);
            var flags = cc.Move(next - before);
            if ((flags & (CollisionFlags.Above | CollisionFlags.Below)) != 0) velocity.y = 0;
            if ((flags & CollisionFlags.Sides) != 0) velocity = (transform.position - before) / Mathf.Max(dt, .001f);
            TurnBody(Yaw, turnSpeed, dt);
            if (animator)
            {
                bool onDeck = cc.isGrounded && vertical <= 0;
                animator.transform.localRotation = Quaternion.Slerp(animator.transform.localRotation,
                    Quaternion.Euler(onDeck ? 0 : Mathf.Clamp(velocity.magnitude * 6, 0, 58), 0, 0), 1 - Mathf.Exp(-5 * dt));
                var groundMotion = transform.position - before;
                float groundSpeed = new Vector2(groundMotion.x, groundMotion.z).magnitude / Mathf.Max(dt, .001f);
                if (!onDeck || groundSpeed < .025f) animator.SetFloat(SpeedId, 0);
                else animator.SetFloat(SpeedId, groundSpeed, .12f, dt);
                animator.SetBool(GroundedId, true);
                animator.SetBool(FlyId, !onDeck);
                animator.SetBool(CrouchId, false);
                animator.SetBool("Dance", false);
                animator.SetBool(AimId, Aiming);
            }
        }

        float takeoff;
        public void SetFlying(bool on) { Flying = on; velocity.y = on ? 8f : 0; takeoff = on ? 0.55f : 0; if (on) Crouching = false; Game.GameState.ShowBanner(on ? "FLYING · Space up · Ctrl down · X to land" : "Landed", 2.5f); }

        void Look(float dt)
        {
            if (LookLocked || Cursor.lockState != CursorLockMode.Locked) { ApplyLook(); return; }
            var d = GameInput.ReadLookDelta(dt) * Game.GameState.Sensitivity; invertY = Game.GameState.InvertY;
            Yaw = Mathf.Repeat(Yaw + d.x, 360f); Pitch = Mathf.Clamp(Pitch + (invertY ? d.y : -d.y), -PlayerCamera.VerticalLookLimit, PlayerCamera.VerticalLookLimit);
            ApplyLook();
        }

        void TurnBody(float targetYaw, float maxDegreesPerSecond, float dt)
        {
            float currentYaw = transform.eulerAngles.y;
            float delta = Mathf.DeltaAngle(currentYaw, targetYaw);
            // Pick a consistent turn at the 180-degree tie despite float rounding.
            if (Mathf.Abs(delta) > 179.9f) delta = 180f;
            float change = Mathf.Clamp(delta * (1f - Mathf.Exp(-14f * dt)),
                -maxDegreesPerSecond * dt, maxDegreesPerSecond * dt);
            transform.rotation = Quaternion.Euler(0, currentYaw + change, 0);
            // The pivot is a child, so restore world look after rotating its parent.
            ApplyLook();
        }

        void ApplyLook() { if (cameraTarget) cameraTarget.rotation = Quaternion.Euler(Pitch, Yaw, 0); }

        internal void SetSeated(bool value)
        {
            Frozen = value; velocity = Vector3.zero;
            if (!value) return;
            Flying = Crouching = Dancing = Aiming = false; AutoTarget = null;
            if (animator) { animator.SetFloat(SpeedId, 0); animator.SetBool(CrouchId, false); animator.SetBool(FlyId, false); animator.SetBool("Dance", false); animator.SetBool(AimId, false); animator.transform.localRotation = Quaternion.identity; }
        }

        public void Teleport(Vector3 p, float yaw)
        {
            SeatInteraction.BeforeTransfer(this);
            var move = p - transform.position;
            cc.enabled = false; transform.position = p; transform.rotation = Quaternion.Euler(0, yaw, 0); cc.enabled = true;
            Yaw = yaw; velocity = Vector3.zero; Flying = false; waitForGround = 6f;
            ApplyLook();
            var camera = PlayerCamera.Instance;
            if (move.sqrMagnitude > 45f * 45f && camera && camera.player == this)
                camera.ResetAfterTransfer(move);
        }
    }
}
