// Hands that hold the weapon.
// Grip points are measured from the weapon kit (Models/Kits/weapons.glb). First person gets gloved hands closed
// around the grip and the handguard, with sleeves back to the elbow. Third person places the real weapon model and
// bends both of the character's arms onto it (two-bone IK), then closes the fingers, so the hands hold the gun
// instead of the gun floating beside them.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScallywagNights.Game
{
    internal static class WeaponGrip
    {
        // In the kit's own numbers (glTF space: muzzle toward -x, stock toward +x; the import flips x).
        // grip: centre of the pistol grip, rake: how far its bottom leans toward the stock (degrees), gripR: its radius.
        // support: where the other hand goes (the handguard on long guns, around the firing hand on pistols).
        internal struct Spec { public Vector2 grip, support, muzzle; public float rake, gripR, supportR; public bool pistol; }   // muzzle: the tip of the bore
        static readonly Dictionary<string, Spec> Specs = new Dictionary<string, Spec>
        {
            ["EW01"] = new Spec { muzzle = new Vector2(-.212f, .034f), grip = new Vector2(.012f, -.062f), rake = 20, gripR = .019f, support = new Vector2(.016f, -.068f), supportR = .034f, pistol = true },
            ["EW02"] = new Spec { muzzle = new Vector2(-.577f, .03f), grip = new Vector2(.004f, -.058f), rake = 17, gripR = .016f, support = new Vector2(-.24f, .03f), supportR = .028f },
            ["EW03"] = new Spec { muzzle = new Vector2(-.617f, .035f), grip = new Vector2(.004f, -.058f), rake = 17, gripR = .016f, support = new Vector2(-.26f, .03f), supportR = .036f },
            ["EW05"] = new Spec { muzzle = new Vector2(-.582f, .045f), grip = new Vector2(.004f, -.058f), rake = 17, gripR = .016f, support = new Vector2(-.36f, .022f), supportR = .045f },
            ["EW06"] = new Spec { muzzle = new Vector2(-.727f, .035f), grip = new Vector2(.004f, -.058f), rake = 17, gripR = .016f, support = new Vector2(-.30f, .03f), supportR = .036f },
            // procedural (ProceduralWeapons): the launcher is shouldered like a long gun; blades are held in a fist, handle along the blade
            ["RPG"] = new Spec { muzzle = new Vector2(-.84f, 0), grip = new Vector2(.06f, -.1f), rake = 15, gripR = .018f, support = new Vector2(-.2f, -.09f), supportR = .03f },
            ["KNIFE"] = new Spec { muzzle = new Vector2(-.18f, 0), grip = new Vector2(.06f, 0), rake = 80, gripR = .014f, support = new Vector2(.06f, -.03f), supportR = .03f, pistol = true },
            ["MACHETE"] = new Spec { muzzle = new Vector2(-.45f, 0), grip = new Vector2(.07f, 0), rake = 80, gripR = .015f, support = new Vector2(.07f, -.03f), supportR = .03f, pistol = true },
        };
        internal static bool TryGet(string art, out Spec s) => Specs.TryGetValue(art ?? "", out s);
        internal static Vector3 Local(Vector2 g) => new Vector3(-g.x, g.y, 0);

        // A hand frame on the weapon, in world space: position and rotation of a hand whose local +Y runs up the
        // thing it holds, local +Z points the way the fingers wrap toward, and local +X is the back of a right hand.
        internal struct Frame { public Vector3 pos; public Quaternion rot; public float radius; public bool mirror, support; }

        internal static void Frames(Transform model, Spec s, out Frame right, out Frame left)
        {
            var F = model.TransformDirection(Vector3.right).normalized;           // toward the muzzle
            var U = model.TransformDirection(Vector3.up).normalized;
            var R = Vector3.Cross(U, F).normalized;
            float rake = s.rake * Mathf.Deg2Rad;
            var down = (-F * Mathf.Sin(rake) - U * Mathf.Cos(rake)).normalized;   // along the grip, bottom toward the stock
            var gy = -down; var gz = Vector3.ProjectOnPlane(F, gy).normalized;
            right = new Frame { pos = model.TransformPoint(Local(s.grip)), rot = Quaternion.LookRotation(gz, gy), radius = s.gripR };
            if (s.pistol)
            {   // the support hand cups the firing hand, a little lower and to the left
                left = new Frame { pos = model.TransformPoint(Local(s.support)) - R * .004f, rot = right.rot, radius = s.supportR, mirror = true };
            }
            else
            {   // support hand: palm up under the rail guard holding it up, fingers up the far side, thumb along the near side
                var lx = U; var ly = F; var lz = Vector3.Cross(lx, ly);
                left = new Frame { pos = model.TransformPoint(Local(s.support)), rot = Quaternion.LookRotation(lz, ly), radius = s.supportR, mirror = true, support = true };
            }
        }

        // ---------- first-person gloves ----------
        static Material glove, pad, sleeve, cuff;
        static Material Mat(Color c, float smooth, float metal)
        {
            var sh = Shader.Find("HDRP/Lit"); Material m;
            if (sh) { m = new Material(sh); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); }
            else { var wa = World.WorldAssets.Instance; m = wa && wa.metalDark ? new Material(wa.metalDark) : new Material(Shader.Find("Standard")); m.color = c; }
            return m;
        }
        static void Materials()
        {
            if (glove) return;
            glove = Mat(new Color(.13f, .135f, .15f), .25f, 0); pad = Mat(new Color(.24f, .25f, .28f), .4f, 0);
            sleeve = Mat(new Color(.10f, .12f, .14f), .12f, 0); cuff = Mat(new Color(.06f, .065f, .07f), .3f, .1f);
        }
        static GameObject Prim(PrimitiveType t, Transform parent, Material m)
        {
            var g = GameObject.CreatePrimitive(t); Object.Destroy(g.GetComponent<Collider>()); g.layer = 2;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true;
            g.transform.SetParent(parent, false); return g;
        }
        static void Ball(Transform p, Material m, Vector3 at, Vector3 size) { var b = Prim(PrimitiveType.Sphere, p, m).transform; b.localPosition = at; b.localScale = size; }
        static void Limb(Transform p, Material m, Vector3 a, Vector3 b, float r)
        {
            var d = b - a; var c = Prim(PrimitiveType.Cylinder, p, m).transform;
            c.localPosition = (a + b) * .5f; c.localRotation = Quaternion.FromToRotation(Vector3.up, d); c.localScale = new Vector3(r * 2, d.magnitude * .5f, r * 2);
            Ball(p, m, a, Vector3.one * r * 2); Ball(p, m, b, Vector3.one * r * 2);
        }
        // A right hand closed around a grip on local +Y of radius rg. Back of the hand toward +X, fingers wrap through +Z
        // and end on -X, the thumb lies along -X. Mirror the x scale for a left hand.
        internal static Transform BuildHand(Transform parent, float rg, bool support = false)
        {
            Materials();
            var h = new GameObject("Glove").transform; h.SetParent(parent, false);
            Ball(h, glove, new Vector3(rg * .6f + .009f, -.004f, -(rg * .6f + .009f)), new Vector3(.034f, .1f, .076f));     // palm, wrapped round the back of the grip
            var palm = h.GetChild(h.childCount - 1); palm.localRotation = Quaternion.Euler(0, 45, 0);
            Ball(h, pad, new Vector3(rg * .6f + .026f, .012f, -(rg * .3f + .008f)), new Vector3(.012f, .068f, .044f));      // knuckle guard
            h.GetChild(h.childCount - 1).localRotation = Quaternion.Euler(0, 30, 0);
            float[][] fingers = { new[] { .03f, .0098f }, new[] { .008f, .0102f }, new[] { -.014f, .0098f }, new[] { -.034f, .0086f } };
            foreach (var f in fingers)
            {
                float y = f[0], tr = f[1], R = rg + tr * .95f, a0 = support ? -.2f : -.55f, sweep = support ? (y < -.03f ? 1.75f : 1.95f) : (y < -.03f ? 3.0f : 3.3f);   // a support hand cradles: fingers stop up the far side
                var pts = new Vector3[4]; for (int k = 0; k < 4; k++) { float a = a0 + sweep * k / 3f; pts[k] = new Vector3(Mathf.Cos(a) * R, y, Mathf.Sin(a) * R); }
                for (int k = 0; k < 3; k++) Limb(h, glove, pts[k], pts[k + 1], tr);
                Ball(h, pad, pts[0], Vector3.one * tr * 2.2f);
            }
            if (support)
            {   // thumb along the near side, pointing up the bore
                Limb(h, glove, new Vector3(rg * .45f, -.01f, -(rg + .012f)), new Vector3(rg * .05f, .03f, -(rg + .012f)), .0118f);
                Limb(h, glove, new Vector3(rg * .05f, .03f, -(rg + .012f)), new Vector3(-rg * .15f, .062f, -(rg + .008f)), .0102f);
            }
            else
            {
                Limb(h, glove, new Vector3(-rg * .2f, .034f, -(rg + .01f)), new Vector3(-rg - .009f, .044f, .012f), .0118f);          // thumb
                Limb(h, glove, new Vector3(-rg - .009f, .044f, .012f), new Vector3(-rg - .006f, .047f, .042f), .0102f);
            }
            var c = Prim(PrimitiveType.Cylinder, h, cuff).transform; c.localPosition = new Vector3(rg * .5f + .022f, -.06f, -(rg * .5f + .036f));
            c.localRotation = Quaternion.Euler(-45, 35, 0); c.localScale = new Vector3(.058f, .02f, .058f);
            h.gameObject.AddComponent<Wrist>().local = new Vector3(rg * .5f + .024f, -.072f, -(rg * .5f + .044f));
            return h;
        }
        internal sealed class Wrist : MonoBehaviour { public Vector3 local; public Vector3 World => transform.TransformPoint(local); }

        // A sleeve from the wrist back to the elbow and on toward the shoulder, in the camera's space.
        internal sealed class Sleeve
        {
            readonly Transform fore, upper;
            internal Sleeve(Transform parent) { Materials(); fore = Seg(parent); upper = Seg(parent); }
            static Transform Seg(Transform parent)
            {
                var g = new GameObject("Sleeve").transform; g.SetParent(parent, false);
                var c = Prim(PrimitiveType.Cylinder, g, sleeve).transform; c.localPosition = Vector3.up; c.localScale = new Vector3(2, 1, 2);   // unit tube from 0 to +2 on y, scaled below
                return g;
            }
            static void Place(Transform s, Vector3 a, Vector3 b, float r)
            {
                var d = b - a; s.localPosition = a; s.localRotation = Quaternion.FromToRotation(Vector3.up, d); s.localScale = new Vector3(r, d.magnitude * .5f, r); s.gameObject.SetActive(true);
            }
            internal void Set(Vector3 wrist, Vector3 elbow, Vector3 shoulder) { Place(fore, wrist, elbow, .037f); Place(upper, elbow, shoulder, .045f); }
            internal void Hide() { fore.gameObject.SetActive(false); upper.gameObject.SetActive(false); }
        }

        // ---------- the character's own arms ----------
        // Bend shoulder-elbow-wrist so the wrist reaches `target`, the elbow bowing toward `pole`.
        internal static void TwoBone(Transform a, Transform b, Transform c, Vector3 target, Vector3 pole)
        {
            var A = a.position; float l1 = (b.position - A).magnitude, l2 = (c.position - b.position).magnitude;
            if (l1 < 1e-4f || l2 < 1e-4f) return;
            var t = target - A; float d = Mathf.Clamp(t.magnitude, Mathf.Abs(l1 - l2) + 1e-3f, (l1 + l2) * .999f); var dir = t.normalized;
            float x = (l1 * l1 - l2 * l2 + d * d) / (2 * d), h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
            var p = Vector3.ProjectOnPlane(pole - A, dir); if (p.sqrMagnitude < 1e-8f) p = Vector3.ProjectOnPlane(Vector3.down, dir); p.Normalize();
            var elbow = A + dir * x + p * h;
            a.rotation = Quaternion.FromToRotation(b.position - A, elbow - A) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, A + dir * d - b.position) * b.rotation;
        }

        internal sealed class Hand
        {
            internal Transform upper, lower, hand, index, middle, little; internal Transform[][] fingers; internal bool right;
            Quaternion[][] restLocal; Vector3 restFwdL, restPalmL; bool hasRest;
            internal Vector3 lastWrist, wantFwd, wantPalm; internal bool posed;
            internal int FingerCount { get { int n = 0; foreach (var c in fingers) if (c[0]) n++; return n; } }

            internal static Hand Of(Animator an, bool right)
            {
                if (!an || !an.isHuman) return null;
                Transform B(HumanBodyBones r, HumanBodyBones l) => an.GetBoneTransform(right ? r : l);
                var h = new Hand { right = right, upper = B(HumanBodyBones.RightUpperArm, HumanBodyBones.LeftUpperArm), lower = B(HumanBodyBones.RightLowerArm, HumanBodyBones.LeftLowerArm), hand = B(HumanBodyBones.RightHand, HumanBodyBones.LeftHand),
                    index = B(HumanBodyBones.RightIndexProximal, HumanBodyBones.LeftIndexProximal), middle = B(HumanBodyBones.RightMiddleProximal, HumanBodyBones.LeftMiddleProximal), little = B(HumanBodyBones.RightLittleProximal, HumanBodyBones.LeftLittleProximal) };
                if (!h.upper || !h.lower || !h.hand) return null;
                HumanBodyBones[][] chains = right
                    ? new[] { new[] { HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal }, new[] { HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal }, new[] { HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal }, new[] { HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal }, new[] { HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate, HumanBodyBones.RightThumbDistal } }
                    : new[] { new[] { HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal }, new[] { HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal }, new[] { HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal }, new[] { HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal }, new[] { HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.LeftThumbDistal } };
                h.fingers = new Transform[chains.Length][];
                for (int i = 0; i < chains.Length; i++) { h.fingers[i] = new Transform[3]; for (int k = 0; k < 3; k++) h.fingers[i][k] = an.GetBoneTransform(chains[i][k]); }
                h.Rest(an);
                return h;
            }

            // The avatar's stored rest pose (the T-pose CharacterBuilder made): straight fingers to pose from, and for
            // rigs without fingers, which way the hand's knuckles and palm point in its own space (palms down in a T-pose).
            void Rest(Animator an)
            {
                restLocal = new Quaternion[fingers.Length][];
                var sk = an.avatar ? an.avatar.humanDescription.skeleton : null;
                var map = new Dictionary<string, SkeletonBone>();
                if (sk != null) foreach (var s in sk) if (!map.ContainsKey(s.name)) map[s.name] = s;
                for (int i = 0; i < fingers.Length; i++)
                {
                    restLocal[i] = new Quaternion[3];
                    for (int k = 0; k < 3; k++) { var b = fingers[i][k]; restLocal[i][k] = b && map.TryGetValue(b.name, out var s) ? s.rotation : b ? b.localRotation : Quaternion.identity; }
                }
                bool W(Transform t, out Vector3 p, out Quaternion q)
                {
                    p = Vector3.zero; q = Quaternion.identity; var chain = new List<Transform>();
                    for (var x = t; x && x != an.transform; x = x.parent) chain.Add(x);
                    for (int i = chain.Count - 1; i >= 0; i--) { if (!map.TryGetValue(chain[i].name, out var s)) return false; p += q * s.position; q *= s.rotation; }
                    return true;
                }
                if (W(hand, out var hp, out var hq) && W(lower, out var lp, out _) && (hp - lp).sqrMagnitude > 1e-8f)
                { restFwdL = Quaternion.Inverse(hq) * (hp - lp).normalized; restPalmL = Quaternion.Inverse(hq) * Vector3.down; hasRest = true; }
                if (!middle) FromMesh(an);
            }

            // Mitten hands (no finger bones): read the hand's own shape from the skin. The vertices bound to the hand bone,
            // in its space: their centroid gives the knuckle direction and hand length, their thinnest axis the palm normal.
            internal float meshLen; internal bool fromMesh; internal string meshWhy = "";
            void FromMesh(Animator an)
            {
                var pts = new List<Vector3>();
                foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var m = smr.sharedMesh; if (!m) continue; if (!m.isReadable) { meshWhy += "unreadable "; continue; } var bones = smr.bones; int hi = System.Array.IndexOf(bones, hand); if (hi < 0) { meshWhy += "notbone "; continue; }
                    var bind = m.bindposes[hi]; var verts = m.vertices; var per = m.GetBonesPerVertex(); var bw = m.GetAllBoneWeights(); int k = 0;
                    for (int v = 0; v < verts.Length; v++) { int n = per[v]; for (int j = 0; j < n; j++) { var w = bw[k + j]; if (w.boneIndex == hi && w.weight > .2f) { pts.Add(bind.MultiplyPoint3x4(verts[v])); break; } } k += n; }
                }
                float maxW = 0; foreach (var smr2 in an.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var m2 = smr2.sharedMesh; int h2 = System.Array.IndexOf(smr2.bones, hand); if (!m2 || h2 < 0 || !m2.isReadable) continue; foreach (var w2 in m2.GetAllBoneWeights()) if (w2.boneIndex == h2) maxW = Mathf.Max(maxW, w2.weight); } meshWhy += $"pts{pts.Count} maxW{maxW:F2} "; if (pts.Count < 12) return;
                var c = Vector3.zero; foreach (var q in pts) c += q; c /= pts.Count;
                if (c.magnitude < 1e-5f) return;
                // covariance, then the axis of least spread by power iteration on (trace·I − C)
                float xx = 0, xy = 0, xz = 0, yy = 0, yz = 0, zz = 0;
                foreach (var q in pts) { var d = q - c; xx += d.x * d.x; xy += d.x * d.y; xz += d.x * d.z; yy += d.y * d.y; yz += d.y * d.z; zz += d.z * d.z; }
                float tr = xx + yy + zz; var nrm = restPalmL.sqrMagnitude > 0 ? restPalmL : Vector3.up;
                for (int it = 0; it < 40; it++)
                    nrm = new Vector3((tr - xx) * nrm.x - xy * nrm.y - xz * nrm.z, -xy * nrm.x + (tr - yy) * nrm.y - yz * nrm.z, -xz * nrm.x - yz * nrm.y + (tr - zz) * nrm.z).normalized;
                var fwdL = c.normalized; nrm = Vector3.ProjectOnPlane(nrm, fwdL).normalized;
                if (restPalmL.sqrMagnitude > 0 && Vector3.Dot(nrm, restPalmL) < 0) nrm = -nrm;
                restFwdL = fwdL; restPalmL = nrm; meshLen = c.magnitude; hasRest = fromMesh = true;
            }

            // The hand's own frame: knuckle direction and the way the palm faces. From the fingers when the rig has them,
            // otherwise from the rest pose, so mitten hands still turn their palm onto the grip.
            internal bool Measure(out Vector3 fwd, out Vector3 palm)
            {
                fwd = palm = Vector3.zero;
                if (middle && index && little)
                {
                    fwd = (middle.position - hand.position).normalized; var side = (little.position - index.position).normalized;
                    palm = Vector3.Cross(fwd, side) * (right ? -1 : 1); palm = Vector3.ProjectOnPlane(palm, fwd).normalized;
                }
                else if (hasRest) { fwd = hand.rotation * restFwdL; palm = Vector3.ProjectOnPlane(hand.rotation * restPalmL, fwd).normalized; }
                return fwd.sqrMagnitude > .5f && palm.sqrMagnitude > .5f;
            }

            // Put the hand on a weapon frame: wrist where the glove's wrist would be, palm and knuckles turned to match,
            // then each finger posed from straight to its authored angles. weight 0 leaves the animation's arm and fingers.
            internal void Grip(Frame f, Vector3 pole, HandPose pose, Vector3 offset, Vector3 euler, float weight)
            {
                posed = false; if (weight <= .001f) return;
                var q0u = upper.rotation; var q0l = lower.rotation; var q0h = hand.rotation;
                float m = f.mirror ? -1 : 1;
                var rot = f.rot * Quaternion.Euler(euler.x, euler.y * m, euler.z * m);
                var gx = rot * Vector3.right * m; var gy = rot * Vector3.up; var gz = rot * Vector3.forward;
                float rg = f.radius; var wristLocal = new Vector3((rg * .5f + .024f) * m, -.072f, -(rg * .5f + .044f));
                TwoBone(upper, lower, hand, f.pos + rot * wristLocal, pole);                                   // first pass: roughly there
                if (Measure(out var fwd, out var palm))
                {
                    wantFwd = (gz + gy * .3f).normalized; wantPalm = -gx;                                      // palm toward the grip, knuckles forward and a little up
                    hand.rotation = Quaternion.LookRotation(wantFwd, wantPalm) * Quaternion.Inverse(Quaternion.LookRotation(fwd, palm)) * hand.rotation;
                    // second pass: move the arm so the palm (not the wrist) sits on the grip, back of the hand outward.
                    // Sized from this character's own hand, so big and small hands both close on the grip.
                    var want = hand.rotation;
                    var palmAt = f.pos + gx * (rg + .014f) + rot * new Vector3(offset.x * m, offset.y, offset.z);
                    var delta = palmAt - PalmCentre(); lastWrist = hand.position + delta;
                    TwoBone(upper, lower, hand, lastWrist, pole);
                    hand.rotation = want;
                }
                else lastWrist = hand.position;
                if (weight < .999f)
                {
                    Quaternion su = upper.rotation, sl = lower.rotation, sh = hand.rotation;
                    upper.rotation = Quaternion.Slerp(q0u, su, weight); lower.rotation = Quaternion.Slerp(q0l, sl, weight); hand.rotation = Quaternion.Slerp(q0h, sh, weight);
                }
                PoseFingers(pose, weight);
                posed = true;
            }

            // Fingers: from the rest pose (straight), spread, then bend each joint about its own hinge (perpendicular to
            // that joint's bone and the palm normal), so every finger closes toward the palm whatever the rig's bone axes.
            internal void PoseFingers(HandPose pose, float weight)
            {
                if (!Measure(out var fwd, out var palm) || FingerCount == 0) return;
                var anim = new Quaternion[fingers.Length, 3];
                for (int i = 0; i < fingers.Length; i++) for (int k = 0; k < 3; k++) if (fingers[i][k]) anim[i, k] = fingers[i][k].localRotation;
                var spreadRef = index && little ? (little.position - index.position).normalized : Vector3.Cross(palm, fwd);
                for (int i = 0; i < fingers.Length; i++)
                {
                    var ch = fingers[i]; if (!ch[0]) continue; var fp = pose[i]; bool thumb = i == 4;
                    for (int k = 0; k < 3; k++) if (ch[k]) ch[k].localRotation = restLocal[i][k];
                    if (thumb && Mathf.Abs(pose.thumbOppose) > .01f && ch[1])
                    {   // swing the thumb about the knuckle line, in whichever sense brings its tip toward the palm
                        var d = ch[1].position - ch[0].position; float s = Vector3.Dot(Quaternion.AngleAxis(10, fwd) * d, palm) > Vector3.Dot(d, palm) ? 1 : -1;
                        ch[0].rotation = Quaternion.AngleAxis(pose.thumbOppose * s, fwd) * ch[0].rotation;
                    }
                    if (!thumb && Mathf.Abs(fp.spread) > .01f && ch[1])
                    {   // positive spread: away from the middle finger, toward the little-finger side for ring/little
                        var d = ch[1].position - ch[0].position; float s = Vector3.Dot(Quaternion.AngleAxis(5, palm) * d, spreadRef) > Vector3.Dot(d, spreadRef) ? 1 : -1;
                        ch[0].rotation = Quaternion.AngleAxis(fp.spread * s, palm) * ch[0].rotation;
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        var b = ch[k]; if (!b) break;
                        var child = k < 2 ? ch[k + 1] : b.childCount > 0 ? b.GetChild(0) : null;
                        var dir = child ? child.position - b.position : k > 0 && ch[k - 1] ? b.position - ch[k - 1].position : fwd;
                        var ax = Vector3.Cross(dir.normalized, palm); if (ax.sqrMagnitude < 1e-4f) ax = Vector3.Cross(fwd, palm);
                        float a = k == 0 ? fp.a1 : k == 1 ? fp.a2 : fp.a3;
                        b.rotation = Quaternion.AngleAxis(a, ax.normalized) * b.rotation;
                    }
                }
                if (weight < .999f)
                    for (int i = 0; i < fingers.Length; i++) for (int k = 0; k < 3; k++) if (fingers[i][k]) fingers[i][k].localRotation = Quaternion.Slerp(anim[i, k], fingers[i][k].localRotation, weight);
            }

            // Middle of the palm on the bone line: between the wrist and the middle knuckle (or from the rest pose for mitten hands).
            internal Vector3 PalmCentre()
            {
                if (middle) return Vector3.Lerp(hand.position, middle.position, .55f);
                float len = fromMesh ? meshLen * hand.lossyScale.x : (hand.position - lower.position).magnitude * .22f;
                return hand.position + (hasRest ? hand.rotation * restFwdL : (hand.position - lower.position).normalized) * len;
            }
            internal string Diag()
            {
                if (!Measure(out var f, out var p)) return $"no measure (rest {hasRest})";
                if (!middle) return $"mesh {fromMesh} [{meshWhy}] len {meshLen:F3} rest {hasRest} restFwd·forearm {Vector3.Dot(hand.rotation * restFwdL, (hand.position - lower.position).normalized):F2} childDir·fwd {(hand.childCount > 0 ? Vector3.Dot((hand.GetChild(0).position - hand.position).normalized, f) : 9):F2} kids {hand.childCount} fwdErr {Vector3.Angle(f, wantFwd):F0}";
                var sb = new System.Text.StringBuilder($"fwdErr {Vector3.Angle(f, wantFwd):F0} palmErr {Vector3.Angle(p, wantPalm):F0} curl:");
                foreach (var ch in fingers) { if (!ch[0] || !ch[2]) continue; var tip = ch[2].position - ch[0].position; sb.Append($" {Vector3.Dot(tip.normalized, p):F2}"); }
                return sb.ToString();
            }
            // Fingertips (end of each distal bone), for the clipping / floating checks.
            internal IEnumerable<Vector3> Tips()
            {
                foreach (var ch in fingers)
                {
                    var d = ch[2]; if (!d) continue;
                    if (d.childCount > 0) yield return d.GetChild(0).position;
                    else if (ch[1]) yield return d.position + (d.position - ch[1].position) * .8f;
                }
            }
        }

        // ---------- third person: the weapon in the character's hands ----------
        internal sealed class Holder
        {
            GameObject root; Transform model; string art; int slot = -1; Hand rh, lh; Animator anim; bool built;
            static GameObject kit; static bool noKit;
            float equipStart = -99, trig;
            internal float reload;            // 0…1 through a reload, 0 when not reloading (set by the owner before Hold)
            internal float trigger;           // 1 while shooting: the index finger goes onto the trigger
            internal bool preview;            // editor preview: no equip delay, no time-based smoothing
            internal bool Active => root && root.activeSelf;
            internal string Art => art;
            internal Transform Model => model;
            internal Hand Right => rh; internal Hand Left => lh;
            internal Frame LastRight, LastLeft;
            internal string Debug => $"model {(model ? model.name : "none")} art {art} rh {(rh != null)} lh {(lh != null)} fingers {(rh != null ? rh.FingerCount : 0)}/{(lh != null ? lh.FingerCount : 0)} anim {(anim ? anim.isHuman.ToString() : "none")}" + (rh != null && model ? $" rWrist err {Vector3.Distance(rh.hand.position, rh.lastWrist):F3}" : "");

            static void Kill(Object o) { if (!o) return; if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }

            bool Build(int s)
            {
                if (noKit) return false;
                if (!kit) { kit = Resources.Load<GameObject>("FirstPersonWeaponKit"); if (!kit) { noKit = true; return false; } }
                var name = FirstPersonWeapon.ArtFor(s); if (string.IsNullOrEmpty(name) || !TryGet(name, out _)) return false;
                return BuildArt(name, FirstPersonWeapon.LengthFor(s), s);
            }
            internal bool BuildArt(string name, float length, int s = -2)
            {
                if (!kit) { kit = Resources.Load<GameObject>("FirstPersonWeaponKit"); if (!kit) return false; }
                var src = kit.transform.Find(name); if (!src) src = ProceduralWeapons.Template(name); if (!src) return false;
                if (!root) { root = new GameObject("Held weapon"); if (preview) root.hideFlags = HideFlags.HideAndDontSave; }
                if (model) Kill(model.gameObject);
                model = Object.Instantiate(src, root.transform, false); art = name; slot = s; fpShadow = false; equipStart = Time.time;
                if (preview) foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
                foreach (var c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
                // the kit is modelled at its own scale: size it to the weapon's real length
                var b = new Bounds(); bool first = true;
                foreach (var r in model.GetComponentsInChildren<Renderer>()) { var m = model.worldToLocalMatrix * r.localToWorldMatrix; var lb = r.localBounds; for (int k = 0; k < 8; k++) { var p = m.MultiplyPoint3x4(lb.center + Vector3.Scale(lb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1))); if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p); } }
                model.localScale = Vector3.one * (length / Mathf.Max(.01f, b.size.x));
                model.localRotation = Quaternion.identity; model.localPosition = Vector3.zero;
                centre = b.center; return true;
            }
            Vector3 centre; bool fpShadow;

            // Hold slot `s`: aim along `aim` when raised (raise = 1) and at a low ready otherwise. Returns false if this
            // character or weapon can't be held this way (the caller then keeps its old arm pose).
            internal bool Hold(Animator an, Transform body, Vector3 aim, int s, float raise, Transform gunProxy, bool firstPerson)
            {
                if (!an || !an.isHuman) { Hide(); return false; }
                if (an != anim) { anim = an; rh = Hand.Of(an, true); lh = Hand.Of(an, false); }
                if (rh == null || lh == null) { Hide(); return false; }
                if (s >= -1 && (s != slot || !model) && !Build(s)) { Hide(); return false; }
                if (!model || !TryGet(art, out var spec)) { Hide(); return false; }
                var preset = WeaponHandPresets.Instance.Get(art); var lib = WeaponHandPresets.Instance;
                root.SetActive(true);
                if (fpShadow != firstPerson) { fpShadow = firstPerson; foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = firstPerson ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On; }
                var up = Vector3.up; var flat = Vector3.ProjectOnPlane(body.forward, up).normalized; var rightV = Vector3.Cross(up, flat);
                var low = Quaternion.AngleAxis(spec.pistol ? 40 : 32, rightV) * Quaternion.AngleAxis(spec.pistol ? 0 : -12, up) * flat;
                var dir = Vector3.Slerp(low, aim.normalized, Mathf.Clamp01(raise)).normalized;
                var rs = rh.upper.position; var ls = lh.upper.position; var mid = (rs + ls) * .5f;
                // where the firing hand's grip sits: shouldered for long guns, arms out for pistols
                Vector3 grip = spec.pistol
                    ? Vector3.Lerp(rs + flat * .26f - up * .3f - rightV * .03f, mid + dir * .44f - up * .05f, raise)
                    : Vector3.Lerp(rs + flat * .26f - up * .2f - rightV * .02f, rs + dir * .2f - up * .09f - rightV * .03f, raise);
                var rot = Quaternion.LookRotation(dir, Vector3.ProjectOnPlane(up, dir));
                root.transform.rotation = rot * Quaternion.Euler(0, -90, 0);                  // the kit's barrel runs along +X
                root.transform.position = grip - root.transform.TransformVector(Vector3.Scale(new Vector3(-spec.grip.x, spec.grip.y, 0), model.localScale));
                Frames(model, spec, out var fr, out var fl);
                // short arms (or a long handguard): if the support palm can't reach, bring the whole gun back toward the body
                if (!spec.pistol)
                {
                    float arm = Vector3.Distance(lh.upper.position, lh.lower.position) + Vector3.Distance(lh.lower.position, lh.hand.position) + Vector3.Distance(lh.hand.position, lh.PalmCentre()) * .8f;
                    float need = Vector3.Distance(ls, fl.pos + (fl.rot * Vector3.left) * (fl.radius + .014f));
                    float shift = Mathf.Clamp(need - arm * .95f, 0, .24f);
                    if (shift > 0) { root.transform.position -= dir * shift; Frames(model, spec, out fr, out fl); }
                }

                // hand states: settling in after a draw, the trigger finger, the support hand during a reload
                float equip = preview || preset == null ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.time - equipStart) / Mathf.Max(.05f, preset.equipTime)));
                trig = preview ? trigger : Mathf.MoveTowards(trig, trigger, Time.deltaTime * (trigger > trig ? 14f : 5f));
                var firing = preset != null ? preset.firing : lib.relaxed;
                if (preset != null) firing.index = FingerPose.Lerp(firing.index, preset.trigger, trig);
                var support = preset != null ? preset.supportHand : lib.relaxed;
                float supportW = spec.pistol ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.4f, .7f, raise)) : 1;   // handguns: one hand at the low ready, both once raised
                var lFrame = fl;
                if (reload > 0 && reload < 1 && preset != null)
                {   // support hand: off the gun to the magazine well, down to fetch a magazine, back up, back to its grip
                    var mag = new Frame { pos = model.TransformPoint(Local(preset.magwell)), rot = fl.rot, radius = fl.radius, mirror = true, support = true };
                    var away = mag; away.pos += -up * .2f - rightV * .06f;
                    float r = reload;
                    if (r < .2f) lFrame = Lerp(fl, mag, r / .2f);
                    else if (r < .5f) lFrame = Lerp(mag, away, Mathf.SmoothStep(0, 1, (r - .2f) / .3f));
                    else if (r < .75f) lFrame = Lerp(away, mag, Mathf.SmoothStep(0, 1, (r - .5f) / .25f));
                    else lFrame = Lerp(mag, fl, (r - .75f) / .25f);
                    float g = Mathf.Clamp01(Mathf.Min(r, 1 - r) * 6);
                    support = HandPose.Lerp(support, lib.reloadGrab, g);
                    supportW = 1;
                }
                // ease in from relaxed while settling, so the fingers close as the gun comes into the hand
                firing = HandPose.Lerp(lib.relaxed, firing, equip); support = HandPose.Lerp(lib.relaxed, support, equip);
                rh.Grip(fr, rs + rightV * .35f - up * .45f, firing, preset != null ? preset.rightOffset : Vector3.zero, preset != null ? preset.rightRotation : Vector3.zero, equip);
                if (supportW > .001f) lh.Grip(lFrame, ls - rightV * .35f - up * .45f, support, preset != null ? preset.leftOffset : Vector3.zero, preset != null ? preset.leftRotation : Vector3.zero, equip * supportW);
                if (supportW < .999f) lh.PoseFingers(lib.relaxed, 1 - supportW);
                LastRight = fr; LastLeft = lFrame;
                if (gunProxy)                                                                   // the shot still leaves from the proxy's muzzle: keep it on this barrel
                {
                    gunProxy.position = model.TransformPoint(centre); gunProxy.rotation = rot;
                    var r = gunProxy.GetComponent<Renderer>(); if (r) r.enabled = false;
                }
                return true;
            }
            static Frame Lerp(Frame a, Frame b, float t) { t = Mathf.Clamp01(t); return new Frame { pos = Vector3.Lerp(a.pos, b.pos, t), rot = Quaternion.Slerp(a.rot, b.rot, t), radius = Mathf.Lerp(a.radius, b.radius, t), mirror = a.mirror, support = a.support }; }

            // How well the hands sit: wrist error (IK couldn't reach), and fingertips inside the grip (clipping) or far off it (floating).
            internal string Metrics(out bool problem)
            {
                problem = false; if (!Active || rh == null) return "not holding"; bool any = false;
                var sb = new System.Text.StringBuilder();
                void One(string nm, Hand h, Frame f)
                {
                    if (h == null || !h.posed) { sb.Append($"{nm}: off "); return; }
                    float we = Vector3.Distance(h.hand.position, h.lastWrist);
                    int clip = 0, flo = 0, n = 0; var axis = f.rot * Vector3.up;
                    foreach (var t in h.Tips()) { n++; var v = t - f.pos; float rad = Vector3.ProjectOnPlane(v, axis).magnitude; if (rad < f.radius * .55f) clip++; else if (rad > f.radius + .045f) flo++; }
                    bool bad = we > .03f || clip > 1 || flo > 2; any |= bad;
                    sb.Append($"{nm}: wrist err {we * 100:F1}cm tips {n} clip {clip} float {flo}{(bad ? " !" : "")}  ");
                }
                One("R", rh, LastRight); One("L", lh, LastLeft); sb.Append(" | R " + rh.Diag() + " | L " + lh.Diag());
                { var bb = new Bounds(); bool f1 = true; foreach (var r in model.GetComponentsInChildren<Renderer>()) { if (f1) { bb = r.bounds; f1 = false; } else bb.Encapsulate(r.bounds); }
                  sb.Append($" | gripY {LastRight.pos.y:F3} palmR {rh.PalmCentre().y:F3} palmL {lh.PalmCentre().y:F3} handR {rh.hand.position.y:F3} gun {bb.min.y:F3}..{bb.max.y:F3} scale {model.localScale.x:F2}"); }
                problem = any; return sb.ToString();
            }
            internal bool MuzzlePoints(out Vector3 muzzle, out Vector3 breech)
            {
                muzzle = breech = default; if (!Active || !model || !TryGet(art, out var s)) return false;
                muzzle = model.TransformPoint(Local(s.muzzle)); breech = model.TransformPoint(Local(new Vector2(s.grip.x, s.muzzle.y))); return true;
            }
            internal void Hide() { if (root && root.activeSelf) root.SetActive(false); }
            internal void Dispose() { if (root) Kill(root); }
        }
    }
}
