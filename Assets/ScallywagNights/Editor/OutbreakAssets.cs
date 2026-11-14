// Scallywag ▸ Outbreak ▸ Create Default Assets: writes the Inspector-editable outbreak settings and one asset per zombie
// variant into Assets/ScallywagNights/Resources (the game loads them from there; without them it uses the same defaults).
// Existing assets are left alone, so your edits are never overwritten.
using System.IO;
using UnityEditor;
using UnityEngine;
using ScallywagNights.Outbreak;

namespace ScallywagNights.EditorTools
{
    public static class OutbreakAssets
    {
        const string Root = "Assets/ScallywagNights/Resources", Zombies = Root + "/Zombies";

        [MenuItem("Scallywag/Outbreak/Create Default Assets")]
        public static string Create()
        {
            Directory.CreateDirectory(Zombies); int made = 0;
            var defs = new System.Collections.Generic.List<ZombieDefinition>();
            foreach (var d in ZombieDefinition.Defaults())
            {
                var path = $"{Zombies}/{d.displayName}.asset"; var existing = AssetDatabase.LoadAssetAtPath<ZombieDefinition>(path);
                if (existing == null) { AssetDatabase.CreateAsset(d, path); existing = d; made++; }
                defs.Add(existing);
            }
            var sp = Root + "/OutbreakSettings.asset"; var s = AssetDatabase.LoadAssetAtPath<OutbreakSettings>(sp);
            if (s == null) { s = ScriptableObject.CreateInstance<OutbreakSettings>(); s.variants = defs.ToArray(); AssetDatabase.CreateAsset(s, sp); made++; }
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            var msg = $"outbreak assets: {made} created ({defs.Count} variants) in {Root}"; Debug.Log("[outbreak] " + msg); return msg;
        }
    }
}
