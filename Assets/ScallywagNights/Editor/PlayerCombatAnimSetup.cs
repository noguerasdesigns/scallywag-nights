// The default character's combat and movement clips (Mixamo: Animations/Mixamo/Player) and the player's animator
// controller built from them. The shared Locomotion controller every other character uses is copied, never edited:
// the copy (Resources/Animation/PlayerCombat.controller) gets the Mixamo jump and flight, a death, and an upper-body
// "Gun" layer (rifle and pistol stances, firing loops, a pistol shot) masked to the spine, arms and head so the legs
// keep walking, running and strafing underneath.
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ScallywagNights.EditorTools
{
    public sealed class PlayerCombatAnimSetup : AssetPostprocessor
    {
        const string Folder = "Assets/ScallywagNights/Animations/Mixamo/Player/";
        const string Source = "Assets/ScallywagNights/Animations/Locomotion.controller";
        const string Target = "Assets/ScallywagNights/Resources/Animation/PlayerCombat.controller";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = true; mi.importBlendShapes = false; mi.materialImportMode = ModelImporterMaterialImportMode.None;
        }
        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var mi = (ModelImporter)assetImporter; var name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            var clips = mi.defaultClipAnimations; if (clips == null || clips.Length == 0) return;
            foreach (var c in clips)
            {
                c.name = name;
                bool loop = name is "Flying" or "Firing_Rifle" or "Shooting" or "Shoot_Rifle";
                c.loopTime = loop; c.loopPose = loop;
                // the controller moves the character; clips stay in place (the flight and the walking fire travel forward in the source)
                c.lockRootRotation = true; c.keepOriginalOrientation = true;
                c.lockRootHeightY = name != "Jumping_Up" && name != "Rifle_Run_To_Dying"; c.keepOriginalPositionY = true;
                c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = true;
                if (name == "Rifle_Run_To_Dying") { c.firstFrame = 30; }   // the stumble and fall, not the run up to it
            }
            mi.clipAnimations = clips;
        }

        static AnimationClip Clip(string name) => AssetDatabase.LoadAllAssetsAtPath(Folder + name + ".fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));

        public static string Build()
        {
            AssetDatabase.ImportAsset(Folder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            var need = new[] { "Firing_Rifle", "Flying", "Gunplay", "Jumping_Up", "Rifle_Run_To_Dying", "Shoot_Rifle", "Shooting" };
            var missing = need.Where(n => Clip(n) == null).ToArray(); if (missing.Length > 0) return "missing clips: " + string.Join(",", missing);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Target));
            AssetDatabase.DeleteAsset(Target);
            if (!AssetDatabase.CopyAsset(Source, Target)) return "copy failed";
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Target);
            var sm = ac.layers[0].stateMachine;
            AnimatorState Find(string n) => sm.states.Select(s => s.state).FirstOrDefault(s => s.name == n);
            var report = new System.Text.StringBuilder();
            var fly = Find("Fly"); if (fly) { fly.motion = Clip("Flying"); report.Append("Fly→Flying "); }
            var jump = Find("Jump"); if (jump) { jump.motion = Clip("Jumping_Up"); report.Append("Jump→Jumping_Up "); }
            // death: from anywhere, once
            foreach (var p in new[] { ("Die", AnimatorControllerParameterType.Trigger), ("Armed", AnimatorControllerParameterType.Bool), ("Pistol", AnimatorControllerParameterType.Bool), ("Shot", AnimatorControllerParameterType.Trigger), ("Firing", AnimatorControllerParameterType.Bool) })
                if (!ac.parameters.Any(x => x.name == p.Item1)) ac.AddParameter(p.Item1, p.Item2);
            var death = sm.AddState("Death (Mixamo)", new Vector3(600, 400)); death.motion = Clip("Rifle_Run_To_Dying");
            var toDeath = sm.AddAnyStateTransition(death); toDeath.AddCondition(AnimatorConditionMode.If, 0, "Die"); toDeath.duration = .12f; toDeath.canTransitionToSelf = false;
            report.Append("Die→Rifle_Run_To_Dying ");

            // upper-body gun layer
            var mask = new AvatarMask { name = "Upper body" };
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                var part = (AvatarMaskBodyPart)i;
                mask.SetHumanoidBodyPartActive(part, part is AvatarMaskBodyPart.Body or AvatarMaskBodyPart.Head or AvatarMaskBodyPart.LeftArm or AvatarMaskBodyPart.RightArm or AvatarMaskBodyPart.LeftFingers or AvatarMaskBodyPart.RightFingers);
            }
            AssetDatabase.AddObjectToAsset(mask, ac);
            var gun = new AnimatorStateMachine { name = "Gun", hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(gun, ac);
            var layer = new AnimatorControllerLayer { name = "Gun", stateMachine = gun, avatarMask = mask, defaultWeight = 0, blendingMode = AnimatorLayerBlendingMode.Override, iKPass = false };
            var empty = gun.AddState("Unarmed", new Vector3(250, 0));
            var rifle = gun.AddState("Rifle stance", new Vector3(500, -80)); rifle.motion = Clip("Firing_Rifle"); rifle.speed = 0;          // the firing pose held still
            var rifleFire = gun.AddState("Rifle firing", new Vector3(750, -80)); rifleFire.motion = Clip("Firing_Rifle");
            var rifleWalkFire = gun.AddState("Rifle firing on the move", new Vector3(750, -160)); rifleWalkFire.motion = Clip("Shoot_Rifle");
            var pistol = gun.AddState("Pistol stance", new Vector3(500, 80)); pistol.motion = Clip("Shooting"); pistol.speed = 0;
            var pistolFire = gun.AddState("Pistol firing", new Vector3(750, 80)); pistolFire.motion = Clip("Shooting");
            var pistolShot = gun.AddState("Pistol shot", new Vector3(750, 160)); pistolShot.motion = Clip("Gunplay");
            gun.defaultState = empty;
            void T(AnimatorState a, AnimatorState b, float dur, params (AnimatorConditionMode m, float v, string p)[] conds)
            { var t = a.AddTransition(b); t.hasExitTime = false; t.duration = dur; foreach (var c in conds) t.AddCondition(c.m, c.v, c.p); }
            T(empty, rifle, .18f, (AnimatorConditionMode.If, 0, "Armed"), (AnimatorConditionMode.IfNot, 0, "Pistol"));
            T(empty, pistol, .15f, (AnimatorConditionMode.If, 0, "Armed"), (AnimatorConditionMode.If, 0, "Pistol"));
            foreach (var s in new[] { rifle, rifleFire, rifleWalkFire, pistol, pistolFire, pistolShot }) T(s, empty, .2f, (AnimatorConditionMode.IfNot, 0, "Armed"));
            T(rifle, pistol, .15f, (AnimatorConditionMode.If, 0, "Pistol")); T(pistol, rifle, .15f, (AnimatorConditionMode.IfNot, 0, "Pistol"));
            T(rifle, rifleFire, .06f, (AnimatorConditionMode.If, 0, "Firing"), (AnimatorConditionMode.Less, .5f, "Speed"));
            T(rifle, rifleWalkFire, .08f, (AnimatorConditionMode.If, 0, "Firing"), (AnimatorConditionMode.Greater, .5f, "Speed"));
            T(rifleFire, rifleWalkFire, .15f, (AnimatorConditionMode.Greater, .5f, "Speed")); T(rifleWalkFire, rifleFire, .15f, (AnimatorConditionMode.Less, .5f, "Speed"));
            T(rifleFire, rifle, .12f, (AnimatorConditionMode.IfNot, 0, "Firing")); T(rifleWalkFire, rifle, .12f, (AnimatorConditionMode.IfNot, 0, "Firing"));
            T(pistol, pistolShot, .04f, (AnimatorConditionMode.If, 0, "Shot"));
            T(pistolShot, pistolShot, .03f, (AnimatorConditionMode.If, 0, "Shot"));
            var back = pistolShot.AddTransition(pistol); back.hasExitTime = true; back.exitTime = .95f; back.duration = .1f;
            T(pistol, pistolFire, .08f, (AnimatorConditionMode.If, 0, "Firing"), (AnimatorConditionMode.Greater, .5f, "Speed"));
            T(pistolFire, pistol, .12f, (AnimatorConditionMode.IfNot, 0, "Firing"));
            ac.AddLayer(layer);
            EditorUtility.SetDirty(ac); AssetDatabase.SaveAssets();
            report.Append("| Gun layer: rifle stance/firing/moving fire, pistol stance/firing/shot");
            return report.ToString();
        }
    }
}
