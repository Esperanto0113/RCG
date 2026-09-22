using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PixelWorkshopTheme;

// UI time is independent of combat speed. A new encounter replaces an unfinished reveal.
public sealed class ChapterTitleReveal : MonoBehaviour
{
    public const float RevealDuration = .45f;
    public const float HoldDuration = 3f;
    public const float DismissDuration = .45f;
    public const float NumberRevealDuration = .4f;
    public const float Width = 216f;
    public const float Height = 56f;
    public RectTransform Content { get; private set; }
    RectTransform window, titleVisuals;
    CanvasGroup visibility, numberVisibility;
    TMP_Text stageNumber;
    readonly Image[] edges = new Image[2];
    readonly Image[] sparks = new Image[12];
    float startedAt;
    int variation;
    bool playing;

    public void Initialize()
    {
        titleVisuals = Rect("TitleVisuals", transform);
        Stretch(titleVisuals);
        visibility = titleVisuals.gameObject.AddComponent<CanvasGroup>();
        visibility.blocksRaycasts = visibility.interactable = false;
        visibility.alpha = 0;
        window = Rect("RevealWindow", titleVisuals);
        window.anchorMin = window.anchorMax = window.pivot = new Vector2(.5f, .5f);
        window.anchoredPosition = Vector2.zero;
        window.sizeDelta = new Vector2(0, Height);
        window.gameObject.AddComponent<RectMask2D>();
        Content = Rect("TitleContent", window);
        Content.anchorMin = Content.anchorMax = Content.pivot = new Vector2(.5f, .5f);
        Content.anchoredPosition = Vector2.zero;
        Content.sizeDelta = new Vector2(Width, Height);
        for (int i = 0; i < edges.Length; i++) edges[i] = Effect("RevealEdge" + i);
        for (int i = 0; i < sparks.Length; i++) sparks[i] = Effect("StageSpark" + i);
        stageNumber = Text("PersistentStageNumber", transform, "", 20, 0, 14, Width, 28,
            TextAlignmentOptions.Center);
        stageNumber.color = PixelWorkshopTheme.Light;
        var shadow = stageNumber.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(.025f, .035f, .045f, .9f);
        shadow.effectDistance = new Vector2(1, -1);
        numberVisibility = stageNumber.gameObject.AddComponent<CanvasGroup>();
        numberVisibility.blocksRaycasts = numberVisibility.interactable = false;
        numberVisibility.alpha = 0;
    }

    Image Effect(string name)
    {
        var image = Rect(name, titleVisuals).gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    public void Present(int chapter, int stage, EncounterMode mode)
    {
        stageNumber.text = $"{chapter}-{stage:000}";
        variation = stage % 7;
        Color tint = Color.Lerp(ChapterCatalog.Tint(chapter),
            Color.HSVToRGB((stage * .037f) % 1f, .35f, 1), .35f);
        if (mode == EncounterMode.ChapterBoss) tint = new Color(1, .64f, .3f);
        if (mode == EncounterMode.Promotion) tint = new Color(.7f, .8f, 1);
        foreach (var edge in edges) edge.color = tint;
        foreach (var spark in sparks) spark.color = tint;
        startedAt = Time.unscaledTime;
        playing = true;
        ApplyElapsed(0);
    }

    void Update()
    {
        if (playing) ApplyElapsed(Time.unscaledTime - startedAt);
    }

    void ApplyElapsed(float elapsed)
    {
        if (elapsed >= RevealDuration + HoldDuration + DismissDuration)
        {
            visibility.alpha = 0;
            float numberPhase = Mathf.Clamp01((elapsed - RevealDuration - HoldDuration - DismissDuration) / NumberRevealDuration);
            float eased = Mathf.SmoothStep(0, 1, numberPhase);
            numberVisibility.alpha = eased;
            Box(stageNumber.rectTransform, 0, 14 + 5 * (1 - eased), Width, 28);
            if (numberPhase >= 1) playing = false;
            return;
        }
        numberVisibility.alpha = 0;
        bool entering = elapsed < RevealDuration;
        bool leaving = elapsed >= RevealDuration + HoldDuration;
        float phase = entering ? Mathf.Clamp01(elapsed / RevealDuration) :
            leaving ? Mathf.Clamp01((elapsed - RevealDuration - HoldDuration) / DismissDuration) : 1;
        float spread = entering ? 1 - Mathf.Pow(1 - phase, 3) : leaving ? 1 - phase * phase : 1;
        visibility.alpha = leaving ? 1 - phase : 1;
        window.sizeDelta = new Vector2(Width * spread, Height);
        for (int i = 0; i < edges.Length; i++)
        {
            edges[i].enabled = entering || leaving;
            Box(edges[i].rectTransform, Width / 2 + (i == 0 ? -1 : 1) * Width / 2 * spread - 1,
                0, 2, Height);
        }
        for (int i = 0; i < sparks.Length; i++)
        {
            var spark = sparks[i];
            spark.enabled = entering || leaving;
            float offset = 4 + ((i * 7 + variation * 3) % 19);
            float side = i % 2 == 0 ? -1 : 1;
            float x = Width / 2 + side * (Width / 2 * spread + offset * phase);
            float y = 5 + ((i * 13 + variation * 5) % 46) + (leaving ? -10 : 6) * phase;
            Box(spark.rectTransform, x, y, i % 3 == 0 ? 3 : 2, 2);
            var color = spark.color; color.a = Mathf.Sin(phase * Mathf.PI); spark.color = color;
        }
    }
}
