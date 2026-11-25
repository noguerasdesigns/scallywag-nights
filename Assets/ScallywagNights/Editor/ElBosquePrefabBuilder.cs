using System;
using System.Collections.Generic;
using ScallywagNights.World;
using UnityEditor;
using UnityEngine;

public static class ElBosquePrefabBuilder
{
    const string ResourceRoot = "Assets/ScallywagNights/Resources";
    const string Folder = ResourceRoot + "/Architecture";
    const string Prefab = Folder + "/El Bosque Condominium.prefab";

    [MenuItem("Scallywag Nights/Architecture/Bake El Bosque")]
    public static void Bake()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Prefab))
            throw new InvalidOperationException("An El Bosque prefab already exists. Move it before baking a replacement.");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(ResourceRoot, "Architecture");
        var root = ElBosqueExterior.CreatePrefabSource();
        try
        {
            var meshes = new Dictionary<Mesh, Mesh>();
            var materials = new Dictionary<Material, Material>();
            root.transform.position = Vector3.zero;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var original = filter.sharedMesh;
                if (!meshes.TryGetValue(original, out var copy))
                {
                    copy = UnityEngine.Object.Instantiate(original);
                    copy.name = filter.name;
                    AssetDatabase.CreateAsset(copy, AssetDatabase.GenerateUniqueAssetPath(Folder + "/El Bosque Mesh.asset"));
                    meshes.Add(original, copy);
                }
                filter.sharedMesh = copy;
                if (filter.TryGetComponent<MeshCollider>(out var collider)) collider.sharedMesh = copy;
            }
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                var original = renderer.sharedMaterial;
                if (!materials.TryGetValue(original, out var copy))
                {
                    copy = new Material(original);
                    AssetDatabase.CreateAsset(copy, AssetDatabase.GenerateUniqueAssetPath(Folder + "/El Bosque Finish.mat"));
                    if (original.HasProperty("_UnlitColorMap") && original.GetTexture("_UnlitColorMap") is Texture2D lettering)
                    {
                        var texture = UnityEngine.Object.Instantiate(lettering);
                        texture.name = "El Bosque entrance lettering";
                        AssetDatabase.AddObjectToAsset(texture, copy);
                        copy.SetTexture("_UnlitColorMap", texture);
                        EditorUtility.SetDirty(copy);
                    }
                    materials.Add(original, copy);
                }
                renderer.sharedMaterial = copy;
            }
            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            foreach (var mesh in meshes.Keys) UnityEngine.Object.DestroyImmediate(mesh);
            AssetDatabase.SaveAssets();
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
