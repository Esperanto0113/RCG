using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class StageManager : MonoBehaviour
{
    public const int WavesPerStage = 5;
    static StageManager instance;
    public static StageManager Instance
    {
        get
        {
            if (instance == null) instance = FindAnyObjectByType<StageManager>();
            return instance;
        }
        set => instance = value;
    }

    [Header("Stage")]
    public int currentStage = 1;
    [field: SerializeField]
    public ChapterProgress Progress { get; private set; } = new ChapterProgress();
    public ChapterDefinition Chapter => ChapterCatalog.Get(Progress.Chapter);
    public EncounterMode Mode => Progress.Mode;
    // Continuous growth across chapters, with a finite logarithmic tail.
    public float ScalingOffset => (float)ChapterProgress.ScalingOffset(Progress.Chapter, Progress.CombatStage);
    public string StageLabel => Progress.Chapter == 0 ? "승급 튜토리얼" :
        Mode == EncounterMode.ChapterBoss ? $"CH.{Progress.Chapter} 보스전" :
        Mode == EncounterMode.Promotion ? $"CH.{Progress.Chapter} 승급전" : $"{Progress.Chapter}-{currentStage:000}";

    public bool Challenge(EncounterMode mode)
    {
        if (!CanChangeEncounter() || !Progress.Challenge(mode)) return false;
        StartCoroutine(RestartRoundRoutine());
        return true;
    }

    public bool FarmStage(int stage)
    {
        if (!CanChangeEncounter() || !Progress.Farm(stage)) return false;
        currentStage = Progress.Stage;
        StartCoroutine(RestartRoundRoutine());
        return true;
    }

    bool CanChangeEncounter()
    {
        if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
        if (playerRb == null && playerController != null) playerRb = playerController.GetComponent<Rigidbody>();
        if (initialPlayerPosition == Vector3.zero && playerRb != null) initialPlayerPosition = playerRb.position;
        return !changingStage && enemySpawner != null && playerController != null &&
            playerController.currentState != PlayerController.PlayerState.Dead;
    }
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

    [Header("Player")]
    public Rigidbody playerRb;
    public Transform playerStartPoint;

    bool changingStage = false;
    [SerializeField, HideInInspector] PlayerController playerController;
    [SerializeField, HideInInspector] Vector3 initialPlayerPosition;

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

        RefreshEncounter();
        enemySpawner.SpawnEnemy();
    }

    public void StageClear()
    {
        if (changingStage) return;

        StartCoroutine(StageRoutine());
    }

    // Developer navigation bypasses unlocks, while normal Challenge/Farm rules remain unchanged.
    public bool DevelopmentJumpToEncounter(int chapter, int stage, EncounterMode mode, out string reason)
    {
        reason = "";
        if (!(Application.isEditor || Debug.isDebugBuild))
        { reason = "개발 환경에서만 사용할 수 있습니다."; return false; }
        var target = ChapterProgress.CreateDevelopmentEncounter(chapter, stage, mode);
        if (target == null)
        { reason = "챕터 0은 튜토리얼 승급전만, 챕터 1~15는 일반전 1~200 또는 보스전·승급전을 선택하세요."; return false; }
        if (!CanChangeEncounter())
        { reason = "전투 준비·전환·사망 복구가 끝난 후 다시 이동하세요."; return false; }
        if (Time.timeScale <= 0)
        { reason = "게임 속도를 1배속 이상으로 설정한 후 이동하세요."; return false; }
        Progress = target;
        currentStage = target.Stage;
        StartCoroutine(RestartRoundRoutine());
        reason = "이동 시작: " + StageLabel + " · 진행 조건 설정, 이동 보상 없음";
        return true;
    }

    public bool DevelopmentRestartEncounter(out string reason)
    {
        if (!(Application.isEditor || Debug.isDebugBuild) || !CanChangeEncounter() || Time.timeScale <= 0)
        { reason = "전투 전환·사망 복구가 끝나고 게임이 재생 중일 때 다시 시작하세요."; return false; }
        StartCoroutine(RestartRoundRoutine());
        reason = "현재 전투를 다시 시작합니다. 진행 상태와 보유 보상은 유지됩니다.";
        return true;
    }

    public bool DevelopmentJumpToStage(int stage) =>
        DevelopmentJumpToEncounter(Mathf.Max(1, Progress.Chapter), stage, EncounterMode.Normal, out _);

    // 플레이어가 쓰러지면 스테이지 번호는 유지한 채 현재 라운드만 처음부터 시작한다.
    public void RestartCurrentRound()
    {
        if (changingStage) return;

        Progress.Retreat();
        StartCoroutine(RestartRoundRoutine());
    }

    void RefreshEncounter()
    {
        currentStage = Progress.Stage;
        var music = GetComponent<ChapterMusicPlayer>();
        if (music == null) music = gameObject.AddComponent<ChapterMusicPlayer>();
        music.ApplyChapter(Progress);
        var background = FindAnyObjectByType<SeamlessBackgroundManager>();
        if (background != null)
        {
            background.ApplyChapter(Progress);
            background.PrepareTilesAroundTarget();
        }
    }

    IEnumerator StageRoutine()
    {
        changingStage = true;

        GiveStageClearGold();
        GiveStageClearExp();
        if (Mode == EncounterMode.Normal)
        {
            var stats = playerController != null ? playerController.GetComponent<PlayerStats>() : FindAnyObjectByType<PlayerStats>();
            if (stats != null)
            {
                var pets = stats.GetComponent<PetManager>() ?? stats.gameObject.AddComponent<PetManager>();
                pets.RewardStage(Progress.Chapter, Progress.Stage);
            }
        }

        // 마지막 타격의 모션이 끝날 때까지 이동과 페이드를 모두 기다립니다.
        if (playerController != null)
            playerController.SetMoveEnabled(false);

        while (playerController != null && playerController.IsMotionInProgress)
            yield return null;

        yield return StartCoroutine(Fade(0, 1));

        ResetPlayerPosition();

        QuestManager.Instance?.ReportStageClear(Progress.Chapter, Progress.CombatStage, Mode == EncounterMode.Normal);
        Progress.Clear();
        RefreshEncounter();
        if (playerController != null) playerController.RestoreAfterRoundRestart();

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

        float stageOffset = ScalingOffset;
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

        float stageOffset = ScalingOffset;
        float baseReward = Mathf.Ceil(baseStageClearExp * Mathf.Pow(stageClearExpGrowth, stageOffset));
        float earnedExp = stats.AddExp(baseReward);
        Debug.Log($"[스테이지 클리어] Stage {currentStage} 보너스 경험치: {earnedExp}");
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
            RefreshEncounter();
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
        {
            enemy.SetActive(false);
            Destroy(enemy);
        }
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
        // Update the rendered target too; Rigidbody interpolation can retain the old Transform this frame.
        playerRb.transform.position = destination;
        Physics.SyncTransforms();
        var camera = Camera.main;
        if (camera != null && camera.TryGetComponent<CameraFollow>(out var follow) && follow.target == playerRb.transform)
            follow.SnapToTarget();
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
