// One hand-authored weapon alignment: how a weapon sits in one character's right hand, where that character's left hand
// goes on it, and both hands' finger poses. Made in Tools ▸ Scallywag Nights ▸ Weapon Alignment Editor, stored in
// Resources/WeaponAlignments/<weapon>/<character>.asset. Data only: nothing in the game reads these yet; they are
// wired into gameplay only once an alignment has been visually approved.
using UnityEngine;

namespace ScallywagNights.Game
{
    [CreateAssetMenu(menuName = "Scallywag Nights/Weapon Alignment Preset")]
    public class WeaponAlignmentPreset : ScriptableObject
    {
        [Header("Pairing")]
        public string character;
        public string weapon;                         // kit art id (EW01…) or a prefab name
        public GameObject weaponPrefab;               // set when the weapon is a prefab rather than a kit art id
        [Tooltip("Ticked by you once the alignment looks right; copying to other rigs is locked until then.")] public bool approved;
        [TextArea] public string notes;

        [Header("Weapon in the right hand (local to the right hand bone)")]
        public Vector3 weaponPosition;
        public Vector3 weaponRotation;
        public float weaponScale = 1;

        [Header("Left hand")]
        public bool useLeftHand = true;
        [Tooltip("Left hand target, local to the weapon")] public Vector3 leftPosition;
        public Vector3 leftRotation;

        [Header("Finger poses")]
        public bool authoredFingers = true;
        public HandPose rightFingers, leftFingers;

        [Header("Preview")]
        public string holdClip, transitionClip;
    }
}
