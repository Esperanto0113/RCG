using UnityEngine;
using System.Collections;

// 역할: 플레이어의 자동 이동과 전투 상태 전환, 공격 루프를 관리합니다.
public class PlayerController : MonoBehaviour
{
    public enum PlayerState
    {
        Moving = 0,
        Fighting = 1,
        Dead = 2,
        Stopping = 3,
        Recovering = 4,
        Paused = 5
    }

    [Header("이동")]
    public float moveSpeed = 1f;
    public int moveDirection = 1;
    [Min(0f)] public float runAfterCombatDelay = 1.5f;

    [Header("전투")]
    public float battleStartDistance = 1.5f;
    public float enemyScanInterval = 0.1f;

    [Header("구형 시험 스킬 (PlayerSkillManager가 없을 때만 사용)")]
    public TripleStrikeSkill tripleStrike = new TripleStrikeSkill();

    [Header("상태")]
    public PlayerState currentState = PlayerState.Moving;

    [Header("디버그")]
    public bool logStateChanges = false;
    public bool logCombatDetails = false;

    Rigidbody rb;
    PlayerStats stats;
    PlayerSkillManager skills;
    GameObject currentEnemy;
    EnemyStats currentEnemyStats;
    EnemyController currentEnemyController;
    EnemyController attackingEnemyController;
    CleanerSpriteAnimator cleanerAnimator;
    Coroutine attackCoroutine;
    Coroutine deathCoroutine;
    float nextEnemyScanTime;
    bool movementEnabled = true;
    float timeWithoutCombat;

    public bool ShouldRun => movementEnabled && currentState == PlayerState.Moving &&
        moveSpeed != 0f && moveDirection != 0 &&
        (cleanerAnimator == null || !cleanerAnimator.IsAttacking) &&
        timeWithoutCombat >= Mathf.Max(0f, runAfterCombatDelay);

    public bool IsMotionInProgress => cleanerAnimator != null &&
        (cleanerAnimator.IsWalking || cleanerAnimator.IsAttacking);

    bool HasLivingEnemy => currentEnemy != null && currentEnemyStats != null &&
        currentEnemyStats.isActiveAndEnabled && !currentEnemyStats.IsDead && currentEnemyStats.currentHP > 0f;

    public EnemyStats CurrentTarget => currentEnemyStats;

    void Awake() // 초기화
    {
        rb = GetComponent<Rigidbody>();
        stats = GetComponent<PlayerStats>();
        skills = GetComponent<PlayerSkillManager>();
        cleanerAnimator = GetComponent<CleanerSpriteAnimator>();
        if (cleanerAnimator == null)
        {
            cleanerAnimator = gameObject.AddComponent<CleanerSpriteAnimator>();
        }

        rb.constraints = RigidbodyConstraints.FreezeRotation;
        movementEnabled = currentState != PlayerState.Paused && currentState != PlayerState.Dead;
        cleanerAnimator.SetMoving(currentState == PlayerState.Moving);
        LogState("[PlayerController] 초기화 완료");
    }

    void Update()
    {
        // 이동 중에도 충전하지만 일시정지/패배/스테이지 페이드 중에는 멈춥니다.
        if (movementEnabled && currentState != PlayerState.Dead)
        {
            if (currentState == PlayerState.Fighting && HasLivingEnemy)
                QuestManager.Instance?.ReportCombatTime(Time.deltaTime, currentEnemyStats);
            stats.TickPetShield(Time.deltaTime);
            if (skills != null && skills.isActiveAndEnabled) skills.Tick(Time.deltaTime);
            else if (skills == null) tripleStrike?.TickCooldown(Time.deltaTime);
        }
        UpdateRunReadiness(Time.deltaTime);
    }

