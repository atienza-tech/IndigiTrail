#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>Import only Week 2 Library exhibit illustrations as Sprites.</summary>
public sealed class IndigiTrailWeek2RelicSpriteImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').StartsWith(
            "Assets/Resources/IndigiTrail/Week2RelicLibrary/"))
            return;
        TextureImporter importer = assetImporter as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.sRGBTexture = true;
    }
}
#endif
