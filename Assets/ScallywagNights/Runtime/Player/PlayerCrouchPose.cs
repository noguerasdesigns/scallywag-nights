using UnityEngine;

namespace ScallywagNights.Player
{
    internal sealed class PlayerCrouchPose : MonoBehaviour
    {
        PlayerController player;
        Transform hips;
        Leg left, right;
        Vector3 hipsRest;
        float depth;
        bool posed;

        internal void Initialize(PlayerController owner)
        {
            player = owner;
            var animator = owner.animator;
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            left = new Leg(animator, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
            right = new Leg(animator, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
        }

        // Restore the unmodified pose before the animator evaluates the next clip.
        void Update() => RestorePose();
        void OnDisable() => RestorePose();

        void RestorePose()
        {
            if (!posed) return;
            hips.localPosition = hipsRest;
            left.Restore();
            right.Restore();
            posed = false;
        }

        void LateUpdate()
        {
            if (!player || !hips || !left.Valid || !right.Valid) return;
            float target = player.Crouching && !player.Frozen && player.animator.enabled ? .42f : 0f;
            depth = Mathf.MoveTowards(depth, target, 2.5f * Time.deltaTime);
            if (depth <= 0f) return;

            hipsRest = hips.localPosition;
            left.Capture();
            right.Capture();
            hips.position -= Vector3.up * (depth * transform.lossyScale.y);
            left.Plant(player.transform.forward);
            right.Plant(player.transform.forward);
            posed = true;
        }

        sealed class Leg
        {
            readonly Transform thigh, shin, foot;
            Quaternion thighRest, shinRest, footRest, ankleRotation;
            Vector3 ankle;
            float upperLength, lowerLength;

            internal Leg(Animator animator, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones end)
            {
                thigh = animator.GetBoneTransform(upper);
                shin = animator.GetBoneTransform(lower);
                foot = animator.GetBoneTransform(end);
            }

            internal bool Valid => thigh && shin && foot;

            internal void Capture()
            {
                thighRest = thigh.localRotation;
                shinRest = shin.localRotation;
                footRest = foot.localRotation;
                ankle = foot.position;
                ankleRotation = foot.rotation;
                upperLength = Vector3.Distance(thigh.position, shin.position);
                lowerLength = Vector3.Distance(shin.position, ankle);
            }

            internal void Restore()
            {
                thigh.localRotation = thighRest;
                shin.localRotation = shinRest;
                foot.localRotation = footRest;
            }

            internal void Plant(Vector3 forward)
            {
                var towardAnkle = ankle - thigh.position;
                if (upperLength <= .001f || lowerLength <= .001f || towardAnkle.sqrMagnitude <= .000001f) return;
                var axis = towardAnkle.normalized;
                var bend = Vector3.ProjectOnPlane(forward, axis).normalized;
                if (bend.sqrMagnitude < .01f) return;

                float distance = Mathf.Clamp(towardAnkle.magnitude,
                    Mathf.Abs(upperLength - lowerLength) + .0001f, upperLength + lowerLength - .0001f);
                float along = (upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * distance);
                float lift = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
                var knee = thigh.position + axis * along + bend * lift;
                thigh.rotation = Quaternion.FromToRotation(shin.position - thigh.position, knee - thigh.position) * thigh.rotation;
                shin.rotation = Quaternion.FromToRotation(foot.position - shin.position, ankle - shin.position) * shin.rotation;
                foot.rotation = ankleRotation;
            }
        }
    }
}
