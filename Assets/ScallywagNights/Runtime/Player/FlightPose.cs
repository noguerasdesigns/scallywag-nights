// The superhero flight posture, laid over whatever the animator plays while flying, through the humanoid muscle
// system (so the avatar's own joint limits and twist distribution shape it, and the skin deforms as it does in the
// animations).
//   body   – pitched from upright by a set angle: nearly upright hovering, leaning into the flight at cruise, almost
//            level at boost (climbing lifts it, diving tips it). Measured from the clip's own body each frame, so it
//            is right whether the fly clip stands the body up or lays it flat.
//   arms   – both raised straight out ahead past the head at shoulder width, shoulders lifted, hands closed to fists.
//   legs   – straight and together behind, the right knee a little bent.
//   head   – lifted to look where the flight is going, not at the ground.
// Arms and legs blend in with forward speed; hovering keeps the clip's own limbs.
using UnityEngine;

namespace ScallywagNights.Player
{
    [DefaultExecutionOrder(50)]   // after the animator, before PlayerWeapons (100) places the weapon in the hand
    public class FlightPose : MonoBehaviour
    {
        PlayerController pc; Animator rig; HumanPoseHandler handler; HumanPose pose;
        float weight, pitch, active; Vector3 lastPos; bool havePos;
        // muscle targets: index, value
        (int i, float v, bool fb)[] reach, legsOut; int headNod, neckNod;

        /// <summary>How much of the reach pose is showing (0 hovering, 1 at cruise): for tests.</summary>
        public float Weight => weight;
        /// <summary>The body's angle from upright, degrees: for tests.</summary>
        public float Pitch => pitch;
        /// <summary>True while the player's arms are out ahead in flight: the weapon is stowed (PlayerWeapons).</summary>
        public static bool Reaching { get; private set; }
        /// <summary>Test hooks: hold the cruise posture while hovering still (close-ups); switch the posture off.</summary>
        public static bool TestHold, TestOff;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetTestHooks() { TestHold = false; TestOff = false; Reaching = false; }

        void Awake() { pc = GetComponent<PlayerController>(); }
        void OnDestroy() { Reaching = false; handler?.Dispose(); }

        static int M(string name) => System.Array.IndexOf(HumanTrait.MuscleName, name);

        void Cache(Animator a)
        {
            rig = a; handler?.Dispose(); handler = null;
            if (!a.avatar || !a.avatar.isHuman) return;
            handler = new HumanPoseHandler(a.avatar, a.transform);
            var list = new System.Collections.Generic.List<(int, float, bool)>();
            foreach (var side in new[] { "Left", "Right" })
            {
                list.Add((M(side + " Shoulder Down-Up"), .7f, false)); list.Add((M(side + " Shoulder Front-Back"), .45f, true));
                list.Add((M(side + " Arm Down-Up"), 1f, false)); list.Add((M(side + " Arm Front-Back"), .8f, true)); list.Add((M(side + " Arm Twist In-Out"), 0f, false));
                list.Add((M(side + " Forearm Stretch"), 1f, false)); list.Add((M(side + " Forearm Twist In-Out"), 0f, false));
                list.Add((M(side + " Hand Down-Up"), 0f, false)); list.Add((M(side + " Hand In-Out"), 0f, false));
                foreach (var f in new[] { "Thumb", "Index", "Middle", "Ring", "Little" })   // fists (rigs with fingers)
                    for (int k = 1; k <= 3; k++) list.Add((M($"{side} {f} {k} Stretched"), f == "Thumb" ? -.2f : -.9f, false));
            }
            reach = list.FindAll(x => x.Item1 >= 0).ToArray();
            var legs = new System.Collections.Generic.List<(int, float, bool)>
            {
                (M("Left Upper Leg Front-Back"), -.08f, true), (M("Right Upper Leg Front-Back"), 0f, true),
                (M("Left Upper Leg In-Out"), 0f, false), (M("Right Upper Leg In-Out"), 0f, false),
                (M("Left Lower Leg Stretch"), 1f, false), (M("Right Lower Leg Stretch"), .45f, false),
            };
            legsOut = legs.FindAll(x => x.Item1 >= 0).ToArray();
            headNod = M("Head Nod Down-Up"); neckNod = M("Neck Nod Down-Up");
            // Some auto-rigged bodies face the other way from their own skeleton (the mesh's toes point back along the
            // bones' forward). Everything "front" is then mirrored: find out from the bind pose and flip to suit.
            mirrored = MeshFacesBack(a);
        }
        bool mirrored;
        /// <summary>True when the character's mesh faces the opposite way to its skeleton: for tests.</summary>
        public bool Mirrored => mirrored;

