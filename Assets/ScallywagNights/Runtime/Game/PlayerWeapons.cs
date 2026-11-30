// The player's arsenal, with the original game's gun table (GUNS in index.html): rate, damage, magazine,
// reload time, hip and aimed spread, recoil, range. Aim comes from the camera and hits are resolved from
// the muzzle. Slot 1 is fists (jab, cross, hook from the mocap set).
using UnityEngine;
using UnityEngine.InputSystem;
using ScallywagNights.Player;

namespace ScallywagNights.Game
{
    public class WeaponDef { public string id, name; public float rate, dmg, reload, spread, ads, kick, range, pitch; public int mag, pellets = 1; public bool auto, melee, rocket; }

    // Read the camera after Cinemachine has positioned it and the rig after Animator evaluation.
    [DefaultExecutionOrder(100)]
    public class PlayerWeapons : MonoBehaviour
    {
        public static readonly WeaponDef[] Defs = {
            new WeaponDef { id = "fists", name = "Fists", rate = 0.42f, dmg = 14, range = 1.9f },
            new WeaponDef { id = "pistol", name = "Pistol", rate = 0.17f, dmg = 16, mag = 12, reload = 1.2f, spread = 0.018f, ads = 0.006f, kick = 0.018f, range = 40, pitch = 1.25f },
            new WeaponDef { id = "uzi", name = "Uzi", rate = 0.065f, dmg = 10, mag = 32, reload = 1.5f, spread = 0.04f, ads = 0.016f, kick = 0.009f, range = 40, auto = true, pitch = 1.5f },
            new WeaponDef { id = "m4", name = "M4 Carbine", rate = 0.085f, dmg = 19, mag = 30, reload = 1.9f, spread = 0.022f, ads = 0.0015f, kick = 0.012f, range = 80, auto = true, pitch = 1.1f },
            new WeaponDef { id = "ak", name = "AK-47", rate = 0.105f, dmg = 26, mag = 30, reload = 2.2f, spread = 0.03f, ads = 0.004f, kick = 0.02f, range = 75, auto = true, pitch = 0.9f },
            new WeaponDef { id = "saw", name = "M249 SAW", rate = 0.075f, dmg = 21, mag = 100, reload = 3.4f, spread = 0.034f, ads = 0.008f, kick = 0.014f, range = 80, auto = true, pitch = 0.85f },
            new WeaponDef { id = "aa12", name = "AA-12 Shotgun", rate = 0.24f, dmg = 11, pellets = 8, mag = 20, reload = 2.6f, spread = 0.075f, ads = 0.05f, kick = 0.03f, range = 28, auto = true, pitch = 0.7f },
            new WeaponDef { id = "sniper", name = "Barrett M82", rate = 0.85f, dmg = 160, mag = 10, reload = 3.0f, spread = 0.06f, ads = 0f, kick = 0.06f, range = 300, pitch = 0.6f },
            new WeaponDef { id = "rpg", name = "RPG", rate = 1.0f, dmg = Explosives.RocketDamage, mag = 1, reload = 2.4f, spread = 0.012f, ads = 0.002f, kick = 0.07f, range = 360, pitch = 0.35f, rocket = true },
            new WeaponDef { id = "knife", name = "Combat Knife", rate = 0.36f, dmg = 45, range = 2.2f, melee = true },
            new WeaponDef { id = "machete", name = "Machete", rate = 0.58f, dmg = 80, range = 2.7f, melee = true },
        };
        public const int Rpg = 8, Knife = 9, Machete = 10;
        public int grenades = 3; public float bladeDamage = 1;   // frags carried; a class can make blades cut deeper
        float nextThrow;
        readonly MeleeBlade blade = new MeleeBlade();
        public int[] ammo, reserve; public bool[] owned;
        public int Current { get; private set; }
        public bool RecentHit => Time.time < hitUntil;
        // Current cone (tangent of the half-angle): the weapon's hip or aimed spread, opened by moving and by recent
        // shots (bloom), tightened by crouching. The crosshair draws exactly this.
        float bloom;
        public float SpreadNow
        {
            get
            {
                var d = Def; if (Current == 0 || d.melee) return 0;
                float aim = pc && pc.Aiming ? FirstPersonWeapon.AimBlend : 0; if (pc && pc.Aiming && !(PlayerCamera.Instance && PlayerCamera.Instance.FirstPerson)) aim = 1;
                float s = Mathf.Lerp(d.spread, d.ads, aim);
                if (me && me.Class == CharacterClass.Shooter) s *= .72f;
                float move = pc ? Mathf.Clamp01(pc.Velocity.magnitude / 5f) : 0;
                return s * (1 + bloom * (1 - aim * .6f)) * (1 + move * (1 - aim * .7f) * .8f) * (pc && pc.Crouching ? .78f : 1);
            }
        }
        float hitUntil;
        int dialogueEndedFrame = -1;
        bool waitForTriggerRelease;

