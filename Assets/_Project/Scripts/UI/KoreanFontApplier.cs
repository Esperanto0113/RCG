using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// 역할: TextMeshPro 텍스트가 한글을 안정적으로 표시하도록 동적 한글 폰트를 적용합니다.
public class KoreanFontApplier : MonoBehaviour
{
    const string KoreanFontResourcePath = "Fonts/NotoSansCJKkr-Regular";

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

        // 모든 TMP 텍스트가 한글 글리프를 가진 동적 폰트를 쓰게 한다.
        text.font = fontAsset;
    }

    static TMP_FontAsset EnsureFontAsset(Font preferredFont)
    {
        // 폰트 에셋은 한 번만 만들고 여러 텍스트가 공유합니다.
        if (sharedFontAsset != null) return sharedFontAsset;

        Font sourceFont = preferredFont != null
            ? preferredFont
            : Resources.Load<Font>(KoreanFontResourcePath);

        if (sourceFont == null)
            return null;

        sharedFontAsset = TMP_FontAsset.CreateFontAsset(
            sourceFont,
            90,
            9,
            GlyphRenderMode.SDFAA,
            2048,
            2048,
            AtlasPopulationMode.Dynamic,
            true);

        sharedFontAsset.name = "NotoSansCJKkr Dynamic SDF";
        return sharedFontAsset;
    }
}
