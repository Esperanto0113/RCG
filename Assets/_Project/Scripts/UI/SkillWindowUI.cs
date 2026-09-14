using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The catalog owns definitions; the player's manager owns the five equipped slots and cooldowns.
[DisallowMultipleComponent]
[RequireComponent(typeof(ContentPopupUI))]
[DefaultExecutionOrder(220)]
public class SkillWindowUI : MonoBehaviour
{
    public const int EquippedSlotCount = 5;
    public const int PreviewSkillsPerCategory = 5;
    [SerializeField] SkillCatalog catalog;

    static readonly Color Ink = new Color(0.16f, 0.22f, 0.29f);
    static readonly Color MutedInk = new Color(0.32f, 0.4f, 0.48f);
    static readonly Color[] Accents =
    {
        new Color(0.18f, 0.49f, 0.68f),
        new Color(0.73f, 0.43f, 0.2f),
        new Color(0.23f, 0.55f, 0.43f)
    };
    static readonly string[] Categories = { "쓸기", "닦기", "뿌리기" };
    static readonly string[] Roles = { "다수 공격", "단일 공격", "버프 · 디버프" };

    readonly List<RectTransform> equippedSlots = new List<RectTransform>();
    readonly List<RectTransform> sections = new List<RectTransform>();
    readonly List<RectTransform> grids = new List<RectTransform>();
    readonly List<RectTransform> cards = new List<RectTransform>();
    ContentPopupUI popup;
    RectTransform root;
    RectTransform equippedPanel;
    RectTransform equippedRow;
    RectTransform viewport;
    RectTransform list;
    RectTransform scrollbarTrack;
    ScrollRect scroll;
    Vector2 lastSize = new Vector2(-1f, -1f);
    PlayerSkillManager manager;
    SkillData selectedSkill;
    int selectedSlot;
    float nextRefresh;
    RectTransform detailPanel;
    TMP_Text countLabel;
    TMP_Text detailTitle;
    TMP_Text detailDescription;
    TMP_Text combatStatus;
    Button equipButton;
    Button unequipButton;
    readonly List<SkillData> cardData = new List<SkillData>();

    void OnDisable()
    {
        if (manager != null) manager.SkillsChanged -= Refresh;
    }

    public void Open()
    {
        popup = GetComponent<ContentPopupUI>();
        popup.Open("스킬");
        if (popup.ContentRoot == null) return;

        if (manager != null) manager.SkillsChanged -= Refresh;
        manager = FindAnyObjectByType<PlayerSkillManager>();
        if (manager != null && manager.EnsureInitialized())
        {
            catalog = manager.catalog;
            manager.SkillsChanged += Refresh;
        }

        BuildIfNeeded();
        popup.ShowContent(root);
        Canvas.ForceUpdateCanvases();
        ApplyLayout();
        Refresh();
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1f;
    }

    void LateUpdate()
    {
        if (root == null || !root.gameObject.activeInHierarchy) return;
        ApplyLayout();
        if (Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + 0.15f;
            Refresh();
        }
    }

