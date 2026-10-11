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
    public readonly int RequiredStage;
    public readonly float EvolutionCost;
    public readonly IReadOnlyList<PetEffect> Effects;
    public int Tier => (int)Rarity;
    public PetDefinition(PetFamily family, int tier, int stage, float cost, PetEffect[] effects)
    {
        Family = family; Rarity = (PetRarity)tier; Id = PetCatalog.FamilyIds[(int)family] + "_" + tier;
        Name = PetCatalog.FamilyNames[(int)family]; RequiredStage = stage;
        EvolutionCost = cost; Effects = Array.AsReadOnly(effects);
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
    static readonly int[] UnlockStages = { 0, 5, 10, 20, 30 };
    static readonly int[] TierStages = { 0, 40, 80, 140, 200, 400, 600, 1000, 1400, 1800 };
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
                all.Add(new PetDefinition((PetFamily)family, tier, Math.Max(UnlockStages[family], TierStages[tier]),
                    tier == 0 ? 0 : 100f * (float)Math.Pow(3, tier - 1), effects.ToArray()));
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
    public static PetDefinition Next(PetDefinition pet) => pet == null ? null : Get(pet.Family, pet.Tier + 1);
    public static string StageLabel(int stage) => $"{(stage - 1) / 200 + 1}-{(stage - 1) % 200 + 1:000}";
    public static string Requirement(PetDefinition pet) => pet.RequiredStage == 0 ? "시작 보상" : StageLabel(pet.RequiredStage) + " 클리어";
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
            case PetBuff.SpecialCurrency: return "특수 재화 (추후 적용)";
            case PetBuff.EquipmentDrop: return "장비 드랍 확률";
            case PetBuff.BossDamage: return "보스 피해량";
            default: return "정예·보스 경험치";
        }
    }
    public static string Unit(PetBuff stat) => stat == PetBuff.CriticalChance || stat == PetBuff.CriticalDamage ? "%p" : "%";
}

[Serializable]
public sealed class PetCollection
{
    // Keep v1 as the initializer so JSON without a version is not mistaken for v2.
    public int version = 1;
    public List<string> ownedIds = new List<string>();
    public string equippedId = "";
    public int highestStage;
    public static PetCollection NewGame()
    {
        var collection = new PetCollection { version = 2 };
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
        if (pet != null) foreach (var effect in pet.Effects) if (effect.Stat == stat) return effect.Percent;
        return 0;
    }
    public bool GrantStage(int chapter, int stage)
    {
        if (chapter < 1 || chapter > 15 || stage < 1 || stage > 200) return false;
        int progress = (chapter - 1) * 200 + stage;
        bool changed = progress > highestStage;
        highestStage = Math.Max(progress, highestStage);
        for (int family = 0; family < PetCatalog.FamilyCount; family++)
        {
            var pet = PetCatalog.Get((PetFamily)family, 0);
            if (pet.RequiredStage <= highestStage) changed |= Grant(pet.Id);
        }
        return changed;
    }
    public bool CanEvolve(PetFamily family, float gold)
    {
        var next = PetCatalog.Next(Current(family));
        return next != null && highestStage >= next.RequiredStage && !float.IsNaN(gold) && gold >= next.EvolutionCost;
    }
    public bool Evolve(PetFamily family, ref float gold)
    {
        if (!CanEvolve(family, gold)) return false;
        var current = Current(family);
        var next = PetCatalog.Next(current);
        gold -= next.EvolutionCost;
        Grant(next.Id);
        if (PetCatalog.Find(equippedId)?.Family == family) equippedId = next.Id;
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
            for (int tier = 0; tier <= pet.Tier; tier++)
            {
                string previous = PetCatalog.Get(pet.Family, tier).Id;
                if (!valid.Contains(previous)) valid.Add(previous);
            }
        }
        ownedIds = valid;
        highestStage = Math.Max(0, Math.Min(3000, highestStage));
        Grant("duster_0");
        equippedId = Owns(equipped) ? equipped : "";
        version = 2;
    }
}
