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
    public string LastProgressError { get; private set; }
    public bool DevelopmentPointsAvailable => Application.isEditor || Debug.isDebugBuild;
    public bool DevelopmentNoCooldown { get; set; }
    bool IgnoreCooldown => DevelopmentPointsAvailable && DevelopmentNoCooldown;
    public bool CanResetTree
    {
        get
        {
            if (cleanerAnimator != null && cleanerAnimator.IsAttacking) return false;
            var controller = GetComponent<PlayerController>();
            return controller == null || (controller.currentState != PlayerController.PlayerState.Fighting &&
                controller.currentState != PlayerController.PlayerState.Stopping);
        }
    }

    readonly string[] equipped = new string[SlotCount];
    readonly Dictionary<string, float> cooldowns = new Dictionary<string, float>();
    readonly List<EnemyStats> targets = new List<EnemyStats>();
    readonly List<EnemyStats> candidates = new List<EnemyStats>();
    readonly List<EnemyStats> affectedTargets = new List<EnemyStats>();
    readonly List<EnemySkillEffects> timedEffects = new List<EnemySkillEffects>();
    PlayerStats player;
    CleanerSpriteAnimator cleanerAnimator;
    bool initialized;
    int nextSlot;
    SkillTreeProgress tree = SkillTreeProgress.Fresh();
    bool saveBlocked;
    List<string> achievementReceipts = new List<string>();
    float coatingCooldown;
    EnemyStats lastWipeTarget;
    struct Buff
    {
        public float value, remaining;
        public void Apply(float amount, float duration) { value = Mathf.Max(value, amount); remaining = Mathf.Max(remaining, duration); }
        public void Tick(float delta) { remaining = Mathf.Max(0, remaining - delta); if (remaining <= 0) value = 0; }
    }
    Buff speedBuff, critBuff, critDamageBuff, regenBuff;
    public float AttackSpeedBuff => speedBuff.value;
    public float CriticalChanceBuff => critBuff.value;
    public float CriticalDamageBuff => critDamageBuff.value;
    string SavePath => Path.Combine(Application.persistentDataPath, "skill_loadout.json");
    bool CanPersist => persistLoadout && !Application.isBatchMode;

    void Start() => EnsureInitialized();
    void OnDisable() => ClearEffects();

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
        if (CanPersist) Load();
        ApplyTreeBonuses();
        return true;
    }

    public int NodeRank(string id) => EnsureInitialized() ? tree.Rank(id) : 0;
    public int TreePoints(SkillCategory category) => EnsureInitialized() ? tree.Available(category) : 0;
    public int TreeEarned(SkillCategory category) => EnsureInitialized() ? tree.Earned(category) : 0;
    public int TreeSpent(SkillCategory category) => EnsureInitialized() ? tree.Spent(category) : 0;
    public bool IsUnlocked(string id) => EnsureInitialized() && SkillTreeDefinition.ForSkill(id) != null && tree.Rank(id) > 0;
    public string InvestmentBlock(string id) => !EnsureInitialized() ? "스킬 데이터를 불러오지 못했습니다." :
        saveBlocked ? LastProgressError : tree.InvestmentBlock(id);

    public bool InvestNode(string id)
    {
        if (InvestmentBlock(id) != null) return false;
        var previous = CaptureLoadout();
        if (!tree.Invest(id)) return false;
        return Changed(previous);
    }

    public bool GrantAchievementPoints(SkillCategory category, int amount, string receipt)
    {
        if (!EnsureInitialized() || saveBlocked || string.IsNullOrEmpty(receipt)) return false;
        if (achievementReceipts.Contains(receipt)) return true;
        var previous = CaptureLoadout();
        if (!tree.Grant(category, amount)) return false;
        achievementReceipts.Add(receipt);
        return Changed(previous);
    }

    // Category-specific points are earned through achievements.
    public bool GrantTreePoints(SkillCategory category, int amount)
    {
        if (!EnsureInitialized() || saveBlocked) return false;
        var previous = CaptureLoadout();
        return tree.Grant(category, amount) && Changed(previous);
    }

    public bool GrantDevelopmentPoints(SkillCategory category)
        => DevelopmentPointsAvailable && GrantTreePoints(category, 10);

    public bool ResetTree(SkillCategory category)
    {
        if (!EnsureInitialized() || !CanResetTree || saveBlocked) return false;
        var previous = CaptureLoadout();
        if (!tree.Reset(category)) return false;
        for (int i = 0; i < SlotCount; i++) if (catalog.Find(equipped[i])?.category == category) equipped[i] = null;
        if (!Changed(previous)) return false;
        if (category == SkillCategory.Spray) ShieldAmount = ShieldRemaining = 0;
        if (category == SkillCategory.Wipe) lastWipeTarget = null;
        return true;
    }

    void ApplyTreeBonuses() { if (player != null) player.SetSkillTreeBonuses(tree); }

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
        if (!EnsureInitialized() || saveBlocked || slot < 0 || slot >= SlotCount || catalog.Find(id) == null || !IsUnlocked(id)) return false;
        int existing = EquippedIndex(id);
        if (existing >= 0) return existing == slot; // Reject duplicate/move; explicit unequip is available.
        var previous = CaptureLoadout();
        equipped[slot] = id;
        return Changed(previous);
    }

    public bool Unequip(int slot)
    {
        if (!EnsureInitialized() || saveBlocked || slot < 0 || slot >= SlotCount || string.IsNullOrEmpty(equipped[slot])) return false;
        var previous = CaptureLoadout();
        equipped[slot] = null;
        return Changed(previous);
    }

    bool Changed(SkillLoadoutData previous)
    {
        try
        {
            if (CanPersist) SkillLoadoutStore.Save(SavePath, CaptureLoadout());
            LastProgressError = null;
        }
        catch (Exception error)
        {
            RestoreInternal(previous);
            LastProgressError = "저장 실패: 변경을 취소했습니다. " + error.Message;
            Debug.LogWarning("[Skills] " + LastProgressError);
            SkillsChanged?.Invoke();
            return false;
        }
        ApplyTreeBonuses();
        SkillsChanged?.Invoke();
        return true;
    }

    public SkillLoadoutData CaptureLoadout()
    {
        EnsureInitialized();
        var data = new SkillLoadoutData { equippedSkillIds = (string[])equipped.Clone() };
        tree.Capture(data);
        data.achievementReceipts = new List<string>(achievementReceipts);
        return data;
    }

    public bool RestoreLoadout(SkillLoadoutData data)
    {
        if (!EnsureInitialized() || !RestoreInternal(data)) return false;
        ApplyTreeBonuses();
        SkillsChanged?.Invoke();
        return true;
    }

    bool RestoreInternal(SkillLoadoutData data)
    {
        if (data == null || data.equippedSkillIds == null) return false;
        SkillTreeProgress restored;
        if (data.version == 1) restored = SkillTreeProgress.MigrateLegacy(data.equippedSkillIds);
        else if (!SkillTreeProgress.TryRestore(data, out restored)) return false;
        tree = restored;
        achievementReceipts = data.achievementReceipts != null ? new List<string>(data.achievementReceipts) : new List<string>();
        Array.Clear(equipped, 0, equipped.Length);
        var seen = new HashSet<string>();
        for (int i = 0; i < Mathf.Min(SlotCount, data.equippedSkillIds.Length); i++)
        {
            string id = data.equippedSkillIds[i];
            if (data.version == 1 && id == "spray_coating") id = "spray_detergent";
            if (catalog.Find(id) != null && tree.Rank(id) > 0 && seen.Add(id)) equipped[i] = id;
        }
        // Restoring or rearranging does NOT clear cooldowns or timed effects.
        return true;
    }

    void Load()
    {
        if (!File.Exists(SavePath) && !File.Exists(SavePath + ".bak")) return;
        foreach (string path in new[] { SavePath, SavePath + ".bak" })
        {
            try
            {
                var data = SkillLoadoutStore.Load(path);
                if (data == null) continue;
                if (data.version > 4) break; // Don't overwrite a save from a newer game version.
                if (!RestoreInternal(data)) continue;
                if (data.version == 1 && !File.Exists(SavePath + ".v1.bak")) File.Copy(path, SavePath + ".v1.bak");
                if (data.version == 2 && !File.Exists(SavePath + ".v2.bak")) File.Copy(path, SavePath + ".v2.bak");
                if (path != SavePath && File.Exists(SavePath))
                    File.Copy(SavePath, SavePath + ".invalid-" + DateTime.UtcNow.Ticks);
                return;
            }
            catch (Exception error) { Debug.LogWarning("[Skills] 저장 읽기 실패: " + error.Message); }
        }
        saveBlocked = true;
        LastProgressError = "기존 저장을 읽을 수 없어 보호 중입니다. 원본과 .bak 파일을 확인하세요.";
        Debug.LogWarning("[Skills] " + LastProgressError);
    }

    public void Tick(float deltaTime)
    {
        if (!EnsureInitialized() || deltaTime <= 0 || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
        float healthBeforeRegen = player.currentHP;
        if (player.currentHP > 0 && regenBuff.remaining > 0)
            player.currentHP = Mathf.Min(player.GetFinalMaxHP(), player.currentHP + player.GetFinalMaxHP() * regenBuff.value / 100f * Mathf.Min(deltaTime, regenBuff.remaining));
        QuestManager.Instance?.TickSkillEvidence(deltaTime, player.currentHP > healthBeforeRegen);
        speedBuff.Tick(deltaTime); critBuff.Tick(deltaTime); critDamageBuff.Tick(deltaTime); regenBuff.Tick(deltaTime);
        foreach (SkillData data in catalog.skills)
            cooldowns[data.skillId] = Mathf.Max(0, GetCooldown(data.skillId) - deltaTime);
        ShieldRemaining = Mathf.Max(0, ShieldRemaining - deltaTime);
        coatingCooldown = Mathf.Max(0, coatingCooldown - deltaTime);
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
        speedBuff = critBuff = critDamageBuff = regenBuff = default;
        QuestManager.Instance?.ClearSkillEvidence();
        if (cleanerAnimator != null) cleanerAnimator.ClearSkillEffect();
        ShieldAmount = ShieldRemaining = 0;
        foreach (var effect in timedEffects) if (effect != null) effect.Clear();
        timedEffects.Clear();
    }

    public void ResetCombat()
    {
        ClearEffects();
        if (!EnsureInitialized()) return;
        cleanerAnimator.CancelSkill();
        coatingCooldown = 0;
        lastWipeTarget = null;
        foreach (var data in catalog.skills) cooldowns[data.skillId] = 0;
        nextSlot = 0;
        LastCastId = null;
        LastHitCount = LastDamageTicks = 0;
    }

    public float AbsorbDamage(float damage)
    {
        if (!isActiveAndEnabled) return damage;
        if (player != null && player.currentHP <= player.GetFinalMaxHP() * .3f)
            damage *= 1f - Mathf.Clamp(player.TreeBonus(SkillPassive.LowHPReduction), 0, 30) / 100f;
        if (ShieldRemaining <= 0) return damage;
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
            if (data == null || !IsUnlocked(data.skillId) || (!IgnoreCooldown && GetCooldown(data.skillId) > 0) || !Eligible(primary, data, direction)) continue;
            if (data.behavior == SkillBehavior.Shield && ShieldAmount > 0) continue;
            // 피해를 적용하기 전에 모션을 시작해야 즉사한 적도 이 모션의 완료를 기다립니다.
            Transform effectTarget = data.behavior == SkillBehavior.Shield ? transform : primary.transform;
            if (!BeginSkill(data, primary, direction, effectTarget)) return false;
            cooldowns[data.skillId] = data.cooldown * player.GetPetCooldownMultiplier() * (data.category == SkillCategory.Spray ?
                1f - Mathf.Clamp(player.TreeBonus(SkillPassive.SprayCooldown), 0, 25) / 100f : 1f);
            if (data.actionDuration <= 0) ScheduleImpact(data, primary, direction);
            LastCastId = data.skillId;
            CastCount++;
            QuestManager.Instance?.ReportCast(data);
            nextSlot = (slot + 1) % SlotCount;
            Debug.Log($"[스킬 사용] {data.skillName} ({slot + 1}번 슬롯)", this);
            return true; // One skill replaces one basic attack, including support skills.
        }
        return false;
    }

    void ScheduleImpact(SkillData data, EnemyStats primary, int direction)
    {
        LastHitCount = LastDamageTicks = 0;
        cleanerAnimator.BindSkillImpact(() =>
        {
            if (!isActiveAndEnabled || player == null || player.currentHP <= 0) return;
            if (data.behavior != SkillBehavior.Shield && !Living(primary)) return;
            Cast(data, primary, direction);
        });
    }

    bool BeginSkill(SkillData data, EnemyStats primary, int direction, Transform effectTarget)
    {
        if (data.actionDuration <= 0)
            return cleanerAnimator.TryPlaySkill(data.motion, showEffects ? data.visualEffect : null, effectTarget, direction);
        LastHitCount = LastDamageTicks = 0;
        return cleanerAnimator.TryPlayTimedSkill(data.PlaybackDuration, () =>
        {
            if (isActiveAndEnabled && player.currentHP > 0) CastRevised(data, primary, direction);
        }, data.motion, showEffects ? data.visualEffect : null, effectTarget, direction, data.RecoveryDuration);
    }

    void CastRevised(SkillData data, EnemyStats primary, int direction)
    {
        LastHitCount = LastDamageTicks = 0;
        float rolled = player.RollAttackDamage();
        float attack = player.GetFinalAttackPower();
        float ignore = 100f * (1f - (1f - player.GetFinalArmorIgnoreRate() / 100f) * (1f - data.skillArmorIgnorePercent / 100f));
        if (data.category == SkillCategory.Spray)
        {
            QuestManager.Instance?.ReportSprayBuff(data);
            // Roll direct damage before granting crit buffs; buffs still apply if the target died meanwhile.
            speedBuff.Apply(data.attackSpeedBuffPercent, data.effectDuration);
            critBuff.Apply(data.criticalChanceBuff, data.effectDuration);
            critDamageBuff.Apply(data.criticalDamageBuff, data.effectDuration);
            regenBuff.Apply(data.regenMaxHPPerSecond, data.effectDuration);
            if (Living(primary))
            {
                if (data.damageMultiplier > 0) { primary.TakePlayerDamage(player, rolled * data.damageMultiplier, ignore); LastDamageTicks++; }
                LastHitCount = 1;
                if (Living(primary))
                {
                    var fx = Effects(primary);
                    float duration = data.effectDuration * (1 + player.TreeBonus(SkillPassive.WetDuration) / 100f);
                    if (data.wetDamageBonusPercent > 0) fx.ApplyWet(data.wetDamageBonusPercent + player.TreeBonus(SkillPassive.WetBonus), duration);
                    if (data.armorReductionPercent > 0) fx.ApplyArmorReduction(data.armorReductionPercent, duration);
                    if (data.attackReductionPercent > 0) fx.ApplyAttackReduction(data.attackReductionPercent, duration);
                    if (data.dotVulnerabilityPercent > 0) fx.ApplyDotVulnerability(data.dotVulnerabilityPercent, duration);
                    if (data.wearExtension > 0) fx.ExtendWear(data.wearExtension);
                }
            }
            float coating = player.TreeBonus(SkillPassive.SprayShield);
            if (coating > 0 && coatingCooldown <= 0)
            { ShieldAmount = Mathf.Max(ShieldAmount, player.GetFinalMaxHP() * coating / 100f); ShieldRemaining = Mathf.Max(ShieldRemaining, 3); coatingCooldown = 8; }
            return;
        }
        if (!Living(primary)) return;
        SelectTargets(data, primary, direction);
        float categoryBonus = player.TreeBonus(data.category == SkillCategory.Sweep ? SkillPassive.SweepDamage : SkillPassive.WipeDamage);
        if (data.category == SkillCategory.Sweep && targets.Count > 1) categoryBonus += player.TreeBonus(SkillPassive.MultiTargetDamage);
        float scaled = rolled * (1 + categoryBonus / 100f);
        float chainPower = scaled * data.damageMultiplier;
        bool killed = false;
        int killedCount = 0, fullKilled = 0;
        int groupAliveBefore = targets.Count;
        foreach (var enemy in targets)
        {
            if (!Living(enemy)) continue;
            var observation = QuestManager.Instance?.Observe(enemy, data, player.LastAttackWasCritical);
            bool executed = false;
            var fx = Effects(enemy);
            int stacks = fx.WearCount;
            float settlement = data.consumeWear ? fx.ConsumeWearDamage() : 0;
            float bonus = 0;
            if (enemy.currentHP >= enemy.maxHP) bonus += data.fullHealthBonusPercent;
            bonus += data.missingHealthBonusPercent * (1 - Mathf.Clamp01(enemy.currentHP / enemy.maxHP));
            if (data.category == SkillCategory.Wipe)
            {
                if (enemy.isBoss || enemy.GetComponent<EliteMonster>() != null) bonus += data.eliteBonusPercent + player.TreeBonus(SkillPassive.EliteDamage);
                if (lastWipeTarget == enemy) bonus += player.TreeBonus(SkillPassive.SameTargetDamage);
            }
            float raw = data.behavior == SkillBehavior.Chain ? chainPower : scaled * (data.damageMultiplier + (data.consumeWear ? stacks * data.wearBurstPerStack : 0));
            raw *= (1 + bonus / 100f) * fx.ConsumeWetMultiplier();
            float healthBefore = enemy.currentHP;
            float expected = enemy.CalculatePlayerDamage(player, raw, ignore);
            for (int hit = 0; hit < data.hitCount && Living(enemy); hit++)
            { enemy.TakePlayerDamage(player, raw / data.hitCount, ignore); LastDamageTicks++; }
            LastHitCount++;
            if (Living(enemy) && settlement > 0) enemy.TakeResolvedDamage(settlement);
            if (Living(enemy))
            {
                if (data.armorReductionPercent > 0) fx.ApplyArmorReduction(data.armorReductionPercent + stacks * data.armorReductionPerWear, data.effectDuration);
                if (data.wearStacks > 0) fx.AddWear(data.wearStacks, attack * player.GetBossDamageMultiplier(enemy.isBoss), player.GetFinalArmorIgnoreRate(), data.refreshWear);
                float threshold = enemy.isBoss ? data.executeBossPercent : enemy.GetComponent<EliteMonster>() != null ? data.executeElitePercent : data.executeNormalPercent;
                if (threshold > 0 && enemy.currentHP <= enemy.maxHP * threshold / 100f)
                { executed = true; enemy.TakeResolvedDamage(enemy.currentHP); }
            }
            QuestManager.Instance?.ReportHit(data, observation, executed);
            if (enemy.IsDead) { killedCount++; if (observation != null && observation.full) fullKilled++; }
            killed |= enemy.IsDead;
            if (data.behavior == SkillBehavior.Chain)
            {
                if (!enemy.IsDead) break;
                float unused = chainPower * Mathf.Clamp01(1 - healthBefore / Mathf.Max(expected, .0001f));
                chainPower = Mathf.Min(scaled * data.damageMultiplier, unused * data.chainCarryRate + scaled * data.chainBaseMultiplier);
            }
        }
        QuestManager.Instance?.ReportSweepResult(data, killedCount, fullKilled, groupAliveBefore);
        if (data.category == SkillCategory.Wipe) lastWipeTarget = primary;
        if (data.category == SkillCategory.Sweep && killed)
            cooldowns[data.skillId] = Mathf.Max(0, GetCooldown(data.skillId) - player.TreeBonus(SkillPassive.SweepKillCooldown));
    }

    void Cast(SkillData data, EnemyStats primary, int direction)
    {
        LastHitCount = LastDamageTicks = 0;
        affectedTargets.Clear();
        SelectTargets(data, primary, direction);
        if (data.behavior == SkillBehavior.Shield)
        {
            ShieldAmount = player.GetFinalMaxHP() * data.shieldMaxHPPercent / 100f;
            ShieldRemaining = data.effectDuration;
            return;
        }
        if (data.behavior == SkillBehavior.Detergent)
        {
            foreach (var enemy in targets)
            {
                float duration = data.effectDuration * (1f + player.TreeBonus(SkillPassive.WetDuration) / 100f);
                var effects = Effects(enemy);
                if (data.damageMultiplier > 0)
                {
                    float rawSpray = player.RollAttackDamage() * data.damageMultiplier / data.hitCount;
                    for (int hit = 0; hit < data.hitCount && Living(enemy); hit++)
                    { enemy.TakePlayerDamage(player, rawSpray, player.GetFinalArmorIgnoreRate()); LastDamageTicks++; }
                }
                if (Living(enemy))
                {
                    effects.ApplyWet(data.wetDamageBonusPercent + player.TreeBonus(SkillPassive.WetBonus), duration);
                    if (data.attackReductionPercent > 0) effects.ApplyAttackReduction(data.attackReductionPercent, duration);
                }
                affectedTargets.Add(enemy);
            }
            LastHitCount = affectedTargets.Count;
            float coating = player.TreeBonus(SkillPassive.SprayShield);
            if (coating > 0 && coatingCooldown <= 0)
            {
                ShieldAmount = Mathf.Max(ShieldAmount, player.GetFinalMaxHP() * coating / 100f);
                ShieldRemaining = Mathf.Max(ShieldRemaining, 3f);
                coatingCooldown = 8f;
            }
        }
        else
        {
            float raw = player.RollAttackDamage() * data.damageMultiplier;
            raw *= 1f + player.TreeBonus(data.category == SkillCategory.Sweep ? SkillPassive.SweepDamage : SkillPassive.WipeDamage) / 100f;
            if (data.category == SkillCategory.Sweep && targets.Count >= 2)
                raw *= 1f + player.TreeBonus(SkillPassive.MultiTargetDamage) / 100f;
            bool killed = false;
            foreach (var enemy in targets)
            {
                if (!Living(enemy)) continue;
                if (data.behavior == SkillBehavior.ArmorStrip)
                    Effects(enemy).ApplyArmorReduction(data.armorReductionPercent, data.effectDuration);
                float wet = enemy.GetComponent<EnemySkillEffects>()?.ConsumeWetMultiplier() ?? 1f;
                int hits = data.hitCount;
                float targetRaw = raw;
                if (data.category == SkillCategory.Wipe)
                {
                    float bonus = (enemy.isBoss || enemy.GetComponent<EliteMonster>() != null) ? player.TreeBonus(SkillPassive.EliteDamage) : 0;
                    if (lastWipeTarget == enemy) bonus += player.TreeBonus(SkillPassive.SameTargetDamage);
                    targetRaw *= 1f + bonus / 100f;
                }
                float healthBefore = enemy.currentHP;
                float expected = enemy.CalculatePlayerDamage(player, targetRaw * wet / hits, player.GetFinalArmorIgnoreRate());
                for (int i = 0; i < hits && Living(enemy); i++)
                {
                    enemy.TakePlayerDamage(player, targetRaw * wet / hits, player.GetFinalArmorIgnoreRate());
                    LastDamageTicks++;
                }
                affectedTargets.Add(enemy);
                LastHitCount++;
                killed |= enemy.IsDead;
                if (data.behavior == SkillBehavior.Chain)
                {
                    if (!enemy.IsDead || expected <= healthBefore) break;
                    // Carry only unused pre-mitigation power, not a fresh full hit or another crit roll.
                    raw *= Mathf.Clamp01(1f - healthBefore / expected);
                }
            }
            if (data.category == SkillCategory.Wipe) lastWipeTarget = primary;
            if (data.category == SkillCategory.Sweep && killed)
                cooldowns[data.skillId] = Mathf.Max(0, GetCooldown(data.skillId) - player.TreeBonus(SkillPassive.SweepKillCooldown));
        }
    }

    public bool DevelopmentCast(string id)
    {
        if (!DevelopmentPointsAvailable || !isActiveAndEnabled || !EnsureInitialized() ||
            player.currentHP <= 0 || IsCasting ||
            (StageManager.Instance != null && StageManager.Instance.IsTransitioning)) return false;
        SkillData data = catalog.Find(id);
        if (data == null || (!IgnoreCooldown && GetCooldown(id) > 0)) return false;
        EnemyStats primary = null;
        float nearest = float.PositiveInfinity;
        foreach (var enemy in FindObjectsByType<EnemyStats>())
        {
            if (!Living(enemy)) continue;
            float distance = (enemy.transform.position - transform.position).sqrMagnitude;
            if (distance < nearest) { nearest = distance; primary = enemy; }
        }
        if (primary == null && data.behavior != SkillBehavior.Shield) return false;
        int direction = primary != null && primary.transform.position.x < transform.position.x ? -1 : 1;
        Transform target = data.behavior == SkillBehavior.Shield ? transform : primary.transform;
        if (!BeginSkill(data, primary, direction, target)) return false;
        cooldowns[id] = IgnoreCooldown ? 0 : data.cooldown * player.GetPetCooldownMultiplier() *
            (data.category == SkillCategory.Spray ? 1 - Mathf.Clamp(player.TreeBonus(SkillPassive.SprayCooldown), 0, 25) / 100f : 1);
        if (data.actionDuration <= 0) ScheduleImpact(data, primary, direction);
        LastCastId = id;
        CastCount++;
        return true;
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
