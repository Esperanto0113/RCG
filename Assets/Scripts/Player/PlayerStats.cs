using UnityEngine;

public class PlayerStats : MonoBehaviour
{
public UIManager UIManager;

    [Header("레벨")]
    public int level = 1;
    public float currentExp = 0f;
    public float maxExp = 100f;

    [Header("자유 스탯 포인트")]
    public int freeStatPoint = 0;

    [Header("재화")]
    public float gold = 0f;

    [Header("공격력")]
    public float baseAttackPower = 100f;
    public float levelAttackPower = 0f;

    [Header("공격속도")]
    public float baseAttackSpeed = 1f;
    public float levelAttackSpeed = 0f;

    [Header("체력 / 방어")]
    public float maxHP = 1000f;
    public float currentHP;
    public float defense = 5f;

    [Header("체력 재생")]
    public float baseHPRegen = 1f;
    public float levelHPRegen = 0f;

    [Header("보조 스탯")]
    public float criticalChance = 0f;
    public float criticalDamage = 150f;
    public float armorIgnoreRate = 0f;

    void Awake()
    {
        currentHP = maxHP;
        Debug.Log("[PlayerStats] 초기화 완료");
    }

    void Start()
    {
       // SaveManager.LoadPlayer(this);
    }

    void Update()
    {
        RegenerateHP();
    }

    /* ================= 체력 재생 ================= */

    void RegenerateHP()
    {
        if (currentHP <= 0f) return;
        if (currentHP >= maxHP) return;

        float regen = GetFinalHPRegen() * Time.deltaTime;
        currentHP = Mathf.Clamp(currentHP + regen, 0f, maxHP);
    }

    public float GetFinalHPRegen()
    {
        return baseHPRegen + levelHPRegen;
    }

    /* ================= 공격 ================= */

    public float GetFinalAttackPower()
    {
        return baseAttackPower + levelAttackPower;
    }

    public float GetFinalAttackSpeed()
    {
        return baseAttackSpeed + levelAttackSpeed;
    }

    public float RollAttackDamage()
    {
        float damage = GetFinalAttackPower();

        if (Random.Range(0f, 100f) <= criticalChance)
        {
            damage *= criticalDamage / 100f;
            Debug.Log($"[CRIT] 치명타 발생! {damage}");
        }

        return damage;
    }

    /* ================= 피격 ================= */

    public void TakeDamage(float enemyAttack)
    {
        float finalDamage = enemyAttack - defense;
        currentHP -= finalDamage;

        Debug.Log($"[피격] ATK:{enemyAttack} DEF:{defense} → {finalDamage} | HP:{currentHP}/{maxHP}");

        if (currentHP <= 0f)
        {
            Debug.Log("[플레이어 사망]");
            GetComponent<PlayerController>()?.OnDeath();
        }
    }

    /* ================= 경험치 ================= */

    public void AddExp(float amount)
    {
        currentExp += amount;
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
        freeStatPoint += 10;

        maxExp = Mathf.Floor(maxExp * 1.1f);
        maxHP = Mathf.Floor(maxHP * 1.1f);
        currentHP = maxHP;

        Debug.Log($"[LEVEL UP] Lv.{level} | 자유포인트 +10 (총 {freeStatPoint})");
        UIManager.RefreshStatsUI();
    }

    /* ================= 스탯 분배 ================= */

    public bool AddAttackPower()
    {
        if (freeStatPoint <= 0) return false;
        freeStatPoint--;
        levelAttackPower += 1f;
        Debug.Log($"[STAT] 공격력 +1 → {GetFinalAttackPower()}");
        return true;
    }

    public bool AddAttackSpeed()
    {
        if (freeStatPoint <= 0) return false;
        freeStatPoint--;
        levelAttackSpeed += 0.01f;
        Debug.Log($"[STAT] 공격속도 +0.01 → {GetFinalAttackSpeed()}");
        return true;
    }

    public bool AddHPRegen()
    {
        if (freeStatPoint <= 0) return false;
        freeStatPoint--;
        levelHPRegen += 0.1f;
        Debug.Log($"[STAT] 체력재생 +0.1 → {GetFinalHPRegen()}");
        return true;
    }
    
    /* ================= 저장 ================= 

    void OnApplicationQuit()
    {
        SaveManager.SavePlayer(this);
    }

    void OnApplicationPause(bool pause)
    {
        if (pause) SaveManager.SavePlayer(this);
    }*/
}
