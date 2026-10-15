using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PixelWorkshopTheme;

// Presentation only. PlayerStats, EquipmentManager and PlayerSkillManager remain the source of truth.
// Coordinates use the approved 360px design grid; the existing canvas uses a 1080px reference.
[DisallowMultipleComponent, DefaultExecutionOrder(450)]
public sealed class PixelWorkshopUI : MonoBehaviour
{
    public const float PlayFraction = .675f;
    public int SelectedTab { get; private set; }
    public RectTransform PanelRoot => panel;
    public RectTransform NavigationRoot => navigation;
    public bool IsPanelExpanded { get; private set; }
    const float PanelTransitionDuration = .24f;
    Button panelToggle, promotionTab;
    PromotionWindowUI promotionWindow;
    bool promotionWasOpen;
    RectTransform panelChevron;
    float panelExpansion;
    bool layoutDirty;
    PlayerStats player;
    EquipmentManager equipment;
    PlayerSkillManager skills;
    PlayerController controller;
    ContentMenuUI menu;
    ContentPopupUI popup;
    SkillWindowUI skillWindow;
    PlayerProfileWindowUI profileWindow;
    RectTransform identity;
    TMP_Text nickname;
    RectTransform root, safe, panel, navigation, combat, profile, stageGroup;
    Image leftGutter, rightGutter;
    readonly RectTransform[] pages = new RectTransform[4];
    readonly Button[] tabs = new Button[4];
    readonly List<Action> refresh = new List<Action>();
    readonly List<Action> gearRefresh = new List<Action>();
    readonly Image[] combatIcons = new Image[5];
    readonly TMP_Text[] cooldowns = new TMP_Text[5];
    readonly Image[] cooldownFills = new Image[5];
    TMP_Text level, gold, autoState, hpLabel;
    Image hpFill;
    RectTransform inventory, inventoryHeading;
    readonly RectTransform[] equippedSlots = new RectTransform[4];
    const float InventoryRowStep = 72;
    float inventoryTop = 96;
    ScrollRect gearScroll;
    RectTransform equipmentDetails;
    TMP_Text equipmentDescription;
    Button equipAction, enhanceAction, synthesisAction;
    EquipmentSynthesisUI synthesisWindow;
    OwnedEquipment inspected;
    Button pointMode, goldMode;
    RectTransform pointCards, goldCards;
    ScrollRect upgradeScroll;
    bool useGold;
    float nextRefresh;
    Vector2 lastSize;
    Rect lastSafe;
    Camera playCamera;
    Rect originalCameraRect;
    public Texture portraitTexture;
    readonly string[] slotLabels = { "청소도구", "세제", "장갑", "작업복" };
    static readonly Color[] itemColors = {
        new Color32(217, 196, 160, 255), // Attack: warm parchment.
        new Color32(196, 207, 173, 255), // Health: sage.
        new Color32(192, 207, 205, 255), // Defense: cool gray.
        new Color32(196, 210, 220, 255), // Speed: pale blue.
        new Color32(223, 208, 150, 255), // Critical chance / gold: muted yellow.
        new Color32(205, 215, 181, 255)  // Experience: pale green.
    };
    static readonly int[] upgradeColors = { 0, 3, 1, 4, 0, 2, 4, 5 };

