using UnityEngine;
using System.Collections;

// 역할: 적이 전투 중 일정 간격으로 플레이어를 공격하게 만드는 행동 스크립트입니다.
public class EnemyController : MonoBehaviour
{
    EnemyStats stats;
    Coroutine attackCoroutine;
    readonly WaitForSeconds attackWait = new WaitForSeconds(1f);

    void Awake() // 초기화
    {
        stats = GetComponent<EnemyStats>();
    }

    public void StartAttack(PlayerStats player) // 공격 시작
    {
        // 기존 공격 루프가 있으면 정리하고 새 대상에게 공격을 시작합니다.
        if (stats == null || stats.IsDead || player == null) return;

        StopAttack();
        attackCoroutine = StartCoroutine(AttackLoop(player));
    }

    IEnumerator AttackLoop(PlayerStats player) // 공격 루프
    {
        while (player != null && player.currentHP > 0)
        {
            if (stats == null || stats.IsDead) yield break;

            if (stats.logCombatDetails)
                Debug.Log($"[Enemy ATTACK] {stats.enemyName} ATK:{stats.attackPower}");

            float weakness = stats.GetComponent<EnemySkillEffects>()?.AttackReductionPercent ?? 0f;
            player.TakeDamage(stats.attackPower * (1f - weakness / 100f));
            yield return attackWait;
        }
    }

    public void StopAttack() // 공격 정지
    {
        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }
    }
}
