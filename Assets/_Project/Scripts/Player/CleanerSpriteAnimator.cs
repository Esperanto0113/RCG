using UnityEngine;

// 우선도: 패배 > 스킬 > 기본 공격 > 걷기 > 대기. 공격 완료 상태에는 스킬도 포함합니다.
[DisallowMultipleComponent]
public sealed class CleanerSpriteAnimator : MonoBehaviour
{
    const string IdleResourcePath = "Characters/Cleaner/east";
    const string WalkingResourceRoot = "Characters/Cleaner/walking";
    const string DefeatResourceRoot = "Characters/Cleaner/lose";
    const string VisualObjectName = "CleanerVisual";
    const int WalkingFrameCount = 4;
    const int AttackFrameCount = 9;
    public const int BasicAttackImpactFrame = 6;
    System.Action pendingBasicImpact;
    System.Action pendingSkillImpact;
    const int DefeatFrameCount = 9;

    [Header("프레임 재생")]
    [SerializeField, Min(1f)] float walkingFramesPerSecond = 8f;
    [SerializeField, Min(1f)] float runningFramesPerSecond = 12f;
    [SerializeField, Min(1f)] float defeatFramesPerSecond = 10f;
    [SerializeField] int sortingOrder = 10;

    SpriteRenderer spriteRenderer;
    Sprite idleSprite;
    Sprite[] walkingFrames;
    Sprite[] runningFrames;
    Sprite[] movementFrames;
    bool isRunning;
    Sprite[] attackFrames;
    Sprite[] defeatFrames;
    SkillMotionData activeSkillMotion;
    SkillSpriteEffect activeSkillEffect;
    float skillElapsedTime;
    float timedSkillRemaining;
    float timedSkillDuration;
    System.Action timedImpact;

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
    public bool IsRunning => isWalking && isRunning;
    public bool IsPlayingSkill => activeSkillMotion != null || timedSkillRemaining > 0;
    public bool IsAttacking => isAttacking || IsPlayingSkill;
    public SkillMotionData ActiveSkillMotion => activeSkillMotion;
    public SkillSpriteEffect ActiveSkillEffect => activeSkillEffect;
    public float SkillTimeRemaining
    {
        get
        {
            if (timedSkillRemaining > 0) return timedSkillRemaining;
            if (!IsPlayingSkill) return 0f;
            float remaining = -frameTimer;
            for (int i = frameIndex; i < activeSkillMotion.frameDurations.Length; i++)
                remaining += activeSkillMotion.frameDurations[i];
            return Mathf.Max(0f, remaining);
        }
    }
    public int AttackSequence { get; private set; }

    // New skill artwork stays outside Assets. Keep action lock and death sequencing on this clock.
    public bool TryPlayTimedSkill(float duration, System.Action impact)
    {
        if (!isActiveAndEnabled || !EnsureInitialized() || isDefeated || IsPlayingSkill || duration <= 0) return false;
        if (!isAttacking) AttackSequence++;
        pendingBasicImpact = null;
        wantsToMove = isWalking = isAttacking = false;
        timedSkillDuration = timedSkillRemaining = duration;
        timedImpact = impact;
        spriteRenderer.sprite = idleSprite;
        return true;
    }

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
        var controller = GetComponent<PlayerController>();
        bool running = moving && runningFrames != null && controller != null &&
            controller.ShouldRun;
        if (running != isRunning)
        {
            float oldFps = Mathf.Max(1f, isRunning ? runningFramesPerSecond : walkingFramesPerSecond);
            float phase = (frameIndex + frameTimer * oldFps) / movementFrames.Length;
            isRunning = running;
            movementFrames = running ? runningFrames : walkingFrames;
            float position = Mathf.Repeat(phase, 1f) * movementFrames.Length;
            frameIndex = Mathf.FloorToInt(position);
            frameTimer = (position - frameIndex) /
                Mathf.Max(1f, isRunning ? runningFramesPerSecond : walkingFramesPerSecond);
            if (isWalking && moving) spriteRenderer.sprite = movementFrames[frameIndex];
        }
        if (isWalking == moving) return;

