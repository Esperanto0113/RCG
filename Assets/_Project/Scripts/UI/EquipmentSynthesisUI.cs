using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PixelWorkshopTheme;

// Uses the shared popup shell and the same 300px pixel grid as the workshop.
public sealed class EquipmentSynthesisUI : MonoBehaviour
{
    EquipmentManager manager;
    ContentPopupUI popup;
    EquipmentData selected;
    RectTransform root, content, recipes;
    ScrollRect scroll;
    TMP_Text recipeTitle, resultName, resultStats, status;
    Image resultIcon;
    Button combine;
    readonly Image[] materialIcons = new Image[3];
    readonly TMP_Text[] materialLabels = new TMP_Text[3];
    readonly List<EquipmentData> sources = new List<EquipmentData>();
    float contentHeight;
    static readonly string[] Grades = { "일반", "고급", "희귀", "영웅", "전설" };

    public void Open(EquipmentManager owner, ContentPopupUI shell, EquipmentData preferred = null)
    {
        if (owner == null || shell == null) return;
        if (manager != owner)
        {
            if (manager != null) manager.EquipmentChanged -= Refresh;
            manager = owner;
            manager.EquipmentChanged += Refresh;
        }
        popup = shell;
        popup.Open("장비 합성");
        if (root == null) Build();
        selected = preferred;
        popup.ShowContent(root);
        Refresh();
        scroll.verticalNormalizedPosition = 1;
    }

    void OnDestroy()
    {
        if (manager != null) manager.EquipmentChanged -= Refresh;
    }

    void LateUpdate()
    {
        if (root != null && root.gameObject.activeInHierarchy) Layout();
    }

    void Build()
    {
        root = Rect("EquipmentSynthesis", popup.ContentRoot); Stretch(root);
        scroll = root.gameObject.AddComponent<ScrollRect>();
        var viewport = Rect("Viewport", root); Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        var hit = viewport.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        content = Rect("Content", viewport);
        scroll.viewport = viewport; scroll.content = content;
        scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 36;

        var badge = Panel("RecipeBadge", content, 0, 0, 300, 30, "green");
        Text("Rule", badge.transform, "동일 장비 3개  >  상위 등급 1개", 14, 4, 2, 292, 26,
            TextAlignmentOptions.Center).color = PixelWorkshopTheme.Light;
        var rules = Text("Protection", content, "성공률 100% · 골드 소모 없음\n장착 중 / 강화한 장비는 재료에서 제외", 12, 0, 36, 300, 40);
        rules.color = Muted;
        recipeTitle = Text("RecipeTitle", content, "", 16, 0, 82, 300, 24);
        for (int i = 0; i < 3; i++)
        {
            var card = Panel("Material_" + i, content, 12 + i * 100, 114, 76, 78);
            materialIcons[i] = Icon("Icon", card.transform, null, 20, 6, 36, 36);
            materialLabels[i] = Text("State", card.transform, "", 12, 2, 48, 72, 24, TextAlignmentOptions.Center);
            if (i < 2) Text("Plus_" + i, content, "+", 16, 88 + i * 100, 134, 24, 24, TextAlignmentOptions.Center);
        }
        Text("Arrow", content, "결과", 12, 0, 198, 300, 22, TextAlignmentOptions.Center).color = Muted;
        var result = Panel("Result", content, 0, 226, 300, 104, "green");
        resultIcon = Icon("Icon", result.transform, null, 12, 25, 48, 48);
        resultName = Text("Name", result.transform, "", 14, 72, 8, 220, 34);
        resultName.color = PixelWorkshopTheme.Light;
        resultName.enableAutoSizing = true; resultName.fontSizeMin = 11; resultName.fontSizeMax = 14;
        resultStats = Text("Stats", result.transform, "", 12, 72, 42, 220, 56);
        resultStats.color = PixelWorkshopTheme.Light;
        status = Text("Status", content, "", 12, 0, 338, 300, 48, TextAlignmentOptions.Center);
        status.textWrappingMode = TextWrappingModes.Normal;
        combine = Button("Combine", content, "3개 소모하고 합성", 0, 392, 300, 44, Synthesize, "orange");
        Text("InventoryHeading", content, "합성할 장비 선택", 16, 0, 452, 300, 24);
        recipes = Rect("Recipes", content); Box(recipes, 0, 484, 300, 0);
    }

