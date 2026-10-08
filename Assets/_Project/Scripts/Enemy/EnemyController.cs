using UnityEngine;
using System.Collections;

// 역할: 적이 전투 중 일정 간격으로 플레이어를 공격하게 만드는 행동 스크립트입니다.
public class EnemyController : MonoBehaviour
{
    EnemyStats stats;
    Coroutine attackCoroutine;
    readonly WaitForSeconds attackWait = new WaitForSeconds(1f - EnemySpriteAnimator.AttackImpactTime);
    readonly WaitForSeconds windupWait = new WaitForSeconds(EnemySpriteAnimator.AttackImpactTime);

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

            var visual = GetComponent<EnemySpriteAnimator>();
            while (visual != null && (visual.IsHitReacting || visual.IsAttackPlaying)) yield return null;
            if (stats == null || stats.IsDead || player == null || player.currentHP <= 0) yield break;
            visual?.PlayAttack(player.transform.position);
            int sequence = visual != null ? visual.AttackSequence : 0;
            if (visual == null) yield return windupWait;
            else
            {
                while (visual != null && visual.AttackSequence == sequence &&
                    (!visual.AttackImpactReached || visual.IsHitReacting)) yield return null;
                if (visual == null || visual.AttackSequence != sequence) continue;
            }
            if (stats == null || stats.IsDead || player == null || player.currentHP <= 0) yield break;
            float reduction = GetComponent<EnemySkillEffects>()?.AttackReductionPercent ?? 0f;
            player.TakeDamage(stats.attackPower * (1f - reduction / 100f));
            QuestManager.Instance?.ReportEnemyAttack(stats, reduction > 0);
            yield return attackWait;
        }
    }

    public void StopAttack() // 공격 정지
    {
        GetComponent<EnemySpriteAnimator>()?.CancelAttack();
        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }
    }

    void OnDisable() => StopAttack();
}
