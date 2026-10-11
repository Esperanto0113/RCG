using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PixelWorkshopTheme;

// Shared popup, scalable 300px design grid, with a scrollable full 50-form collection.
public sealed class PetCollectionUI : MonoBehaviour
{
    PetManager manager;
    RectTransform root, content;
    ScrollRect scroll;
    PetFamily family;
    int previewTier;
    float contentHeight, nextRefresh;
    TMP_Text funds, evolutionStatus, shield, notice;
    Button evolve;
    public PetDefinition Preview => PetCatalog.Get(family, previewTier);

    public void Open(PetManager owner, ContentPopupUI popup)
    {
        if (owner == null || popup == null) return;
        if (manager != owner)
        {
            if (manager != null) manager.CollectionChanged -= Refresh;
            manager = owner; manager.CollectionChanged += Refresh;
        }
        var equipped = PetCatalog.Find(manager.Collection.equippedId);
        family = equipped?.Family ?? PetFamily.Attack;
        previewTier = manager.Collection.Current(family)?.Tier ?? 0;
        popup.Open("청소부의 펫 도감");
        if (root == null) Build(popup.ContentRoot);
        popup.ShowContent(root); Refresh(); Layout(); scroll.verticalNormalizedPosition = 1;
    }
    void OnDestroy() { if (manager != null) manager.CollectionChanged -= Refresh; }
    void LateUpdate()
    {
        if (root == null || !root.gameObject.activeInHierarchy) return;
        Layout();
        if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + .2f; UpdateLive(); }
    }
    void Layout()
    {
        float scale = root.rect.width / 300f;
        if (scale <= 0) return;
        float offset = content.anchoredPosition.y;
        content.localScale = Vector3.one * scale;
        Box(content, 0, 0, 300, contentHeight);
        content.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, Mathf.Max(0, contentHeight * scale - root.rect.height)));
    }
    void Build(Transform parent)
    {
        root = Rect("PetCollection", parent); Stretch(root);
        scroll = root.gameObject.AddComponent<ScrollRect>();
        var viewport = Rect("Viewport", root); Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        content = Rect("Content", viewport);
        scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 36;
        var track = Rect("ScrollTrack", root);
        track.anchorMin = new Vector2(1, 0); track.anchorMax = Vector2.one;
        track.offsetMin = new Vector2(-5, 0); track.offsetMax = Vector2.zero;
        var trackImage = track.gameObject.AddComponent<Image>(); trackImage.color = new Color(0, 0, 0, .08f);
        var handle = Rect("Handle", track); Stretch(handle);
        var handleImage = handle.gameObject.AddComponent<Image>(); handleImage.color = Green;
        var bar = track.gameObject.AddComponent<Scrollbar>(); bar.handleRect = handle; bar.targetGraphic = handleImage;
        bar.direction = Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = bar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
    }
    public void SelectFamily(PetFamily value)
    {
        family = value; previewTier = manager.Collection.Current(family)?.Tier ?? 0;
        Refresh(); scroll.verticalNormalizedPosition = 1;
    }
    void Refresh()
    {
        if (content == null || manager == null) return;
        for (int i = content.childCount - 1; i >= 0; i--)
        { var old = content.GetChild(i).gameObject; old.SetActive(false); Destroy(old); }
        var collection = manager.Collection;
        var equipped = PetCatalog.Find(collection.equippedId);
        var pet = Preview;
        var current = collection.Current(family);
        var next = PetCatalog.Next(current);
        var banner = Panel("EquippedBanner", content, 0, 0, 300, 64, "green");
        Icon("EquippedPortrait", banner.transform, PetArtwork.Get(equipped), 7, 6, 49, 49);
        var label = Text("EquippedName", banner.transform, equipped == null ? "동행 펫 없음" : "동행 · " + equipped.Name, 13, 64, 6, 228, 23);
        label.color = PixelWorkshopTheme.Light;
        Text("CollectionCount", banner.transform, $"진화 도감 {collection.ownedIds.Count}/50 · 1마리 장착", 11, 64, 33, 228, 20).color = PixelWorkshopTheme.Light;
        string[] labels = { "공격", "방어", "재화", "보스", "만능" };
        for (int i = 0; i < 5; i++)
        {
            var target = (PetFamily)i;
            Button("Family_" + i, content, labels[i], i * 61, 74, 56, 31, () => SelectFamily(target), family == target ? "green" : "paper");
        }
        var hero = Panel("Hero", content, 0, 116, 300, 149);
        Icon("Portrait", hero.transform, PetArtwork.Get(pet), 8, 10, 124, 126);
        Text("Name", hero.transform, pet.Name, 14, 142, 10, 150, 25);
        Text("Rarity", hero.transform, $"{pet.Tier + 1:00}  {PetCatalog.RarityNames[pet.Tier]}", 13, 142, 39, 146, 22);
        Text("Type", hero.transform, PetCatalog.FamilyLabels[(int)family], 11, 142, 66, 146, 18).color = Muted;
        bool owned = collection.Owns(pet.Id), active = collection.equippedId == pet.Id;
        Text("FormState", hero.transform, owned ? (active ? "현재 효과 적용 중" : "보유한 진화 형태") : "미획득 · 진화 미리보기", 10, 142, 88, 146, 18).color = Muted;
        var equip = Button("Equip", hero.transform, active ? "장착 해제" : owned ? "동행하기" : "미획득", 142, 112, 144, 29,
            () => manager.Equip(manager.Collection.equippedId == pet.Id ? "" : pet.Id), active ? "orange" : "green");
        equip.interactable = owned;
        Text("EvolutionTitle", content, "10단계 진화 · 아래로 스크롤하면 효과/진화", 11, 0, 277, 300, 25);
        for (int tier = 0; tier < 10; tier++)
        {
            int selectedTier = tier;
            var form = PetCatalog.Get(family, tier);
            bool discovered = collection.Owns(form.Id);
            var tile = Button("Tier_" + tier, content, "", (tier % 5) * 61, 311 + (tier / 5) * 87, 56, 81,
                () => { previewTier = selectedTier; Refresh(); }, tier == previewTier ? "orange" : "paper");
            var art = Icon("Art", tile.transform, PetArtwork.Get(form), 3, 4, 50, 53);
            art.color = discovered ? Color.white : new Color(.6f, .6f, .6f, .9f);
            Text("Grade", tile.transform, PetCatalog.RarityNames[tier], 10, 2, 58, 52, 17, TextAlignmentOptions.Center).color = tier == previewTier ? PixelWorkshopTheme.Light : Ink;
        }
        Text("EffectsTitle", content, "선택한 형태의 장착 효과", 14, 0, 495, 300, 25);
        Text("EffectsRule", content, family == PetFamily.Universal ? "만능형 · 동일 등급 전문형 효과의 40%" : "보유 효과 없음 · 동행 중인 한 마리만 적용", 10, 0, 522, 300, 20).color = Muted;
        float y = 548;
        foreach (var effect in pet.Effects)
        {
            var row = Panel("Buff_" + effect.Stat, content, 0, y, 300, 28);
            Text("Stat", row.transform, PetCatalog.BuffName(effect.Stat), 11, 8, 2, 221, 24);
            Text("Value", row.transform, "+" + effect.Percent.ToString("0.##") + PetCatalog.Unit(effect.Stat), 12, 231, 2, 61, 24, TextAlignmentOptions.MidlineRight);
            y += 31;
        }
        Text("BuffNotes", content, "보호막: 전투 시간 5초마다 재충전 · 중첩 없음\n장비 드랍: 기본 확률에 비례 · 최대 100%", 10, 0, y + 4, 300, 36).textWrappingMode = TextWrappingModes.Normal;
        y += 48;
        var evolution = Panel("EvolutionPanel", content, 0, y, 300, 151);
        string step = current == null ? "펫 획득 조건" : next == null ? "최종 진화 달성" : $"{PetCatalog.RarityNames[current.Tier]}  >  {PetCatalog.RarityNames[next.Tier]} 진화";
        Text("EvolutionStep", evolution.transform, step, 14, 10, 7, 280, 25);
        Text("EvolutionGate", evolution.transform, current == null ? PetCatalog.Requirement(PetCatalog.Get(family, 0)) + " 시 자동 획득"
            : next == null ? "유일 등급까지 모든 형태를 수집했어요." : PetCatalog.Requirement(next) + $" · 골드 {next.EvolutionCost:N0}", 11, 10, 37, 280, 22);
        funds = Text("Funds", evolution.transform, "", 11, 10, 63, 280, 20);
        evolutionStatus = Text("EvolutionStatus", evolution.transform, "", 10, 10, 85, 280, 20);
        evolve = Button("Evolve", evolution.transform, next == null ? (current == null ? "스테이지에서 획득" : "최고 등급") : "골드로 진화하기", 10, 112, 280, 31, () =>
        {
            if (manager.Evolve(family)) { previewTier = manager.Collection.Current(family).Tier; Refresh(); }
        }, "orange");
        shield = Text("ShieldState", content, "", 10, 0, y + 160, 300, 22);
        notice = Text("Notice", content, manager.LastMessage, 10, 0, y + 185, 300, 38);
        notice.textWrappingMode = TextWrappingModes.Normal;
        contentHeight = y + 232;
        UpdateLive(); Layout();
    }
    void UpdateLive()
    {
        if (funds == null || manager == null) return;
        var stats = manager.GetComponent<PlayerStats>();
        var current = manager.Collection.Current(family);
        var next = PetCatalog.Next(current);
        funds.text = $"보유 골드 {stats.gold:N0}";
        bool ready = manager.Collection.CanEvolve(family, stats.gold);
        evolve.interactable = ready;
        evolutionStatus.text = current == null ? "일반 스테이지 클리어로 친구를 만나요."
            : next == null ? "더 이상 진화하지 않습니다."
            : manager.Collection.highestStage < next.RequiredStage ? "스테이지 조건 미달"
            : !ready ? $"골드 {Mathf.Max(0, next.EvolutionCost - stats.gold):N0} 부족" : "진화 가능 · 동행 중이라면 즉시 효과 변경";
        shield.text = $"현재 펫 보호막 {stats.PetShield:0.#}/{stats.PetShieldCapacity:0.#} · 전투 중 재충전";
        notice.text = manager.LastMessage;
    }
}
