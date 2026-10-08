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
        this.requiredSpent = requiredSpent; this.parents = parents; maxRank = IsActive ? 1 : id.StartsWith("sweep_intro_p", StringComparison.Ordinal) ? 3 : 5;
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
    public static int PointsToMaxTree(SkillCategory category) => category == SkillCategory.Sweep ? 82 : 47;
    public static readonly string[] IntroSweepIds = { "sweep_intro_basic", "sweep_intro_chain", "sweep_intro_frenzy", "sweep_intro_serious", "sweep_intro_combo" };
    public static readonly string[] CategoryNames = { "쓸기", "닦기", "뿌리기" };
    public static readonly int[] TierRequirements = { 0, 4, 10, 18, 28, 36, 42 };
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
            new[] { "sweep_basic", "sweep_chain", "sweep_frenzy", "sweep_serious", "sweep_combo", "sweep_dimension", "sweep_creation" },
            new[] { "wipe_focus", "wipe_armor_strip", "wipe_frenzy", "wipe_serious", "wipe_combo", "wipe_causality", "wipe_creation" },
            new[] { "spray_detergent", "spray_strong", "spray_frenzy", "spray_serious", "spray_combo", "spray_divine", "spray_creation" }
        };
        string[][] titles = {
            new[] { "국토평정 쓸기", "제국횡단 쓸기", "용왕의 숨결 쓸기", "마계평정 쓸기", "신역소거 쓸기", "차원절단 쓸기", "천지개벽 쓸기" },
            new[] { "재앙말소 닦기", "저주말소 닦기", "역린박리 닦기", "불멸말소 닦기", "권능말소 닦기", "인과말소 닦기", "세계창조 닦기" },
            new[] { "재난진압 뿌리기", "만능용제 뿌리기", "태초의 이슬 뿌리기", "용왕의 폭압 뿌리기", "심연침식 뿌리기", "신성용해 뿌리기", "창세의 첫물 뿌리기" }
        };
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
        string[] introTitles = { "열심히 쓸기", "더 열심히 쓸기", "마구 쓸기", "진심 쓸기", "진심 연속 쓸기" };
        SkillPassive[] earlyEffects = { SkillPassive.Attack, SkillPassive.MaxHP, SkillPassive.CriticalChance, SkillPassive.Gold,
            SkillPassive.SweepDamage, SkillPassive.Defense, SkillPassive.EliteDamage, SkillPassive.Experience, SkillPassive.SweepKillCooldown, SkillPassive.HPRegen };
        string[] earlyNames = { "기본 공격력", "튼튼한 청소부", "정확한 쓸기", "알뜰한 청소", "힘껏 쓸기", "작업 방어", "강적 청소", "현장 경험", "빠른 뒷정리", "작업 중 회복" };
        float[] earlyValues = { 1, 2, .5f, 2, 2, 2, 2, 2, .1f, 3 };
        for (int i = 0; i < IntroSweepIds.Length; i++)
        {
            string[] parents = i == 0 ? Array.Empty<string>() : new[] { "sweep_intro_p" + ((i-1)*2), "sweep_intro_p" + ((i-1)*2+1) };
            nodes.Add(new SkillTreeNode(IntroSweepIds[i], introTitles[i], SkillCategory.Sweep, i, 0,
                IntroSweepIds[i], SkillPassive.None, 0, i*2, parents));
            for (int side=0; side<2; side++)
            {
                int index=i*2+side;
                nodes.Add(new SkillTreeNode("sweep_intro_p"+index, earlyNames[index], SkillCategory.Sweep, i, side==0?-1:1,
                    null, earlyEffects[index], earlyValues[index], 0, IntroSweepIds[i]));
            }
        }
        for (int c = 0; c < 3; c++)
        for (int tier = 0; tier < 7; tier++)
        {
            string activeId = skills[c][tier];
            string[] parents = tier == 0 ? Array.Empty<string>() : tier >= 5 ? new[] { skills[c][tier - 1] } : new[] { prefixes[c] + "_p" + ((tier - 1) * 2), prefixes[c] + "_p" + ((tier - 1) * 2 + 1) };
            int offset = c == 0 ? 5 : 0;
            if (c == 0 && tier == 0) parents = new[] { "sweep_intro_p8", "sweep_intro_p9" };
            nodes.Add(new SkillTreeNode(activeId, titles[c][tier], (SkillCategory)c, tier + offset, 0,
                activeId, SkillPassive.None, 0, TierRequirements[tier] + (c == 0 ? 10 : 0), parents));
            if (tier >= 4) continue;
            for (int side = 0; side < 2; side++)
            {
                int p = tier * 2 + side;
                nodes.Add(new SkillTreeNode(prefixes[c] + "_p" + p, names[c][p], (SkillCategory)c, tier + offset, side == 0 ? -1 : 1,
                    null, effects[c][p], values[c][p], 0, activeId));
            }
        }
        return nodes;
    }
}
