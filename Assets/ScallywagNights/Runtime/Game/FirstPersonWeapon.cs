// First-person weapon presentation (presentation only: the world-space rig stays the authority for muzzle and
// impact checks). The weapon, gloved hands and sleeves hang off the camera, posed from the weapon's
// FirstPersonPreset:
//   hip carry      the preset's hip position, with walking bob, mouse-look sway that lags and settles, a sprint
//                  lower, a reload dip, and lowering near walls (it vanishes rather than clip into them).
//   aim down sights  the weapon's own sight line (iron sights, or the optic it wears) is laid on the screen centre:
//                  the rear sight / optic sits `eyeRelief` in front of the eye and the line runs straight ahead.
//                  Field of view eases to the preset's sight FOV; a magnified scope hands over to the scope
//                  picture drawn by the HUD at full aim.
//   recoil         kicks back and up per preset, less when aiming, and settles.
using UnityEngine;
using UnityEngine.Rendering;
using ScallywagNights.Player;

namespace ScallywagNights.Game
{
    internal sealed class FirstPersonWeapon
    {
        static readonly string[] Art = { "", "EW01", "EW02", "EW05", "EW03", "EW05", "EW02", "EW06", "RPG", "KNIFE", "MACHETE" };
        static readonly float[] Length = { 0, .24f, .43f, .57f, .60f, .66f, .53f, .72f, 1.2f, .3f, .6f };
        internal static string ArtFor(int s) => s > 0 && s < Art.Length ? Art[s] : null;
        internal static float LengthFor(int s) => s > 0 && s < Length.Length ? Length[s] : .5f;
        // Read by the camera and the HUD.
        internal static float AimBlend { get; private set; }
        internal static float ViewFov { get; private set; } = 70;
        internal static OpticType ActiveOptic { get; private set; }
        internal static bool ScopeView => ActiveOptic == OpticType.Magnified && AimBlend > .93f;
        internal static bool Showing { get; private set; }

        Transform[] rightHands, leftHands, muzzles, opticRoots; WeaponGrip.Sleeve rSleeve, lSleeve;
        Vector3[] rearSight, frontSight; float[] lineHeight; OpticType[] builtOptic; Transform[] parts;
        internal bool ViewMuzzle(out Vector3 p) { p = default; if (!root || !root.activeInHierarchy || muzzles == null || slot <= 0 || slot >= muzzles.Length || !muzzles[slot]) return false; p = muzzles[slot].position; return true; }
        GameObject root;
        Transform[] models;
        float aimBlend, lowerBlend, sprintBlend, stride, bobWeight;
        Vector3 swayRot, swayVel, lastEuler; bool haveEuler;
        int slot;
        bool unavailable;

