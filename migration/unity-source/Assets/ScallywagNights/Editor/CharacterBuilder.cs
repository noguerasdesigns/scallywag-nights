// Turns the original game's assets into Unity Humanoid characters and animations:
//  * every Mixamo-rigged GLB in Models/Characters gets a Humanoid Avatar and a prefab with an Animator;
//  * the game's mocap clips (Data/mocap.json: idle, talk, run, punches, kick, guard, jump, fall) are
//    retargeted from their CMU skeleton into Humanoid .anim clips;
//  * the Mixamo walk the owner supplied (Animations/Source/MixamoWalking.fbx) is the walk cycle;
//  * one locomotion Animator Controller drives every character.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using ScallywagNights.Characters;

namespace ScallywagNights.EditorTools
{
    public static class CharacterBuilder
    {
        const string Root = "Assets/ScallywagNights";
        const string ModelDir = Root + "/Models/Characters";
        const string AvatarDir = Root + "/Generated/Avatars";
        const string PrefabDir = Root + "/Prefabs/Characters";
        const string AnimDir = Root + "/Animations/Mocap";

        static readonly Dictionary<string, string> Mixamo = new Dictionary<string, string>
        {
            ["Hips"] = "Hips", ["LeftUpLeg"] = "LeftUpperLeg", ["RightUpLeg"] = "RightUpperLeg", ["LeftLeg"] = "LeftLowerLeg", ["RightLeg"] = "RightLowerLeg",
            ["LeftFoot"] = "LeftFoot", ["RightFoot"] = "RightFoot", ["LeftToeBase"] = "LeftToes", ["RightToeBase"] = "RightToes",
            ["Spine"] = "Spine", ["Spine1"] = "Chest", ["Spine2"] = "UpperChest", ["Neck"] = "Neck", ["Head"] = "Head",
            ["LeftShoulder"] = "LeftShoulder", ["RightShoulder"] = "RightShoulder", ["LeftArm"] = "LeftUpperArm", ["RightArm"] = "RightUpperArm",
            ["LeftForeArm"] = "LeftLowerArm", ["RightForeArm"] = "RightLowerArm", ["LeftHand"] = "LeftHand", ["RightHand"] = "RightHand",
            // fingers (were missing, so every avatar had dead hands)
            ["LeftHandThumb1"] = "Left Thumb Proximal", ["LeftHandThumb2"] = "Left Thumb Intermediate", ["LeftHandThumb3"] = "Left Thumb Distal", ["LeftHandIndex1"] = "Left Index Proximal", ["LeftHandIndex2"] = "Left Index Intermediate", ["LeftHandIndex3"] = "Left Index Distal", ["LeftHandMiddle1"] = "Left Middle Proximal", ["LeftHandMiddle2"] = "Left Middle Intermediate", ["LeftHandMiddle3"] = "Left Middle Distal", ["LeftHandRing1"] = "Left Ring Proximal", ["LeftHandRing2"] = "Left Ring Intermediate", ["LeftHandRing3"] = "Left Ring Distal", ["LeftHandPinky1"] = "Left Little Proximal", ["LeftHandPinky2"] = "Left Little Intermediate", ["LeftHandPinky3"] = "Left Little Distal", ["RightHandThumb1"] = "Right Thumb Proximal", ["RightHandThumb2"] = "Right Thumb Intermediate", ["RightHandThumb3"] = "Right Thumb Distal", ["RightHandIndex1"] = "Right Index Proximal", ["RightHandIndex2"] = "Right Index Intermediate", ["RightHandIndex3"] = "Right Index Distal", ["RightHandMiddle1"] = "Right Middle Proximal", ["RightHandMiddle2"] = "Right Middle Intermediate", ["RightHandMiddle3"] = "Right Middle Distal", ["RightHandRing1"] = "Right Ring Proximal", ["RightHandRing2"] = "Right Ring Intermediate", ["RightHandRing3"] = "Right Ring Distal", ["RightHandPinky1"] = "Right Little Proximal", ["RightHandPinky2"] = "Right Little Intermediate", ["RightHandPinky3"] = "Right Little Distal",
        };
        static readonly Dictionary<string, string> Cmu = new Dictionary<string, string>
        {
            ["Hips"] = "Hips", ["LeftUpLeg"] = "LeftUpperLeg", ["RightUpLeg"] = "RightUpperLeg", ["LeftLeg"] = "LeftLowerLeg", ["RightLeg"] = "RightLowerLeg",
            ["LeftFoot"] = "LeftFoot", ["RightFoot"] = "RightFoot", ["LeftToeBase"] = "LeftToes", ["RightToeBase"] = "RightToes",
            ["LowerBack"] = "Spine", ["Spine"] = "Chest", ["Spine1"] = "UpperChest", ["Neck1"] = "Neck", ["Head"] = "Head",
            ["LeftShoulder"] = "LeftShoulder", ["RightShoulder"] = "RightShoulder", ["LeftArm"] = "LeftUpperArm", ["RightArm"] = "RightUpperArm",
            ["LeftForeArm"] = "LeftLowerArm", ["RightForeArm"] = "RightLowerArm", ["LeftHand"] = "LeftHand", ["RightHand"] = "RightHand",
        };