    void BuildIfNeeded()
    {
        if (root != null) return;
        root = Rect("SkillWindow", popup.ContentRoot);
        Stretch(root, Vector2.zero, Vector2.zero);

        equippedPanel = Surface("EquippedPanel", root, new Color(0.89f, 0.94f, 0.97f));
        Label("Title", equippedPanel, "장착 스킬", 30f, Ink, 18f, 12f, 200f, 44f).fontStyle = FontStyles.Bold;
        TMP_Text count = Label("Count", equippedPanel, "0 / 5", 24f, MutedInk, 0f, 12f, 100f, 44f);
        countLabel = count;
        count.rectTransform.anchorMin = count.rectTransform.anchorMax = Vector2.one;
        count.rectTransform.pivot = Vector2.one;
        count.rectTransform.anchoredPosition = new Vector2(-18f, -12f);
        count.alignment = TextAlignmentOptions.Right;
        equippedRow = Rect("Slots", equippedPanel);
        for (int i = 0; i < EquippedSlotCount; i++)
        {
            RectTransform slot = Surface("EquippedSlot_" + (i + 1), equippedRow, new Color(0.55f, 0.64f, 0.71f));
            int slotIndex = i;
            Button slotButton = MakeButton(slot, slot.GetComponent<Image>());
            slotButton.onClick.AddListener(() =>
            {
                selectedSlot = slotIndex;
                if (selectedSkill == null) selectedSkill = manager != null ? manager.GetEquipped(slotIndex) : null;
                Refresh();
            });
            RectTransform inside = Surface("Inside", slot, new Color(0.8f, 0.86f, 0.91f));
            Stretch(inside, Vector2.one * 2f, Vector2.one * -2f);
            Label("Number", slot, (i + 1).ToString(), 20f, MutedInk, 10f, 2f, 36f, 36f);
            Center(Surface("PlusHorizontal", slot, MutedInk), new Vector2(28f, 4f), new Vector2(0f, 6f));
            Center(Surface("PlusVertical", slot, MutedInk), new Vector2(4f, 28f), new Vector2(0f, 6f));
            TMP_Text empty = Label("Empty", slot, "빈 슬롯", 20f, MutedInk, 0f, 0f, 0f, 30f);
            Bottom(empty.rectTransform, 5f, 4f, -10f, 34f);
            empty.alignment = TextAlignmentOptions.Center;
            empty.enableAutoSizing = true;
            empty.fontSizeMin = 13f;
            empty.fontSizeMax = 20f;
            for (int category = 0; category < 3; category++)
            {
                BuildGlyph(slot, category, Accents[category]);
                Transform shape = slot.GetChild(slot.childCount - 1);
                shape.name = "Shape_" + category;
                shape.gameObject.SetActive(false);
            }
            equippedSlots.Add(slot);
        }

        RectTransform scrollArea = Rect("SkillScroll", root);
        Stretch(scrollArea, Vector2.zero, Vector2.zero);
        scroll = scrollArea.gameObject.AddComponent<ScrollRect>();
        viewport = Surface("Viewport", scrollArea, Color.clear);
        viewport.GetComponent<Image>().raycastTarget = true;
        viewport.gameObject.AddComponent<RectMask2D>();
        list = Rect("Categories", viewport);
        Top(list, 0f, 0f, 0f, 0f);
        scroll.viewport = viewport;
        scroll.content = list;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 42f;
        scroll.decelerationRate = 0.12f;

        scrollbarTrack = Surface("Scrollbar", scrollArea, new Color(0.18f, 0.27f, 0.34f, 0.12f));
        RectTransform handle = Surface("Handle", scrollbarTrack, new Color(0.32f, 0.47f, 0.59f, 0.75f));
        Stretch(handle, Vector2.zero, Vector2.zero);
        Scrollbar scrollbar = scrollbarTrack.gameObject.AddComponent<Scrollbar>();
        scrollbarTrack.GetComponent<Image>().raycastTarget = true;
        handle.GetComponent<Image>().raycastTarget = true;
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handle.GetComponent<Image>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        for (int category = 0; category < Categories.Length; category++) BuildCategory(category);

        BuildDetails();
    }

    void BuildCategory(int category)
    {
        Color accent = Accents[category];
        RectTransform section = Surface("Category_" + category, list, new Color(0.9f, 0.94f, 0.96f));
        sections.Add(section);
        RectTransform stripe = Surface("Accent", section, accent);
        Top(stripe, 0f, 0f, 0f, 4f);
        Label("Title", section, Categories[category], 30f, Ink, 18f, 14f, 180f, 44f).fontStyle = FontStyles.Bold;
        TMP_Text role = Label("Role", section, Roles[category], 22f, MutedInk, 0f, 14f, 250f, 44f);
        role.rectTransform.anchorMin = role.rectTransform.anchorMax = Vector2.one;
        role.rectTransform.pivot = Vector2.one;
        role.rectTransform.anchoredPosition = new Vector2(-18f, -14f);
        role.alignment = TextAlignmentOptions.Right;
        RectTransform grid = Rect("Slots", section);
        grids.Add(grid);

        for (int i = 0; i < PreviewSkillsPerCategory; i++)
        {
            SkillData data = catalog != null ? catalog.At((SkillCategory)category, i) : null;
            cardData.Add(data);
            bool unlocked = data != null;
            RectTransform card = Rect("SkillSlot_" + (i + 1), grid);
            cards.Add(card);
            RectTransform frame = Surface("Frame", card, unlocked ? accent : new Color(0.32f, 0.38f, 0.43f));
            Button button = MakeButton(card, frame.GetComponent<Image>());
            button.interactable = unlocked && manager != null;
            button.onClick.AddListener(() => { selectedSkill = data; Refresh(); });
            RectTransform fill = Surface("Fill", frame, unlocked ? new Color(0.97f, 0.98f, 0.99f) : new Color(0.44f, 0.49f, 0.53f));
            Stretch(fill, Vector2.one * 3f, Vector2.one * -3f);
            BuildGlyph(frame, category, unlocked ? accent : new Color(0.62f, 0.66f, 0.69f));
            ApplyIcon(frame, data);
            TMP_Text label = Label("Name", card, data != null ? data.skillName : Categories[category] + " " + (i + 1).ToString("00"), 22f,
                Ink, 0f, 0f, 0f, 32f);
            Bottom(label.rectTransform, 0f, 32f, 0f, 36f);
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 13f;
            label.fontSizeMax = 22f;
            TMP_Text state = Label("State", card, unlocked ? "사용 가능" : "준비 중", 19f,
                unlocked ? accent : MutedInk, 0f, 0f, 0f, 28f);
            Bottom(state.rectTransform, 0f, 0f, 0f, 32f);
            state.alignment = TextAlignmentOptions.Center;
            if (!unlocked)
            {
                TMP_Text locked = Label("Locked", frame, "미구현", 19f, Color.white, 0f, 0f, 0f, 28f);
                Bottom(locked.rectTransform, 0f, 4f, 0f, 32f);
                locked.alignment = TextAlignmentOptions.Center;
            }
        }
    }

