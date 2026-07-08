// 역할: 장비 시스템에서 공통으로 쓰는 분류값들을 모아둔 파일입니다.

// 장비가 들어갈 착용 슬롯입니다.
public enum EquipmentSlot
{
    CleaningTool,
    Detergent,
    Gloves,
    Workwear
}

// 장비 희귀도입니다. 드랍 가중치와 UI 색상에 사용됩니다.
public enum EquipmentGrade
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}

// 장비 옵션이 어떤 플레이어 스탯에 더해지는지 나타냅니다.
public enum EquipmentStatType
{
    AttackPower,
    AttackSpeed,
    MaxHP,
    Defense,
    HPRegen,
    CriticalChance,
    CriticalDamage,
    ArmorIgnoreRate
}