        [MenuItem("Scallywag Nights/Setup/Characters + Animations")]
        public static string Build()
        {
            foreach (var d in new[] { AvatarDir, PrefabDir, AnimDir }) Directory.CreateDirectory(d);
            var clips = MocapClips();
            AssetDatabase.ImportAsset(Root + "/Animations/Source/MixamoWalking.fbx", ImportAssetOptions.ForceUpdate);
            var walk = AssetDatabase.LoadAllAssetsAtPath(Root + "/Animations/Source/MixamoWalking.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
            var controller = Controller(clips, walk);
            var report = new List<string> { $"clips {clips.Count} walk={(walk ? walk.name : "missing")}" };

            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(Root + "/Resources/CharacterCatalog.asset");
            if (catalog == null) { catalog = ScriptableObject.CreateInstance<CharacterCatalog>(); AssetDatabase.CreateAsset(catalog, Root + "/Resources/CharacterCatalog.asset"); }
            catalog.locomotion = controller;
            var cast = JsonUtility.FromJson<CastFile>(File.ReadAllText(Root + "/Data/cast.json"));
            catalog.characters.Clear();
            foreach (var c in cast.characters)
            {
                var entry = new CharacterEntry { id = c.id, displayName = c.displayName, realName = c.realName, group = c.group, faction = c.faction, sex = c.sex, playable = c.playable, stationary = c.stationary };
                var glb = new[] { $"{ModelDir}/{c.id}.glb", $"{ModelDir}/{c.id}.fbx", $"{Root}/Models/Units/{c.id}.glb" }.FirstOrDefault(File.Exists);
                if (glb == null) { report.Add($"{c.id}: no model"); catalog.characters.Add(entry); continue; }
                try { entry.prefab = MakePrefab(c.id, glb, controller, out var info); entry.avatar = AssetDatabase.LoadAssetAtPath<Avatar>($"{AvatarDir}/{c.id}.asset"); report.Add($"{c.id}: {info}"); }
                catch (Exception e) { report.Add($"{c.id}: FAILED {e.Message}"); }
                catalog.characters.Add(entry);
            }
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            var text = string.Join("\n", report);
            File.WriteAllText(Path.Combine(Application.dataPath, "../Bridge/characters.txt"), text);
            return text;
        }

        // Add or rebuild one character (e.g. a new rigged FBX dropped into Models/Characters) without touching the rest.
        public static string BuildOne(string id)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(Root + "/Resources/CharacterCatalog.asset");
            var cast = JsonUtility.FromJson<CastFile>(File.ReadAllText(Root + "/Data/cast.json")); var c = cast.characters.FirstOrDefault(x => x.id == id);
            if (catalog == null || c == null) return "no catalog or no cast entry for " + id;
            var path = new[] { $"{ModelDir}/{id}.fbx", $"{ModelDir}/{id}.glb" }.FirstOrDefault(File.Exists); if (path == null) return "no model file";
            if (AssetImporter.GetAtPath(path) is ModelImporter mi)
            {   // a rigged FBX from Tripo/Mixamo: generic import (the avatar is built from the skeleton below), materials kept from the file
                mi.animationType = ModelImporterAnimationType.Generic; mi.importAnimation = false; mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.SaveAndReimport();
            }
            Directory.CreateDirectory(AvatarDir); Directory.CreateDirectory(PrefabDir);
            var entry = new CharacterEntry { id = c.id, displayName = c.displayName, realName = c.realName, group = c.group, faction = c.faction, sex = c.sex, playable = c.playable, stationary = c.stationary };
            entry.prefab = MakePrefab(id, path, catalog.locomotion, out var info); entry.avatar = AssetDatabase.LoadAssetAtPath<Avatar>($"{AvatarDir}/{id}.asset");
            // Tripo exports come out about a metre tall: scale the prefab to a person's height (1.8 m)
            var pp = $"{PrefabDir}/{id}.prefab"; var contents = PrefabUtility.LoadPrefabContents(pp);
            // textures beside the model become HDRP Lit materials: <id>_tex/<id>_<material>_BaseColor|Normal|Emission.png per
            // material slot, or <id>_tex/<id>_BaseColor.png (+ _Normal) for a single-material model
            var texDir = $"{ModelDir}/{id}_tex";
            Material Make(string key)
            {
                string bp = $"{texDir}/{key}_BaseColor.png"; if (!File.Exists(bp)) return null;
                string np = $"{texDir}/{key}_Normal.png", ep = $"{texDir}/{key}_Emission.png";
                if (File.Exists(np) && AssetImporter.GetAtPath(np) is TextureImporter ti && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
                if (AssetImporter.GetAtPath(bp) is TextureImporter bi && bi.maxTextureSize < 4096) { bi.maxTextureSize = 4096; bi.SaveAndReimport(); }
                var matPath = $"{texDir}/{key}.mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
                mat.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(bp)); mat.SetColor("_BaseColor", Color.white); mat.SetFloat("_Smoothness", .4f); mat.SetFloat("_Metallic", 0);
                var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(np); if (nrm) { mat.SetTexture("_NormalMap", nrm); mat.SetFloat("_NormalScale", 1f); mat.EnableKeyword("_NORMALMAP"); }
                var lk = key.ToLowerInvariant();
                if (lk.Contains("hair") || lk.Contains("lash"))
                {   // hair cards and lashes: alpha-cut, two-sided
                    if (AssetImporter.GetAtPath(bp) is TextureImporter ai && !ai.alphaIsTransparency) { ai.alphaIsTransparency = true; ai.SaveAndReimport(); }
                    mat.SetFloat("_AlphaCutoffEnable", 1); mat.SetFloat("_AlphaCutoff", .4f); mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetFloat("_DoubleSidedEnable", 1); mat.EnableKeyword("_DOUBLESIDED_ON"); mat.SetFloat("_CullMode", 0); mat.SetFloat("_CullModeForward", 0);
                }
                var em = AssetDatabase.LoadAssetAtPath<Texture2D>(ep); if (em) { mat.SetTexture("_EmissiveColorMap", em); mat.SetColor("_EmissiveColor", Color.white * 6f); mat.EnableKeyword("_EMISSIVE_COLOR_MAP"); }
                UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(mat); EditorUtility.SetDirty(mat); return mat;
            }
            int textured = 0; var single = Make(id);
            foreach (var r in contents.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) { var name = ms[i] ? ms[i].name.Replace(" (Instance)", "") : ""; var m = Make($"{id}_{name}") ?? single; if (m) { ms[i] = m; textured++; } }
                r.sharedMaterials = ms;
            }
            AssetDatabase.SaveAssets(); if (textured > 0) info += $", textured ({textured} slots)";
            PrefabUtility.SaveAsPrefabAsset(contents, pp); PrefabUtility.UnloadPrefabContents(contents);
            entry.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(pp);
            int at = catalog.characters.FindIndex(x => x.id == id); if (at >= 0) catalog.characters[at] = entry; else catalog.characters.Add(entry);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            return id + ": " + info + " | " + Check(id);
        }

