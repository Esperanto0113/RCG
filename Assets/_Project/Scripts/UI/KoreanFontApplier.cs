using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// 역할: TextMeshPro 텍스트가 한글을 안정적으로 표시하도록 도트 한글 폰트를 적용합니다.
public class KoreanFontApplier : MonoBehaviour
{
    const string KoreanFontResourcePath = "Fonts/NeoDunggeunmo";

    public Font koreanFont;

    static TMP_FontAsset sharedFontAsset;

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

        // 도트 한글 폰트와 비트맵 재질을 함께 적용해 픽셀 모양을 유지한다.
        text.font = fontAsset;
        text.fontSharedMaterial = fontAsset.material;
        text.extraPadding = false;
        text.UpdateMeshPadding();
    }

    static TMP_FontAsset EnsureFontAsset(Font preferredFont)
    {
        // 폰트 에셋은 한 번만 만들고 여러 텍스트가 공유합니다.
        if (sharedFontAsset != null) return sharedFontAsset;
        sharedFontAsset = Resources.Load<TMP_FontAsset>("Fonts/NeoDunggeunmo Clean Pixel");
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
        foreach (Texture2D atlas in sharedFontAsset.atlasTextures) atlas.filterMode = FilterMode.Point;
        return sharedFontAsset;
    }
}
