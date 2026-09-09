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

    public UIManager uiManager;

    [Header("이동")]
    public float moveSpeed = 1f;
    public int moveDirection = 1;

    [Header("전투")]
    public float battleStartDistance = 1.5f;
    public float enemyScanInterval = 0.1f;

    [Header("상태")]
    public PlayerState currentState = PlayerState.Moving;

    [Header("디버그")]
    public bool logStateChanges = false;
    public bool logCombatDetails = false;

    Rigidbody rb;
    PlayerStats stats;
    GameObject currentEnemy;
    EnemyStats currentEnemyStats;
    EnemyController currentEnemyController;
    CleanerSpriteAnimator cleanerAnimator;
    Coroutine attackCoroutine;
    Coroutine deathCoroutine;
    float nextEnemyScanTime;
    bool movementEnabled = true;

    public bool IsMotionInProgress => cleanerAnimator != null &&
        (cleanerAnimator.IsWalking || cleanerAnimator.IsAttacking);

    bool HasLivingEnemy => currentEnemy != null && currentEnemyStats != null &&
        currentEnemyStats.currentHP > 0f;

    void Awake() // 초기화
    {
        rb = GetComponent<Rigidbody>();
        stats = GetComponent<PlayerStats>();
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
            moveDirection * moveSpeed,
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
        if (currentEnemy != null) return;
        if (Time.time < nextEnemyScanTime) return;

        nextEnemyScanTime = Time.time + Mathf.Max(0.02f, enemyScanInterval);

        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy"); // 씬의 적 을 모두 배열에 저장

        float closestDistanceSqr = Mathf.Infinity; // 가장 가까운 적을 초기화
        GameObject closestEnemy = null;

        foreach (GameObject enemy in enemies) // 저장된 각각의 적을 검사
        {
            if (enemy == null) continue;
            EnemyStats enemyStats = enemy.GetComponent<EnemyStats>();
            if (enemyStats == null || enemyStats.currentHP <= 0f) continue;

            float distanceSqr = (transform.position - enemy.transform.position).sqrMagnitude; // 거리 계산
            if (distanceSqr < closestDistanceSqr) // 적 갱신 후 저장
            {
                closestDistanceSqr = distanceSqr;
                closestEnemy = enemy;
            }
        }

        float battleStartDistanceSqr = battleStartDistance * battleStartDistance;
        if (closestEnemy != null && closestDistanceSqr <= battleStartDistanceSqr) // 가장 가까운 적이 거리내로 들어오면 전투 시작
        {
            EnterBattle(closestEnemy);
        }
    }

    /* ================= 전투 ================= */

    void EnterBattle(GameObject enemy) // 전투 시작
    {
        // 전투 대상 컴포넌트를 캐싱해 공격 루프에서 반복 GetComponent를 피합니다.
        if (enemy == null || currentState != PlayerState.Moving || !movementEnabled) return;

        currentState = PlayerState.Stopping;
        currentEnemy = enemy; // 전투 대상 저장
        currentEnemyStats = enemy.GetComponent<EnemyStats>();
        currentEnemyController = enemy.GetComponent<EnemyController>();
        StopMove();
        cleanerAnimator?.FinishWalkingCycle();
    }

    void BeginBattle()
    {
        if (!movementEnabled || !HasLivingEnemy)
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
        bool enemyAttackStarted = false;
        while (currentState == PlayerState.Fighting && movementEnabled)
        {
            if (!HasLivingEnemy)
            {
                ExitBattle();
                break;
            }

            if (IsMotionInProgress)
            {
                yield return null;
                continue;
            }

            float attackSpeed = stats.GetFinalAttackSpeed(); // 공속 계산(초당 몇번 공격하는지)
            float attackInterval = 1f / Mathf.Max(attackSpeed, 0.01f); // 1번 공격하는데 얼마나 걸리는지
            float nextAttackTime = Time.time + attackInterval;

            cleanerAnimator?.PlayBasicAttack(attackInterval);

            float damage = stats.RollAttackDamage(); // 치명타 확률이 적용된 데미지 불러오기

            LogCombat($"[공격] ATK:{damage} | 공속:{attackSpeed} | 간격:{attackInterval}s");

            currentEnemyStats.TakeDamage(damage, stats.GetFinalArmorIgnoreRate()); // 데미지 적용 시스템에게 전달

            // 치명타로 즉시 전투가 끝났다면 죽은 적의 공격 루프를 시작하지 않습니다.
            if (!enemyAttackStarted && currentState == PlayerState.Fighting && HasLivingEnemy)
            {
                enemyAttackStarted = true;
                currentEnemyController?.StartAttack(stats);
            }

            // 공격 간격과 실제 마지막 프레임 재생이 모두 끝나야 다음 공격을 허용합니다.
            do
            {
                yield return null;
            }
            while (currentState == PlayerState.Fighting && movementEnabled &&
                (Time.time < nextAttackTime || IsMotionInProgress));
        }

        attackCoroutine = null;
    }

    public void ExitBattle() // 전투 종료
    {
        if (currentState == PlayerState.Dead) return;

        currentEnemyController?.StopAttack(); // 적 공격 중단

        currentEnemy = null;
        currentEnemyStats = null;
        currentEnemyController = null;
        // 전투가 외부에서 종료되더라도 남은 공격 모션은 제자리에서 마무리합니다.
        currentState = movementEnabled ? PlayerState.Recovering : PlayerState.Paused;
        StopMove();
        cleanerAnimator?.FinishWalkingCycle();

        LogState("[전투 종료]");

        uiManager?.RefreshStatsUI();
    }

    void ResumeAfterMotion()
    {
        if (!movementEnabled)
        {
            currentState = PlayerState.Paused;
            return;
        }

        if (HasLivingEnemy)
        {
            currentState = PlayerState.Stopping;
            cleanerAnimator?.FinishWalkingCycle();
            return;
        }

        currentState = PlayerState.Moving;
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

        currentEnemyController?.StopAttack();

        currentState = PlayerState.Dead;
        movementEnabled = false;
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
        currentState = PlayerState.Paused; // 페이드가 끝날 때까지 이동은 계속 막는다.
        movementEnabled = false;
        deathCoroutine = null;
        cleanerAnimator?.ResetAfterDefeat();
        cleanerAnimator?.SetMoving(false);

        if (stats != null)
        {
            stats.currentHP = stats.GetFinalMaxHP();
            stats.uiManager?.RefreshStatsUI();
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
        StopMove();

        if (!enable)
        {
            currentState = PlayerState.Paused;
            StopAttackRoutine();
            currentEnemyController?.StopAttack();
            cleanerAnimator?.SetMoving(false);
        }
        else if (currentState != PlayerState.Fighting && currentState != PlayerState.Stopping)
        {
            // 스테이지 페이드가 끝나도 아직 공격 중이면 먼저 모션을 마무리합니다.
            currentState = PlayerState.Recovering;
        }
    }
}
