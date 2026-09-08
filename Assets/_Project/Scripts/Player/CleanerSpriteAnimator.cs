using UnityEngine;

// Cleaner의 east 정지, 걷기, 기본 공격, 패배 PNG 프레임을 플레이어 상태에 맞춰 재생합니다.
[DisallowMultipleComponent]
public sealed class CleanerSpriteAnimator : MonoBehaviour
{
    const string IdleResourcePath = "Characters/Cleaner/east";
    const string WalkingResourceRoot = "Characters/Cleaner/walking";
    const string AttackResourceRoot = "Characters/Cleaner/basicAttack";
    const string DefeatResourceRoot = "Characters/Cleaner/lose";
    const string VisualObjectName = "CleanerVisual";
    const int WalkingFrameCount = 4;
    const int AttackFrameCount = 9;
    const int DefeatFrameCount = 9;

    [Header("프레임 재생")]
    [SerializeField, Min(1f)] float walkingFramesPerSecond = 8f;
    [SerializeField, Min(1f)] float defeatFramesPerSecond = 10f;
    [SerializeField] int sortingOrder = 10;

    SpriteRenderer spriteRenderer;
    Sprite idleSprite;
    Sprite[] walkingFrames;
    Sprite[] attackFrames;
    Sprite[] defeatFrames;

    bool initialized;
    bool loadErrorLogged;
    bool wantsToMove;
    bool isAttacking;
    bool isDefeated;
    bool defeatPlaybackComplete;
    int frameIndex;
    float frameTimer;
    float attackFrameDuration;

    void Awake()
    {
        EnsureInitialized();
    }

    void Update()
    {
        if (!EnsureInitialized())
        {
            return;
        }

        if (isDefeated)
        {
            UpdateDefeatAnimation();
        }
        else if (isAttacking)
        {
            UpdateAttackAnimation();
        }
        else if (wantsToMove)
        {
            UpdateWalkingAnimation();
        }
        else
        {
            ShowIdleFrame();
        }
    }

    public void SetMoving(bool moving)
    {
        bool changed = wantsToMove != moving;
        wantsToMove = moving;

        if (!EnsureInitialized() || isDefeated || isAttacking || !changed)
        {
            return;
        }

        ResetFrameClock();
        spriteRenderer.sprite = wantsToMove ? walkingFrames[0] : idleSprite;
    }

    public void PlayBasicAttack(float attackCycleDuration)
    {
        if (!EnsureInitialized() || isDefeated)
        {
            return;
        }

        isAttacking = true;
        ResetFrameClock();
        attackFrameDuration = Mathf.Max(attackCycleDuration / attackFrames.Length, 1f / 120f);
        spriteRenderer.sprite = attackFrames[0];
    }

    // 패배 모션을 시작하고 전체 재생 시간을 반환합니다. 마지막 프레임은 복구 전까지 유지합니다.
    public float PlayDefeat()
    {
        if (!EnsureInitialized())
        {
            return 0f;
        }

        wantsToMove = false;
        isAttacking = false;
        isDefeated = true;
        defeatPlaybackComplete = false;
        ResetFrameClock();
        spriteRenderer.sprite = defeatFrames[0];

        return defeatFrames.Length / Mathf.Max(1f, defeatFramesPerSecond);
    }

    public void ResetAfterDefeat()
    {
        isDefeated = false;
        defeatPlaybackComplete = false;
        isAttacking = false;
        wantsToMove = false;
        ResetFrameClock();

        if (EnsureInitialized())
        {
            spriteRenderer.sprite = idleSprite;
        }
    }

    void UpdateWalkingAnimation()
    {
        float frameDuration = 1f / Mathf.Max(1f, walkingFramesPerSecond);
        frameTimer += Time.deltaTime;

        while (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            frameIndex = (frameIndex + 1) % walkingFrames.Length;
            spriteRenderer.sprite = walkingFrames[frameIndex];
        }
    }

    void UpdateAttackAnimation()
    {
        frameTimer += Time.deltaTime;

        while (frameTimer >= attackFrameDuration)
        {
            frameTimer -= attackFrameDuration;
            frameIndex++;

            if (frameIndex >= attackFrames.Length)
            {
                isAttacking = false;
                ResetFrameClock();
                spriteRenderer.sprite = wantsToMove ? walkingFrames[0] : idleSprite;
                return;
            }

            spriteRenderer.sprite = attackFrames[frameIndex];
        }
    }

    void UpdateDefeatAnimation()
    {
        if (defeatPlaybackComplete)
        {
            return;
        }

        float frameDuration = 1f / Mathf.Max(1f, defeatFramesPerSecond);
        frameTimer += Time.deltaTime;

        while (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;

            if (frameIndex >= defeatFrames.Length - 1)
            {
                defeatPlaybackComplete = true;
                frameTimer = 0f;
                return;
            }

            frameIndex++;
            spriteRenderer.sprite = defeatFrames[frameIndex];
        }
    }

    void ShowIdleFrame()
    {
        if (spriteRenderer.sprite != idleSprite)
        {
            spriteRenderer.sprite = idleSprite;
        }
    }

    void ResetFrameClock()
    {
        frameIndex = 0;
        frameTimer = 0f;
    }

    bool EnsureInitialized()
    {
        if (initialized)
        {
            return true;
        }

        idleSprite = Resources.Load<Sprite>(IdleResourcePath);
        walkingFrames = LoadFrames(WalkingResourceRoot, WalkingFrameCount);
        attackFrames = LoadFrames(AttackResourceRoot, AttackFrameCount);
        defeatFrames = LoadFrames(DefeatResourceRoot, DefeatFrameCount);

        if (idleSprite == null || walkingFrames == null || attackFrames == null || defeatFrames == null)
        {
            if (!loadErrorLogged)
            {
                Debug.LogError(
                    "[CleanerSpriteAnimator] Cleaner 스프라이트를 불러오지 못했습니다. " +
                    "Assets/_Project/Resources/Characters/Cleaner 경로와 Sprite 임포트 설정을 확인하세요.",
                    this
                );
                loadErrorLogged = true;
            }

            return false;
        }

        Transform visualTransform = transform.Find(VisualObjectName);
        if (visualTransform == null)
        {
            GameObject visualObject = new GameObject(VisualObjectName);
            visualTransform = visualObject.transform;
            visualTransform.SetParent(transform, false);
        }

        visualTransform.localPosition = Vector3.zero;
        visualTransform.localScale = Vector3.one;
        visualTransform.rotation = Quaternion.identity;

        spriteRenderer = visualTransform.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = visualTransform.gameObject.AddComponent<SpriteRenderer>();
        }

        spriteRenderer.flipX = false;
        spriteRenderer.sortingOrder = sortingOrder;
        spriteRenderer.sprite = idleSprite;

        MeshRenderer legacyRenderer = GetComponent<MeshRenderer>();
        if (legacyRenderer != null)
        {
            legacyRenderer.enabled = false;
        }

        initialized = true;
        return true;
    }

    static Sprite[] LoadFrames(string resourceRoot, int frameCount)
    {
        Sprite[] frames = new Sprite[frameCount];
        for (int i = 0; i < frameCount; i++)
        {
            frames[i] = Resources.Load<Sprite>($"{resourceRoot}/frame_{i:000}");
            if (frames[i] == null)
            {
                return null;
            }
        }

        return frames;
    }
}
