using UnityEngine;
using System.Collections;

public class EnemyController : MonoBehaviour
{
    EnemyStats stats;
    Coroutine attackCoroutine;

    void Awake() // 초기화
    {
        stats = GetComponent<EnemyStats>();
    }

    public void StartAttack(PlayerStats player) // 공격 시작
    {
        attackCoroutine = StartCoroutine(AttackLoop(player));
    }

    IEnumerator AttackLoop(PlayerStats player) // 공격 루프
    {
        float interval = 1f;

        while (player != null && player.currentHP > 0)
        {
            Debug.Log($"[Enemy ATTACK] {stats.enemyName} ATK:{stats.attackPower}");
            player.TakeDamage(stats.attackPower);
            yield return new WaitForSeconds(interval);
        }
    }

    public void StopAttack() // 공격 정지
    {
        if (attackCoroutine != null)
            StopCoroutine(attackCoroutine);
    }
}