    void BuildDetails()
    {
        detailPanel = Surface("SkillDetails", root, new Color(0.89f, 0.94f, 0.97f));
        detailTitle = Label("Title", detailPanel, "스킬과 장착할 칸을 선택하세요", 25f, Ink, 16, 8, 0, 40);
        Top(detailTitle.rectTransform, 16, 8, -32, 40);
        detailTitle.fontStyle = FontStyles.Bold;
        detailTitle.enableAutoSizing = true;
        detailTitle.fontSizeMin = 18;
        detailTitle.fontSizeMax = 25;
        detailDescription = Label("Description", detailPanel, "", 21f, Ink, 16, 50, 0, 72);
        Top(detailDescription.rectTransform, 16, 48, -32, 64);
        detailDescription.textWrappingMode = TextWrappingModes.Normal;
        detailDescription.enableAutoSizing = true;
        detailDescription.fontSizeMin = 17;
        detailDescription.fontSizeMax = 21;

        combatStatus = Label("CombatStatus", detailPanel, "", 19, MutedInk, 0, 0, 0, 32);
        combatStatus.enableAutoSizing = true;
        combatStatus.fontSizeMin = 14;
        combatStatus.fontSizeMax = 19;
        Bottom(combatStatus.rectTransform, 16, 72, -32, 32);
        equipButton = ActionButton("Equip", detailPanel, Accents[0], () =>
        {
            if (manager != null && selectedSkill != null) manager.Equip(selectedSkill.skillId, selectedSlot);
            Refresh();
        });
        unequipButton = ActionButton("Unequip", detailPanel, MutedInk, () =>
        {
            if (manager != null) manager.Unequip(selectedSlot);
            Refresh();
        });
        RectTransform equipRect = (RectTransform)equipButton.transform;
        equipRect.anchorMin = Vector2.zero;
        equipRect.anchorMax = new Vector2(0.6f, 0);
        equipRect.pivot = Vector2.zero;
        equipRect.anchoredPosition = new Vector2(16, 12);
        equipRect.sizeDelta = new Vector2(-24, 56);
        RectTransform unequipRect = (RectTransform)unequipButton.transform;
        unequipRect.anchorMin = new Vector2(0.6f, 0);
        unequipRect.anchorMax = new Vector2(1, 0);
        unequipRect.pivot = Vector2.zero;
        unequipRect.anchoredPosition = new Vector2(8, 12);
        unequipRect.sizeDelta = new Vector2(-24, 56);
    }

