using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Owns the expandable menu and keeps it inside the space between the existing HUDs.
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
[DefaultExecutionOrder(200)]
public class ContentMenuUI : MonoBehaviour
{
    [Serializable]
    public class ContentEntry
    {
        [Tooltip("콘텐츠를 구분하는 고유 ID입니다.")]
        public string id;
        public string displayName;
        public Sprite icon;
        public bool visible = true;
        public bool unlocked = true;
        [Tooltip("콘텐츠 창을 여는 동작을 연결합니다. 기존 정보/강화/장비는 등록하지 않습니다.")]
        public UnityEvent onOpen = new UnityEvent();
    }

    [Header("추가 콘텐츠")]
    [SerializeField] List<ContentEntry> contents = new List<ContentEntry>();

    [Header("UI 에셋")]
    [SerializeField] Sprite menuIcon;
    [SerializeField] Sprite closeIcon;
    [SerializeField] Sprite buttonSprite;
    [SerializeField] Sprite pressedButtonSprite;
    [SerializeField] Sprite panelSprite;

    [Header("배치 기준 (비어 있으면 Canvas에서 찾습니다)")]
    [SerializeField] RectTransform topHud;
    [SerializeField] RectTransform progressBars;
    [SerializeField] RectTransform bottomPanel;

    [Header("크기 및 간격")]
    [SerializeField, Min(64f)] float buttonSize = 96f;
    [SerializeField, Min(220f)] float drawerWidth = 284f;
    [SerializeField, Min(220f)] float maxDrawerHeight = 680f;
    [SerializeField, Min(0f)] float edgeMargin = 20f;
    [SerializeField, Min(0f)] float gap = 12f;

    const float HeaderHeight = 64f;
    const float FooterHeight = 64f;
    const float RowHeight = 148f;
    const float EmptyHeight = 164f;

    readonly Vector3[] corners = new Vector3[4];
    RectTransform root;
    RectTransform shell;
    RectTransform drawer;
    RectTransform viewport;
    RectTransform list;
    RectTransform emptyState;
    ScrollRect scroll;
    Scrollbar scrollbar;
    Button toggleButton;
    Button closeButton;
    Canvas canvas;
    int visibleCount;
    bool refreshPending;
    GameObject lastSelected;

    public bool IsOpen { get; private set; }

    void OnEnable()
    {
        root = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        ResolveLayoutReferences();
        BuildIfNeeded();
        RefreshContents();
        Close();
    }

    void OnDisable()
    {
        Close();
    }

    void OnValidate()
    {
        refreshPending = true;
    }

    void LateUpdate()
    {
        if (shell == null) return;
        if (refreshPending) RefreshContents();
        ApplyLayout();
        HandleDismissInput();
        RevealSelectedRow();
    }

    public void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    public void Open()
    {
        if (drawer == null) return;
        if (refreshPending) RefreshContents();
        ApplyLayout();
        if (!shell.gameObject.activeSelf || !toggleButton.interactable) return;

        IsOpen = true;
        drawer.gameObject.SetActive(true);
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1f;
        SetNavigation(true);
    }

    public void Close()
    {
        IsOpen = false;
        if (drawer == null) return;

        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (selected != null && selected.transform.IsChildOf(drawer))
            EventSystem.current.SetSelectedGameObject(isActiveAndEnabled ? toggleButton.gameObject : null);

        drawer.gameObject.SetActive(false);
        scroll.StopMovement();
        SetNavigation(false);
    }

    public void RegisterContent(ContentEntry entry)
    {
        if (entry == null || string.IsNullOrWhiteSpace(entry.id))
            throw new ArgumentException("A content entry needs a non-empty id.", nameof(entry));

        int index = contents.FindIndex(item => item != null && item.id == entry.id);
        if (index >= 0) contents[index] = entry;
        else contents.Add(entry);
        refreshPending = true;
    }

    public bool RemoveContent(string id)
    {
        bool removed = contents.RemoveAll(item => item != null && item.id == id) > 0;
        refreshPending |= removed;
        return removed;
    }

    public void SetContentUnlocked(string id, bool unlocked)
    {
        ContentEntry entry = contents.Find(item => item != null && item.id == id);
        if (entry == null) return;
        entry.unlocked = unlocked;
        refreshPending = true;
    }

