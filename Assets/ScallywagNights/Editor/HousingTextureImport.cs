using UnityEditor;
using UnityEngine;
namespace ScallywagNights.EditorTools
{
    public sealed class HousingTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.Contains("/Resources/Housing/Surfaces/"))return;
            var texture=(TextureImporter)assetImporter;texture.maxTextureSize=2048;texture.mipmapEnabled=true;texture.anisoLevel=8;texture.wrapMode=TextureWrapMode.Repeat;
            if(assetPath.Contains("_normal"))texture.textureType=TextureImporterType.NormalMap;
        }
    }
}
