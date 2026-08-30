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
    PlayerController playerController;
    Vector3 initialPlayerPosition;

    void Awake()
    {
        Instance = this;

        // Inspector references are optional: resolve the scene objects when they
        // have not been assigned yet, so a missing reference cannot stop a stage
        // transition halfway through.
        playerController = FindAnyObjectByType<PlayerController>();
        if (playerRb == null && playerController != null)
            playerRb = playerController.GetComponent<Rigidbody>();

        if (playerRb != null)
            initialPlayerPosition = playerRb.position;

        if (fadeImage == null)
            fadeImage = CreateFadeImage();

        // A transparent UI Image still receives raycasts by default. The fade
        // overlay must never consume clicks intended for the game's UI.
        if (fadeImage != null)
            fadeImage.raycastTarget = false;
    }

    void Start()
    {
        if (enemySpawner == null)
        {
            Debug.LogError("[StageManager] EnemySpawner가 연결되지 않았습니다.");
            return;
        }

        enemySpawner.spawnCount = 5;
        enemySpawner.SpawnEnemy();
    }

    public void StageClear()
    {
        if (changingStage) return;

        StartCoroutine(StageRoutine());
    }

    // 플레이어가 쓰러지면 스테이지 번호는 유지한 채 현재 라운드만 처음부터 시작한다.
    public void RestartCurrentRound()
    {
        if (changingStage) return;

        StartCoroutine(RestartRoundRoutine());
    }

    IEnumerator StageRoutine()
    {
        changingStage = true;

        // The final enemy's death calls ExitBattle first. Stop movement before
        // fading so FixedUpdate cannot move the player during the transition.
        if (playerController != null)
            playerController.SetMoveEnabled(false);

        yield return StartCoroutine(Fade(0, 1));

        ResetPlayerPosition();

        currentStage++;

        enemySpawner.spawnCount = 5 + (currentStage - 1) * 2;
        enemySpawner.SpawnEnemy();

        yield return StartCoroutine(Fade(1, 0));

        if (playerController != null)
            playerController.SetMoveEnabled(true);

        changingStage = false;
    }

    IEnumerator RestartRoundRoutine()
    {
        changingStage = true;

        // 사망한 플레이어와 진행 중이던 전투를 화면이 어두워지기 전에 완전히 멈춘다.
        if (playerController != null)
            playerController.SetMoveEnabled(false);

        yield return StartCoroutine(Fade(0, 1));

        ClearRoundEnemies();
        ResetPlayerPosition();

        if (playerController != null)
            playerController.RestoreAfterRoundRestart();

        if (enemySpawner != null)
        {
            enemySpawner.spawnCount = 5 + (currentStage - 1) * 2;
            enemySpawner.SpawnEnemy();
        }

        yield return StartCoroutine(Fade(1, 0));

        if (playerController != null)
            playerController.SetMoveEnabled(true);

        changingStage = false;
    }

    void ClearRoundEnemies()
    {
        // EnemySpawner가 관리하지 않는 적까지 포함해 이번 라운드의 적을 모두 정리한다.
        foreach (GameObject enemy in GameObject.FindGameObjectsWithTag("Enemy"))
            Destroy(enemy);
    }

    void ResetPlayerPosition()
    {
        if (playerRb == null) return;

        Vector3 destination = playerStartPoint != null
            ? playerStartPoint.position
            : initialPlayerPosition;

        playerRb.linearVelocity = Vector3.zero;
        playerRb.angularVelocity = Vector3.zero;
        // MovePosition is applied on the next physics step. Assign position so
        // the player has already moved while the screen is fully faded out.
        playerRb.position = destination;
        Physics.SyncTransforms();
    }

    Image CreateFadeImage()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[StageManager] 페이드용 Canvas를 찾을 수 없습니다.");
            return null;
        }

        GameObject fadeObject = new GameObject("StageFade", typeof(RectTransform), typeof(Image));
        fadeObject.transform.SetParent(canvas.transform, false);

        RectTransform rect = fadeObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = fadeObject.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0f);
        image.raycastTarget = false;
        return image;
    }

    IEnumerator Fade(float start, float end)
    {
        if (fadeImage == null)
            yield break;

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
