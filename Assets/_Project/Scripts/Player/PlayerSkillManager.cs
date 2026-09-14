using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerStats), typeof(CleanerSpriteAnimator))]
public sealed class PlayerSkillManager : MonoBehaviour
{
    public const int SlotCount = 5;
    public SkillCatalog catalog;
    public bool persistLoadout = true;
    public bool showEffects = true;
    public event Action SkillsChanged;
    public string LastCastId { get; private set; }
    public int LastHitCount { get; private set; }
    public int LastDamageTicks { get; private set; }
    public int CastCount { get; private set; }
    public float ShieldRemaining { get; private set; }
    public float ShieldAmount { get; private set; }
    public bool IsCasting => cleanerAnimator != null && cleanerAnimator.IsPlayingSkill;
    public float CastTimeRemaining => cleanerAnimator != null ? cleanerAnimator.SkillTimeRemaining : 0f;

    readonly string[] equipped = new string[SlotCount];
    readonly Dictionary<string, float> cooldowns = new Dictionary<string, float>();
    readonly List<EnemyStats> targets = new List<EnemyStats>();
    readonly List<EnemyStats> candidates = new List<EnemyStats>();
    readonly List<EnemyStats> affectedTargets = new List<EnemyStats>();
    readonly List<EnemySkillEffects> timedEffects = new List<EnemySkillEffects>();
    PlayerStats player;
    CleanerSpriteAnimator cleanerAnimator;
    bool initialized;
    float focusDamage;
    int nextSlot;
    string SavePath => Path.Combine(Application.persistentDataPath, "skill_loadout.json");
    bool CanPersist => persistLoadout && !Application.isBatchMode;

    void Start() => EnsureInitialized();
    void OnDisable()
    {
        if (cleanerAnimator != null) cleanerAnimator.CancelSkill();
        ClearEffects();
    }

    public bool EnsureInitialized()
    {
        if (initialized) return true;
        if (catalog == null) return false;
        if (!catalog.IsValid(out string error)) { Debug.LogError("[Skills] " + error); return false; }
        player = GetComponent<PlayerStats>();
        cleanerAnimator = GetComponent<CleanerSpriteAnimator>();
        if (cleanerAnimator == null) cleanerAnimator = gameObject.AddComponent<CleanerSpriteAnimator>();
        initialized = true;
        foreach (SkillData data in catalog.skills) cooldowns[data.skillId] = 0;
        // Keep the existing three-target trial as the only initial equipped skill.
        SkillData first = catalog.At(SkillCategory.Sweep, 0);
        if (first != null) equipped[0] = first.skillId;
        if (CanPersist) Load();
        return true;
    }

    public SkillData GetEquipped(int slot) => EnsureInitialized() && slot >= 0 && slot < SlotCount
        ? catalog.Find(equipped[slot]) : null;

    public int EquippedIndex(string id)
    {
        if (!EnsureInitialized() || string.IsNullOrEmpty(id)) return -1;
        return Array.IndexOf(equipped, id);
    }

    public float GetCooldown(string id) => id != null && cooldowns.TryGetValue(id, out float time) ? time : 0;

    public bool Equip(string id, int slot)
    {
        if (!EnsureInitialized() || slot < 0 || slot >= SlotCount || catalog.Find(id) == null) return false;
        int existing = EquippedIndex(id);
        if (existing >= 0) return existing == slot; // Reject duplicate/move; explicit unequip is available.
        equipped[slot] = id;
        Changed();
        return true;
    }

    public bool Unequip(int slot)
    {
        if (!EnsureInitialized() || slot < 0 || slot >= SlotCount || string.IsNullOrEmpty(equipped[slot])) return false;
        equipped[slot] = null;
        Changed();
        return true;
    }

    void Changed()
    {
        if (CanPersist) Save();
        SkillsChanged?.Invoke();
    }

    public SkillLoadoutData CaptureLoadout()
    {
        EnsureInitialized();
        return new SkillLoadoutData { equippedSkillIds = (string[])equipped.Clone() };
    }

    public bool RestoreLoadout(SkillLoadoutData data)
    {
        if (!EnsureInitialized() || data == null || data.version != 1 || data.equippedSkillIds == null) return false;
        Array.Clear(equipped, 0, equipped.Length);
        var seen = new HashSet<string>();
        for (int i = 0; i < Mathf.Min(SlotCount, data.equippedSkillIds.Length); i++)
        {
            string id = data.equippedSkillIds[i];
            if (catalog.Find(id) != null && seen.Add(id)) equipped[i] = id;
        }
        // Restoring or rearranging does NOT clear cooldowns or timed effects.
        SkillsChanged?.Invoke();
        return true;
    }

