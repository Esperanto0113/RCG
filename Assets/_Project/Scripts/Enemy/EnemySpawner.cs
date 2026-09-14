using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    public const int EnemiesPerWave = 20;
    public const int EnemiesPerStage = EnemiesPerWave * StageManager.WavesPerStage;
    [Header("적 스폰 설정")]
    public GameObject EnemyPrefab;

    [HideInInspector]
    public int spawnCount = EnemiesPerStage;

    [Header("특수 몬스터 설정")]
    [Tooltip("이 간격의 스테이지에서는 마지막 웨이브의 마지막 엘리트를 보스로 교체합니다.")]
    [Min(1)] public int bossStageInterval = 10;

    [Header("스테이지 성장률")]
    [Tooltip("스테이지가 1 오를 때마다 적 최대 체력에 적용할 복리 성장률입니다.")]
    [Min(1f)] public float healthGrowthPerStage = 1.15f;
    [Tooltip("스테이지가 1 오를 때마다 적 공격력에 적용할 복리 성장률입니다.")]
    [Min(1f)] public float attackGrowthPerStage = 1.10f;
    [Tooltip("스테이지가 1 오를 때마다 적 보상에 적용할 복리 성장률입니다.")]
    [Min(1f)] public float rewardGrowthPerStage = 1.06f;

    private int aliveEnemyCount;
    public int AliveEnemyCount => aliveEnemyCount;

    [Header("배치 설정")]
    public Transform spawnStartPoint;
    [Min(0.1f)] public float spacing = 0.65f;
    [Tooltip("앞 묶음의 마지막 몹과 다음 묶음의 첫 몹 사이 중심 간 거리입니다.")]
    [Min(0.1f)] public float groupGap = 12f;

    public void SpawnEnemy()
    {
        if (EnemyPrefab == null || spawnStartPoint == null || EnemyPrefab.GetComponent<EnemyStats>() == null)
        {
            Debug.LogError("[EnemySpawner] 적 프리팹/EnemyStats/시작 위치를 확인하세요.", this);
            return;
        }

        spawnCount = EnemiesPerStage;
        aliveEnemyCount = spawnCount;
        int stage = StageManager.Instance != null ? StageManager.Instance.currentStage : 1;

        for (int i = 0; i < spawnCount; i++)
        {
            Vector3 spawnPos =
                spawnStartPoint.position + Vector3.right * GetSpawnOffset(i);

            GameObject enemy =
                Instantiate(EnemyPrefab, spawnPos, Quaternion.identity);

            EnemyStats enemyStats = enemy.GetComponent<EnemyStats>();
            if (enemyStats != null)
            {
                ApplyStageScaling(enemyStats);
                enemyStats.AssignSpawnGroup(this, i / EnemiesPerWave);

                // 스테이지의 100번째 적만 엘리트 또는 보스로 교체합니다.
                if (i == spawnCount - 1)
                    ConfigureLastMonster(enemy, enemyStats);
            }
        }

        string lastMonsterType = IsBossStage(stage) ? "보스" : "엘리트";
        Debug.Log($"Stage {stage}: 20마리씩 5묶음 연속 배치, 일반 99마리 + {lastMonsterType} 1마리");
    }

    public float GetSpawnOffset(int index)
    {
        int group = index / EnemiesPerWave;
        int withinGroup = index % EnemiesPerWave;
        float stride = (EnemiesPerWave - 1) * spacing + groupGap;
        return group * stride + withinGroup * spacing;
    }

    void ConfigureLastMonster(GameObject enemy, EnemyStats enemyStats)
    {
        int stage = StageManager.Instance != null ? StageManager.Instance.currentStage : 1;

        if (IsBossStage(stage))
        {
            BossMonster boss = enemy.AddComponent<BossMonster>();
            boss.ApplyTo(enemyStats);
        }
        else
        {
            EliteMonster elite = enemy.AddComponent<EliteMonster>();
            elite.ApplyTo(enemyStats);
        }
    }

    bool IsBossStage(int stage)
    {
        return bossStageInterval > 0 && stage > 0 && stage % bossStageInterval == 0;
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
        if (aliveEnemyCount <= 0) return;
        aliveEnemyCount--;

        Debug.Log($"남은 적 : {aliveEnemyCount}");

        if (aliveEnemyCount == 0)
        {
            StageManager.Instance?.StageClear();
        }
    }
}
