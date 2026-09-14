using UnityEngine;

// 우선도: 패배 > 스킬 > 기본 공격 > 걷기 > 대기. 공격 완료 상태에는 스킬도 포함합니다.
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
    SkillMotionData activeSkillMotion;
    System.Action<int> skillImpact;
    int skillDirection = 1;

    bool initialized;
    bool loadErrorLogged;
    bool wantsToMove;
    bool isWalking;
    bool isAttacking;
    bool isDefeated;
    bool defeatPlaybackComplete;
    int frameIndex;
    float frameTimer;
    float attackFrameDuration;

    public bool IsWalking => isWalking;
    public bool IsPlayingSkill => activeSkillMotion != null;
    public bool IsAttacking => isAttacking || IsPlayingSkill;
    public SkillMotionData ActiveSkillMotion => activeSkillMotion;
    public float SkillTimeRemaining
    {
        get
        {
            if (!IsPlayingSkill) return 0f;
            float remaining = -frameTimer;
            for (int i = frameIndex; i < activeSkillMotion.frameDurations.Length; i++)
                remaining += activeSkillMotion.frameDurations[i];
            return Mathf.Max(0f, remaining);
        }
    }
    public int AttackSequence { get; private set; }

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
        else if (IsPlayingSkill)
        {
            UpdateSkillAnimation(Time.deltaTime);
        }
        else if (isAttacking)
        {
            UpdateAttackAnimation();
        }
        else if (isWalking)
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
        if (!EnsureInitialized() || isDefeated || IsAttacking)
        {
            return;
        }

        wantsToMove = moving;
        if (isWalking == moving) return;

        isWalking = moving;
        ResetFrameClock();
        spriteRenderer.sprite = isWalking ? walkingFrames[0] : idleSprite;
    }

    // 새 걷기 주기는 시작하지 않고 현재 주기의 마지막 프레임까지 재생합니다.
    public void FinishWalkingCycle()
    {
        wantsToMove = false;
    }

    public void PlayBasicAttack(float attackCycleDuration)
    {
        if (!isActiveAndEnabled || !EnsureInitialized() || isDefeated || isWalking || IsAttacking)
        {
            return;
        }

        wantsToMove = false;
        isAttacking = true;
        AttackSequence++;
        ResetFrameClock();
        attackFrameDuration = Mathf.Max(attackCycleDuration / attackFrames.Length, 1f / 120f);
        spriteRenderer.sprite = attackFrames[0];
    }

    public bool TryPlaySkill(SkillMotionData motion, int direction = 1, System.Action<int> onImpact = null)
    {
        if (!isActiveAndEnabled || !EnsureInitialized() || isDefeated || IsPlayingSkill ||
            motion == null || !motion.IsValid) return false;

        // 기본 공격을 스킬로 대체할 때 같은 행동 번호를 유지합니다.
        // 그 기본 공격에 죽은 적도 우선 재생된 스킬이 끝날 때까지 남아 있습니다.
        if (!isAttacking) AttackSequence++;
        wantsToMove = isWalking = isAttacking = false;
        activeSkillMotion = motion;
        skillDirection = direction < 0 ? -1 : 1;
        skillImpact = onImpact;
        ResetFrameClock();
        ShowSkillFrame();
        return true;
    }

    public void CancelSkill()
    {
        if (!IsPlayingSkill) return;
        activeSkillMotion = null;
        skillImpact = null;
        ResetSkillPose();
        ResetFrameClock();
        if (spriteRenderer != null) spriteRenderer.sprite = idleSprite;
    }

    void UpdateSkillAnimation(float deltaTime)
    {
        if (!IsPlayingSkill) return;
        var controller = GetComponent<PlayerController>();
        if (controller != null && controller.currentState == PlayerController.PlayerState.Paused) return;
        frameTimer += deltaTime;
        while (frameTimer >= activeSkillMotion.frameDurations[frameIndex])
        {
            frameTimer -= activeSkillMotion.frameDurations[frameIndex];
            frameIndex++;
            if (frameIndex >= activeSkillMotion.frames.Length)
            {
                // 마지막 프레임의 유지 시간까지 끝난 뒤 행동 잠금을 해제합니다.
                CancelSkill();
                return;
            }
            ShowSkillFrame();
            if (!IsPlayingSkill) return;
        }
    }

    void ShowSkillFrame()
    {
        var motion = activeSkillMotion;
        spriteRenderer.sprite = motion.frames[frameIndex];
        spriteRenderer.flipX = skillDirection < 0;
        Vector2 offset = motion.offsets != null && motion.offsets.Length > 0 ? motion.offsets[frameIndex] : Vector2.zero;
        spriteRenderer.transform.localPosition = new Vector3(offset.x * skillDirection, offset.y, 0);
        float angle = motion.rotations != null && motion.rotations.Length > 0 ? motion.rotations[frameIndex] : 0;
        spriteRenderer.transform.localRotation = Quaternion.Euler(0, 0, angle * skillDirection);
        if (motion.impactFrames != null && motion.impactFrames.Length > 0)
        {
            for (int i = 0; i < motion.impactFrames.Length; i++)
                if (motion.impactFrames[i] == frameIndex) skillImpact?.Invoke(i);
        }
        else if (frameIndex == 0) skillImpact?.Invoke(0);
    }

    void ResetSkillPose()
    {
        if (spriteRenderer == null) return;
        spriteRenderer.transform.localPosition = Vector3.zero;
        spriteRenderer.transform.localRotation = Quaternion.identity;
        spriteRenderer.flipX = false;
    }

    void OnDisable()
    {
        skillImpact = null;
        ResetSkillPose();
        activeSkillMotion = null;
        isAttacking = isWalking = wantsToMove = false;
        ResetFrameClock();
    }

    // 패배 모션을 시작하고 전체 재생 시간을 반환합니다. 마지막 프레임은 복구 전까지 유지합니다.
    public float PlayDefeat()
    {
        skillImpact = null;
        ResetSkillPose();
        if (!EnsureInitialized())
        {
            return 0f;
        }

        wantsToMove = false;
        isWalking = false;
        isAttacking = false;
        activeSkillMotion = null;
        isDefeated = true;
        defeatPlaybackComplete = false;
        ResetFrameClock();
        spriteRenderer.sprite = defeatFrames[0];

        return defeatFrames.Length / Mathf.Max(1f, defeatFramesPerSecond);
    }

    public void ResetAfterDefeat()
    {
        skillImpact = null;
        ResetSkillPose();
        isDefeated = false;
        defeatPlaybackComplete = false;
        isAttacking = false;
        activeSkillMotion = null;
        wantsToMove = false;
        isWalking = false;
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
            frameIndex++;
            if (frameIndex >= walkingFrames.Length)
            {
                if (!wantsToMove)
                {
                    isWalking = false;
                    ResetFrameClock();
                    spriteRenderer.sprite = idleSprite;
                    return;
                }

                frameIndex = 0;
            }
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
                // 이동 재개는 컨트롤러가 물리 상태와 함께 결정합니다.
                spriteRenderer.sprite = idleSprite;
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
