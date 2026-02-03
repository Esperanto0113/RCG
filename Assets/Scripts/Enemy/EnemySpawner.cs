using UnityEngine;
<<<<<<< Updated upstream

public class EnemySpawner : MonoBehaviour
{
    [Header("EnemySpawn ¼¼ÆÃ")]
    public GameObject EnemyPrefab; // Àû ÇÁ¸®ÆÕ
    public int spawnCount = 5; // »ı¼ºÇÒ ÀûÀÇ ¼ö

    [Header("Àû »ı¼º ¼¼ÆÃ")]
    public Transform spawnStartPoint; // Àû »ı¼º ½ÃÀÛ ÁöÁ¡
    public float spacing = 2.5f; // Àû °£°İ

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        SpawnEnemy();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void SpawnEnemy()
    {
        for (int i = 0; i < spawnCount; i++)
        {
            Vector3 spawnPos = spawnStartPoint.position + new Vector3(i * spacing, 0f, 0f);

            Instantiate(EnemyPrefab, spawnPos, Quaternion.identity);
        }
    }
}
=======
using System.Collections.Generic;

public class EnemySpawner : MonoBehaviour
{
    [Header("ìŠ¤í° ì„¤ì •")]
    public SpawnArea spawnArea;
    public GameObject[] enemyPrefabs;

    [Range(1, 10)]
    public int minSpawnCount = 3;
    [Range(1, 10)]
    public int maxSpawnCount = 5;

    [Header("ê²¹ì¹¨ ë°©ì§€")]
    public float minDistanceBetweenEnemies = 1.5f;
    public int maxTryCount = 30;

    List<GameObject> spawnedEnemies = new List<GameObject>();

    void Start()
    {
        SpawnEnemies();
    }

    public void SpawnEnemies()
    {
        if (spawnArea == null)
        {
            Debug.LogError("[EnemySpawner] SpawnAreaê°€ ì§€ì •ë˜ì§€ ì•ŠìŒ");
            return;
        }

        int spawnCount = Random.Range(minSpawnCount, maxSpawnCount + 1);
        Debug.Log($"[EnemySpawner] ì  {spawnCount}ë§ˆë¦¬ ì†Œí™˜ ì‹œì‘");

        List<Vector3> usedPositions = new List<Vector3>();

        for (int i = 0; i < spawnCount; i++)
        {
            Vector3 spawnPos = FindValidPosition(usedPositions);

            GameObject prefab =
                enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];

            GameObject enemy = Instantiate(prefab, spawnPos, Quaternion.identity);
            spawnedEnemies.Add(enemy);
            usedPositions.Add(spawnPos);

            Debug.Log($"[EnemySpawner] ì  ìƒì„± â†’ {enemy.name} @ {spawnPos}");
        }
    }

    Vector3 FindValidPosition(List<Vector3> usedPositions)
    {
        for (int i = 0; i < maxTryCount; i++)
        {
            Vector3 pos = spawnArea.GetRandomPosition();

            bool overlapped = false;

            foreach (Vector3 used in usedPositions)
            {
                if (Vector3.Distance(pos, used) < minDistanceBetweenEnemies)
                {
                    overlapped = true;
                    break;
                }
            }

            if (!overlapped)
                return pos;
        }

        Debug.LogWarning("[EnemySpawner] ê²¹ì¹¨ ì—†ëŠ” ìœ„ì¹˜ ì°¾ê¸° ì‹¤íŒ¨ â†’ ê°•ì œ ë°°ì¹˜");
        return spawnArea.GetRandomPosition();
    }

    // ìŠ¤í…Œì´ì§€ í´ë¦¬ì–´ ì²´í¬ìš©
    public bool IsAllEnemiesDead()
    {
        spawnedEnemies.RemoveAll(e => e == null);
        return spawnedEnemies.Count == 0;
    }
}

>>>>>>> Stashed changes
