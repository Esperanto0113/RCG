#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public sealed class FormalCleanerAssetPostprocessor : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/_Project/Resources/Characters/FormalCleaner/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 224;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        bool fullCanvas = assetPath.Contains("/skills/") || assetPath.Contains("/basicAttack/");
        importer.maxTextureSize = fullCanvas ? 1024 : 512;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        // Approved GIF frames are 256x288, with feet at (128,262).
        // Preserve the existing world foot baseline (-23/48).
        settings.spritePivot = fullCanvas
            ? new Vector2(.5f, (82f + -CleanerSpriteAnimator.FootBaseline * 224f) / 512f)
            : new Vector2(.5f, (26f + -CleanerSpriteAnimator.FootBaseline * 224f) / 288f);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
    }
}
#endif
