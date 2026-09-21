using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class PixelWorkshopFontAsset
{
    public static void Ensure()
    {
        const string path = "Assets/_Project/Resources/Fonts/NeoDunggeunmo Pixel.asset";
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) != null) return;
        var source = Resources.Load<Font>("Fonts/NeoDunggeunmo");
        var font = TMP_FontAsset.CreateFontAsset(source, 16, 1, GlyphRenderMode.RASTER_HINTED, 2048, 2048, AtlasPopulationMode.Dynamic, true);
        font.name = "NeoDunggeunmo Pixel";
        font.atlasTexture.filterMode = FilterMode.Point;
        AssetDatabase.CreateAsset(font, path);
        AssetDatabase.AddObjectToAsset(font.material, font);
        AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
        font.TryAddCharacters("상태강화장비스킬청소부의기록작업대메뉴추가콘텐츠던전설정공격력체최속도포인트골드0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz ./%+-:");
        EditorUtility.SetDirty(font); AssetDatabase.SaveAssets();
    }
}
