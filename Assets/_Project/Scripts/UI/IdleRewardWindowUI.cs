using System;
using CleaningLoading;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PixelWorkshopTheme;

// Separate login reward screen. Existing atomic reward/save logic remains in QuestManager.
[DisallowMultipleComponent, RequireComponent(typeof(ContentPopupUI)), DefaultExecutionOrder(500)]
public sealed class IdleRewardWindowUI : MonoBehaviour
{
    const float Width = 360, BoardHeight = 326, FooterHeight = 92;
    QuestManager manager;
    ContentPopupUI popup;
    RectTransform root, viewport, board, footer;
    ScrollRect scroll;
    TMP_Text elapsed, stage, gold, experience, notice;
    Button claim;
    int observedSession = -1;
    float nextRefresh;
    string feedback;
    public RectTransform PageRoot => root;
    public bool IsOpen => root != null && root.gameObject.activeInHierarchy && popup != null && popup.IsOpen;

    void LateUpdate()
    {
        if (manager == null) { manager = QuestManager.Instance; observedSession = -1; }
        if (manager == null || !manager.Ensure()) return;
        if (popup == null) popup = GetComponent<ContentPopupUI>();
        // Let loading and other modal interactions finish before presenting a login reward.
        if (observedSession != manager.IdleRewardSession && CleaningSceneLoader.Active == null && (!popup.IsOpen || IsOpen))
        {
            observedSession = manager.IdleRewardSession;
            if (manager.IdleHoursAvailable >= 1.0 / 60) Open();
        }
        if (!IsOpen) return;
        Layout();
        if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + .5f; Refresh(); }
    }

    public void Open()
    {
        manager = QuestManager.Instance;
        if (manager == null || !manager.Ensure()) return;
        observedSession = manager.IdleRewardSession;
        popup = GetComponent<ContentPopupUI>();
        popup.Open("방치 보상", new Vector2(972, 1300));
        if (popup.ContentRoot == null) return;
        if (root == null) Build();
        popup.ShowContent(root);
        feedback = "";
        Canvas.ForceUpdateCanvases(); Layout(); Refresh();
        scroll.StopMovement(); scroll.verticalNormalizedPosition = 1;
    }

    void Build()
    {
        root = Rect("IdleRewardWindow", popup.ContentRoot); Stretch(root);
        viewport = Rect("IdleRewardViewport", root); viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        board = Rect("IdleRewardBoard", viewport);
        scroll = viewport.gameObject.AddComponent<ScrollRect>(); scroll.viewport = viewport; scroll.content = board;
        scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 65;
        Text("Welcome", board, "쉬는 동안 모은 보상", 16, 0, 0, Width, 26, TextAlignmentOptions.Center);
        var timePanel = Panel("IdleTimePanel", board, 0, 38, Width, 88, "dark");
        Text("IdleTimeTitle", timePanel.transform, "방치 시간", 12, 12, 10, Width - 24, 20, TextAlignmentOptions.Center).color = PixelWorkshopTheme.Light;
        elapsed = Text("IdleTime", timePanel.transform, "", 25, 12, 36, Width - 24, 40, TextAlignmentOptions.Center);
        elapsed.color = PixelWorkshopTheme.Light;
        stage = Text("RewardStage", board, "", 12, 0, 138, Width, 24, TextAlignmentOptions.Center);
        stage.color = Muted;
        var goldPanel = Panel("GoldReward", board, 0, 174, Width, 52);
        Icon("Coin", goldPanel.transform, Sprite("coin"), 12, 12, 28, 28);
        Text("GoldTitle", goldPanel.transform, "골드", 14, 48, 8, 66, 36);
        gold = Text("GoldAmount", goldPanel.transform, "", 18, 116, 8, 232, 36, TextAlignmentOptions.MidlineRight);
        var expPanel = Panel("ExperienceReward", board, 0, 236, Width, 52);
        Icon("ExperienceIcon", expPanel.transform, Sprite("exp"), 8, 6, 40, 40);
        Text("ExperienceTitle", expPanel.transform, "경험치", 14, 56, 8, 58, 36);
        experience = Text("ExperienceAmount", expPanel.transform, "", 18, 116, 8, 232, 36, TextAlignmentOptions.MidlineRight);
        Text("IdleLimit", board, "최대 12시간 · 1분부터 수령 가능", 11, 0, 298, Width, 24, TextAlignmentOptions.Center).color = Muted;
        footer = Rect("IdleRewardFooter", root);
        notice = Text("IdleRewardNotice", footer, "", 11, 4, 0, Width - 8, 32, TextAlignmentOptions.Center);
        notice.textWrappingMode = TextWrappingModes.Normal;
        claim = Button("ClaimIdleReward", footer, "보상 수령", 0, 38, Width, 52, Claim, "green");
    }

    void Layout()
    {
        if (root == null) return;
        float scale = Mathf.Max(.1f, root.rect.width / Width);
        Stretch(viewport, 0, (FooterHeight + 8) * scale, 0, 0);
        board.localScale = Vector3.one * scale;
        board.anchorMin = board.anchorMax = board.pivot = new Vector2(0, 1);
        board.sizeDelta = new Vector2(Width, BoardHeight);
        footer.anchorMin = footer.anchorMax = footer.pivot = Vector2.zero;
        footer.anchoredPosition = Vector2.zero; footer.sizeDelta = new Vector2(Width, FooterHeight);
        footer.localScale = Vector3.one * scale;
    }

    void Refresh()
    {
        var time = TimeSpan.FromHours(manager.IdleHoursAvailable);
        elapsed.text = $"{(int)time.TotalHours:00}시간 {time.Minutes:00}분 {time.Seconds:00}초";
        int highest = manager.IdleRewardStage;
        stage.text = $"최고 일반 스테이지 {(highest - 1) / 200 + 1}-{(highest - 1) % 200 + 1} 기준";
        var reward = manager.PreviewIdleReward();
        gold.text = "+" + Amount(reward.gold); experience.text = "+" + Amount(reward.experience);
        claim.interactable = manager.IdleHoursAvailable >= 1.0 / 60;
        notice.text = !string.IsNullOrEmpty(feedback) ? feedback : claim.interactable ? "" : "아직 수령할 방치 보상이 없습니다.";
        notice.color = string.IsNullOrEmpty(feedback) ? Muted : Orange;
    }

    void Claim()
    {
        if (!IsOpen || !claim.interactable) return;
        claim.interactable = false;
        if (manager.ClaimIdleReward()) { popup.Close(); return; }
        feedback = "보상을 저장하지 못했습니다. 다시 시도해주세요.";
        Refresh();
    }

    // Keep late-stage amounts inside a tappable mobile card without shrinking Korean labels.
    static string Amount(double value) => value < 1e9 ? value.ToString("N0") : value.ToString("0.###E+0");
}
