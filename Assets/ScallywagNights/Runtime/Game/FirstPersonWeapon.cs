using UnityEngine;
using UnityEngine.Rendering;
using ScallywagNights.Player;

namespace ScallywagNights.Game
{
    // Presentation only. The world-space rig remains the authority for all muzzle and impact checks.
    internal sealed class FirstPersonWeapon
    {
        static readonly string[] Art = { "", "EW01", "EW02", "EW05", "EW03", "EW05", "EW02", "EW06", "RPG", "KNIFE", "MACHETE" };
        static readonly float[] Length = { 0, .24f, .43f, .57f, .60f, .66f, .53f, .72f, 1.2f, .3f, .6f };
        internal static string ArtFor(int s) => s > 0 && s < Art.Length ? Art[s] : null;
        internal static float LengthFor(int s) => s > 0 && s < Length.Length ? Length[s] : .5f;
        Transform[] rightHands, leftHands, muzzles; WeaponGrip.Sleeve rSleeve, lSleeve;
        // Where the weapon on screen ends: tracers and the flash start here so the shot leaves this barrel.
        internal bool ViewMuzzle(out Vector3 p) { p = default; if (!root || !root.activeInHierarchy || muzzles == null || slot <= 0 || slot >= muzzles.Length || !muzzles[slot]) return false; p = muzzles[slot].position; return true; }   // gloved hands on each weapon, sleeves to the elbows
        GameObject root;
        Transform[] models;
        float aimBlend, lowerBlend, stride;
        int slot;
        bool unavailable;

        internal void Tick(Camera camera, int selected, bool visible, bool aim, float reloadPhase, float recoil, float speed)
        {
            if (!visible || !camera || selected <= 0)
            {
                Hide();
                return;
            }
            if (!root && !Build(camera)) return;
            if (root.transform.parent != camera.transform) root.transform.SetParent(camera.transform, false);
            if (slot != selected)
            {
                if (slot > 0 && models[slot]) models[slot].gameObject.SetActive(false);
                slot = selected;
                if (models[slot]) models[slot].gameObject.SetActive(true);
            }
            if (!models[slot]) { Hide(); return; }
            root.SetActive(true);

            float dt = Time.deltaTime;
            stride += dt * (4f + Mathf.Min(speed, 7f));
            float sway = Mathf.Min(speed, 7f) * .0014f;
            aimBlend = Mathf.MoveTowards(aimBlend, aim ? 1f : 0f, dt * 8);
            var hip = new Vector3(.225f + Mathf.Sin(stride) * sway, -.185f + Mathf.Cos(stride * 2) * sway, .37f);
            var aimAt = new Vector3(.05f, -.104f, .40f);
            float reloadDip = Mathf.Sin(Mathf.PI * Mathf.Clamp01(reloadPhase));
            float kick = Mathf.Clamp01(recoil / 12);
            Vector3 local = Vector3.Lerp(hip, aimAt, aimBlend);
            // Suppress the overlay entirely at very close walls. Lowering at longer distances gives
            // a readable obstruction cue without moving the physical weapon or changing ballistics.
            var tip = camera.transform.TransformPoint(local + Vector3.forward * (Length[slot] * .55f));
            var toTip = tip - camera.transform.position;
            bool covered = Physics.SphereCast(camera.transform.position, .065f, toTip.normalized, out var wall,
                toTip.magnitude, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore);
            if (covered && wall.distance < .25f) { root.SetActive(false); return; }
            lowerBlend = Mathf.MoveTowards(lowerBlend, covered ? 1 : 0, dt * 12);
            local.y -= .18f * reloadDip + .14f * lowerBlend;
            local.z -= .075f * kick + .12f * lowerBlend;
            root.transform.localPosition = local;
            root.transform.localRotation = Quaternion.Euler(31 * reloadDip + 26 * lowerBlend - 9 * kick, -13 * reloadDip, 8 * reloadDip);
            Sleeves(camera.transform);
        }