        internal void Tick(Camera camera, int selected, bool visible, bool aim, float reloadPhase, float recoil, float speed)
        {
            CombatSettings.Load();
            if (!visible || !camera || selected <= 0)
            {
                Hide();
                ViewFov = Mathf.Lerp(ViewFov, CombatSettings.FieldOfView, 1 - Mathf.Exp(-12 * Time.deltaTime)); AimBlend = aimBlend = Mathf.MoveTowards(aimBlend, 0, Time.deltaTime * 6);
                return;
            }
            if (!root && !Build(camera)) return;
            if (root.transform.parent != camera.transform) root.transform.SetParent(camera.transform, false);
            var preset = FirstPersonPreset.For(selected);
            if (slot != selected)
            {
                if (slot > 0 && models[slot]) models[slot].gameObject.SetActive(false);
                slot = selected;
                if (models[slot]) models[slot].gameObject.SetActive(true);
            }
            if (!models[slot]) { Hide(); return; }
            if (builtOptic[slot] != preset.optic || !opticRoots[slot]) Fit(slot, preset);
            ActiveOptic = preset.optic;
            root.SetActive(true); Showing = true;

            float dt = Mathf.Min(Time.deltaTime, .05f);
            // aim blend: an eased approach over the preset's time, scaled by the player's setting
            float adsRate = 1f / Mathf.Max(.05f, preset.adsTime / Mathf.Max(.2f, CombatSettings.AdsSpeed));
            aimBlend = Mathf.MoveTowards(aimBlend, aim && reloadPhase <= 0 ? 1 : 0, dt * adsRate);
            float a = Mathf.SmoothStep(0, 1, aimBlend); AimBlend = aimBlend;
            // magnifying optics set the zoom themselves (4× scope, 2.5× digital); the rest use the weapon's own ADS field of view
            float zoom = preset.optic == OpticType.Magnified ? 4 : preset.optic == OpticType.Digital ? 2.5f : 1;
            float adsFov = zoom > 1 ? Mathf.Min(preset.adsFov, 2 * Mathf.Atan(Mathf.Tan(CombatSettings.FieldOfView * .5f * Mathf.Deg2Rad) / zoom) * Mathf.Rad2Deg) : preset.adsFov;
            ViewFov = Mathf.Lerp(CombatSettings.FieldOfView, adsFov, a);

            // walking bob: a figure-eight, almost gone when aiming; only on foot (flying or in the air there are no steps,
            // just a slow drift)
            var body = GameBootstrap.Instance ? GameBootstrap.Instance.Player : null;
            var feet = body ? body.GetComponent<CharacterController>() : null;
            bool airborne = body && (body.Flying || feet && !feet.isGrounded);
            float moving = airborne ? 0 : Mathf.Clamp01(speed / 4.5f);
            bobWeight = Mathf.MoveTowards(bobWeight, CombatSettings.WeaponBob ? moving : 0, dt * 3);
            stride += dt * (3.2f + Mathf.Min(speed, 8f) * .9f);
            var bob = new Vector3(Mathf.Sin(stride) * .006f, -Mathf.Abs(Mathf.Cos(stride)) * .007f, 0) * bobWeight * preset.bob * (1 - a * .88f);
            // look sway: the weapon trails the camera's turn and springs back
            var e = camera.transform.eulerAngles;
            if (haveEuler)
            {
                float dy = Mathf.DeltaAngle(lastEuler.y, e.y), dx = Mathf.DeltaAngle(lastEuler.x, e.x);
                var target = new Vector3(Mathf.Clamp(-dx * .6f, -4, 4), Mathf.Clamp(-dy * .6f, -5, 5), Mathf.Clamp(dy * .35f, -3, 3)) * preset.sway * (1 - a * .75f);
                swayRot = Vector3.SmoothDamp(swayRot, target, ref swayVel, .09f, Mathf.Infinity, dt);
            }
            lastEuler = e; haveEuler = true;
            // sprinting: carried low and canted
            sprintBlend = Mathf.MoveTowards(sprintBlend, speed > 5.6f && !aim && !airborne ? 1 : 0, dt * 4);
            float reloadDip = Mathf.Sin(Mathf.PI * Mathf.Clamp01(reloadPhase));
            float kick = Mathf.Clamp01(recoil / 12) * (CombatSettings.CameraShake ? 1 : .6f);

            // the two poses
            var hipPos = preset.hipPosition; var hipRot = Quaternion.Euler(preset.hipEuler);
            var r = rearSight[slot] + Vector3.up * (lineHeight[slot] + preset.sightLift);
            var f = frontSight[slot] + Vector3.up * (lineHeight[slot] + preset.sightLift);
            var line = preset.optic == OpticType.IronSights ? (f - r).normalized : Vector3.forward;
            var adsRot = Quaternion.FromToRotation(line, Vector3.forward);
            var adsPos = new Vector3(0, 0, preset.eyeRelief) + preset.adsNudge - adsRot * r;
            if (body && body.Flying) bob += new Vector3(Mathf.Sin(Time.time * .9f) * .002f, Mathf.Sin(Time.time * 1.3f) * .0025f, 0) * (1 - a * .9f);   // hover drift
            var pos = Vector3.Lerp(hipPos, adsPos, a) + bob;
            var rot = Quaternion.Slerp(hipRot, adsRot, a);

            // obstruction: lower near walls, hide at contact
            var tip = camera.transform.TransformPoint(pos + Vector3.forward * (Length[slot] * .55f));
            var toTip = tip - camera.transform.position;
            bool covered = Physics.SphereCast(camera.transform.position, .065f, toTip.normalized, out var wall, toTip.magnitude, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore);
            if (covered && wall.distance < .25f) { root.SetActive(false); Showing = false; return; }
            lowerBlend = Mathf.MoveTowards(lowerBlend, covered ? 1 : 0, dt * 10);

            pos.y -= .16f * reloadDip + .13f * lowerBlend + .05f * sprintBlend;
            pos.z -= preset.kickBack * kick * (1 - a * .45f) + .1f * lowerBlend;
            pos.x += .03f * sprintBlend;
            rot = rot * Quaternion.Euler(swayRot) * Quaternion.Euler(-preset.kickPitch * kick * (1 - a * .5f) + 31 * reloadDip + 24 * lowerBlend + 14 * sprintBlend, -13 * reloadDip - 18 * sprintBlend, 8 * reloadDip + 10 * sprintBlend);
            root.transform.localPosition = pos; root.transform.localRotation = rot;
            // a magnified scope hands over to the scope picture at full aim
            if (ScopeView) foreach (var rr in models[slot].GetComponentsInChildren<Renderer>()) rr.enabled = false;
            else if (!models[slot].GetComponentInChildren<Renderer>().enabled) foreach (var rr in models[slot].GetComponentsInChildren<Renderer>()) rr.enabled = true;
            // a collimated reticle is only seen through its glass: hide it when the eye is off the axis
            if (opticRoots[slot]) foreach (var rr in opticRoots[slot].GetComponentsInChildren<Renderer>(true))
            {
                if (rr.name == "Red dot" || rr.name == "Holo reticle" || rr.name == "Screen feed") rr.enabled = a > .55f && !ScopeView;
                else if (rr.name == "Screen" || rr.name == "Digital housing") rr.enabled = a <= .55f;   // aimed: you look into the feed, not at the box
            }
            Sleeves(camera.transform);
        }

