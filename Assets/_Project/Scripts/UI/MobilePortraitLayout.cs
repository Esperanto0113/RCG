using UnityEngine;
using UnityEngine.UI;

// Shared canvas scaling and mobile orientation. PixelWorkshopUI owns the game layout.
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasScaler))]
public class MobilePortraitLayout : MonoBehaviour
{
    [SerializeField] Vector2 referenceResolution = new Vector2(1080f, 1920f);
    RectTransform startButton;
    Rect lastSafeArea;
    Vector2Int lastScreenSize;

    void Awake()
    {
        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;
        startButton = transform.Find("Start") as RectTransform;
#if UNITY_ANDROID || UNITY_IOS
        Screen.autorotateToPortrait = true;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = false;
        Screen.autorotateToLandscapeRight = false;
        Screen.orientation = ScreenOrientation.Portrait;
#endif
        ApplyStartLayout();
    }

    void Update()
    {
        if (startButton != null && (Screen.safeArea != lastSafeArea ||
            lastScreenSize != new Vector2Int(Screen.width, Screen.height))) ApplyStartLayout();
    }

    void ApplyStartLayout()
    {
        if (startButton == null || Screen.width <= 0 || Screen.height <= 0) return;
        lastSafeArea = Screen.safeArea;
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        var anchor = new Vector2(lastSafeArea.center.x / Screen.width, lastSafeArea.yMin / Screen.height);
        startButton.anchorMin = startButton.anchorMax = anchor;
        startButton.pivot = new Vector2(.5f, 0f);
        startButton.anchoredPosition = new Vector2(0f, 180f);
        startButton.sizeDelta = new Vector2(480f, 120f);
        var label = startButton.GetComponentInChildren<TMPro.TMP_Text>();
        if (label != null)
        {
            KoreanFontApplier.Apply(label);
            label.fontSize = 40f;
        }
    }
}
