using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 역할: 포인트 강화와 골드 강화 화면을 코드로 구성하고, 비용/버튼 상태를 갱신합니다.
public class UpgradeWindowUI : MonoBehaviour
{
    enum UpgradeMode
    {
        Level,
        Gold
    }

    public PlayerStats player;
    public UIManager uiManager;

    [Header("UI 에셋")]
    public Sprite panelSprite;
    public Sprite insetPanelSprite;
    public Sprite normalButtonSprite;
    public Sprite normalButtonPressedSprite;
    public Sprite primaryButtonSprite;
    public Sprite primaryButtonPressedSprite;

    [Header("갱신")]
    public float refreshInterval = 0.1f;

    readonly Dictionary<string, TMP_Text> valueTexts = new Dictionary<string, TMP_Text>();
    readonly Dictionary<string, TMP_Text> costTexts = new Dictionary<string, TMP_Text>();
    readonly Dictionary<string, Button> actionButtons = new Dictionary<string, Button>();

    RectTransform root;
    RectTransform levelContent;
    RectTransform goldContent;
    Button levelTabButton;
    Button goldTabButton;
    TMP_Text resourceText;
    UpgradeMode currentMode = UpgradeMode.Level;
    float nextRefreshTime;

    void OnEnable()
    {
        EnsureReferences();
        BuildIfNeeded();
        nextRefreshTime = 0f;
        ShowLevelUpgrade();
    }

    void Update()
    {
        if (Time.unscaledTime < nextRefreshTime) return;

        nextRefreshTime = Time.unscaledTime + Mathf.Max(0.02f, refreshInterval);
        Refresh();
    }

    void EnsureReferences()
    {
        // 인스펙터 연결이 비어 있어도 씬에서 필요한 참조를 찾아옵니다.
        if (uiManager == null)
            uiManager = FindAnyObjectByType<UIManager>();

        if (player == null)
            player = uiManager != null && uiManager.player != null
                ? uiManager.player
                : FindAnyObjectByType<PlayerStats>();
    }

    void BuildIfNeeded()
    {
        // 강화창 UI는 처음 활성화될 때 한 번만 만들고, 이후에는 값만 갱신합니다.
        if (root != null) return;

        HideLegacyUpgradeUI();

        root = CreateRect("UpgradeWindowRoot", transform);
        Stretch(root, new Vector2(18f, 18f), new Vector2(-18f, -18f));

        CreateText("Title", root, "업그레이드", 38f, new Vector2(0f, 292f), new Vector2(900f, 56f), TextAlignmentOptions.Center);

        levelTabButton = CreateButton("LevelTab", root, "포인트", new Vector2(-130f, 226f), new Vector2(236f, 72f), primaryButtonSprite, primaryButtonPressedSprite);
        levelTabButton.onClick.AddListener(ShowLevelUpgrade);

        goldTabButton = CreateButton("GoldTab", root, "골드", new Vector2(130f, 226f), new Vector2(236f, 72f), normalButtonSprite, normalButtonPressedSprite);
        goldTabButton.onClick.AddListener(ShowGoldUpgrade);

        resourceText = CreateText("ResourceText", root, "", 28f, new Vector2(0f, 172f), new Vector2(900f, 42f), TextAlignmentOptions.Center);

        levelContent = CreateRect("LevelContent", root);
        SetRect(levelContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -66f), new Vector2(940f, 448f));
        CreateUpgradeCard(levelContent, "공격력", "levelAttack", "포인트 1", new Vector2(0f, 138f), new Vector2(900f, 124f), () => player?.AddAttackPower());
        CreateUpgradeCard(levelContent, "공격속도", "levelSpeed", "포인트 1", new Vector2(0f, 0f), new Vector2(900f, 124f), () => player?.AddAttackSpeed());
        CreateUpgradeCard(levelContent, "체력 회복", "levelRegen", "포인트 1", new Vector2(0f, -138f), new Vector2(900f, 124f), () => player?.AddHPRegen());

