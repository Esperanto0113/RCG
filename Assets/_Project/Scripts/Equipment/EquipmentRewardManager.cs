using System.Collections.Generic;
using UnityEngine;

// 역할: 몬스터 보상이나 뽑기에서 장비를 줄지 결정하고, 등급/후보 장비를 선택합니다.
public class EquipmentRewardManager : MonoBehaviour
{
    public EquipmentManager equipmentManager;

    [Header("장비 풀")]
    public List<EquipmentData> equipmentPool = new List<EquipmentData>();

    [Header("드랍 확률")]
    [Range(0f, 100f)] public float normalDropChance = 5f;
    [Range(0f, 100f)] public float bossDropChance = 100f;

    [Header("기본 뽑기 가중치")]
    public float commonWeight = 70f;
    public float uncommonWeight = 20f;
    public float rareWeight = 8f;
    public float epicWeight = 1.8f;
    public float legendaryWeight = 0.2f;

    void Awake()
    {
        if (equipmentManager == null)
            equipmentManager = GetComponent<EquipmentManager>();
    }

    public OwnedEquipment TryDropEquipment(int stageLevel, bool isBoss)
    {
        // 일반 적과 보스의 드랍 확률을 다르게 적용합니다.
        float dropChance = isBoss ? bossDropChance : normalDropChance;

        var stats = GetComponent<PlayerStats>();
        dropChance = stats != null ? stats.GetEquipmentDropChance(dropChance) : Mathf.Clamp(dropChance, 0, 100);
        if (dropChance <= 0 || Random.Range(0f, 100f) >= dropChance)
            return null;

        return CreateReward(stageLevel);
    }

    public OwnedEquipment RollEquipment(int stageLevel)
    {
        // 확률 체크 없이 바로 장비 하나를 뽑을 때 사용합니다.
        return CreateReward(stageLevel);
    }

    OwnedEquipment CreateReward(int stageLevel)
    {
        if (equipmentManager == null) return null;

        EquipmentData data = PickEquipment(stageLevel);
        if (data == null) return null;

        return equipmentManager.AddEquipment(data);
    }

    EquipmentData PickEquipment(int stageLevel)
    {
        EquipmentGrade grade = RollGrade(stageLevel);
        EquipmentData selected = PickEquipmentByGrade(stageLevel, grade);

        if (selected != null)
            return selected;

        return PickAnyAvailableEquipment(stageLevel);
    }

    EquipmentGrade RollGrade(int stageLevel)
    {
        // 스테이지가 높아질수록 높은 등급의 가중치가 조금씩 올라갑니다.
        float stageBonus = Mathf.Max(0, stageLevel - 1);

        float common = Mathf.Max(0f, commonWeight - stageBonus * 4f);
        float uncommon = uncommonWeight + stageBonus * 2f;
        float rare = rareWeight + stageBonus * 1.3f;
        float epic = epicWeight + stageBonus * 0.5f;
        float legendary = legendaryWeight + stageBonus * 0.1f;

        float total = common + uncommon + rare + epic + legendary;
        if (total <= 0f)
            return EquipmentGrade.Common;

        float roll = Random.Range(0f, total);

        if (roll < common) return EquipmentGrade.Common;
        roll -= common;

        if (roll < uncommon) return EquipmentGrade.Uncommon;
        roll -= uncommon;

        if (roll < rare) return EquipmentGrade.Rare;
        roll -= rare;

        if (roll < epic) return EquipmentGrade.Epic;

        return EquipmentGrade.Legendary;
    }

    EquipmentData PickEquipmentByGrade(int stageLevel, EquipmentGrade grade)
    {
        List<EquipmentData> candidates = new List<EquipmentData>();

        foreach (EquipmentData data in equipmentPool)
        {
            if (data == null) continue;
            if (data.minStage > stageLevel) continue;
            if (data.grade != grade) continue;

            candidates.Add(data);
        }

        return PickRandom(candidates);
    }

    EquipmentData PickAnyAvailableEquipment(int stageLevel)
    {
        List<EquipmentData> candidates = new List<EquipmentData>();

        foreach (EquipmentData data in equipmentPool)
        {
            if (data == null) continue;
            if (data.minStage > stageLevel) continue;

            candidates.Add(data);
        }

        return PickRandom(candidates);
    }

    EquipmentData PickRandom(List<EquipmentData> candidates)
    {
        if (candidates == null || candidates.Count == 0)
            return null;

        int index = Random.Range(0, candidates.Count);
        return candidates[index];
    }
}
