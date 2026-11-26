// A knife or machete in a character's right fist (third person). Placed every frame after the animation from the
// hand's own bones: the handle sits in the palm and runs across it from the little finger toward the index finger,
// so the blade comes out of the top of the fist whatever swing (jab, cross, hook) is playing.
using UnityEngine;

namespace ScallywagNights.Game
{
    internal sealed class MeleeBlade
    {
        GameObject root; string art; Transform model;

        internal void Show(Animator an, int slot)
        {
            var name = FirstPersonWeapon.ArtFor(slot);
            if (!an || !an.isHuman || string.IsNullOrEmpty(name) || !WeaponGrip.TryGet(name, out var spec)) { Hide(); return; }
            var hand = an.GetBoneTransform(HumanBodyBones.RightHand); if (!hand) { Hide(); return; }
            if (!root) root = new GameObject("Held blade");
            if (art != name)
            {
                if (model) Object.Destroy(model.gameObject);
                var src = ProceduralWeapons.Template(name); if (!src) { Hide(); return; }
                model = Object.Instantiate(src, root.transform, false); art = name;
                model.localPosition = -WeaponGrip.Local(spec.grip); model.localRotation = Quaternion.identity;   // the grip at the root's origin
            }
            root.SetActive(true);
            var index = an.GetBoneTransform(HumanBodyBones.RightIndexProximal); var little = an.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            var middle = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            Vector3 across = index && little ? (index.position - little.position).normalized : hand.right;
            Vector3 fingers = middle ? (middle.position - hand.position).normalized : hand.up;
            var palm = middle ? Vector3.Lerp(hand.position, middle.position, .75f) : hand.position + fingers * .06f;
            // the fist closes round the handle a little in front of the knuckle line, toward the palm side
            var palmSide = Vector3.Cross(across, fingers).normalized;
            root.transform.SetPositionAndRotation(palm + palmSide * .025f, Quaternion.LookRotation(across, -fingers) * Quaternion.Euler(0, -90, 0));
        }

        internal void Hide() { if (root && root.activeSelf) root.SetActive(false); }
        internal void Dispose() { if (root) Object.Destroy(root); }
    }
}