    public void RefreshContents()
    {
        if (list == null) return;
        refreshPending = false;

        // Deactivate immediately so deferred destruction cannot leave duplicate clickable rows.
        for (int i = list.childCount - 1; i >= 0; i--)
        {
            GameObject child = list.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }

        visibleCount = 0;
        foreach (ContentEntry entry in contents)
        {
            if (entry == null || !entry.visible || string.IsNullOrWhiteSpace(entry.displayName)) continue;
            BuildRow(entry, visibleCount++);
        }

        list.sizeDelta = new Vector2(0f, visibleCount * RowHeight);
        emptyState.gameObject.SetActive(visibleCount == 0);
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1f;
        SetNavigation(IsOpen);
        ApplyLayout();
    }

    void ResolveLayoutReferences()
    {
        Transform parent = canvas.transform;
        if (topHud == null) topHud = parent.Find("UpsideMenuBar") as RectTransform;
        if (progressBars == null) progressBars = parent.Find("ProgressBars") as RectTransform;
        if (bottomPanel == null) bottomPanel = parent.Find("Main_Info_Background") as RectTransform;
    }

    void BuildIfNeeded()
    {
        if (shell != null) return;

        Stretch(root, Vector2.zero, Vector2.zero);
        shell = CreateRect("MenuRoot", root);
        Stretch(shell, Vector2.zero, Vector2.zero);

        toggleButton = CreateButton("MenuButton", shell, buttonSprite);
        toggleButton.onClick.AddListener(Toggle);
        ApplyButtonStyle(toggleButton);
        RectTransform icon = CreateImage("MenuIcon", toggleButton.transform, menuIcon, Color.white).rectTransform;
        Center(icon, new Vector2(52f, 52f), Vector2.zero);

        drawer = CreateImage("ContentDrawer", shell, panelSprite, new Color(0.72f, 0.88f, 1f)).rectTransform;
        drawer.GetComponent<Image>().raycastTarget = true;
        TMP_Text title = CreateText("Title", drawer, "메뉴", 30f);
        PlaceTop(title.rectTransform, 12f, 8f, -24f, 48f);

        viewport = CreateRect("Viewport", drawer);
        Stretch(viewport, new Vector2(12f, FooterHeight), new Vector2(-22f, -HeaderHeight));
        viewport.gameObject.AddComponent<RectMask2D>();
        Image scrollSurface = viewport.gameObject.AddComponent<Image>();
        scrollSurface.color = Color.clear;
        scrollSurface.raycastTarget = true;

        list = CreateRect("Content", viewport);
        PlaceTop(list, 0f, 0f, 0f, 0f);

        scroll = drawer.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = list;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
        scroll.decelerationRate = 0.12f;

        RectTransform track = CreateImage("Scrollbar", drawer, null, new Color(0f, 0f, 0f, 0.16f)).rectTransform;
        track.anchorMin = new Vector2(1f, 0f);
        track.anchorMax = Vector2.one;
        track.pivot = new Vector2(1f, 0.5f);
        track.offsetMin = new Vector2(-14f, FooterHeight + 4f);
        track.offsetMax = new Vector2(-8f, -HeaderHeight - 4f);
        RectTransform handle = CreateImage("Handle", track, null, new Color(0.83f, 0.92f, 1f, 0.8f)).rectTransform;
        Stretch(handle, Vector2.zero, Vector2.zero);
        scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handle.GetComponent<Image>();
        track.GetComponent<Image>().raycastTarget = true;
        handle.GetComponent<Image>().raycastTarget = true;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

        emptyState = CreateRect("EmptyState", viewport);
        Stretch(emptyState, Vector2.zero, Vector2.zero);
        RectTransform emptyIcon = CreateImage("Icon", emptyState, menuIcon, new Color(1f, 1f, 1f, 0.32f)).rectTransform;
        Center(emptyIcon, new Vector2(44f, 44f), new Vector2(0f, 26f));
        TMP_Text emptyLabel = CreateText("Label", emptyState, "콘텐츠 준비 중", 26f);
        Center(emptyLabel.rectTransform, new Vector2(220f, 44f), new Vector2(0f, -32f));

        closeButton = CreateButton("CloseButton", drawer, null);
        closeButton.onClick.AddListener(Close);
        closeButton.GetComponent<Image>().color = Color.clear;
        RectTransform closeRect = (RectTransform)closeButton.transform;
        closeRect.anchorMin = Vector2.zero;
        closeRect.anchorMax = new Vector2(1f, 0f);
        closeRect.pivot = new Vector2(0.5f, 0f);
        closeRect.anchoredPosition = new Vector2(0f, 6f);
        closeRect.sizeDelta = new Vector2(-24f, FooterHeight - 10f);
        RectTransform closeImage = CreateImage("CloseIcon", closeRect, closeIcon, Color.white).rectTransform;
        Center(closeImage, new Vector2(28f, 28f), Vector2.zero);

        drawer.gameObject.SetActive(false);
    }