    void Refresh()
    {
        if (root == null) return;
        sources.Clear();
        if (manager.inventory != null)
            foreach (var item in manager.inventory)
                if (item?.data != null && !sources.Contains(item.data)) sources.Add(item.data);
        sources.Sort((a, b) =>
        {
            int slot = a.slot.CompareTo(b.slot);
            return slot != 0 ? slot : a.grade.CompareTo(b.grade);
        });
        if (selected == null || !sources.Contains(selected))
            selected = sources.Find(data => manager.GetSynthesisResult(data) != null &&
                manager.GetSynthesisMaterials(data).Count >= EquipmentManager.SynthesisMaterialCount)
                ?? sources.Find(data => manager.GetSynthesisResult(data) != null)
                ?? (sources.Count > 0 ? sources[0] : null);
        for (int i = recipes.childCount - 1; i >= 0; i--)
        {
            var old = recipes.GetChild(i).gameObject; old.SetActive(false); Destroy(old);
        }
        for (int i = 0; i < sources.Count; i++)
        {
            var data = sources[i];
            int count = manager.GetSynthesisMaterials(data).Count;
            bool max = data.grade == EquipmentGrade.Legendary;
            var button = Button("Recipe_" + i, recipes, "", 0, i * 66, 300, 60, () =>
            {
                selected = data; Refresh(); scroll.verticalNormalizedPosition = 1;
            }, data == selected ? "orange" : "paper");
            Icon("Icon", button.transform, data.icon, 10, 10, 38, 38);
            var name = Text("Name", button.transform, data.equipmentName, 13, 58, 5, 232, 25);
            var countText = Text("Count", button.transform,
                max ? "전설 · 최고 등급" : $"{Grades[(int)data.grade]} · 재료 {count}/3개", 12, 58, 32, 232, 20);
            name.color = countText.color = data == selected ? PixelWorkshopTheme.Light : Ink;
        }
        if (sources.Count == 0)
            Text("Empty", recipes, "장비를 획득하면 여기에 표시됩니다", 12, 0, 0, 300, 36, TextAlignmentOptions.Center).color = Muted;
        contentHeight = 484 + Mathf.Max(40, sources.Count * 66);
        recipes.sizeDelta = new Vector2(300, contentHeight - 484);
        UpdatePreview(); Layout();
    }

    void UpdatePreview()
    {
        var materials = manager.GetSynthesisMaterials(selected);
        var result = manager.GetSynthesisResult(selected);
        recipeTitle.text = selected != null ? $"{Grades[(int)selected.grade]} > {(result != null ? Grades[(int)result.grade] : "합성 불가")}" : "합성할 장비가 없습니다";
        for (int i = 0; i < 3; i++)
        {
            materialIcons[i].sprite = selected != null ? selected.icon : null;
            materialIcons[i].enabled = materialIcons[i].sprite != null;
            materialIcons[i].color = i < materials.Count ? Color.white : new Color(1, 1, 1, .25f);
            materialLabels[i].text = i < materials.Count ? "준비 완료" : "재료 부족";
            materialLabels[i].color = i < materials.Count ? Ink : Orange;
        }
        ShowResult(result);
        combine.GetComponentInChildren<TMP_Text>().text = "3개 소모하고 합성";
        combine.interactable = result != null && materials.Count >= EquipmentManager.SynthesisMaterialCount;
        status.color = Muted;
        status.text = selected == null ? "먼저 장비를 획득해 주세요."
            : selected.grade == EquipmentGrade.Legendary ? "전설은 최고 등급입니다."
            : result == null ? "다음 등급 장비가 등록되지 않았습니다."
            : combine.interactable ? "표시된 장비 3개가 소모됩니다.\n결과 장비는 보관함에 추가됩니다."
            : $"합성 가능한 재료가 {Mathf.Max(0, 3 - materials.Count)}개 더 필요합니다.\n장착 중 / 강화한 장비는 보호됩니다.";
    }

    void Synthesize()
    {
        var source = selected;
        if (!manager.TrySynthesize(selected, out var result)) { Refresh(); return; }
        selected = result.data;
        Refresh();
        recipeTitle.text = $"{Grades[(int)source.grade]} > {Grades[(int)result.data.grade]} · 합성 완료";
        for (int i = 0; i < 3; i++)
        {
            materialIcons[i].sprite = source.icon;
            materialIcons[i].enabled = source.icon != null;
            materialIcons[i].color = new Color(1, 1, 1, .35f);
            materialLabels[i].text = "소모 완료";
            materialLabels[i].color = Muted;
        }
        ShowResult(result.data);
        combine.interactable = false;
        combine.GetComponentInChildren<TMP_Text>().text = "합성 완료";
        status.text = $"합성 완료! {result.data.equipmentName} +0\n보관함에 추가되었습니다.";
        status.color = Green;
        scroll.verticalNormalizedPosition = 1;
    }

    void ShowResult(EquipmentData result)
    {
        resultIcon.sprite = result != null ? result.icon : null;
        resultIcon.enabled = resultIcon.sprite != null;
        resultName.text = result != null ? result.equipmentName + " +0" : "합성 결과 없음";
        var stats = new StringBuilder();
        if (result?.options != null)
            foreach (var option in result.options)
                if (option != null) stats.AppendLine($"{PixelWorkshopUI.StatName(option.statType)} +{option.value:0.##}");
        resultStats.text = stats.ToString().TrimEnd();
    }

    void Layout()
    {
        float scale = root.rect.width / 300f;
        if (scale <= 0) return;
        float offset = content.anchoredPosition.y;
        content.localScale = Vector3.one * scale;
        Box(content, 0, 0, 300, contentHeight);
        // Preserve scrolling when the popup is resized or its layout updates.
        content.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, Mathf.Max(0, contentHeight * scale - root.rect.height)));
    }
}
