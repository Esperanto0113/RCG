using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PixelWorkshopTheme;

// Certificate collection and encounter entry points. ChapterProgress owns every unlock.
[DisallowMultipleComponent, RequireComponent(typeof(ContentPopupUI)), DefaultExecutionOrder(230)]
public sealed class PromotionWindowUI : MonoBehaviour
{
    sealed class ChapterCard
    {
        public RectTransform root;
        public RawImage art;
        public Image shade, badge;
        public TMP_Text title, map, certificate, progress;
        public readonly Button[] actions = new Button[2];
        public readonly Image[] chains = new Image[2];
        public readonly Image[] lockPlates = new Image[2];
    }
    readonly ChapterCard[] cards = new ChapterCard[ChapterCatalog.All.Length];
    ContentPopupUI popup;
    RectTransform root, header, viewport, list, footer, conditionOverlay, conditionPanel;
    ScrollRect scroll;
    Image rankBadge;
    TMP_Text rankTitle, rankSubtitle, rankStatus, journey, conditionTitle, requirements;
    Button conditionClose;
    readonly Button[] farming = new Button[3];
    PlayerController player;
    float nextRefresh;
    Vector2 lastSize;
    int shownRank = int.MinValue;
    int conditionChapter;
    EncounterMode conditionMode;
    GameObject conditionSource;
    const float HeaderHeight = 250, FooterHeight = 86, CardHeight = 404, CardGap = 16;

    public void Open()
    {
        popup = GetComponent<ContentPopupUI>();
        popup.Open("승급 · 자격증");
        Build();
        conditionOverlay.gameObject.SetActive(false);
        popup.ShowContent(root);
        Canvas.ForceUpdateCanvases();
        Layout(); Refresh();
    }

