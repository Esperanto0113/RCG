using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EquipmentData", menuName = "RCG/Equipment Data")]
// 역할: 장비의 원본 정보를 담는 ScriptableObject입니다. 같은 데이터로 여러 보유 장비를 만들 수 있습니다.
public class EquipmentData : ScriptableObject
{
    [Header("기본 정보")]
    public string equipmentId;
    public string equipmentName;
    [TextArea]
    public string description;

    [Header("표시")]
    public Sprite icon;

    [Header("분류")]
    public EquipmentSlot slot;
    public EquipmentGrade grade;
    // Independent of the legacy five-grade synthesis and reward system.
    [Range(1, 10)] public int equipmentTier = 1;
    public int minStage = 1;

    [Header("합성: 동일 장비 3개로 획득할 다음 등급")]
    public EquipmentData synthesisResult;

    [Header("옵션")]
    public List<EquipmentOption> options = new List<EquipmentOption>();
}
