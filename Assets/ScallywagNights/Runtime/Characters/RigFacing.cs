// Turns round the skin of character models whose mesh was rigged facing away from its skeleton.
// Such a model walks backwards: the skeleton steps forward while the body it carries faces the other way. The fix is
// made once per mesh, on a copy (the imported asset is untouched): every vertex, normal and tangent is turned 180°
// about the skeleton's upright line through the hips, and each vertex's weights move from left bones to the matching
// right bones (and back), since a turned-round body has its left side where the skeleton's right is. The bind poses
// stay, so animations, the avatar and every attachment are unchanged.
// The models are listed by id: checked by eye in a lineup of all 77 characters (Diagnostics.Lineup), as an automatic
// test from the bind pose proved unreliable on loose-fitting clothes.
using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.Characters
{
    public static class RigFacing
    {
        /// <summary>Character ids whose mesh faces away from their skeleton.</summary>
        public static readonly HashSet<string> Backward = new() { "coco" };
        /// <summary>Character ids sculpted with an arm held against the body, whose arm bones sit inside the torso: their
        /// arms can't be raised without tearing the skin, so poses that lift the arms (flight) leave them as animated.</summary>
        public static readonly HashSet<string> PosedArms = new() { "coco" };

        static readonly Dictionary<Mesh, Mesh> turned = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { turned.Clear(); }

        /// <summary>True if this entry uses one of the backward models (directly, or as the base of a custom character).</summary>
        public static bool IsBackward(CharacterEntry e, CharacterCatalog cat)
        {
            if (e == null) return false;
            if (Backward.Contains(e.id)) return true;
            foreach (var id in Backward) { var b = cat ? cat.characters.Find(c => c.id == id) : null; if (b != null && b.prefab && b.prefab == e.prefab) return true; }
            return false;
        }

        /// <summary>True if this entry's model can't have its arms raised (see PosedArms).</summary>
        public static bool HasPosedArms(CharacterEntry e, CharacterCatalog cat)
        {
            if (e == null) return false;
            if (PosedArms.Contains(e.id)) return true;
            foreach (var id in PosedArms) { var b = cat ? cat.characters.Find(c => c.id == id) : null; if (b != null && b.prefab && b.prefab == e.prefab) return true; }
            return false;
        }

        /// <summary>Gives every skinned mesh under the spawned character its turned-round copy.</summary>
        public static void Fix(GameObject go)
        {
            var a = go ? go.GetComponentInChildren<Animator>() : null;
            if (!a || !a.isHuman) return;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var src = r.sharedMesh; if (!src) continue;
                if (!turned.TryGetValue(src, out var copy) || !copy) { copy = Turn(r, src, a); turned[src] = copy; }
                if (copy) r.sharedMesh = copy;
            }
        }

        static Mesh Turn(SkinnedMeshRenderer r, Mesh src, Animator a)
        {
            if (!src.isReadable) { Debug.LogWarning($"[rig] {src.name} is not readable: left facing as imported"); return null; }
            var bones = r.bones; var bind = src.bindposes;
            if (bones == null || bind == null || bones.Length != bind.Length) return null;
            int Idx(HumanBodyBones b) { var t = a.GetBoneTransform(b); return t ? System.Array.IndexOf(bones, t) : -1; }
            int hips = Idx(HumanBodyBones.Hips), head = Idx(HumanBodyBones.Head);
            if (hips < 0 || head < 0) return null;
            Vector3 J(int i) => bind[i].inverse.MultiplyPoint3x4(Vector3.zero);
            var centre = J(hips); var up = (J(head) - centre).normalized;
            var turn = Quaternion.AngleAxis(180, up);

            // left <-> right bone pairs, by name
            var mirror = new int[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                mirror[i] = i; var n = bones[i] ? bones[i].name : null; if (n == null) continue;
                string other = n.Contains("Left") ? n.Replace("Left", "Right") : n.Contains("Right") ? n.Replace("Right", "Left") : null;
                if (other == null) continue;
                int k = System.Array.FindIndex(bones, b => b && b.name == other); if (k >= 0) mirror[i] = k;
            }

            var copy = Object.Instantiate(src); copy.name = src.name + " (turned)";
            var v = copy.vertices; for (int i = 0; i < v.Length; i++) v[i] = centre + turn * (v[i] - centre); copy.vertices = v;
            var nrm = copy.normals; if (nrm != null && nrm.Length == v.Length) { for (int i = 0; i < nrm.Length; i++) nrm[i] = turn * nrm[i]; copy.normals = nrm; }
            var tan = copy.tangents;
            if (tan != null && tan.Length == v.Length) { for (int i = 0; i < tan.Length; i++) { var t = turn * (Vector3)tan[i]; tan[i] = new Vector4(t.x, t.y, t.z, tan[i].w); } copy.tangents = tan; }
            var bw = copy.boneWeights;
            for (int i = 0; i < bw.Length; i++)
            {
                var w = bw[i];
                w.boneIndex0 = mirror[w.boneIndex0]; w.boneIndex1 = mirror[w.boneIndex1]; w.boneIndex2 = mirror[w.boneIndex2]; w.boneIndex3 = mirror[w.boneIndex3];
                bw[i] = w;
            }
            copy.boneWeights = bw;
            // blend shapes carry offsets in the old facing: turn those too
            if (src.blendShapeCount > 0)
            {
                copy.ClearBlendShapes();
                var dv = new Vector3[v.Length]; var dn = new Vector3[v.Length]; var dt = new Vector3[v.Length];
                for (int s = 0; s < src.blendShapeCount; s++)
                    for (int f = 0; f < src.GetBlendShapeFrameCount(s); f++)
                    {
                        src.GetBlendShapeFrameVertices(s, f, dv, dn, dt);
                        for (int i = 0; i < v.Length; i++) { dv[i] = turn * dv[i]; dn[i] = turn * dn[i]; dt[i] = turn * dt[i]; }
                        copy.AddBlendShapeFrame(src.GetBlendShapeName(s), src.GetBlendShapeFrameWeight(s, f), dv, dn, dt);
                    }
            }
            copy.RecalculateBounds();
            Debug.Log($"[rig] {src.name}: skin turned to face the way its skeleton does");
            return copy;
        }
    
    }

    /// <summary>Notes about a spawned character's rig that animation code may need.</summary>
    public class RigNotes : MonoBehaviour
    {
        /// <summary>The arms can't be raised cleanly (RigFacing.PosedArms).</summary>
        public bool posedArms;
    }
}
