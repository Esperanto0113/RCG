using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PixelWorkshopTheme;

// Presentation only: QuestManager owns progress, rewards, reset times and persistence.
[DisallowMultipleComponent, RequireComponent(typeof(ContentPopupUI))]
public sealed class QuestWindowUI : MonoBehaviour
{
    sealed class Row
    {
        public RectTransform root;
        public TMP_Text title, description, progress, reward;
        public Image fill;
        public Button claim;
        public Action action;
    }
    ContentPopupUI popup;
    QuestManager manager;
    RectTransform root, viewport, board, footer, summary, filterBar, rowsRoot;
    ScrollRect scroll;
    TMP_Text wallet, reset, activity, helper, rewardDetail, notice, idleLabel;
    Image activityFill;
    Button selectedRewardClaim, claimAll, idleClaim;
    readonly Button[] tabs = new Button[3], filters = new Button[3], milestones = new Button[4];
    readonly List<Row> rows = new List<Row>();
    int selectedTab, selectedCategory, selectedMilestone = 25;
    bool dirty = true, subscribed;
    float nextTick;
    string feedback = "";
    Vector2 lastSize = Vector2.zero;
    const float Width = 360, RowHeight = 112, FooterHeight = 92;
    public int SelectedTab => selectedTab;
    public int SelectedCategory => selectedCategory;
    public RectTransform PageRoot => root;
    QuestPeriod Period => selectedTab == 1 ? QuestPeriod.Weekly : QuestPeriod.Daily;
    bool Visible => root != null && root.gameObject.activeInHierarchy;

