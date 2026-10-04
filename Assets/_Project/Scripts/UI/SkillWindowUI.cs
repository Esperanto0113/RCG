using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent, RequireComponent(typeof(ContentPopupUI)), DefaultExecutionOrder(220)]
public class SkillWindowUI : MonoBehaviour
{
    public const int EquippedSlotCount = 5;
    public const int PreviewSkillsPerCategory = 5;
    [SerializeField] SkillCatalog catalog;
    static readonly Color Background = PixelWorkshopTheme.Paper;
    static readonly Color Panel = PixelWorkshopTheme.Light;
    static readonly Color Ink = PixelWorkshopTheme.Ink;
    static readonly Color Muted = PixelWorkshopTheme.Muted;
    static readonly Color[] Accents = { PixelWorkshopTheme.Muted, PixelWorkshopTheme.Orange, PixelWorkshopTheme.Ink };
    const float GraphHeight = 2820;
    sealed class NodeView
    {
        public SkillTreeNode node;
        public RectTransform root;
        public SkillTreeCircle circle;
        public TMP_Text glyph, rank, state;
    }
    sealed class EdgeView { public SkillTreeNode from, to; public RectTransform rect; public Image image; }
    readonly List<NodeView> nodes = new List<NodeView>();
    readonly List<EdgeView> edges = new List<EdgeView>();
    readonly RectTransform[] columns = new RectTransform[3];
    readonly TMP_Text[] columnTitles = new TMP_Text[3];
    readonly Button[] tabs = new Button[3], slots = new Button[5];
    ContentPopupUI popup;
    PlayerSkillManager manager;
    RectTransform root, equippedPanel, tabBar, viewport, board, detailPanel, actionRow, toolbar;
    ScrollRect scroll;
    TMP_Text detailTitle, detailDescription, condition, notice, combatStatus;
    Button invest, equip, unequip, reset, grant, detailToggle;
    SkillTreeNode selected;
    int selectedSlot, selectedCategory;
    bool confirmingReset, detailsExpanded;
    Vector2 lastSize = new Vector2(-1, -1);
    float nextRefresh;

