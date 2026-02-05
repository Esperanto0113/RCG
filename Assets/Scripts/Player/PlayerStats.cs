using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    public UIManager uiManager;

    /* ================= 레벨 ================= */

    public int level = 1;
    public float currentExp = 0f;
    public float maxExp = 100f;

    /* ================= 자유 포인트 ================= */

    public int freeStatPoint = 0;

    /* ================= 재화 ================= */

    public float gold = 0f;

    /* ================= 공격력 ================= */

    public float baseAttackPower = 100f;
    public float levelAttackPower = 0f;
    public float goldAttackPower = 0f;
    public int goldAttackPowerLevel = 0;

    /* ================= 공격속도 ================= */

    public float baseAttackSpeed = 1f;
    public float levelAttackSpeed = 0f;
    public float goldAttackSpeed = 0f;
    public int goldAttackSpeedLevel = 0;

    /* ================= 체력 / 방어 ================= */

    public float maxHP = 1000f;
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

    public float criticalDamage = 150f;
    public int goldCriticalDamageLevel = 0;

    public float armorIgnoreRate = 0f;
    public int goldArmorIgnoreLevel = 0;

    void Awake()
    {
        currentHP = maxHP;
    }

    void Update()
    {
        RegenerateHP();
    }

    /* ================= 최종 스탯 ================= */

    public float GetFinalAttackPower()
        => baseAttackPower + levelAttackPower + goldAttackPower;

    public float GetFinalAttackSpeed()
        => baseAttackSpeed + levelAttackSpeed + goldAttackSpeed;

    public float GetFinalHPRegen()
        => baseHPRegen + levelHPRegen + goldHPRegen;

    /* ================= 체력 재생 ================= */

    void RegenerateHP()
    {
        if (currentHP <= 0f || currentHP >= maxHP) return;

        currentHP += GetFinalHPRegen() * Time.deltaTime;
        currentHP = Mathf.Clamp(currentHP, 0f, maxHP);
    }

    /* ================= 공격 계산 ================= */

    public float RollAttackDamage()
    {
        float damage = GetFinalAttackPower();

        if (Random.Range(0f, 100f) <= criticalChance)
            damage *= criticalDamage / 100f;

        return damage;
    }

    /* ================= 피격 ================= */

    public void TakeDamage(float enemyAttack)
    {
        float damage = Mathf.Max(enemyAttack - defense, 1f);
        currentHP -= damage;

        if (currentHP <= 0f)
            GetComponent<PlayerController>()?.OnDeath();
    }

    /* ================= 경험치 ================= */

    public void AddExp(float amount)
    {
        currentExp += amount;

        while (currentExp >= maxExp)
        {
            currentExp -= maxExp;
            LevelUp();
        }
    }

    void LevelUp()
    {
        level++;
        freeStatPoint += 10;

        maxExp = Mathf.Floor(maxExp * 1.1f);
        maxHP = Mathf.Floor(maxHP * 1.1f);
        currentHP = maxHP;

        uiManager.RefreshStatsUI();
    }

    /* ================= 자유 스탯 강화 ================= */

    public void AddAttackPower()
    {
        if (freeStatPoint <= 0) return;
        freeStatPoint--;
        levelAttackPower += 1f;
        uiManager.RefreshStatsUI();
    }

    public void AddAttackSpeed()
    {
        if (freeStatPoint <= 0) return;
        freeStatPoint--;
        levelAttackSpeed += 0.01f;
        uiManager.RefreshStatsUI();
    }

    public void AddHPRegen()
    {
        if (freeStatPoint <= 0) return;
        freeStatPoint--;
        levelHPRegen += 0.1f;
        uiManager.RefreshStatsUI();
    }

    /* ================= 골드 강화 ================= */

    bool TryGoldUpgrade(ref float stat, ref int level, float cost, float add)
    {
        if (gold < cost) return false;

        gold -= cost;
        stat += add;
        level++;

        uiManager.RefreshStatsUI();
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
}
