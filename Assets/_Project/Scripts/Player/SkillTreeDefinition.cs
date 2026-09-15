using System;
using System.Collections.Generic;

public enum SkillCategory { Sweep, Wipe, Spray }
public enum SkillPassive
{
    None, Attack, Gold, SweepDamage, Experience, CriticalChance, MoveSpeed, MultiTargetDamage, SweepKillCooldown,
    MaxHP, WipeDamage, ArmorIgnore, EliteDamage, CriticalDamage, SameTargetDamage, EliteExperience,
    HPRegen, WetBonus, Defense, WetDuration, SprayCooldown, SprayShield, LowHPReduction
}

// Stable IDs and balance values live here; player progress never changes these definitions.
public sealed class SkillTreeNode
{
    public readonly string id, title, skillId;
    public readonly SkillCategory category;
    public readonly SkillPassive passive;
    public readonly int tier, branch, maxRank, requiredSpent;
    public readonly float perRank;
    public readonly string[] parents;
    public bool IsActive => skillId != null;
    public SkillTreeNode(string id, string title, SkillCategory category, int tier, int branch,
        string skillId, SkillPassive passive, float perRank, int requiredSpent, params string[] parents)
    {
        this.id = id; this.title = title; this.category = category; this.tier = tier; this.branch = branch;
        this.skillId = skillId; this.passive = passive; this.perRank = perRank;
        this.requiredSpent = requiredSpent; this.parents = parents; maxRank = IsActive ? 1 : 5;
    }

    public string EffectAt(int rank)
    {
        float value = perRank * rank;
        switch (passive)
        {
            case SkillPassive.CriticalChance: return $"치명타 확률 +{value:0.#}%p";
            case SkillPassive.ArmorIgnore: return $"방어 관통 +{value:0.#}%p (최대 100%)";
            case SkillPassive.CriticalDamage: return $"치명타 피해 +{value:0.#}%p";
            case SkillPassive.SweepKillCooldown: return $"쓸기로 처치 시 해당 스킬 대기시간 -{value:0.#}초 (시전당 1회)";
            case SkillPassive.MultiTargetDamage: return $"2명 이상을 대상으로 쓸기 시 피해 +{value:0.#}%";
            case SkillPassive.EliteDamage: return $"정예·보스에게 닦기 피해 +{value:0.#}%";
            case SkillPassive.SameTargetDamage: return $"직전 닦기와 같은 적이면 닦기 피해 +{value:0.#}% (중첩 없음)";
            case SkillPassive.EliteExperience: return $"정예·보스 경험치 +{value:0.#}%p";
            case SkillPassive.WetBonus: return $"불림의 후속 피해 보너스 +{value:0.#}%p (합계 최대 100%)";
            case SkillPassive.WetDuration: return $"불림·약화 지속시간 +{value:0.#}%";
            case SkillPassive.SprayCooldown: return $"뿌리기 재사용 대기시간 -{value:0.#}% (최대 25%)";
            case SkillPassive.SprayShield: return $"분사 시 최대 체력의 {value:0.#}% 보호막, 3초 (재발동 8초, 중첩 없음)";
            case SkillPassive.LowHPReduction: return $"체력 30% 이하에서 받는 피해 -{value:0.#}%";
            default: return $"{title} +{value:0.#}%";
        }
    }
}

public static class SkillTreeDefinition
{
    public const int PointsToMaxTree = 45;
    public static readonly string[] CategoryNames = { "쓸기", "닦기", "뿌리기" };
    public static readonly int[] TierRequirements = { 0, 4, 10, 18, 28 };
    public static readonly IReadOnlyList<SkillTreeNode> Nodes = Build().AsReadOnly();
    public static SkillTreeNode Find(string id)
    {
        foreach (var node in Nodes) if (node.id == id) return node;
        return null;
    }
    public static SkillTreeNode ForSkill(string id)
    {
        foreach (var node in Nodes) if (node.skillId == id && node.IsActive) return node;
        return null;
    }
    public static bool ValidCategory(SkillCategory category) => (int)category >= 0 && (int)category < 3;

    static List<SkillTreeNode> Build()
    {
        var nodes = new List<SkillTreeNode>();
        string[] prefixes = { "sweep", "wipe", "spray" };
        string[][] skills = {
            new[] { "sweep_basic", "sweep_chain", "sweep_frenzy", "sweep_serious", "sweep_combo" },
            new[] { "wipe_focus", "wipe_armor_strip", "wipe_frenzy", "wipe_serious", "wipe_combo" },
            new[] { "spray_detergent", "spray_strong", "spray_frenzy", "spray_serious", "spray_combo" }
        };
        string[] levels = { "열심히 ", "더 열심히 ", "마구 ", "진심 ", "진심 연속 " };
        SkillPassive[][] effects = {
            new[] { SkillPassive.Attack, SkillPassive.Gold, SkillPassive.SweepDamage, SkillPassive.Experience,
                SkillPassive.CriticalChance, SkillPassive.MoveSpeed, SkillPassive.MultiTargetDamage, SkillPassive.SweepKillCooldown },
            new[] { SkillPassive.Attack, SkillPassive.MaxHP, SkillPassive.WipeDamage, SkillPassive.ArmorIgnore,
                SkillPassive.EliteDamage, SkillPassive.CriticalDamage, SkillPassive.SameTargetDamage, SkillPassive.EliteExperience },
            new[] { SkillPassive.MaxHP, SkillPassive.HPRegen, SkillPassive.WetBonus, SkillPassive.Defense,
                SkillPassive.WetDuration, SkillPassive.SprayCooldown, SkillPassive.SprayShield, SkillPassive.LowHPReduction }
        };
        string[][] names = {
            new[] { "공격력", "골드 획득량", "쓸기 피해", "경험치 획득량", "치명타 확률", "이동 속도", "넓게 쓸기", "뒷정리" },
            new[] { "공격력", "최대 체력", "닦기 피해", "방어 관통", "강적 청소", "치명타 피해", "집요한 닦기", "강적 경험치" },
            new[] { "최대 체력", "체력 재생", "세제 농도", "방어력", "오래 불리기", "빠른 분사", "보호 코팅", "위기 대처" }
        };
        float[][] values = { new[] { 2f, 3f, 4f, 3f, 1f, 2f, 3f, .2f },
            new[] { 2f, 3f, 4f, 2f, 4f, 5f, 4f, 4f }, new[] { 3f, 5f, 2f, 4f, 5f, 3f, 2f, 3f } };
        for (int c = 0; c < 3; c++)
        for (int tier = 0; tier < 5; tier++)
        {
            string activeId = skills[c][tier];
            string[] parents = tier == 0 ? Array.Empty<string>() : new[] { prefixes[c] + "_p" + ((tier - 1) * 2), prefixes[c] + "_p" + ((tier - 1) * 2 + 1) };
            nodes.Add(new SkillTreeNode(activeId, levels[tier] + CategoryNames[c], (SkillCategory)c, tier, 0,
                activeId, SkillPassive.None, 0, TierRequirements[tier], parents));
            if (tier == 4) continue;
            for (int side = 0; side < 2; side++)
            {
                int p = tier * 2 + side;
                nodes.Add(new SkillTreeNode(prefixes[c] + "_p" + p, names[c][p], (SkillCategory)c, tier, side == 0 ? -1 : 1,
                    null, effects[c][p], values[c][p], 0, activeId));
            }
        }
        return nodes;
    }
}
