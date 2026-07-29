using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("적 스폰 설정")]
    public GameObject EnemyPrefab;

    [HideInInspector]
    public int spawnCount = 5;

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

            enemy.GetComponent<EnemyStats>().spawner = this;
        }

        Debug.Log($"Stage {StageManager.Instance.currentStage} 시작! 적 {spawnCount}마리 생성");
        Debug.Log("SpawnEnemy 끝");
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