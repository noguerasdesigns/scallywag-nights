// Audits every character in the catalog for what weapon handling needs: a valid Humanoid avatar, all 15 finger
// bones per hand mapped, and finger bones that actually deform the skin (a finger mapped to a bone nothing is skinned
// to cannot close round a grip). Writes Bridge/rig_audit.md and returns a one-line summary.
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using ScallywagNights.Characters;

namespace ScallywagNights.EditorTools
{
    public static class HandRigAudit
    {
        static readonly string[] Fingers = { "Thumb", "Index", "Middle", "Ring", "Little" };
        static readonly string[] Joints = { "Proximal", "Intermediate", "Distal" };

        public static string Run()
        {
            var cat = Resources.Load<CharacterCatalog>("CharacterCatalog"); if (!cat) return "no catalog";
            var sb = new StringBuilder("# Hand rig audit\n\n| id | playable | humanoid | fingers mapped L / R | joints under hand / skinned | skinned finger bones L / R | verdict |\n|---|---|---|---|---|---|---|\n");
            int ok = 0, bad = 0; string sampleHuman = null, sampleKids = null; var problems = new List<string>();
            foreach (var e in cat.characters)
            {
                string verdict; int mapL = 0, mapR = 0, skinL = 0, skinR = 0; bool human = false; string handInfo = ""; int handKids = 0, handSkin = 0;
                var go = e.prefab; var av = e.avatar;
                if (!go) { verdict = "no prefab"; }
                else
                {
                    var inst = (GameObject)Object.Instantiate(go); inst.hideFlags = HideFlags.HideAndDontSave;
                    try
                    {
                        var an = inst.GetComponentInChildren<Animator>(); if (an && av) an.avatar = av;
                        human = an && an.avatar && an.avatar.isHuman && an.avatar.isValid;
                        var weighted = new HashSet<Transform>();
                        foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        {
                            var m = smr.sharedMesh; if (!m) continue; var bones = smr.bones;
                            var used = new bool[bones.Length];
                            var bw = m.GetAllBoneWeights(); foreach (var w in bw) if (w.weight > .05f && w.boneIndex < used.Length) used[w.boneIndex] = true;
                            for (int i = 0; i < bones.Length; i++) if (used[i] && bones[i]) weighted.Add(bones[i]);
                        }
                        if (human)
                        {
                            // read the avatar's own mapping (Unity human name -> bone name), then find each bone by name;
                            // GetBoneTransform is unreliable on an unbound edit-mode Animator
                            var byName = new Dictionary<string, Transform>();
                            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) if (!byName.ContainsKey(t.name)) byName[t.name] = t;
                            var map = new Dictionary<string, string>();
                            foreach (var hb in an.avatar.humanDescription.human) map[hb.humanName.Replace(" ", "")] = hb.boneName;
                            foreach (var side in new[] { "Left", "Right" })
                                foreach (var f in Fingers) foreach (var j in Joints)
                                {
                                    if (!map.TryGetValue(side + f + j, out var bn) || !byName.TryGetValue(bn, out var t)) continue;
                                    if (side == "Left") { mapL++; if (weighted.Contains(t)) skinL++; } else { mapR++; if (weighted.Contains(t)) skinR++; }
                                }
                            // what is physically under each hand: joints, and how many of them the skin follows
                            foreach (var side in new[] { "Left", "Right" })
                                if (map.TryGetValue(side + "Hand", out var hn) && byName.TryGetValue(hn, out var hand))
                                {
                                    var kids = hand.GetComponentsInChildren<Transform>(true).Where(x => x != hand).ToArray();
                                    int sk = kids.Count(weighted.Contains);
                                    handKids += kids.Length; handSkin += sk; handInfo += $"{side[0]}:{kids.Length}j/{sk}s ";
                                    if (sampleKids == null && kids.Length >= 10) sampleKids = e.id + ": " + string.Join(",", kids.Take(20).Select(x => x.name));
                                }
                            if (mapL + mapR == 0) sampleHuman = sampleHuman ?? (e.id + ": " + string.Join(",", map.Keys.Take(60)));
                        }
                        verdict = !human ? "NOT HUMANOID: retarget or rebuild the avatar"
                            : (mapL < 15 || mapR < 15) && handSkin >= 20 ? "finger joints exist and are skinned, but the avatar does not map them: fixable by remapping the avatar"
                            : (mapL < 15 || mapR < 15) && handKids >= 20 ? "finger joints exist but the skin barely follows them: needs hand re-weighting"
                            : mapL < 15 || mapR < 15 ? $"NO FINGER JOINTS (mitten hands, {handKids} joints under the hands): needs a re-rig with finger bones"
                            : skinL < 12 || skinR < 12 ? "finger bones present but the mesh is barely skinned to them: re-weight the hands"
                            : "ok";
                    }
                    finally { Object.DestroyImmediate(inst); }
                }
                if (verdict == "ok") ok++; else { bad++; problems.Add($"{e.id} ({e.displayName}): {verdict}"); }
                sb.Append($"| {e.id} | {(e.playable ? "yes" : "no")} | {(human ? "yes" : "no")} | {mapL} / {mapR} | {handInfo} | {skinL} / {skinR} | {verdict} |\n");
            }
            if (sampleKids != null) sb.Append($"\nSample hand joints: {sampleKids}\n");
            if (sampleHuman != null) sb.Append($"\nSample mapped human bones on a rig with no fingers: {sampleHuman}\n");
            sb.Append($"\n{ok} ready for weapon grips, {bad} need work.\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../Bridge/rig_audit.md"), sb.ToString());
            return $"{ok} ok, {bad} need work: " + string.Join(" ; ", problems);
        }
    }
}
