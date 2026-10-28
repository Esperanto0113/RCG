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
    TMP_Text funds, enhancementStatus, shield, notice, resetStatus;
    Button draw, enhance, reset;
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
        var banner = Panel("EquippedBanner", content, 0, 0, 300, 64, "green");
        Icon("EquippedPortrait", banner.transform, PetArtwork.Get(equipped), 7, 6, 49, 49);
        var label = Text("EquippedName", banner.transform, equipped == null ? "동행 펫 없음" : "동행 · " + equipped.Name, 13, 64, 6, 228, 23);
        label.color = PixelWorkshopTheme.Light;
        Text("CollectionCount", banner.transform, $"펫 도감 {collection.ownedIds.Count}/{PetCatalog.All.Count} · 1마리 장착", 11, 64, 33, 228, 20).color = PixelWorkshopTheme.Light;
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
        Text("FormState", hero.transform, owned ? (active ? "현재 효과 적용 중" : "보유한 펫") : "미획득 · 뽑기로 획득", 10, 142, 88, 146, 18).color = Muted;
        var equip = Button("Equip", hero.transform, active ? "장착 해제" : owned ? "동행하기" : "미획득", 142, 112, 144, 29,
            () => manager.Equip(manager.Collection.equippedId == pet.Id ? "" : pet.Id), active ? "orange" : "green");
        equip.interactable = owned;
        Text("TierTitle", content, $"{PetCatalog.TierCount}등급 · 선택한 펫 강화 +{collection.Level(pet.Id)}", 11, 0, 277, 300, 25);
        for (int tier = 0; tier < PetCatalog.TierCount; tier++)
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
        var summon = Panel("SummonPanel", content, 0, 495, 300, 166);
        Text("SummonTitle", summon.transform, "별빛으로 친구 만나기", 14, 10, 7, 280, 25);
        Text("SummonRule", summon.transform, $"종류별 20% · 상위 등급은 직전 확률의 1/4", 10, 10, 35, 280, 20);
        funds = Text("Funds", summon.transform, "", 10, 10, 59, 280, 36);
        funds.textWrappingMode = TextWrappingModes.Normal;
        draw = Button("Draw", summon.transform, $"1회 뽑기 · 토큰 {PetCatalog.DrawCost}", 10, 101, 280, 31, () =>
        {
            var result = manager.Draw();
            if (result != null) { family = result.Family; previewTier = result.Tier; Refresh(); }
            else UpdateLive();
        }, "orange");
        Text("TokenSource", summon.transform, $"시작 {PetCatalog.StarterTokens:N0} · 첫 클리어 단계마다 토큰 {PetCatalog.StageTokens}", 10, 10, 138, 280, 20);
        Text("EffectsTitle", content, "선택한 펫의 장착 효과", 14, 0, 673, 300, 25);
        Text("EffectsRule", content, family == PetFamily.Universal ? "만능형 · 동일 등급 전문형 효과의 40%" : "보유 효과 없음 · 동행 중인 한 마리만 적용", 10, 0, 700, 300, 20).color = Muted;
        float y = 726;
        foreach (var effect in pet.Effects)
        {
            var row = Panel("Buff_" + effect.Stat, content, 0, y, 300, 28);
            Text("Stat", row.transform, PetCatalog.BuffName(effect.Stat), 11, 8, 2, 221, 24);
            Text("Value", row.transform, "+" + collection.EffectValue(pet, effect).ToString("0.###") + PetCatalog.Unit(effect.Stat), 12, 231, 2, 61, 24, TextAlignmentOptions.MidlineRight);
            y += 31;
        }
        Text("BuffNotes", content, "보호막: 전투 시간 5초마다 재충전 · 중첩 없음\n장비 드랍: 기본 확률에 비례 · 최대 100%", 10, 0, y + 4, 300, 36).textWrappingMode = TextWrappingModes.Normal;
        y += 48;
        var upgrade = Panel("EnhancementPanel", content, 0, y, 300, 257);
        Icon("MaterialIcon", upgrade.transform, PetPixelArt.MaterialIcon, 8, 8, 38, 38);
        Text("MaterialTitle", upgrade.transform, PetCatalog.MaterialName, 13, 53, 8, 238, 22);
        Text("EnhancementTitle", upgrade.transform, $"현재 +{collection.Level(pet.Id)} · 강화 제한 없음", 11, 53, 32, 238, 20);
        enhancementStatus = Text("EnhancementStatus", upgrade.transform, "", 11, 10, 60, 280, 24);
        Text("EnhancementRule", upgrade.transform, "실패 시 단계 유지 · 시도마다 재료만 소모", 10, 10, 88, 280, 20);
        var first = pet.Effects[0];
        Text("EnhancementStep", upgrade.transform,
            $"매 성공: {PetCatalog.BuffName(first.Stat)} +{PetCatalog.EnhancementStep(pet, first.Stat):0.###}{PetCatalog.Unit(first.Stat)} 등", 10, 10, 111, 280, 20);
        enhance = Button("Enhance", upgrade.transform, "결정으로 강화하기", 10, 138, 280, 31,
            () => manager.Enhance(pet.Id), "green");
        resetStatus = Text("ResetStatus", upgrade.transform, "", 10, 10, 176, 280, 37);
        resetStatus.textWrappingMode = TextWrappingModes.Normal;
        reset = Button("ResetEnhancement", upgrade.transform, "강화 초기화 · 90% 환급", 10, 216, 280, 31,
            () => manager.ResetEnhancement(pet.Id), "orange");
        y += 267;
        Text("RefundRule", content, "실패분 포함 누적 사용량의 90% 환급 (소수 버림)\n나머지 10% 소각 · 중복 펫은 등급 × 결정 10개", 10, 0, y, 300, 37).textWrappingMode = TextWrappingModes.Normal;
        y += 43;
        shield = Text("ShieldState", content, "", 10, 0, y, 300, 22);
        notice = Text("Notice", content, manager.LastMessage, 11, 0, y + 27, 300, 48);
        notice.textWrappingMode = TextWrappingModes.Normal;
        y += 83;
        Text("OddsTitle", content, "뽑기 확률 · 선택 종류 / 모든 종류 합계", 12, 0, y, 300, 25);
        y += 29;
        for (int tier = 0; tier < PetCatalog.TierCount; tier++)
        {
            Text("Odds_" + tier, content,
                $"{PetCatalog.RarityNames[tier]}   {PetCatalog.FormProbability(tier) * 100:0.00000000}% / {PetCatalog.TierProbability(tier) * 100:0.00000000}%",
                11, 0, y, 300, 22);
            y += 24;
        }
        contentHeight = y + 15;
        UpdateLive(); Layout();
    }
    void UpdateLive()
    {
        if (funds == null || manager == null) return;
        var stats = manager.GetComponent<PlayerStats>();
        var collection = manager.Collection;
        var pet = Preview;
        int level = collection.Level(pet.Id);
        funds.text = $"{PetCatalog.CurrencyName} {collection.summonTokens:N0}\n결정 {collection.enhancementMaterial:N0} · 골드 {stats.gold:N0}";
        draw.interactable = manager.TransactionsAvailable && collection.summonTokens >= PetCatalog.DrawCost;
        enhance.interactable = manager.TransactionsAvailable && collection.CanEnhance(pet.Id);
        reset.interactable = manager.CanReset(pet.Id);
        enhancementStatus.text = !collection.Owns(pet.Id) ? "먼저 선택한 펫을 획득하세요."
            : $"성공 {PetCatalog.EnhancementChance(level) * 100:0.########}% · 결정 {PetCatalog.EnhancementCost(level):N0}개";
        resetStatus.text = $"비용: {manager.ResetCurrencyName} {PetCatalog.ResetCost(level):N0}\n누적 사용 {collection.Enhancement(pet.Id)?.spent ?? 0:N0} → 환급 {collection.RefundFor(pet.Id):N0}개";
        shield.text = $"현재 펫 보호막 {stats.PetShield:0.#}/{stats.PetShieldCapacity:0.#} · 전투 중 재충전";
        notice.text = manager.LastMessage;
    }
}
