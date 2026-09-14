#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

// Cleaner 리소스가 캔버스 크기와 무관하게 같은 픽셀 비율로 표시되도록 임포트를 고정합니다.
public sealed class CleanerSpriteAssetPostprocessor : AssetPostprocessor
{
    const string CleanerResourceRoot = "Assets/_Project/Resources/Characters/Cleaner/";

    void OnPreprocessTexture()
    {
        string normalizedPath = assetPath.Replace('\\', '/');
        if (!normalizedPath.StartsWith(CleanerResourceRoot, StringComparison.Ordinal))
        {
            return;
        }

        TextureImporter importer = (TextureImporter)assetImporter;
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
        importer.maxTextureSize = 128;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        bool skillFrame = normalizedPath.StartsWith(CleanerResourceRoot + "skills/", StringComparison.Ordinal);
        settings.spriteAlignment = (int)(skillFrame ? SpriteAlignment.Custom : SpriteAlignment.Center);
        // 스킬 발 기준 y=58을 기존 48px 대기의 y=47과 같은 높이에 맞춥니다.
        // 소스의 발 피벗을 그대로 쓰면 스킬 때 캐릭터가 위로 튀므로 기존 중심 원점을 유지합니다.
        settings.spritePivot = skillFrame ? new Vector2(27f / 68f, 33f / 68f) : new Vector2(0.5f, 0.5f);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
    }
}
#endif
