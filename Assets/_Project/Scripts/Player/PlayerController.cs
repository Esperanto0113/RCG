using UnityEngine;
using System.Collections;

// 역할: 플레이어의 자동 이동과 전투 상태 전환, 공격 루프를 관리합니다.
public class PlayerController : MonoBehaviour
{
    public enum PlayerState
    {
        Moving,
        Fighting,
        Dead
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
        cleanerAnimator.SetMoving(currentState == PlayerState.Moving);
        LogState("[PlayerController] 초기화 완료");
    }

    void FixedUpdate() // 물리 업데이트(이동 정지 죽음(정지))
    {
        // 상태에 따라 자동 이동하거나 전투 중 정지합니다.
        if (currentState == PlayerState.Dead)
        {
            StopMove();
            cleanerAnimator?.SetMoving(false);
            return;
        }

        if (currentState == PlayerState.Moving)
        {
            AutoMove();
            cleanerAnimator?.SetMoving(true);
            CheckEnemyDistance();
        }
        else
        {
            StopMove();
            cleanerAnimator?.SetMoving(false);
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
        if (enemy == null || currentState == PlayerState.Dead) return;

        currentState = PlayerState.Fighting; // 플레이어 전투 상태로 변경
        currentEnemy = enemy; // 전투 대상 저장
        currentEnemyStats = enemy.GetComponent<EnemyStats>();
        currentEnemyController = enemy.GetComponent<EnemyController>();
        cleanerAnimator?.SetMoving(false);

        LogState("[전투 시작]");

        attackCoroutine = StartCoroutine(AttackRoutine()); // 공격 루프 실행

        currentEnemyController?.StartAttack(stats); // 적 공격 시작
    }


    IEnumerator AttackRoutine() // 공격 루프
    {
        while (currentState == PlayerState.Fighting) // 전투 중이면 계속 실행
        {
            if (currentEnemy == null || currentEnemyStats == null) // 적이 죽으면 null이기에 전투 종료
            {
                ExitBattle();
                yield break;
            }

            float attackSpeed = stats.GetFinalAttackSpeed(); // 공속 계산(초당 몇번 공격하는지)
            float attackInterval = 1f / Mathf.Max(attackSpeed, 0.01f); // 1번 공격하는데 얼마나 걸리는지

            cleanerAnimator?.PlayBasicAttack(attackInterval);

            float damage = stats.RollAttackDamage(); // 치명타 확률이 적용된 데미지 불러오기

            LogCombat($"[공격] ATK:{damage} | 공속:{attackSpeed} | 간격:{attackInterval}s");

            currentEnemyStats.TakeDamage(damage, stats.GetFinalArmorIgnoreRate()); // 데미지 적용 시스템에게 전달

            yield return new WaitForSeconds(attackInterval); // 공격 딜레이
        }
    }

    public void ExitBattle() // 전투 종료
    {
        if (currentState == PlayerState.Dead) return;

        if (attackCoroutine != null) // 공격 루프 중단
            StopCoroutine(attackCoroutine);

        currentEnemyController?.StopAttack(); // 적 공격 중단

        currentEnemy = null;
        currentEnemyStats = null;
        currentEnemyController = null;
        currentState = PlayerState.Moving;
        cleanerAnimator?.SetMoving(true);

        LogState("[전투 종료]");

        uiManager?.RefreshStatsUI();
    }


    public void OnDeath()
    {
        if (currentState == PlayerState.Dead) return;

        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }

        currentEnemyController?.StopAttack();

        currentState = PlayerState.Dead;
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
        currentState = PlayerState.Fighting; // 페이드가 끝날 때까지 이동은 계속 막는다.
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
        if (enable)
        {
            if (currentState == PlayerState.Dead) return;

            currentState = PlayerState.Moving;
            cleanerAnimator?.SetMoving(true);
        }
        else
        {
            if (currentState != PlayerState.Dead)
                currentState = PlayerState.Fighting; // 이동만 막는 용도

            cleanerAnimator?.SetMoving(false);
        }
    }
}
