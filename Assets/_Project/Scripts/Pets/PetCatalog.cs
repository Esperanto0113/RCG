using System;
using System.Collections.Generic;

public enum PetRarity { Common, Uncommon, Rare, Epic, Legendary, Mythic, Ancient, Primordial, Transcendent, Unique }
public enum PetFamily { Attack, Defense, Resource, Boss, Universal }
public enum PetBuff { Attack, MaxHP, Defense, Gold, Experience, CriticalChance, EliteExperience,
    CriticalDamage, CooldownReduction, AttackSpeed, HPRegen, Shield, DamageReduction, SpecialCurrency, EquipmentDrop, BossDamage }

public sealed class PetEffect
{
    public readonly PetBuff Stat;
    public readonly float Percent;
    public PetEffect(PetBuff stat, float percent) { Stat = stat; Percent = percent; }
}

public sealed class PetDefinition
{
    public readonly string Id, Name;
    public readonly PetFamily Family;
    public readonly PetRarity Rarity;
    public readonly IReadOnlyList<PetEffect> Effects;
    public int Tier => (int)Rarity;
    public PetDefinition(PetFamily family, int tier, PetEffect[] effects)
    {
        Family = family; Rarity = (PetRarity)tier; Id = PetCatalog.FamilyIds[(int)family] + "_" + tier;
        Name = PetCatalog.FamilyNames[(int)family]; Effects = Array.AsReadOnly(effects);
    }
}

// Pure domain rules. Tuning lives here; UI and combat use the same effect values.
public static class PetCatalog
{
    public const int TierCount = 10;
    public const int FamilyCount = 5;
    public const float UniversalRatio = .4f;
    public const float ShieldRefillSeconds = 5;
    public static readonly IReadOnlyList<string> FamilyIds = Array.AsReadOnly(new[] { "duster", "sponge", "recycler", "vacuum", "soap" });
    public static readonly IReadOnlyList<string> FamilyNames = Array.AsReadOnly(new[] { "먼지털이 여우", "스펀지 거북", "재활용 두더지", "진공청소 용", "비누 정령" });
    public static readonly IReadOnlyList<string> FamilyLabels = Array.AsReadOnly(new[] { "공격형", "방어형", "재화형", "보스피해형", "만능형" });
    public static readonly IReadOnlyList<string> RarityNames = Array.AsReadOnly(new[]
        { "일반", "고급", "희귀", "영웅", "전설", "신화", "고대", "태초", "초월", "유일" });
    public static readonly IReadOnlyList<string> RarityColors = Array.AsReadOnly(new[]
        { "858585", "62A34A", "458BDF", "A363D9", "D6AB32", "E58032", "39AAA3", "C94360", "BBC9D9", "DA83C8" });
    static readonly PetBuff[][] Stats = {
        new[] { PetBuff.CriticalChance, PetBuff.CriticalDamage, PetBuff.Attack, PetBuff.CooldownReduction, PetBuff.AttackSpeed },
        new[] { PetBuff.Defense, PetBuff.MaxHP, PetBuff.HPRegen, PetBuff.Shield, PetBuff.DamageReduction },
        new[] { PetBuff.Experience, PetBuff.Gold, PetBuff.SpecialCurrency, PetBuff.EquipmentDrop },
        new[] { PetBuff.BossDamage }
    };
    // Each scale is multiplied by tier+1. Percent-point stats are explicitly marked in the UI.
    static readonly float[][] Rates = { new[] { .5f, 3f, 3f, 1f, 1.5f }, new[] { 3f, 4f, 5f, 1f, 1f },
        new[] { 4f, 4f, 3f, 5f }, new[] { 8f } };
    public static readonly IReadOnlyList<PetDefinition> All = Build();
    static IReadOnlyList<PetDefinition> Build()
    {
        var all = new List<PetDefinition>();
        for (int family = 0; family < FamilyCount; family++)
            for (int tier = 0; tier < TierCount; tier++)
            {
                var effects = new List<PetEffect>();
                for (int group = 0; group < Stats.Length; group++)
                {
                    if (family != group && family != (int)PetFamily.Universal) continue;
                    for (int i = 0; i < Stats[group].Length; i++)
                        effects.Add(new PetEffect(Stats[group][i], (float)Math.Round(Rates[group][i] * (tier + 1) *
                            (family == (int)PetFamily.Universal ? UniversalRatio : 1), 2)));
                }
                all.Add(new PetDefinition((PetFamily)family, tier, effects.ToArray()));
            }
        return all.AsReadOnly();
    }
    public static PetDefinition Get(PetFamily family, int tier) => (int)family >= 0 && (int)family < FamilyCount && tier >= 0 && tier < TierCount
        ? All[(int)family * TierCount + tier] : null;
    public static PetDefinition Find(string id)
    {
        foreach (var pet in All) if (pet.Id == id) return pet;
        return null;
    }
    public const string MaterialName = "반짝 발자국 결정";
    public const string CurrencyName = "별빛 청소 토큰";
    public const long DrawCost = 100;
    public const long StarterTokens = 1000;
    public const long StageTokens = 20;
    public const long WalletLimit = long.MaxValue;
    // Conditional tier probabilities sum to one; each species independently owns 20%.
    public const double TierProbabilityRatio = .25;
    public static double TierProbability(int tier) => tier >= 0 && tier < TierCount
        ? (1 - TierProbabilityRatio) * Math.Pow(TierProbabilityRatio, tier) / (1 - Math.Pow(TierProbabilityRatio, TierCount)) : 0;
    public static double FormProbability(int tier) => TierProbability(tier) / FamilyCount;
    public static bool ValidRoll(double roll) => !double.IsNaN(roll) && roll >= 0 && roll < 1;
    public static PetDefinition Roll(double speciesRoll, double tierRoll)
    {
        if (!ValidRoll(speciesRoll) || !ValidRoll(tierRoll)) return null;
        double total = 0;
        for (int tier = 0; tier < TierCount; tier++)
        {
            total += TierProbability(tier);
            if (tierRoll < total || tier == TierCount - 1)
                return Get((PetFamily)(int)(speciesRoll * FamilyCount), tier);
        }
        return null;
    }
    public static long DuplicateReward(int tier) => 10L * (tier + 1);
    public static long EnhancementCost(int level) => 10L + 5L * level + (long)level * level;
    public static double EnhancementChance(int level) => 1.0 / (1 + .12 * level);
    // Add a constant 2% of the species' tier-one base per successful level, never compound.
    public static float EnhancementStep(PetDefinition pet, PetBuff stat)
    {
        foreach (var effect in Get(pet.Family, 0).Effects)
            if (effect.Stat == stat) return effect.Percent * .02f;
        return 0;
    }
    public static long Refund(long spent) => spent / 10 * 9 + spent % 10 * 9 / 10;
    public static long ResetCost(int level) => 1000L + 100L * level;
    public static string BuffName(PetBuff stat)
    {
        switch (stat)
        {
            case PetBuff.Attack: return "공격력";
            case PetBuff.MaxHP: return "최대 체력";
            case PetBuff.Defense: return "방어력";
            case PetBuff.Gold: return "골드 획득";
            case PetBuff.Experience: return "경험치 획득";
            case PetBuff.CriticalChance: return "치명타 확률";
            case PetBuff.CriticalDamage: return "치명타 피해";
            case PetBuff.CooldownReduction: return "스킬 쿨타임 감소";
            case PetBuff.AttackSpeed: return "공격속도";
            case PetBuff.HPRegen: return "체력 재생";
            case PetBuff.Shield: return "지속 보호막 (최대 HP)";
            case PetBuff.DamageReduction: return "받는 피해 감소";
            case PetBuff.SpecialCurrency: return "특수 재화 획득";
            case PetBuff.EquipmentDrop: return "장비 드랍 확률";
            case PetBuff.BossDamage: return "보스 피해량";
            default: return "정예·보스 경험치";
        }
    }
    public static string Unit(PetBuff stat) => stat == PetBuff.CriticalChance || stat == PetBuff.CriticalDamage ? "%p" : "%";
}