        public static string Check(string id)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{id}.prefab");
            var an = prefab ? prefab.GetComponent<Animator>() : null;
            var av = AssetDatabase.LoadAssetAtPath<Avatar>($"{AvatarDir}/{id}.asset");
            var all = AssetDatabase.LoadAllAssetsAtPath($"{AvatarDir}/{id}.asset");
            return $"prefab {(prefab != null)} animator {(an != null)} prefabAvatar {(an && an.avatar ? an.avatar.name + " human " + an.avatar.isHuman : "none")} file {(av ? av.name + " valid " + av.isValid + " human " + av.isHuman : "none")} assets {all.Length} {string.Join(",", all.Select(a => a ? a.GetType().Name : "null"))}";
        }

        [Serializable] class CastFile { public CastRow[] characters; }
        [Serializable] class CastRow { public string id, displayName, realName, group, faction, sex; public bool stationary, playable; }

        static GameObject MakePrefab(string id, string glbPath, RuntimeAnimatorController controller, out string info)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (model == null) throw new Exception("GLB not imported");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                // Some exports (Tripo) centre the model on the origin: lift everything so the feet are on y = 0 before the
                // avatar is built, or the humanoid puts the hips at ground level and the character walks waist-deep.
                { var gb = new Bounds(); bool g = false; foreach (var r in inst.GetComponentsInChildren<Renderer>()) { if (!g) { gb = r.bounds; g = true; } else gb.Encapsulate(r.bounds); }
                  if (g && gb.min.y < -0.05f) foreach (Transform ch in inst.transform) ch.position += Vector3.up * -gb.min.y; }
                var all = inst.GetComponentsInChildren<Transform>(true);
                string Strip(string n) => n.Contains(":") ? n.Substring(n.LastIndexOf(':') + 1) : n;
                var human = new List<HumanBone>();
                foreach (var t in all)
                    if (Mixamo.TryGetValue(Strip(t.name), out var hn) && human.All(h => h.humanName != hn))
                        human.Add(new HumanBone { boneName = t.name, humanName = hn, limit = new HumanLimit { useDefaultValues = true } });
                var hips = all.FirstOrDefault(t => Strip(t.name) == "Hips");
                if (hips == null)
                {
                    // Unrigged models (cyborg unit, police mech and drone) become plain prefabs; they move as rigid bodies.
                    info = "static model (no skeleton)";
                    return PrefabUtility.SaveAsPrefabAsset(inst, $"{PrefabDir}/{id}.prefab");
                }
                // Humanoid retargeting needs the model in a true T-pose. Several of the GLBs are stored with the arms
                // lowered (A-pose), which made every animation fold the arms behind the back. Straighten the limbs.
                Transform Bone(string n) => all.FirstOrDefault(t => Strip(t.name) == n);
                void Aim(string bone, string child, Vector3 dir) { var b = Bone(bone); var c = Bone(child); if (b == null || c == null) return; var cur = c.position - b.position; if (cur.sqrMagnitude > 1e-8f) b.rotation = Quaternion.FromToRotation(cur, dir) * b.rotation; }
                float armDrop = 0;
                foreach (var side in new[] { "Left", "Right" })
                {
                    var arm = Bone(side + "Arm"); var fore = Bone(side + "ForeArm");
                    if (arm && fore) armDrop = Mathf.Max(armDrop, Vector3.Angle(fore.position - arm.position, arm.position.x > hips.position.x ? Vector3.right : Vector3.left));
                    Aim(side + "UpLeg", side + "Leg", Vector3.down); Aim(side + "Leg", side + "Foot", Vector3.down);
                    if (arm) { var outward = arm.position.x > hips.position.x ? Vector3.right : Vector3.left; Aim(side + "Arm", side + "ForeArm", outward); Aim(side + "ForeArm", side + "Hand", outward); }
                }
                // Upright: some models are sculpted with the spine and neck curled forward; the avatar takes its rest pose as
                // "standing straight", so that slouch would stay in every animation. Stack spine, neck and head vertically.
                Aim("Spine", "Spine1", Vector3.up); Aim("Spine1", "Spine2", Vector3.up); Aim("Spine2", "Neck", Vector3.up);
                Aim("Neck", "Head", Vector3.up); Aim("Head", "HeadTop_End", Vector3.up);
                var desc = Description(inst.transform, human);
                var avatar = AvatarBuilder.BuildHumanAvatar(inst, desc);
                if (!avatar.isValid || !avatar.isHuman) throw new Exception("avatar invalid");
                avatar.name = id + "Avatar";
                var avPath = $"{AvatarDir}/{id}.asset";
                var old = AssetDatabase.LoadAssetAtPath<Avatar>(avPath);
                if (old != null) { EditorUtility.CopySerialized(avatar, old); old.name = avatar.name; EditorUtility.SetDirty(old); avatar = old; }
                else AssetDatabase.CreateAsset(avatar, avPath);
                AssetDatabase.SaveAssets();
                var anim = inst.GetComponent<Animator>(); if (anim == null) anim = inst.AddComponent<Animator>();
                anim.avatar = avatar; anim.runtimeAnimatorController = controller; anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>()) { smr.updateWhenOffscreen = false; smr.skinnedMotionVectors = true; }
                // Stand the model on the ground: the lowest skinned vertex goes to y = 0.
                var bounds = new Bounds(); bool any = false;
                foreach (var r in inst.GetComponentsInChildren<Renderer>()) { if (!any) { bounds = r.bounds; any = true; } else bounds.Encapsulate(r.bounds); }
                info = $"bones {human.Count}, height {bounds.size.y:F2} m, hips {hips.position.y:F2}, arms were {armDrop:F0} deg off T";
                var path = $"{PrefabDir}/{id}.prefab";
                var prefab = PrefabUtility.SaveAsPrefabAsset(inst, path);
                // Re-open the saved prefab and make sure its Animator points at the rig (the reference was being dropped).
                var contents = PrefabUtility.LoadPrefabContents(path);
                var pa = contents.GetComponent<Animator>(); if (pa == null) pa = contents.AddComponent<Animator>();
                pa.avatar = AssetDatabase.LoadAssetAtPath<Avatar>(avPath); pa.runtimeAnimatorController = controller; pa.applyRootMotion = false;
                PrefabUtility.SaveAsPrefabAsset(contents, path); PrefabUtility.UnloadPrefabContents(contents);
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            finally { UnityEngine.Object.DestroyImmediate(inst); }
        }

        static HumanDescription Description(Transform root, List<HumanBone> human, Dictionary<string, Quaternion> restOverride = null)
        {
            var skel = root.GetComponentsInChildren<Transform>(true).Select(t => new SkeletonBone
            {
                name = t.name, position = t.localPosition,
                rotation = restOverride != null && restOverride.TryGetValue(t.name, out var q) ? q : t.localRotation,
                scale = t.localScale
            }).ToArray();
            return new HumanDescription
            {
                human = human.ToArray(), skeleton = skel,
                upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f,
                armStretch = 0.05f, legStretch = 0.05f, feetSpacing = 0, hasTranslationDoF = false
            };
        }

        // ---------- mocap (CMU skeleton, Three.js right-handed) → Humanoid clips ----------
        [Serializable] class MocapFile { public float scale, hipsH, fps; public MocapBone[] bones; }
        [Serializable] class MocapBone { public string n; public int p; public float[] o; }
        [Serializable] class MocapClip { public int frames; public float dur, speed; public string loop; public float[] y, q; }

        static Dictionary<string, AnimationClip> MocapClips()
        {
            var text = File.ReadAllText(Root + "/Data/mocap.json");
            var file = JsonUtility.FromJson<MocapFile>(text);
            // JsonUtility cannot read a dictionary, so pull each clip object out by name.
            var names = new[] { "idle", "talkA", "talkB", "run", "jab", "cross", "hook", "kick", "guard", "jump", "fall", "walk", "walkCMU" };
            var result = new Dictionary<string, AnimationClip>();

            // Build the CMU skeleton. Three.js → Unity mirrors X (as glTF importers do): p(x,y,z) → (-x,y,z), q → (x,-y,-z,w).
            var root = new GameObject("CMU");
            var bones = new Transform[file.bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                var b = file.bones[i]; var t = new GameObject(b.n).transform;
                t.SetParent(b.p < 0 ? root.transform : bones[b.p], false);
                t.localPosition = new Vector3(-b.o[0], b.o[1], b.o[2]) * file.scale;
                bones[i] = t;
            }
            bones[0].localPosition = new Vector3(0, file.hipsH, 0);
            // The clip rotations are absolute, so the avatar's reference must be a true T-pose for the limbs:
            // legs straight down, arms level. (The spine's rest curve is the natural upright posture; leave it.)
            Transform B(string n) => bones.First(t => t.name == n);
            void Aim(string bone, string child, Vector3 dir) { var b = B(bone); var c = B(child); var cur = c.position - b.position; if (cur.sqrMagnitude > 1e-8f) b.rotation = Quaternion.FromToRotation(cur, dir) * b.rotation; }
            foreach (var side in new[] { "Left", "Right" })
            {
                Aim(side + "UpLeg", side + "Leg", Vector3.down); Aim(side + "Leg", side + "Foot", Vector3.down);
                var outward = B(side + "Arm").position.x > B("Hips").position.x ? Vector3.right : Vector3.left;
                Aim(side + "Arm", side + "ForeArm", outward); Aim(side + "ForeArm", side + "Hand", outward);
            }
            var human = Cmu.Select(kv => new HumanBone { boneName = kv.Key, humanName = kv.Value, limit = new HumanLimit { useDefaultValues = true } }).ToList();
            var avatar = AvatarBuilder.BuildHumanAvatar(root, Description(root.transform, human));
            if (!avatar.isHuman) { UnityEngine.Object.DestroyImmediate(root); throw new Exception("CMU avatar invalid"); }
            var handler = new HumanPoseHandler(avatar, root.transform);
            var pose = new HumanPose();
            try
            {
                foreach (var name in names)
                {
                    var key = "\"" + name + "\":";
                    int at = text.IndexOf(key, text.IndexOf("\"clips\"", StringComparison.Ordinal), StringComparison.Ordinal);
                    if (at < 0) continue;
                    int start = text.IndexOf('{', at), depth = 0, end = start;
                    for (; end < text.Length; end++) { if (text[end] == '{') depth++; else if (text[end] == '}' && --depth == 0) break; }
                    var c = JsonUtility.FromJson<MocapClip>(text.Substring(start, end - start + 1));
                    int nb = bones.Length; bool calm = name == "idle" || name.StartsWith("talk");
                    var curves = new AnimationCurve[HumanTrait.MuscleCount]; for (int m = 0; m < curves.Length; m++) curves[m] = new AnimationCurve();
                    var rootT = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                    var rootQ = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                    for (int f = 0; f < c.frames; f++)
                    {
                        for (int b = 0; b < nb; b++)
                        {
                            int o = (f * nb + b) * 4;
                            bones[b].localRotation = new Quaternion(c.q[o], -c.q[o + 1], -c.q[o + 2], c.q[o + 3]);
                        }
                        bones[0].localPosition = new Vector3(0, file.hipsH + (c.y != null && f < c.y.Length ? c.y[f] : 0), 0);
                        handler.GetHumanPose(ref pose);
                        float t = f / file.fps;
                        for (int m = 0; m < pose.muscles.Length; m++)
                        {
                            float val = pose.muscles[m];
                            // The captured idle and talk takes look down at the floor; keep the head up.
                            if (calm && val < 0 && (HumanTrait.MuscleName[m] == "Neck Nod Down-Up" || HumanTrait.MuscleName[m] == "Head Nod Down-Up")) val *= 0.15f;
                            curves[m].AddKey(t, val);
                        }
                        rootT[0].AddKey(t, 0); rootT[1].AddKey(t, pose.bodyPosition.y); rootT[2].AddKey(t, 0);
                        rootQ[0].AddKey(t, pose.bodyRotation.x); rootQ[1].AddKey(t, pose.bodyRotation.y); rootQ[2].AddKey(t, pose.bodyRotation.z); rootQ[3].AddKey(t, pose.bodyRotation.w);
                    }
                    var clip = new AnimationClip { name = name, frameRate = file.fps };
                    for (int m = 0; m < curves.Length; m++) clip.SetCurve("", typeof(Animator), HumanTrait.MuscleName[m], curves[m]);
                    clip.SetCurve("", typeof(Animator), "RootT.x", rootT[0]); clip.SetCurve("", typeof(Animator), "RootT.y", rootT[1]); clip.SetCurve("", typeof(Animator), "RootT.z", rootT[2]);
                    clip.SetCurve("", typeof(Animator), "RootQ.x", rootQ[0]); clip.SetCurve("", typeof(Animator), "RootQ.y", rootQ[1]); clip.SetCurve("", typeof(Animator), "RootQ.z", rootQ[2]); clip.SetCurve("", typeof(Animator), "RootQ.w", rootQ[3]);
                    var settings = AnimationUtility.GetAnimationClipSettings(clip);
                    settings.loopTime = c.loop == "repeat"; settings.loopBlend = settings.loopTime;
                    settings.keepOriginalOrientation = true; settings.keepOriginalPositionY = true; settings.keepOriginalPositionXZ = true;
                    settings.loopBlendOrientation = true; settings.loopBlendPositionY = true; settings.loopBlendPositionXZ = true;
                    AnimationUtility.SetAnimationClipSettings(clip, settings);
                    var path = $"{AnimDir}/{name}.anim";
                    AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(clip, path);
                    result[name] = clip;
                    if (name == "idle") { idleBase = new float[curves.Length]; for (int m = 0; m < curves.Length; m++) idleBase[m] = curves[m].Evaluate(0); idleY = rootT[1].Evaluate(0); idleQ = new Quaternion(rootQ[0].Evaluate(0), rootQ[1].Evaluate(0), rootQ[2].Evaluate(0), rootQ[3].Evaluate(0)); }
                }
            }
            finally { handler.Dispose(); UnityEngine.Object.DestroyImmediate(root); }
            PlantStandingFeet(result["idle"], result["talkA"], result["talkB"]);
            if (idleBase != null) for (int k = 0; k < 3; k++) result["dance" + k] = DanceClip(k);
            AssetDatabase.SaveAssets();
            return result;
        }

        static void PlantStandingFeet(AnimationClip idle, params AnimationClip[] talking)
        {
            // Match the original idle entry pose across standing clips. Keeping the
            // body root and leg muscles fixed leaves the upper body free to gesture.
            var stance = AnimationUtility.GetCurveBindings(idle)
                .Where(binding => binding.propertyName.StartsWith("RootT.", StringComparison.Ordinal)
                    || binding.propertyName.StartsWith("RootQ.", StringComparison.Ordinal)
                    || IsLegMuscle(binding.propertyName))
                .Select(binding => (binding, value: AnimationUtility.GetEditorCurve(idle, binding).Evaluate(0)))
                .ToArray();

            foreach (var clip in new[] { idle }.Concat(talking))
            {
                float duration = clip.length;
                foreach (var (binding, value) in stance)
                    clip.SetCurve(binding.path, binding.type, binding.propertyName, AnimationCurve.Constant(0, duration, value));
                EditorUtility.SetDirty(clip);
            }
        }

        static bool IsLegMuscle(string name)
        {
            if (name.StartsWith("Left ", StringComparison.Ordinal)) name = name.Substring(5);
            else if (name.StartsWith("Right ", StringComparison.Ordinal)) name = name.Substring(6);
            else return false;

            return name.StartsWith("Upper Leg ", StringComparison.Ordinal)
                || name.StartsWith("Lower Leg ", StringComparison.Ordinal)
                || name.StartsWith("Foot ", StringComparison.Ordinal)
                || name.StartsWith("Toes ", StringComparison.Ordinal);
        }

        static float[] idleBase; static float idleY = 1; static Quaternion idleQ = Quaternion.identity;

        // Original dance loops authored directly as Humanoid muscle curves on top of the captured idle pose,
        // 2 s long (four beats at 120 BPM). 0: bounce and arm pump, 1: side-step sway, 2: hands up.
        static AnimationClip DanceClip(int style)
        {
            int M = HumanTrait.MuscleCount; var curves = new AnimationCurve[M]; for (int m = 0; m < M; m++) curves[m] = new AnimationCurve();
            int Mi(string n) => System.Array.IndexOf(HumanTrait.MuscleName, n);
            var ry = new AnimationCurve(); const float len = 2f; const int steps = 48; float f = 2f;   // beats per second
            for (int i = 0; i <= steps; i++)
            {
                float t = len * i / steps, beat = Mathf.Sin(2 * Mathf.PI * f * t), half = Mathf.Sin(Mathf.PI * f * t), bounce = Mathf.Abs(Mathf.Sin(Mathf.PI * f * t));
                var v = (float[])idleBase.Clone();
                void Add(string n, float x) { int k = Mi(n); if (k >= 0) v[k] += x; }
                void Set(string n, float x) { int k = Mi(n); if (k >= 0) v[k] = x; }
                Add("Head Nod Down-Up", 0.18f * beat); Add("Neck Nod Down-Up", 0.08f * beat);
                foreach (var side in new[] { "Left", "Right" })
                {
                    float s = side == "Left" ? 1 : -1;
                    Add(side + " Lower Leg Stretch", -0.12f - 0.12f * bounce);   // knees bend on the beat
                    Add(side + " Upper Leg Front-Back", 0.06f + 0.06f * bounce);
                    if (style == 0) { Set(side + " Arm Down-Up", 0.15f + 0.3f * (s > 0 ? beat : -beat)); Set(side + " Forearm Stretch", -0.55f); Add(side + " Arm Front-Back", 0.3f); Set(side + " Hand Down-Up", 0.2f); }
                    if (style == 1) { Add(side + " Upper Leg In-Out", 0.12f * s * half); Set(side + " Arm Down-Up", -0.35f + 0.15f * beat); Add(side + " Arm Front-Back", 0.35f * s * half); Set(side + " Forearm Stretch", -0.35f); }
                    if (style == 2) { Set(side + " Arm Down-Up", 0.95f + 0.08f * beat); Add(side + " Arm Front-Back", 0.15f * s * half); Set(side + " Forearm Stretch", 0.1f + 0.25f * (s > 0 ? beat : -beat)); }
                }
                Add("Spine Left-Right", (style == 1 ? 0.35f : 0.15f) * half); Add("Spine Twist Left-Right", (style == 2 ? 0.3f : 0.12f) * half); Add("Chest Front-Back", 0.06f * beat);
                for (int m = 0; m < M; m++) curves[m].AddKey(t, v[m]);
                ry.AddKey(t, idleY - 0.045f * bounce);
            }
            var clip = new AnimationClip { name = "dance" + style, frameRate = 30 };
            for (int m = 0; m < M; m++) clip.SetCurve("", typeof(Animator), HumanTrait.MuscleName[m], curves[m]);
            clip.SetCurve("", typeof(Animator), "RootT.x", AnimationCurve.Constant(0, len, 0)); clip.SetCurve("", typeof(Animator), "RootT.y", ry); clip.SetCurve("", typeof(Animator), "RootT.z", AnimationCurve.Constant(0, len, 0));
            clip.SetCurve("", typeof(Animator), "RootQ.x", AnimationCurve.Constant(0, len, idleQ.x)); clip.SetCurve("", typeof(Animator), "RootQ.y", AnimationCurve.Constant(0, len, idleQ.y)); clip.SetCurve("", typeof(Animator), "RootQ.z", AnimationCurve.Constant(0, len, idleQ.z)); clip.SetCurve("", typeof(Animator), "RootQ.w", AnimationCurve.Constant(0, len, idleQ.w));
            var st = AnimationUtility.GetAnimationClipSettings(clip); st.loopTime = true; st.loopBlend = true; st.keepOriginalOrientation = st.keepOriginalPositionY = st.keepOriginalPositionXZ = true; AnimationUtility.SetAnimationClipSettings(clip, st);
            var path = $"{AnimDir}/dance{style}.anim"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        // ---------- locomotion controller ----------
        static AnimatorController Controller(Dictionary<string, AnimationClip> clips, AnimationClip walk)
        {
            var path = Root + "/Animations/Locomotion.controller";
            AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            foreach (var p in new[] { "Speed", "StrafeX", "StrafeZ", "DanceStyle" }) ac.AddParameter(p, AnimatorControllerParameterType.Float);
            foreach (var p in new[] { "Grounded", "Crouch", "Flying", "Aim", "Talk", "Dance" }) ac.AddParameter(p, AnimatorControllerParameterType.Bool);
            foreach (var p in new[] { "Jump", "Jab", "Cross", "Hook", "Kick", "Hit", "Die" }) ac.AddParameter(p, AnimatorControllerParameterType.Trigger);
            ac.parameters = ac.parameters.Select(p => { if (p.name == "Grounded") p.defaultBool = true; return p; }).ToArray();
            AnimationClip C(string n) => clips.TryGetValue(n, out var c) ? c : null;
            var sm = ac.layers[0].stateMachine;

            var tree = new BlendTree { name = "Locomotion", blendParameter = "Speed", blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, ac);
            tree.AddChild(C("idle"), 0f);
            if (walk) tree.AddChild(walk, 1.85f); else if (C("walkCMU")) tree.AddChild(C("walkCMU"), 1.85f);
            tree.AddChild(C("run"), 3.5f);
            tree.AddChild(C("run"), 6.6f);
            var kids = tree.children; kids[kids.Length - 1].timeScale = 1.6f; tree.children = kids;
            var loco = sm.AddState("Locomotion"); loco.motion = tree;
            sm.defaultState = loco;

            var jump = sm.AddState("Jump"); jump.motion = C("jump");
            var fall = sm.AddState("Fall"); fall.motion = C("idle");   // airborne: stay upright (the captured "fall" take is a knock-down)
            var talk = sm.AddState("Talk"); talk.motion = C("talkA"); talk.speed = 0;
            var t = sm.AddAnyStateTransition(jump); t.AddCondition(AnimatorConditionMode.If, 0, "Jump"); t.duration = 0.08f; t.canTransitionToSelf = false;
            var t2 = jump.AddTransition(fall); t2.hasExitTime = true; t2.exitTime = 0.85f; t2.duration = 0.15f;
            var t3 = loco.AddTransition(fall); t3.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded"); t3.AddCondition(AnimatorConditionMode.IfNot, 0, "Flying"); t3.duration = 0.2f;
            var t4 = fall.AddTransition(loco); t4.AddCondition(AnimatorConditionMode.If, 0, "Grounded"); t4.duration = 0.12f;
            var t4b = jump.AddTransition(loco); t4b.AddCondition(AnimatorConditionMode.If, 0, "Grounded"); t4b.hasExitTime = true; t4b.exitTime = 0.6f; t4b.duration = 0.12f;
            var fly = sm.AddState("Fly"); fly.motion = C("idle"); fly.speed = 0.6f;   // hover upright; PlayerController leans the body into the flight
            var tf = sm.AddAnyStateTransition(fly); tf.AddCondition(AnimatorConditionMode.If, 0, "Flying"); tf.duration = 0.25f; tf.canTransitionToSelf = false;
            var tf2 = fly.AddTransition(loco); tf2.AddCondition(AnimatorConditionMode.IfNot, 0, "Flying"); tf2.duration = 0.25f;
            if (C("dance0"))
            {
                var dt = new BlendTree { name = "Dance", blendParameter = "DanceStyle", blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false };
                AssetDatabase.AddObjectToAsset(dt, ac); dt.AddChild(C("dance0"), 0); dt.AddChild(C("dance1"), 1); dt.AddChild(C("dance2"), 2);
                var dance = sm.AddState("Dance"); dance.motion = dt;
                var td = loco.AddTransition(dance); td.AddCondition(AnimatorConditionMode.If, 0, "Dance"); td.duration = 0.3f;
                var td2 = dance.AddTransition(loco); td2.AddCondition(AnimatorConditionMode.IfNot, 0, "Dance"); td2.duration = 0.25f;
            }
            var t5 = loco.AddTransition(talk); t5.AddCondition(AnimatorConditionMode.If, 0, "Talk"); t5.duration = 0.3f;
            var t6 = talk.AddTransition(loco); t6.AddCondition(AnimatorConditionMode.IfNot, 0, "Talk"); t6.duration = 0.3f;

            // Upper-body combat layer: punches and kicks play over locomotion.
            ac.AddLayer("Combat");
            var layers = ac.layers; layers[1].defaultWeight = 1; layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
            var csm = layers[1].stateMachine;
            var empty = csm.AddState("Empty"); csm.defaultState = empty;
            foreach (var (trigger, clip) in new[] { ("Jab", "jab"), ("Cross", "cross"), ("Hook", "hook"), ("Kick", "kick") })
            {
                var s = csm.AddState(trigger); s.motion = C(clip);
                var a = csm.AddAnyStateTransition(s); a.AddCondition(AnimatorConditionMode.If, 0, trigger); a.duration = 0.06f; a.canTransitionToSelf = true;
                var back = s.AddTransition(empty); back.hasExitTime = true; back.exitTime = 0.9f; back.duration = 0.12f;
            }
            ac.layers = layers;
            AddStandingState(ac, C("idle"));
            EditorUtility.SetDirty(ac); AssetDatabase.SaveAssets();
            return ac;
        }
        static void AddStandingState(AnimatorController controller, AnimationClip idle)
        {
            // Hold an authored stance once locomotion stops. Advancing the
            // Humanoid idle clip still shifts the feet in normal controller playback.
            var machine = controller.layers[0].stateMachine;
            var locomotionEntry = machine.states.First(child => child.state.name == "Locomotion");
            var locomotion = locomotionEntry.state;
            var standing = machine.AddState("Standing", locomotionEntry.position + new Vector3(-220, 0, 0));
            standing.motion = idle;
            standing.speed = 0;

            machine.defaultState = standing;

            foreach (var transition in locomotion.transitions)
            {
                var stationaryTransition = standing.AddTransition(transition.destinationState);
                stationaryTransition.hasExitTime = false;
                stationaryTransition.hasFixedDuration = transition.hasFixedDuration;
                stationaryTransition.duration = transition.duration;
                stationaryTransition.conditions = transition.conditions;
            }

            var stop = locomotion.AddTransition(standing);
            stop.hasExitTime = false;
            stop.duration = 0.08f;
            stop.AddCondition(AnimatorConditionMode.Less, .024f, "Speed");

            var start = standing.AddTransition(locomotion);
            start.hasExitTime = false;
            start.duration = 0.08f;
            start.AddCondition(AnimatorConditionMode.Greater, .025f, "Speed");
            EditorUtility.SetDirty(controller);
        }

    }

    // Mixamo FBX animations import as Humanoid, looping, in place.
    class MixamoImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Contains("/Animations/Source/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
        }
        void OnPreprocessAnimation()
        {
            if (!assetPath.Contains("/Animations/Source/")) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.loopTime = true; c.loopPose = true;
                c.lockRootRotation = true; c.keepOriginalOrientation = true;
                c.lockRootHeightY = true; c.keepOriginalPositionY = true;
                c.lockRootPositionXZ = false; c.keepOriginalPositionXZ = true;   // forward travel stays in the root (and is discarded), so the walk plays in place
            }
            mi.clipAnimations = clips;
        }
    }
}