        goldContent = CreateRect("GoldContent", root);
        SetRect(goldContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -66f), new Vector2(940f, 560f));
        CreateUpgradeCard(goldContent, "공격력", "goldAttack", "", new Vector2(-228f, 162f), new Vector2(438f, 108f), UpgradeGoldAttack);
        CreateUpgradeCard(goldContent, "공격속도", "goldSpeed", "", new Vector2(228f, 162f), new Vector2(438f, 108f), UpgradeGoldSpeed);
        CreateUpgradeCard(goldContent, "체력 회복", "goldRegen", "", new Vector2(-228f, 54f), new Vector2(438f, 108f), UpgradeGoldRegen);
        CreateUpgradeCard(goldContent, "치명타 확률", "goldCritChance", "", new Vector2(228f, 54f), new Vector2(438f, 108f), UpgradeGoldCritChance);
        CreateUpgradeCard(goldContent, "치명타", "goldCritDamage", "", new Vector2(-228f, -54f), new Vector2(438f, 108f), UpgradeGoldCritDamage);
        CreateUpgradeCard(goldContent, "관통", "goldArmorIgnore", "", new Vector2(228f, -54f), new Vector2(438f, 108f), UpgradeGoldArmorIgnore);
        CreateUpgradeCard(goldContent, "골드 획득량", "goldGain", "", new Vector2(-228f, -162f), new Vector2(438f, 108f), UpgradeGoldGain);
        CreateUpgradeCard(goldContent, "경험치 획득량", "expGain", "", new Vector2(228f, -162f), new Vector2(438f, 108f), UpgradeExpGain);
    }

    public void ShowLevelUpgrade()
    {
        currentMode = UpgradeMode.Level;
        SetContentActive();
        nextRefreshTime = 0f;
        Refresh();
    }

    public void ShowGoldUpgrade()
    {
        currentMode = UpgradeMode.Gold;
        SetContentActive();
        nextRefreshTime = 0f;
        Refresh();
    }

    void SetContentActive()
    {
        // 현재 선택한 강화 모드에 맞춰 포인트/골드 영역을 바꿉니다.
        if (levelContent != null)
            levelContent.gameObject.SetActive(currentMode == UpgradeMode.Level);

        if (goldContent != null)
            goldContent.gameObject.SetActive(currentMode == UpgradeMode.Gold);

        SetButtonVisual(levelTabButton, currentMode == UpgradeMode.Level);
        SetButtonVisual(goldTabButton, currentMode == UpgradeMode.Gold);
    }

    void HideLegacyUpgradeUI()
    {
        // 새 카드형 UI와 기존 버튼/패널이 겹치지 않게 기존 표시물만 숨긴다.
        SetLegacyObjectActive("LV_UpgradeUI", false);
        SetLegacyObjectActive("GD_UpgradeUI", false);
        SetLegacyObjectActive("LVUP_Button", false);
        SetLegacyObjectActive("GDUP_Button", false);
    }

    void SetLegacyObjectActive(string objectName, bool active)
    {
        Transform child = transform.Find(objectName);
        if (child != null)
            child.gameObject.SetActive(active);
    }

    void Refresh()
    {
        // 현재 스탯, 강화 비용, 버튼 활성 상태를 한 번에 맞춥니다.
        if (player == null || valueTexts.Count == 0) return;

        // 버튼 비용과 현재 스탯을 같은 타이밍에 갱신한다.
        SetValue("levelAttack", player.GetFinalAttackPower().ToString("F0"));
        SetValue("levelSpeed", player.GetFinalAttackSpeed().ToString("F2"));
        SetValue("levelRegen", $"{player.GetFinalHPRegen():F1}/s");

        SetValue("goldAttack", player.GetFinalAttackPower().ToString("F0"));
        SetValue("goldSpeed", player.GetFinalAttackSpeed().ToString("F2"));
        SetValue("goldRegen", $"{player.GetFinalHPRegen():F1}/s");
        SetValue("goldCritChance", $"{player.GetFinalCriticalChance():F1}%");
        SetValue("goldCritDamage", $"{player.GetFinalCriticalDamage():F0}%");
        SetValue("goldArmorIgnore", $"{player.GetFinalArmorIgnoreRate():F1}%");
        SetValue("goldGain", $"{player.GetGoldGainMultiplier() * 100:F0}%");
        SetValue("expGain", $"{player.GetExpGainMultiplier() * 100:F0}%");

        float goldAttackCost = GetGoldCost(player.goldAttackPowerLevel);
        float goldSpeedCost = GetGoldCost(player.goldAttackSpeedLevel);
        float goldRegenCost = GetGoldCost(player.goldHPRegenLevel);
        float goldCritChanceCost = GetGoldCost(player.goldCriticalChanceLevel);
        float goldCritDamageCost = GetGoldCost(player.goldCriticalDamageLevel);
        float goldArmorIgnoreCost = GetGoldCost(player.goldArmorIgnoreLevel);
        float goldGainCost = GetGoldCost(player.goldGainLevel);
        float expGainCost = GetGoldCost(player.expGainLevel);

        SetCost("goldAttack", goldAttackCost);
        SetCost("goldSpeed", goldSpeedCost);
        SetCost("goldRegen", goldRegenCost);
        SetCost("goldCritChance", goldCritChanceCost);
        SetCost("goldCritDamage", goldCritDamageCost);
        SetCost("goldArmorIgnore", goldArmorIgnoreCost);
        SetCost("goldGain", goldGainCost);
        SetCost("expGain", expGainCost);

        bool hasPoint = player.freeStatPoint > 0;
        SetButtonInteractable("levelAttack", hasPoint);
        SetButtonInteractable("levelSpeed", hasPoint);
        SetButtonInteractable("levelRegen", hasPoint);

        SetGoldButtonInteractable("goldAttack", goldAttackCost);
        SetGoldButtonInteractable("goldSpeed", goldSpeedCost);
        SetGoldButtonInteractable("goldRegen", goldRegenCost);
        SetGoldButtonInteractable("goldCritChance", goldCritChanceCost);
        SetGoldButtonInteractable("goldCritDamage", goldCritDamageCost);
        SetGoldButtonInteractable("goldArmorIgnore", goldArmorIgnoreCost);
        SetGoldButtonInteractable("goldGain", goldGainCost);
        SetGoldButtonInteractable("expGain", expGainCost);

        if (resourceText != null)
        {
            string resourceValue = currentMode == UpgradeMode.Level
                ? $"보유 포인트 {player.freeStatPoint}"
                : $"보유 골드 {player.gold:F0}";

            if (resourceText.text != resourceValue)
                resourceText.text = resourceValue;
        }
    }

    void InvokeUpgrade(Action upgradeAction)
    {
        upgradeAction?.Invoke();
        nextRefreshTime = 0f;
        Refresh();
    }

    void UpgradeGoldAttack()
    {
        if (player != null)
            player.UpgradeAttackPower(GetGoldCost(player.goldAttackPowerLevel));
    }

    void UpgradeGoldSpeed()
    {
        if (player != null)
            player.UpgradeAttackSpeed(GetGoldCost(player.goldAttackSpeedLevel));
    }

    void UpgradeGoldRegen()
    {
        if (player != null)
            player.UpgradeHPRegen(GetGoldCost(player.goldHPRegenLevel));
    }

    void UpgradeGoldCritChance()
    {
        if (player != null)
            player.UpgradeCriticalChance(GetGoldCost(player.goldCriticalChanceLevel));
    }

    void UpgradeGoldCritDamage()
    {
        if (player != null)
            player.UpgradeCriticalDamage(GetGoldCost(player.goldCriticalDamageLevel));
    }

    void UpgradeGoldArmorIgnore()
    {
        if (player != null)
            player.UpgradeArmorIgnore(GetGoldCost(player.goldArmorIgnoreLevel));
    }

    void UpgradeGoldGain()
    {
        if (player != null)
            player.UpgradeGoldGain(GetGoldCost(player.goldGainLevel));
    }

    void UpgradeExpGain()
    {
        if (player != null)
            player.UpgradeExpGain(GetGoldCost(player.expGainLevel));
    }

    float GetGoldCost(int level)
    {
        float baseCost = uiManager != null ? uiManager.baseCost : 1f;
        float growth = uiManager != null ? uiManager.costGrowth : 1.1f;
        return Mathf.Floor(baseCost * Mathf.Pow(growth, level));
    }

    void SetValue(string key, string value)
    {
        if (valueTexts.TryGetValue(key, out TMP_Text text))
        {
            if (text.text != value)
                text.text = value;
        }
    }

    void SetCost(string key, float cost)
    {
        if (costTexts.TryGetValue(key, out TMP_Text text))
        {
            string value = $"{cost:F0}G";
            if (text.text != value)
                text.text = value;
        }
    }

    void SetGoldButtonInteractable(string key, float cost)
    {
        SetButtonInteractable(key, player != null && player.gold >= cost);
    }

    void SetButtonInteractable(string key, bool interactable)
    {
        if (actionButtons.TryGetValue(key, out Button button))
        {
            button.interactable = interactable;
            ApplyUpgradeButtonAppearance(button, interactable);
        }
    }

    // 강화 가능 여부를 색과 스프라이트 모두로 표시한다.
    // SpriteSwap은 누르고 있는 동안 pressedSprite를 표시해 클릭 피드백도 제공한다.
    void ApplyUpgradeButtonAppearance(Button button, bool canUpgrade)
    {
        if (button == null) return;

        Image image = button.targetGraphic as Image;
        if (image != null)
        {
            image.sprite = canUpgrade ? normalButtonSprite : primaryButtonSprite;
            image.color = canUpgrade
                ? new Color(1f, 0.97f, 0.88f, 1f)
                : new Color(0.50f, 0.50f, 0.50f, 0.9f);
        }

        SpriteState state = button.spriteState;
        state.highlightedSprite = canUpgrade ? normalButtonSprite : primaryButtonSprite;
        state.pressedSprite = canUpgrade ? normalButtonPressedSprite : primaryButtonPressedSprite;
        state.selectedSprite = canUpgrade ? normalButtonSprite : primaryButtonSprite;
        state.disabledSprite = primaryButtonSprite;
        button.spriteState = state;

        TMP_Text buttonText = button.GetComponentInChildren<TMP_Text>();
        if (buttonText != null)
            buttonText.color = canUpgrade
                ? new Color(0.20f, 0.10f, 0.03f, 1f)
                : new Color(0.22f, 0.22f, 0.22f, 0.82f);
    }

    void CreateUpgradeCard(RectTransform parent, string label, string key, string cost, Vector2 anchoredPosition, Vector2 size, Action onClick)
    {
        RectTransform card = CreatePanel($"{key}Card", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPosition, size, insetPanelSprite);

        bool compactCard = size.x < 600f;
        float halfWidth = size.x * 0.5f;
        float labelX = compactCard ? -halfWidth + 88f : -halfWidth + 170f;
        float buttonWidth = compactCard ? 148f : 184f;
        float buttonX = halfWidth - buttonWidth * 0.5f - 18f;
        float costWidth = compactCard ? 96f : 148f;
        float costX = buttonX - buttonWidth * 0.5f - costWidth * 0.5f - 12f;
        float labelWidth = compactCard ? 140f : 300f;

        TMP_Text labelText = CreateText($"{key}Label", card, label, 24f, new Vector2(labelX, 22f), new Vector2(labelWidth, 30f), TextAlignmentOptions.Left);
        labelText.color = new Color(0.38f, 0.31f, 0.22f, 1f);

        TMP_Text valueText = CreateText($"{key}Value", card, "-", 31f, new Vector2(labelX, -22f), new Vector2(labelWidth, 38f), TextAlignmentOptions.Left);
        valueTexts[key] = valueText;

        TMP_Text costText = CreateText($"{key}Cost", card, cost, compactCard ? 22f : 25f, new Vector2(costX, 0f), new Vector2(costWidth, 44f), TextAlignmentOptions.Center);
        costTexts[key] = costText;

        Button button = CreateButton($"{key}Button", card, "강화", new Vector2(buttonX, 0f), new Vector2(buttonWidth, 82f), primaryButtonSprite, primaryButtonPressedSprite);

        button.onClick.AddListener(() => InvokeUpgrade(onClick));
        actionButtons[key] = button;
    }

    void SetButtonVisual(Button button, bool active)
    {
        if (button == null) return;

        Sprite normal = active ? primaryButtonSprite : normalButtonSprite;
        Sprite pressed = active ? primaryButtonPressedSprite : normalButtonPressedSprite;
        Image image = button.targetGraphic as Image;

        if (image != null && normal != null)
            image.sprite = normal;

        if (pressed != null)
        {
            SpriteState state = button.spriteState;
            state.highlightedSprite = normal;
            state.pressedSprite = pressed;
            state.selectedSprite = normal;
            button.spriteState = state;
        }
    }

    RectTransform CreateRect(string name, Transform parent)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    RectTransform CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size, Sprite sprite)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, anchorMin, anchorMax, pivot, anchoredPosition, size);

        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.color = sprite != null ? Color.white : new Color(0.92f, 0.86f, 0.72f, 0.92f);
        image.raycastTarget = false;
        return rect;
    }

    Button CreateButton(string name, Transform parent, string label, Vector2 anchoredPosition, Vector2 size, Sprite normalSprite, Sprite pressedSprite)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPosition, size);

        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = normalSprite;
        image.type = normalSprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.color = normalSprite != null ? Color.white : new Color(0.86f, 0.78f, 0.62f, 1f);
        image.raycastTarget = true;

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        if (pressedSprite != null)
        {
            button.transition = Selectable.Transition.SpriteSwap;
            SpriteState state = button.spriteState;
            state.highlightedSprite = normalSprite;
            state.pressedSprite = pressedSprite;
            state.selectedSprite = normalSprite;
            button.spriteState = state;
        }

        CreateText("Text", rect, label, 28f, Vector2.zero, size, TextAlignmentOptions.Center);
        return button;
    }

    TMP_Text CreateText(string name, Transform parent, string text, float fontSize, Vector2 anchoredPosition, Vector2 size, TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPosition, size);

        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.color = new Color(0.196f, 0.196f, 0.196f, 1f);
        label.alignment = alignment;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.Normal;
        KoreanFontApplier.Apply(label);
        return label;
    }

    void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
    }
}