    void Refresh()
    {
        if (root == null) return;
        int count = 0;
        for (int i = 0; i < equippedSlots.Count; i++)
        {
            var slot = equippedSlots[i];
            SkillData data = manager != null ? manager.GetEquipped(i) : null;
            if (data != null) count++;
            slot.GetComponent<Image>().color = i == selectedSlot ? new Color(1f, 0.73f, 0.27f) : new Color(0.55f, 0.64f, 0.71f);
            slot.GetComponent<Button>().interactable = manager != null;
            slot.Find("Empty").GetComponent<TMP_Text>().text = data != null ? data.skillName : "빈 슬롯";
            slot.Find("PlusHorizontal").gameObject.SetActive(data == null);
            slot.Find("PlusVertical").gameObject.SetActive(data == null);
            for (int category = 0; category < 3; category++)
            {
                Transform shape = slot.Find("Shape_" + category);
                shape.gameObject.SetActive(data != null && (int)data.category == category && data.icon == null);
                shape.localScale = root.rect.height < 700 ? Vector3.one * 0.65f : Vector3.one;
                ((RectTransform)shape).anchoredPosition = new Vector2(0, 12);
            }
            ApplyIcon(slot, data);
        }
        countLabel.text = count + " / 5";
        for (int i = 0; i < cards.Count; i++)
        {
            SkillData data = cardData[i];
            if (data == null) continue;
            var card = cards[i];
            card.GetComponent<Button>().interactable = manager != null;
            int equippedIndex = manager != null ? manager.EquippedIndex(data.skillId) : -1;
            card.Find("State").GetComponent<TMP_Text>().text = equippedIndex >= 0 ? (equippedIndex + 1) + "번 장착" : "사용 가능";
            card.Find("Frame").GetComponent<Image>().color = selectedSkill == data ? new Color(1, 0.73f, 0.27f) : Accents[(int)data.category];
        }
        detailTitle.text = selectedSkill != null ? selectedSkill.skillName + " · " + selectedSkill.cooldown.ToString("0.#") + "초 쿨타임"
            : "스킬 선택 → 상단 칸 선택 → 장착";
        detailDescription.text = selectedSkill != null ? selectedSkill.description : "장착 스킬은 1~5번 순서로 순환하며 자동 발동합니다. 같은 스킬은 한 칸에만 장착할 수 있습니다.";
        int alreadyEquipped = manager != null && selectedSkill != null ? manager.EquippedIndex(selectedSkill.skillId) : -1;
        equipButton.interactable = manager != null && selectedSkill != null && alreadyEquipped < 0;
        equipButton.GetComponentInChildren<TMP_Text>().text = alreadyEquipped >= 0 ? (alreadyEquipped + 1) + "번에 장착 중" :
            (selectedSlot + 1) + "번에 " + (manager != null && manager.GetEquipped(selectedSlot) != null ? "교체 장착" : "장착");
        unequipButton.interactable = manager != null && manager.GetEquipped(selectedSlot) != null;
        unequipButton.GetComponentInChildren<TMP_Text>().text = (selectedSlot + 1) + "번 해제";
        SkillData last = manager != null && catalog != null ? catalog.Find(manager.LastCastId) : null;
        combatStatus.text = manager == null ? "플레이어를 찾을 수 없습니다." :
            "최근: " + (last != null ? last.skillName : "대기") + "  |  보호막 " + manager.ShieldAmount.ToString("0") +
            (selectedSkill != null ? "  |  남은 쿨타임 " + manager.GetCooldown(selectedSkill.skillId).ToString("0.0") + "초" : "");
    }

    static Button MakeButton(RectTransform rect, Image graphic)
    {
        graphic.raycastTarget = true;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = graphic;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        return button;
    }

    static Button ActionButton(string name, RectTransform parent, Color color, UnityEngine.Events.UnityAction action)
    {
        RectTransform rect = Surface(name, parent, color);
        Button button = MakeButton(rect, rect.GetComponent<Image>());
        button.onClick.AddListener(action);
        TMP_Text text = Label("Label", rect, "", 23, Color.white, 0, 0, 0, 0);
        Stretch(text.rectTransform, new Vector2(8, 4), new Vector2(-8, -4));
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 16;
        text.fontSizeMax = 23;
        return button;
    }

    static void ApplyIcon(RectTransform parent, SkillData data)
    {
        Transform existing = parent.Find("SkillIcon");
        if (existing == null && data != null && data.icon != null)
        {
            existing = Surface("SkillIcon", parent, Color.white);
            Center((RectTransform)existing, new Vector2(56, 56), new Vector2(0, 12));
        }
        if (existing == null) return;
        existing.gameObject.SetActive(data != null && data.icon != null);
        if (data == null) return;
        Image image = existing.GetComponent<Image>();
        image.sprite = data.icon;
        image.preserveAspect = true;
        parent.Find("PlaceholderShape")?.gameObject.SetActive(data.icon == null);
    }

