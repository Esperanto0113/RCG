using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Shared window shell for menu content, without adding gameplay behavior.
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
[DefaultExecutionOrder(210)]
public class ContentPopupUI : MonoBehaviour
{
    Sprite panelSprite;
    Sprite closeIcon;
    Sprite buttonSprite;
    Sprite pressedButtonSprite;

    [Header("안전 영역 대비 팝업 크기")]
    [SerializeField, Range(0.5f, 0.96f)] float widthFraction = 0.9f;
    [SerializeField, Range(0.5f, 0.96f)] float heightFraction = 0.9f;

    RectTransform root;
    RectTransform overlay;
    RectTransform panel;
    TMP_Text titleLabel;
    RectTransform placeholder;
    Button closeButton;
    Canvas parentCanvas;
    GameObject previousSelection;
    Vector2 maximumSize;

    public bool IsOpen => overlay != null && overlay.gameObject.activeSelf;
    public RectTransform ContentRoot { get; private set; }

    public void Open(string title)
    {
        Open(title, Vector2.zero);
    }

    // Compact content windows may cap their size; regular content keeps the configured fractions.
    public void Open(string title, Vector2 maximumSize)
    {
        if (!BuildIfNeeded()) return;
        this.maximumSize = maximumSize;

        if (!IsOpen)
            previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        GetComponent<ContentMenuUI>()?.Close();
        titleLabel.text = title;
        ShowContent(null);
        overlay.gameObject.SetActive(true);
        ApplyLayout();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
    }

    // Custom pages must be direct children of ContentRoot. Generic windows retain their placeholder.
    public void ShowContent(RectTransform page)
    {
        if (ContentRoot == null || (page != null && page.parent != ContentRoot)) return;
        for (int i = 0; i < ContentRoot.childCount; i++)
        {
            Transform child = ContentRoot.GetChild(i);
            child.gameObject.SetActive(child == (page != null ? page : placeholder));
        }
    }

    public void Close()
    {
        if (!IsOpen) return;
        overlay.gameObject.SetActive(false);

        if (EventSystem.current != null)
        {
            bool canRestore = previousSelection != null && previousSelection.activeInHierarchy;
            if (canRestore && previousSelection.TryGetComponent(out Selectable selectable))
                canRestore = selectable.IsInteractable();
            EventSystem.current.SetSelectedGameObject(canRestore ? previousSelection : null);
        }
        previousSelection = null;
    }

    void OnDisable()
    {
        Close();
    }