    void OnDisable() { if (manager != null) manager.SkillsChanged -= Refresh; }
    public void Open()
    {
        popup = GetComponent<ContentPopupUI>(); popup.Open("스킬 트리");
        if (popup.ContentRoot == null) return;
        if (manager != null) manager.SkillsChanged -= Refresh;
        manager = FindAnyObjectByType<PlayerSkillManager>();
        if (manager != null && manager.EnsureInitialized())
        { catalog = manager.catalog; manager.SkillsChanged += Refresh; }
        Build();
        selected = selected ?? SkillTreeDefinition.ForSkill("sweep_intro_basic");
        confirmingReset = false; detailsExpanded = false;
        popup.ShowContent(root); Canvas.ForceUpdateCanvases();
        lastSize = new Vector2(-1, -1); Layout(); Refresh();
        scroll.StopMovement(); scroll.verticalNormalizedPosition = 1;
    }
    public void OpenCategory(int category)
    {
        Open(); SelectCategory(Mathf.Clamp(category, 0, 2));
    }
    public void OpenSlot(int slot)
    {
        Open(); SelectSlot(Mathf.Clamp(slot, 0, EquippedSlotCount - 1));
    }
    void SelectSlot(int slot)
    {
        selectedSlot = slot;
        confirmingReset = false;
        var equipped = manager != null ? manager.GetEquipped(slot) : null;
        if (equipped != null)
        {
            selected = SkillTreeDefinition.ForSkill(equipped.skillId);
            selectedCategory = (int)equipped.category;
        }
        // Empty slots keep the chosen skill so it can be equipped into that slot.
        lastSize = new Vector2(-1, -1); Layout(); Refresh();
    }
    void LateUpdate()
    {
        if (root == null || !root.gameObject.activeInHierarchy) return;
        Layout();
        if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + .15f; Refresh(); }
    }
    void Build()
    {
        if (root != null) return;
        root = Surface("SkillWindow", popup.ContentRoot, Background); Stretch(root, 0, 0, 0, 0);
        equippedPanel = Surface("EquippedPanel", root, Panel);
        var title = Text("Title", equippedPanel, "슬롯 선택 → 스킬 선택 → 장착 / 해제", 20, Ink);
        Top(title.rectTransform, 14, 5, -28, 28);
        var row = Rect("Slots", equippedPanel); Top(row, 10, 38, -20, 58);
        for (int i = 0; i < 5; i++)
        {
            int slot = i;
            slots[i] = MakeButton("EquippedSlot_" + (i + 1), row, "빈 슬롯", () => SelectSlot(slot));
            var slotLabel = slots[i].GetComponentInChildren<TMP_Text>();
            slotLabel.textWrappingMode = TextWrappingModes.NoWrap;
            slotLabel.fontSizeMin = 9; slotLabel.fontSizeMax = 14;
            Cell((RectTransform)slots[i].transform, i, 5, 66);
        }
        tabBar = Rect("TreeTabs", root);
        for (int c = 0; c < 3; c++)
        {
            int category = c;
            tabs[c] = MakeButton("Tab_" + c, tabBar, "", () => SelectCategory(category));
            Cell((RectTransform)tabs[c].transform, c, 3, 66);
        }
        toolbar = Rect("TreeTools", root);
        grant = MakeButton("DevelopmentPoints", toolbar, "시험 +10P", () => { manager?.GrantDevelopmentPoints((SkillCategory)selectedCategory); Refresh(); });
        reset = MakeButton("ResetTree", toolbar, "트리 초기화", ResetSelected);
        Cell((RectTransform)grant.transform, 0, 2, 66); Cell((RectTransform)reset.transform, 1, 2, 66);
        var area = Rect("SkillScroll", root); Stretch(area, 0, 0, 0, 0);
        area.SetAsFirstSibling();
        scroll = area.gameObject.AddComponent<ScrollRect>();
        viewport = Surface("Viewport", area, Background); viewport.GetComponent<Image>().raycastTarget = true;
        viewport.gameObject.AddComponent<RectMask2D>();
        board = Rect("Trees", viewport); Top(board, 0, 0, 0, GraphHeight);
        scroll.viewport = viewport; scroll.content = board; scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 55;
        for (int c = 0; c < 3; c++)
        {
            columns[c] = Rect("Tree_" + c, board);
            columnTitles[c] = Text("TreeTitle", columns[c], "", 23, Accents[c]);
            Top(columnTitles[c].rectTransform, 4, 6, -8, 52); columnTitles[c].alignment = TextAlignmentOptions.Center;
        }
        // Links precede nodes in the hierarchy and never intercept input.
        foreach (var node in SkillTreeDefinition.Nodes)
        foreach (string parent in node.parents)
        {
            var line = Surface("Link_" + parent + "_" + node.id, columns[(int)node.category], Muted);
            edges.Add(new EdgeView { from = SkillTreeDefinition.Find(parent), to = node, rect = line, image = line.GetComponent<Image>() });
        }
        foreach (var node in SkillTreeDefinition.Nodes)
        {
            var view = new NodeView { node = node, root = Rect("Node_" + node.id, columns[(int)node.category]) };
            view.root.anchorMin = view.root.anchorMax = new Vector2(.5f, 1); view.root.pivot = new Vector2(.5f, .5f);
            view.root.sizeDelta = new Vector2(170, 150);
            var circleRect = Rect("Circle", view.root); Center(circleRect, Vector2.zero, Vector2.one * (node.IsActive ? 86 : 66));
            view.circle = circleRect.gameObject.AddComponent<SkillTreeCircle>();
            var button = circleRect.gameObject.AddComponent<Button>(); button.targetGraphic = view.circle;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { selected = node; selectedCategory = (int)node.category; confirmingReset = false; detailsExpanded = true; lastSize = new Vector2(-1, -1); Layout(); Refresh(); });
            view.glyph = Text("Glyph", circleRect, node.IsActive ? (node.tier + 1).ToString() : ShortName(node), node.IsActive ? 32 : 17, Muted);
            Stretch(view.glyph.rectTransform, 3, 3, -3, -3); view.glyph.alignment = TextAlignmentOptions.Center;
            view.rank = Text("Rank", view.root, "", 17, Ink);
            Center(view.rank.rectTransform, new Vector2(0, node.IsActive ? -52 : -40), new Vector2(160, 22));
            var name = Text("Name", view.root, node.title, 18, Ink);
            Center(name.rectTransform, new Vector2(0, node.IsActive ? -76 : -62), new Vector2(170, 25));
            name.alignment = TextAlignmentOptions.Center;
            view.state = Text("State", view.root, "", 14, Muted);
            Center(view.state.rectTransform, new Vector2(0, node.IsActive ? 56 : 43), new Vector2(160, 20));
            view.state.alignment = view.rank.alignment = TextAlignmentOptions.Center;
            nodes.Add(view);
        }
        detailPanel = Surface("SkillDetails", root, Panel);
        detailTitle = Text("Title", detailPanel, "", 23, Ink);
        detailTitle.textWrappingMode = TextWrappingModes.Normal;
        detailToggle = MakeButton("ToggleDetails", detailPanel, "정보 펼침", () =>
        {
            detailsExpanded = !detailsExpanded; lastSize = new Vector2(-1, -1); Layout();
        });
        detailDescription = Text("Description", detailPanel, "", 18, Ink); detailDescription.textWrappingMode = TextWrappingModes.Normal;
        condition = Text("Condition", detailPanel, "", 16, Accents[0]); condition.textWrappingMode = TextWrappingModes.Normal;
        notice = Text("Notice", detailPanel, "업적은 추후 연결됩니다. 처음에는 트리마다 1포인트가 있습니다.", 15, Muted);
        combatStatus = Text("CombatStatus", detailPanel, "", 15, Muted);
        actionRow = Rect("Actions", detailPanel);
        invest = MakeButton("Invest", actionRow, "해금 · 1P", () => { if (selected != null) manager?.InvestNode(selected.id); Refresh(); });
        equip = MakeButton("Equip", actionRow, "장착", () => { if (selected?.skillId != null) manager?.Equip(selected.skillId, selectedSlot); Refresh(); });
        unequip = MakeButton("Unequip", actionRow, "슬롯 해제", () => { manager?.Unequip(selectedSlot); Refresh(); });
        Cell((RectTransform)invest.transform, 0, 3, 66); Cell((RectTransform)equip.transform, 1, 3, 66); Cell((RectTransform)unequip.transform, 2, 3, 66);
    }
    static string ShortName(SkillTreeNode node)
    {
        switch (node.passive)
        {
            case SkillPassive.Attack: return "공격"; case SkillPassive.Gold: return "골드";
            case SkillPassive.Experience: case SkillPassive.EliteExperience: return "경험";
            case SkillPassive.MaxHP: return "체력"; case SkillPassive.HPRegen: return "재생";
            case SkillPassive.CriticalChance: case SkillPassive.CriticalDamage: return "치명";
            case SkillPassive.MoveSpeed: return "이동"; case SkillPassive.ArmorIgnore: return "관통";
            case SkillPassive.SprayCooldown: case SkillPassive.SweepKillCooldown: return "회전";
            case SkillPassive.Defense: return "방어"; case SkillPassive.SprayShield: return "코팅";
            case SkillPassive.WetBonus: return "농도"; case SkillPassive.WetDuration: return "불림";
            case SkillPassive.LowHPReduction: return "생존"; default: return "피해";
        }
    }
    void SelectCategory(int category)
    {
        selectedCategory = category; confirmingReset = false;
        selected = SkillTreeDefinition.ForSkill(catalog != null ? catalog.At((SkillCategory)category, 0)?.skillId : null);
        lastSize = new Vector2(-1, -1); Layout(); Refresh(); scroll.StopMovement(); scroll.verticalNormalizedPosition = 1;
    }
    void ResetSelected()
    {
        if (manager == null || !manager.CanResetTree) return;
        if (!confirmingReset) { confirmingReset = true; Refresh(); return; }
        manager.ResetTree((SkillCategory)selectedCategory); confirmingReset = false; Refresh();
    }
    void Refresh()
    {
        if (root == null) return;
        bool ready = manager != null && manager.EnsureInitialized();
        for (int c = 0; c < 3; c++)
        {
            var category = (SkillCategory)c;
            int points = ready ? manager.TreePoints(category) : 0;
            Caption(tabs[c], SkillTreeDefinition.CategoryNames[c] + "  " + points + "P");
            PixelWorkshopTheme.Frame(tabs[c].GetComponent<Image>(), c == selectedCategory ? "green" : "paper");
            tabs[c].GetComponentInChildren<TMP_Text>().color = c == selectedCategory ? PixelWorkshopTheme.Light : Ink;
            columnTitles[c].text = SkillTreeDefinition.CategoryNames[c] + "\n" + (ready ? $"사용 가능 {points} / 누적 획득 {manager.TreeEarned(category)}" : "불러오는 중");
        }
        foreach (var view in nodes)
        {
            int rank = ready ? manager.NodeRank(view.node.id) : 0;
            bool available = ready && manager.InvestmentBlock(view.node.id) == null;
            Color accent = Accents[(int)view.node.category];
            view.circle.color = rank > 0 || available ? accent : PixelWorkshopTheme.Shade;
            view.circle.SetStyle(rank > 0, selected == view.node);
            view.glyph.color = rank > 0 ? Background : (available ? accent : Muted);
            view.rank.text = rank + " / " + view.node.maxRank;
            view.state.text = selected == view.node ? "선택됨" : rank == view.node.maxRank ? "완료" : available ? "투자 가능" : rank > 0 ? "투자 중" : "잠김";
            view.state.color = selected == view.node || available ? accent : Muted;
        }
        foreach (var edge in edges)
            edge.image.color = ready && manager.NodeRank(edge.from.id) > 0 && manager.NodeRank(edge.to.id) > 0
                ? Accents[(int)edge.to.category] : PixelWorkshopTheme.Shade;
        for (int i = 0; i < 5; i++)
        {
            var data = ready ? manager.GetEquipped(i) : null;
            Caption(slots[i], (i + 1) + "\n" + (data != null ? data.skillName : "빈 슬롯"));
            PixelWorkshopTheme.Frame(slots[i].GetComponent<Image>(), i == selectedSlot ? "green" : "paper");
            slots[i].GetComponentInChildren<TMP_Text>().color = i == selectedSlot ? PixelWorkshopTheme.Light : Ink;
        }
        grant.gameObject.SetActive(ready && manager.DevelopmentPointsAvailable);
        grant.interactable = ready;
        reset.interactable = ready && manager.CanResetTree && manager.TreeSpent((SkillCategory)selectedCategory) > 0;
        Caption(reset, confirmingReset ? "다시 눌러 초기화" : "트리 초기화");
        unequip.interactable = ready && manager.GetEquipped(selectedSlot) != null;
        Caption(unequip, (selectedSlot + 1) + "번 해제");
        if (!ready || selected == null)
        {
            detailTitle.text = "스킬 데이터를 불러오지 못했습니다.";
            invest.interactable = equip.interactable = false; return;
        }
        int current = manager.NodeRank(selected.id);
        SkillData skill = selected.IsActive ? catalog.Find(selected.skillId) : null;
        string block = manager.InvestmentBlock(selected.id);
        detailTitle.text = selected.title + (selected.IsActive ? " · 액티브" : " · 패시브") + "  " + current + "/" + selected.maxRank;
        detailTitle.color = Accents[selectedCategory];
        detailDescription.text = skill != null ? skill.description + $"\n재사용 {skill.cooldown:0.#}초 · 행동 {skill.ActionDuration:0.##}초 · 최대 {skill.targetCount}명" :
            "현재: " + selected.EffectAt(current) + (current < selected.maxRank ? "\n다음: " + selected.EffectAt(current + 1) : "\n최대 단계에 도달했습니다.");
        condition.text = manager.LastProgressError ?? (confirmingReset ? $"{SkillTreeDefinition.CategoryNames[selectedCategory]} 초기화: {manager.TreeSpent((SkillCategory)selectedCategory)}P 환급, 해당 액티브 장착 해제" :
            (block ?? (selected.IsActive ? "1포인트로 해금 후 선택한 슬롯에 장착하세요." : "1포인트로 강화합니다. 장착 없이 적용됩니다.")));
        if (selected.IsActive && current == 0 && selected.requiredSpent > 0 && !confirmingReset)
            condition.text += $" · 선행 갈래 중 하나 + 누적 {selected.requiredSpent}P 필요";
        int equippedIndex = selected.IsActive ? manager.EquippedIndex(selected.skillId) : -1;
        if (selected.IsActive && current > 0 && !confirmingReset && manager.LastProgressError == null)
            condition.text = equippedIndex >= 0
                ? $"{equippedIndex + 1}번 슬롯에 장착 중입니다. 해당 슬롯을 선택한 뒤 해제할 수 있습니다."
                : $"해금된 스킬입니다. {selectedSlot + 1}번 장착을 누르면 선택한 슬롯에 적용됩니다.";
        invest.interactable = block == null;
        Caption(invest, selected.IsActive ? (current > 0 ? "해금 완료" : "해금 · 1P") : "강화 · 1P");
        equip.interactable = selected.IsActive && current > 0 && equippedIndex < 0;
        Caption(equip, equippedIndex >= 0 ? (equippedIndex + 1) + "번 장착 중" : (selectedSlot + 1) + "번 장착");
        combatStatus.text = manager.IsCasting ? $"스킬 행동 중 · 다음 스킬까지 {manager.CastTimeRemaining:0.00}초" :
            manager.CanResetTree ? "위에서 아래로 성장 · 초기화 시 포인트 환급" : "전투 중에는 트리를 초기화할 수 없습니다.";
    }
    static Vector2 NodePosition(SkillTreeNode node, float width)
    {
        float depth = node.category == SkillCategory.Sweep
            ? Mathf.Min(node.tier, 5) * 180 + Mathf.Max(0, node.tier - 5) * 280 : node.tier * 280;
        return new Vector2(width * (.5f + node.branch * .245f), -(140 + depth + (node.IsActive ? 0 : 140)));
    }
    void Layout()
    {
        if (root == null) return;
        // Two canvas units per logical pixel keep the detailed tree readable and touchable.
        var parent = (RectTransform)root.parent;
        float scale = Mathf.Min(2f, parent.rect.height / 700f, parent.rect.width / 440f);
        if (scale <= 0) return;
        Vector2 size = parent.rect.size / scale;
        root.localScale = Vector3.one * scale;
        Box(root, 0, 0, size.x, size.y);
        if (size == lastSize || size.x <= 0 || size.y <= 0) return;
        lastSize = size;
        bool wide = size.x >= 1000;
        float details = detailsExpanded ? 398 : 152;
        const float header = 262;
        Top(equippedPanel, 0, 0, 0, 104);
        Top((RectTransform)equippedPanel.Find("Slots"), 6, 34, -12, 66);
        Top(tabBar, 4, 108, -8, 66);
        toolbar.gameObject.SetActive(true); Top(toolbar, 4, 182, -8, 66);
        Stretch(viewport, 6, details + 8, -6, -header);
        detailPanel.anchorMin = Vector2.zero; detailPanel.anchorMax = new Vector2(1, 0); detailPanel.pivot = Vector2.zero;
        detailPanel.anchoredPosition = Vector2.zero; detailPanel.sizeDelta = new Vector2(0, details);
        Top(detailTitle.rectTransform, 12, 8, -148, 66);
        Box((RectTransform)detailToggle.transform, size.x - 128, 8, 116, 66);
        Caption(detailToggle, detailsExpanded ? "정보 접기" : "정보 펼침");
        detailDescription.gameObject.SetActive(detailsExpanded); condition.gameObject.SetActive(detailsExpanded);
        Top(detailDescription.rectTransform, 12, 80, -24, 170);
        detailDescription.enableAutoSizing = true; detailDescription.fontSizeMin = 14; detailDescription.fontSizeMax = 18;
        Top(condition.rectTransform, 12, 252, -24, 52);
        combatStatus.gameObject.SetActive(detailsExpanded); Top(combatStatus.rectTransform, 12, 304, -24, 22);
        notice.gameObject.SetActive(false);
        actionRow.anchorMin = Vector2.zero; actionRow.anchorMax = new Vector2(1, 0); actionRow.pivot = Vector2.zero;
        actionRow.anchoredPosition = new Vector2(8, 8); actionRow.sizeDelta = new Vector2(-16, 66);
        float width = Mathf.Max(1, size.x - 12) / (wide ? 3 : 1);
        float graphHeight = wide || selectedCategory == 0 ? GraphHeight : 1920;
        board.sizeDelta = new Vector2(board.sizeDelta.x, graphHeight);
        for (int c = 0; c < 3; c++)
        {
            columns[c].gameObject.SetActive(wide || c == selectedCategory);
            Box(columns[c], wide ? c * width : 0, 0, width, GraphHeight);
        }
        foreach (var view in nodes)
        {
            Vector2 p = NodePosition(view.node, width);
            view.root.anchoredPosition = new Vector2(p.x - width / 2, p.y);
            float labelWidth = view.node.IsActive ? Mathf.Min(190, width - 12) : Mathf.Min(170, width * .48f);
            ((RectTransform)view.root.Find("Name")).sizeDelta = new Vector2(labelWidth, 25);
        }
        foreach (var edge in edges)
        {
            Vector2 from = NodePosition(edge.from, width), to = NodePosition(edge.to, width), delta = to - from;
            // Labels sit below their nodes in a downward tree; keep connections out of their text.
            float trimFrom = edge.from.IsActive ? 94 : 80, trimTo = edge.to.IsActive ? 72 : 58;
            edge.rect.anchorMin = edge.rect.anchorMax = new Vector2(0, 1); edge.rect.pivot = new Vector2(0, .5f);
            edge.rect.anchoredPosition = from + delta.normalized * trimFrom;
            edge.rect.sizeDelta = new Vector2(Mathf.Max(0, delta.magnitude - trimFrom - trimTo), 3);
            edge.rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }
    }
    static RectTransform Rect(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform)); obj.layer = parent.gameObject.layer;
        var rect = (RectTransform)obj.transform; rect.SetParent(parent, false); return rect;
    }
    static RectTransform Surface(string name, Transform parent, Color color)
    {
        var rect = Rect(name, parent); var graphic = rect.gameObject.AddComponent<Image>();
        graphic.color = color; graphic.raycastTarget = false;
        if (name == "EquippedPanel" || name == "SkillDetails") PixelWorkshopTheme.Frame(graphic);
        return rect;
    }
    static TMP_Text Text(string name, Transform parent, string value, float size, Color color)
    {
        var text = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>(); KoreanFontApplier.Apply(text);
        text.text = value; text.color = color; text.fontSize = size; text.enableAutoSizing = true;
        text.fontSizeMin = size * .65f; text.fontSizeMax = size; text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.MidlineLeft; text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis; return text;
    }
    static Button MakeButton(string name, Transform parent, string caption, UnityEngine.Events.UnityAction action)
    {
        var rect = Surface(name, parent, Color.white); var image = rect.GetComponent<Image>(); PixelWorkshopTheme.Frame(image); image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
        var colors = button.colors; colors.fadeDuration = 0; button.colors = colors;
        var label = Text("Label", rect, caption, 18, Ink); Stretch(label.rectTransform, 5, 2, -5, -2);
        label.textWrappingMode = TextWrappingModes.Normal; label.alignment = TextAlignmentOptions.Center; return button;
    }
    static void Caption(Button button, string value) => button.GetComponentInChildren<TMP_Text>().text = value;
    static void Cell(RectTransform rect, int i, int count, float height)
    {
        rect.anchorMin = new Vector2((float)i / count, 1); rect.anchorMax = new Vector2((i + 1f) / count, 1);
        rect.pivot = new Vector2(.5f, 1); rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(-8, height);
    }
    static void Box(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
    }
    static void Top(RectTransform rect, float x, float y, float widthDelta, float height)
    {
        rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(widthDelta, height);
    }
    static void Center(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size;
    }
    static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = new Vector2(left, bottom); rect.offsetMax = new Vector2(right, top);
    }
}
