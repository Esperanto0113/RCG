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
        bool dustWave = path.StartsWith(Root + "SweepDustWave/", StringComparison.Ordinal);
        bool paleDown = path.StartsWith(Root + "WipePaleDown/", StringComparison.Ordinal);
        bool waterColumn = path.StartsWith(Root + "SprayWaterColumn/", StringComparison.Ordinal);
        bool basicDust = path.StartsWith(Root + "BasicSweepDust/", StringComparison.Ordinal);
        importer.spritePixelsPerUnit = basicDust ? 224f : waterColumn ? 128f : paleDown ? 160f : dustWave ? 112f : 48f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = basicDust ? 1024 : dustWave || paleDown || waterColumn ? 512 : 256;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spritePivot = basicDust ? new Vector2(.5f, .36979166f)
            : waterColumn ? new Vector2(48f / 448f, .5f)
            : paleDown ? new Vector2(.15f, .5f)
            : dustWave ? new Vector2(.08f, .025f)
            : path.StartsWith(Root + "Sweep/", StringComparison.Ordinal)
            ? new Vector2(16f / 192f, 36f / 96f)
            : path.StartsWith(Root + "Wipe/", StringComparison.Ordinal)
            ? new Vector2(12f / 96f, 10f / 96f)
            : new Vector2(38f / 64f, 10f / 64f);
        importer.SetTextureSettings(settings);
    }
}
#endif
