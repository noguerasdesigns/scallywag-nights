// Import settings for the Little Havana texture set: normal maps as normal maps, data maps linear, the grille cut out.
using UnityEditor;

namespace ScallywagNights.EditorTools
{
    public sealed class HavanaTextureImport : AssetPostprocessor
    {
        public static string Reimport() { AssetDatabase.ImportAsset("Assets/ScallywagNights/Resources/Havana", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate); AssetDatabase.ImportAsset("Assets/ScallywagNights/Resources/Bodega/vct_normal.png", ImportAssetOptions.ForceUpdate); AssetDatabase.ImportAsset("Assets/ScallywagNights/Resources/Bodega/fixtures.glb", ImportAssetOptions.ForceUpdate); AssetDatabase.ImportAsset("Assets/ScallywagNights/Resources/Bodega/products.glb", ImportAssetOptions.ForceUpdate); return "reimported"; }
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Havana/") && !assetPath.Contains("/Resources/Bodega/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.maxTextureSize = 2048; ti.mipmapEnabled = true; ti.anisoLevel = 8; ti.wrapMode = UnityEngine.TextureWrapMode.Repeat;
            if (assetPath.Contains("normal")) ti.textureType = TextureImporterType.NormalMap;
            else if (assetPath.Contains("mask") || assetPath.Contains("detail")) { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; }
            if (assetPath.Contains("grille")) { ti.alphaIsTransparency = true; ti.wrapMode = UnityEngine.TextureWrapMode.Clamp; }
        }
    }
}