    void UpdateRunReadiness(float deltaTime)
    {
        // Count active non-combat time, not attack cooldowns, pauses or stage fades.
        if (!movementEnabled || currentState == PlayerState.Fighting ||
            currentState == PlayerState.Stopping || currentState == PlayerState.Dead ||
            currentState == PlayerState.Paused ||
            (cleanerAnimator != null && cleanerAnimator.IsAttacking))
        {
            timeWithoutCombat = 0f;
            return;
        }
        timeWithoutCombat = Mathf.Min(Mathf.Max(0f, runAfterCombatDelay),
            timeWithoutCombat + Mathf.Max(0f, deltaTime));
    }

    void FixedUpdate() // 물리 업데이트(이동 정지 죽음(정지))
    {
        if (currentState != PlayerState.Moving)
        {
            StopMove();

            // 물리 이동을 멈춘 다음 걷기 모션이 끝났을 때만 전투를 시작합니다.
            if (currentState == PlayerState.Stopping && !IsMotionInProgress)
                BeginBattle();
            else if (currentState == PlayerState.Recovering && !IsMotionInProgress)
                ResumeAfterMotion();

            return;
        }

        if (!movementEnabled || (cleanerAnimator != null && cleanerAnimator.IsAttacking))
        {
            StopMove();
            currentState = movementEnabled ? PlayerState.Recovering : PlayerState.Paused;
            return;
        }

        // 먼저 적을 감지해야 전투 시작 프레임에 이동 속도가 남지 않습니다.
        CheckEnemyDistance();
        if (currentState == PlayerState.Moving)
        {
            cleanerAnimator?.SetMoving(moveSpeed != 0f && moveDirection != 0);
            AutoMove();
        }
    }

    /* ================= 이동 ================= */

    void AutoMove()
    {
        rb.linearVelocity = new Vector3(
            moveDirection * moveSpeed * (stats != null ? stats.GetMoveSpeedMultiplier() : 1f),
            rb.linearVelocity.y,
            0f
        );
    }

    void StopMove()
    {
        rb.linearVelocity = new Vector3(
            0f,
            rb.linearVelocity.y,
            0f
        );
    }

    /* ================= 전투 감지 ================= */

    void CheckEnemyDistance()
    {
        if (Time.time < nextEnemyScanTime) return;

        nextEnemyScanTime = Time.time + Mathf.Max(0.02f, enemyScanInterval);

        EnemyStats closestEnemy = FindClosestEnemyInBattleRange();
        if (closestEnemy != null)
            EnterBattle(closestEnemy.gameObject);
    }

    EnemyStats FindClosestEnemyInBattleRange()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");

        float closestDistanceSqr = Mathf.Infinity; // 가장 가까운 적을 초기화
        EnemyStats closestEnemy = null;

        foreach (GameObject enemy in enemies) // 저장된 각각의 적을 검사
        {
            if (enemy == null) continue;
            EnemyStats enemyStats = enemy.GetComponent<EnemyStats>();
            if (enemyStats == null || !enemyStats.isActiveAndEnabled || enemyStats.IsDead || enemyStats.currentHP <= 0f) continue;

            float distanceSqr = (transform.position - enemy.transform.position).sqrMagnitude; // 거리 계산
            if (distanceSqr < closestDistanceSqr) // 적 갱신 후 저장
            {
                closestDistanceSqr = distanceSqr;
                closestEnemy = enemyStats;
            }
        }

