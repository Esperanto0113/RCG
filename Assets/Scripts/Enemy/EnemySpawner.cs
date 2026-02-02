using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("EnemySpawn 技泼")]
    public GameObject EnemyPrefab; // 利 橇府普
    public int spawnCount = 5; // 积己且 利狼 荐

    [Header("利 积己 技泼")]
    public Transform spawnStartPoint; // 利 积己 矫累 瘤痢
    public float spacing = 2.5f; // 利 埃拜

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
