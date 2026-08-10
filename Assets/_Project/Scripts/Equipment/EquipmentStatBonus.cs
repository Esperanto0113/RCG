using UnityEngine;

[System.Serializable]
// 역할: 장착 중인 장비들의 옵션을 합산해 PlayerStats에 넘기는 보너스 묶음입니다.
public class EquipmentStatBonus
{
    public float attackPower;
    public float attackSpeed;
    public float maxHP;
    public float defense;
    public float hpRegen;
    public float criticalChance;
    public float criticalDamage;
    public float armorIgnoreRate;

    public void Clear()
    {
        // 모든 장비 보너스를 0으로 초기화합니다.
        attackPower = 0f;
        attackSpeed = 0f;
        maxHP = 0f;
        defense = 0f;
        hpRegen = 0f;
        criticalChance = 0f;
        criticalDamage = 0f;
        armorIgnoreRate = 0f;
    }

    public void AddOption(EquipmentOption option, float multiplier = 1f)
    {
        // 옵션 타입에 맞는 최종 보너스 항목에 값을 더합니다.
        if (option == null) return;

        float value = option.value * multiplier;

        switch (option.statType)
        {
            case EquipmentStatType.AttackPower:
                attackPower += value;
                break;
            case EquipmentStatType.AttackSpeed:
                attackSpeed += value;
                break;
            case EquipmentStatType.MaxHP:
                maxHP += value;
                break;
            case EquipmentStatType.Defense:
                defense += value;
                break;
            case EquipmentStatType.HPRegen:
                hpRegen += value;
                break;
            case EquipmentStatType.CriticalChance:
                criticalChance += value;
                break;
            case EquipmentStatType.CriticalDamage:
                criticalDamage += value;
                break;
            case EquipmentStatType.ArmorIgnoreRate:
                armorIgnoreRate += value;
                break;
        }
    }
}
