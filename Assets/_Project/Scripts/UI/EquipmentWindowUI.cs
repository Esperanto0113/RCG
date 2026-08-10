using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 역할: 장비 장착 슬롯, 인벤토리 목록, 장착/해제 확인 팝업을 관리합니다.
public class EquipmentWindowUI : MonoBehaviour
{
    public EquipmentManager equipmentManager;

    [Header("테스트 인벤토리")]
    public bool addStartingInventoryIfEmpty = true;
    public List<EquipmentData> startingInventoryData = new List<EquipmentData>();

    [Header("UI 에셋")]
    public Sprite panelSprite;
    public Sprite insetPanelSprite;
    public Sprite slotButtonSprite;
    public Sprite slotButtonPressedSprite;
    public Sprite actionButtonSprite;
    public Sprite actionButtonPressedSprite;
    public Sprite confirmButtonSprite;
    public Sprite cancelButtonSprite;

    readonly Dictionary<EquipmentSlot, TMP_Text> equippedNameTexts = new Dictionary<EquipmentSlot, TMP_Text>();
    readonly Dictionary<EquipmentSlot, Image> equippedIconImages = new Dictionary<EquipmentSlot, Image>();
    readonly List<GameObject> inventoryCards = new List<GameObject>();

    RectTransform root;
    RectTransform inventoryGrid;
    TMP_Text detailText;
    TMP_Text emptyInventoryText;
    GameObject confirmPopup;
    TMP_Text confirmText;
    Button enhanceButton;

    OwnedEquipment selectedEquipment;
    EquipmentSlot selectedSlot;
    bool confirmUnequip;

    void OnEnable()
    {
        EnsureEquipmentManager();
        EnsureStartingInventory();
        BuildIfNeeded();
        SubscribeToEquipmentChanges();
        RefreshAll();
    }

    void OnDisable()
    {
        if (equipmentManager != null)
            equipmentManager.EquipmentChanged -= RefreshAll;
    }

    void SubscribeToEquipmentChanges()
    {
        if (equipmentManager == null) return;

        // OnEnable이 반복되어도 중복 구독 없이 한 번만 갱신되게 합니다.
        equipmentManager.EquipmentChanged -= RefreshAll;
        equipmentManager.EquipmentChanged += RefreshAll;
    }

    void EnsureEquipmentManager()
    {
        // 장비 매니저가 없으면 플레이어 오브젝트에서 찾거나 임시로 붙입니다.
        if (equipmentManager != null) return;

        equipmentManager = FindAnyObjectByType<EquipmentManager>();
        if (equipmentManager != null) return;

        PlayerStats player = FindAnyObjectByType<PlayerStats>();
        if (player == null) return;

        equipmentManager = player.GetComponent<EquipmentManager>();
        if (equipmentManager == null)
            equipmentManager = player.gameObject.AddComponent<EquipmentManager>();

        equipmentManager.player = player;
    }

    void EnsureStartingInventory()
    {
        if (!addStartingInventoryIfEmpty || equipmentManager == null) return;
        if (equipmentManager.inventory == null)
            equipmentManager.inventory = new List<OwnedEquipment>();

        // 장비 드랍 시스템이 붙기 전까지 테스트용 장비를 인벤토리에 채운다.
        if (equipmentManager.inventory.Count > 0) return;

        foreach (EquipmentData data in startingInventoryData)
        {
            equipmentManager.AddEquipment(data);
        }
    }

    void BuildIfNeeded()
    {
        // 장비창 UI는 처음 열릴 때만 만들고, 이후에는 목록과 텍스트만 다시 그립니다.
        if (root != null) return;

        // Item_Info가 열릴 때 장착 슬롯과 인벤토리 패널을 한 번만 만든다.
        Transform existing = transform.Find("EquipmentWindowRoot");
        if (existing != null)
        {
            root = existing as RectTransform;
            return;
        }

        root = CreateRect("EquipmentWindowRoot", transform);
        Stretch(root, new Vector2(18f, 18f), new Vector2(-18f, -18f));

        RectTransform leftPanel = CreatePanel("EquippedSlots", root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(340f, 640f), panelSprite);
        CreateText("EquippedTitle", leftPanel, "장착 장비", 34f, new Vector2(0f, 286f), new Vector2(300f, 52f), TextAlignmentOptions.Center);

        CreateEquippedSlot(leftPanel, EquipmentSlot.CleaningTool, "청소도구", new Vector2(0f, 190f));
        CreateEquippedSlot(leftPanel, EquipmentSlot.Detergent, "세제", new Vector2(0f, 62f));
        CreateEquippedSlot(leftPanel, EquipmentSlot.Gloves, "장갑", new Vector2(0f, -66f));
        CreateEquippedSlot(leftPanel, EquipmentSlot.Workwear, "작업복", new Vector2(0f, -194f));

        RectTransform rightPanel = CreatePanel("InventoryPanel", root, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(600f, 640f), panelSprite);
        CreateText("InventoryTitle", rightPanel, "인벤토리", 34f, new Vector2(0f, 286f), new Vector2(550f, 52f), TextAlignmentOptions.Center);

        inventoryGrid = CreateRect("InventoryGrid", rightPanel);
        SetRect(inventoryGrid, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 62f), new Vector2(550f, 390f));

