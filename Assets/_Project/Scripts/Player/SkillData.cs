using UnityEngine;

public enum SkillBehavior { Cleave, Chain, Focus, ArmorStrip, Detergent, Shield }

// Shared authored values only. Never store cooldowns, ownership, or equipped slots in this asset.
[CreateAssetMenu(fileName = "Skill", menuName = "RCG/Skill Data")]
public sealed class SkillData : ScriptableObject
{
    public string skillId;
    public string skillName;
    [TextArea] public string description;
    public Sprite icon;
    public SkillCategory category;
    public SkillBehavior behavior;
    public SkillMotionData motion;
    public SkillEffectData visualEffect;
    [Min(0)] public int displayOrder;
    [Min(0.1f)] public float cooldown = 5f;
    [Min(0.1f)] public float range = 7f;
    [Min(0f)] public float laneRadius = 1.5f;
    [Min(0f), Tooltip("총 피해 / 공격력. 집중 닦기는 이 값을 타격 횟수로 나눕니다.")]
    public float damageMultiplier = 1.5f;
    [Range(1, 10)] public int targetCount = 1;
    [Range(1, 10)] public int hitCount = 1;
    [Min(0f)] public float effectDuration;
    [Range(0f, 100f)] public float armorReductionPercent;
    [Range(0f, 100f)] public float wetDamageBonusPercent;
    [Range(0f, 100f)] public float shieldMaxHPPercent;
    [Range(0f, 100f)] public float attackReductionPercent;
}
