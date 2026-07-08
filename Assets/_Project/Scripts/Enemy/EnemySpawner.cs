using UnityEngine;

// 역할: 지정한 시작 위치에서 일정 간격으로 적 프리팹을 여러 개 생성합니다.
public class EnemySpawner : MonoBehaviour
{
    [Header("적 스폰 설정")]
    public GameObject EnemyPrefab;
    public int spawnCount = 5;

    [Header("배치 설정")]
    public Transform spawnStartPoint;
    public float spacing = 2.5f;

    void Start()
    {
        SpawnEnemy();
    }

    public void SpawnEnemy()
    {
        // 프리팹이나 시작점이 비어 있으면 스폰을 건너뜁니다.
        if (EnemyPrefab == null || spawnStartPoint == null) return;

        for (int i = 0; i < spawnCount; i++)
        {
            Vector3 spawnPos = spawnStartPoint.position + new Vector3(i * spacing, 0f, 0f);
            Instantiate(EnemyPrefab, spawnPos, Quaternion.identity);
        }
    }
}