    void LateUpdate()
    {
        if (root == null || !root.gameObject.activeInHierarchy) return;
        Layout();
        if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + .1f; Refresh(); }
    }

    void Build()
    {
        if (root != null) return;
        root = Rect("PromotionPage", popup.ContentRoot); Stretch(root);
        header = Surface("CurrentCertificate", root, "dark");
        rankBadge = Icon("CurrentRankBadge", header, null, 18, 24, 156, 156);
        rankSubtitle = Text("CurrentRankCaption", header, "보유 자격증", 27, 196, 24, 600, 38);
        rankSubtitle.color = new Color(.77f, .79f, .68f);
        rankTitle = Text("CurrentRankName", header, "", 42, 196, 64, 600, 64);
        rankTitle.color = PixelWorkshopTheme.Light;
        rankStatus = Text("RankStatus", header, "", 28, 196, 134, 600, 50);
        rankStatus.color = PixelWorkshopTheme.Light;
        journey = Text("JourneyLabel", root, "자격증 여정 · 챕터 순서", 30, 8, 208, 800, 42);
        viewport = Rect("ChapterViewport", root); Stretch(viewport, 0, FooterHeight + 10, 0, HeaderHeight + 8);
        viewport.gameObject.AddComponent<RectMask2D>();
        var hit = viewport.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        list = Rect("ChapterList", viewport);
        list.anchorMin = new Vector2(0, 1); list.anchorMax = Vector2.one; list.pivot = new Vector2(.5f, 1);
        list.sizeDelta = new Vector2(0, cards.Length * (CardHeight + CardGap) - CardGap);
        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport; scroll.content = list; scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 60;
        scroll.decelerationRate = .12f;
        for (int chapter = 0; chapter < cards.Length; chapter++) BuildCard(chapter);
        footer = Rect("FarmingControls", root);
        farming[0] = Button("ReturnToFarm", footer, "일반전 복귀", 0, 0, 240, 72, () => Farm(0));
        farming[1] = Button("FarmPrevious", footer, "이전 단계", 0, 0, 240, 72, () => Farm(-1));
        farming[2] = Button("FarmFrontier", footer, "최신 단계", 0, 0, 240, 72, () => Farm(1));
        foreach (var button in farming) StyleButton(button, 30);
        BuildConditions();
    }

    RectTransform Surface(string name, Transform parent, string style = "paper")
    {
        var image = Panel(name, parent, 0, 0, 0, 0, style);
        Frame(image, style, 3); return image.rectTransform;
    }

    void BuildCard(int chapter)
    {
        var definition = ChapterCatalog.Get(chapter);
        var card = cards[chapter] = new ChapterCard();
        card.root = Surface("ChapterCard_" + chapter, list);
        card.art = Rect("ChapterArt", card.root).gameObject.AddComponent<RawImage>();
        card.art.texture = ChapterArtLibrary.Background(chapter, chapter == 0 ? EncounterMode.Promotion : EncounterMode.Normal);
        card.art.raycastTarget = false;
        card.shade = Rect("ArtShade", card.root).gameObject.AddComponent<Image>();
        card.shade.color = new Color(.03f, .055f, .04f, .57f); card.shade.raycastTarget = false;
        card.badge = Icon("CertificateCrest", card.root, Badge(chapter), 24, 36, 132, 132);
        card.title = Text("MapTitle", card.root, $"CH.{chapter:00}  {definition.Title}", 42, 176, 38, 660, 64);
        card.title.color = PixelWorkshopTheme.Light;
        card.map = Text("MapName", card.root, chapter == 0 ? definition.PromotionMap : definition.Background, 30, 178, 111, 660, 44);
        card.map.color = PixelWorkshopTheme.Light;
        card.certificate = Text("CertificateName", card.root, definition.Certificate, 37, 24, 208, 800, 48);
        card.progress = Text("ChapterProgress", card.root, "", 28, 24, 263, 800, 36);
        for (int action = 0; action < 2; action++)
        {
            int captured = action;
            card.actions[action] = Button((action == 0 ? "ChapterBossChallenge_" : "PromotionChallenge_") + chapter,
                card.root, action == 0 ? "보스전" : "승급전", 0, 308, 380, 78,
                () => Challenge(chapter, captured == 0 ? EncounterMode.ChapterBoss : EncounterMode.Promotion), "green");
            StyleButton(card.actions[action], 32);
            card.chains[action] = Icon("ChainLock", card.actions[action].transform, Sprite("promotion-chain"), 4, 3, 372, 40);
            card.chains[action].preserveAspect = false;
            var plate = card.lockPlates[action] = Rect("LockCaptionPlate", card.actions[action].transform).gameObject.AddComponent<Image>();
            plate.color = new Color(.12f, .17f, .13f, .96f);
            plate.raycastTarget = false;
            plate.rectTransform.anchorMin = plate.rectTransform.anchorMax = plate.rectTransform.pivot = new Vector2(.5f, .5f);
            plate.rectTransform.sizeDelta = new Vector2(196, 46);
            Icon("Padlock", plate.transform, Sprite("promotion-lock"), 8, 3, 32, 40);
            card.actions[action].GetComponentInChildren<TMP_Text>().transform.SetAsLastSibling();
        }
    }

    public static Sprite Badge(int rank) => Sprite(rank < 0 ? "rank-trainee" : $"rank-{Mathf.Clamp(rank, 0, 15):00}");

    void StyleButton(Button button, float fontSize)
    {
        Frame(button.GetComponent<Image>(), "paper", 3);
        FitTextSize(button.GetComponentInChildren<TMP_Text>(), fontSize);
        Stretch(button.GetComponentInChildren<TMP_Text>().rectTransform, 8, 6, 8, 6);
    }

    void Layout()
    {
        if (root == null || root.rect.size == lastSize) return;
        lastSize = root.rect.size;
        float width = root.rect.width;
        Box(header, 0, 0, width, 200);
        Box(rankTitle.rectTransform, 196, 64, width - 220, 64);
        Box(rankSubtitle.rectTransform, 196, 24, width - 220, 38);
        Box(rankStatus.rectTransform, 196, 134, width - 220, 50);
        Box(journey.rectTransform, 8, 208, width - 16, 42);
        for (int chapter = 0; chapter < cards.Length; chapter++)
        {
            var card = cards[chapter];
            Box(card.root, 0, chapter * (CardHeight + CardGap), width, CardHeight);
            Box(card.art.rectTransform, 12, 12, width - 24, 180);
            Box(card.shade.rectTransform, 12, 12, width - 24, 180);
            if (card.art.texture != null)
            {
                float fraction = Mathf.Min(1, ((width - 24) / 180) / ((float)card.art.texture.width / card.art.texture.height));
                card.art.uvRect = new Rect((1 - fraction) / 2, 0, fraction, 1);
            }
            Box(card.title.rectTransform, 176, 38, width - 200, 64);
            Box(card.map.rectTransform, 178, 111, width - 202, 44);
            Box(card.certificate.rectTransform, 24, 208, width - 48, 48);
            Box(card.progress.rectTransform, 24, 263, width - 48, 36);
            float cell = (width - 60) / 2;
            for (int action = 0; action < 2; action++)
            {
                Box((RectTransform)card.actions[action].transform, 24 + action * (cell + 12), 308, cell, 78);
                Stretch(card.chains[action].rectTransform, 5, 5, 5, 5);
            }
        }
        Box(footer, 0, root.rect.height - FooterHeight, width, FooterHeight);
        for (int i = 0; i < farming.Length; i++)
            Box((RectTransform)farming[i].transform, i * (width / 3), 10, width / 3 - 8, 72);
        float dialogWidth = Mathf.Max(200, width - 48), dialogHeight = Mathf.Min(800, root.rect.height - 32);
        conditionPanel.anchorMin = conditionPanel.anchorMax = conditionPanel.pivot = new Vector2(.5f, .5f);
        conditionPanel.anchoredPosition = Vector2.zero; conditionPanel.sizeDelta = new Vector2(dialogWidth, dialogHeight);
        Box(conditionTitle.rectTransform, 28, 24, dialogWidth - 56, 64);
        Stretch(requirements.rectTransform, 28, 124, 28, 110);
        Box((RectTransform)conditionClose.transform, 28, dialogHeight - 104, dialogWidth - 56, 76);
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
                "\n조건을 달성하면 사슬이 해제됩니다.";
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
        var progress = manager.Progress;
        if (shownRank != progress.Rank)
        {
            shownRank = progress.Rank; rankBadge.sprite = Badge(shownRank); rankBadge.enabled = rankBadge.sprite != null;
            rankTitle.text = shownRank < 0 ? "수습 청소부" : ChapterCatalog.Get(shownRank).Certificate;
        }
        rankSubtitle.text = shownRank < 0 ? "아직 취득한 자격증이 없습니다" : $"현재 등급 · 자격증 {shownRank + 1}/{cards.Length}";
        rankStatus.text = progress.Completed ? "창세 자격 취득 · 모든 승급 완료" : $"진행 중 · CH.{progress.Chapter:00} {manager.Chapter.Title}";
        for (int chapter = 0; chapter < cards.Length; chapter++)
        {
            var card = cards[chapter];
            bool earned = chapter <= progress.Rank;
            card.progress.text = earned ? "취득 완료" : chapter > progress.Chapter ? "이전 자격증 취득 후 개방" :
                chapter == 0 ? "정식 자격 취득을 위한 첫 시험" : $"현재 도전 · 스테이지 {progress.Cleared}/200 · 보스 {(progress.BossCleared ? "완료" : "미완료")}";
            card.progress.color = earned ? Green : chapter == progress.Chapter ? Orange : Muted;
            for (int action = 0; action < 2; action++)
            {
                bool cleared = action == 0
                    ? chapter > 0 && (earned || chapter == progress.Chapter && progress.BossCleared)
                    : earned;
                bool locked = !cleared && BlockReason(chapter, action == 0 ? EncounterMode.ChapterBoss : EncounterMode.Promotion).Length > 0;
                var button = card.actions[action];
                bool readyToChallenge = !cleared && !locked;
                Frame(button.GetComponent<Image>(), locked ? "dark" : readyToChallenge ? "paper" : "green", 3);
                button.GetComponent<Image>().color = locked ? new Color(.72f, .75f, .7f) :
                    readyToChallenge ? new Color(.82f, .32f, .29f) : Color.white;
                card.chains[action].gameObject.SetActive(locked);
                card.lockPlates[action].gameObject.SetActive(locked);
                var label = button.GetComponentInChildren<TMP_Text>();
                label.color = locked ? new Color(.77f, .79f, .68f) : PixelWorkshopTheme.Light;
                if (locked)
                {
                    label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = new Vector2(.5f, .5f);
                    label.rectTransform.anchoredPosition = new Vector2(20, 0);
                    label.rectTransform.sizeDelta = new Vector2(144, 44);
                }
                else Stretch(label.rectTransform, 8, 4, 8, 4);
                label.text = cleared ? "클리어!" : action == 0 ? "보스전" : "승급전";
            }
        }
        bool canFarm = progress.Chapter > 0 && !manager.IsTransitioning;
        farming[0].interactable = canFarm && manager.Mode != EncounterMode.Normal;
        farming[1].interactable = canFarm && manager.Mode == EncounterMode.Normal && progress.Stage > 1;
        farming[2].interactable = canFarm && manager.Mode == EncounterMode.Normal && progress.Stage < Mathf.Min(200, progress.Cleared + 1);
        if (conditionOverlay.gameObject.activeSelf)
        {
            string reason = BlockReason(conditionChapter, conditionMode);
            requirements.text = ChapterCatalog.Get(conditionChapter).Certificate + "\n\n" +
                (reason.Length > 0 ? reason : "조건을 모두 달성했습니다.\n목록으로 돌아가 밝아진 도전 버튼을 누르세요.");
        }
    }

    void Challenge(int chapter, EncounterMode mode)
    {
        string reason = BlockReason(chapter, mode);
        if (reason.Length == 0 && StageManager.Instance.Challenge(mode)) { popup.Close(); return; }
        conditionChapter = chapter; conditionMode = mode;
        conditionTitle.text = (mode == EncounterMode.ChapterBoss ? "보스전" : "승급전") + " · 도전 자격";
        conditionSource = UnityEngine.EventSystems.EventSystem.current != null ?
            UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject : null;
        conditionOverlay.gameObject.SetActive(true);
        Refresh();
        if (reason.Length == 0) requirements.text = "전투 준비 중입니다. 잠시 후 다시 도전하세요.";
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(conditionClose.gameObject);
    }

    void BuildConditions()
    {
        conditionOverlay = Rect("ChallengeConditions", root); Stretch(conditionOverlay);
        var shade = conditionOverlay.gameObject.AddComponent<Image>(); shade.color = new Color(0, 0, 0, .64f);
        conditionPanel = Surface("ConditionPanel", conditionOverlay);
        conditionPanel.GetComponent<Image>().raycastTarget = true;
        conditionTitle = Text("ConditionTitle", conditionPanel, "", 42, 0, 0, 600, 64);
        requirements = Text("Requirements", conditionPanel, "", 34, 0, 0, 600, 450);
        requirements.alignment = TextAlignmentOptions.TopLeft; requirements.textWrappingMode = TextWrappingModes.Normal;
        conditionClose = Button("ConditionClose", conditionPanel, "확인 · 목록으로", 0, 0, 600, 76, () =>
        {
            conditionOverlay.gameObject.SetActive(false);
            if (conditionSource != null && UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(conditionSource);
        }, "green");
        StyleButton(conditionClose, 36);
        Frame(conditionClose.GetComponent<Image>(), "green", 3);
        conditionOverlay.gameObject.SetActive(false);
    }

    void Farm(int direction)
    {
        var manager = StageManager.Instance;
        if (manager == null) return;
        int stage = direction == 1 ? Mathf.Min(200, manager.Progress.Cleared + 1) :
            direction == -1 ? manager.currentStage - 1 : manager.currentStage;
        if (manager.FarmStage(stage)) popup.Close();
    }
}
