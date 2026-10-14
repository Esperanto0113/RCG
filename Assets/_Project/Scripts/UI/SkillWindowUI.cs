using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PixelWorkshopTheme;

[DisallowMultipleComponent, RequireComponent(typeof(ContentPopupUI)), DefaultExecutionOrder(220)]
public class SkillWindowUI : MonoBehaviour
{
    public const int EquippedSlotCount = 5;
    public const int PreviewSkillsPerCategory = 5;
    [SerializeField] SkillCatalog catalog;
    sealed class NodeView
    {
        public SkillTreeNode node;
        public RectTransform root;
        public SkillTreeCircle frame;
        public Image icon;
        public TMP_Text title, rank;
    }
    sealed class EdgeView
    {
        public SkillTreeNode from, to;
        public readonly Image[] parts = new Image[3];
    }
    readonly List<NodeView> nodes = new List<NodeView>();
    readonly List<EdgeView> edges = new List<EdgeView>();
    readonly RectTransform[] columns = new RectTransform[3];
    readonly Button[] tabs = new Button[3], slots = new Button[5];
    readonly Image[] slotIcons = new Image[5];
    ContentPopupUI popup;
    PlayerSkillManager manager;
    RectTransform root, equippedPanel, tabBar, toolbar, viewport, board, detailPanel, actionRow;
    ScrollRect scroll;
    TMP_Text detailTitle, detailDescription, condition, combatStatus, pointsLabel;
    Image detailIcon;
    Button invest, equip, unequip, reset, detailToggle;
    SkillTreeNode selected;
    int selectedSlot, selectedCategory;
    bool confirmingReset, detailsExpanded;
    Vector2 lastSize;
    float nextRefresh;
    void OnDisable() { Unsubscribe(); }
    void OnDestroy() { Unsubscribe(); }
    void Unsubscribe() { if (manager != null) manager.SkillsChanged -= Refresh; }
    public void Open()
    {
        popup = GetComponent<ContentPopupUI>(); popup.Open("스킬 트리");
        if (popup.ContentRoot == null) return;
        Unsubscribe(); manager = FindAnyObjectByType<PlayerSkillManager>();
        if (manager != null && manager.EnsureInitialized()) { catalog = manager.catalog; manager.SkillsChanged += Refresh; }
        Build(); selected = selected ?? SkillTreeDefinition.ForSkill("sweep_intro_basic");
        confirmingReset = detailsExpanded = false;
        popup.ShowContent(root); Canvas.ForceUpdateCanvases(); lastSize = Vector2.zero; Layout(); Refresh();
        scroll.StopMovement(); scroll.verticalNormalizedPosition = 1;
    }
    public void OpenCategory(int category) { Open(); SelectCategory(Mathf.Clamp(category, 0, 2)); }
    public void OpenSlot(int slot) { Open(); SelectSlot(Mathf.Clamp(slot, 0, 4)); }
    void SelectSlot(int slot)
    {
        selectedSlot = slot; confirmingReset = false;
        var skill = manager != null ? manager.GetEquipped(slot) : null;
        if (skill != null) { selected = SkillTreeDefinition.ForSkill(skill.skillId); selectedCategory = (int)skill.category; }
        lastSize = Vector2.zero; Layout(); Refresh();
    }
    void SelectCategory(int category)
    {
        selectedCategory = category; confirmingReset = false;
        foreach (var node in SkillTreeDefinition.Nodes) if ((int)node.category == category) { selected = node; break; }
        lastSize = Vector2.zero; Layout(); Refresh(); scroll.StopMovement(); scroll.verticalNormalizedPosition = 1;
    }
    void LateUpdate()
    {
        if (root == null || !root.gameObject.activeInHierarchy) return;
        Layout(); if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + .15f; Refresh(); }
    }
    void Build()
    {
        if (root != null) return;
        root = Rect("SkillWindow", popup.ContentRoot);
        equippedPanel = Rect("EquippedPanel", root);
        var slotRow = Rect("Slots", equippedPanel); Stretch(slotRow);
        for (int i = 0; i < 5; i++)
        {
            int slot = i;
            slots[i] = Button("EquippedSlot_" + (i + 1), slotRow, "", 0, 0, 60, 48, () => SelectSlot(slot));
            slotIcons[i] = Icon("Icon", slots[i].transform, Sprite("lock"), 14, 4, 32, 32);
            var label = slots[i].GetComponentInChildren<TMP_Text>();
            Box(label.rectTransform, 3, 31, 12, 14); FitTextSize(label, 11);
        }
        tabBar = Rect("TreeTabs", root);
        for (int i = 0; i < 3; i++)
        { int c = i; tabs[i] = Button("Tab_" + i, tabBar, "", 0, 0, 108, 42, () => SelectCategory(c)); }
        toolbar = Rect("TreeTools", root);
        pointsLabel = Text("TreePoints", toolbar, "", 11, 0, 0, 228, 24); pointsLabel.color = Muted;
        reset = Button("ResetTree", toolbar, "트리 초기화", 240, 0, 120, 28, ResetSelected);
        FitTextSize(reset.GetComponentInChildren<TMP_Text>(), 11);
        var area = Rect("SkillScroll", root); Stretch(area);
        scroll = area.gameObject.AddComponent<ScrollRect>();
        viewport = Rect("Viewport", area); viewport.gameObject.AddComponent<RectMask2D>();
        var hit = viewport.gameObject.AddComponent<Image>(); hit.color = new Color(Shade.r, Shade.g, Shade.b, .14f);
        board = Rect("Trees", viewport); board.anchorMin = board.anchorMax = board.pivot = new Vector2(0, 1);
        scroll.viewport = viewport; scroll.content = board; scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 60;
        for (int c = 0; c < 3; c++) columns[c] = Rect("Tree_" + c, board);
        foreach (var node in SkillTreeDefinition.Nodes)
        foreach (string parent in node.parents)
        {
            var edge = new EdgeView { from = SkillTreeDefinition.Find(parent), to = node };
            var link = Rect("Link_" + parent + "_" + node.id, columns[(int)node.category]); Stretch(link);
            for (int p = 0; p < 3; p++)
            { edge.parts[p] = Rect("Segment_" + p, link).gameObject.AddComponent<Image>(); edge.parts[p].raycastTarget = false; }
            edges.Add(edge);
        }
        foreach (var node in SkillTreeDefinition.Nodes)
        {
            var view = new NodeView { node = node, root = Rect("Node_" + node.id, columns[(int)node.category]) };
            var frameRect = Rect("Circle", view.root); float size = node.IsActive ? 48 : 44;
            Box(frameRect, (100 - size) / 2, 0, size, size);
            view.frame = frameRect.gameObject.AddComponent<SkillTreeCircle>();
            var button = view.root.gameObject.AddComponent<Button>(); button.targetGraphic = view.frame; button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { selected = node; selectedCategory = (int)node.category; confirmingReset = false; Refresh(); });
            view.icon = Icon("Icon", view.root, null, 34, 7, 32, 32);
            view.title = Text("Name", view.root, node.title, 12, 0, 52, 100, 20, TextAlignmentOptions.Top);
            view.title.textWrappingMode = TextWrappingModes.Normal;
            view.rank = Text("Rank", view.root, "", 11, 0, 72, 100, 16, TextAlignmentOptions.Center); view.rank.color = Muted;
            nodes.Add(view);
        }
        detailPanel = Rect("SkillDetails", root);
        detailIcon = Icon("Icon", detailPanel, null, 0, 9, 36, 36);
        detailTitle = Text("Title", detailPanel, "", 14, 44, 8, 240, 38); detailTitle.textWrappingMode = TextWrappingModes.Normal;
        detailToggle = Button("ToggleDetails", detailPanel, "자세히", 292, 8, 68, 36,
            () => { detailsExpanded = !detailsExpanded; lastSize = Vector2.zero; Layout(); });
        FitTextSize(detailToggle.GetComponentInChildren<TMP_Text>(), 11);
        detailDescription = Text("Description", detailPanel, "", 12, 0, 54, 360, 58); detailDescription.textWrappingMode = TextWrappingModes.Normal;
        condition = Text("Condition", detailPanel, "", 11, 0, 116, 360, 32); condition.textWrappingMode = TextWrappingModes.Normal; condition.color = Muted;
        combatStatus = Text("CombatStatus", detailPanel, "", 10, 0, 151, 360, 18); combatStatus.color = Muted;
        actionRow = Rect("Actions", detailPanel);
        invest = Button("Invest", actionRow, "해금 · 1P", 0, 0, 114, 44, () => { if (selected != null) manager?.InvestNode(selected.id); Refresh(); });
        equip = Button("Equip", actionRow, "장착", 123, 0, 114, 44, () => { if (selected?.skillId != null) manager?.Equip(selected.skillId, selectedSlot); Refresh(); }, "green");
        unequip = Button("Unequip", actionRow, "해제", 246, 0, 114, 44, () => { manager?.Unequip(selectedSlot); Refresh(); });
        foreach (var action in new[] { invest, equip, unequip }) FitTextSize(action.GetComponentInChildren<TMP_Text>(), 11);
    }
    void ResetSelected()
    {
        if (manager == null || !manager.CanResetTree) return;
        if (!confirmingReset) { confirmingReset = true; Refresh(); return; }
        manager.ResetTree((SkillCategory)selectedCategory); confirmingReset = false; Refresh();
    }
    void Refresh()
    {
        if (root == null || !root.gameObject.activeInHierarchy) return;
        bool ready = manager != null && manager.EnsureInitialized();
        for (int c = 0; c < 3; c++)
        {
            Caption(tabs[c], SkillTreeDefinition.CategoryNames[c] + "  " + (ready ? manager.TreePoints((SkillCategory)c) : 0) + "P");
            Frame(tabs[c].GetComponent<Image>(), c == selectedCategory ? "green" : "paper");
            tabs[c].GetComponentInChildren<TMP_Text>().color = c == selectedCategory ? PixelWorkshopTheme.Light : Ink;
        }
        pointsLabel.text = ready ? $"사용 가능 {manager.TreePoints((SkillCategory)selectedCategory)}P · 누적 {manager.TreeEarned((SkillCategory)selectedCategory)}P" : "불러오는 중";
        foreach (var view in nodes)
        {
            int rank = ready ? manager.NodeRank(view.node.id) : 0;
            bool available = ready && manager.InvestmentBlock(view.node.id) == null;
            view.frame.color = rank > 0 ? Green : Shade;
            view.frame.SetStyle(rank > 0, selected == view.node);
            view.icon.sprite = view.node.IsActive ? SkillIcon(catalog != null ? catalog.Find(view.node.skillId) : null) : PassiveIcon(view.node.passive);
            view.icon.enabled = view.icon.sprite != null;
            view.icon.color = rank > 0 || available ? Color.white : new Color(1, 1, 1, .45f);
            view.rank.text = rank + " / " + view.node.maxRank;
        }
        foreach (var edge in edges)
        foreach (var segment in edge.parts)
            segment.color = ready && manager.NodeRank(edge.from.id) > 0 && manager.NodeRank(edge.to.id) > 0 ? Green : Shade;
        for (int i = 0; i < 5; i++)
        {
            var data = ready ? manager.GetEquipped(i) : null;
            slotIcons[i].sprite = SkillIcon(data); slotIcons[i].enabled = slotIcons[i].sprite != null;
            Caption(slots[i], (i + 1).ToString());
            Frame(slots[i].GetComponent<Image>(), i == selectedSlot ? "green" : "paper");
            slots[i].GetComponentInChildren<TMP_Text>().color = i == selectedSlot ? PixelWorkshopTheme.Light : Ink;
        }
        reset.interactable = ready && manager.CanResetTree && manager.TreeSpent((SkillCategory)selectedCategory) > 0;
        Caption(reset, confirmingReset ? "확인 · 초기화" : "트리 초기화");
        unequip.interactable = ready && manager.GetEquipped(selectedSlot) != null; Caption(unequip, (selectedSlot + 1) + "번 해제");
        if (!ready || selected == null) { detailTitle.text = "스킬 정보를 불러올 수 없습니다."; invest.interactable = equip.interactable = false; return; }
        int current = manager.NodeRank(selected.id);
        var skill = selected.IsActive ? catalog.Find(selected.skillId) : null;
        detailIcon.sprite = selected.IsActive ? SkillIcon(skill) : PassiveIcon(selected.passive); detailIcon.enabled = detailIcon.sprite != null;
        detailTitle.text = selected.title + "\n" + (selected.IsActive ? "액티브" : "패시브") + " · " + current + "/" + selected.maxRank;
        detailDescription.text = skill != null ? skill.description + $"\n재사용 {skill.cooldown:0.#}초 · 최대 {skill.targetCount}명" :
            "현재: " + selected.EffectAt(current) + (current < selected.maxRank ? "\n다음: " + selected.EffectAt(current + 1) : "\n최대 단계입니다.");
        string block = manager.InvestmentBlock(selected.id);
        int equippedIndex = selected.IsActive ? manager.EquippedIndex(selected.skillId) : -1;
        condition.text = manager.LastProgressError ?? (confirmingReset ? $"초기화 시 {manager.TreeSpent((SkillCategory)selectedCategory)}P 환급 · 해당 계열 장착 해제" :
            current > 0 && selected.IsActive ? equippedIndex >= 0 ? $"{equippedIndex + 1}번 슬롯에 장착 중" : "해금 완료 · 장착 가능" : block ?? "1P로 투자 가능");
        invest.interactable = block == null;
        Caption(invest, selected.IsActive ? current > 0 ? "해금 완료" : "해금 · 1P" : "강화 · 1P");
        equip.interactable = selected.IsActive && current > 0 && equippedIndex < 0;
        Caption(equip, equippedIndex >= 0 ? (equippedIndex + 1) + "번 장착 중" : (selectedSlot + 1) + "번 장착");
        combatStatus.text = manager.IsCasting ? "스킬 행동 중" : manager.CanResetTree ? "초기화 시 포인트 환급" : "전투 중 초기화 불가";
    }
    static Vector2 NodePosition(SkillTreeNode node, float width) => new Vector2(width * (.5f + node.branch * .28f), -(44 + node.tier * 200 + (node.IsActive ? 0 : 100)));
    void Layout()
    {
        if (root == null) return;
        var parent = (RectTransform)root.parent;
        float scale = Mathf.Min(parent.rect.width / 360, parent.rect.height / 520);
        if (scale <= 0) return;
        Vector2 size = parent.rect.size / scale;
        root.localScale = Vector3.one * scale; Box(root, 0, 0, size.x, size.y);
        if (size == lastSize) return; lastSize = size;
        float width = size.x, details = detailsExpanded ? 290 : 190;
        Box(equippedPanel, 0, 0, width, 48); Box(tabBar, 0, 56, width, 42); Box(toolbar, 0, 105, width, 28);
        Cells(slots, width, 48); Cells(tabs, width, 42);
        Box(pointsLabel.rectTransform, 0, 0, width - 132, 28); Box((RectTransform)reset.transform, width - 126, 0, 126, 28);
        Stretch(viewport, 0, details + 8, 0, 142);
        Box(detailPanel, 0, size.y - details, width, details);
        Box(detailTitle.rectTransform, 44, 8, width - 128, 40); Box((RectTransform)detailToggle.transform, width - 76, 8, 76, 36);
        Box(detailDescription.rectTransform, 0, 54, width, detailsExpanded ? 124 : 50);
        Box(condition.rectTransform, 0, detailsExpanded ? details - 108 : 108, width, detailsExpanded ? 38 : 32);
        combatStatus.gameObject.SetActive(detailsExpanded); Box(combatStatus.rectTransform, 0, details - 68, width, 18);
        Box(actionRow, 0, details - 44, width, 44); Cells(new[] { invest, equip, unequip }, width, 44);
        Caption(detailToggle, detailsExpanded ? "접기" : "자세히");
        bool wide = width >= 1000; float columnWidth = wide ? width / 3 : width;
        float height = 0;
        foreach (var node in SkillTreeDefinition.Nodes) if (wide || (int)node.category == selectedCategory) height = Mathf.Max(height, -NodePosition(node, columnWidth).y + 112);
        board.sizeDelta = new Vector2(width, height);
        for (int c = 0; c < 3; c++) { columns[c].gameObject.SetActive(wide || c == selectedCategory); Box(columns[c], wide ? c * columnWidth : 0, 0, columnWidth, height); }
        foreach (var view in nodes)
        { var p = NodePosition(view.node, columnWidth); Box(view.root, p.x - 50, -p.y - 24, 100, 102); }
        foreach (var edge in edges)
        {
            var a = NodePosition(edge.from, columnWidth); var b = NodePosition(edge.to, columnWidth);
            float from = -a.y + 68, to = -b.y - 28, middle = Mathf.Round((from + to) / 2);
            Box(edge.parts[0].rectTransform, Mathf.Round(a.x), from, 2, Mathf.Max(0, middle - from));
            Box(edge.parts[1].rectTransform, Mathf.Min(a.x, b.x), middle, Mathf.Max(2, Mathf.Abs(a.x - b.x)), 2);
            Box(edge.parts[2].rectTransform, Mathf.Round(b.x), middle, 2, Mathf.Max(0, to - middle));
        }
    }
    static void Cells(Button[] buttons, float width, float height)
    {
        float cell = width / buttons.Length;
        for (int i = 0; i < buttons.Length; i++) Box((RectTransform)buttons[i].transform, i * cell, 0, cell - 7, height);
    }
    static void Caption(Button button, string value) => button.GetComponentInChildren<TMP_Text>().text = value;
}
