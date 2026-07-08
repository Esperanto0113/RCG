using UnityEngine;

[System.Serializable]
// 역할: 장비 하나에 붙는 옵션 한 줄을 표현합니다. 예) 공격력 +10
public class EquipmentOption
{
    public EquipmentStatType statType;
    public float value;

    public EquipmentOption()
    {
    }

    public EquipmentOption(EquipmentStatType statType, float value)
    {
        this.statType = statType;
        this.value = value;
    }
}
