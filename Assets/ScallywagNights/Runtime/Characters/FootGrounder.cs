// Puts a character's soles on the ground. Models differ in where their feet sit relative to their pivot (Tripo exports,
// re-posed rigs, scaled prefabs), and a few centimetres of air under every step reads as floating. A couple of frames
// after a character appears, the soles (from the toe and ankle bones) are compared with the ground under its root,
// and the model is shifted by the difference. The correction is remembered per character id, so the bake runs
// once per model type, not once per pedestrian.
using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.Characters
{
    public class FootGrounder : MonoBehaviour
    {
        public string id;
        static readonly Dictionary<string, float> offsets = new Dictionary<string, float>();   // metres per unit of root scale
        int frames;

        public static string Report() { var sb = new System.Text.StringBuilder(); foreach (var kv in offsets) sb.Append($"{kv.Key}:{kv.Value:F3} "); return sb.ToString(); }
        public static void Forget(string id) { offsets.Remove(id); }

        void LateUpdate()
        {
            if (++frames < 20) return;   // let the idle pose settle first
            var root = transform.parent ? transform.parent : transform; float scale = Mathf.Max(.01f, root.lossyScale.y);
            if (id != null && offsets.TryGetValue(id, out var known)) { Shift(known * scale); Destroy(this); return; }
            if (frames > 600) { Destroy(this); return; }   // never got a clean standing measurement: leave it
            if (!Physics.Raycast(root.position + Vector3.up * .3f, Vector3.down, out var g, 2f, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore)) return;
            if (g.collider.GetComponentInParent<Game.Actor>() != null) return;
            // the soles: toe bones sit a couple of centimetres above the sole, ankles ~8 cm (scaled to the character's size)
            var an = GetComponentInChildren<Animator>(); if (an == null || !an.isHuman) { Destroy(this); return; }
            // only measure someone standing or walking on their feet (not dancing, sitting, crouching, falling)
            if (!an.enabled || an.IsInTransition(0) || !(an.GetCurrentAnimatorStateInfo(0).IsName("Locomotion") || an.GetCurrentAnimatorStateInfo(0).IsName("Standing"))) return;
            float s = Mathf.Max(.3f, an.humanScale), lowest = float.MaxValue;
            foreach (var (toe, foot) in new[] { (HumanBodyBones.LeftToes, HumanBodyBones.LeftFoot), (HumanBodyBones.RightToes, HumanBodyBones.RightFoot) })
            {
                var t = an.GetBoneTransform(toe); var f = an.GetBoneTransform(foot);
                if (t) lowest = Mathf.Min(lowest, t.position.y - .025f * s);
                if (f) lowest = Mathf.Min(lowest, f.position.y - .085f * s);
            }
            if (lowest == float.MaxValue) { Destroy(this); return; }
            float off = g.point.y - lowest; if (Mathf.Abs(off) > .3f) return;   // implausible: measure again next frame
            if (id != null) offsets[id] = off / scale;
            Shift(off); Destroy(this);
        }

        void Shift(float metres) { if (Mathf.Abs(metres) > .005f) transform.position += Vector3.up * metres; }
    }
}
