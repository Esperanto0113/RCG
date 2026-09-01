using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 역할: 9:16 세로 화면과 기기 안전 영역에 맞춰 공통 HUD와 메뉴 창을 배치합니다.
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasScaler))]
public class MobilePortraitLayout : MonoBehaviour
{
    [Header("세로 화면 기준")]
    [SerializeField] Vector2 referenceResolution = new Vector2(1080f, 1920f);
    [SerializeField] float horizontalMargin = 24f;
    [SerializeField] float bottomNavigationHeight = 150f;
    [SerializeField] float windowHeight = 720f;
    [SerializeField] float windowGap = 12f;

    CanvasScaler canvasScaler;
    RectTransform canvasRect;
    RectTransform menuBar;
    RectTransform mainInfoBackground;
    RectTransform topHud;
    RectTransform progressBars;
    RectTransform settingsButton;
    RectTransform startButton;

    Rect lastSafeArea;
    Vector2Int lastScreenSize;
    bool applyingLayout;

    void Awake()
    {
        ConfigureCanvasScaler();
        CacheRects();
        LockMobileOrientation();
        ApplyLayout();
    }

    void Start()
    {
        Canvas.ForceUpdateCanvases();
        ApplyLayout();
    }

    void Update()
    {
        Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
        if (screenSize == lastScreenSize && Screen.safeArea == lastSafeArea) return;

        ApplyLayout();
    }

    void OnRectTransformDimensionsChange()
    {
        if (isActiveAndEnabled && !applyingLayout)
            ApplyLayout();
    }

    void ConfigureCanvasScaler()
    {
        canvasScaler = GetComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = referenceResolution;
        canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        // 세로가 긴 기기에서도 UI 폭이 줄지 않도록 가로 폭을 기준으로 스케일합니다.
        canvasScaler.matchWidthOrHeight = 0f;
    }

    void CacheRects()
    {
        canvasRect = transform as RectTransform;
        menuBar = FindRect(transform, "MenuBar");
        mainInfoBackground = FindRect(transform, "Main_Info_Background");
        topHud = FindRect(transform, "UpsideMenuBar");
        progressBars = FindRect(transform, "ProgressBars");
        settingsButton = FindRect(transform, "SettingsButton");
        startButton = FindRect(transform, "Start");
    }

    void LockMobileOrientation()
    {
#if UNITY_ANDROID || UNITY_IOS
        Screen.autorotateToPortrait = true;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = false;
        Screen.autorotateToLandscapeRight = false;
        Screen.orientation = ScreenOrientation.Portrait;
#endif
    }

    void ApplyLayout()
    {
        if (canvasRect == null || Screen.width <= 0 || Screen.height <= 0) return;

        applyingLayout = true;
        Rect safeArea = Screen.safeArea;
        Vector2 safeMin = new Vector2(safeArea.xMin / Screen.width, safeArea.yMin / Screen.height);
        Vector2 safeMax = new Vector2(safeArea.xMax / Screen.width, safeArea.yMax / Screen.height);

        ApplyBottomLayout(safeMin, safeMax);
        ApplyTopLayout(safeMin, safeMax);
        ApplyStartLayout(safeMin, safeMax);

        lastSafeArea = safeArea;
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        applyingLayout = false;
    }

    void ApplyBottomLayout(Vector2 safeMin, Vector2 safeMax)
    {
        if (menuBar != null)
        {
            SetRect(menuBar,
                new Vector2(safeMin.x, safeMin.y), new Vector2(safeMax.x, safeMin.y),
                new Vector2(0.5f, 0f), Vector2.zero,
                new Vector2(-horizontalMargin * 2f, bottomNavigationHeight));

            ApplyWindow(FindRect(menuBar, "Player_Info"));
            ApplyWindow(FindRect(menuBar, "UPgrade"));
            ApplyWindow(FindRect(menuBar, "Item_Info"));
        }

        if (mainInfoBackground != null)
        {
            float totalHeight = bottomNavigationHeight + windowGap + windowHeight + windowGap;
            SetRect(mainInfoBackground,
                new Vector2(safeMin.x, safeMin.y), new Vector2(safeMax.x, safeMin.y),
                new Vector2(0.5f, 0f), Vector2.zero,
                new Vector2(-horizontalMargin, totalHeight));
        }
    }

