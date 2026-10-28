using UnityEditor;
using UnityEngine;

// Pet portraits preserve their generated alpha and crisp pixel-art sampling.
public sealed class PetSpriteAssetPostprocessor : AssetPostprocessor
{
    // Reimport existing assets when upgrading from the old 2048px atlas limit.
    public override uint GetVersion() => 1;
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/_Project/Resources/Pets/", System.StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = assetPath.EndsWith("evolution-sheet.png", System.StringComparison.Ordinal) ? TextureImporterType.Default : TextureImporterType.Sprite;
        importer.isReadable = assetPath.EndsWith("evolution-sheet.png", System.StringComparison.Ordinal);
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 128;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        // Apply platform limits after SetTextureSettings so legacy settings cannot restore 2048.
        int maxSize = assetPath.Contains("/Animation/") ? 4096 : 2048;
        importer.maxTextureSize = maxSize;
        var platform = importer.GetDefaultPlatformTextureSettings();
        platform.maxTextureSize = maxSize;
        platform.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SetPlatformTextureSettings(platform);
        if (assetPath.Contains("/Animation/"))
            foreach (string target in new[] { "Standalone", "Android", "iPhone", "WebGL" })
            {
                var overridden = importer.GetPlatformTextureSettings(target);
                if (!overridden.overridden) continue;
                overridden.maxTextureSize = maxSize;
                importer.SetPlatformTextureSettings(overridden);
            }
    }
}
