using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    public const int EnemiesPerWave = 20;
    public const int EnemiesPerStage = EnemiesPerWave * StageManager.WavesPerStage;
    [Header("적 스폰 설정")]
    public GameObject EnemyPrefab;

    [HideInInspector]
    public int spawnCount = EnemiesPerStage;

    [Header("스테이지 성장률")]
    [Tooltip("기준 체력에 누적 가산하는 성장률입니다. 1.15는 단계당 기준 체력의 15% 증가입니다.")]
    [Min(1f)] public float healthGrowthPerStage = 1.15f;
    [Tooltip("기준 공격력에 누적 가산하는 성장률입니다. 1.10은 단계당 기준 공격력의 10% 증가입니다.")]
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

        var manager = StageManager.Instance;
        ChapterFrameAnimation.RetainChapter(manager != null ? manager.Progress.Chapter : 1);
        var mode = manager != null ? manager.Mode : EncounterMode.Normal;
        spawnCount = mode == EncounterMode.Promotion ? 1 : EnemiesPerStage;
        aliveEnemyCount = spawnCount;
        groupDeaths.Clear();
        pendingBoss = mode == EncounterMode.ChapterBoss;
        // The chapter boss is instantiated only after every normal enemy has died.
        int initialCount = pendingBoss ? spawnCount - 1 : spawnCount;
        for (int i = 0; i < initialCount; i++) SpawnOne(i, mode);
    }

    bool pendingBoss;
    readonly System.Collections.Generic.Dictionary<int, int> groupDeaths = new System.Collections.Generic.Dictionary<int, int>();

    void SpawnOne(int index, EncounterMode mode)
    {
        GameObject enemy = Instantiate(EnemyPrefab,
            spawnStartPoint.position + Vector3.right * GetSpawnOffset(index), Quaternion.identity);
        EnemyStats stats = enemy.GetComponent<EnemyStats>();
        ApplyStageScaling(stats);
        stats.AssignSpawnGroup(this, index / EnemiesPerWave);
        var manager = StageManager.Instance;
        var chapter = ChapterCatalog.Get(manager != null ? manager.Progress.Chapter : 1);
        bool last = index == spawnCount - 1;
        stats.enemyName = chapter.Monsters[index % chapter.Monsters.Length];
        if (last && mode != EncounterMode.Normal)
        {
            bool promotion = mode == EncounterMode.Promotion && (manager == null || manager.Progress.Chapter > 0);
            float baseGold = stats.rewardGold, baseExp = stats.rewardExp;
            var boss = enemy.AddComponent<BossMonster>();
            boss.eliteStatMultiplier = manager != null && manager.Progress.Chapter == 0
                ? 1f / 3f : promotion ? 6f : 3f;
            boss.ApplyTo(stats);
            if (promotion)
            {
                // Combat stats are twice the chapter boss; retain the existing promotion rewards.
                stats.rewardGold = Mathf.Ceil(baseGold * 15f);
                stats.rewardExp = Mathf.Ceil(baseExp * 15f);
            }
            stats.enemyName = mode == EncounterMode.Promotion ? chapter.PromotionBoss : chapter.Boss;
        }
        else if (last)
        {
            enemy.AddComponent<EliteMonster>().ApplyTo(stats);
            stats.enemyName = chapter.Elite;
        }
        enemy.name = stats.enemyName;
        int chapterIndex = manager != null ? manager.Progress.Chapter : 1;
        var animator = enemy.GetComponent<EnemySpriteAnimator>();
        var artwork = ChapterArtLibrary.Monster(chapterIndex, mode, index, last);
        if (artwork != null) animator?.SetOriginalArtwork(artwork);
        else animator?.SetChapterTint(ChapterCatalog.Tint(chapterIndex));
    }

    public float GetSpawnOffset(int index)
    {
        int group = index / EnemiesPerWave;
        int withinGroup = index % EnemiesPerWave;
        float stride = (EnemiesPerWave - 1) * spacing + groupGap;
        return group * stride + withinGroup * spacing;
    }

    void ApplyStageScaling(EnemyStats enemyStats)
    {
        int stage = StageManager.Instance != null ? StageManager.Instance.currentStage : 1;
        float stageOffset = StageManager.Instance != null ? StageManager.Instance.ScalingOffset : Mathf.Max(0, stage - 1);

        // Combat grows from the base stats, never by repeatedly multiplying the previous stage.
        double healthMultiplier = 1d + System.Math.Round(healthGrowthPerStage - 1d, 5) * stageOffset;
        double attackMultiplier = 1d + System.Math.Round(attackGrowthPerStage - 1d, 5) * stageOffset;
        float rewardMultiplier = Mathf.Pow(rewardGrowthPerStage, stageOffset);

        enemyStats.enemyLevel += Mathf.FloorToInt(stageOffset);
        enemyStats.maxHP = (float)System.Math.Ceiling(enemyStats.maxHP * healthMultiplier - 1e-6);
        enemyStats.currentHP = enemyStats.maxHP;
        enemyStats.attackPower = (float)System.Math.Ceiling(enemyStats.attackPower * attackMultiplier - 1e-6);
        enemyStats.rewardGold = Mathf.Ceil(enemyStats.rewardGold * rewardMultiplier);
        enemyStats.rewardExp = Mathf.Ceil(enemyStats.rewardExp * rewardMultiplier);
    }

    public void EnemyDead(EnemyStats enemy = null)
    {
        if (aliveEnemyCount <= 0) return;
        aliveEnemyCount--;
        if (enemy != null && spawnCount >= EnemiesPerWave)
        {
            int group = enemy.SpawnGroupIndex;
            groupDeaths.TryGetValue(group, out int count);
            groupDeaths[group] = count + 1;
            if (count + 1 == EnemiesPerWave) QuestManager.Instance?.Report("groups");
        }

        Debug.Log($"남은 적 : {aliveEnemyCount}");

        if (pendingBoss && aliveEnemyCount == 1)
        {
            pendingBoss = false;
            SpawnOne(spawnCount - 1, EncounterMode.ChapterBoss);
        }
        if (aliveEnemyCount == 0)
        {
            StageManager.Instance?.StageClear();
        }
    }
}
