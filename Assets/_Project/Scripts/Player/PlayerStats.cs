using UnityEngine;

// 역할: 플레이어의 모든 성장 수치와 최종 스탯 계산을 담당하는 중심 데이터입니다.
public class PlayerStats : MonoBehaviour
{
    [Header("골드 강화 비용")]
    [Min(0f)] public float baseGoldUpgradeCost = 1f;
    [Min(1f)] public float goldUpgradeCostGrowth = 1.1f;

    public float GetGoldUpgradeCost(int upgradeLevel) =>
        Mathf.Floor(baseGoldUpgradeCost * Mathf.Pow(goldUpgradeCostGrowth, upgradeLevel));

    /* ================= 레벨 ================= */

    public int level = 1;
    public float currentExp = 0f;
    public float maxExp = 100f;

    [Header("경험치 성장")]
    [Tooltip("레벨업할 때마다 다음 레벨에 필요한 경험치에 적용할 복리 성장률입니다.")]
    [Min(1f)] public float expRequirementGrowth = 1.15f;

    /* ================= 자유 포인트 ================= */

    public int freeStatPoint = 0;

    /* ================= 재화 ================= */

    public float gold = 0f;

    [Header("골드 획득량")]
    [Tooltip("적 처치 및 스테이지 클리어로 받는 골드에 적용되는 비율입니다.")]
    [Min(0f)] public float goldGainPercent = 100f;
    public int goldGainLevel = 0;

    [Header("경험치 획득량")]
    [Tooltip("적 처치 및 스테이지 클리어로 받는 경험치에 적용되는 비율입니다.")]
    [Min(0f)] public float expGainPercent = 100f;
    public int expGainLevel = 0;

    /* ================= 공격력 ================= */

    public float baseAttackPower = 5f;
    public float levelAttackPower = 0f;
    public float goldAttackPower = 0f;
    public int goldAttackPowerLevel = 0;

    /* ================= 공격속도 ================= */

    public float baseAttackSpeed = 1f;
    public float levelAttackSpeed = 0f;
    public float goldAttackSpeed = 0f;
    public int goldAttackSpeedLevel = 0;

    /* ================= 체력 / 방어 ================= */

    public float maxHP = 100f;
    public float currentHP;
    public float defense = 5f;

    /* ================= 체력 재생 ================= */

    public float baseHPRegen = 1f;
    public float levelHPRegen = 0f;
    public float goldHPRegen = 0f;
    public int goldHPRegenLevel = 0;

    /* ================= 보조 스탯 ================= */

    public float criticalChance = 0f;
    public int goldCriticalChanceLevel = 0;

    public float criticalDamage = 100f;
    public int goldCriticalDamageLevel = 0;

    public float armorIgnoreRate = 0f;
    public int goldArmorIgnoreLevel = 0;

    /* ================= 장비 보너스 ================= */