    void BuildRow(ContentEntry entry, int index)
    {
        Button button = CreateButton("Content_" + entry.id, list, null);
        PlaceTop((RectTransform)button.transform, 0f, index * RowHeight, 0f, RowHeight);
        button.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.035f);
        // Runtime listeners are also supported; an unlocked entry may be wired from code.
        button.interactable = entry.unlocked;
        button.onClick.AddListener(() =>
        {
            if (!entry.visible || !entry.unlocked) return;
            Close();
            entry.onOpen?.Invoke();
        });

        Color color = entry.unlocked ? Color.white : new Color(0.66f, 0.72f, 0.79f);
        RectTransform itemIcon = CreateImage("Icon", button.transform, entry.icon != null ? entry.icon : menuIcon, color).rectTransform;
        itemIcon.anchorMin = itemIcon.anchorMax = new Vector2(0.5f, 1f);
        itemIcon.sizeDelta = new Vector2(64f, 64f);
        itemIcon.anchoredPosition = new Vector2(0f, -42f);

        TMP_Text label = CreateText("Name", button.transform, entry.displayName, 26f);
        label.color = color;
        label.enableAutoSizing = true;
        label.fontSizeMin = 18f;
        label.fontSizeMax = 26f;
        PlaceTop(label.rectTransform, 4f, 82f, -8f, 62f);

        if (!entry.unlocked)
        {
            TMP_Text locked = CreateText("Locked", button.transform, "잠김", 18f);
            locked.alignment = TextAlignmentOptions.TopRight;
            PlaceTop(locked.rectTransform, 8f, 8f, -16f, 28f);
        }

