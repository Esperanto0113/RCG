using UnityEngine;

// 엘리트 몬스터의 능력치와 외형을 독립적으로 관리합니다.
public class EliteMonster : MonoBehaviour
{
    [Header("엘리트 능력치")]
    [Tooltip("일반 몬스터 대비 체력, 공격력, 방어력, 보상의 배율입니다.")]
    [Min(1f)] public float statMultiplier = 3f;

    [Header("엘리트 외형")]
    public Color color = Color.blue;
    public string namePrefix = "Elite ";

    public void ApplyTo(EnemyStats stats)
    {
        if (stats == null) return;

        ApplyStatMultiplier(stats, statMultiplier);
        stats.enemyName = namePrefix + stats.enemyName;
        ApplyColor(color);
    }

    public static void ApplyStatMultiplier(EnemyStats stats, float multiplier)
    {
        stats.maxHP = Mathf.Ceil(stats.maxHP * multiplier);
        stats.currentHP = stats.maxHP;
        stats.attackPower = Mathf.Ceil(stats.attackPower * multiplier);
        stats.defenseRate = Mathf.Ceil(stats.defenseRate * multiplier);
        stats.rewardGold = Mathf.Ceil(stats.rewardGold * multiplier);
        stats.rewardExp = Mathf.Ceil(stats.rewardExp * multiplier);
    }

    protected void ApplyColor(Color targetColor)
    {
        foreach (Renderer targetRenderer in GetComponentsInChildren<Renderer>())
        {
            MaterialPropertyBlock propertyBlock = new MaterialPropertyBlock();
            targetRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor("_Color", targetColor);
            propertyBlock.SetColor("_BaseColor", targetColor);
            targetRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