    void Start()
    {
        player = FindAnyObjectByType<PlayerStats>();
        if (player == null) { enabled = false; return; }
        controller = player.GetComponent<PlayerController>();
        skills = player.GetComponent<PlayerSkillManager>();
        equipment = player.GetComponent<EquipmentManager>();
        if (equipment == null) equipment = player.gameObject.AddComponent<EquipmentManager>();
        equipment.player = player;
        menu = GetComponentInChildren<ContentMenuUI>(true);
        popup = GetComponentInChildren<ContentPopupUI>(true);
        skillWindow = GetComponentInChildren<SkillWindowUI>(true);
        if (popup != null) profileWindow = popup.GetComponent<PlayerProfileWindowUI>() ?? popup.gameObject.AddComponent<PlayerProfileWindowUI>();
        var pets = player.GetComponent<PetManager>() ?? player.gameObject.AddComponent<PetManager>();
        if (menu != null && popup != null)
        {
            var petWindow = GetComponent<PetCollectionUI>() ?? gameObject.AddComponent<PetCollectionUI>();
            var entry = new ContentMenuUI.ContentEntry { id = "pets", displayName = "펫 도감", icon = PetArtwork.Get(PetCatalog.Get(PetFamily.Attack, 0)) };
            entry.onOpen.AddListener(() => petWindow.Open(pets, popup));
            menu.RegisterContent(entry);
        }
        leftGutter = Rect("PortraitLeftGutter", transform).gameObject.AddComponent<Image>();
        rightGutter = Rect("PortraitRightGutter", transform).gameObject.AddComponent<Image>();
        leftGutter.color = rightGutter.color = Ink;
        leftGutter.raycastTarget = rightGutter.raycastTarget = false;
        root = Rect("PixelWorkshop", transform); root.localScale = Vector3.one * 3;
        safe = Rect("SafeArea", root);
        BuildHud();
        BuildChapterControls();
        panel = Panel("WorkshopPanel", safe, 0, 432, 360, 144).rectTransform;
        panel.GetComponent<Image>().raycastTarget = true;
        navigation = Panel("Navigation", safe, 0, 576, 360, 64, "dark").rectTransform;
        string[] names = { "상태", "강화", "장비", "스킬" }, icons = { "status", "upgrade", "equipment", "skill" };
        for (int i = 0; i < 4; i++)
        {
            int index = i;
            tabs[i] = Button("Tab_" + icons[i], navigation, names[i], 6 + i * 87, 6, 81, 52,
                () => { SelectTab(index); if (index == 3) skillWindow?.Open(); });
            Box(tabs[i].GetComponentInChildren<TMP_Text>().rectTransform, 3, 31, 75, 18);
            Icon("Icon", tabs[i].transform, Sprite(icons[i]), 27, 4, 28, 28);
            pages[i] = Rect("Page_" + icons[i], panel); Stretch(pages[i], 10, 8, 10, 30);
        }
        promotionTab = Button("Tab_promotion", navigation, "승급", 284, 6, 64, 52, OpenPromotion);
        Icon("Icon", promotionTab.transform, Sprite("promotion"), 18, 4, 28, 28);
        BuildStatus(); BuildUpgrades(); BuildEquipment(); BuildSkills();
        BuildPanelToggle();
        if (menu != null)
        {
            menu.RemoveContent("skills"); menu.SetWorkshopBounds(panel);
            menu.RefreshContents(); menu.transform.SetAsLastSibling();
        }
        equipment.EquipmentChanged += RefreshEquipment;
        playCamera = Camera.main;
        if (playCamera != null) originalCameraRect = playCamera.rect;
        Layout(); SelectTab(0); RefreshEquipment(); UpdateValues();
    }
    void OnDestroy()
    {
        if (equipment != null) equipment.EquipmentChanged -= RefreshEquipment;
        if (playCamera != null) playCamera.rect = originalCameraRect;
    }
    void Update()
    {
        if (root == null) return;
        float target = IsPanelExpanded ? 1f : 0f;
        if (panelExpansion != target)
        {
            panelExpansion = Mathf.MoveTowards(panelExpansion, target, Time.unscaledDeltaTime / PanelTransitionDuration);
            layoutDirty = true;
        }
        Layout();
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + .1f; UpdateValues();
    }
    public void SelectTab(int index)
    {
        if (index < 0 || index >= pages.Length || pages[index] == null) return;
        bool leavingUpgrade = SelectedTab == 1 && index != 1;
        SelectedTab = index;
        for (int i = 0; i < 4; i++) { pages[i].gameObject.SetActive(i == index); Selected(tabs[i], i == index); }
        menu?.Close(); popup?.Close(); UpdateValues();
        if (index == 1 || leavingUpgrade) SetPanelExpanded(index == 1);
    }
    void BuildPanelToggle()
    {
        panelToggle = Button("PanelToggle", panel, "", 144, 4, 72, 20,
            () => SetPanelExpanded(!IsPanelExpanded), "green");
        panelChevron = Rect("Chevron", panelToggle.transform);
        Box(panelChevron, 29, 6, 14, 8);
        panelChevron.pivot = new Vector2(.5f, .5f);
        panelChevron.anchoredPosition += new Vector2(7, -4);
        // Grid-aligned chevron matches the existing pixel icons without relying on font glyphs.
        for (int i = 0; i < 4; i++)
        {
            AddChevronPixel(6 - i * 2, i * 2);
            if (i > 0) AddChevronPixel(6 + i * 2, i * 2);
        }
    }
    void AddChevronPixel(float x, float y)
    {
        var pixel = Rect("Pixel", panelChevron).gameObject.AddComponent<Image>();
        Box(pixel.rectTransform, x, y, 2, 2);
        pixel.color = PixelWorkshopTheme.Light; pixel.raycastTarget = false;
    }
    public void SetPanelExpanded(bool expanded, bool animate = true)
    {
        if (panelToggle == null) return;
        IsPanelExpanded = expanded;
        panelChevron.localRotation = Quaternion.Euler(0, 0, expanded ? 180 : 0);
        menu?.Close(); popup?.Close();
        if (!animate) panelExpansion = expanded ? 1 : 0;
        layoutDirty = true;
        Layout();
    }
    void Layout()
    {
        var canvasRect = (RectTransform)transform;
        if (!layoutDirty && lastSize == canvasRect.rect.size && lastSafe == Screen.safeArea) return;
        layoutDirty = false;
        lastSize = canvasRect.rect.size; lastSafe = Screen.safeArea;
        float width = canvasRect.rect.width / 3, height = canvasRect.rect.height / 3;
        if (width <= 0 || height <= 0 || Screen.width <= 0 || Screen.height <= 0) return;
        // Keep the portrait composition usable in a landscape Editor/Game window too.
        float fit = Mathf.Min(width / 360f, height / 640f);
        float frameLeft = (width - 360 * fit) / 2;
        root.localScale = Vector3.one * (3 * fit);
        Box(root, frameLeft * 3, 0, 360, height / fit);
        Box(leftGutter.rectTransform, 0, 0, frameLeft * 3, height * 3);
        Box(rightGutter.rectTransform, (frameLeft + 360 * fit) * 3, 0, frameLeft * 3, height * 3);
        if (menu != null)
        {
            menu.transform.localScale = Vector3.one * fit;
            Box((RectTransform)menu.transform, frameLeft * 3, 0, 1080, height * 3 / fit);
        }
        float left = Mathf.Max(0, width * Screen.safeArea.xMin / Screen.width - frameLeft) / fit;
        float top = height * (1 - Screen.safeArea.yMax / Screen.height) / fit;
        float safeRight = Mathf.Min(360, (width * Screen.safeArea.xMax / Screen.width - frameLeft) / fit);
        float safeWidth = safeRight - left;
        float safeHeight = height * Screen.safeArea.height / Screen.height / fit;
        Box(safe, left, top, safeWidth, safeHeight);
        float identityWidth = safeWidth - 76;
        Box(profile, 12, 12, identityWidth, 90);
        Box(identity, 0, 0, identityWidth, 54);
        Box(nickname.rectTransform, 50, 5, identityWidth - 112, 20);
        Box(level.rectTransform, identityWidth - 62, 5, 54, 20);
        Box((RectTransform)hpFill.transform.parent, 50, 29, identityWidth - 60, 17);
        float collapsedPlayHeight = Mathf.Round(safeHeight * PlayFraction);
        // Leave room for the profile, stage badge, combat slots and the toggle on short screens.
        float expandedPlayHeight = Mathf.Min(collapsedPlayHeight, Mathf.Max(232, safeHeight * .33f));
        float playHeight = Mathf.Round(Mathf.Lerp(collapsedPlayHeight, expandedPlayHeight,
            Mathf.SmoothStep(0, 1, panelExpansion)));
        float panelHeight = safeHeight - playHeight - 64;
        Box(panel, 0, playHeight, safeWidth, panelHeight);
        LayoutEquipmentCards();
        Box((RectTransform)panelToggle.transform, (safeWidth - 72) / 2, 4, 72, 20);
        Box(navigation, 0, safeHeight - 64, safeWidth, 64);
        for (int i = 0; i < 4; i++)
        {
            float cell = (safeWidth - 12) / 5;
            Box((RectTransform)tabs[i].transform, 6 + i * cell, 6, cell - 6, 52);
            Box(tabs[i].GetComponentInChildren<TMP_Text>().rectTransform, 3, 31, cell - 12, 18);
            Box((RectTransform)tabs[i].transform.Find("Icon"), (cell - 6 - 28) / 2, 4, 28, 28);
        }
        float promotionCell = (safeWidth - 12) / 5;
        Box((RectTransform)promotionTab.transform, 6 + 4 * promotionCell, 6, promotionCell - 6, 52);
        Box(promotionTab.GetComponentInChildren<TMP_Text>().rectTransform, 3, 31, promotionCell - 12, 18);
        Box((RectTransform)promotionTab.transform.Find("Icon"), (promotionCell - 34) / 2, 4, 28, 28);
        Box(combat, 12, playHeight - 54, safeWidth - 24, 48);
        Box(stageGroup, (safeWidth - ChapterTitleReveal.Width) / 2, 108, ChapterTitleReveal.Width, ChapterTitleReveal.Height);
        // The camera draws the entire play region, so characters never disappear behind a tab.
        if (playCamera != null)
        {
            float panelTop = (top + playHeight) * fit / height;
            playCamera.rect = new Rect(frameLeft / width, 1 - panelTop, 360 * fit / width, panelTop);
        }
        var start = transform.Find("Start") as RectTransform;
        if (start != null)
        {
            start.anchorMin = start.anchorMax = new Vector2(.5f, .5f); start.pivot = new Vector2(.5f, .5f);
            start.anchoredPosition = new Vector2(0, height * .12f * 3); start.sizeDelta = new Vector2(480, 144);
            if (start.TryGetComponent<Image>(out var image)) Frame(image, "green", 3);
            foreach (var text in start.GetComponentsInChildren<TMP_Text>()) { FitTextSize(text, 48); text.color = PixelWorkshopTheme.Light; }
        }
    }
    void BuildHud()
    {
        profile = Rect("Profile", safe); Box(profile, 12, 12, 244, 76);
        var identityButton = Button("OpenPlayerProfile", profile, "", 0, 0, 284, 54,
            () => profileWindow?.Open(player, portraitTexture), "dark");
        identity = (RectTransform)identityButton.transform;
        identityButton.GetComponentInChildren<TMP_Text>().gameObject.SetActive(false);
        var face = Rect("Portrait", identity); Box(face, 5, 5, 38, 44);
        if (portraitTexture != null)
        {
            var raw = Rect("ExistingPortrait", face).gameObject.AddComponent<RawImage>();
            raw.texture = portraitTexture; raw.raycastTarget = false; Stretch(raw.rectTransform);
        }
        else Icon("PortraitIcon", face, Sprite("status"), 3, 6, 32, 32);
        nickname = Text("Nickname", identity, "", 14, 50, 5, 172, 20); nickname.color = PixelWorkshopTheme.Light;
        level = Text("Level", identity, "", 12, 222, 5, 54, 20, TextAlignmentOptions.MidlineRight); level.color = PixelWorkshopTheme.Light;
        hpFill = Gauge("HP", identity, 50, 29, 224, 17, Green);
        hpLabel = Text("HPValue", hpFill.transform.parent, "", 11, 0, 0, 224, 17, TextAlignmentOptions.Center);
        Stretch(hpLabel.rectTransform); hpLabel.color = PixelWorkshopTheme.Light;
        var currency = Panel("Currency", profile, 0, 62, 160, 28, "dark");
        Icon("Coin", currency.transform, Sprite("coin"), 3, 3, 22, 22);
        gold = Text("Gold", currency.transform, "", 17, 30, 0, 124, 28); gold.color = PixelWorkshopTheme.Light;
        stageGroup = Rect("Stage", safe);
        combat = Rect("CombatSlots", safe);
        var auto = Panel("AutoState", combat, 0, 0, 46, 48, "green");
        autoState = Text("AutoLabel", auto.transform, "AUTO", 12, 2, 0, 42, 48, TextAlignmentOptions.Center); autoState.color = PixelWorkshopTheme.Light;
        for (int i = 0; i < 5; i++)
        {
            int slotIndex = i;
            var slot = Button("CombatSlot_" + i, combat, "", 54 + i * 57, 0, 51, 48,
                () => { SelectTab(3); skillWindow?.OpenSlot(slotIndex); }, "dark");
            combatIcons[i] = Icon("Icon", slot.transform, Sprite("lock"), 11, 4, 28, 28);
            cooldowns[i] = Text("Cooldown", slot.transform, "", 12, 2, 29, 47, 14, TextAlignmentOptions.Center);
            cooldowns[i].color = PixelWorkshopTheme.Light;
            cooldownFills[i] = Gauge("Recharge", slot.transform, 5, 42, 41, 3, Green);
        }
    }
    Image Gauge(string name, Transform parent, float x, float y, float width, float height, Color color)
    {
        var track = Rect(name, parent); Box(track, x, y, width, height);
        var back = track.gameObject.AddComponent<Image>(); back.color = Ink; back.raycastTarget = false;
        var fillRect = Rect("Fill", track); Stretch(fillRect, 1, 1, 1, 1);
        var fill = fillRect.gameObject.AddComponent<Image>(); fill.color = color; fill.raycastTarget = false;
        return fill;
    }
    static void Fill(Image image, float amount)
    {
        var rect = image.rectTransform;
        float width = Mathf.Max(1, ((RectTransform)rect.parent).rect.width);
        rect.anchorMax = new Vector2(Mathf.Floor(Mathf.Clamp01(amount) * width) / width, 1);
    }
    ScrollRect Scroll(string name, RectTransform parent, float top, out RectTransform content, float height)
    {
        var view = Rect(name, parent); Stretch(view, 0, 0, 0, top);
        var surface = view.gameObject.AddComponent<Image>(); surface.color = Color.clear; surface.raycastTarget = true;
        view.gameObject.AddComponent<RectMask2D>();
        content = Rect("Content", view); Box(content, 0, 0, 340, height);
        content.anchorMax = new Vector2(1, 1); content.sizeDelta = new Vector2(0, height);
        var scroll = view.gameObject.AddComponent<ScrollRect>(); scroll.viewport = view; scroll.content = content;
        scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 24; scroll.decelerationRate = .08f;
        return scroll;
    }
    RectTransform ItemBox(string name, Transform parent, float x, float y, float width, float height, int color)
    {
        var card = Panel(name, parent, x, y, width, height).rectTransform;
        var fill = Rect("Fill", card).gameObject.AddComponent<Image>();
        Stretch(fill.rectTransform, 2, 2, 2, 2);
        fill.color = itemColors[color]; fill.raycastTarget = false;
        return card;
    }
    void Value(Transform parent, string name, string label, Func<string> get, float x, float y, int color)
    {
        const float width = 82;
        var card = ItemBox(name, parent, x, y, width, 64, color);
        Text("Name", card, label, 12, 6, 5, width - 12, 16).color = Muted;
        var value = Text("Value", card, "", 24, 6, 25, width - 12, 30);
        refresh.Add(() => value.text = get());
    }
    void BuildStatus()
    {
        var page = pages[0];
        Text("Heading", page, "청소부의 기록", 16, 1, 0, 220, 23);
        Text("ScrollHint", page, "아래로 더 보기", 12, 234, 2, 104, 20, TextAlignmentOptions.Right).color = Muted;
        Scroll("StatsScroll", page, 26, out var content, 304);
        Value(content, "Attack", "공격력", () => player.GetFinalAttackPower().ToString("0"), 0, 0, 0);
        Value(content, "Health", "최대 체력", () => player.GetFinalMaxHP().ToString("0"), 86, 0, 1);
        Value(content, "Defense", "방어력", () => player.GetFinalDefense().ToString("0"), 172, 0, 2);
        Value(content, "Speed", "공격속도", () => player.GetFinalAttackSpeed().ToString("0.00"), 258, 0, 3);
        var experience = ItemBox("ExperienceCard", content, 0, 68, 340, 40, 5);
        var exp = Gauge("Experience", experience, 6, 7, 328, 9, Green);
        var expText = Text("ExperienceValue", experience, "", 12, 6, 20, 328, 16);
        refresh.Add(() => { Fill(exp, player.currentExp / Mathf.Max(1, player.maxExp)); expText.text = $"경험치 {player.currentExp:0} / {player.maxExp:0}  ·  포인트 {player.freeStatPoint}"; });
        string[] names = { "체력 회복", "치명타 확률", "치명타", "방어 관통", "골드 획득", "경험치 획득" };
        Func<string>[] values = { () => $"{player.GetFinalHPRegen():0.0}/초", () => $"{player.GetFinalCriticalChance():0.0}%",
            () => $"{player.GetFinalCriticalDamage():0}%", () => $"{player.GetFinalArmorIgnoreRate():0.0}%",
            () => $"{player.GetGoldGainMultiplier()*100:0}%", () => $"{player.GetExpGainMultiplier()*100:0}%" };
        int[] colors = { 1, 4, 0, 2, 4, 5 };
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            var card = ItemBox("StatCard_" + i, content, 0, 112 + i * 32, 340, 28, colors[i]);
            Text("StatLabel_" + i, card, names[i], 16, 8, 2, 174, 24);
            var value = Text("StatValue_" + i, card, "", 16, 184, 2, 148, 24, TextAlignmentOptions.Right);
            refresh.Add(() => value.text = values[index]());
        }
    }
    void BuildUpgrades()
    {
        var page = pages[1];
        Text("Heading", page, "능력치 강화", 16, 0, 0, 220, 24);
        pointMode = Button("PointMode", page, "성장 포인트", 0, 30, 166, 40, () => SetUpgradeMode(false));
        goldMode = Button("GoldMode", page, "골드 강화", 174, 30, 166, 40, () => SetUpgradeMode(true));
        var resourceCard = ItemBox("ResourceCard", page, 0, 74, 340, 28, 5);
        var resource = Text("Resource", resourceCard, "", 14, 8, 2, 324, 24, TextAlignmentOptions.MidlineRight);
        refresh.Add(() => resource.text = useGold ? $"보유 골드  {player.gold:N0} G" : $"사용 가능  {player.freeStatPoint} P");
        upgradeScroll = Scroll("UpgradeScroll", page, 108, out pointCards, 216); pointCards.name = "PointCards";
        goldCards = Rect("GoldCards", upgradeScroll.viewport); Box(goldCards, 0, 0, 340, 576);
        UpgradeCard(pointCards, "levelAttack", "공격력", 0, () => 1,
            () => player.freeStatPoint > 0, player.AddAttackPower, false, () => UpgradePreview(0, 1), () => "성장 포인트");
        UpgradeCard(pointCards, "levelSpeed", "공격속도", 1, () => 1,
            () => player.freeStatPoint > 0, player.AddAttackSpeed, false, () => UpgradePreview(1, .01f), () => "성장 포인트");
        UpgradeCard(pointCards, "levelRegen", "체력 회복", 2, () => 1,
            () => player.freeStatPoint > 0, player.AddHPRegen, false, () => UpgradePreview(2, .1f), () => "성장 포인트");
        string[] labels = { "공격력", "공격속도", "체력 회복", "치명 확률", "치명 피해", "방어 관통", "골드 획득", "경험 획득" };
        string[] ids = { "goldAttack", "goldSpeed", "goldRegen", "goldCritChance", "goldCritDamage", "goldArmorIgnore", "goldGain", "expGain" };
        Func<int>[] levels = { () => player.goldAttackPowerLevel, () => player.goldAttackSpeedLevel, () => player.goldHPRegenLevel,
            () => player.goldCriticalChanceLevel, () => player.goldCriticalDamageLevel, () => player.goldArmorIgnoreLevel, () => player.goldGainLevel, () => player.expGainLevel };
        Func<float, bool>[] actions = { player.UpgradeAttackPower, player.UpgradeAttackSpeed, player.UpgradeHPRegen,
            player.UpgradeCriticalChance, player.UpgradeCriticalDamage, player.UpgradeArmorIgnore, player.UpgradeGoldGain, player.UpgradeExpGain };
        float[] additions = { 5f, .02f, .2f, 1, 5, 1, 10, 10 };
        for (int i = 0; i < labels.Length; i++)
        {
            int index = i;
            Func<float> cost = () => GoldCost(levels[index]());
            UpgradeCard(goldCards, ids[i], labels[i], i, cost,
                () => player.gold >= cost(), () => actions[index](cost()), true,
                () => UpgradePreview(index, additions[index]), () => "Lv." + levels[index]());
        }
        SetUpgradeMode(false);
    }
    float GoldCost(int upgradeLevel) => player.GetGoldUpgradeCost(upgradeLevel);
    string UpgradePreview(int stat, float add)
    {
        float current = stat == 0 ? player.GetFinalAttackPower() : stat == 1 ? player.GetFinalAttackSpeed() : stat == 2 ? player.GetFinalHPRegen() :
            stat == 3 ? player.GetFinalCriticalChance() : stat == 4 ? player.GetFinalCriticalDamage() : stat == 5 ? player.GetFinalArmorIgnoreRate() :
            stat == 6 ? player.GetGoldGainMultiplier() * 100 : player.GetExpGainMultiplier() * 100;
        if (stat == 0) add *= 1 + (player.TreeBonus(SkillPassive.Attack) + player.PetBonus(PetBuff.Attack)) / 100;
        if (stat == 1) add *= 1 + ((skills?.AttackSpeedBuff ?? 0) + player.PetBonus(PetBuff.AttackSpeed)) / 100;
        if (stat == 2) add *= 1 + (player.TreeBonus(SkillPassive.HPRegen) + player.PetBonus(PetBuff.HPRegen)) / 100;
        float next = current + add;
        if (stat == 3 || stat == 5) next = Mathf.Clamp(next, 0, 100);
        string format = stat == 1 ? "0.00" : "0.#", unit = stat >= 3 ? "%" : "";
        return current.ToString(format) + unit + " → " + next.ToString(format) + unit;
    }
    void UpgradeCard(Transform parent, string id, string label, int index, Func<float> cost, Func<bool> available, Action action, bool goldCost, Func<string> preview, Func<string> rank)
    {
        var card = ItemBox(id + "Card", parent, 0, index * 72, 340, 68, upgradeColors[index]);
        Icon("Icon", card, Sprite(index == 1 ? "skill" : index == 2 ? "status" : index == 6 ? "coin" : "upgrade"), 6, 16, 30, 30);
        var title = Text("Name", card, "", 13, 42, 8, 190, 20);
        var number = Text("Value", card, "", 14, 42, 33, 190, 24);
        var button = Button(id + "Button", card, "", 242, 12, 92, 44, () => { action(); UpdateValues(); }, "green");
        var buttonText = button.GetComponentInChildren<TMP_Text>(); buttonText.textWrappingMode = TextWrappingModes.Normal; FitTextSize(buttonText, 12);
        refresh.Add(() =>
        {
            title.text = label + "  " + rank(); number.text = preview(); button.interactable = available();
            buttonText.text = $"강화\n{cost():N0} {(goldCost ? "G" : "P")}";
        });
    }
    public void SetUpgradeMode(bool goldModeSelected)
    {
        useGold = goldModeSelected;
        pointCards.gameObject.SetActive(!useGold); goldCards.gameObject.SetActive(useGold);
        upgradeScroll.content = useGold ? goldCards : pointCards;
        upgradeScroll.StopMovement(); upgradeScroll.verticalNormalizedPosition = 1;
        Frame(pointMode.GetComponent<Image>(), !useGold ? "green" : "paper");
        Frame(goldMode.GetComponent<Image>(), useGold ? "green" : "paper");
        pointMode.GetComponentInChildren<TMP_Text>().color = !useGold ? PixelWorkshopTheme.Light : Ink;
        goldMode.GetComponentInChildren<TMP_Text>().color = useGold ? PixelWorkshopTheme.Light : Ink;
    }
    void BuildEquipment()
    {
        var page = pages[2];
        Text("Heading", page, "장착 장비", 16, 0, 0, 170, 23);
        var synthesis = Button("Synthesis", page, "장비 합성", 236, 0, 104, 24, () => OpenSynthesis(), "orange");
        FitTextSize(synthesis.GetComponentInChildren<TMP_Text>(), 14);
        gearScroll = Scroll("GearScroll", page, 28, out var content, 240);
        for (int i = 0; i < 4; i++)
        {
            var slot = (EquipmentSlot)i;
            var button = Button("GearSlot_" + i, content, "", i * 87, 0, 79, 60, () =>
            {
                var item = equipment.GetEquipped(slot);
                if (item?.data != null) InspectEquipment(item);
                else gearScroll.verticalNormalizedPosition = 0;
            });
            equippedSlots[i] = (RectTransform)button.transform;
            var artwork = Rect("Artwork", button.transform); Stretch(artwork, 2, 2, 2, 2);
            artwork.gameObject.AddComponent<RectMask2D>();
            var icon = Icon("Icon", artwork, null, 0, 0, 75, 56);
            icon.preserveAspect = false; // The cover layout below preserves the sprite's aspect ratio.
            var caption = Rect("CaptionBackdrop", button.transform).gameObject.AddComponent<Image>();
            Box(caption.rectTransform, 2, 46, 75, 12);
            caption.color = new Color(Ink.r, Ink.g, Ink.b, .63f); caption.raycastTarget = false;
            var label = Text("Slot", button.transform, slotLabels[i], 12, 3, 46, 73, 12, TextAlignmentOptions.Center);
            var state = Text("State", button.transform, "", 9, 49, 3, 25, 12, TextAlignmentOptions.MidlineRight);
            state.color = PixelWorkshopTheme.Light;
            gearRefresh.Add(() =>
            {
                var item = equipment.GetEquipped(slot);
                bool occupied = item?.data != null;
                icon.sprite = occupied ? item.data.icon : null;
                icon.enabled = icon.sprite != null;
                artwork.gameObject.SetActive(occupied && icon.sprite != null);
                caption.gameObject.SetActive(occupied);
                state.gameObject.SetActive(occupied);
                state.text = occupied ? "+" + item.enhanceLevel : "";
                Frame(button.GetComponent<Image>(), occupied ? "green" : "dark");
                label.color = PixelWorkshopTheme.Light;
                LayoutEquipmentArtwork(icon, artwork.rect.width, artwork.rect.height);
            });
        }
        inventoryHeading = Text("InventoryTitle", content, "보관함 · 눌러서 장착 / 강화", 16, 0, 68, 340, 24).rectTransform;
        inventory = Rect("Inventory", content); Box(inventory, 0, inventoryTop, 340, 144);
    }
    void LayoutEquipmentCards()
    {
        if (gearScroll == null || inventory == null) return;
        // Keep the full equipped row above the menu even with a smaller safe area.
        float height = Mathf.Clamp(Mathf.Floor(gearScroll.viewport.rect.height) - 4, 48, 60);
        for (int i = 0; i < equippedSlots.Length; i++)
        {
            var card = equippedSlots[i];
            Box(card, i * 87, 0, 79, height);
            LayoutEquipmentArtwork(card.Find("Artwork/Icon").GetComponent<Image>(), 75, height - 4);
            Box((RectTransform)card.Find("CaptionBackdrop"), 2, height - 14, 75, 12);
            Box((RectTransform)card.Find("Slot"), 3, height - 14, 73, 12);
            Box((RectTransform)card.Find("State"), 49, 3, 25, 12);
        }
        float headingTop = IsPanelExpanded ? height + 8 : Mathf.Max(height + 8, gearScroll.viewport.rect.height + 4);
        Box(inventoryHeading, 0, headingTop, 340, 24);
        inventoryTop = headingTop + 28;
        Box(inventory, 0, inventoryTop, 340, inventory.sizeDelta.y);
        gearScroll.content.sizeDelta = new Vector2(0, inventoryTop + inventory.sizeDelta.y);
    }
    static void LayoutEquipmentArtwork(Image icon, float width, float height)
    {
        if (icon.sprite == null || width <= 0 || height <= 0) return;
        var size = icon.sprite.rect.size;
        float scale = Mathf.Max(width / size.x, height / size.y);
        // Cover the slot with the original artwork, clipping overflow inside its frame.
        Box(icon.rectTransform, (width - size.x * scale) / 2, (height - size.y * scale) / 2,
            size.x * scale, size.y * scale);
    }
    void RefreshEquipment()
    {
        if (inventory == null) return;
        foreach (var action in gearRefresh) action();
        for (int i = inventory.childCount - 1; i >= 0; i--)
        { var child = inventory.GetChild(i).gameObject; child.SetActive(false); Destroy(child); }
        for (int i = 0; i < equipment.inventory.Count; i++)
        {
            var item = equipment.inventory[i]; if (item?.data == null) continue;
            var button = Button("Inventory_" + i, inventory, "", i % 4 * 87, i / 4 * InventoryRowStep, 79, 68, () => InspectEquipment(item));
            Icon("Icon", button.transform, item.data.icon, 23, 3, 32, 32);
            Text("Name", button.transform, item.data.equipmentName, 12, 3, 36, 73, 15, TextAlignmentOptions.Center);
            string grade = new[] { "일반", "고급", "희귀", "영웅", "전설" }[(int)item.data.grade];
            Text("State", button.transform, (equipment.IsEquipped(item) ? "장착" : grade) + " +" + item.enhanceLevel,
                11, 3, 52, 73, 13, TextAlignmentOptions.Center);
        }
        if (equipment.inventory.Count == 0) Text("Empty", inventory, "보유 장비가 없습니다", 16, 0, 0, 340, 44);
        float height = Mathf.Max(44, Mathf.Ceil(equipment.inventory.Count / 4f) * InventoryRowStep);
        inventory.sizeDelta = new Vector2(340, height);
        gearScroll.content.sizeDelta = new Vector2(0, inventoryTop + height);
        UpdateEquipmentDetails();
    }
    void OpenSynthesis(EquipmentData preferred = null)
    {
        if (popup == null) return;
        if (synthesisWindow == null) synthesisWindow = gameObject.AddComponent<EquipmentSynthesisUI>();
        synthesisWindow.Open(equipment, popup, preferred);
    }
    void InspectEquipment(OwnedEquipment item)
    {
        if (popup == null || item?.data == null) return;
        inspected = item; popup.Open("장비 상세");
        if (equipmentDetails == null)
        {
            equipmentDetails = Rect("PixelEquipmentDetails", popup.ContentRoot); Stretch(equipmentDetails);
            equipmentDescription = Text("Description", equipmentDetails, "", 48, 0, 0, 880, 720);
            equipmentDescription.textWrappingMode = TextWrappingModes.Normal;
            equipAction = Button("EquipAction", equipmentDetails, "장착", 0, 740, 426, 144, ToggleEquipment, "green");
            enhanceAction = Button("EnhanceAction", equipmentDetails, "강화", 450, 740, 426, 144, () =>
            { if (equipment.TryEnhance(inspected)) UpdateEquipmentDetails(); }, "orange");
            synthesisAction = Button("SynthesisAction", equipmentDetails, "동일 장비 합성", 0, 900, 876, 120,
                () => OpenSynthesis(inspected?.data), "orange");
            Frame(synthesisAction.GetComponent<Image>(), "orange", 3);
            FitTextSize(synthesisAction.GetComponentInChildren<TMP_Text>(), 42);
            foreach (var button in new[] { equipAction, enhanceAction })
            {
                Frame(button.GetComponent<Image>(), button == equipAction ? "green" : "orange", 3);
                var label = button.GetComponentInChildren<TMP_Text>(); FitTextSize(label, 48);
            }
        }
        popup.ShowContent(equipmentDetails); UpdateEquipmentDetails();
    }
    void ToggleEquipment()
    {
        if (inspected?.data == null) return;
        if (equipment.IsEquipped(inspected)) equipment.Unequip(inspected.data.slot); else equipment.Equip(inspected);
    }
    void UpdateEquipmentDetails()
    {
        if (equipmentDescription == null || inspected?.data == null || !equipmentDetails.gameObject.activeInHierarchy) return;
        if (!equipment.inventory.Contains(inspected)) return;
        var data = inspected.data;
        string[] grades = { "일반", "고급", "희귀", "영웅", "전설" };
        var description = new StringBuilder($"{data.equipmentName} +{inspected.enhanceLevel}\n{slotLabels[(int)data.slot]} / {grades[(int)data.grade]}\n\n{data.description}\n\n");
        foreach (var option in data.options) description.AppendLine($"{StatName(option.statType)} +{option.value * inspected.GetEnhanceMultiplier():0.##}");
        equipmentDescription.text = description.ToString();
        equipAction.GetComponentInChildren<TMP_Text>().text = equipment.IsEquipped(inspected) ? "장착 해제" : "장착";
        enhanceAction.GetComponentInChildren<TMP_Text>().text = $"강화 {equipment.GetEnhanceCost(inspected):0}G";
        enhanceAction.interactable = player.gold >= equipment.GetEnhanceCost(inspected);
        var size = equipmentDetails.rect.size;
        if (size.x > 0 && size.y > 0)
        {
            Box(equipmentDescription.rectTransform, 12, 12, size.x - 24, Mathf.Max(0, size.y - 306));
            Box((RectTransform)equipAction.transform, 0, size.y - 276, size.x / 2 - 12, 132);
            Box((RectTransform)enhanceAction.transform, size.x / 2 + 12, size.y - 276, size.x / 2 - 12, 132);
            Box((RectTransform)synthesisAction.transform, 0, size.y - 120, size.x, 120);
            foreach (var button in new[] { equipAction, enhanceAction, synthesisAction }) Stretch(button.GetComponentInChildren<TMP_Text>().rectTransform, 12, 12, 12, 12);
        }
    }
    public static string StatName(EquipmentStatType type)
    {
        switch (type)
        {
            case EquipmentStatType.AttackPower: return "공격력"; case EquipmentStatType.AttackSpeed: return "공격속도";
            case EquipmentStatType.MaxHP: return "최대 체력"; case EquipmentStatType.Defense: return "방어력";
            case EquipmentStatType.HPRegen: return "체력 회복"; case EquipmentStatType.CriticalChance: return "치명 확률";
            case EquipmentStatType.CriticalDamage: return "치명 피해"; case EquipmentStatType.ArmorIgnoreRate: return "방어 관통";
            default: return type.ToString();
        }
    }
    void BuildSkills()
    {
        var page = pages[3];
        Text("Heading", page, "스킬 작업대", 16, 0, 0, 182, 44);
        Button("OpenSkillTree", page, "트리 관리", 216, 0, 120, 44, () => skillWindow?.Open(), "green");
        Scroll("SkillsScroll", page, 46, out var content, 80);
        string[] icons = { "sweep", "wipe", "spray" };
        for (int i = 0; i < 3; i++)
        {
            int category = i;
            var button = Button("SkillCategory_" + i, content, "", i * 116, 0, 108, 80, () => skillWindow?.OpenCategory(category));
            Icon("Icon", button.transform, Sprite(icons[i]), 38, 4, 32, 32);
            Text("Name", button.transform, SkillTreeDefinition.CategoryNames[i], 16, 4, 37, 100, 20, TextAlignmentOptions.Center);
            var points = Text("Points", button.transform, "", 12, 3, 61, 102, 18, TextAlignmentOptions.Center);
            refresh.Add(() => points.text = skills != null ? $"사용 가능 {skills.TreePoints((SkillCategory)category)}P" : "불러오는 중");
        }
    }
    void BuildChapterControls()
    {
        // Clip a fixed-size title from its center, preserving text and artwork proportions.
        var reveal = stageGroup.gameObject.AddComponent<ChapterTitleReveal>();
        reveal.Initialize();
        var titleRoot = reveal.Content;
        var art = Rect("ChapterTitleArt", titleRoot).gameObject.AddComponent<RawImage>();
        Box(art.rectTransform, 0, 0, 216, 56);
        art.raycastTarget = false;
        art.transform.SetAsFirstSibling();
        var shade = Rect("TitleShade", titleRoot).gameObject.AddComponent<Image>();
        Box(shade.rectTransform, 0, 0, 216, 56);
        shade.color = new Color(.035f, .055f, .09f, .72f); shade.raycastTarget = false;
        shade.transform.SetSiblingIndex(1);
        var line = Rect("ChapterAccent", titleRoot).gameObject.AddComponent<Image>();
        Box(line.rectTransform, 0, 54, 216, 2); line.raycastTarget = false;
        var title = Text("ChapterTitle", titleRoot, "", 16, 8, 8, 200, 23, TextAlignmentOptions.Center);
        title.color = PixelWorkshopTheme.Light;
        var map = Text("ChapterMap", titleRoot, "", 11, 8, 33, 200, 16, TextAlignmentOptions.Center);
        map.color = new Color(.83f, .88f, .92f);
        int chapter = -1, encounterStage = -1;
        EncounterMode mode = (EncounterMode)(-1);
        refresh.Add(() =>
        {
            var m = StageManager.Instance;
            if (m == null) return;
            if (!m.IsTransitioning && (chapter != m.Progress.Chapter || mode != m.Mode || encounterStage != m.currentStage))
            {
                chapter = m.Progress.Chapter; mode = m.Mode; encounterStage = m.currentStage;
                art.texture = ChapterArtLibrary.Background(chapter, mode);
                // Preserve the panoramic art's aspect ratio with a centered crop.
                if (art.texture != null)
                {
                    float fraction = Mathf.Min(1, (216f / 56f) / ((float)art.texture.width / art.texture.height));
                    art.uvRect = new Rect((1 - fraction) / 2, 0, fraction, 1);
                }
                line.color = ChapterCatalog.Tint(chapter);
                title.text = m.Chapter.Title + " " + m.StageLabel;
                map.text = ChapterCatalog.MapName(m.Progress);
                reveal.Present(chapter, encounterStage, mode);
            }
            if (promotionTab != null)
            {
                bool ready = m.Mode == EncounterMode.Normal && !m.IsTransitioning &&
                    (m.Progress.CanChallengeBoss || m.Progress.CanPromote);
                bool open = promotionWindow != null && promotionWindow.PageRoot != null && promotionWindow.PageRoot.gameObject.activeInHierarchy;
                if (open != promotionWasOpen)
                {
                    for (int i = 0; i < tabs.Length; i++) Selected(tabs[i], !open && SelectedTab == i);
                    promotionWasOpen = open;
                }
                Frame(promotionTab.GetComponent<Image>(), open ? "orange" : ready ? "green" : "paper");
                promotionTab.GetComponentInChildren<TMP_Text>().color = open || ready ? PixelWorkshopTheme.Light : Muted;
            }
            promotionWindow?.Refresh();
        });
    }

    void OpenPromotion()
    {
        if (popup == null) return;
        if (promotionWindow == null)
            promotionWindow = popup.GetComponent<PromotionWindowUI>() ?? popup.gameObject.AddComponent<PromotionWindowUI>();
        promotionWindow.Open();
    }

    void UpdateValues()
    {
        if (player == null || level == null) return;
        nickname.text = profileWindow != null ? profileWindow.Nickname : "청소부";
        level.text = $"Lv.{player.level}"; gold.text = $"{player.gold:N0}";
        hpLabel.text = $"HP {player.currentHP:0}/{player.GetFinalMaxHP():0}";
        Fill(hpFill, player.currentHP / Mathf.Max(1, player.GetFinalMaxHP()));
        bool running = controller != null && controller.currentState != PlayerController.PlayerState.Paused && controller.currentState != PlayerController.PlayerState.Dead;
        autoState.text = running ? "AUTO\nON" : "AUTO\n대기";
        for (int i = 0; i < 5; i++)
        {
            var skill = skills != null ? skills.GetEquipped(i) : null;
            combatIcons[i].sprite = SkillIcon(skill);
            float cooldown = skill != null ? skills.GetCooldown(skill.skillId) : 0;
            cooldowns[i].text = skill == null ? "빈칸" : cooldown > 0 ? cooldown.ToString("0.0") : "준비";
            Fill(cooldownFills[i], skill == null ? 0 : 1 - cooldown / Mathf.Max(.1f, skill.cooldown));
        }
        foreach (var action in refresh) action();
        if (popup != null && popup.IsOpen) UpdateEquipmentDetails();
    }
}