        RectTransform separator = CreateImage("Separator", button.transform, null, new Color(1f, 1f, 1f, 0.14f)).rectTransform;
        separator.anchorMin = Vector2.zero;
        separator.anchorMax = new Vector2(1f, 0f);
        separator.sizeDelta = new Vector2(-24f, 1f);
        separator.anchoredPosition = Vector2.zero;
    }

    void ApplyLayout()
    {
        if (shell == null || Screen.width <= 0 || Screen.height <= 0) return;
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Rect safe = Screen.safeArea;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, safe.min, camera, out Vector2 min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, safe.max, camera, out Vector2 max);
        float top = Mathf.Min(max.y, root.rect.yMax) - gap;
        float bottom = Mathf.Max(min.y, root.rect.yMin) + gap;
        float right = Mathf.Min(max.x, root.rect.xMax) - edgeMargin;
        float left = Mathf.Max(min.x, root.rect.xMin) + edgeMargin;
        float buttonTop = Mathf.Min(max.y, root.rect.yMax) - edgeMargin;

        if (TryGetBounds(topHud, out Rect hud)) top = Mathf.Min(top, hud.yMin - gap);
        if (TryGetBounds(progressBars, out Rect bars)) bottom = Mathf.Max(bottom, bars.yMax + gap);
        if (TryGetBounds(bottomPanel, out Rect panel)) bottom = Mathf.Max(bottom, panel.yMax + gap);

        bool fits = buttonTop - bottom >= buttonSize && right - left >= buttonSize;
        if (shell.gameObject.activeSelf != fits) shell.gameObject.SetActive(fits);
        if (!fits)
        {
            Close();
            return;
        }

        // Use the former settings slot; the drawer starts below the top HUD.
        Position((RectTransform)toggleButton.transform, right, buttonTop, buttonSize, buttonSize);
        float panelTop = Mathf.Min(top, buttonTop - buttonSize - gap);
        float panelRight = right;
        float panelWidth = Mathf.Min(drawerWidth, right - left);
        float availableHeight = panelTop - bottom;
        float desiredHeight = HeaderHeight + FooterHeight + (visibleCount == 0 ? EmptyHeight : visibleCount * RowHeight);
        float height = Mathf.Min(maxDrawerHeight, desiredHeight, availableHeight);
        bool canOpen = height >= HeaderHeight + FooterHeight + RowHeight && panelWidth >= 220f;
        toggleButton.interactable = canOpen;
        if (!canOpen) Close();
        Position(drawer, panelRight, panelTop, Mathf.Max(0f, panelWidth), Mathf.Max(0f, height));

        bool overflow = visibleCount * RowHeight > height - HeaderHeight - FooterHeight;
        scrollbar.gameObject.SetActive(overflow && visibleCount > 0);
        scroll.vertical = overflow;
    }

    bool TryGetBounds(RectTransform rect, out Rect bounds)
    {
        bounds = default;
        if (rect == null || !rect.gameObject.activeInHierarchy) return false;
        rect.GetWorldCorners(corners);
        Vector2 min = root.InverseTransformPoint(corners[0]);
        Vector2 max = min;
        for (int i = 1; i < corners.Length; i++)
        {
            Vector2 point = root.InverseTransformPoint(corners[i]);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return true;
    }

    void HandleDismissInput()
    {
        if (!IsOpen) return;
        bool pressed = false;
        bool escape = false;
        Vector2 position = default;
#if ENABLE_INPUT_SYSTEM
        escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pressed = true;
            position = Touchscreen.current.primaryTouch.position.ReadValue();
        }
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pressed = true;
            position = Mouse.current.position.ReadValue();
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        escape = Input.GetKeyDown(KeyCode.Escape);
        pressed = Input.GetMouseButtonDown(0);
        position = Input.mousePosition;
#endif
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (escape || (pressed
            && !RectTransformUtility.RectangleContainsScreenPoint(drawer, position, camera)
            && !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)toggleButton.transform, position, camera)))
            Close();
    }

    void SetNavigation(bool open)
    {
        if (toggleButton == null || closeButton == null) return;
        if (!open)
        {
            toggleButton.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            lastSelected = null;
            return;
        }
        var buttons = list.GetComponentsInChildren<Button>();
        var sequence = new List<Selectable> { toggleButton };
        if (open)
        {
            foreach (Button button in buttons)
                if (button.interactable) sequence.Add(button);
            sequence.Add(closeButton);
        }

        for (int i = 0; i < sequence.Count; i++)
        {
            sequence[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = sequence[(i + sequence.Count - 1) % sequence.Count],
                selectOnDown = sequence[(i + 1) % sequence.Count]
            };
        }
    }

    void RevealSelectedRow()
    {
        if (!IsOpen || EventSystem.current == null) return;
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected == lastSelected) return;
        lastSelected = selected;
        if (selected == null || selected.transform.parent != list) return;

        float rowTop = -((RectTransform)selected.transform).anchoredPosition.y;
        float offset = list.anchoredPosition.y;
        if (rowTop < offset) offset = rowTop;
        else if (rowTop + RowHeight > offset + viewport.rect.height)
            offset = rowTop + RowHeight - viewport.rect.height;

        scroll.StopMovement();
        list.anchoredPosition = new Vector2(0f, Mathf.Clamp(offset, 0f, Mathf.Max(0f, list.rect.height - viewport.rect.height)));
    }

    void ApplyButtonStyle(Button button)
    {
        button.GetComponent<Image>().color = new Color(0.68f, 0.88f, 1f);
        if (pressedButtonSprite == null) return;
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState
        {
            highlightedSprite = buttonSprite,
            pressedSprite = pressedButtonSprite,
            selectedSprite = buttonSprite
        };
    }

    static RectTransform CreateRect(string name, Transform parent)
    {
        var child = new GameObject(name, typeof(RectTransform));
        child.layer = parent.gameObject.layer;
        var rect = (RectTransform)child.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
    {
        Image image = CreateRect(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.preserveAspect = image.type == Image.Type.Simple;
        image.raycastTarget = false;
        return image;
    }

    static Button CreateButton(string name, Transform parent, Sprite sprite)
    {
        Image image = CreateImage(name, parent, sprite, Color.white);
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        return button;
    }

    static TMP_Text CreateText(string name, Transform parent, string value, float size)
    {
        TMP_Text text = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        KoreanFontApplier.Apply(text);
        text.text = value;
        text.fontSize = size;
        text.color = Color.white;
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

    static void Center(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    static void PlaceTop(RectTransform rect, float x, float y, float widthDelta, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(widthDelta, height);
    }

    void Position(RectTransform rect, float right, float top, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.pivot = Vector2.one;
        Vector2 position = new Vector2(right - root.rect.xMax, top - root.rect.yMax);
        Vector2 size = new Vector2(width, height);
        if (rect.anchoredPosition != position) rect.anchoredPosition = position;
        if (rect.sizeDelta != size) rect.sizeDelta = size;
    }
}