        isWalking = moving;
        ResetFrameClock();
        spriteRenderer.sprite = isWalking ? movementFrames[0] : idleSprite;
    }

    // 새 걷기 주기는 시작하지 않고 현재 주기의 마지막 프레임까지 재생합니다.
    public void FinishWalkingCycle()
    {
        wantsToMove = false;
    }

    public void PlayBasicAttack(float attackCycleDuration, System.Action onImpact = null)
    {
        if (!isActiveAndEnabled || !EnsureInitialized() || isDefeated || isWalking || IsAttacking)
        {
            return;
        }

        wantsToMove = false;
        isAttacking = true;
        pendingBasicImpact = onImpact;
        AttackSequence++;
        ResetFrameClock();
        attackFrameDuration = Mathf.Max(attackCycleDuration / attackFrames.Length, 1f / 120f);
        spriteRenderer.sprite = attackFrames[0];
    }

    public bool TryPlaySkill(SkillMotionData motion, SkillEffectData effect = null, Transform effectTarget = null, int direction = 1)
    {
        if (!isActiveAndEnabled || !EnsureInitialized() || isDefeated || IsPlayingSkill ||
            motion == null || !motion.IsValid) return false;

        // 기본 공격을 스킬로 대체할 때 같은 행동 번호를 유지합니다.
        // 그 기본 공격에 죽은 적도 우선 재생된 스킬이 끝날 때까지 남아 있습니다.
        if (!isAttacking) AttackSequence++;
        pendingBasicImpact = null;
        wantsToMove = isWalking = isAttacking = false;
        activeSkillMotion = motion;
        skillElapsedTime = 0f;
        ResetFrameClock();
        spriteRenderer.sprite = motion.frames[0];
        activeSkillEffect = SkillSpriteEffect.Play(effect, transform, effectTarget, direction);
        return true;
    }

    public void BindSkillImpact(System.Action impact)
    {
        pendingSkillImpact = impact;
        DispatchSkillImpact();
    }

    void DispatchSkillImpact()
    {
        if (!IsPlayingSkill || pendingSkillImpact == null) return;
        int impactFrame = activeSkillMotion.impactFrames != null && activeSkillMotion.impactFrames.Length > 0
            ? activeSkillMotion.impactFrames[0] : activeSkillMotion.frames.Length / 2;
        if (frameIndex < impactFrame) return;
        var impact = pendingSkillImpact;
        pendingSkillImpact = null;
        impact();
    }

    public void CancelSkill()
    {
        timedSkillRemaining = 0;
        timedImpact = null;
        ClearSkillEffect();
        if (!IsPlayingSkill) return;
        activeSkillMotion = null;
        skillElapsedTime = 0f;
        ResetFrameClock();
        if (spriteRenderer != null) spriteRenderer.sprite = idleSprite;
    }

    public void ClearSkillEffect()
    {
        timedSkillRemaining = 0;
        timedImpact = null;
        pendingSkillImpact = null;
        if (activeSkillEffect != null) activeSkillEffect.Stop();
        activeSkillEffect = null;
    }

    void UpdateSkillAnimation(float deltaTime)
    {
        if (!IsPlayingSkill) return;
        if (timedSkillRemaining > 0)
        {
            timedSkillRemaining = Mathf.Max(0, timedSkillRemaining - deltaTime);
            if (timedImpact != null && timedSkillRemaining <= timedSkillDuration * .5f)
            { var impact = timedImpact; timedImpact = null; impact(); }
            return;
        }
        skillElapsedTime += deltaTime;
        frameTimer += deltaTime;
        while (frameTimer >= activeSkillMotion.frameDurations[frameIndex])
        {
            frameTimer -= activeSkillMotion.frameDurations[frameIndex];
            frameIndex++;
            DispatchSkillImpact();
            if (!IsPlayingSkill) return;
            if (frameIndex >= activeSkillMotion.frames.Length)
            {
                // 마지막 프레임의 유지 시간까지 끝난 뒤 행동 잠금을 해제합니다.
                CancelSkill();
                return;
            }
            spriteRenderer.sprite = activeSkillMotion.frames[frameIndex];
        }
        if (activeSkillEffect != null) activeSkillEffect.Sample(skillElapsedTime);
    }

    void OnDisable()
    {
        ClearSkillEffect();
        activeSkillMotion = null;
        pendingBasicImpact = null;
        isAttacking = isWalking = wantsToMove = false;
        ResetFrameClock();
    }

    // 패배 모션을 시작하고 전체 재생 시간을 반환합니다. 마지막 프레임은 복구 전까지 유지합니다.
    public float PlayDefeat()
    {
        ClearSkillEffect();
        if (!EnsureInitialized())
        {
            return 0f;
        }

        wantsToMove = false;
        isWalking = false;
        pendingBasicImpact = null;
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
        ClearSkillEffect();
        isDefeated = false;
        defeatPlaybackComplete = false;
        pendingBasicImpact = null;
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
        float frameDuration = 1f / Mathf.Max(1f, isRunning ? runningFramesPerSecond : walkingFramesPerSecond);
        frameTimer += Time.deltaTime;

        while (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            frameIndex++;
            if (frameIndex >= movementFrames.Length)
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
            spriteRenderer.sprite = movementFrames[frameIndex];
        }
    }

    void UpdateAttackAnimation()
    {
        frameTimer += Time.deltaTime;

        while (frameTimer >= attackFrameDuration)
        {
            frameTimer -= attackFrameDuration;
            frameIndex++;

            if (frameIndex >= BasicAttackImpactFrame && pendingBasicImpact != null)
            {
                if (frameIndex < attackFrames.Length) spriteRenderer.sprite = attackFrames[frameIndex];
                var impact = pendingBasicImpact;
                pendingBasicImpact = null;
                impact();
                if (!isAttacking) return;
            }

            if (frameIndex >= attackFrames.Length)
            {
                pendingBasicImpact = null;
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
        defeatFrames = LoadFrames(DefeatResourceRoot, DefeatFrameCount);
        var revisedWalk = LoadFrames("Characters/FormalCleaner/walk", 8);
        runningFrames = LoadFrames("Characters/FormalCleaner/run", 8);
        if (revisedWalk != null && runningFrames != null)
        {
            walkingFrames = revisedWalk;
            idleSprite = revisedWalk[0];
            defeatFrames = new Sprite[DefeatFrameCount];
            // Only locomotion is approved for import. Do not switch to the previous character in combat.
            for (int i = 0; i < defeatFrames.Length; i++) defeatFrames[i] = idleSprite;
        }
        // Keep attack timing and hit callbacks without loading unused attack artwork.
        attackFrames = new Sprite[AttackFrameCount];
        for (int i = 0; i < attackFrames.Length; i++) attackFrames[i] = idleSprite;
        movementFrames = walkingFrames;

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
