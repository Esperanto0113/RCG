using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    /* =========================
     * 레벨 / 경험치
     * ========================= */
    [Header("레벨 / 경험치")]
    public int level = 1;
    public float currentExp = 0f;
    public float maxExp = 100f;

    [Header("재화")]
    public float gold = 0f;

    [Header("자유 스탯 포인트")]
    public int statPoints = 0;
    public int statPointsPerLevel = 5;

    /* =========================
     * 공격력
     * ========================= */
    [Header("공격력")]
    public float baseAttackPower = 100f;     // 캐릭터 기본
    public float levelAttackPower = 0f;      // 레벨업/포인트
    public float goldAttackPower = 0f;       // 골드 강화

    /* =========================
     * 공격 속도
     * ========================= */
    [Header("공격 속도")]
    public float baseAttackSpeed = 1f;
    public float levelAttackSpeed = 0f;
    public float goldAttackSpeed = 0f;

    /* =========================
     * 체력 / 방어
     * ========================= */
    [Header("체력 / 방어")]
    public float maxHP = 1000f;
    public float currentHP;
    public float defenseRate = 0f; // 퍼센트 방어율

    /* =========================
     * 보조 스탯
     * ========================= */
    [Header("보조 스탯")]
    [Range(0f, 100f)]
    public float criticalChance = 0f;
    public float criticalDamage = 150f;
    public float armorIgnoreRate = 0f;

    void Awake()
    {
        currentHP = maxHP;
        Debug.Log($"[PlayerStats] 초기화 | 최종 공격력:{GetFinalAttackPower()}");
    }

    /* =========================
     * 최종 스탯 계산
     * ========================= */
    public float GetFinalAttackPower()
    {
        return baseAttackPower + levelAttackPower + goldAttackPower;
    }

    public float GetFinalAttackSpeed()
    {
        return baseAttackSpeed + levelAttackSpeed + goldAttackSpeed;
    }

    /* =========================
     * 경험치 / 레벨업
     * ========================= */
    public void AddExp(float amount)
    {
        currentExp += amount * level * 20f;
        Debug.Log($"[EXP] +{amount} ({currentExp}/{maxExp})");

        while (currentExp >= maxExp)
        {
            currentExp -= maxExp;
            LevelUp();
        }
    }

    void LevelUp()
    {
        level++;
        statPoints += statPointsPerLevel;

        maxExp = Mathf.Floor(maxExp * 1.1f);
        maxHP = Mathf.Floor(maxHP * 1.1f);
        currentHP = maxHP;

        Debug.Log($"[LEVEL UP] Lv.{level} | 포인트 +{statPointsPerLevel}");
    }

    /* =========================
     * 스탯 투자 (자유 포인트)
     * ========================= */
    public void AddLevelAttackPower(float value)
    {
        if (!UsePoint()) return;
        levelAttackPower += value;
        LogAttackPower();
    }

    public void AddLevelAttackSpeed(float value)
    {
        if (!UsePoint()) return;
        levelAttackSpeed += value;
        LogAttackSpeed();
    }

    public void AddDefenseRate(float value)
    {
        if (!UsePoint()) return;
        defenseRate += value;
        Debug.Log($"[DEF] 방어력 증가 → {defenseRate}%");
    }

    public void AddMaxHP(float value)
    {
        if (!UsePoint()) return;
        maxHP += value;
        currentHP = maxHP;
        Debug.Log($"[HP] 최대 체력 증가 → {maxHP}");
    }

    bool UsePoint()
    {
        if (statPoints <= 0)
        {
            Debug.Log("[STAT] 포인트 부족");
            return false;
        }
        statPoints--;
        return true;
    }

    /* =========================
     * 골드 강화
     * ========================= */
    public void UpgradeAttackPowerWithGold(float value, float cost)
    {
        if (gold < cost) return;

        gold -= cost;
        goldAttackPower += value;

        Debug.Log($"[GOLD 강화] 공격력 +{value} (골드 강화 누적:{goldAttackPower})");
        LogAttackPower();
    }

    public void UpgradeAttackSpeedWithGold(float value, float cost)
    {
        if (gold < cost) return;

        gold -= cost;
        goldAttackSpeed += value;

        Debug.Log($"[GOLD 강화] 공격속도 +{value} (골드 강화 누적:{goldAttackSpeed})");
        LogAttackSpeed();
    }

    /* =========================
     * 전투
     * ========================= */
    public float RollAttackDamage()
    {
        float damage = GetFinalAttackPower();

        if (Random.Range(0f, 100f) <= criticalChance)
        {
            damage *= (criticalDamage / 100f);
            Debug.Log($"[CRIT] 치명타 발생! 데미지:{damage}");
        }

        return damage;
    }

    /* =========================
     * 로그 유틸
     * ========================= */
    void LogAttackPower()
    {
        Debug.Log($"[ATK] 기본:{baseAttackPower} | 레벨:{levelAttackPower} | 골드:{goldAttackPower} → 최종:{GetFinalAttackPower()}");
    }

    void LogAttackSpeed()
    {
        Debug.Log($"[SPD] 기본:{baseAttackSpeed} | 레벨:{levelAttackSpeed} | 골드:{goldAttackSpeed} → 최종:{GetFinalAttackSpeed()}");
    }
}
