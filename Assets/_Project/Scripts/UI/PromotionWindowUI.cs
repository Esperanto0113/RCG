using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PixelWorkshopTheme;

// Presentation and entry points only. ChapterProgress owns every eligibility rule.
[DisallowMultipleComponent, RequireComponent(typeof(ContentPopupUI)), DefaultExecutionOrder(230)]
public sealed class PromotionWindowUI : MonoBehaviour
{
    ContentPopupUI popup;
    RectTransform root, header, viewport, board, footer, conditionOverlay, conditionPanel;
    ScrollRect scroll;
    RawImage hero;
    Image rankBadge, targetBadge, stageFill;
    TMP_Text rankTitle, rankSubtitle, targetTitle, targetMap, requirementStage, requirementBoss, requirementPrevious, readyCount, conditionTitle, requirements;
    readonly Button[] farming = new Button[3], challenges = new Button[2];
    readonly Button[] journey = new Button[16];
    Button conditionClose;
    PlayerController player;
    int selectedChapter, conditionChapter;
    EncounterMode conditionMode;
    GameObject conditionSource;
    Vector2 lastSize;
    public RectTransform PageRoot => root;
    float nextRefresh;
    public void Open()
    {
        popup = GetComponent<ContentPopupUI>(); popup.Open("승급 · 자격증");
        if (popup.ContentRoot == null) return;
        selectedChapter = StageManager.Instance != null ? StageManager.Instance.Progress.Chapter : 0;
        Build(); conditionOverlay.gameObject.SetActive(false); popup.ShowContent(root);
        Canvas.ForceUpdateCanvases(); lastSize = Vector2.zero; Layout(); Refresh();
        scroll.StopMovement(); scroll.verticalNormalizedPosition = 1;
    }
    void LateUpdate()
    {
        if (root == null || !root.gameObject.activeInHierarchy) return;
        Layout(); if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + .2f; Refresh(); }
    }
    void Build()
    {
        if (root != null) return;
        root = Rect("PromotionPage", popup.ContentRoot);
        header = Panel("CurrentCertificate", root, 0, 0, 360, 64, "dark").rectTransform;
        rankBadge = Icon("CurrentRankBadge", header, null, 8, 10, 44, 44);
        rankSubtitle = Text("CurrentRankCaption", header, "보유 자격증", 11, 62, 6, 286, 18); rankSubtitle.color = PixelWorkshopTheme.Light;
        rankTitle = Text("CurrentRankName", header, "", 14, 62, 27, 286, 30); rankTitle.color = PixelWorkshopTheme.Light;
        viewport = Rect("ChapterViewport", root); viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        board = Rect("ChapterList", viewport);
        scroll = viewport.gameObject.AddComponent<ScrollRect>(); scroll.viewport = viewport; scroll.content = board;
        scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 60;
        hero = Rect("TargetChapterArt", board).gameObject.AddComponent<RawImage>(); Box(hero.rectTransform, 0, 0, 360, 126); hero.raycastTarget = false;
        var shade = Rect("ArtShade", hero.transform).gameObject.AddComponent<Image>(); Stretch(shade.rectTransform); shade.color = new Color(.04f,.07f,.05f,.72f); shade.raycastTarget = false;
        Text("TargetCaption", hero.transform, "선택한 승급 목표", 11, 12, 13, 270, 22).color = PixelWorkshopTheme.Light;
        targetTitle = Text("TargetCertificate", hero.transform, "", 17, 12, 43, 280, 30); targetTitle.color = PixelWorkshopTheme.Light;
        targetMap = Text("TargetMap", hero.transform, "", 12, 12, 86, 310, 24); targetMap.color = PixelWorkshopTheme.Light;
        targetBadge = Icon("TargetBadge", hero.transform, null, 300, 18, 48, 48);
        Text("PreparationTitle", board, "도전 준비", 15, 0, 140, 200, 24);
        readyCount = Text("ReadyCount", board, "", 11, 230, 140, 130, 24, TextAlignmentOptions.MidlineRight); readyCount.color = Muted;
        requirementPrevious = Text("RequirementPrevious", board, "", 12, 0, 172, 360, 24);
        requirementStage = Text("RequirementStage", board, "", 13, 0, 205, 360, 32);
        requirementBoss = Text("RequirementBoss", board, "", 12, 0, 242, 360, 42); requirementBoss.textWrappingMode = TextWrappingModes.Normal;
        var track = Rect("StageTrack", board).gameObject.AddComponent<Image>(); Box(track.rectTransform, 0, 291, 360, 5); track.color = Shade; track.raycastTarget = false;
        stageFill = Rect("StageFill", track.transform).gameObject.AddComponent<Image>(); stageFill.color = Green; stageFill.raycastTarget = false;
        for (int i = 0; i < 2; i++)
        { int index = i; challenges[i] = Button("Challenge_" + i, board, "", i * 184, 310, 176, 44,
            () => Challenge(selectedChapter, index == 0 ? EncounterMode.ChapterBoss : EncounterMode.Promotion)); FitTextSize(challenges[i].GetComponentInChildren<TMP_Text>(), 12); }
        Text("JourneyTitle", board, "자격증 여정", 15, 0, 374, 220, 24);
        Text("JourneyHint", board, "선택해서 조건 보기", 11, 224, 374, 136, 24, TextAlignmentOptions.MidlineRight).color = Muted;
        for (int chapter = 0; chapter < journey.Length; chapter++)
        {
            int index = chapter;
            journey[chapter] = Button("ChapterCard_" + chapter, board, "", (chapter % 4) * 92, 412 + (chapter / 4) * 90, 84, 82,
                () => { selectedChapter = index; Refresh(); scroll.verticalNormalizedPosition = 1; });
            Icon("Badge", journey[chapter].transform, Badge(chapter), 24, 5, 36, 36);
            var label = journey[chapter].GetComponentInChildren<TMP_Text>(); Box(label.rectTransform, 3, 44, 78, 32); label.textWrappingMode = TextWrappingModes.Normal; FitTextSize(label, 11);
        }
        footer = Rect("FarmingControls", root);
        farming[0] = Button("ReturnToFarm", footer, "일반전 복귀", 0, 0, 114, 44, () => Farm(0), "green");
        farming[1] = Button("FarmPrevious", footer, "이전 단계", 123, 0, 114, 44, () => Farm(-1));
        farming[2] = Button("FarmFrontier", footer, "최신 단계", 246, 0, 114, 44, () => Farm(1));
        foreach (var button in farming) FitTextSize(button.GetComponentInChildren<TMP_Text>(), 12);
        BuildConditions();
    }
    public static Sprite Badge(int rank) => Sprite(rank < 0 ? "rank-trainee" : $"rank-{Mathf.Clamp(rank, 0, 15):00}");
    void Layout()
    {
        if (root == null) return;
        var parent = (RectTransform)root.parent;
        float scale = Mathf.Min(parent.rect.width / 360, parent.rect.height / 520);
        if (scale <= 0) return;
        Vector2 size = parent.rect.size / scale;
        root.localScale = Vector3.one * scale; Box(root, 0, 0, size.x, size.y);
        if (size == lastSize) return; lastSize = size;
        Box(header, 0, 0, size.x, 64); Box(rankTitle.rectTransform, 62, 27, size.x - 74, 30);
        Stretch(viewport, 0, 58, 0, 76);
        board.anchorMin = board.anchorMax = board.pivot = new Vector2(0, 1);
        board.localScale = Vector3.one * (size.x / 360); board.sizeDelta = new Vector2(360, 778);
        Box(footer, 0, size.y - 44, size.x, 44);
        for (int i = 0; i < 3; i++) Box((RectTransform)farming[i].transform, i * size.x / 3, 0, size.x / 3 - 7, 44);
        float dialogHeight = Mathf.Min(430, size.y - 24);
        conditionPanel.anchorMin = conditionPanel.anchorMax = conditionPanel.pivot = new Vector2(.5f, .5f);
        conditionPanel.anchoredPosition = Vector2.zero; conditionPanel.sizeDelta = new Vector2(Mathf.Min(360, size.x - 16), dialogHeight);
        Box(conditionTitle.rectTransform, 12, 12, conditionPanel.rect.width - 24, 40);
        Box(requirements.rectTransform, 12, 62, conditionPanel.rect.width - 24, dialogHeight - 128);
        Box((RectTransform)conditionClose.transform, 12, dialogHeight - 56, conditionPanel.rect.width - 24, 44);
    }
    // Empty means eligible now. This is called again on click, so stale visuals cannot bypass progression.
    public string BlockReason(int chapter, EncounterMode mode)
    {
        var manager = StageManager.Instance;
        if (manager == null) return "전투 정보를 불러오는 중입니다.";
        var progress = manager.Progress;
        var definition = ChapterCatalog.Get(chapter);
        if (chapter == 0 && mode == EncounterMode.ChapterBoss)
            return "자격시험장은 별도의 보스전이 없습니다.\n튜토리얼 승급전을 완료하면 정식 자격증을 받습니다.";
        if (chapter <= progress.Rank)
            return definition.Certificate + "은 이미 취득했습니다.\n완료한 챕터의 도전은 종료되었습니다.";
        if (chapter > progress.Chapter)
            return "아직 진입할 수 없는 챕터입니다.\n\n[미달] " + ChapterCatalog.Get(chapter - 1).Certificate + " 취득\n이전 챕터의 승급전을 완료하세요.\n\n" +
                "진입 후 필요한 조건\n일반 스테이지 200개 클리어" + (mode == EncounterMode.Promotion ? "\n챕터 보스 처치" : "");
        if (progress.Completed) return "모든 자격증을 취득했습니다.";
        if (mode == EncounterMode.ChapterBoss && progress.BossCleared)
            return "이 챕터의 보스를 이미 처치했습니다.\n승급전에 도전하여 다음 자격증을 취득하세요.";
        if (chapter > 0 && (progress.Cleared < ChapterProgress.StagesPerChapter ||
            mode == EncounterMode.Promotion && !progress.BossCleared))
            return "아직 도전할 수 없습니다.\n\n" +
                $"{(progress.Cleared >= 200 ? "[완료]" : "[미달]")} 일반 스테이지 {progress.Cleared}/200 클리어\n" +
                (mode == EncounterMode.Promotion ? $"{(progress.BossCleared ? "[완료]" : "[미달]")} 챕터 보스 처치\n{definition.Boss}\n" : "") +
                "\n조건을 달성하면 도전할 수 있습니다.";
        if (manager.IsTransitioning) return "전투 전환 중입니다.\n전환이 끝난 뒤 다시 도전하세요.";
        if (manager.Mode != EncounterMode.Normal)
            return manager.Mode == mode ? "이미 해당 도전이 진행 중입니다." : "현재 도전을 진행 중입니다.\n일반전으로 복귀한 뒤 도전하세요.";
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        if (player == null || player.currentState == PlayerController.PlayerState.Dead ||
            player.currentState == PlayerController.PlayerState.Paused)
            return "전투를 시작하거나 사망 복구가 끝난 뒤 도전하세요.";
        if (!(mode == EncounterMode.ChapterBoss ? progress.CanChallengeBoss : progress.CanPromote))
            return "현재 도전 조건을 충족하지 못했습니다.";
        return "";
    }

    public void Refresh()
    {
        if (root == null || !root.gameObject.activeInHierarchy) return;
        var manager = StageManager.Instance;
        if (manager == null) { rankTitle.text = "불러오는 중"; return; }
        var progress = manager.Progress; var definition = ChapterCatalog.Get(selectedChapter);
        rankBadge.sprite = Badge(progress.Rank); rankBadge.enabled = rankBadge.sprite != null;
        rankTitle.text = progress.Rank < 0 ? "수습 청소부" : ChapterCatalog.Get(progress.Rank).Certificate;
        rankSubtitle.text = progress.Completed ? "모든 자격증 취득 완료" : "보유 자격증";
        targetTitle.text = definition.Certificate; targetMap.text = definition.Title + " · " + definition.PromotionMap;
        targetBadge.sprite = Badge(selectedChapter); targetBadge.enabled = targetBadge.sprite != null;
        hero.texture = ChapterArtLibrary.Background(selectedChapter, EncounterMode.Promotion);
        if (hero.texture != null)
        {
            float fraction = Mathf.Min(1, (360f / 126) / ((float)hero.texture.width / hero.texture.height));
            hero.uvRect = new Rect((1 - fraction) / 2, 0, fraction, 1);
        }
        bool earned = selectedChapter <= progress.Rank, current = selectedChapter == progress.Chapter;
        bool previous = selectedChapter == 0 || selectedChapter - 1 <= progress.Rank;
        int cleared = earned ? 200 : current ? progress.Cleared : 0;
        bool stageReady = selectedChapter == 0 || cleared >= 200;
        bool bossReady = selectedChapter == 0 || earned || current && progress.BossCleared;
        requirementPrevious.text = previous ? "[완료] 이전 자격 조건" : "[미달] " + ChapterCatalog.Get(selectedChapter - 1).Certificate;
        requirementPrevious.color = previous ? Muted : Orange;
        requirementStage.text = selectedChapter == 0 ? "첫 실기시험 · 정식 청소부 자격 취득" : $"{(stageReady ? "[완료]" : "[미달]")} 일반 스테이지 {cleared}/200";
        requirementBoss.text = selectedChapter == 0 ? "시험 상대 · " + definition.PromotionBoss : $"{(bossReady ? "[완료]" : "[미달]")} 챕터 보스 처치\n{definition.Boss}";
        requirementStage.color = stageReady ? Muted : Ink; requirementBoss.color = bossReady ? Muted : Ink;
        readyCount.text = earned ? "취득 완료" : selectedChapter == 0 ? "튜토리얼 시험" : $"{(previous ? 1 : 0) + (stageReady ? 1 : 0) + (bossReady ? 1 : 0)} / 3 충족";
        Box(stageFill.rectTransform, 0, 0, 360 * (selectedChapter == 0 ? earned ? 1 : 0 : cleared / 200f), 5);
        for (int i = 0; i < 2; i++)
        {
            var mode = i == 0 ? EncounterMode.ChapterBoss : EncounterMode.Promotion;
            bool done = i == 0 ? selectedChapter > 0 && (earned || current && progress.BossCleared) : earned;
            string block = BlockReason(selectedChapter, mode); bool ready = !done && block.Length == 0;
            challenges[i].name = (i == 0 ? "ChapterBossChallenge_" : "PromotionChallenge_") + selectedChapter;
            challenges[i].interactable = !done;
            Frame(challenges[i].GetComponent<Image>(), ready ? "green" : "paper");
            var label = challenges[i].GetComponentInChildren<TMP_Text>(); label.color = ready ? PixelWorkshopTheme.Light : Muted;
            label.text = (i == 0 ? "보스전" : "승급전") + (done ? " · 완료" : ready ? " 도전" : " · 조건 보기");
        }
        for (int c = 0; c < journey.Length; c++)
        {
            Selected(journey[c], c == selectedChapter);
            string title = ChapterCatalog.Get(c).Certificate.Replace(" 청소 기술자격증", "");
            journey[c].GetComponentInChildren<TMP_Text>().text = title + "\n" + (c <= progress.Rank ? "취득" : c == progress.Chapter ? "도전 준비" : "잠김");
            journey[c].transform.Find("Badge").GetComponent<Image>().color = c <= progress.Chapter ? Color.white : new Color(1,1,1,.45f);
        }
        bool canFarm = progress.Chapter > 0 && !manager.IsTransitioning;
        farming[0].interactable = canFarm && manager.Mode != EncounterMode.Normal;
        farming[1].interactable = canFarm && manager.Mode == EncounterMode.Normal && progress.Stage > 1;
        farming[2].interactable = canFarm && manager.Mode == EncounterMode.Normal && progress.Stage < Mathf.Min(200, progress.Cleared + 1);
        if (conditionOverlay.gameObject.activeSelf)
        {
            string reason = BlockReason(conditionChapter, conditionMode);
            requirements.text = ChapterCatalog.Get(conditionChapter).Certificate + "\n\n" + (reason.Length > 0 ? reason : "조건을 모두 달성했습니다. 도전 버튼을 눌러주세요.");
        }
    }
    void Challenge(int chapter, EncounterMode mode)
    {
        string reason = BlockReason(chapter, mode);
        if (reason.Length == 0 && StageManager.Instance.Challenge(mode)) { popup.Close(); return; }
        conditionChapter = chapter; conditionMode = mode;
        conditionTitle.text = (mode == EncounterMode.ChapterBoss ? "보스전" : "승급전") + " · 도전 조건";
        conditionSource = UnityEngine.EventSystems.EventSystem.current != null ? UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject : null;
        conditionOverlay.gameObject.SetActive(true); Refresh();
        if (reason.Length == 0) requirements.text = "전투 준비 중입니다. 잠시 후 다시 도전하세요.";
        if (UnityEngine.EventSystems.EventSystem.current != null) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(conditionClose.gameObject);
    }
    void BuildConditions()
    {
        conditionOverlay = Rect("ChallengeConditions", root); Stretch(conditionOverlay);
        var shade = conditionOverlay.gameObject.AddComponent<Image>(); shade.color = new Color(0,0,0,.64f);
        conditionPanel = Panel("ConditionPanel", conditionOverlay, 0,0, 360, 430).rectTransform; conditionPanel.GetComponent<Image>().raycastTarget = true;
        conditionTitle = Text("ConditionTitle", conditionPanel, "", 17,12,12,336,40); conditionTitle.textWrappingMode = TextWrappingModes.Normal;
        requirements = Text("Requirements", conditionPanel, "", 14,12,62,336,302, TextAlignmentOptions.TopLeft); requirements.textWrappingMode = TextWrappingModes.Normal;
        conditionClose = Button("ConditionClose", conditionPanel, "확인 · 목록으로",12,374,336,44, () =>
        {
            conditionOverlay.gameObject.SetActive(false);
            if (conditionSource != null && conditionSource.activeInHierarchy && UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(conditionSource);
        }, "green");
        conditionOverlay.gameObject.SetActive(false);
    }
    void Farm(int direction)
    {
        var manager = StageManager.Instance; if (manager == null) return;
        int stage = direction == 1 ? Mathf.Min(200, manager.Progress.Cleared + 1) : direction == -1 ? manager.currentStage - 1 : manager.currentStage;
        if (manager.FarmStage(stage)) popup.Close();
    }
}