    void LateUpdate()
    {
        if (!IsOpen) return;
        ApplyLayout();
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape)) Close();
#endif
    }

    bool BuildIfNeeded()
    {
        if (overlay != null) return true;
        root = (RectTransform)transform;
        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas == null) return false;

        panelSprite = PixelWorkshopTheme.Sprite("frame-paper");
        buttonSprite = PixelWorkshopTheme.Sprite("frame-paper");
        pressedButtonSprite = PixelWorkshopTheme.Sprite("frame-green");
        closeIcon = PixelWorkshopTheme.Sprite("close");
        overlay = CreateRect("ContentPopupOverlay", root);
        Stretch(overlay, Vector2.zero, Vector2.zero);
        Image shade = overlay.gameObject.AddComponent<Image>();
        shade.color = new Color(0f, 0f, 0f, 0.58f);
        shade.raycastTarget = true;

        // The modal owns pointer hits even over the HUD and stage-transition fade.
        Canvas modalCanvas = overlay.gameObject.AddComponent<Canvas>();
        modalCanvas.overrideSorting = true;
        modalCanvas.sortingLayerID = parentCanvas.rootCanvas.sortingLayerID;
        modalCanvas.sortingOrder = parentCanvas.rootCanvas.sortingOrder + 20;
        overlay.gameObject.AddComponent<GraphicRaycaster>();

        panel = CreateRect("PopupPanel", overlay);
        Image background = panel.gameObject.AddComponent<Image>();
        background.sprite = panelSprite;
        background.type = panelSprite != null ? Image.Type.Sliced : Image.Type.Simple;
        background.color = Color.white;
        background.pixelsPerUnitMultiplier = 2f / 3f;
        background.raycastTarget = true;

        titleLabel = CreateText("Title", panel, "", 48f);
        titleLabel.fontStyle = FontStyles.Normal;
        titleLabel.alignment = TextAlignmentOptions.MidlineLeft;
        titleLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
        titleLabel.rectTransform.anchorMax = Vector2.one;
        titleLabel.rectTransform.pivot = new Vector2(0f, 1f);
        titleLabel.rectTransform.anchoredPosition = new Vector2(32f, -16f);
        titleLabel.rectTransform.sizeDelta = new Vector2(-196f, 132f);

        RectTransform closeRect = CreateRect("CloseButton", panel);
        closeRect.anchorMin = closeRect.anchorMax = Vector2.one;
        closeRect.pivot = Vector2.one;
        closeRect.anchoredPosition = new Vector2(-16f, -16f);
        closeRect.sizeDelta = new Vector2(132f, 132f);
        Image closeBackground = closeRect.gameObject.AddComponent<Image>();
        closeBackground.sprite = buttonSprite;
        closeBackground.type = buttonSprite != null ? Image.Type.Sliced : Image.Type.Simple;
        closeBackground.color = Color.white;
        closeBackground.pixelsPerUnitMultiplier = 2f / 3f;
        closeButton = closeRect.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = closeBackground;
        closeButton.onClick.AddListener(Close);
        closeButton.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = closeButton,
            selectOnDown = closeButton,
            selectOnLeft = closeButton,
            selectOnRight = closeButton
        };
        if (pressedButtonSprite != null)
        {
            closeButton.transition = Selectable.Transition.SpriteSwap;
            closeButton.spriteState = new SpriteState
            {
                highlightedSprite = buttonSprite,
                pressedSprite = pressedButtonSprite,
                selectedSprite = buttonSprite
            };
        }

        RectTransform iconRect = CreateRect("CloseIcon", closeRect);
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(64f, 64f);
        Image icon = iconRect.gameObject.AddComponent<Image>();
        icon.sprite = closeIcon;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        RectTransform divider = CreateRect("HeaderDivider", panel);
        divider.anchorMin = new Vector2(0f, 1f);
        divider.anchorMax = Vector2.one;
        divider.anchoredPosition = new Vector2(0f, -158f);
        divider.sizeDelta = new Vector2(-48f, 6f);
        Image line = divider.gameObject.AddComponent<Image>();
        line.color = PixelWorkshopTheme.Shade;
        line.raycastTarget = false;

        ContentRoot = CreateRect("Content", panel);
        Stretch(ContentRoot, new Vector2(32f, 32f), new Vector2(-32f, -178f));
        TMP_Text placeholderLabel = CreateText("Placeholder", ContentRoot, "준비 중", 48f);
        placeholder = placeholderLabel.rectTransform;
        Stretch(placeholder, Vector2.zero, Vector2.zero);
        placeholderLabel.color = PixelWorkshopTheme.Muted;

        overlay.gameObject.SetActive(false);
        return true;
    }

    void ApplyLayout()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return;
        Camera camera = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : parentCanvas.worldCamera;
        Rect safe = Screen.safeArea;
        Vector2 min = root.rect.min + Vector2.Scale(root.rect.size, new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height));
        Vector2 max = root.rect.min + Vector2.Scale(root.rect.size, new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height));
        min = Vector2.Max(min, root.rect.min);
        max = Vector2.Max(min, Vector2.Min(max, root.rect.max));

        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        Vector2 position = (min + max) * 0.5f - root.rect.center;
        Vector2 size = Vector2.Scale(max - min, new Vector2(Mathf.Clamp(widthFraction, 0.5f, 0.96f), Mathf.Clamp(heightFraction, 0.5f, 0.96f)));
        if (maximumSize.x > 0) size.x = Mathf.Min(size.x, maximumSize.x);
        if (maximumSize.y > 0) size.y = Mathf.Min(size.y, maximumSize.y);
        if (panel.anchoredPosition != position) panel.anchoredPosition = position;
        if (panel.sizeDelta != size) panel.sizeDelta = size;
    }

    static RectTransform CreateRect(string name, Transform parent)
    {
        var child = new GameObject(name, typeof(RectTransform));
        child.layer = parent.gameObject.layer;
        var rect = (RectTransform)child.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    static TMP_Text CreateText(string name, Transform parent, string value, float size)
    {
        TMP_Text text = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        KoreanFontApplier.Apply(text);
        text.text = value;
        text.fontSize = size;
        text.color = PixelWorkshopTheme.Ink;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        return text;
    }

    static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }
}
