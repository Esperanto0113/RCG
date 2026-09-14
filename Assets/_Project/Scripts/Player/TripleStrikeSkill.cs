using System;
using System.Collections.Generic;
using UnityEngine;

// 평타 한 회를 전방 최대 3명 타격으로 대체합니다. 이동/반격 상태는 컨트롤러가 관리합니다.
[Serializable]
public sealed class TripleStrikeSkill
{
    public bool enabled = true;
    [Min(0.1f)] public float cooldown = 5f;
    [Min(0.1f)] public float range = 7f;
    [Tooltip("플레이어 진행선에서 벗어날 수 있는 Y/Z 거리입니다.")]
    [Min(0f)] public float laneRadius = 1.5f;
    [Min(0.01f)] public float damageMultiplier = 1.5f;
    public bool showEffect = true;

    [NonSerialized] float remainingCooldown;
    readonly List<EnemyStats> targets = new List<EnemyStats>(3);
    readonly List<EnemyStats> candidates = new List<EnemyStats>();

    public float RemainingCooldown => remainingCooldown;
    public int LastHitCount { get; private set; }

    public void TickCooldown(float deltaTime)
    {
        remainingCooldown = Mathf.Max(0f, remainingCooldown - Mathf.Max(0f, deltaTime));
    }

    public void ResetCooldown()
    {
        remainingCooldown = 0f;
        LastHitCount = 0;
    }

    public int TryAttack(PlayerStats player, EnemyStats primaryTarget, int direction)
    {
        if (!enabled || remainingCooldown > 0f || player == null || player.currentHP <= 0f)
            return 0;

        Vector3 origin = player.transform.position;
        float forward = direction < 0 ? -1f : 1f;
        if (!IsEligible(primaryTarget, origin, forward)) return 0;

        // 목록을 먼저 확정하여 앞의 적 사망/Destroy가 뒤쪽 적의 타격을 바꾸지 않게 합니다.
        targets.Clear();
        candidates.Clear();
        targets.Add(primaryTarget);
        foreach (GameObject enemy in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            EnemyStats candidate = enemy.GetComponent<EnemyStats>();
            if (candidate != primaryTarget && IsEligible(candidate, origin, forward) && primaryTarget.SharesSpawnGroup(candidate))
                candidates.Add(candidate);
        }
        candidates.Sort((left, right) =>
        {
            int distanceOrder = ((left.transform.position - origin).sqrMagnitude)
                .CompareTo((right.transform.position - origin).sqrMagnitude);
            return distanceOrder != 0 ? distanceOrder : left.GetEntityId().CompareTo(right.GetEntityId());
        });
        for (int i = 0; i < candidates.Count && targets.Count < 3; i++)
            targets.Add(candidates[i]);

        // 한 번의 시전은 치명타/공격력을 공유하고, 각 적의 방어력은 개별 적용합니다.
        float damage = player.RollAttackDamage() * Mathf.Max(0.01f, damageMultiplier);
        float armorIgnore = player.GetFinalArmorIgnoreRate();
        remainingCooldown = Mathf.Max(0.1f, cooldown);
        if (showEffect)
            TripleStrikeEffect.Show(origin, targets);

        LastHitCount = 0;
        foreach (EnemyStats target in targets)
        {
            if (target == null || target.IsDead) continue;
            target.TakeDamage(damage, armorIgnore);
            LastHitCount++;
        }
        return LastHitCount;
    }

    bool IsEligible(EnemyStats enemy, Vector3 origin, float forward)
    {
        if (enemy == null || !enemy.isActiveAndEnabled || enemy.IsDead || enemy.currentHP <= 0f)
            return false;

        Vector3 offset = enemy.transform.position - origin;
        float distanceForward = offset.x * forward;
        float radius = Mathf.Max(0f, laneRadius);
        return distanceForward >= 0f && distanceForward <= Mathf.Max(0.1f, range) &&
            offset.y * offset.y + offset.z * offset.z <= radius * radius;
    }
}