        internal void SuppressDialogueFire()
        {
            dialogueEndedFrame = Time.frameCount;
            waitForTriggerRelease = GameInput.Fire != null && GameInput.Fire.IsPressed();
        }
        public event System.Action Fired;   // each shot, after the muzzle flash and the sound (the default character's firing animation listens)
        public static float TestFireUntil;   // test hook: hold the trigger until this time
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetTestHooks() { TestFireUntil = 0; }   // never carried into the next Play session
        public WeaponDef Def => Defs[Current];
        public bool Reloading => reloadUntil > Time.time;
        public bool Firing => Time.time - lastShotAt < 0.8f; float lastShotAt = -99;
        internal bool FiringStance => Current > 0 && !Reloading && CanUseWeapons &&
            (GameInput.Fire.IsPressed() || Time.time - lastShotAt < 0.22f);
        float nextShot, reloadUntil; int combo; PlayerController pc; Actor me; Light flash; float flashOff;
        Transform gun, upperArm, hand;
        Quaternion animatedArm;
        bool poseApplied, shotRequested;
        float poseWeight, poseRecoil;
        readonly FirstPersonWeapon firstPersonWeapon = new FirstPersonWeapon();
        readonly WeaponGrip.Holder held = new WeaponGrip.Holder();   // third person: the real weapon in both hands
        internal string GripDebug => $"armed {CanUseWeapons && Current > 0} current {Current} held {held.Active} {held.Debug}";
        static readonly int[] Punch = { Animator.StringToHash("Jab"), Animator.StringToHash("Cross"), Animator.StringToHash("Hook") };
        // Original gun keys: 2 pistol, 4 Uzi, 5 M4, 6 AK, 7 SAW, 8 AA-12, 9 sniper (1 and 3 switch the view).
        static readonly (Key key, int slot)[] GunKeys = { (Key.Digit2, 1), (Key.Digit4, 2), (Key.Digit5, 3), (Key.Digit6, 4), (Key.Digit7, 5), (Key.Digit8, 6), (Key.Digit9, 7), (Key.Digit0, Rpg) };
        int lastGun = 1; static readonly int KickId = Animator.StringToHash("Kick");

        void Awake()
        {
            pc = GetComponent<PlayerController>(); me = GetComponent<Actor>();
            ammo = new int[Defs.Length]; reserve = new int[Defs.Length]; owned = new bool[Defs.Length];
            for (int i = 0; i < Defs.Length; i++) { ammo[i] = Defs[i].mag; reserve[i] = Defs[i].mag * 4; owned[i] = true; }
            var f = new GameObject("Muzzle Flash"); f.transform.SetParent(transform, false); f.transform.localPosition = new Vector3(0.2f, 1.4f, 0.7f);
            flash = f.AddComponent<Light>(); flash.type = LightType.Point; flash.range = 9; flash.color = new Color(1f, 0.8f, 0.5f); flash.intensity = 900; flash.enabled = false;
            f.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
        }