    public EquipmentStatBonus equipmentBonus = new EquipmentStatBonus();
    public float PetShield { get; private set; }
    float petShieldTime;
    public float PetShieldCapacity => GetFinalMaxHP() * PetBonus(PetBuff.Shield) / 100f;
    public float GetPetCooldownMultiplier() => 1 - Mathf.Clamp(PetBonus(PetBuff.CooldownReduction), 0, 50) / 100f;
    public float GetBossDamageMultiplier(bool isBoss) => isBoss ? 1 + PetBonus(PetBuff.BossDamage) / 100f : 1;
    // Reserved integration point; no special currency is awarded until that system exists.
    public float GetSpecialCurrencyGainMultiplier() => 1 + PetBonus(PetBuff.SpecialCurrency) / 100f;
    public float GetEquipmentDropChance(float baseChance) => Mathf.Clamp(baseChance * (1 + PetBonus(PetBuff.EquipmentDrop) / 100f), 0, 100);
    public void TickPetShield(float deltaTime)
    {
        if (currentHP <= 0 || deltaTime <= 0 || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
        if (PetShieldCapacity <= 0) { PetShield = 0; petShieldTime = 0; return; }
        petShieldTime += deltaTime;
        PetShield = Mathf.Min(PetShield, PetShieldCapacity);
        if (petShieldTime >= PetCatalog.ShieldRefillSeconds)
        {
            petShieldTime %= PetCatalog.ShieldRefillSeconds;
            PetShield = PetShieldCapacity; // Refresh, never stack.
        }
    }

    readonly float[] petBonuses = new float[System.Enum.GetValues(typeof(PetBuff)).Length];
    public float PetBonus(PetBuff effect) => petBonuses[(int)effect];
    public void SetPetBonuses(PetCollection collection)
    {
        float ratio = Mathf.Clamp01(currentHP / Mathf.Max(1, GetFinalMaxHP()));
        foreach (PetBuff effect in System.Enum.GetValues(typeof(PetBuff)))
            petBonuses[(int)effect] = collection != null ? collection.Bonus(effect) : 0;
        currentHP = GetFinalMaxHP() * ratio;
        PetShield = Mathf.Min(PetShield, PetShieldCapacity);
        if (PetShieldCapacity <= 0) petShieldTime = 0;
    }

    readonly float[] treeBonuses = new float[System.Enum.GetValues(typeof(SkillPassive)).Length];

    public float TreeBonus(SkillPassive effect) => treeBonuses[(int)effect];

    public void SetSkillTreeBonuses(SkillTreeProgress progress)
    {
        float ratio = Mathf.Clamp01(currentHP / Mathf.Max(1, GetFinalMaxHP()));
        foreach (SkillPassive effect in System.Enum.GetValues(typeof(SkillPassive)))
            treeBonuses[(int)effect] = progress != null ? progress.Bonus(effect) : 0;
        currentHP = GetFinalMaxHP() * ratio;
    }

    public float GetMoveSpeedMultiplier() => 1f + TreeBonus(SkillPassive.MoveSpeed) / 100f;

    void Awake()
    {
        // Scene serialization can retain the old balance even after field defaults change.
        // Each fresh player starts from the current baseline; runtime upgrades still apply normally.
        baseAttackPower = 5f;
        maxHP = 100f;
        criticalChance = 0f;
        criticalDamage = 100f;
        currentHP = GetFinalMaxHP();
    }

    void Start()
    {
        if (GetComponent<QuestManager>() == null) gameObject.AddComponent<QuestManager>();
    }

    void Update()
    {
        RegenerateHP();
    }

    /* ================= 최종 스탯 ================= */

    EquipmentStatBonus GetEquipmentBonus()
    {
        if (equipmentBonus == null)
            equipmentBonus = new EquipmentStatBonus();

        return equipmentBonus;
    }

    public float GetFinalAttackPower()
        => (baseAttackPower + levelAttackPower + goldAttackPower + GetEquipmentBonus().attackPower) * (1f + (TreeBonus(SkillPassive.Attack) + PetBonus(PetBuff.Attack)) / 100f);

    public float GetFinalAttackSpeed()
        => (baseAttackSpeed + levelAttackSpeed + goldAttackSpeed + GetEquipmentBonus().attackSpeed) * (1f + ((GetComponent<PlayerSkillManager>()?.AttackSpeedBuff ?? 0f) + PetBonus(PetBuff.AttackSpeed)) / 100f);

    public float GetFinalHPRegen()
        => (baseHPRegen + levelHPRegen + goldHPRegen + GetEquipmentBonus().hpRegen) * (1f + (TreeBonus(SkillPassive.HPRegen) + PetBonus(PetBuff.HPRegen)) / 100f);

    public float GetFinalMaxHP()
        => (maxHP + GetEquipmentBonus().maxHP) * (1f + (TreeBonus(SkillPassive.MaxHP) + PetBonus(PetBuff.MaxHP)) / 100f);

    public float GetFinalDefense()
        => (defense + GetEquipmentBonus().defense) * (1f + (TreeBonus(SkillPassive.Defense) + PetBonus(PetBuff.Defense)) / 100f);

    public float GetFinalCriticalChance()
        => Mathf.Clamp(criticalChance + PetBonus(PetBuff.CriticalChance) + GetEquipmentBonus().criticalChance + TreeBonus(SkillPassive.CriticalChance) + (GetComponent<PlayerSkillManager>()?.CriticalChanceBuff ?? 0f), 0, 100);

    public float GetFinalCriticalDamage()
        => criticalDamage + PetBonus(PetBuff.CriticalDamage) + GetEquipmentBonus().criticalDamage + TreeBonus(SkillPassive.CriticalDamage) + (GetComponent<PlayerSkillManager>()?.CriticalDamageBuff ?? 0f);

    public float GetFinalArmorIgnoreRate()
        => Mathf.Clamp(armorIgnoreRate + GetEquipmentBonus().armorIgnoreRate + TreeBonus(SkillPassive.ArmorIgnore), 0, 100);

    public float GetGoldGainMultiplier()
        => (goldGainPercent + TreeBonus(SkillPassive.Gold) + PetBonus(PetBuff.Gold)) / 100f;

    public float GetExpGainMultiplier()
        => (expGainPercent + TreeBonus(SkillPassive.Experience) + PetBonus(PetBuff.Experience)) / 100f;

    // 모든 골드 보상은 이 메서드를 거쳐 골드 획득량 강화가 빠지지 않게 한다.
    public float AddGold(float baseAmount)
    {
        // 소수점 골드를 누적해 낮은 보상에서도 골드 획득량 강화가 정확히 적용되게 한다.
        float earnedGold = Mathf.Max(0f, baseAmount) * GetGoldGainMultiplier();
        gold += earnedGold;

        return earnedGold;
    }

    public void SetEquipmentBonus(EquipmentStatBonus bonus)
    {
        // 장비로 최대 체력이 바뀌어도 현재 HP 비율은 유지한다.
        float oldMaxHP = Mathf.Max(GetFinalMaxHP(), 1f);
        float hpRatio = Mathf.Clamp01(currentHP / oldMaxHP);

        equipmentBonus = bonus ?? new EquipmentStatBonus();

        float newMaxHP = GetFinalMaxHP();
        currentHP = Mathf.Clamp(newMaxHP * hpRatio, 0f, newMaxHP);
    }

    /* ================= 체력 재생 ================= */

    void RegenerateHP()
    {
        float finalMaxHP = GetFinalMaxHP();

        if (currentHP <= 0f || currentHP >= finalMaxHP) return;

        currentHP += GetFinalHPRegen() * Time.deltaTime;
        currentHP = Mathf.Clamp(currentHP, 0f, finalMaxHP);
    }

    /* ================= 공격 계산 ================= */

    public bool LastAttackWasCritical { get; private set; }

    public float RollAttackDamage()
    {
        // 기본 공격력에 치명타 확률/피해량을 반영해 이번 공격 데미지를 뽑습니다.
        float damage = GetFinalAttackPower();

        LastAttackWasCritical = Random.Range(0f, 100f) < GetFinalCriticalChance();
        if (LastAttackWasCritical)
            damage *= GetFinalCriticalDamage() / 100f;

        return damage;
    }

    /* ================= 피격 ================= */

    public void TakeDamage(float enemyAttack)
    {
        if (currentHP <= 0f) return;
        // 방어력을 적용하되 최소 1 피해는 들어오게 합니다.
        float damage = Mathf.Max(enemyAttack - GetFinalDefense(), 1f);
        damage *= 1 - Mathf.Clamp(PetBonus(PetBuff.DamageReduction), 0, 50) / 100f;
        var skills = GetComponent<PlayerSkillManager>();
        if (skills != null) damage = skills.AbsorbDamage(damage);
        float absorbed = Mathf.Min(damage, PetShield);
        PetShield -= absorbed;
        damage -= absorbed;
        currentHP -= damage;

        if (currentHP <= 0f)
        {
            PetShield = 0; petShieldTime = 0;
            GetComponent<PlayerController>()?.OnDeath();
        }
    }

    /* ================= 경험치 ================= */

    public float AddExp(float baseAmount, bool eliteOrBoss = false)
    {
        // 경험치가 여러 레벨 분량으로 들어와도 while로 한 번에 처리합니다.
        float earnedExp = Mathf.Max(0f, baseAmount) * (GetExpGainMultiplier() +
            (eliteOrBoss ? TreeBonus(SkillPassive.EliteExperience) / 100f : 0));
        AddFixedExp(earnedExp);
        return earnedExp;
    }

    public void AddFixedExp(float amount)
    {
        if (float.IsNaN(amount) || float.IsInfinity(amount) || amount <= 0) return;
        currentExp += amount;

        while (currentExp >= maxExp && maxExp > 0 && !float.IsInfinity(maxExp))
        {
            currentExp -= maxExp;
            LevelUp();
        }

    }

    void LevelUp()
    {
        // 다수 타격 후 늦게 들어온 처치 경험치가 패배 중인 플레이어를 되살리지 않게 합니다.
        bool wasAlive = currentHP > 0f;
        level++;
        freeStatPoint += 10;

        // 적 경험치 보상 성장률보다 높게 잡아, 투자 없이 자동 진행이 가속되지 않게 한다.
        maxExp = Mathf.Floor(maxExp * expRequirementGrowth);
        maxHP = Mathf.Floor(maxHP * 1.1f);
        if (wasAlive)
            currentHP = GetFinalMaxHP();
    }

    /* ================= 자유 스탯 강화 ================= */

    public void AddAttackPower()
    {
        if (freeStatPoint <= 0) return;
        freeStatPoint--;
        levelAttackPower += 1f;
        QuestManager.Instance?.Report("growth");
    }

    public void AddAttackSpeed()
    {
        if (freeStatPoint <= 0) return;
        freeStatPoint--;
        levelAttackSpeed += 0.01f;
        QuestManager.Instance?.Report("growth");
    }

    public void AddHPRegen()
    {
        if (freeStatPoint <= 0) return;
        freeStatPoint--;
        levelHPRegen += 0.1f;
        QuestManager.Instance?.Report("growth");
    }

    /* ================= 골드 강화 ================= */

    bool TryGoldUpgrade(ref float stat, ref int level, float cost, float add)
    {
        // 골드 강화 공통 처리: 비용 확인, 골드 차감, 스탯 증가, UI 갱신.
        if (gold < cost) return false;

        gold -= cost;
        stat += add;
        level++;
        QuestManager.Instance?.Report("growth");

        return true;
    }

    public bool UpgradeAttackPower(float cost)
        => TryGoldUpgrade(ref goldAttackPower, ref goldAttackPowerLevel, cost, 5f);

    public bool UpgradeAttackSpeed(float cost)
        => TryGoldUpgrade(ref goldAttackSpeed, ref goldAttackSpeedLevel, cost, 0.02f);

    public bool UpgradeHPRegen(float cost)
        => TryGoldUpgrade(ref goldHPRegen, ref goldHPRegenLevel, cost, 0.2f);

    public bool UpgradeCriticalChance(float cost)
        => TryGoldUpgrade(ref criticalChance, ref goldCriticalChanceLevel, cost, 1f);

    public bool UpgradeCriticalDamage(float cost)
        => TryGoldUpgrade(ref criticalDamage, ref goldCriticalDamageLevel, cost, 5f);

    public bool UpgradeArmorIgnore(float cost)
        => TryGoldUpgrade(ref armorIgnoreRate, ref goldArmorIgnoreLevel, cost, 1f);

    public bool UpgradeGoldGain(float cost)
        => TryGoldUpgrade(ref goldGainPercent, ref goldGainLevel, cost, 10f);

    public bool UpgradeExpGain(float cost)
        => TryGoldUpgrade(ref expGainPercent, ref expGainLevel, cost, 10f);
}