        // Sleeves run from each glove's wrist back and down toward the elbow and shoulder, in the camera's space.
        void Sleeves(Transform cam)
        {
            var rh = rightHands != null ? rightHands[slot] : null; var lh = leftHands != null ? leftHands[slot] : null;
            if (!rh || ScopeView) { rSleeve?.Hide(); lSleeve?.Hide(); return; }
            Vector3 L(Vector3 camLocal) => root.transform.InverseTransformPoint(cam.TransformPoint(camLocal));
            var rw = cam.InverseTransformPoint(rh.GetComponent<WeaponGrip.Wrist>().World); var re = rw + new Vector3(.11f, -.2f, -.17f);
            rSleeve.Set(L(rw), L(re), L(re + new Vector3(.02f, -.12f, -.26f)));
            if (!lh) { lSleeve.Hide(); return; }
            var lw = cam.InverseTransformPoint(lh.GetComponent<WeaponGrip.Wrist>().World); var le = lw + new Vector3(-.1f, -.19f, -.18f);
            lSleeve.Set(L(lw), L(le), L(le + new Vector3(-.05f, -.1f, -.26f)));
        }

        // Finds the top line of the weapon (rear and front sight positions) from its mesh, and fits the optic.
        void Fit(int i, FirstPersonPreset preset)
        {
            var pivot = models[i]; var part = parts[i]; float len = Length[i];
            if (opticRoots[i]) Object.Destroy(opticRoots[i].gameObject);
            float zr = -len / 2 + preset.rearAt * len, zf = -len / 2 + preset.frontAt * len;
            rearSight[i] = new Vector3(0, TopAt(pivot, part, zr), zr); frontSight[i] = new Vector3(0, TopAt(pivot, part, zf), zf);
            // the rear sight stands on the highest point behind it, so nothing on the weapon's back end hides the picture
            // (a handgun's sights both sit on the slide's highest line, so nothing between them rises into the picture)
            for (float z = -len / 2; z < (i == 1 ? zf : zr); z += .01f) rearSight[i].y = Mathf.Max(rearSight[i].y, TopAt(pivot, part, z));
            if (i == 1) frontSight[i].y = Mathf.Max(frontSight[i].y, rearSight[i].y);
            if (preset.optic != OpticType.IronSights)
            {   // an optic sits level on its mount, high enough that the line clears everything behind it (receiver, stock comb)
                float top = rearSight[i].y;
                for (float z = -len / 2; z <= zf; z += .015f) top = Mathf.Max(top, TopAt(pivot, part, z));
                rearSight[i].y = top; frontSight[i] = new Vector3(0, top, zf);
            }
            opticRoots[i] = Optics.Build(preset.optic, pivot, rearSight[i], frontSight[i], out lineHeight[i], i == 1);
            foreach (var r in opticRoots[i].GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            builtOptic[i] = preset.optic;
        }

        // The highest point of the weapon near the centre line at view-space depth z (mesh vertices when they can be
        // read; the bounding box otherwise).
        static float TopAt(Transform pivot, Transform part, float z)
        {
            float best = float.MinValue, fallback = float.MinValue;
            foreach (var mf in part.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh; if (!m) continue;
                var toPivot = pivot.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var b = m.bounds; for (int c = 0; c < 8; c++) { var q = toPivot.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1))); fallback = Mathf.Max(fallback, q.y); }
                if (!m.isReadable) continue;
                // every triangle that crosses depth z near the centre line: its highest corner (a box's flat top has
                // vertices only at its edges and ends, so single vertices are not enough)
                var v = m.vertices; var tri = m.triangles; var qs = new Vector3[v.Length];
                for (int k = 0; k < v.Length; k++) qs[k] = toPivot.MultiplyPoint3x4(v[k]);
                for (int k = 0; k + 2 < tri.Length; k += 3)
                {
                    Vector3 a = qs[tri[k]], b2 = qs[tri[k + 1]], c2 = qs[tri[k + 2]];
                    if (Mathf.Min(a.z, Mathf.Min(b2.z, c2.z)) > z + .005f || Mathf.Max(a.z, Mathf.Max(b2.z, c2.z)) < z - .005f) continue;
                    if (Mathf.Min(a.x, Mathf.Min(b2.x, c2.x)) > .02f || Mathf.Max(a.x, Mathf.Max(b2.x, c2.x)) < -.02f) continue;
                    best = Mathf.Max(best, Mathf.Max(a.y, Mathf.Max(b2.y, c2.y)));
                }
            }
            return best > float.MinValue ? best : fallback;
        }

        bool Build(Camera camera)
        {
            if (unavailable) return false;
            var kit = Resources.Load<GameObject>("FirstPersonWeaponKit");
            if (!kit) { unavailable = true; return false; }
            root = new GameObject("First-person weapon presentation");
            root.transform.SetParent(camera.transform, false);
            int n = Art.Length;
            models = new Transform[n]; parts = new Transform[n]; rightHands = new Transform[n]; leftHands = new Transform[n]; muzzles = new Transform[n];
            opticRoots = new Transform[n]; rearSight = new Vector3[n]; frontSight = new Vector3[n]; lineHeight = new float[n]; builtOptic = new OpticType[n];
            rSleeve = new WeaponGrip.Sleeve(root.transform); lSleeve = new WeaponGrip.Sleeve(root.transform);
            for (int i = 1; i < n; i++)
            {
                var source = kit.transform.Find(Art[i]); if (!source) source = ProceduralWeapons.Template(Art[i]);
                if (!source) continue;
                var pivot = new GameObject("Weapon view " + i).transform;
                pivot.SetParent(root.transform, false);
                var part = Object.Instantiate(source, pivot, false);
                var renderers = part.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) { Object.Destroy(pivot.gameObject); continue; }
                foreach (var r in renderers) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
                // The imported kit uses +X as the barrel axis. Fit in source space, before attaching to the moving camera.
                var sourceBounds = new Bounds(); bool first = true;
                foreach (var r in renderers)
                {
                    var b = r.localBounds; var matrix = pivot.worldToLocalMatrix * r.localToWorldMatrix;
                    for (int corner = 0; corner < 8; corner++)
                    {
                        var p = matrix.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1)));
                        if (first) { sourceBounds = new Bounds(p, Vector3.zero); first = false; } else sourceBounds.Encapsulate(p);
                    }
                }
                float scale = Length[i] / Mathf.Max(.01f, sourceBounds.size.x);
                var rotation = Quaternion.Euler(0, -90, 0);
                part.localRotation = rotation; part.localScale = Vector3.one * scale; part.localPosition = -(rotation * sourceBounds.center) * scale;
                foreach (var collider in part.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                if (WeaponGrip.TryGet(Art[i], out var spec))   // gloved hands closed round the grip and the handguard
                {
                    WeaponGrip.Frames(part, spec, out var fr, out var fl);
                    var rh = WeaponGrip.BuildHand(pivot, spec.gripR); rh.SetPositionAndRotation(fr.pos, fr.rot);
                    Transform lh = null;
                    if (!spec.pistol) { lh = WeaponGrip.BuildHand(pivot, spec.supportR, true); lh.localScale = new Vector3(-1, 1, 1); lh.SetPositionAndRotation(fl.pos, fl.rot); }
                    rightHands[i] = rh; leftHands[i] = lh;
                    var mz = new GameObject("Muzzle").transform; mz.SetParent(part, false); mz.localPosition = WeaponGrip.Local(spec.muzzle); muzzles[i] = mz;
                }
                pivot.gameObject.SetActive(false);
                models[i] = pivot; parts[i] = part; builtOptic[i] = (OpticType)(-1);
            }
            return true;
        }

        // The editor tool re-fits after a preset change.
        internal void Refit() { if (models == null) return; for (int i = 1; i < models.Length; i++) if (models[i]) builtOptic[i] = (OpticType)(-1); }
        internal Transform Root => root ? root.transform : null;

        internal void Hide() { Showing = false; if (root && root.activeSelf) root.SetActive(false); }
        internal void Dispose() { if (root) Object.Destroy(root); }
    }
}