        emptyInventoryText = CreateText("EmptyInventory", rightPanel, "보유 장비가 없습니다", 28f, new Vector2(0f, 62f), new Vector2(520f, 64f), TextAlignmentOptions.Center);
        detailText = CreateText("DetailText", rightPanel, "장비를 선택하면 착용 여부를 물어봅니다.", 24f, new Vector2(0f, -238f), new Vector2(530f, 112f), TextAlignmentOptions.TopLeft);

        BuildConfirmPopup();
    }

    void CreateEquippedSlot(RectTransform parent, EquipmentSlot slot, string label, Vector2 anchoredPosition)
    {
        Button button = CreateButton($"{slot}Slot", parent, "", anchoredPosition, new Vector2(300f, 112f), slotButtonSprite, slotButtonPressedSprite);
        button.onClick.AddListener(() => OnEquippedSlotClicked(slot));

        Image icon = CreateImage($"{slot}Icon", button.transform, null, new Vector2(-106f, 0f), new Vector2(64f, 64f));
        TMP_Text labelText = CreateText($"{slot}Label", button.transform, label, 22f, new Vector2(38f, 25f), new Vector2(200f, 30f), TextAlignmentOptions.Left);
        labelText.color = new Color(0.38f, 0.31f, 0.22f, 1f);
        TMP_Text nameText = CreateText($"{slot}Name", button.transform, "비어 있음", 29f, new Vector2(38f, -20f), new Vector2(200f, 40f), TextAlignmentOptions.Left);

        equippedIconImages[slot] = icon;
        equippedNameTexts[slot] = nameText;
    }

    void BuildConfirmPopup()
    {
        confirmPopup = CreatePanel("ConfirmPopup", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 300f), panelSprite).gameObject;

        RectTransform popupRect = confirmPopup.GetComponent<RectTransform>();
        Image popupImage = confirmPopup.GetComponent<Image>();
        if (popupImage != null)
            popupImage.raycastTarget = true;

        confirmText = CreateText("ConfirmText", popupRect, "", 34f, new Vector2(0f, 66f), new Vector2(620f, 96f), TextAlignmentOptions.Center);

        enhanceButton = CreateButton("Enhance", popupRect, "강화", new Vector2(-210f, -82f), new Vector2(180f, 82f), actionButtonSprite, actionButtonPressedSprite);
        enhanceButton.onClick.AddListener(OnEnhanceClicked);

        Button yesButton = CreateButton("ConfirmYes", popupRect, "확인", new Vector2(0f, -82f), new Vector2(180f, 82f), confirmButtonSprite, actionButtonPressedSprite);
        yesButton.onClick.AddListener(OnConfirmYes);

        Button noButton = CreateButton("ConfirmNo", popupRect, "취소", new Vector2(210f, -82f), new Vector2(180f, 82f), cancelButtonSprite, slotButtonPressedSprite);
        noButton.onClick.AddListener(HideConfirm);

        confirmPopup.SetActive(false);
    }

    void RefreshAll()
    {
        // 장착 슬롯, 인벤토리, 상세 설명을 같은 타이밍에 동기화합니다.
        // 장착/인벤토리/상세 설명은 항상 같은 타이밍에 다시 그린다.
        RefreshEquippedSlots();
        RefreshInventory();
        RefreshDetail();
    }

    void RefreshEquippedSlots()
    {
        foreach (EquipmentSlot slot in equippedNameTexts.Keys)
        {
            OwnedEquipment equipped = equipmentManager != null ? equipmentManager.GetEquipped(slot) : null;
            TMP_Text nameText = equippedNameTexts[slot];
            Image iconImage = equippedIconImages[slot];

            if (equipped?.data == null)
            {
                nameText.text = "비어 있음";
                iconImage.sprite = null;
                iconImage.color = new Color(1f, 1f, 1f, 0.18f);
                continue;
            }

            nameText.text = equipped.data.equipmentName;
            iconImage.sprite = equipped.data.icon;
            iconImage.color = equipped.data.icon != null ? Color.white : GradeColor(equipped.data.grade);
        }
    }

    void RefreshInventory()
    {
        foreach (GameObject card in inventoryCards)
        {
            Destroy(card);
        }

        inventoryCards.Clear();

        if (inventoryGrid == null || equipmentManager == null) return;

        if (equipmentManager.inventory == null)
            equipmentManager.inventory = new List<OwnedEquipment>();

        emptyInventoryText.gameObject.SetActive(equipmentManager.inventory.Count == 0);

        const int columns = 4;
        Vector2 cardSize = new Vector2(112f, 112f);
        Vector2 spacing = new Vector2(126f, 126f);

        for (int i = 0; i < equipmentManager.inventory.Count; i++)
        {
            OwnedEquipment equipment = equipmentManager.inventory[i];
            int column = i % columns;
            int row = i / columns;

            Vector2 position = new Vector2((column - 1.5f) * spacing.x, (1f - row) * spacing.y);
            Button card = CreateInventoryCard(inventoryGrid, equipment, position, cardSize);
            inventoryCards.Add(card.gameObject);
        }
    }

    Button CreateInventoryCard(RectTransform parent, OwnedEquipment equipment, Vector2 anchoredPosition, Vector2 size)
    {
        Button button = CreateButton("InventoryEquipment", parent, "", anchoredPosition, size, slotButtonSprite, slotButtonPressedSprite);
        button.onClick.AddListener(() => OnInventoryEquipmentClicked(equipment));

        Image icon = CreateImage("Icon", button.transform, equipment?.data?.icon, Vector2.zero, new Vector2(82f, 82f));
        icon.color = equipment?.data?.icon != null ? Color.white : GradeColor(equipment?.data?.grade ?? EquipmentGrade.Common);

        TMP_Text mark = CreateText("EquippedMark", button.transform, equipmentManager != null && equipmentManager.IsEquipped(equipment) ? "E" : "", 24f, new Vector2(38f, -38f), new Vector2(30f, 30f), TextAlignmentOptions.Center);
        mark.color = new Color(0.1f, 0.35f, 0.9f, 1f);

        return button;
    }

    void RefreshDetail()
    {
        if (detailText == null) return;

        if (selectedEquipment?.data == null)
        {
            detailText.text = "장비를 선택하면 착용 여부를 물어봅니다.";
            return;
        }

        EquipmentData data = selectedEquipment.data;
        float multiplier = selectedEquipment.GetEnhanceMultiplier();
        detailText.text = $"{data.equipmentName} +{selectedEquipment.enhanceLevel}\n{SlotLabel(data.slot)} / {GradeLabel(data.grade)}\n{OptionSummary(data, multiplier)}";
    }

    void OnInventoryEquipmentClicked(OwnedEquipment equipment)
    {
        if (equipment?.data == null) return;

        selectedEquipment = equipment;
        selectedSlot = equipment.data.slot;
        confirmUnequip = false;
        RefreshDetail();

        ShowConfirm($"{equipment.data.equipmentName}\n착용할까요?");
    }

    void OnEquippedSlotClicked(EquipmentSlot slot)
    {
        OwnedEquipment equipped = equipmentManager != null ? equipmentManager.GetEquipped(slot) : null;
        selectedSlot = slot;
        selectedEquipment = equipped;

        if (equipped?.data == null)
        {
            confirmUnequip = false;
            RefreshDetail();
            return;
        }

        confirmUnequip = true;
        RefreshDetail();
        ShowConfirm($"{equipped.data.equipmentName}\n해제할까요?");
    }

    void ShowConfirm(string message)
    {
        if (confirmPopup == null || confirmText == null) return;

        confirmText.text = message;
        if (enhanceButton != null)
        {
            bool canEnhance = !confirmUnequip && selectedEquipment?.data != null && equipmentManager != null;
            enhanceButton.gameObject.SetActive(canEnhance);

            if (canEnhance)
            {
                float cost = equipmentManager.GetEnhanceCost(selectedEquipment);
                enhanceButton.GetComponentInChildren<TMP_Text>().text = $"강화\n{cost:F0}G";
                enhanceButton.interactable = equipmentManager.player != null && equipmentManager.player.gold >= cost;
            }
        }
        confirmPopup.SetActive(true);
    }

    void HideConfirm()
    {
        if (confirmPopup != null)
            confirmPopup.SetActive(false);
    }

    void OnConfirmYes()
    {
        // 확인 팝업에서 결정된 장착/해제 동작을 실제 EquipmentManager에 전달합니다.
        if (equipmentManager == null) return;

        // 확인 팝업의 현재 모드에 따라 장착 또는 해제를 실행한다.
        if (confirmUnequip)
            equipmentManager.Unequip(selectedSlot);
        else
            equipmentManager.Equip(selectedEquipment);

        HideConfirm();
        RefreshAll();
    }

    void OnEnhanceClicked()
    {
        if (equipmentManager == null || selectedEquipment?.data == null) return;

        float cost = equipmentManager.GetEnhanceCost(selectedEquipment);
        if (!equipmentManager.TryEnhance(selectedEquipment))
        {
            ShowConfirm($"골드가 부족합니다.\n강화 비용: {cost:F0}G");
            return;
        }

        RefreshAll();
        ShowConfirm($"{selectedEquipment.data.equipmentName}\n+{selectedEquipment.enhanceLevel} 강화 완료!");
    }

    string OptionSummary(EquipmentData data, float multiplier = 1f)
    {
        if (data.options == null || data.options.Count == 0)
            return "옵션 없음";

        List<string> parts = new List<string>();
        foreach (EquipmentOption option in data.options)
        {
            parts.Add($"{StatLabel(option.statType)} +{option.value * multiplier:g}");
        }

        return string.Join(", ", parts);
    }

    string SlotLabel(EquipmentSlot slot)
    {
        switch (slot)
        {
            case EquipmentSlot.CleaningTool:
                return "청소도구";
            case EquipmentSlot.Detergent:
                return "세제";
            case EquipmentSlot.Gloves:
                return "장갑";
            case EquipmentSlot.Workwear:
                return "작업복";
            default:
                return "장비";
        }
    }

    string GradeLabel(EquipmentGrade grade)
    {
        switch (grade)
        {
            case EquipmentGrade.Common:
                return "일반";
            case EquipmentGrade.Uncommon:
                return "고급";
            case EquipmentGrade.Rare:
                return "희귀";
            case EquipmentGrade.Epic:
                return "영웅";
            case EquipmentGrade.Legendary:
                return "전설";
            default:
                return "일반";
        }
    }

    string StatLabel(EquipmentStatType statType)
    {
        switch (statType)
        {
            case EquipmentStatType.AttackPower:
                return "공격력";
            case EquipmentStatType.AttackSpeed:
                return "공격속도";
            case EquipmentStatType.MaxHP:
                return "최대 체력";
            case EquipmentStatType.Defense:
                return "방어력";
            case EquipmentStatType.HPRegen:
                return "체력 회복";
            case EquipmentStatType.CriticalChance:
                return "치명타 확률";
            case EquipmentStatType.CriticalDamage:
                return "치명타";
            case EquipmentStatType.ArmorIgnoreRate:
                return "관통";
            default:
                return "옵션";
        }
    }

    Color GradeColor(EquipmentGrade grade)
    {
        switch (grade)
        {
            case EquipmentGrade.Common:
                return new Color(0.77f, 0.72f, 0.62f, 1f);
            case EquipmentGrade.Uncommon:
                return new Color(0.42f, 0.76f, 0.42f, 1f);
            case EquipmentGrade.Rare:
                return new Color(0.32f, 0.58f, 0.96f, 1f);
            case EquipmentGrade.Epic:
                return new Color(0.68f, 0.42f, 0.9f, 1f);
            case EquipmentGrade.Legendary:
                return new Color(0.95f, 0.72f, 0.25f, 1f);
            default:
                return Color.white;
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

        if (!string.IsNullOrEmpty(label))
            CreateText("Text", rect, label, 28f, Vector2.zero, size, TextAlignmentOptions.Center);

        return button;
    }

    Image CreateImage(string name, Transform parent, Sprite sprite, Vector2 anchoredPosition, Vector2 size)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPosition, size);

        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = sprite != null ? Color.white : new Color(1f, 1f, 1f, 0.18f);
        image.raycastTarget = false;
        image.preserveAspect = true;
        return image;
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
