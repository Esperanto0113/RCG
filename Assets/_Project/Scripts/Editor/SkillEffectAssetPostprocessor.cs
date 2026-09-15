#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public sealed class SkillEffectAssetPostprocessor : AssetPostprocessor
{
    const string Root = "Assets/_Project/Art/Effects/Skills/";

    void OnPreprocessTexture()
    {
        string path = assetPath.Replace('\\', '/');
        if (!path.StartsWith(Root, StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 48f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 256;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spritePivot = path.StartsWith(Root + "Sweep/", StringComparison.Ordinal)
            ? new Vector2(16f / 192f, 36f / 96f)
            : path.StartsWith(Root + "Wipe/", StringComparison.Ordinal)
            ? new Vector2(12f / 96f, 10f / 96f)
            : new Vector2(38f / 64f, 10f / 64f);
        importer.SetTextureSettings(settings);
    }
}
#endif
