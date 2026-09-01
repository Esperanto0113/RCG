using UnityEngine;

// 보스 몬스터의 능력치와 외형을 독립적으로 관리합니다.
public class BossMonster : MonoBehaviour
{
    [Header("보스 능력치")]
    [Tooltip("엘리트 몬스터 대비 체력, 공격력, 방어력, 보상의 배율입니다.")]
    [Min(1f)] public float eliteStatMultiplier = 3f;

    [Header("보스 외형")]
    public Color color = new Color(0.55f, 0.15f, 0.8f, 1f);
    public string namePrefix = "Boss ";

    public void ApplyTo(EnemyStats stats)
    {
        if (stats == null) return;

        // 보스는 엘리트(일반의 3배)보다 다시 3배 강하므로 일반의 9배가 된다.
        EliteMonster.ApplyStatMultiplier(stats, EliteMonsterMultiplier * eliteStatMultiplier);
        stats.enemyName = namePrefix + stats.enemyName;
        stats.isBoss = true;
        ApplyColor(color);
    }

    const float EliteMonsterMultiplier = 3f;

    void ApplyColor(Color targetColor)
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
