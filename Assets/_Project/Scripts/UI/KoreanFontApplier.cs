using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// 역할: TextMeshPro 텍스트가 한글을 안정적으로 표시하도록 도트 한글 폰트를 적용합니다.
public class KoreanFontApplier : MonoBehaviour
{
    const string KoreanFontResourcePath = "Fonts/NeoDunggeunmo";

    public Font koreanFont;

    static TMP_FontAsset sharedFontAsset;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRuntimeFont()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
        sharedFontAsset = null;
    }

    static void OnTextChanged(Object changed)
    {
        if (changed is TMP_Text text && text.font == sharedFontAsset)
            ApplyBitmapFiltering();
    }

    static void ApplyBitmapFiltering()
    {
        if (sharedFontAsset == null) return;
        // TMP creates additional dynamic atlas textures with Bilinear filtering.
        // Keep new pages as crisp as the first page when more Korean glyphs appear.
        foreach (Texture2D atlas in sharedFontAsset.atlasTextures)
            if (atlas != null && atlas.filterMode != FilterMode.Point) atlas.filterMode = FilterMode.Point;
    }

    void Awake()
    {
        EnsureFontAsset(koreanFont);
    }

    void Start()
    {
        ApplyToChildren();
    }

    public void ApplyToChildren()
    {
        // 이 오브젝트 아래의 모든 TMP 텍스트에 같은 한글 폰트를 입힙니다.
        EnsureFontAsset(koreanFont);

        foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
        {
            Apply(text);
        }
    }

    public static void Apply(TMP_Text text)
    {
        if (text == null) return;

        TMP_FontAsset fontAsset = EnsureFontAsset(null);
        if (fontAsset == null) return;
        ApplyBitmapFiltering();

        // 도트 한글 폰트와 비트맵 재질을 함께 적용해 픽셀 모양을 유지한다.
        text.font = fontAsset;
        text.fontSharedMaterial = fontAsset.material;
        text.extraPadding = false;
        text.UpdateMeshPadding();
    }

    static TMP_FontAsset EnsureFontAsset(Font preferredFont)
    {
        // Share a fresh runtime atlas across scenes, not an imported dynamic atlas
        // that the Editor may clear/reimport while entering or leaving Play mode.
        if (sharedFontAsset != null) return sharedFontAsset;

        Font sourceFont = Resources.Load<Font>(KoreanFontResourcePath);
        if (sourceFont == null) sourceFont = preferredFont;

        if (sourceFont == null)
            return null;

        sharedFontAsset = TMP_FontAsset.CreateFontAsset(
            sourceFont,
            16,
            8,
            GlyphRenderMode.RASTER_HINTED,
            2048,
            2048,
            AtlasPopulationMode.Dynamic,
            true);

        sharedFontAsset.name = "NeoDunggeunmo Clean Pixel";
        ApplyBitmapFiltering();
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
        return sharedFontAsset;
    }
}
