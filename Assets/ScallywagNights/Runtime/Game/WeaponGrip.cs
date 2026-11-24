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
                return h;
            }
            // The hand's own frame as the skeleton has it: knuckle direction and the way the palm faces.
            bool Measure(out Vector3 fwd, out Vector3 palm)
            {
                fwd = palm = Vector3.zero; if (!middle || !index || !little) return false;
                fwd = (middle.position - hand.position).normalized; var side = (little.position - index.position).normalized;
                palm = Vector3.Cross(fwd, side) * (right ? -1 : 1); palm = Vector3.ProjectOnPlane(palm, fwd).normalized;
                return fwd.sqrMagnitude > .5f && palm.sqrMagnitude > .5f;
            }
            // Put the hand on a weapon frame: wrist where the glove's wrist would be, palm and knuckles turned to match, fingers closed.
            internal void Grip(Frame f, Vector3 pole, float curl)
            {
                var gx = f.rot * Vector3.right * (f.mirror ? -1 : 1); var gy = f.rot * Vector3.up; var gz = f.rot * Vector3.forward;
                float rg = f.radius; var wristLocal = new Vector3((rg * .5f + .024f) * (f.mirror ? -1 : 1), -.072f, -(rg * .5f + .044f));
                var wrist = f.pos + f.rot * wristLocal;
                TwoBone(upper, lower, hand, wrist, pole);
                if (!Measure(out var fwd, out var palm)) return;
                var wantFwd = (gz + gy * .3f).normalized; var wantPalm = -gx;                               // palm toward the grip, knuckles forward and a little up
                hand.rotation = Quaternion.LookRotation(wantFwd, wantPalm) * Quaternion.Inverse(Quaternion.LookRotation(fwd, palm)) * hand.rotation;
                if (!Measure(out fwd, out palm)) return;
                var axis = Vector3.Cross(fwd, palm).normalized;                                             // turning about this brings a finger toward the palm
                for (int i = 0; i < fingers.Length; i++)
                {
                    bool thumb = i == fingers.Length - 1; float a = curl * (thumb ? (f.support ? 8f : 22f) : (f.support ? 52f : 78f));
                    foreach (var b in fingers[i]) if (b) b.rotation = Quaternion.AngleAxis(a, axis) * b.rotation;
                }
            }
        }

        // ---------- third person: the weapon in the character's hands ----------
        internal sealed class Holder
        {
            GameObject root; Transform model; string art; int slot = -1; Hand rh, lh; Animator anim; bool built;
            static GameObject kit; static bool noKit;
            internal bool Active => root && root.activeSelf;
            internal string Debug => $"model {(model ? model.name : "none")} art {art} rh {(rh != null)} lh {(lh != null)} anim {(anim ? anim.isHuman.ToString() : "none")}" + (rh != null && model ? $" rWrist->grip {Vector3.Distance(rh.hand.position, root.transform.position):F2}" : "");

            bool Build(int s)
            {
                if (noKit) return false;
                if (!kit) { kit = Resources.Load<GameObject>("FirstPersonWeaponKit"); if (!kit) { noKit = true; return false; } }
                var name = FirstPersonWeapon.ArtFor(s); if (string.IsNullOrEmpty(name) || !TryGet(name, out _)) return false;
                var src = kit.transform.Find(name); if (!src) return false;
                if (!root) root = new GameObject("Held weapon");
                if (model) Object.Destroy(model.gameObject);
                model = Object.Instantiate(src, root.transform, false); art = name; slot = s; fpShadow = false;
                foreach (var c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
                // the kit is modelled at its own scale: size it to the weapon's real length
                var b = new Bounds(); bool first = true;
                foreach (var r in model.GetComponentsInChildren<Renderer>()) { var m = model.worldToLocalMatrix * r.localToWorldMatrix; var lb = r.localBounds; for (int k = 0; k < 8; k++) { var p = m.MultiplyPoint3x4(lb.center + Vector3.Scale(lb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1))); if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p); } }
                model.localScale = Vector3.one * (FirstPersonWeapon.LengthFor(s) / Mathf.Max(.01f, b.size.x));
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
                if ((s != slot || !model) && !Build(s)) { Hide(); return false; }
                if (!TryGet(art, out var spec)) { Hide(); return false; }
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
                rh.Grip(fr, rs + rightV * .35f - up * .45f, 1f);
                if (!spec.pistol) lh.Grip(fl, ls - rightV * .35f - up * .45f, 1f);   // handguns are held one-handed: the left arm keeps its own pose
                if (gunProxy)                                                                   // the shot still leaves from the proxy's muzzle: keep it on this barrel
                {
                    gunProxy.position = model.TransformPoint(centre); gunProxy.rotation = rot;
                    var r = gunProxy.GetComponent<Renderer>(); if (r) r.enabled = false;
                }
                return true;
            }
            // The bore of the weapon in the hands: its tip, and a point on the bore line above the grip.
            internal bool MuzzlePoints(out Vector3 muzzle, out Vector3 breech)
            {
                muzzle = breech = default; if (!Active || !model || !TryGet(art, out var s)) return false;
                muzzle = model.TransformPoint(Local(s.muzzle)); breech = model.TransformPoint(Local(new Vector2(s.grip.x, s.muzzle.y))); return true;
            }
            internal void Hide() { if (root && root.activeSelf) root.SetActive(false); }
            internal void Dispose() { if (root) Object.Destroy(root); }
        }
    }
}
