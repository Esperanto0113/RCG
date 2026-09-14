using UnityEngine;

// Duration is advanced by the caster's combat clock, so pause/stage fades freeze these effects too.
public sealed class EnemySkillEffects : MonoBehaviour
{
    public float WetRemaining { get; private set; }
    public float ArmorRemaining { get; private set; }
    public float ArmorReductionPercent { get; private set; }
    float wetBonusPercent;
    public bool HasEffects => WetRemaining > 0 || ArmorRemaining > 0;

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
        WetRemaining = Mathf.Max(0, WetRemaining - deltaTime);
        ArmorRemaining = Mathf.Max(0, ArmorRemaining - deltaTime);
        if (WetRemaining <= 0) wetBonusPercent = 0;
        if (ArmorRemaining <= 0) ArmorReductionPercent = 0;
    }

    public void Clear()
    {
        WetRemaining = ArmorRemaining = ArmorReductionPercent = wetBonusPercent = 0;
    }
}
