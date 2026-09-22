using UnityEditor;
using UnityEngine;

public sealed class ChapterArtAssetPostprocessor : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/_Project/Resources/ChapterArt/", System.StringComparison.Ordinal)) return;
        bool monster = assetPath.Contains("/Monsters/");
        bool animation = assetPath.Contains("/Animations/");
        var importer = (TextureImporter)assetImporter;
        importer.textureType = monster ? TextureImporterType.Sprite : TextureImporterType.Default;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 128f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = monster || animation;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = (monster || animation) ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        importer.maxTextureSize = monster ? 512 : 4096;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.Tight;
        settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        importer.SetTextureSettings(settings);
    }
}