        float battleStartDistanceSqr = battleStartDistance * battleStartDistance;
        return closestDistanceSqr <= battleStartDistanceSqr ? closestEnemy : null;
    }

    void SetBattleTarget(EnemyStats enemy)
    {
        if (currentEnemyController != null) currentEnemyController.StopAttack();
        attackingEnemyController = null;
        currentEnemyStats = enemy;
        currentEnemy = enemy != null ? enemy.gameObject : null;
        currentEnemyController = enemy != null ? enemy.GetComponent<EnemyController>() : null;
    }

    bool TryAcquireBattleTarget()
    {
        if (HasLivingEnemy && (transform.position - currentEnemy.transform.position).sqrMagnitude <=
            battleStartDistance * battleStartDistance)
            return true;

        SetBattleTarget(FindClosestEnemyInBattleRange());
        return HasLivingEnemy;
    }

    /* ================= 전투 ================= */

    void EnterBattle(GameObject enemy) // 전투 시작
    {
        // 전투 대상 컴포넌트를 캐싱해 공격 루프에서 반복 GetComponent를 피합니다.
        if (enemy == null || currentState != PlayerState.Moving || !movementEnabled) return;

        currentState = PlayerState.Stopping;
        timeWithoutCombat = 0f;
        SetBattleTarget(enemy.GetComponent<EnemyStats>());
        StopMove();
        cleanerAnimator?.FinishWalkingCycle();
    }

    void BeginBattle()
    {
        if (!movementEnabled || !TryAcquireBattleTarget())
        {
            ExitBattle();
            return;
        }

        StopMove();
        currentState = PlayerState.Fighting;
        cleanerAnimator?.SetMoving(false);
        LogState("[전투 시작]");

        StopAttackRoutine();
        attackCoroutine = StartCoroutine(AttackRoutine()); // 공격 루프 실행
    }

    IEnumerator AttackRoutine() // 공격 루프
    {
        // StartCoroutine가 핸들을 저장하기 전에 즉사/전투 종료가 발생하지 않게 합니다.
        yield return null;
        while (currentState == PlayerState.Fighting && movementEnabled)
        {
            if (IsMotionInProgress)
            {
                yield return null;
                continue;
            }

            // 사망한 적의 콜백에 의존하지 않고, 모션 종료 후 주 대상을 다시 고릅니다.
            if (!TryAcquireBattleTarget())
            {
                attackCoroutine = null;
                ExitBattle();
                yield break;
            }

            // 준비된 스킬을 먼저 고릅니다. 스킬은 자체 프레임 시간이 행동 간격입니다.
            bool castSkill = skills != null && skills.TryCast(currentEnemyStats, moveDirection);
            float nextAttackTime = Time.time;
            if (!castSkill)
            {
                float attackSpeed = stats.GetFinalAttackSpeed();
                float attackInterval = 1f / Mathf.Max(attackSpeed, 0.01f);
                nextAttackTime += attackInterval;
                var target = currentEnemyStats;
                System.Action impact = () =>
                {
                    if (currentState != PlayerState.Fighting || !movementEnabled || stats.currentHP <= 0 ||
                        target == null || target.IsDead) return;
                    int hitCount = skills == null && tripleStrike != null
                        ? tripleStrike.TryAttack(stats, target, moveDirection) : 0;
                    if (hitCount == 0) target.TakePlayerDamage(stats, stats.RollAttackDamage(), stats.GetFinalArmorIgnoreRate());
                };
                if (cleanerAnimator != null) cleanerAnimator.PlayBasicAttack(attackInterval, impact);
                else impact();
            }

            // 치명타로 즉시 전투가 끝났다면 죽은 적의 공격 루프를 시작하지 않습니다.
            if (attackingEnemyController != currentEnemyController &&
                currentState == PlayerState.Fighting && HasLivingEnemy)
            {
                attackingEnemyController = currentEnemyController;
                currentEnemyController?.StartAttack(stats);
            }

            // 스킬은 마지막 프레임까지, 평타는 공격 간격과 모션 모두 끝나야 다음 행동을 허용합니다.
            do
            {
                yield return null;
                // 외부 시전이 긴 평타를 스킬로 대체한 경우 평타의 남은 대기도 버립니다.
                if (cleanerAnimator != null && cleanerAnimator.IsPlayingSkill)
                    nextAttackTime = Time.time;
            }
            while (currentState == PlayerState.Fighting && movementEnabled &&
                (Time.time < nextAttackTime || IsMotionInProgress));
        }

        attackCoroutine = null;
    }

    public void ExitBattle() // 전투 종료
    {
        if (currentState == PlayerState.Dead) return;

        timeWithoutCombat = 0f;

        StopAttackRoutine();
        SetBattleTarget(null);
        // 전투가 외부에서 종료되더라도 남은 공격 모션은 제자리에서 마무리합니다.
        currentState = movementEnabled ? PlayerState.Recovering : PlayerState.Paused;
        StopMove();
        cleanerAnimator?.FinishWalkingCycle();

        LogState("[전투 종료]");
    }

    void ResumeAfterMotion()
    {
        if (!movementEnabled)
        {
            currentState = PlayerState.Paused;
            return;
        }

        if (TryAcquireBattleTarget())
        {
            currentState = PlayerState.Stopping;
            timeWithoutCombat = 0f;
            cleanerAnimator?.FinishWalkingCycle();
            return;
        }

        currentState = PlayerState.Moving;
        nextEnemyScanTime = 0f;
        cleanerAnimator?.SetMoving(moveSpeed != 0f && moveDirection != 0);
        AutoMove();
    }

    void StopAttackRoutine()
    {
        if (attackCoroutine == null) return;

        StopCoroutine(attackCoroutine);
        attackCoroutine = null;
    }

    public void OnDeath()
    {
        if (currentState == PlayerState.Dead) return;

        StopAttackRoutine();

        if (currentEnemyController != null) currentEnemyController.StopAttack();

        currentState = PlayerState.Dead;
        timeWithoutCombat = 0f;
        skills?.ClearEffects();
        movementEnabled = false;
        attackingEnemyController = null;
        currentEnemy = null;
        currentEnemyStats = null;
        currentEnemyController = null;

        StopMove();
        cleanerAnimator?.SetMoving(false);
        LogState("[PlayerController] 플레이어 사망");

        deathCoroutine = StartCoroutine(DefeatRoutine());
    }

    IEnumerator DefeatRoutine()
    {
        float defeatDuration = cleanerAnimator != null ? cleanerAnimator.PlayDefeat() : 0f;
        if (defeatDuration > 0f)
        {
            yield return new WaitForSeconds(defeatDuration);
        }

        if (currentState != PlayerState.Dead)
        {
            deathCoroutine = null;
            yield break;
        }

        deathCoroutine = null;

        // 패배 모션이 끝난 뒤 페이드와 위치 초기화, 적 재스폰을 시작한다.
        if (StageManager.Instance != null)
            StageManager.Instance.RestartCurrentRound();
        else
            Debug.LogError("[PlayerController] StageManager를 찾을 수 없어 라운드를 재시작할 수 없습니다.");
    }

    public void RestoreAfterRoundRestart()
    {
        timeWithoutCombat = 0f;
        currentState = PlayerState.Paused; // 페이드가 끝날 때까지 이동은 계속 막는다.
        movementEnabled = false;
        deathCoroutine = null;
        tripleStrike?.ResetCooldown();
        skills?.ResetCombat();
        cleanerAnimator?.ResetAfterDefeat();
        cleanerAnimator?.SetMoving(false);

        if (stats != null)
        {
            stats.currentHP = stats.GetFinalMaxHP();

        }
    }

    void LogState(string message)
    {
        if (logStateChanges)
            Debug.Log(message);
    }

    void LogCombat(string message)
    {
        if (logCombatDetails)
            Debug.Log(message);
    }

    public void SetMoveEnabled(bool enable)
    {
        if (currentState == PlayerState.Dead) return;

        movementEnabled = enable;
        if (!enable) timeWithoutCombat = 0f;
        StopMove();

        if (!enable)
        {
            currentState = PlayerState.Paused;
            StopAttackRoutine();
            if (currentEnemyController != null) currentEnemyController.StopAttack();
            attackingEnemyController = null;
            cleanerAnimator?.SetMoving(false);
        }
        else if (currentState != PlayerState.Fighting && currentState != PlayerState.Stopping)
        {
            // 스테이지 페이드가 끝나도 아직 공격 중이면 먼저 모션을 마무리합니다.
            currentState = PlayerState.Recovering;
        }
    }
}
