using UnityEngine;
using UnityEngine.Rendering;
using ScallywagNights.Player;

namespace ScallywagNights.Game
{
    // Presentation only. The world-space rig remains the authority for all muzzle and impact checks.
    internal sealed class FirstPersonWeapon
    {
        static readonly string[] Art = { "", "EW01", "EW02", "EW05", "EW03", "EW05", "EW02", "EW06" };
        static readonly float[] Length = { 0, .24f, .43f, .57f, .60f, .66f, .53f, .72f };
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
        }

        bool Build(Camera camera)
        {
            if (unavailable) return false;
            var kit = Resources.Load<GameObject>("FirstPersonWeaponKit");
            if (!kit) { unavailable = true; return false; }
            root = new GameObject("First-person weapon presentation");
            root.transform.SetParent(camera.transform, false);
            models = new Transform[Art.Length];
            for (int i = 1; i < Art.Length; i++)
            {
                var source = kit.transform.Find(Art[i]);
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
                pivot.gameObject.SetActive(false);
                models[i] = pivot;
            }
            return true;
        }

        internal void Hide() { if (root && root.activeSelf) root.SetActive(false); }
        internal void Dispose() { if (root) Object.Destroy(root); }
    }
}