    void Load()
    {
        try
        {
            SkillLoadoutData data = SkillLoadoutStore.Load(SavePath);
            if (data != null && !RestoreLoadout(data))
                Debug.LogWarning("[Skills] 장착 저장 형식이 달라 기본 장착을 사용합니다.");
        }
        catch (Exception error) { Debug.LogWarning("[Skills] 장착 정보를 읽지 못했습니다: " + error.Message); }
    }

    void Save()
    {
        try
        {
            SkillLoadoutStore.Save(SavePath, CaptureLoadout());
        }
        catch (Exception error) { Debug.LogWarning("[Skills] 장착 정보 저장 실패: " + error.Message); }
    }

    public void Tick(float deltaTime)
    {
        if (!EnsureInitialized() || deltaTime <= 0 || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
        foreach (SkillData data in catalog.skills)
            cooldowns[data.skillId] = Mathf.Max(0, GetCooldown(data.skillId) - deltaTime);
        ShieldRemaining = Mathf.Max(0, ShieldRemaining - deltaTime);
        if (ShieldRemaining <= 0) ShieldAmount = 0;
        for (int i = timedEffects.Count - 1; i >= 0; i--)
        {
            var effect = timedEffects[i];
            if (effect == null) { timedEffects.RemoveAt(i); continue; }
            effect.Tick(deltaTime);
            if (!effect.HasEffects) timedEffects.RemoveAt(i);
        }
    }

    public void ClearEffects()
    {
        ShieldAmount = ShieldRemaining = 0;
        foreach (var effect in timedEffects) if (effect != null) effect.Clear();
        timedEffects.Clear();
    }

    public void ResetCombat()
    {
        ClearEffects();
        if (!EnsureInitialized()) return;
        cleanerAnimator.CancelSkill();
        foreach (var data in catalog.skills) cooldowns[data.skillId] = 0;
        nextSlot = 0;
        LastCastId = null;
        LastHitCount = LastDamageTicks = 0;
    }

    public float AbsorbDamage(float damage)
    {
        if (!isActiveAndEnabled || ShieldRemaining <= 0) return damage;
        float absorbed = Mathf.Min(Mathf.Max(0, damage), ShieldAmount);
        ShieldAmount -= absorbed;
        if (ShieldAmount <= 0) ShieldRemaining = 0;
        return Mathf.Max(0, damage - absorbed);
    }

    public bool TryCast(EnemyStats primary, int direction)
    {
        if (!isActiveAndEnabled || !EnsureInitialized() || player.currentHP <= 0 || !Living(primary) || IsCasting) return false;
        for (int offset = 0; offset < SlotCount; offset++)
        {
            int slot = (nextSlot + offset) % SlotCount;
            SkillData data = GetEquipped(slot);
            if (data == null || GetCooldown(data.skillId) > 0 || !Eligible(primary, data, direction)) continue;
            if (data.behavior == SkillBehavior.Shield && ShieldAmount > 0) continue;
            // 타격 프레임에만 효과를 적용합니다. 취소된 모션은 남은 타격을 실행하지 않습니다.
            LastHitCount = LastDamageTicks = 0;
            focusDamage = 0;
            if (!cleanerAnimator.TryPlaySkill(data.motion, direction,
                impact => { if (isActiveAndEnabled && player.currentHP > 0) Cast(data, primary, direction, impact); })) return false;
            cooldowns[data.skillId] = data.cooldown;
            LastCastId = data.skillId;
            CastCount++;
            nextSlot = (slot + 1) % SlotCount;
            Debug.Log($"[스킬 사용] {data.skillName} ({slot + 1}번 슬롯)", this);
            return true; // One skill replaces one basic attack, including support skills.
        }
        return false;
    }

    void Cast(SkillData data, EnemyStats primary, int direction, int impact)
    {
        affectedTargets.Clear();
        if (data.behavior == SkillBehavior.Focus)
        {
            if (!Eligible(primary, data, direction)) return;
            if (impact > 0 && LastDamageTicks == 0) return;
            if (impact == 0)
                focusDamage = player.RollAttackDamage() * data.damageMultiplier *
                    (primary.GetComponent<EnemySkillEffects>()?.ConsumeWetMultiplier() ?? 1f) / data.hitCount;
            primary.TakeDamage(focusDamage, player.GetFinalArmorIgnoreRate());
            LastDamageTicks++;
            LastHitCount = 1;
            affectedTargets.Add(primary);
            if (showEffects) SkillCastEffect.Show(transform, affectedTargets, data.behavior, direction);
            return;
        }
        if (impact != 0) return;
        if (data.behavior == SkillBehavior.Shield)
        {
            ShieldAmount = player.GetFinalMaxHP() * data.shieldMaxHPPercent / 100f;
            ShieldRemaining = data.effectDuration;
            if (showEffects) SkillCastEffect.Show(transform, affectedTargets, data.behavior, direction);
            return;
        }
        if (!Eligible(primary, data, direction)) return;
        SelectTargets(data, primary, direction);
        if (data.behavior == SkillBehavior.Detergent)
        {
            foreach (var enemy in targets)
            {
                Effects(enemy).ApplyWet(data.wetDamageBonusPercent, data.effectDuration);
                affectedTargets.Add(enemy);
            }
            LastHitCount = affectedTargets.Count;
        }
        else
        {
            float raw = player.RollAttackDamage() * data.damageMultiplier;
            foreach (var enemy in targets)
            {
                if (!Living(enemy)) continue;
                if (data.behavior == SkillBehavior.ArmorStrip)
                    Effects(enemy).ApplyArmorReduction(data.armorReductionPercent, data.effectDuration);
                float wet = enemy.GetComponent<EnemySkillEffects>()?.ConsumeWetMultiplier() ?? 1f;
                int hits = data.behavior == SkillBehavior.Focus ? data.hitCount : 1;
                float healthBefore = enemy.currentHP;
                float expected = enemy.CalculateDamage(raw * wet / hits, player.GetFinalArmorIgnoreRate());
                for (int i = 0; i < hits && Living(enemy); i++)
                {
                    enemy.TakeDamage(raw * wet / hits, player.GetFinalArmorIgnoreRate());
                    LastDamageTicks++;
                }
                affectedTargets.Add(enemy);
                LastHitCount++;
                if (data.behavior == SkillBehavior.Chain)
                {
                    if (!enemy.IsDead || expected <= healthBefore) break;
                    // Carry only unused pre-mitigation power, not a fresh full hit or another crit roll.
                    raw *= Mathf.Clamp01(1f - healthBefore / expected);
                }
            }
        }
        if (showEffects && affectedTargets.Count > 0)
            SkillCastEffect.Show(transform, affectedTargets, data.behavior, direction);
    }

    EnemySkillEffects Effects(EnemyStats enemy)
    {
        var effect = enemy.GetComponent<EnemySkillEffects>();
        if (effect == null) effect = enemy.gameObject.AddComponent<EnemySkillEffects>();
        if (!timedEffects.Contains(effect)) timedEffects.Add(effect);
        return effect;
    }

    void SelectTargets(SkillData data, EnemyStats primary, int direction)
    {
        targets.Clear();
        candidates.Clear();
        targets.Add(primary);
        if (data.targetCount <= 1) return;
        float forward = direction < 0 ? -1 : 1;
        foreach (var obj in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            var enemy = obj.GetComponent<EnemyStats>();
            if (enemy == primary || !Eligible(enemy, data, direction) || !primary.SharesSpawnGroup(enemy)) continue;
            if (data.behavior == SkillBehavior.Chain && (enemy.transform.position.x - primary.transform.position.x) * forward < 0) continue;
            candidates.Add(enemy);
        }
        candidates.Sort((a, b) =>
        {
            int comparison = ((a.transform.position - transform.position).sqrMagnitude)
                .CompareTo((b.transform.position - transform.position).sqrMagnitude);
            return comparison != 0 ? comparison : a.GetEntityId().CompareTo(b.GetEntityId());
        });
        foreach (var enemy in candidates)
        {
            if (targets.Count >= data.targetCount) break;
            targets.Add(enemy);
        }
    }

    bool Eligible(EnemyStats enemy, SkillData data, int direction)
    {
        if (!Living(enemy)) return false;
        Vector3 offset = enemy.transform.position - transform.position;
        float distance = offset.x * (direction < 0 ? -1 : 1);
        return distance >= 0 && distance <= data.range && offset.y * offset.y + offset.z * offset.z <= data.laneRadius * data.laneRadius;
    }

    static bool Living(EnemyStats enemy) => enemy != null && enemy.isActiveAndEnabled && !enemy.IsDead && enemy.currentHP > 0;
}