        // True when the mesh faces the opposite way to the skeleton's front (bind pose, mesh space). The skeleton's front
        // comes from its hips (right hip to the right of the left, as the humanoid mapping names them).
        static bool MeshFacesBack(Animator a)
        {
            var lHip = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var rHip = a.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            var hips = a.GetBoneTransform(HumanBodyBones.Hips); var head = a.GetBoneTransform(HumanBodyBones.Head);
            foreach (var r in a.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m = r.sharedMesh; if (!m || !m.isReadable || r.bones == null) continue;
                int li = System.Array.IndexOf(r.bones, lHip), ri = System.Array.IndexOf(r.bones, rHip), hi = System.Array.IndexOf(r.bones, hips), di = System.Array.IndexOf(r.bones, head);
                if (li < 0 || ri < 0 || hi < 0 || di < 0) continue;
                var bp = m.bindposes; Vector3 J(int i) => bp[i].inverse.MultiplyPoint3x4(Vector3.zero);
                // the mesh's own axes may not be Y-up: take up and across from the bones
                var up = (J(di) - J(hi)).normalized; var across = Vector3.ProjectOnPlane(J(ri) - J(li), up).normalized;
                var boneFwd = Vector3.Cross(across, up);
                // the seat: skin weighted mainly to the hips bulges behind the hip joint (the buttocks) on a body that
                // faces the way its skeleton does
                var v = m.vertices; var bw = m.boneWeights; Vector3 sum = Vector3.zero; int n = 0;
                for (int k = 0; k < v.Length && k < bw.Length; k++) if (bw[k].boneIndex0 == hi && bw[k].weight0 > .6f) { sum += v[k] - J(hi); n++; }
                if (n < 20) continue;
                var seat = Vector3.ProjectOnPlane(sum / n, up);
                bool back = Vector3.Dot(seat, boneFwd) > 0;
                if (back) Debug.Log($"[flight] {a.name}: the mesh faces away from its skeleton; the flight posture is mirrored to suit");
                return back;
            }
            return false;
        }

        void LateUpdate()
        {
            if (!pc || TestOff) { Reaching = false; return; }
            var a = pc.animator; if (!a || !a.isHuman) return;
            if (a != rig) Cache(a);
            if (handler == null) return;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            var p = transform.position; var v = havePos ? (p - lastPos) / dt : Vector3.zero; lastPos = p; havePos = true;

            active = Mathf.MoveTowards(active, pc.Flying ? 1 : 0, dt * 4);   // eases in at take-off and out on landing
            if (active <= 0) { weight = 0; pitch = 0; Reaching = false; return; }

            // how far over the body goes: upright hovering, 72° at cruise, 84° at boost; climbing lifts, diving tips
            float forward = Vector3.Dot(new Vector3(v.x, 0, v.z), transform.forward);
            float cruise = Mathf.Clamp01((forward - 1.5f) / Mathf.Max(1, pc.flySpeed - 1.5f)), boost = Mathf.Clamp01((forward - pc.flySpeed) / Mathf.Max(1, pc.flyBoost - pc.flySpeed));
            float wantPitch = TestHold ? 76 : 8 + cruise * 64 + boost * 12 - Mathf.Clamp(v.y, -12, 12) * 1.2f * cruise;
            pitch = Mathf.MoveTowards(pitch, Mathf.Clamp(wantPitch, 0, 88), dt * 90);
            weight = Mathf.MoveTowards(weight, TestHold ? 1 : cruise > .15f ? Mathf.Clamp01(cruise * 1.6f) : 0, dt * 2.5f);
            float w = weight * active; Reaching = w > .2f;

            handler.GetHumanPose(ref pose);
            // body: set it (in the rig's own space) so the head leads, `pitch` from upright, and the face toward the
            // ground ahead; for a mirrored rig the skeleton's front is the mesh's back
            var headward = Quaternion.AngleAxis(pitch, Vector3.right) * Vector3.up;
            var belly = Quaternion.AngleAxis(pitch, Vector3.right) * Vector3.forward;
            var target = Quaternion.LookRotation(mirrored ? -belly : belly, headward);
            pose.bodyRotation = Quaternion.Slerp(pose.bodyRotation, target, active);
            // limbs
            foreach (var (i, val, fb) in reach) pose.muscles[i] = Mathf.Lerp(pose.muscles[i], fb && mirrored ? -val : val, w);
            foreach (var (i, val, fb) in legsOut) pose.muscles[i] = Mathf.Lerp(pose.muscles[i], fb && mirrored ? -val : val, w);
            // head up along the flight: more lift the more level the body
            float lift = Mathf.Clamp01(pitch / 80f) * active;
            if (headNod >= 0) pose.muscles[headNod] = Mathf.Lerp(pose.muscles[headNod], mirrored ? -1f : 1f, lift);
            if (neckNod >= 0) pose.muscles[neckNod] = Mathf.Lerp(pose.muscles[neckNod], mirrored ? -.8f : .8f, lift);
            handler.SetHumanPose(ref pose);
        }
    }
}
