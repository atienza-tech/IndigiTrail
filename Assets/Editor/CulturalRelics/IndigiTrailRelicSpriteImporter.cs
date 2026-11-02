#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Ensures poster PNGs import as Unity Sprites even when the script and PNGs
/// enter the project in the same batch. No scene editing required.
/// </summary>
[InitializeOnLoad]
public sealed class IndigiTrailRelicSpriteImporter : AssetPostprocessor
{
    private const string Prefix = "Assets/Resources/IndigiTrail/CulturalRelics/";
    private const string MatchPrefix = "Assets/Resources/IndigiTrail/CulturalRelics/";

    static IndigiTrailRelicSpriteImporter()
    {
        EditorApplication.delayCall += ImportAllArtwork;
    }

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(MatchPrefix, StringComparison.Ordinal) ||
            !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return;
        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 512f;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Compressed;
    }

    private static void ImportAllArtwork()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            return;
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/IndigiTrail/CulturalRelics" });
        int fixedCount = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.StartsWith(Prefix, StringComparison.Ordinal) ||
                !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            if (importer.textureType == TextureImporterType.Sprite &&
                importer.spriteImportMode == SpriteImportMode.Single &&
                Mathf.Approximately(importer.spritePixelsPerUnit, 512f) &&
                !importer.mipmapEnabled) continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 512f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            fixedCount++;
        }
        if (fixedCount > 0)
            Debug.Log("[Relic 2D] Imported " + fixedCount + " artwork PNGs as Sprites.");
    }
}
#endif
