using System.Collections.Generic;
using UnityEngine;

// 역할: 장비 인벤토리와 착용 상태를 관리하고, 장착 보너스를 PlayerStats에 반영합니다.
public class EquipmentManager : MonoBehaviour
{
    public PlayerStats player;

    [Header("시작 보유 장비")]
    public bool addStartingInventoryOnStart = true;
    public List<EquipmentData> startingInventoryData = new List<EquipmentData>();

    [Header("보유 장비")]
    public List<OwnedEquipment> inventory = new List<OwnedEquipment>();

    [Header("장착 장비")]
    public OwnedEquipment cleaningTool;
    public OwnedEquipment detergent;
    public OwnedEquipment gloves;
    public OwnedEquipment workwear;

    void Awake()
    {
        if (player == null)
            player = GetComponent<PlayerStats>();

        if (inventory == null)
            inventory = new List<OwnedEquipment>();
    }

    void Start()
    {
        AddStartingInventory();
        RefreshEquipmentStats();
    }

    public OwnedEquipment AddEquipment(EquipmentData data)
    {
        // 장비 원본 데이터로 실제 보유 장비 인스턴스를 만들어 인벤토리에 넣습니다.
        if (data == null) return null;
        if (inventory == null)
            inventory = new List<OwnedEquipment>();

        OwnedEquipment equipment = new OwnedEquipment(data);
        inventory.Add(equipment);
        return equipment;
    }

    void AddStartingInventory()
    {
        if (inventory == null)
            inventory = new List<OwnedEquipment>();

        // 테스트 시작 시 비어 있는 인벤토리에 기본 장비만 한 번 넣는다.
        if (!addStartingInventoryOnStart || inventory.Count > 0) return;

        foreach (EquipmentData data in startingInventoryData)
        {
            AddEquipment(data);
        }
    }

    public bool Equip(OwnedEquipment equipment)
    {
        // 장착은 인벤토리에서 빼는 것이 아니라 해당 슬롯 참조만 교체하는 방식입니다.
        if (equipment == null || equipment.data == null) return false;

        if (!inventory.Contains(equipment))
            inventory.Add(equipment);

        // 장비는 인벤토리에 남겨두고, 해당 슬롯 참조만 교체한다.
        SetEquippedSlot(equipment.data.slot, equipment);
        RefreshEquipmentStats();
        return true;
    }

    public void Unequip(EquipmentSlot slot)
    {
        // 해당 슬롯을 비우고 최종 스탯을 다시 계산합니다.
        SetEquippedSlot(slot, null);
        RefreshEquipmentStats();
    }

    public OwnedEquipment GetEquipped(EquipmentSlot slot)
    {
        switch (slot)
        {
            case EquipmentSlot.CleaningTool:
                return cleaningTool;
            case EquipmentSlot.Detergent:
                return detergent;
            case EquipmentSlot.Gloves:
                return gloves;
            case EquipmentSlot.Workwear:
                return workwear;
            default:
                return null;
        }
    }

    public bool IsEquipped(OwnedEquipment equipment)
    {
        if (equipment == null) return false;

        return cleaningTool == equipment
            || detergent == equipment
            || gloves == equipment
            || workwear == equipment;
    }

    void SetEquippedSlot(EquipmentSlot slot, OwnedEquipment equipment)
    {
        switch (slot)
        {
            case EquipmentSlot.CleaningTool:
                cleaningTool = equipment;
                break;
            case EquipmentSlot.Detergent:
                detergent = equipment;
                break;
            case EquipmentSlot.Gloves:
                gloves = equipment;
                break;
            case EquipmentSlot.Workwear:
                workwear = equipment;
                break;
        }
    }

    public void RefreshEquipmentStats()
    {
        // 장착된 네 슬롯의 옵션을 모두 더해 플레이어에게 전달합니다.
        if (player == null) return;

        // 장착 중인 모든 장비 옵션을 합산해서 PlayerStats에 전달한다.
        EquipmentStatBonus bonus = new EquipmentStatBonus();

        AddEquipmentBonus(cleaningTool, bonus);
        AddEquipmentBonus(detergent, bonus);
        AddEquipmentBonus(gloves, bonus);
        AddEquipmentBonus(workwear, bonus);

        player.SetEquipmentBonus(bonus);
    }

    void AddEquipmentBonus(OwnedEquipment equipment, EquipmentStatBonus bonus)
    {
        if (equipment?.data?.options == null) return;

        float multiplier = equipment.GetEnhanceMultiplier();

        foreach (EquipmentOption option in equipment.data.options)
        {
            bonus.AddOption(option, multiplier);
        }
    }
}
