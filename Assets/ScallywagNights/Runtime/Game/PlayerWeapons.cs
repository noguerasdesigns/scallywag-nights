// The player's arsenal, with the original game's gun table (GUNS in index.html): rate, damage, magazine,
// reload time, hip and aimed spread, recoil, range. Shots are hitscan from the crosshair, so bullets land
// exactly where the player aims. Slot 1 is fists (jab, cross, hook from the mocap set).
using UnityEngine;
using UnityEngine.InputSystem;
using ScallywagNights.Player;

namespace ScallywagNights.Game
{
    public class WeaponDef { public string id, name; public float rate, dmg, reload, spread, ads, kick, range, pitch; public int mag, pellets = 1; public bool auto; }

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
        };
        public int[] ammo, reserve; public bool[] owned;
        public int Current { get; private set; }
        public static float TestFireUntil;   // test hook: hold the trigger until this time
        public WeaponDef Def => Defs[Current];
        public bool Reloading => reloadUntil > Time.time;
        public bool Firing => Time.time - lastShotAt < 0.8f; float lastShotAt = -99;
        float nextShot, reloadUntil; int combo; PlayerController pc; Actor me; Transform gun; Light flash; float flashOff;
        static readonly int[] Punch = { Animator.StringToHash("Jab"), Animator.StringToHash("Cross"), Animator.StringToHash("Hook") };
        // Original gun keys: 2 pistol, 4 Uzi, 5 M4, 6 AK, 7 SAW, 8 AA-12, 9 sniper (1 and 3 switch the view).
        static readonly (Key key, int slot)[] GunKeys = { (Key.Digit2, 1), (Key.Digit4, 2), (Key.Digit5, 3), (Key.Digit6, 4), (Key.Digit7, 5), (Key.Digit8, 6), (Key.Digit9, 7) };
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
            i = Mathf.Clamp(i, 0, Defs.Length - 1); if (!owned[i]) return; Current = i; reloadUntil = 0; if (i > 0) lastGun = i;
            if (gun == null && pc.animator && pc.animator.isHuman)
            {
                var hand = pc.animator.GetBoneTransform(HumanBodyBones.RightHand);
                if (hand) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>()); g.layer = 2; gun = g.transform; gun.SetParent(hand, false); var wa = World.WorldAssets.Instance; if (wa && wa.metalDark) g.GetComponent<Renderer>().sharedMaterial = wa.metalDark; }
            }
            if (gun) { gun.gameObject.SetActive(i > 0); float len = i >= 3 ? 0.7f : 0.24f; var s = gun.parent.lossyScale.x; gun.localScale = new Vector3(0.045f, 0.11f, len) / Mathf.Max(0.0001f, s); gun.localPosition = new Vector3(0, 0.1f, 0.04f) / Mathf.Max(0.0001f, s); }
            Sfx.Ui(660);
        }

        void Update()
        {
            if (flash.enabled && Time.time > flashOff) flash.enabled = false;
            if (pc.InputLocked || me.dead || Cursor.lockState != CursorLockMode.Locked || PlayerVehicle.Driving) return;
            var kb = Keyboard.current;
            if (kb != null)
            {
                foreach (var (key, slot) in GunKeys) if (kb[key].wasPressedThisFrame) Select(slot);
                if (kb.qKey.wasPressedThisFrame) Select(Current == 0 ? lastGun : 0);          // draw / holster
                if (kb.jKey.wasPressedThisFrame && Time.time >= nextShot) { nextShot = Time.time + Defs[0].rate; Melee(Defs[0]); }
                if (kb.kKey.wasPressedThisFrame && Time.time >= nextShot) { nextShot = Time.time + 0.7f; Melee(Defs[0], true); }
            }
            if (GameInput.NextWeapon.WasPressedThisFrame()) Step(1);
            if (GameInput.PrevWeapon.WasPressedThisFrame()) Step(-1);
            var d = Def;
            if (Current > 0 && GameInput.Reload.WasPressedThisFrame()) StartReload();
            if (reloadUntil > 0 && Time.time >= reloadUntil) { int need = d.mag - ammo[Current], take = Mathf.Min(need, reserve[Current]); ammo[Current] += take; reserve[Current] -= take; reloadUntil = 0; }
            bool trigger = (d.auto ? GameInput.Fire.IsPressed() : GameInput.Fire.WasPressedThisFrame()) || Time.time < TestFireUntil;
            if (!trigger || Time.time < nextShot || Reloading) return;
            nextShot = Time.time + d.rate;
            if (Current == 0) { Melee(d); return; }
            if (ammo[Current] <= 0) { StartReload(); Sfx.Ui(220); return; }
            ammo[Current]--; Shoot(d);
        }

        void Step(int dir) { for (int k = 1; k <= Defs.Length; k++) { int i = (Current + dir * k + Defs.Length * 2) % Defs.Length; if (owned[i]) { Select(i); return; } } }
        void StartReload() { if (Reloading || ammo[Current] >= Def.mag || reserve[Current] <= 0) return; reloadUntil = Time.time + Def.reload; Sfx.Ui(330); }

        void Melee(WeaponDef d, bool kick = false)
        {
            if (pc.animator) pc.animator.SetTrigger(kick ? KickId : Punch[combo++ % 3]);
            foreach (var a in Actor.All)
            {
                if (a == me || a.dead) continue; var to = a.transform.position - transform.position; to.y = 0;
                if (to.magnitude < d.range && Vector3.Dot(to.normalized, transform.forward) > 0.35f) { a.Damage(kick ? d.dmg * 1.6f : d.dmg, me); Police.Crime(a, false); Sfx.At(Sfx.Shot(0.5f, 0.08f), a.Chest, 0.5f, 30); break; }
            }
        }

        void Shoot(WeaponDef d)
        {
            var cam = Camera.main.transform; float spread = pc.Aiming ? d.ads : d.spread;
            var muzzle = transform.position + Vector3.up * 1.4f + transform.forward * 0.6f + transform.right * 0.2f;
            for (int p = 0; p < d.pellets; p++)
            {
                var dir = (cam.forward + cam.right * Random.Range(-spread, spread) + cam.up * Random.Range(-spread, spread)).normalized;
                // Start the ray at the player's depth so walls between camera and player don't eat the shot.
                var origin = cam.position + cam.forward * Vector3.Dot(muzzle - cam.position, cam.forward);
                Vector3 end = origin + dir * d.range;
                if (Physics.Raycast(origin, dir, out var hit, d.range, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore))
                {
                    end = hit.point; var a = hit.collider.GetComponentInParent<Actor>();
                    if (a != null && !a.dead) { a.Damage(d.dmg, me); Police.Crime(a, a.dead); }
                    else { Fx.Spark(hit.point, hit.normal); BuildingDamage.Mark(hit); }
                }
                Fx.Tracer(muzzle, end);
            }
            flash.enabled = true; flashOff = Time.time + 0.045f;
            Sfx.At(Sfx.Shot(d.pitch, 0.32f), muzzle, 0.9f, 220);
            pc.Pitch -= d.kick * Mathf.Rad2Deg * (pc.Aiming ? 0.6f : 1f); pc.Yaw += Random.Range(-d.kick, d.kick) * 20f;
            lastShotAt = Time.time; Police.Gunfire(muzzle); Traffic.Pedestrians.Alarm(muzzle, 45);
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
