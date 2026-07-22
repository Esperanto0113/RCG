using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class StageManager : MonoBehaviour
{
    public static StageManager Instance;

    [Header("Stage")]
    public int currentStage = 1;

    [Header("Enemy")]
    public EnemySpawner enemySpawner;

    [Header("Fade")]
    public Image fadeImage;
    public float fadeSpeed = 2f;

    [Header("Player")]
    public Rigidbody playerRb;
    public Transform playerStartPoint;

    bool changingStage = false;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        enemySpawner.spawnCount = 5;
        enemySpawner.SpawnEnemy();
    }

    public void StageClear()
    {
        if (changingStage) return;

        StartCoroutine(StageRoutine());
    }

    IEnumerator StageRoutine()
    {
        changingStage = true;

        Debug.Log($"Stage {currentStage} Clear!");

        // 2~3초 대기
        yield return new WaitForSeconds(Random.Range(2f, 3f));

        // Fade Out
        yield return StartCoroutine(Fade(0, 1));

        // 플레이어 시작 위치 이동
        playerRb.linearVelocity = Vector3.zero;
        playerRb.angularVelocity = Vector3.zero;
        playerRb.position = playerStartPoint.position;

        // 다음 스테이지
        currentStage++;

        // 적 증가
        enemySpawner.spawnCount = 5 + (currentStage - 1) * 2;

        //나중에 적 체력이랑 공격력도 증가시키고 싶으면 아래 주석 해제
        //enemySpawner.spawnCount = 5 + (currentStage - 1) * 2;
        //enemySpawner.enemyHpMultiplier = 1f + (currentStage - 1) * 0.2f;
        //enemySpawner.enemyAttackMultiplier = 1f + (currentStage - 1) * 0.15f;

        enemySpawner.SpawnEnemy();

        // Fade In
        yield return StartCoroutine(Fade(1, 0));

        changingStage = false;
    }

    IEnumerator Fade(float start, float end)
    {
        float t = 0;

        Color c = fadeImage.color;

        while (t < 1)
        {
            t += Time.deltaTime * fadeSpeed;

            c.a = Mathf.Lerp(start, end, t);

            fadeImage.color = c;

            yield return null;
        }

        c.a = end;
        fadeImage.color = c;
    }
}