using System;

[Serializable]
// 역할: 플레이어 인벤토리에 들어간 실제 장비 한 개를 표현합니다.
public class OwnedEquipment
{
    public string instanceId;
    public EquipmentData data;
    public int enhanceLevel;

    public OwnedEquipment()
    {
    }

    public OwnedEquipment(EquipmentData data)
    {
        // 같은 장비 데이터라도 인벤토리에서는 서로 다른 개체로 구분합니다.
        instanceId = Guid.NewGuid().ToString();
        this.data = data;
        enhanceLevel = 0;
    }

    public float GetEnhanceMultiplier()
    {
        // 강화 레벨에 따라 옵션값을 일정 비율로 키웁니다.
        return 1f + enhanceLevel * 0.1f;
    }
}
