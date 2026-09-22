using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class PixelWorkshopFontAsset
{
    public static void Ensure()
    {
        const string path = "Assets/_Project/Resources/Fonts/NeoDunggeunmo Clean Pixel.asset";
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) != null) return;
        var source = Resources.Load<Font>("Fonts/NeoDunggeunmo");
        var font = TMP_FontAsset.CreateFontAsset(source, 16, 8, GlyphRenderMode.RASTER_HINTED, 2048, 2048, AtlasPopulationMode.Dynamic, true);
        font.name = "NeoDunggeunmo Clean Pixel";
        font.atlasTexture.filterMode = FilterMode.Point;
        AssetDatabase.CreateAsset(font, path);
        AssetDatabase.AddObjectToAsset(font.material, font);
        AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
        EditorUtility.SetDirty(font.atlasTexture);
        EditorUtility.SetDirty(font.material);
        EditorUtility.SetDirty(font); AssetDatabase.SaveAssets();
    }
}
