using UnityEditor;
using UnityEngine;

// Keep the approved grid exact: no smoothing, mipmaps, or lossy compression.
public sealed class PixelWorkshopAssetPostprocessor : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/UI/PixelWorkshop/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureShape = TextureImporterShape.Texture2D;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.spriteBorder = assetPath.Contains("px-frame-") ? new Vector4(8, 8, 8, 8) : Vector4.zero;
    }
}
