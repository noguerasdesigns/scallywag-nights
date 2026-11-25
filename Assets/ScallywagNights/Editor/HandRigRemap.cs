// Adds finger bones to the existing humanoid avatars. CharacterBuilder's bone table had no fingers, so every avatar was
// built with dead hands: Animator.GetBoneTransform returned null for all 30 finger bones and WeaponGrip could not close
// a single finger. This keeps each avatar's stored rest pose (the T-pose fixes CharacterBuilder made) and only appends
// the finger mapping, then copies the result into the existing avatar asset so prefabs and controllers are untouched.
// Originals are backed up to Bridge/claude-originals/avatars-pre-fingers/ first.
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using ScallywagNights.Characters;

namespace ScallywagNights.EditorTools
{
    public static class HandRigRemap
    {
        static readonly (string key, string human)[] FingerKeys =
            { ("thumb", "Thumb"), ("index", "Index"), ("middle", "Middle"), ("ring", "Ring"), ("pinky", "Little"), ("little", "Little") };
        static readonly string[] Joint = { "Proximal", "Intermediate", "Distal" };

        // Lists the joints under each hand for one character (to see how a rig names its fingers).
        public static string Names(string id)
        {
            var e = Entry(id); if (e == null) return "no " + id;
            var inst = (GameObject)Object.Instantiate(e.prefab); inst.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var map = e.avatar.humanDescription.human.ToDictionary(h => h.humanName, h => h.boneName);
                var sb = new StringBuilder();
                foreach (var side in new[] { "LeftHand", "RightHand" })
                {
                    if (!map.TryGetValue(side, out var hn)) continue;
                    var hand = inst.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == hn); if (!hand) continue;
                    sb.Append(side + ": " + string.Join(", ", hand.GetComponentsInChildren<Transform>(true).Where(t => t != hand).Select(t => Path(hand, t))) + "\n");
                }
                return sb.ToString();
            }
            finally { Object.DestroyImmediate(inst); }
        }

        // dryRun "1" only reports. Otherwise rebuilds every avatar whose hands carry finger chains.
        public static string Run(string dryRun = "0")
        {
            bool dry = dryRun == "1";
            var cat = Resources.Load<CharacterCatalog>("CharacterCatalog"); if (!cat) return "no catalog";
            var backup = System.IO.Path.Combine(Application.dataPath, "../Bridge/claude-originals/avatars-pre-fingers");
            if (!dry) System.IO.Directory.CreateDirectory(backup);
            var report = new List<string>(); var done = new HashSet<Avatar>();
            foreach (var e in cat.characters)
            {
                if (!e.prefab || !e.avatar || !e.avatar.isHuman || done.Contains(e.avatar)) continue;
                var desc = e.avatar.humanDescription;
                if (desc.human.Any(h => h.humanName.Contains("Index"))) { report.Add($"{e.id}: already mapped"); continue; }
                var inst = (GameObject)Object.Instantiate(e.prefab); inst.hideFlags = HideFlags.HideAndDontSave;
                try
                {
                    var byName = new Dictionary<string, Transform>();
                    foreach (var t in inst.GetComponentsInChildren<Transform>(true)) if (!byName.ContainsKey(t.name)) byName[t.name] = t;
                    var human = desc.human.ToList(); int added = 0; var miss = new List<string>();
                    foreach (var side in new[] { "Left", "Right" })
                    {
                        var hb = human.FirstOrDefault(h => h.humanName == side + "Hand");
                        if (hb.boneName == null || !byName.TryGetValue(hb.boneName, out var hand)) { miss.Add(side + " hand"); continue; }
                        foreach (var (key, hn) in FingerKeys)
                        {
                            if (human.Any(h => h.humanName == $"{side} {hn} Proximal")) continue;   // pinky/little both map to Little
                            var chain = Chain(hand, key);
                            if (chain.Count < 2) { if (key != "little" && key != "pinky") miss.Add(side + " " + key); continue; }
                            for (int k = 0; k < Mathf.Min(3, chain.Count); k++)
                            { human.Add(new HumanBone { boneName = chain[k].name, humanName = $"{side} {hn} {Joint[k]}", limit = new HumanLimit { useDefaultValues = true } }); added++; }
                        }
                    }
                    if (added == 0) { report.Add($"{e.id}: no finger chains ({string.Join(",", miss)})"); continue; }
                    if (dry) { report.Add($"{e.id}: would add {added}{(miss.Count > 0 ? " missing " + string.Join(",", miss) : "")}"); continue; }
                    desc.human = human.ToArray();
                    // Build against the stored rest pose, not the prefab's current pose.
                    var rest = desc.skeleton.ToDictionary(s => s.name, s => s);
                    foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                        if (rest.TryGetValue(t.name, out var s)) { t.localPosition = s.position; t.localRotation = s.rotation; t.localScale = s.scale; }
                    var av = AvatarBuilder.BuildHumanAvatar(inst, desc);
                    if (!av.isValid || !av.isHuman) { report.Add($"{e.id}: rebuilt avatar invalid, left as is"); continue; }
                    var path = AssetDatabase.GetAssetPath(e.avatar);
                    var abs = System.IO.Path.Combine(Application.dataPath, "..", path);
                    var bak = System.IO.Path.Combine(backup, System.IO.Path.GetFileName(path));
                    if (!System.IO.File.Exists(bak)) System.IO.File.Copy(abs, bak);
                    var name = e.avatar.name;
                    EditorUtility.CopySerialized(av, e.avatar); e.avatar.name = name; EditorUtility.SetDirty(e.avatar);
                    done.Add(e.avatar);
                    report.Add($"{e.id}: +{added} finger bones{(miss.Count > 0 ? " (missing " + string.Join(",", miss) + ")" : "")}");
                }
                finally { Object.DestroyImmediate(inst); }
            }
            if (!dry) AssetDatabase.SaveAssets();
            return string.Join("\n", report);
        }

        // The finger chain under a hand whose first joint's name contains key (e.g. "LeftHandIndex1" for "index"),
        // followed down through single children, skipping end markers that carry no skin (…4, _end, _tip).
        static List<Transform> Chain(Transform hand, string key)
        {
            var list = new List<Transform>();
            Transform start = null;
            foreach (Transform c in hand) if (c.name.ToLowerInvariant().Contains(key)) { start = c; break; }
            if (!start) foreach (var t in hand.GetComponentsInChildren<Transform>(true)) if (t != hand && t.name.ToLowerInvariant().Contains(key)) { start = t; break; }
            for (var t = start; t && list.Count < 3; t = t.childCount > 0 ? t.GetChild(0) : null)
            {
                var n = t.name.ToLowerInvariant();
                if (n.EndsWith("_end") || n.EndsWith("end") || n.Contains("tip")) break;
                list.Add(t);
            }
            return list;
        }

        static string Path(Transform root, Transform t) { var s = t.name; for (var p = t.parent; p && p != root; p = p.parent) s = p.name + "/" + s; return s; }
        static CharacterEntry Entry(string id) => Resources.Load<CharacterCatalog>("CharacterCatalog")?.characters.FirstOrDefault(c => c.id == id);
    }
}
