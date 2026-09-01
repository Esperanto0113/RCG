using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("적 스폰 설정")]
    public GameObject EnemyPrefab;

    [HideInInspector]
    public int spawnCount = 10;

    [Header("스테이지 성장률")]
    [Tooltip("스테이지가 1 오를 때마다 적 최대 체력에 적용할 복리 성장률입니다.")]
    [Min(1f)] public float healthGrowthPerStage = 1.15f;
    [Tooltip("스테이지가 1 오를 때마다 적 공격력에 적용할 복리 성장률입니다.")]
    [Min(1f)] public float attackGrowthPerStage = 1.10f;
    [Tooltip("스테이지가 1 오를 때마다 적 보상에 적용할 복리 성장률입니다.")]
    [Min(1f)] public float rewardGrowthPerStage = 1.06f;

    private int aliveEnemyCount;

    [Header("배치 설정")]
    public Transform spawnStartPoint;
    public float spacing = 2.5f;

    void Start()
    {
        
    }

    public void SpawnEnemy()
    {
        if (EnemyPrefab == null || spawnStartPoint == null) return;

        aliveEnemyCount = spawnCount;

        for (int i = 0; i < spawnCount; i++)
        {
            Vector3 spawnPos =
                spawnStartPoint.position + new Vector3(i * spacing, 0, 0);

            GameObject enemy =
                Instantiate(EnemyPrefab, spawnPos, Quaternion.identity);

            EnemyStats enemyStats = enemy.GetComponent<EnemyStats>();
            if (enemyStats != null)
            {
                ApplyStageScaling(enemyStats);
                enemyStats.spawner = this;
            }
        }

        Debug.Log($"Stage {StageManager.Instance.currentStage} 시작! 적 {spawnCount}마리 생성");
        Debug.Log("SpawnEnemy 끝");
    }

    void ApplyStageScaling(EnemyStats enemyStats)
    {
        int stage = StageManager.Instance != null ? StageManager.Instance.currentStage : 1;
        int stageOffset = Mathf.Max(0, stage - 1);

        // 일반적인 방치형 RPG처럼 체력은 조금 빠르게, 공격력은 완만하게 복리 성장시킨다.
        float healthMultiplier = Mathf.Pow(healthGrowthPerStage, stageOffset);
        float attackMultiplier = Mathf.Pow(attackGrowthPerStage, stageOffset);
        float rewardMultiplier = Mathf.Pow(rewardGrowthPerStage, stageOffset);

        enemyStats.enemyLevel += stageOffset;
        enemyStats.maxHP = Mathf.Ceil(enemyStats.maxHP * healthMultiplier);
        enemyStats.currentHP = enemyStats.maxHP;
        enemyStats.attackPower = Mathf.Ceil(enemyStats.attackPower * attackMultiplier);
        enemyStats.rewardGold = Mathf.Ceil(enemyStats.rewardGold * rewardMultiplier);
        enemyStats.rewardExp = Mathf.Ceil(enemyStats.rewardExp * rewardMultiplier);
    }

    public void EnemyDead()
    {
        aliveEnemyCount--;

        Debug.Log($"남은 적 : {aliveEnemyCount}");

        if (aliveEnemyCount <= 0)
        {
            StageManager.Instance.StageClear();
        }
    }
}
