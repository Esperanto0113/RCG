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
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        // 기본 모션도 스킬과 같은 68px 셀 및 원점을 사용합니다.
        // 배포용 발 피벗(27, 10)이 아닌 기존 월드 위치 보정 피벗을 유지합니다.
        settings.spritePivot = new Vector2(27f / 68f, 33f / 68f);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
    }
}
#endif
