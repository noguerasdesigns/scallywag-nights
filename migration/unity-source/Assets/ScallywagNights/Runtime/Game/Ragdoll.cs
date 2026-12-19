// Physical deaths. When a humanoid dies its animator lets go and the body becomes a ragdoll built on the fly from the
// Humanoid rig: eleven rigid parts (pelvis, torso, head, upper and lower arms and legs) on character joints with
// human limits, so a shot person folds at the knees and hips and falls the way the hit pushed them, instead of
// tipping over stiff. Bullets add a small push where they landed (people crumple, they are not thrown); blasts throw.
// Bodies settle, then freeze to save physics; Actor.Setup on a pooled body undoes it all.
using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.Game
{
    public class Ragdoll : MonoBehaviour
    {
        const int MaxLive = 18;                       // simulated at once; older bodies are frozen where they lie
        static readonly LinkedList<Ragdoll> live = new LinkedList<Ragdoll>();
        public static int Live => live.Count;

        readonly List<Component> added = new List<Component>();
        readonly List<Rigidbody> bodies = new List<Rigidbody>();
        Animator anim; float bornAt; bool frozen; LinkedListNode<Ragdoll> node;
        public Rigidbody Pelvis { get; private set; }
        public Rigidbody Torso { get; private set; }

        struct Part { public HumanBodyBones bone, parent, tip; public float mass, radius; public int kind; }   // kind 0 capsule, 1 box, 2 sphere
        static readonly Part[] Parts =
        {
            new Part { bone = HumanBodyBones.Hips, parent = HumanBodyBones.LastBone, tip = HumanBodyBones.Spine, mass = 12, radius = 0.16f, kind = 1 },
            new Part { bone = HumanBodyBones.Spine, parent = HumanBodyBones.Hips, tip = HumanBodyBones.Neck, mass = 15, radius = 0.17f, kind = 1 },
            new Part { bone = HumanBodyBones.Head, parent = HumanBodyBones.Spine, tip = HumanBodyBones.LastBone, mass = 5, radius = 0.11f, kind = 2 },
            new Part { bone = HumanBodyBones.LeftUpperLeg, parent = HumanBodyBones.Hips, tip = HumanBodyBones.LeftLowerLeg, mass = 7, radius = 0.075f },
            new Part { bone = HumanBodyBones.LeftLowerLeg, parent = HumanBodyBones.LeftUpperLeg, tip = HumanBodyBones.LeftFoot, mass = 5, radius = 0.06f },
            new Part { bone = HumanBodyBones.RightUpperLeg, parent = HumanBodyBones.Hips, tip = HumanBodyBones.RightLowerLeg, mass = 7, radius = 0.075f },
            new Part { bone = HumanBodyBones.RightLowerLeg, parent = HumanBodyBones.RightUpperLeg, tip = HumanBodyBones.RightFoot, mass = 5, radius = 0.06f },
            new Part { bone = HumanBodyBones.LeftUpperArm, parent = HumanBodyBones.Spine, tip = HumanBodyBones.LeftLowerArm, mass = 2.5f, radius = 0.05f },
            new Part { bone = HumanBodyBones.LeftLowerArm, parent = HumanBodyBones.LeftUpperArm, tip = HumanBodyBones.LeftHand, mass = 2, radius = 0.045f },
            new Part { bone = HumanBodyBones.RightUpperArm, parent = HumanBodyBones.Spine, tip = HumanBodyBones.RightLowerArm, mass = 2.5f, radius = 0.05f },
            new Part { bone = HumanBodyBones.RightLowerArm, parent = HumanBodyBones.RightUpperArm, tip = HumanBodyBones.RightHand, mass = 2, radius = 0.045f },
        };

        // Turn the actor's body into a ragdoll. `dir` is the push (world, metres per second at the hit part),
        // `blast` > 0 throws every part away from `point` like an explosion. Returns false for non-humanoids.
        public static bool Kill(Actor actor, Vector3 point, Vector3 dir, float blast)
        {
            if (actor == null || actor.isPlayer) return false;
            var existing = actor.GetComponent<Ragdoll>(); if (existing) { existing.Push(point, dir, blast); return true; }
            var an = actor.GetComponentInChildren<Animator>(true);
            if (an == null || !an.isHuman || an.avatar == null) return false;
            var hips = an.GetBoneTransform(HumanBodyBones.Hips); if (hips == null) return false;
            var r = actor.gameObject.AddComponent<Ragdoll>(); r.anim = an;
            if (!r.Build()) { r.Undo(); Destroy(r); return false; }
            an.enabled = false;
            foreach (var c in actor.GetComponents<Collider>()) if (c.enabled && !(c is CharacterController)) { c.enabled = false; }
            var cc = actor.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
            r.bornAt = Time.time; r.node = live.AddLast(r);
            while (live.Count > MaxLive) { var old = live.First.Value; live.RemoveFirst(); old.node = null; old.Freeze(); }
            r.Push(point, dir, blast);
            return true;
        }

        public static void Restore(GameObject go) { var r = go ? go.GetComponent<Ragdoll>() : null; if (r) { r.Undo(); DestroyImmediate(r); } }

        bool Build()
        {
            var rbOf = new Dictionary<HumanBodyBones, Rigidbody>();
            foreach (var p in Parts)
            {
                var t = anim.GetBoneTransform(p.bone); if (t == null) { if (p.bone == HumanBodyBones.Head || p.bone == HumanBodyBones.Hips || p.bone == HumanBodyBones.Spine) return false; continue; }
                var tip = p.tip != HumanBodyBones.LastBone ? anim.GetBoneTransform(p.tip) : null;
                if (p.tip == HumanBodyBones.Neck && tip == null) tip = anim.GetBoneTransform(HumanBodyBones.Head);
                float scale = Mathf.Max(0.0001f, t.lossyScale.x);
                Collider col;
                if (p.kind == 2)
                {
                    var s = t.gameObject.AddComponent<SphereCollider>(); s.radius = p.radius / scale; s.center = t.InverseTransformDirection(Vector3.up) * (0.06f / scale); col = s;
                }
                else
                {
                    var local = tip ? t.InverseTransformPoint(tip.position) : Vector3.up * (0.3f / scale);
                    int axis = Mathf.Abs(local.x) > Mathf.Abs(local.y) ? (Mathf.Abs(local.x) > Mathf.Abs(local.z) ? 0 : 2) : (Mathf.Abs(local.y) > Mathf.Abs(local.z) ? 1 : 2);
                    float len = local.magnitude;
                    if (p.kind == 1)
                    {
                        var b = t.gameObject.AddComponent<BoxCollider>(); b.center = local * 0.5f;
                        var size = Vector3.one * (p.radius * 2 / scale); size[axis] = Mathf.Max(len, p.radius / scale); size[(axis + 2) % 3] *= 0.65f; b.size = size; col = b;
                    }
                    else
                    {
                        var c = t.gameObject.AddComponent<CapsuleCollider>(); c.direction = axis; c.center = local * 0.5f; c.radius = p.radius / scale; c.height = len + c.radius; col = c;
                    }
                }
                col.gameObject.layer = 2;   // Ignore Raycast: bodies never block bullets, the camera or the player's aim
                added.Add(col);
                var rb = t.gameObject.AddComponent<Rigidbody>(); rb.mass = p.mass; rb.linearDamping = 0.05f; rb.angularDamping = 0.6f;
                rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                rb.solverIterations = 12; rb.solverVelocityIterations = 4; rb.maxDepenetrationVelocity = 1.5f;
                added.Add(rb); bodies.Add(rb); rbOf[p.bone] = rb;
                if (p.bone == HumanBodyBones.Hips) Pelvis = rb; if (p.bone == HumanBodyBones.Spine) Torso = rb;
                if (p.parent != HumanBodyBones.LastBone && rbOf.TryGetValue(p.parent, out var parentRb))
                {
                    var j = t.gameObject.AddComponent<CharacterJoint>(); j.connectedBody = parentRb; j.enableProjection = true; j.enablePreprocessing = false;
                    var tipDir = tip ? (tip.position - t.position).normalized : t.up;
                    bool knee = p.bone == HumanBodyBones.LeftLowerLeg || p.bone == HumanBodyBones.RightLowerLeg;
                    bool elbow = p.bone == HumanBodyBones.LeftLowerArm || p.bone == HumanBodyBones.RightLowerArm;
                    var fwd = anim.transform.forward;
                    if (knee || elbow)
                    {   // hinge: bend about the body's left-right axis, one way only
                        var hingeAxis = Vector3.Cross(tipDir, fwd).normalized; if (hingeAxis.sqrMagnitude < 0.01f) hingeAxis = anim.transform.right;
                        j.axis = t.InverseTransformDirection(knee ? -hingeAxis : hingeAxis); j.swingAxis = t.InverseTransformDirection(tipDir);
                        j.lowTwistLimit = new SoftJointLimit { limit = knee ? -125 : -135 }; j.highTwistLimit = new SoftJointLimit { limit = 2 };
                        j.swing1Limit = new SoftJointLimit { limit = 6 }; j.swing2Limit = new SoftJointLimit { limit = 6 };
                    }
                    else
                    {
                        j.axis = t.InverseTransformDirection(tipDir); j.swingAxis = t.InverseTransformDirection(anim.transform.right);
                        bool shoulder = p.bone == HumanBodyBones.LeftUpperArm || p.bone == HumanBodyBones.RightUpperArm;
                        bool hip = p.bone == HumanBodyBones.LeftUpperLeg || p.bone == HumanBodyBones.RightUpperLeg;
                        bool head = p.bone == HumanBodyBones.Head;
                        j.lowTwistLimit = new SoftJointLimit { limit = shoulder ? -60 : hip ? -25 : head ? -35 : -15 };
                        j.highTwistLimit = new SoftJointLimit { limit = shoulder ? 60 : hip ? 25 : head ? 35 : 15 };
                        j.swing1Limit = new SoftJointLimit { limit = shoulder ? 95 : hip ? 80 : head ? 40 : 25 };
                        j.swing2Limit = new SoftJointLimit { limit = shoulder ? 70 : hip ? 30 : head ? 35 : 20 };
                    }
                    j.twistLimitSpring = new SoftJointLimitSpring { spring = 0, damper = 0 }; j.swingLimitSpring = new SoftJointLimitSpring { spring = 0, damper = 0 };
                    added.Add(j);
                }
            }
            // parts of one body never collide with each other
            var cols = new List<Collider>(); foreach (var c in added) if (c is Collider cc2) cols.Add(cc2);
            for (int a = 0; a < cols.Count; a++) for (int b = a + 1; b < cols.Count; b++) Physics.IgnoreCollision(cols[a], cols[b]);
            return Pelvis != null && Torso != null;
        }

        void Push(Vector3 point, Vector3 dir, float blast)
        {
            if (frozen) Unfreeze();
            if (blast > 0)
            {
                foreach (var rb in bodies) { rb.AddExplosionForce(blast * rb.mass, point, 9f, 1.2f, ForceMode.Impulse); rb.AddTorque(Random.insideUnitSphere * blast * 0.6f * rb.mass, ForceMode.Impulse); }
                return;
            }
            // A bullet: a little momentum where it landed, the knees give way, the upper body follows the hit.
            Rigidbody near = Torso; float nd = 1e9f; foreach (var rb in bodies) { float d = (rb.worldCenterOfMass - point).sqrMagnitude; if (d < nd) { nd = d; near = rb; } }
            near.AddForceAtPosition(dir * near.mass * 1.2f, point, ForceMode.Impulse);
            Torso.AddForce(dir * Torso.mass * 0.55f + Vector3.down * Torso.mass * 0.6f, ForceMode.Impulse);
            Pelvis.AddForce(Vector3.down * Pelvis.mass * 1.1f - dir * Pelvis.mass * 0.15f, ForceMode.Impulse);
            foreach (var rb in bodies) if (rb != Torso && rb != Pelvis && rb.mass >= 5) rb.AddForce(-dir * rb.mass * 0.35f + anim.transform.forward * rb.mass * 0.25f, ForceMode.Impulse);   // knees buckle forward
            Torso.AddTorque(Random.insideUnitSphere * Torso.mass * 0.8f, ForceMode.Impulse);
        }

        void FixedUpdate()
        {
            if (frozen) return;
            float age = Time.time - bornAt;
            bool still = age > 2.5f; foreach (var rb in bodies) if (rb.linearVelocity.sqrMagnitude > 0.04f) { still = false; break; }
            if (still || age > 12f) { if (node != null) { live.Remove(node); node = null; } Freeze(); }
        }

        void Freeze() { if (frozen) return; frozen = true; foreach (var rb in bodies) if (rb) { rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None; } }
        void Unfreeze() { frozen = false; bornAt = Time.time; foreach (var rb in bodies) if (rb) { rb.isKinematic = false; rb.interpolation = RigidbodyInterpolation.Interpolate; } if (node == null) node = live.AddLast(this); }

        void Undo()
        {
            if (node != null) { live.Remove(node); node = null; }
            for (int i = added.Count - 1; i >= 0; i--) if (added[i]) { if (added[i] is Joint) DestroyImmediate(added[i]); }
            for (int i = added.Count - 1; i >= 0; i--) if (added[i]) { if (added[i] is Rigidbody) DestroyImmediate(added[i]); }
            for (int i = added.Count - 1; i >= 0; i--) if (added[i]) DestroyImmediate(added[i]);
            added.Clear(); bodies.Clear();
            if (anim) anim.enabled = true;
        }

        void OnDestroy() { if (node != null) { live.Remove(node); node = null; } }
    }
}
