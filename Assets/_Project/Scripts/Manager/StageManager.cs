using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public class StageManager : MonoBehaviour
{
    public const int WavesPerStage = 5;
    public static StageManager Instance;

    [Header("Stage")]
    public int currentStage = 1;
    public bool IsTransitioning => changingStage;

    [Header("스테이지 클리어 골드")]
    [Tooltip("첫 스테이지를 클리어했을 때 지급하는 보너스 골드입니다.")]
    [Min(0f)] public float baseStageClearGold = 100f;
    [Tooltip("스테이지가 1 오를 때마다 클리어 보너스에 적용할 성장률입니다.")]
    [Min(1f)] public float stageClearGoldGrowth = 1.15f;

    [Header("스테이지 클리어 경험치")]
    [Tooltip("첫 스테이지를 클리어했을 때 지급하는 보너스 경험치입니다.")]
    [Min(0f)] public float baseStageClearExp = 300f;
    [Tooltip("스테이지가 1 오를 때마다 클리어 경험치에 적용할 성장률입니다.")]
    [Min(1f)] public float stageClearExpGrowth = 1.15f;

    [Header("Enemy")]
    public EnemySpawner enemySpawner;

    [Header("Fade")]
    public Image fadeImage;
    public float fadeSpeed = 2f;

    [Header("UI")]
    [SerializeField] TMP_Text stageText;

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

        FindOrCreateStageText();
    }

    void Start()
    {
        RefreshStageText();

        if (enemySpawner == null)
        {
            Debug.LogError("[StageManager] EnemySpawner가 연결되지 않았습니다.");
            return;
        }

        enemySpawner.SpawnEnemy();
    }

    public void StageClear()
    {
        if (changingStage) return;

        StartCoroutine(StageRoutine());
    }

    // Use the restart path so teleporting never grants a clear reward.
    public bool DevelopmentJumpToStage(int stage)
    {
        if (!(Application.isEditor || Debug.isDebugBuild) || changingStage || stage < 1 ||
            enemySpawner == null || playerController == null ||
            playerController.currentState == PlayerController.PlayerState.Dead) return false;
        // Reject stages whose exponential scaling would overflow float combat values.
        if (stage > 500) return false;
        currentStage = stage;
        RefreshStageText();
        StartCoroutine(RestartRoundRoutine());
        return true;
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

        GiveStageClearGold();
        GiveStageClearExp();

        // 마지막 타격의 모션이 끝날 때까지 이동과 페이드를 모두 기다립니다.
        if (playerController != null)
            playerController.SetMoveEnabled(false);

        while (playerController != null && playerController.IsMotionInProgress)
            yield return null;

        yield return StartCoroutine(Fade(0, 1));

        ResetPlayerPosition();

        currentStage++;
        RefreshStageText();

        enemySpawner.SpawnEnemy();

        yield return StartCoroutine(Fade(1, 0));

        if (playerController != null)
            playerController.SetMoveEnabled(true);

        changingStage = false;
    }

    void GiveStageClearGold()
    {
        PlayerStats stats = playerController != null
            ? playerController.GetComponent<PlayerStats>()
            : FindAnyObjectByType<PlayerStats>();

        if (stats == null) return;

        int stageOffset = Mathf.Max(0, currentStage - 1);
        float baseReward = Mathf.Ceil(baseStageClearGold * Mathf.Pow(stageClearGoldGrowth, stageOffset));
        float earnedGold = stats.AddGold(baseReward);
        Debug.Log($"[스테이지 클리어] Stage {currentStage} 보너스 골드: {earnedGold}");
    }

    void GiveStageClearExp()
    {
        PlayerStats stats = playerController != null
            ? playerController.GetComponent<PlayerStats>()
            : FindAnyObjectByType<PlayerStats>();

        if (stats == null) return;

        int stageOffset = Mathf.Max(0, currentStage - 1);
        float baseReward = Mathf.Ceil(baseStageClearExp * Mathf.Pow(stageClearExpGrowth, stageOffset));
        float earnedExp = stats.AddExp(baseReward);
        Debug.Log($"[스테이지 클리어] Stage {currentStage} 보너스 경험치: {earnedExp}");
    }

    void FindOrCreateStageText()
    {
        if (stageText != null) return;

        Canvas canvas = FindAnyObjectByType<Canvas>();
        Transform topHud = canvas != null ? canvas.transform.Find("UpsideMenuBar") : null;
        if (topHud == null)
        {
            Debug.LogWarning("[StageManager] UpsideMenuBar를 찾을 수 없어 스테이지 UI를 만들 수 없습니다.");
            return;
        }

        Transform existing = topHud.Find("StageText");
        if (existing != null)
        {
            stageText = existing.GetComponent<TMP_Text>();
        }
        else
        {
            GameObject labelObject = new GameObject("StageText", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(topHud, false);

            RectTransform rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(360f, 80f);

            stageText = labelObject.GetComponent<TextMeshProUGUI>();
        }

        ApplyStageTextStyle(topHud);
    }

    void ApplyStageTextStyle(Transform topHud)
    {
        if (stageText == null) return;

        // 기존 상단 골드 텍스트를 기준으로 글꼴과 색상을 맞춘다.
        TMP_Text referenceText = topHud.Find("Gold/Player_Gold")?.GetComponent<TMP_Text>();
        if (referenceText != null)
        {
            stageText.font = referenceText.font;
            stageText.fontSharedMaterial = referenceText.fontSharedMaterial;
            stageText.color = referenceText.color;
            stageText.fontStyle = referenceText.fontStyle;
        }
        else
        {
            stageText.color = new Color(0.12f, 0.10f, 0.08f, 1f);
            KoreanFontApplier.Apply(stageText);
        }

        stageText.fontSize = 40f;
        stageText.alignment = TextAlignmentOptions.Center;
        stageText.raycastTarget = false;
    }

    void RefreshStageText()
    {
        if (stageText == null)
            FindOrCreateStageText();

        if (stageText != null)
            stageText.text = $"Stage {currentStage:000}";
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

        // 시작 지점은 진행 위치(X/Z)만 나타낸다. 리지드바디의 원래 높이를
        // 유지해 재시작 뒤 플레이어가 바닥 아래로 내려가지 않게 한다.
        destination.y = initialPlayerPosition.y;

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
