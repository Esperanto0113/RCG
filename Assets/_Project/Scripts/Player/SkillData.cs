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
    [Range(1, 20)] public int targetCount = 1;
    [Range(1, 10)] public int hitCount = 1;
    [Min(0f)] public float effectDuration;
    [Range(0f, 100f)] public float armorReductionPercent;
    [Range(0f, 100f)] public float wetDamageBonusPercent;
    [Range(0f, 100f)] public float shieldMaxHPPercent;
    [Range(0f, 100f)] public float attackReductionPercent;

    [Header("개편 스킬 (모션 없이 행동 시간만 사용 가능)")]
    [Min(0f)] public float actionDuration;
    [Range(0f, 100f)] public float fullHealthBonusPercent;
    [Range(0f, 100f)] public float missingHealthBonusPercent;
    [Range(0f, 100f)] public float eliteBonusPercent;
    [Range(0f, 100f)] public float skillArmorIgnorePercent;
    [Range(0f, 1f)] public float chainCarryRate;
    [Min(0f)] public float chainBaseMultiplier;
    [Range(0, 5)] public int wearStacks;
    public bool refreshWear;
    public bool consumeWear;
    [Min(0f)] public float wearBurstPerStack;
    [Range(0f, 100f)] public float armorReductionPerWear;
    [Range(0f, 100f)] public float executeNormalPercent;
    [Range(0f, 100f)] public float executeElitePercent;
    [Range(0f, 100f)] public float executeBossPercent;
    [Range(0f, 100f)] public float dotVulnerabilityPercent;
    [Min(0f)] public float wearExtension;
    [Range(0f, 100f)] public float attackSpeedBuffPercent;
    [Range(0f, 100f)] public float criticalChanceBuff;
    [Range(0f, 100f)] public float criticalDamageBuff;
    [Range(0f, 100f)] public float regenMaxHPPerSecond;
    public float PlaybackDuration => actionDuration > 0
        ? Mathf.Max(actionDuration, motion != null && motion.IsValid ? motion.Duration * 1.15f : 0f)
        : motion != null ? motion.Duration : 0f;
    public float RecoveryDuration => actionDuration > 0 && motion != null && motion.IsValid ? .25f : 0f;
    public float ActionDuration => PlaybackDuration + RecoveryDuration;
}