        public void Select(int i)
        {
            i = Mathf.Clamp(i, 0, Defs.Length - 1); if (!owned[i]) return; Current = i; reloadUntil = 0; if (i > 0 && !Defs[i].melee) lastGun = i;
            if (gun == null && pc.animator && pc.animator.isHuman)
            {
                hand = pc.animator.GetBoneTransform(HumanBodyBones.RightHand);
                upperArm = pc.animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                if (hand) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>()); g.layer = 2; gun = g.transform; gun.SetParent(hand, false); var wa = World.WorldAssets.Instance; if (wa && wa.metalDark) g.GetComponent<Renderer>().sharedMaterial = wa.metalDark; }
            }
            if (gun) { gun.gameObject.SetActive(i > 0 && !Defs[i].melee); float len = i >= 3 ? 0.7f : 0.24f; var s = gun.parent.lossyScale.x; gun.localScale = new Vector3(0.045f, 0.11f, len) / Mathf.Max(0.0001f, s); gun.localPosition = new Vector3(0, 0.1f, 0.04f) / Mathf.Max(0.0001f, s); }
            if (PlayerCamera.Instance) PlayerCamera.Instance.RefreshBodyVisibility();
            Sfx.Ui(660);
        }

        bool CanUseWeapons => !World.SafeHavens.Contains(transform.position) && !pc.InputLocked && !pc.Frozen && !me.dead &&
            (Cursor.lockState == CursorLockMode.Locked || Time.time < TestFireUntil || Time.time < PlayerController.TestAimUntil) && !PlayerVehicle.Driving && !PlayerActions.HidesWeapon && !FlightPose.Reaching;

        void Update()
        {
            RestorePose();
            shotRequested = false;
            if (flash.enabled && Time.time > flashOff) flash.enabled = false;
            if (!CanUseWeapons) return;
            var kb = Keyboard.current;
            if (kb != null)
            {
                foreach (var (key, slot) in GunKeys) if (kb[key].wasPressedThisFrame) Select(slot);
                if (kb.vKey.wasPressedThisFrame)
                {
                    Actor target = null;
                    var camera = Camera.main;
                    if (camera && Physics.Raycast(camera.ViewportPointToRay(new Vector3(.5f, .5f)),
                        out var aim, 16, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore))
                        target = aim.collider.GetComponentInParent<Actor>();
                    CharacterClasses.TryAbility(me, target);
                }
                if (kb.qKey.wasPressedThisFrame) Select(Current == 0 || Def.melee ? lastGun : owned[Machete] ? Machete : owned[Knife] ? Knife : 0);   // gun ↔ blade (or fists)
                // G throws a frag (unless G is offered for something else here); the middle mouse button always does
                bool lob = kb.gKey.wasPressedThisFrame && string.IsNullOrEmpty(GameState.Prompt) || Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame;
                if (lob && grenades > 0 && Time.time >= nextThrow) ThrowGrenade();
                if (kb.jKey.wasPressedThisFrame && !kb.shiftKey.isPressed && Time.time >= nextShot) { nextShot = Time.time + Defs[0].rate; Melee(Defs[0]); }
                if (kb.kKey.wasPressedThisFrame && Time.time >= nextShot) { nextShot = Time.time + 0.7f; Melee(Defs[0], true); }
            }
            if (GameInput.NextWeapon.WasPressedThisFrame()) Step(1);
            if (GameInput.PrevWeapon.WasPressedThisFrame()) Step(-1);
            var d = Def;
            if (Current > 0 && GameInput.Reload.WasPressedThisFrame()) StartReload();
            if (reloadUntil > 0 && Time.time >= reloadUntil) { int need = d.mag - ammo[Current], take = Mathf.Min(need, reserve[Current]); ammo[Current] += take; reserve[Current] -= take; reloadUntil = 0; }
            if (waitForTriggerRelease && !GameInput.Fire.IsPressed()) waitForTriggerRelease = false;
            if (waitForTriggerRelease || dialogueEndedFrame == Time.frameCount) return;
            bool trigger = (d.auto ? GameInput.Fire.IsPressed() : GameInput.Fire.WasPressedThisFrame()) || Time.time < TestFireUntil;
            if (!trigger || Time.time < nextShot || Reloading) return;
            if (Current == 0 || d.melee) { nextShot = Time.time + d.rate; Melee(d); return; }
            if (ammo[Current] <= 0) { nextShot = Time.time + d.rate; StartReload(); Sfx.Ui(220); return; }
            shotRequested = true;
        }

        void LateUpdate()
        {
            var rig = PlayerCamera.Instance;
            var camera = rig ? rig.Main : Camera.main;
            bool armed = CanUseWeapons && Current > 0 && (!rig || !rig.Override) && camera;
            bool fire = armed && shotRequested && !waitForTriggerRelease && dialogueEndedFrame != Time.frameCount;
            float weight = armed && !Reloading ? (pc.Aiming || fire || Time.time - lastShotAt < 0.22f ? 1f : 0.25f) : 0f;
            poseWeight = Mathf.MoveTowards(poseWeight, weight, Time.deltaTime * (weight > poseWeight ? 15f : 9f));
            poseRecoil = Mathf.MoveTowards(poseRecoil, 0, Time.deltaTime * 48f);
            bloom = Mathf.MoveTowards(bloom, 0, Time.deltaTime * (Def.auto ? 1.6f : 2.4f));
            // The gun stays in the hands whenever one is selected (not only while the mouse is captured); firing still needs `armed`.
            bool bladeOut = Current > 0 && Def.melee && !me.dead && !pc.Frozen && !PlayerVehicle.Driving && !PlayerActions.HidesWeapon && !FlightPose.Reaching && (!rig || !rig.Override) && camera && !(rig && rig.FirstPerson);
            if (bladeOut) blade.Show(pc.animator, Current); else blade.Hide();
            bool show = Current > 0 && !Def.melee && !me.dead && !pc.Frozen && !PlayerVehicle.Driving && !PlayerActions.HidesWeapon && !FlightPose.Reaching && (!rig || !rig.Override) && camera;
            held.reload = Reloading ? 1 - (reloadUntil - Time.time) / Def.reload : 0; held.trigger = fire || Time.time - lastShotAt < .25f ? 1 : 0;
            bool holding = show && held.Hold(pc.animator, transform, camera.transform.forward, Current, fire ? 1f : Mathf.Max(poseWeight, .25f), gun, rig && rig.FirstPerson);
            if (!show) held.Hide();
            if (armed && !holding && !Def.melee) { ApplyWeaponPose(camera.transform, fire ? 1f : poseWeight); var gr = gun ? gun.GetComponent<Renderer>() : null; if (gr) gr.enabled = true; }
            firstPersonWeapon.Tick(camera, Current, armed && rig && rig.FirstPerson,
                pc.Aiming, Reloading ? 1 - (reloadUntil - Time.time) / Def.reload : 0, poseRecoil, pc.Velocity.magnitude);
            if (!fire || Def.melee) return;
            nextShot = Time.time + Def.rate;
            ammo[Current]--;
            Shoot(Def, camera);
        }

        void ApplyWeaponPose(Transform view, float weight)
        {
            if (!gun || !upperArm || !hand) return;
            animatedArm = upperArm.localRotation;
            poseApplied = true;

            // Layer the firing arm over the evaluated walk/run pose. Leave the legs and
            // locomotion state machine free to play their original clips.
            var reach = hand.position - upperArm.position;
            var direction = Quaternion.AngleAxis(-poseRecoil, view.right) * view.forward;
            if (reach.sqrMagnitude > 0.0001f)
                upperArm.rotation = Quaternion.Slerp(Quaternion.identity,
                    Quaternion.FromToRotation(reach, direction), weight) * upperArm.rotation;
            gun.rotation = Quaternion.LookRotation(direction, view.up);
        }

        void RestorePose()
        {
            if (!poseApplied) return;
            if (upperArm) upperArm.localRotation = animatedArm;
            if (gun) gun.localRotation = Quaternion.identity;
            poseApplied = false;
        }

        void OnDestroy() { firstPersonWeapon.Dispose(); held.Dispose(); blade.Dispose(); }

        void OnDisable()
        {
            firstPersonWeapon.Hide(); held.Hide(); blade.Hide();
            RestorePose();
            shotRequested = false;
            if (flash) flash.enabled = false;
        }

        void Step(int dir) { for (int k = 1; k <= Defs.Length; k++) { int i = (Current + dir * k + Defs.Length * 2) % Defs.Length; if (owned[i]) { Select(i); return; } } }
        void StartReload() { if (Reloading || ammo[Current] >= Def.mag || reserve[Current] <= 0) return; reloadUntil = Time.time + Def.reload; Sfx.Ui(330); }

        void Melee(WeaponDef d, bool kick = false)
        {
            if (pc.animator) pc.animator.SetTrigger(kick ? KickId : Punch[combo++ % 3]);
            poseRecoil = d.melee ? 12 : poseRecoil;   // first person: the blade thrusts
            bool edge = d.melee && !kick;
            // blades: the character turns into the swing so it lands where you're looking
            var look = Camera.main ? Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized : transform.forward;
            Sfx.At(Sfx.Shot(edge ? 2.6f : 0.5f, edge ? 0.06f : 0.04f), transform.position + Vector3.up * 1.3f, 0.35f, 20);
            foreach (var a in Actor.All)
            {
                if (a == me || a.dead) continue; var to = a.transform.position - transform.position; to.y = 0;
                var facing = edge ? look : transform.forward;
                if (to.magnitude < d.range && Vector3.Dot(to.normalized, facing) > (edge ? 0.5f : 0.35f))
                {
                    float dmg = d.dmg * (kick ? 1.6f : 1f) * (me.Class == CharacterClass.Brawler ? 1.35f : 1f) * (edge ? bladeDamage : 1f);
                    a.Damage(dmg, me); Police.Crime(a, false);
                    Sfx.At(Sfx.Shot(edge ? 1.4f : 0.5f, 0.08f), a.Chest, 0.5f, 30); if (edge) hitUntil = Time.time + 0.15f;
                    break;
                }
            }
        }

        internal FirstPersonWeapon FirstPersonView => firstPersonWeapon;
        public void TestReload() { ammo[Current] = Mathf.Min(ammo[Current], Def.mag - 1); StartReload(); }
        public string TestThrow() { if (grenades <= 0) return "no frags"; ThrowGrenade(); return $"thrown, {grenades} left"; }
        public string TestEquip(int i) { owned[i] = true; ammo[i] = Defs[i].mag; reserve[i] = Defs[i].mag * 3; Select(i); return $"{Defs[i].name} in hand"; }
        // A frag lobbed where you look, carrying your own momentum.
        void ThrowGrenade()
        {
            var cam = Camera.main; if (!cam) return;
            grenades--; nextThrow = Time.time + 0.9f;
            if (pc.animator) pc.animator.SetTrigger(Punch[1]);
            var f = cam.transform.forward; var from = transform.position + Vector3.up * 1.6f + Vector3.ProjectOnPlane(f, Vector3.up).normalized * .5f;
            Explosives.Throw(from, f * 15f + Vector3.up * 4f + pc.Velocity, me);
        }

        void Shoot(WeaponDef d, Camera camera)
        {
            var cam = camera.transform;
            var center = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
            float spread = SpreadNow; bloom = Mathf.Min(1.5f, bloom + (d.auto ? .18f : .35f));
            var body = transform.position + Vector3.up * (pc.Crouching ? 0.94f : 1.37f);
            var breech = gun ? gun.TransformPoint(Vector3.back * 0.5f) : body + cam.right * 0.15f;
            var muzzle = gun ? gun.TransformPoint(Vector3.forward * 0.5f) : breech + center.direction * 0.38f;
            if (held.MuzzlePoints(out var heldMuzzle, out var heldBreech)) { breech = heldBreech; muzzle = heldMuzzle; }   // the bore of the weapon in the hands
            if (d.rocket)
            {   // the rocket leaves the tube toward the point under the crosshair
                var aimAt = Physics.Raycast(center.origin, center.direction, out var aimHit, d.range, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) ? aimHit.point : center.origin + center.direction * d.range;
                var launch = muzzle + (aimAt - muzzle).normalized * .3f; var dirR = (aimAt - launch).normalized;
                dirR = (dirR + cam.right * Random.Range(-d.spread, d.spread) * (pc.Aiming ? .2f : 1f) + cam.up * Random.Range(-d.spread, d.spread) * (pc.Aiming ? .2f : 1f)).normalized;
                Explosives.Fire(launch, dirR, me);
                flash.transform.position = muzzle; flash.enabled = true; flashOff = Time.time + 0.08f;
                pc.Pitch -= d.kick * Mathf.Rad2Deg * (pc.Aiming ? 0.6f : 1f); poseRecoil = 12f;
                lastShotAt = Time.time; Police.Gunfire(muzzle); Traffic.Pedestrians.Alarm(muzzle, 60); Fired?.Invoke();
                if (ammo[Current] <= 0) StartReload();
                return;
            }
            var tracerStart = muzzle;
            // Check the path from the player to the weapon and then through the barrel.
            // A muzzle that already protrudes through cover must still hit that cover.
            bool covered = CheckSegment(body, breech, out var obstruction);
            if (covered) tracerStart = body;
            else if (CheckSegment(breech, muzzle, out obstruction))
            {
                covered = true;
                tracerStart = breech;
            }
            for (int p = 0; p < d.pellets; p++)
            {
                var dir = (center.direction + cam.right * Random.Range(-spread, spread) + cam.up * Random.Range(-spread, spread)).normalized;
                var hit = obstruction;
                bool didHit = covered;
                Vector3 end = obstruction.point;
                if (!covered)
                {
                    float viewRange = d.range + Vector3.Distance(center.origin, muzzle);
                    bool hasSight = Physics.Raycast(center.origin, dir, out var sight, viewRange, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore);
                    var target = hasSight ? sight.point : center.origin + dir * viewRange;
                    var barrelRay = target - muzzle;
                    // At very close range the selected point can be behind the barrel tip.
                    // Keep the shot forward and start at the breech in that case.
                    tracerStart = Vector3.Dot(barrelRay, dir) > 0.01f ? muzzle : breech;
                    barrelRay = target - tracerStart;
                    bool forwardTarget = Vector3.Dot(barrelRay, dir) > 0.01f;
                    var shotDir = forwardTarget ? barrelRay.normalized : dir;
                    float reach = hasSight && forwardTarget ? Mathf.Min(d.range, barrelRay.magnitude + 0.02f) : d.range;
                    end = tracerStart + shotDir * reach;
                    didHit = Physics.Raycast(tracerStart, shotDir, out hit, reach, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore);
                }
                if (didHit)
                {
                    end = hit.point; var a = hit.collider.GetComponentInParent<Actor>();
                    if (a != null && !a.dead)
                    {
                        float healthBefore = a.health;
                        a.Hit(d.dmg, me, hit.point, (hit.point - tracerStart).normalized);
                        if (a.health < healthBefore) hitUntil = Time.time + 0.15f;
                        Police.Crime(a, a.dead);
                    }
                    else { Fx.Spark(hit.point, hit.normal); BuildingDamage.Mark(hit); }
                }
                Fx.Tracer(!covered && firstPersonWeapon.ViewMuzzle(out var viewMuzzle) ? viewMuzzle : tracerStart, end);   // first person: from the barrel on screen
            }
            var flashPosition = covered ? obstruction.point + obstruction.normal * 0.03f : firstPersonWeapon.ViewMuzzle(out var viewFlash) ? viewFlash : muzzle;
            flash.transform.position = flashPosition;
            flash.enabled = true; flashOff = Time.time + 0.045f;
            Sfx.At(Sfx.Shot(d.pitch, 0.32f), flashPosition, 0.9f, 220);
            pc.Pitch -= d.kick * Mathf.Rad2Deg * (pc.Aiming ? 0.6f : 1f); pc.Yaw += Random.Range(-d.kick, d.kick) * 20f;
            poseRecoil = Mathf.Min(12f, poseRecoil + d.kick * 180f);
            lastShotAt = Time.time; Police.Gunfire(flashPosition); Traffic.Pedestrians.Alarm(flashPosition, 45);
            Fired?.Invoke();
        }

        static bool CheckSegment(Vector3 from, Vector3 to, out RaycastHit hit)
        {
            var path = to - from;
            return Physics.Raycast(from, path.normalized, out hit, path.magnitude, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore);
        }
    }

    // Pooled bullet tracers and impact sparks.
    public static class Fx
    {
        public static void Tracer(Vector3 a, Vector3 b, bool hostile = false)
        {
            var go = new GameObject("tracer"); var lr = go.AddComponent<LineRenderer>(); var wa = World.WorldAssets.Instance;
            lr.sharedMaterial = wa ? (hostile ? wa.taillight : wa.headlight) : null; lr.positionCount = 2; lr.SetPosition(0, a); lr.SetPosition(1, b); lr.startWidth = 0.035f; lr.endWidth = 0.015f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Object.Destroy(go, 0.06f);
        }

        public static void Spark(Vector3 p, Vector3 n)
        {
            var wa = World.WorldAssets.Instance; if (wa == null || wa.cube == null) return;
            var go = new GameObject("spark"); go.transform.position = p + n * 0.03f; go.transform.localScale = Vector3.one * 0.07f;
            go.AddComponent<MeshFilter>().sharedMesh = wa.cube; go.AddComponent<MeshRenderer>().sharedMaterial = wa.headlight; Object.Destroy(go, 0.12f);
        }
    }
}
