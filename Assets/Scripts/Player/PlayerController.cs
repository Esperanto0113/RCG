using UnityEngine;
using System.Collections;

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
    public float moveSpeed = 2f;
    public int moveDirection = 1;

    [Header("전투")]
    public float battleStartDistance = 2f;

    [Header("상태")]
    public PlayerState currentState = PlayerState.Moving;

    Rigidbody rb;
    PlayerStats stats;
    GameObject currentEnemy;
    Coroutine attackCoroutine;

    void Awake() // 초기화
    {
        rb = GetComponent<Rigidbody>();
        stats = GetComponent<PlayerStats>();

        rb.constraints = RigidbodyConstraints.FreezeRotation;
        Debug.Log("[PlayerController] 초기화 완료");
    }

    void FixedUpdate() // 물리 업데이트(이동 정지 죽음(정지))
    {
        if (currentState == PlayerState.Dead)
        {
            StopMove();
            return;
        }

        if (currentState == PlayerState.Moving)
        {
            AutoMove();
            CheckEnemyDistance();
        }
        else
        {
            StopMove();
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

        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy"); // 씬의 적 을 모두 배열에 저장

        float closestDistance = Mathf.Infinity; // 가장 가까운 적을 초기화
        GameObject closestEnemy = null;

        foreach (GameObject enemy in enemies) // 저장된 각각의 적을 검사
        {
            float distance = Vector3.Distance(transform.position, enemy.transform.position); // 거리 계산
            if (distance < closestDistance) // 적 갱신 후 저장
            {
                closestDistance = distance;
                closestEnemy = enemy;
            }
        }

        if (closestEnemy != null && closestDistance <= battleStartDistance) // 가장 가까운 적이 거리내로 들어오면 전투 시작
        {
            EnterBattle(closestEnemy);
        }
    }

    /* ================= 전투 ================= */

    void EnterBattle(GameObject enemy) // 전투 시작
    {
        currentState = PlayerState.Fighting; // 플레이어 전투 상태로 변경
        currentEnemy = enemy; // 전투 대상 저장

        Debug.Log("[전투 시작]");

        attackCoroutine = StartCoroutine(AttackRoutine()); // 공격 루프 실행

        enemy.GetComponent<EnemyController>()
        ?.StartAttack(stats); // 적 공격 시작
    }


    IEnumerator AttackRoutine() // 공격 루프
    {
        while (currentState == PlayerState.Fighting) // 전투 중이면 계속 실행
        {
            if (currentEnemy == null) // 적이 죽으면 null이기에 전투 종료
            {
                ExitBattle();
                yield break;
            }

            float attackSpeed = stats.GetFinalAttackSpeed(); // 공속 계산(초당 몇번 공격하는지)
            float attackInterval = 1f / Mathf.Max(attackSpeed, 0.01f); // 1번 공격하는데 얼마나 걸리는지

            EnemyStats enemyStats = currentEnemy.GetComponent<EnemyStats>();
            if (enemyStats != null)
            {
                float damage = stats.RollAttackDamage(); // 치명타 확률이 적용된 데미지 불러오기

                Debug.Log($"[공격] ATK:{damage} | 공속:{attackSpeed} | 간격:{attackInterval}s");

                enemyStats.TakeDamage(damage, stats.armorIgnoreRate); // 데미지 적용 시스템에게 전달
            }

            yield return new WaitForSeconds(attackInterval); // 공격 딜레이
        }
    }

    public void ExitBattle() // 전투 종료
    {
        if (attackCoroutine != null) // 공격 루프 중단
            StopCoroutine(attackCoroutine);

        currentEnemy?.GetComponent<EnemyController>()?.StopAttack(); // 적 공격 중단

        currentEnemy = null;
        currentState = PlayerState.Moving;

        Debug.Log("[전투 종료]");

        uiManager.RefreshStatsUI();
    }


    public void OnDeath()
    {
        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
        }

        currentState = PlayerState.Dead;
        currentEnemy = null;

        StopMove();
        Debug.Log("[PlayerController] 플레이어 사망");

        Destroy(this.gameObject);
    }
}