        // Sleeves run from each glove's wrist back and down toward the elbow and shoulder, in the camera's space.
        void Sleeves(Transform cam)
        {
            var rh = rightHands != null ? rightHands[slot] : null; var lh = leftHands != null ? leftHands[slot] : null;
            if (!rh) { rSleeve?.Hide(); lSleeve?.Hide(); return; }
            Vector3 L(Vector3 camLocal) => root.transform.InverseTransformPoint(cam.TransformPoint(camLocal));
            var rw = cam.InverseTransformPoint(rh.GetComponent<WeaponGrip.Wrist>().World); var re = rw + new Vector3(.11f, -.2f, -.17f);
            rSleeve.Set(L(rw), L(re), L(re + new Vector3(.02f, -.12f, -.26f)));
            if (!lh) { lSleeve.Hide(); return; }
            var lw = cam.InverseTransformPoint(lh.GetComponent<WeaponGrip.Wrist>().World); var le = lw + new Vector3(-.1f, -.19f, -.18f);
            lSleeve.Set(L(lw), L(le), L(le + new Vector3(-.05f, -.1f, -.26f)));
        }

        bool Build(Camera camera)
        {
            if (unavailable) return false;
            var kit = Resources.Load<GameObject>("FirstPersonWeaponKit");
            if (!kit) { unavailable = true; return false; }
            root = new GameObject("First-person weapon presentation");
            root.transform.SetParent(camera.transform, false);
            models = new Transform[Art.Length]; rightHands = new Transform[Art.Length]; leftHands = new Transform[Art.Length]; muzzles = new Transform[Art.Length];
            rSleeve = new WeaponGrip.Sleeve(root.transform); lSleeve = new WeaponGrip.Sleeve(root.transform);
            for (int i = 1; i < Art.Length; i++)
            {
                var source = kit.transform.Find(Art[i]); if (!source) source = ProceduralWeapons.Template(Art[i]);
                if (!source) continue;
                var pivot = new GameObject("Weapon view " + i).transform;
                pivot.SetParent(root.transform, false);
                var part = Object.Instantiate(source, pivot, false);
                var renderers = part.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) { Object.Destroy(pivot.gameObject); continue; }
                foreach (var r in renderers)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
                // The imported kit uses +X as the barrel axis. Fit in source space, before
                // attaching to the moving camera (world AABB would otherwise depend on yaw).
                var sourceBounds = new Bounds();
                bool first = true;
                foreach (var r in renderers)
                {
                    var b = r.localBounds;
                    var matrix = pivot.worldToLocalMatrix * r.localToWorldMatrix;
                    for (int corner = 0; corner < 8; corner++)
                    {
                        var p = matrix.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(
                            (corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1)));
                        if (first) { sourceBounds = new Bounds(p, Vector3.zero); first = false; }
                        else sourceBounds.Encapsulate(p);
                    }
                }
                float scale = Length[i] / Mathf.Max(.01f, sourceBounds.size.x);
                var rotation = Quaternion.Euler(0, -90, 0);
                part.localRotation = rotation;
                part.localScale = Vector3.one * scale;
                part.localPosition = -(rotation * sourceBounds.center) * scale;
                foreach (var collider in part.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                if (WeaponGrip.TryGet(Art[i], out var spec))   // gloved hands closed round the grip and the handguard
                {
                    WeaponGrip.Frames(part, spec, out var fr, out var fl);
                    var rh = WeaponGrip.BuildHand(pivot, spec.gripR); rh.SetPositionAndRotation(fr.pos, fr.rot);
                    Transform lh = null;   // handguns are held one-handed
                    if (!spec.pistol) { lh = WeaponGrip.BuildHand(pivot, spec.supportR, true); lh.localScale = new Vector3(-1, 1, 1); lh.SetPositionAndRotation(fl.pos, fl.rot); }
                    rightHands[i] = rh; leftHands[i] = lh;
                    var mz = new GameObject("Muzzle").transform; mz.SetParent(part, false); mz.localPosition = WeaponGrip.Local(spec.muzzle); muzzles[i] = mz;
                }
                pivot.gameObject.SetActive(false);
                models[i] = pivot;
            }
            return true;
        }

        internal void Hide() { if (root && root.activeSelf) root.SetActive(false); }
        internal void Dispose() { if (root) Object.Destroy(root); }
    }
}
