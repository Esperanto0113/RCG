using UnityEngine;
using System.Collections.Generic;

// Duration is advanced by the caster's combat clock, so pause/stage fades freeze these effects too.
public sealed class EnemySkillEffects : MonoBehaviour
{
    public float WetRemaining { get; private set; }
    public float ArmorRemaining { get; private set; }
    public float ArmorReductionPercent { get; private set; }
    public float AttackReductionPercent { get; private set; }
    public float AttackRemaining { get; private set; }
    float wetBonusPercent;
    struct Wear { public float remaining, damagePerSecond, armorIgnore; }
    readonly List<Wear> wear = new List<Wear>();
    float dotRemaining;
    public float DotVulnerabilityPercent { get; private set; }
    public int WearCount => wear.Count;
    public float FiveStackRemaining
    {
        get
        {
            if (wear.Count < 5) return 0;
            float remaining = float.PositiveInfinity;
            foreach (var stack in wear) remaining = Mathf.Min(remaining, stack.remaining);
            return remaining;
        }
    }
    public bool HasEffects => WetRemaining > 0 || ArmorRemaining > 0 || AttackRemaining > 0 || wear.Count > 0 || dotRemaining > 0;

    public void AddWear(int count, float attack, float armorIgnore, bool refresh)
    {
        for (int i = 0; i < count; i++)
        {
            if (wear.Count == 5)
            {
                int oldest = 0;
                for (int j = 1; j < wear.Count; j++) if (wear[j].remaining < wear[oldest].remaining) oldest = j;
                wear.RemoveAt(oldest);
            }
            wear.Add(new Wear { remaining = 8, damagePerSecond = attack * .45f, armorIgnore = armorIgnore });
        }
        if (refresh) for (int i = 0; i < wear.Count; i++)
        { var stack = wear[i]; stack.remaining = 8; wear[i] = stack; }
    }

    public void ExtendWear(float seconds)
    {
        for (int i = 0; i < wear.Count; i++)
        { var stack = wear[i]; stack.remaining = Mathf.Min(12, stack.remaining + seconds); wear[i] = stack; }
    }

    public void ApplyDotVulnerability(float percent, float duration)
    {
        DotVulnerabilityPercent = Mathf.Max(DotVulnerabilityPercent, percent);
        dotRemaining = Mathf.Max(dotRemaining, duration);
    }

    // Returns already mitigated damage. The caller must not apply wet, crit or defense again.
    public float ConsumeWearDamage()
    {
        var enemy = GetComponent<EnemyStats>();
        float total = 0;
        foreach (var stack in wear)
            total += enemy.CalculateDamage(stack.damagePerSecond * (1 + DotVulnerabilityPercent / 100f), stack.armorIgnore) * stack.remaining;
        wear.Clear();
        return total;
    }

    public void ApplyAttackReduction(float percent, float duration)
    {
        AttackReductionPercent = Mathf.Max(AttackRemaining > 0 ? AttackReductionPercent : 0, Mathf.Clamp(percent, 0, 50));
        AttackRemaining = Mathf.Max(AttackRemaining, Mathf.Max(0, duration));
    }

    public void ApplyWet(float bonus, float duration)
    {
        wetBonusPercent = Mathf.Max(WetRemaining > 0 ? wetBonusPercent : 0, Mathf.Clamp(bonus, 0, 100));
        WetRemaining = Mathf.Max(WetRemaining, Mathf.Max(0, duration));
    }

    public float ConsumeWetMultiplier()
    {
        float multiplier = WetRemaining > 0 ? 1f + wetBonusPercent / 100f : 1f;
        WetRemaining = wetBonusPercent = 0;
        return multiplier;
    }

    public void ApplyArmorReduction(float percent, float duration)
    {
        ArmorReductionPercent = Mathf.Max(ArmorRemaining > 0 ? ArmorReductionPercent : 0, Mathf.Clamp(percent, 0, 100));
        ArmorRemaining = Mathf.Max(ArmorRemaining, Mathf.Max(0, duration));
    }

    public void Tick(float deltaTime)
    {
        if (deltaTime <= 0) return;
        var enemy = GetComponent<EnemyStats>();
        if (enemy != null && enemy.IsDead) { Clear(); return; }
        float damage = 0;
        for (int i = wear.Count - 1; i >= 0; i--)
        {
            var stack = wear[i];
            float elapsed = Mathf.Min(deltaTime, stack.remaining);
            float enhanced = Mathf.Min(elapsed, dotRemaining);
            damage += enemy.CalculateDamage(stack.damagePerSecond * (1 + DotVulnerabilityPercent / 100f), stack.armorIgnore) * enhanced;
            damage += enemy.CalculateDamage(stack.damagePerSecond, stack.armorIgnore) * (elapsed - enhanced);
            stack.remaining -= elapsed;
            if (stack.remaining <= 0) wear.RemoveAt(i); else wear[i] = stack;
        }
        if (damage > 0 && enemy != null)
        {
            bool alive = !enemy.IsDead;
            enemy.TakeResolvedDamage(damage, false);
            if (alive && enemy.IsDead) QuestManager.Instance?.ReportDotKill(enemy, DotVulnerabilityPercent > 0 && dotRemaining > 0);
        }
        dotRemaining = Mathf.Max(0, dotRemaining - deltaTime);
        if (dotRemaining <= 0) DotVulnerabilityPercent = 0;
        WetRemaining = Mathf.Max(0, WetRemaining - deltaTime);
        ArmorRemaining = Mathf.Max(0, ArmorRemaining - deltaTime);
        AttackRemaining = Mathf.Max(0, AttackRemaining - deltaTime);
        if (AttackRemaining <= 0) AttackReductionPercent = 0;
        if (WetRemaining <= 0) wetBonusPercent = 0;
        if (ArmorRemaining <= 0) ArmorReductionPercent = 0;
    }

    public void Clear()
    {
        wear.Clear();
        dotRemaining = DotVulnerabilityPercent = 0;
        WetRemaining = ArmorRemaining = ArmorReductionPercent = wetBonusPercent = AttackRemaining = AttackReductionPercent = 0;
    }
}