    public void Open()
    {
        popup = GetComponent<ContentPopupUI>();
        popup.Open("퀘스트 · 업적");
        if (popup.ContentRoot == null) return;
        Unsubscribe();
        manager = QuestManager.Instance;
        if (manager == null)
        {
            var player = FindAnyObjectByType<PlayerStats>();
            if (player != null) manager = player.GetComponent<QuestManager>() ?? player.gameObject.AddComponent<QuestManager>();
        }
        if (manager != null) { manager.Changed += MarkDirty; subscribed = true; }
        Build(); popup.ShowContent(root);
        feedback = ""; dirty = true; lastSize = Vector2.zero;
        Canvas.ForceUpdateCanvases(); Layout(); Refresh();
        scroll.StopMovement(); scroll.verticalNormalizedPosition = 1;
    }
    void Unsubscribe()
    {
        if (subscribed && manager != null) manager.Changed -= MarkDirty;
        subscribed = false;
    }
    void OnDisable() { Unsubscribe(); }
    void OnDestroy() { Unsubscribe(); }
    void MarkDirty() { dirty = true; }
    void LateUpdate()
    {
        if (!Visible) { Unsubscribe(); return; }
        Layout();
        if (dirty || Time.unscaledTime >= nextTick)
        { nextTick = Time.unscaledTime + 1; Refresh(); }
    }
    public void SelectTab(int tab)
    {
        selectedTab = Mathf.Clamp(tab, 0, 2); feedback = ""; selectedMilestone = 25;
        dirty = true; Refresh(); scroll.StopMovement(); scroll.verticalNormalizedPosition = 1;
    }
    public void SelectCategory(int category)
    {
        selectedCategory = Mathf.Clamp(category, 0, 2); feedback = "";
        dirty = true; Refresh(); scroll.StopMovement(); scroll.verticalNormalizedPosition = 1;
    }
    void Build()
    {
        if (root != null) return;
        root = Rect("QuestWindow", popup.ContentRoot); Stretch(root);
        viewport = Rect("QuestViewport", root); viewport.gameObject.AddComponent<RectMask2D>();
        var hit = viewport.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        board = Rect("QuestBoard", viewport);
        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport; scroll.content = board;
        scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 65;
        scroll.decelerationRate = .12f;
        var walletPanel = Panel("Wallet", board, 0, 0, Width, 32, "dark");
        wallet = Text("Balances", walletPanel.transform, "", 14, 12, 3, Width - 24, 26);
        wallet.color = PixelWorkshopTheme.Light;
        string[] labels = { "일일", "주간", "업적" };
        for (int i = 0; i < tabs.Length; i++)
        { int index = i; tabs[i] = Button("QuestTab_" + i, board, labels[i], i * 122, 40, 116, 44, () => SelectTab(index)); }
        reset = Text("ResetCountdown", board, "", 12, 4, 90, Width - 8, 20);
        summary = Panel("ActivitySummary", board, 0, 118, Width, 176).rectTransform;
        activity = Text("ActivityValue", summary, "", 17, 12, 6, Width - 24, 26);
        var track = Solid("ActivityTrack", summary, Shade, 12, 35, Width - 24, 8);
        activityFill = Solid("ActivityFill", track.transform, Green, 0, 0, 0, 8);
        for (int i = 0; i < milestones.Length; i++)
        {
            int threshold = (i + 1) * 25;
            milestones[i] = Button("Milestone_" + threshold, summary, "", 12 + i * 85, 50, 79, 44,
                () => { selectedMilestone = threshold; dirty = true; Refresh(); });
            milestones[i].GetComponentInChildren<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;
        }
        rewardDetail = Text("MilestoneReward", summary, "", 12, 12, 101, 224, 44);
        rewardDetail.textWrappingMode = TextWrappingModes.Normal;
        selectedRewardClaim = Button("ClaimMilestone", summary, "수령", 244, 101, 104, 44, ClaimMilestone, "green");
        helper = Text("ActivityHint", summary, "12개 중 10개 수령하면 활약도 100", 11, 12, 150, Width - 24, 20);
        helper.textWrappingMode = TextWrappingModes.Normal; helper.color = Muted;
        filterBar = Rect("AchievementFilters", board);
        string[] categories = { "쓸기", "닦기", "뿌리기" };
        for (int i = 0; i < filters.Length; i++)
        { int category = i; filters[i] = Button("AchievementFilter_" + i, filterBar, categories[i], i * 122, 0, 116, 44, () => SelectCategory(category)); }
        rowsRoot = Rect("QuestRows", board);
        footer = Rect("QuestFooter", root);
        notice = Text("QuestNotice", footer, "", 10, 4, 0, Width - 8, 30);
        notice.textWrappingMode = TextWrappingModes.Normal;
        idleClaim = Button("ClaimIdleReward", footer, "", 0, 34, 166, 52, ClaimIdle);
        idleLabel = idleClaim.GetComponentInChildren<TMP_Text>(); idleLabel.textWrappingMode = TextWrappingModes.Normal;
        FitTextSize(idleLabel, 12);
        claimAll = Button("ClaimAllQuests", footer, "모두 수령", 174, 34, 186, 52, ClaimAll, "green");
    }
    void Layout()
    {
        if (root == null || root.rect.size == lastSize) return;
        lastSize = root.rect.size;
        float scale = Mathf.Max(.1f, root.rect.width / Width);
        Stretch(viewport, 0, (FooterHeight + 8) * scale, 0, 0);
        board.localScale = Vector3.one * scale;
        board.anchorMin = board.anchorMax = board.pivot = new Vector2(0, 1);
        board.sizeDelta = new Vector2(Width, board.sizeDelta.y);
        footer.anchorMin = footer.anchorMax = footer.pivot = Vector2.zero;
        footer.anchoredPosition = Vector2.zero; footer.sizeDelta = new Vector2(Width, FooterHeight);
        footer.localScale = Vector3.one * scale;
    }
    void Refresh()
    {
        if (root == null) return;
        dirty = false;
        for (int i = 0; i < tabs.Length; i++) Selected(tabs[i], selectedTab == i);
        bool achievements = selectedTab == 2;
        summary.gameObject.SetActive(!achievements); filterBar.gameObject.SetActive(achievements);
        for (int i = 0; i < filters.Length; i++) Selected(filters[i], selectedCategory == i);
        Box(filterBar, 0, 118, Width, 44);
        float rowsTop = achievements ? 176 : 306;
        Box(rowsRoot, 0, rowsTop, Width, 0);
        if (manager == null)
        {
            wallet.text = "반짝 -    입장권 -"; reset.text = "퀘스트 정보를 불러오지 못했습니다.";
            notice.text = "창을 닫고 다시 열어주세요.";
            claimAll.interactable = idleClaim.interactable = selectedRewardClaim.interactable = false;
            return;
        }
        wallet.text = $"반짝 {manager.Sparkles:N0}    입장권 {manager.DungeonTickets:N0}";
        notice.text = !string.IsNullOrEmpty(manager.LastError) ? manager.LastError :
            !string.IsNullOrEmpty(feedback) ? feedback : manager.LastNotice;
        notice.color = string.IsNullOrEmpty(manager.LastError) ? Muted : Orange;
        idleLabel.text = "방치 수당\n" + Duration(TimeSpan.FromHours(Math.Max(0, manager.IdleHoursAvailable)));
        idleClaim.interactable = manager.IdleHoursAvailable >= 1.0 / 60;
        int count, ready = 0;
        if (achievements)
        {
            reset.text = "업적 보상은 해당 계열의 스킬 포인트입니다.";
            var data = manager.GetAchievements((SkillCategory)selectedCategory); count = data.Count;
            for (int i = 0; i < count; i++)
            {
                var item = data[i]; var row = GetRow(i); string id = item.id;
                SetRow(row, item.title, item.description, item.progress, item.target,
                    $"{CategoryName(selectedCategory)} +{item.points}P · {item.tier}/{item.tierCount}단계", item.complete, item.claimed,
                    () => Claim(() => manager.ClaimAchievement(id), "스킬 포인트를 받았습니다."));
                if (item.complete && !item.claimed) ready++;
            }
        }
        else
        {
            reset.text = "초기화까지 " + Duration(manager.TimeUntilReset(Period)) + (selectedTab == 0 ? " · 매일 04시" : " · 월요일 04시");
            int value = manager.Activity(Period);
            activity.text = (selectedTab == 0 ? "오늘의 활약도" : "주간 활약도") + $"  {value}/100";
            activityFill.rectTransform.sizeDelta = new Vector2((Width - 24) * Mathf.Clamp01(value / 100f), 8);
            bool selectedReady = false;
            foreach (var item in manager.GetMilestones(Period))
            {
                int index = item.threshold / 25 - 1;
                if (index < 0 || index >= milestones.Length) continue;
                string state = item.claimed ? "받음" : item.unlocked ? "수령 가능" : "미달성";
                milestones[index].GetComponentInChildren<TMP_Text>().text = item.threshold + "\n" + state;
                FitTextSize(milestones[index].GetComponentInChildren<TMP_Text>(), 12);
                Selected(milestones[index], item.threshold == selectedMilestone);
                if (item.unlocked && !item.claimed) ready++;
                if (item.threshold == selectedMilestone)
                {
                    rewardDetail.text = item.threshold + " 활약도 보상\n" + item.description;
                    selectedReady = item.unlocked && !item.claimed;
                    selectedRewardClaim.GetComponentInChildren<TMP_Text>().text = item.claimed ? "수령 완료" : item.unlocked ? "수령" : "미달성";
                }
            }
            selectedRewardClaim.interactable = selectedReady;
            var data = manager.GetQuests(Period); count = data.Count;
            for (int i = 0; i < count; i++)
            {
                var item = data[i]; string id = item.id; var period = Period;
                SetRow(GetRow(i), item.title, item.description, item.progress, item.target,
                    $"활약도 +{item.activity}", item.complete, item.claimed,
                    () => Claim(() => manager.ClaimQuest(period, id), "활약도를 받았습니다."));
                if (item.complete && !item.claimed) ready++;
            }
        }
        for (int i = 0; i < rows.Count; i++) rows[i].root.gameObject.SetActive(i < count);
        rowsRoot.sizeDelta = new Vector2(Width, count * RowHeight);
        board.sizeDelta = new Vector2(Width, rowsTop + count * RowHeight + 8);
        claimAll.interactable = ready > 0;
        claimAll.GetComponentInChildren<TMP_Text>().text = ready > 0 ? $"모두 수령 ({ready})" : "수령할 보상 없음";
        FitTextSize(claimAll.GetComponentInChildren<TMP_Text>(), 14);
    }
    Row GetRow(int index)
    {
        if (index < rows.Count) return rows[index];
        var row = new Row();
        row.root = Panel("QuestRow_" + index, rowsRoot, 0, index * RowHeight, Width, RowHeight - 8).rectTransform;
        row.title = Text("Title", row.root, "", 15, 12, 8, 242, 24);
        row.description = Text("Description", row.root, "", 12, 12, 33, 242, 38);
        row.description.textWrappingMode = TextWrappingModes.Normal;
        row.progress = Text("Progress", row.root, "", 11, 12, 73, 126, 18);
        row.reward = Text("Reward", row.root, "", 10, 140, 73, 208, 18, TextAlignmentOptions.MidlineRight);
        row.reward.color = Orange;
        var track = Solid("ProgressTrack", row.root, Shade, 12, 95, Width - 24, 3);
        row.fill = Solid("ProgressFill", track.transform, Green, 0, 0, 0, 3);
        row.claim = Button("Claim", row.root, "", 266, 18, 82, 48, () => row.action?.Invoke(), "green");
        FitTextSize(row.claim.GetComponentInChildren<TMP_Text>(), 13);
        rows.Add(row); return row;
    }
    static void SetRow(Row row, string title, string description, double progress, double target, string reward, bool complete, bool claimed, Action action)
    {
        row.title.text = title; row.description.text = description;
        row.progress.text = $"{Math.Min(progress, target):N0} / {target:N0}";
        row.reward.text = claimed ? "보상 수령 완료" : reward;
        row.fill.rectTransform.sizeDelta = new Vector2((Width - 24) * Mathf.Clamp01(target > 0 ? (float)(progress / target) : 0), 3);
        row.claim.interactable = complete && !claimed; row.action = action;
        row.claim.GetComponentInChildren<TMP_Text>().text = claimed ? "받음" : complete ? "수령" : "진행 중";
        row.title.color = claimed ? Muted : Ink;
    }
    void Claim(Func<bool> action, string success)
    {
        if (manager == null) return;
        feedback = action() ? success : string.IsNullOrEmpty(manager.LastError) ? "아직 수령할 수 없습니다." : manager.LastError;
        Refresh();
    }
    void ClaimMilestone() { Claim(() => manager.ClaimMilestone(Period, selectedMilestone), "활약도 단계 보상을 받았습니다."); }
    void ClaimIdle() { Claim(() => manager.ClaimIdleReward(), "방치 수당을 받았습니다."); }
    void ClaimAll()
    {
        if (manager == null) return;
        if (selectedTab == 2)
        {
            foreach (var item in manager.GetAchievements((SkillCategory)selectedCategory))
            {
                // One action collects every already-complete tier, stopping immediately on a failed save.
                for (int tier = item.tier; tier <= item.tierCount; tier++)
                {
                    var current = manager.GetAchievements((SkillCategory)selectedCategory).Find(a => a.id == item.id);
                    if (current == null || !current.complete || current.claimed) break;
                    if (!manager.ClaimAchievement(item.id)) { Refresh(); return; }
                }
            }
        }
        else manager.ClaimAll(Period);
        feedback = "수령 가능한 보상을 정산했습니다."; Refresh();
    }
    static string CategoryName(int category) => category == 0 ? "쓸기" : category == 1 ? "닦기" : "뿌리기";
    static string Duration(TimeSpan time)
    {
        if (time < TimeSpan.Zero) time = TimeSpan.Zero;
        return time.TotalDays >= 1 ? $"{(int)time.TotalDays}일 {time.Hours:00}:{time.Minutes:00}" : $"{time.Hours:00}:{time.Minutes:00}:{time.Seconds:00}";
    }
    static Image Solid(string name, Transform parent, Color color, float x, float y, float width, float height)
    {
        var image = Rect(name, parent).gameObject.AddComponent<Image>();
        image.color = color; image.raycastTarget = false; Box(image.rectTransform, x, y, width, height); return image;
    }
}