    static void BuildGlyph(RectTransform parent, int category, Color color)
    {
        RectTransform glyph = Rect("PlaceholderShape", parent);
        Center(glyph, new Vector2(64f, 64f), new Vector2(0f, 8f));
        if (category == 0)
        {
            for (int i = 0; i < 3; i++)
            {
                RectTransform line = Surface("SweepLine_" + i, glyph, color);
                Center(line, new Vector2(46f - i * 8f, 7f), new Vector2(0f, 15f - i * 15f));
                line.localRotation = Quaternion.Euler(0f, 0f, -12f);
            }
        }
        else if (category == 1)
        {
            RectTransform diamond = Surface("WipeDiamond", glyph, color);
            Center(diamond, new Vector2(34f, 34f), Vector2.zero);
            diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
        else
        {
            Center(Surface("SprayTop", glyph, color), new Vector2(14f, 14f), new Vector2(0f, 17f));
            Center(Surface("SprayLeft", glyph, color), new Vector2(14f, 14f), new Vector2(-19f, -12f));
            Center(Surface("SprayRight", glyph, color), new Vector2(14f, 14f), new Vector2(19f, -12f));
        }
    }

    void ApplyLayout()
    {
        Vector2 size = root.rect.size;
        if (size == lastSize || size.x <= 0f || size.y <= 0f) return;
        lastSize = size;
        const float gap = 14f;
        bool compact = size.y < 700;
        float equippedSize = Mathf.Clamp((size.x - 36f - gap * 4f) / 5f, 64f, compact ? 98f : 138f);
        float equippedHeight = equippedSize + 82f;
        float detailHeight = compact ? 112f : 216f;
        Bottom(detailPanel, 0, 0, 0, detailHeight);
        Top(detailTitle.rectTransform, 16, compact ? 4 : 8, -32, compact ? 36 : 40);
        detailDescription.gameObject.SetActive(!compact);
        combatStatus.gameObject.SetActive(!compact);
        Top(equippedPanel, 0f, 0f, 0f, equippedHeight);
        Top(equippedRow, 18f, 62f, -36f, equippedSize);
        for (int i = 0; i < equippedSlots.Count; i++)
            RowCell(equippedSlots[i], i, 5, equippedSize);

        Stretch(viewport, new Vector2(0f, detailHeight + 14f), new Vector2(-18f, -equippedHeight - 20f));
        scrollbarTrack.anchorMin = new Vector2(1f, 0f);
        scrollbarTrack.anchorMax = Vector2.one;
        scrollbarTrack.offsetMin = new Vector2(-8f, detailHeight + 16f);
        scrollbarTrack.offsetMax = new Vector2(0f, -equippedHeight - 22f);

        float gridWidth = Mathf.Max(1f, size.x - 18f - 36f);
        float iconSize = Mathf.Clamp(gridWidth / 5f - gap, 64f, 132f);
        float sectionHeight = Mathf.Max(iconSize + 160f, (size.y - equippedHeight - detailHeight - 34f - gap * 2f) / 3f);
        float cardHeight = iconSize + 76f;
        for (int category = 0; category < sections.Count; category++)
        {
            Top(sections[category], 0f, category * (sectionHeight + gap), 0f, sectionHeight);
            float gridTop = 68f + Mathf.Max(0f, (sectionHeight - 80f - cardHeight) * 0.5f);
            Top(grids[category], 18f, gridTop, -36f, cardHeight);
            for (int i = 0; i < PreviewSkillsPerCategory; i++)
            {
                RectTransform card = cards[category * PreviewSkillsPerCategory + i];
                RowCell(card, i, PreviewSkillsPerCategory, cardHeight);
                RectTransform frame = (RectTransform)card.Find("Frame");
                frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 1f);
                frame.pivot = new Vector2(0.5f, 1f);
                frame.anchoredPosition = Vector2.zero;
                frame.sizeDelta = Vector2.one * iconSize;
            }
        }
        list.sizeDelta = new Vector2(0f, sections.Count * sectionHeight + (sections.Count - 1) * gap);
    }

    static void RowCell(RectTransform rect, int index, int count, float height)
    {
        rect.anchorMin = new Vector2(index / (float)count, 1f);
        rect.anchorMax = new Vector2((index + 1f) / count, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(-14f, height);
    }

    static RectTransform Rect(string name, Transform parent)
    {
        var child = new GameObject(name, typeof(RectTransform));
        child.layer = parent.gameObject.layer;
        var rect = (RectTransform)child.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    static RectTransform Surface(string name, Transform parent, Color color)
    {
        RectTransform rect = Rect(name, parent);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    static TMP_Text Label(string name, Transform parent, string value, float size, Color color,
        float x, float y, float width, float height)
    {
        RectTransform rect = Rect(name, parent);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        TMP_Text text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        KoreanFontApplier.Apply(text);
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        return text;
    }

    static void Top(RectTransform rect, float x, float y, float widthDelta, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(widthDelta, height);
    }

    static void Bottom(RectTransform rect, float x, float y, float widthDelta, float height)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(widthDelta, height);
    }

    static void Center(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }
}