    void ApplyWindow(RectTransform window)
    {
        if (window == null) return;

        SetRect(window,
            new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0.5f, 0f), new Vector2(0f, bottomNavigationHeight + windowGap),
            new Vector2(-horizontalMargin, windowHeight));
    }

    void ApplyTopLayout(Vector2 safeMin, Vector2 safeMax)
    {
        if (topHud != null)
        {
            SetRect(topHud,
                new Vector2(safeMin.x, safeMax.y), new Vector2(safeMax.x, safeMax.y),
                new Vector2(0.5f, 1f), new Vector2(0f, 0f),
                new Vector2(-horizontalMargin * 2f, 108f));

            RectTransform hudBackground = FindRect(topHud, "UM_Bar");
            SetRect(hudBackground, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform goldGroup = FindRect(topHud, "Gold");
            if (goldGroup != null)
            {
                SetRect(goldGroup,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(420f, 72f));
                ApplyGoldLayout(goldGroup);
            }
        }

        if (progressBars != null)
        {
            float mainInfoBackgroundHeight = bottomNavigationHeight + windowGap + windowHeight + windowGap;
            SetRect(progressBars,
                // Main_Info_Background와 겹치지 않도록 그 상단 바로 위에 붙인다.
                new Vector2(safeMin.x, safeMin.y), new Vector2(safeMax.x, safeMin.y),
                new Vector2(0.5f, 0f), new Vector2(0f, mainInfoBackgroundHeight + 8f),
                new Vector2(-horizontalMargin * 2f, 112f));

            ApplyProgressBar(FindRect(progressBars, "HP_Bar"), -4f, "HP");
            ApplyProgressBar(FindRect(progressBars, "EXP_Bar"), -40f, "EXP");
            ApplyProgressBar(FindRect(progressBars, "CleanProgress_Bar"), -76f, "청소");
        }

        if (settingsButton != null)
        {
            SetRect(settingsButton,
                new Vector2(safeMax.x, safeMax.y), new Vector2(safeMax.x, safeMax.y),
                new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(80f, 80f));

            RectTransform gearIcon = FindRect(settingsButton, "Icon_Gear");
            SetRect(gearIcon,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 48f));
        }
    }

    void ApplyGoldLayout(RectTransform goldGroup)
    {
        RectTransform goldIcon = FindRect(goldGroup, "RawImage");
        SetRect(goldIcon,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(34f, 0f), new Vector2(56f, 56f));

        if (goldIcon != null && goldIcon.TryGetComponent(out Graphic iconGraphic))
            iconGraphic.raycastTarget = false;

        RectTransform goldTextRect = FindRect(goldGroup, "Player_Gold");
        SetRect(goldTextRect,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f), new Vector2(76f, 0f), new Vector2(310f, 60f));

        if (goldTextRect != null && goldTextRect.TryGetComponent(out TMP_Text goldText))
        {
            goldText.fontSize = 32f;
            goldText.alignment = TextAlignmentOptions.MidlineLeft;
            goldText.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }

    void ApplyProgressBar(RectTransform bar, float y, string labelText)
    {
        SetRect(bar,
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(-24f, 24f));

        EnsureProgressVisual(bar, labelText);
    }

    void EnsureProgressVisual(RectTransform bar, string labelText)
    {
        if (bar == null) return;

        RectTransform track = FindRect(bar, "TrackTint");
        if (track == null)
        {
            track = CreateRect("TrackTint", bar);
            Stretch(track, new Vector2(4f, 4f), new Vector2(-4f, -4f));

            Image trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = new Color(0.15f, 0.14f, 0.12f, 0.72f);
            trackImage.raycastTarget = false;
            track.SetAsFirstSibling();
        }

        RectTransform labelRect = FindRect(bar, "StatusLabel");
        if (labelRect == null)
        {
            labelRect = CreateRect("StatusLabel", bar);
            Stretch(labelRect, new Vector2(12f, 0f), new Vector2(-12f, 0f));

            TextMeshProUGUI label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            label.fontSize = 22f;
            label.fontStyle = FontStyles.Bold;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            KoreanFontApplier.Apply(label);
        }

        TMP_Text statusLabel = labelRect.GetComponent<TMP_Text>();
        if (statusLabel != null)
            statusLabel.text = labelText;
    }

    void ApplyStartLayout(Vector2 safeMin, Vector2 safeMax)
    {
        if (startButton == null) return;

        float centerX = (safeMin.x + safeMax.x) * 0.5f;
        SetRect(startButton,
            new Vector2(centerX, safeMin.y), new Vector2(centerX, safeMin.y),
            new Vector2(0.5f, 0f), new Vector2(0f, 180f), new Vector2(480f, 120f));

        TMP_Text label = startButton.GetComponentInChildren<TMP_Text>();
        if (label != null)
            label.fontSize = 40f;
    }

    RectTransform FindRect(Transform parent, string objectName)
    {
        if (parent == null) return null;

        Transform child = parent.Find(objectName);
        return child as RectTransform;
    }

    RectTransform CreateRect(string objectName, Transform parent)
    {
        GameObject child = new GameObject(objectName, typeof(RectTransform));
        child.layer = parent.gameObject.layer;

        RectTransform rect = child.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
    {
        if (rect == null) return;

        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
    }
}
