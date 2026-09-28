using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SkillCatalog", menuName = "RCG/Skill Catalog")]
public sealed class SkillCatalog : ScriptableObject
{
    public List<SkillData> skills = new List<SkillData>();

    public SkillData Find(string id) => string.IsNullOrEmpty(id) || skills == null
        ? null : skills.Find(skill => skill != null && skill.skillId == id);

    public SkillData At(SkillCategory category, int order) => skills == null
        ? null : skills.Find(skill => skill != null && skill.category == category && skill.displayOrder == order);

    public bool IsValid(out string error)
    {
        var ids = new HashSet<string>();
        var cells = new HashSet<string>();
        if (skills == null || skills.Count == 0) { error = "스킬 목록이 비어 있습니다."; return false; }
        foreach (var skill in skills)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.skillId) || !ids.Add(skill.skillId) ||
                !cells.Add(skill.category + ":" + skill.displayOrder) ||
                !Enum.IsDefined(typeof(SkillCategory), skill.category) ||
                !Enum.IsDefined(typeof(SkillBehavior), skill.behavior) || skill.displayOrder < 0 ||
                !ValidPresentation(skill) ||
                !Finite(skill.cooldown) || skill.cooldown < 0.1f || !Finite(skill.range) || skill.range <= 0 ||
                !Finite(skill.laneRadius) || skill.laneRadius < 0 ||
                !Finite(skill.damageMultiplier) || skill.damageMultiplier < 0 ||
                skill.targetCount < 1 || skill.targetCount > 20 || skill.hitCount < 1 || skill.hitCount > 10 ||
                !Finite(skill.effectDuration) || skill.effectDuration < 0 ||
                !Percent(skill.armorReductionPercent) || !Percent(skill.wetDamageBonusPercent) || !Percent(skill.shieldMaxHPPercent) ||
                !Percent(skill.attackReductionPercent))
            {
                error = "스킬 ID/분류 위치 중복, 잘못된 수치 또는 모션/이펙트 연결·시간 오류: " + (skill != null ? skill.name : "null");
                return false;
            }
        }
        error = null;
        return true;
    }

    static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    static bool ValidPresentation(SkillData skill)
    {
        if (!Finite(skill.actionDuration) || skill.actionDuration < 0) return false;
        if (skill.actionDuration > 0) return true;
        return skill.motion != null && skill.motion.IsValid && skill.visualEffect != null && skill.visualEffect.IsValid &&
            Mathf.Abs(skill.visualEffect.Duration - skill.motion.Duration) < .001f;
    }
    static bool Percent(float value) => Finite(value) && value >= 0 && value <= 100;
}
