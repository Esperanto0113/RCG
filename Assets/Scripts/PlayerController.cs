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

    [Header("이동")]
    public float moveSpeed = 2f;
    public int moveDirection = 1;

    [Header("전투")]
    public float battleStartDistance = 10f;

    [Header("상태")]
    public PlayerState currentState = PlayerState.Moving;

    Rigidbody rb;
    PlayerStats stats;
    GameObject currentEnemy;
    Coroutine attackCoroutine;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        stats = GetComponent<PlayerStats>();

        rb.constraints = RigidbodyConstraints.FreezeRotation;
        Debug.Log("[PlayerController] 초기화 완료");
    }

    void FixedUpdate()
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
        rb.linearVelocity = new Vector3(               // FIX
            moveDirection * moveSpeed,
            rb.linearVelocity.y,
            0f
        );
    }

    void StopMove()
    {
        rb.linearVelocity = new Vector3(               // FIX
            0f,
            rb.linearVelocity.y,
            0f
        );
    }

    /* ================= 전투 감지 ================= */

    void CheckEnemyDistance()
    {
        if (currentEnemy != null) return;

        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");

        float closestDistance = Mathf.Infinity;
        GameObject closestEnemy = null;

        foreach (GameObject enemy in enemies)
        {
            float distance = Vector3.Distance(transform.position, enemy.transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestEnemy = enemy;
            }
        }

        if (closestEnemy != null && closestDistance <= battleStartDistance)
        {
            EnterBattle(closestEnemy);
        }
    }

    /* ================= 전투 ================= */

    void EnterBattle(GameObject enemy)
    {
        currentState = PlayerState.Fighting;
        currentEnemy = enemy;

        Debug.Log($"[전투 시작] 대상: {enemy.name}");

        attackCoroutine = StartCoroutine(AttackRoutine());
    }

    IEnumerator AttackRoutine()
    {
        while (currentState == PlayerState.Fighting)
        {
            if (currentEnemy == null)
            {
                ExitBattle();
                yield break;
            }

            float attackSpeed = stats.GetFinalAttackSpeed();
            float attackInterval = 1f / Mathf.Max(attackSpeed, 0.01f);

            EnemyStats enemyStats = currentEnemy.GetComponent<EnemyStats>();
            if (enemyStats != null)
            {
                float damage = stats.RollAttackDamage();

                Debug.Log($"[공격] ATK:{damage} | 공속:{attackSpeed} | 간격:{attackInterval}s");

                enemyStats.TakeDamage(damage, stats.armorIgnoreRate);
            }

            yield return new WaitForSeconds(attackInterval);
        }
    }

    public void ExitBattle()
    {
        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }

        currentEnemy = null;
        currentState = PlayerState.Moving;

        Debug.Log("[전투 종료]");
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
    }
}