[Serializable]
public sealed class PetEnhancement
{
    public string id;
    public int level;
    public long spent;
}

[Serializable]
public sealed class PetCollection
{
    // Keep v1 as the initializer so JSON without a version is not mistaken for v2.
    public int version = 1;
    public List<string> ownedIds = new List<string>();
    public string equippedId = "";
    public int highestStage;
    public long summonTokens;
    public long enhancementMaterial;
    public List<PetEnhancement> enhancements = new List<PetEnhancement>();
    public PetEnhancement Enhancement(string id) => enhancements?.Find(e => e != null && e.id == id);
    public int Level(string id) => Enhancement(id)?.level ?? 0;
    public float EffectValue(PetDefinition pet, PetEffect effect) =>
        effect.Percent + PetCatalog.EnhancementStep(pet, effect.Stat) * Level(pet.Id);
    public static PetCollection NewGame()
    {
        var collection = new PetCollection { version = 3, summonTokens = PetCatalog.StarterTokens };
        collection.Grant(PetCatalog.Get(PetFamily.Attack, 0).Id);
        collection.Equip(PetCatalog.Get(PetFamily.Attack, 0).Id);
        return collection;
    }
    public bool Owns(string id) => id != null && ownedIds != null && ownedIds.Contains(id);
    public PetDefinition Current(PetFamily family)
    {
        for (int tier = PetCatalog.TierCount - 1; tier >= 0; tier--)
        {
            var pet = PetCatalog.Get(family, tier);
            if (pet != null && Owns(pet.Id)) return pet;
        }
        return null;
    }
    public bool Grant(string id)
    {
        if (PetCatalog.Find(id) == null || Owns(id)) return false;
        if (ownedIds == null) ownedIds = new List<string>();
        ownedIds.Add(id); return true;
    }
    public bool Equip(string id)
    {
        if (id == null || id == equippedId || (id != "" && (!Owns(id) || PetCatalog.Find(id) == null))) return false;
        equippedId = id; return true;
    }
    public float Bonus(PetBuff stat)
    {
        var pet = Owns(equippedId) ? PetCatalog.Find(equippedId) : null;
        if (pet != null) foreach (var effect in pet.Effects) if (effect.Stat == stat) return EffectValue(pet, effect);
        return 0;
    }
    public bool GrantStage(int chapter, int stage, float currencyMultiplier = 1)
    {
        if (chapter < 1 || chapter > 15 || stage < 1 || stage > 200) return false;
        int progress = (chapter - 1) * 200 + stage;
        if (progress <= highestStage) return false;
        if (float.IsNaN(currencyMultiplier) || float.IsInfinity(currencyMultiplier)) currencyMultiplier = 1;
        long reward = (long)Math.Floor((progress - highestStage) * PetCatalog.StageTokens *
            Math.Max(1, Math.Min(100, currencyMultiplier)));
        summonTokens += Math.Min(PetCatalog.WalletLimit - summonTokens, reward);
        highestStage = progress;
        return true;
    }
    public PetDefinition Draw(double speciesRoll, double tierRoll, out bool duplicate)
    {
        duplicate = false;
        var pet = PetCatalog.Roll(speciesRoll, tierRoll);
        if (pet == null || summonTokens < PetCatalog.DrawCost) return null;
        bool owned = Owns(pet.Id);
        long reward = PetCatalog.DuplicateReward(pet.Tier);
        if (owned && enhancementMaterial > PetCatalog.WalletLimit - reward) return null;
        summonTokens -= PetCatalog.DrawCost;
        duplicate = !Grant(pet.Id);
        if (duplicate) enhancementMaterial += reward;
        return pet;
    }
    public bool CanEnhance(string id) => Owns(id) && PetCatalog.Find(id) != null &&
        Level(id) < int.MaxValue && enhancementMaterial >= PetCatalog.EnhancementCost(Level(id)) &&
        (Enhancement(id)?.spent ?? 0) <= PetCatalog.WalletLimit - PetCatalog.EnhancementCost(Level(id));
    public bool Enhance(string id, double roll, out bool success)
    {
        success = false;
        if (!CanEnhance(id) || !PetCatalog.ValidRoll(roll)) return false;
        var entry = Enhancement(id);
        if (entry == null) { entry = new PetEnhancement { id = id }; enhancements.Add(entry); }
        long cost = PetCatalog.EnhancementCost(entry.level);
        enhancementMaterial -= cost; entry.spent += cost;
        success = roll < PetCatalog.EnhancementChance(entry.level);
        if (success) entry.level++;
        return true;
    }
    public long RefundFor(string id) => PetCatalog.Refund(Enhancement(id)?.spent ?? 0);
    public bool CanReset(string id) => Owns(id) && (Enhancement(id)?.spent ?? 0) > 0 &&
        enhancementMaterial <= PetCatalog.WalletLimit - RefundFor(id);
    // Payment is checked by the manager; this method handles the material ledger only.
    public bool ResetEnhancement(string id)
    {
        if (!CanReset(id)) return false;
        enhancementMaterial += RefundFor(id);
        enhancements.Remove(Enhancement(id));
        return true;
    }
    static string MigrateId(string id)
    {
        if (PetCatalog.Find(id) != null) return id;
        switch (id)
        {
            case "sprout": return "soap_0";
            case "mole": return "recycler_1";
            case "fox": return "duster_2";
            case "turtle": return "sponge_3";
            case "cat": return "duster_4";
            case "phoenix": return "duster_5";
            case "whale": return "sponge_6";
            case "dragon": return "vacuum_7";
            case "deer": return "recycler_8";
            case "aurora": return "soap_9";
            default: return "";
        }
    }
    public void Normalize()
    {
        bool legacy = version == 1;
        string equipped = legacy ? MigrateId(equippedId) : equippedId;
        var valid = new List<string>();
        if (ownedIds != null) foreach (string id in ownedIds)
        {
            var pet = PetCatalog.Find(legacy ? MigrateId(id) : id);
            if (pet == null) continue;
            // Previously discovered evolution forms stay in the collection.
            for (int tier = version < 3 ? 0 : pet.Tier; tier <= pet.Tier; tier++)
            {
                string previous = PetCatalog.Get(pet.Family, tier).Id;
                if (!valid.Contains(previous)) valid.Add(previous);
            }
        }
        ownedIds = valid;
        highestStage = Math.Max(0, Math.Min(3000, highestStage));
        Grant("duster_0");
        equippedId = Owns(equipped) ? equipped : "";
        if (version < 3) summonTokens = PetCatalog.StarterTokens;
        summonTokens = Math.Max(0, Math.Min(PetCatalog.WalletLimit, summonTokens));
        enhancementMaterial = Math.Max(0, Math.Min(PetCatalog.WalletLimit, enhancementMaterial));
        var entries = new List<PetEnhancement>();
        if (enhancements != null) foreach (var entry in enhancements)
        {
            if (entry == null || !Owns(entry.id) || entries.Exists(e => e.id == entry.id)) continue;
            entry.level = Math.Max(0, entry.level);
            entry.spent = Math.Max(0, Math.Min(PetCatalog.WalletLimit, entry.spent));
            entries.Add(entry);
        }
        enhancements = entries;
        version = 3;
    }
}
