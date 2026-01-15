using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    [Header("레벨")]
    public int level = 1;
    public float currentExp = 0f;
    public float maxExp = 100f;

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

    void Awake() // 초기화
    {
        currentHP = maxHP;
        Debug.Log("[PlayerStats] 초기화 완료");
    }

    void Start()
    {
        SaveManager.LoadPlayer(this);
    }


    void Update() // 프라임마다 체력 재생
    {
        RegenerateHP();
    }

    /* ================= 체력 재생 ================= */

    void RegenerateHP() 
    {
        if (currentHP <= 0f) return;
        if (currentHP >= maxHP) return;

        float regen = GetFinalHPRegen() * Time.deltaTime; // 초당 재생량 계산
        currentHP += regen; // 현재 체력에 추가
        currentHP = Mathf.Clamp(currentHP, 0f, maxHP); // 최대체력 초과 방지 

       //Debug.Log($"[HP REGEN] +{regen:F2} | HP {currentHP:F1}/{maxHP}");
    }

    public float GetFinalHPRegen() // 최종 채력 계산량(두개로 나누는게 나중에 장비효과 같은거 추가할 때 편함)
    {
        return baseHPRegen + levelHPRegen;
    }

    /* ================= 공격 ================= */

    public float GetFinalAttackPower() // 최종 공격력 계산
    {
        return baseAttackPower + levelAttackPower;
    }

    public float GetFinalAttackSpeed() // 최종 공속 계산
    {
        return baseAttackSpeed + levelAttackSpeed;
    }

    public float RollAttackDamage() // 치명타를 포함한 데미지 계산
    {
        float damage = GetFinalAttackPower();

        if (Random.Range(0f, 100f) <= criticalChance) // 치확
        {
            damage *= criticalDamage / 100f; // 치피적용
            Debug.Log($"[CRIT] 치명타 발생! {damage}");
        }

        return damage;
    }

    /* ================= 피격 ================= */

    public void TakeDamage(float enemyAttack) // 받는 게미지 계산
    {
        float finalDamage = enemyAttack - defense; // 단순 계산 적 공격력 - 플레이어 방어력
        currentHP -= finalDamage;

        Debug.Log(
            $"[피격] 적ATK:{enemyAttack} DEF:{defense} → 피해:{finalDamage} | HP:{currentHP}/{maxHP}"
        );

        if (currentHP <= 0f)
        {
            Debug.Log("[플레이어 사망]");
            GetComponent<PlayerController>()?.OnDeath();
        }
    }

    /* ================= 경험치 ================= */

    public void AddExp(float amount) // 경험치 추가
    {
        currentExp += amount;
        Debug.Log($"[EXP] +{amount} ({currentExp}/{maxExp})");

        while (currentExp >= maxExp)
        {
            currentExp -= maxExp;
            LevelUp();
        }
    }

    void LevelUp() // 레벨업
    {
        level++;

        maxExp = Mathf.Floor(maxExp * 1.1f); // 자동으로 올라가는 스텟들(경험치 체력체젠 공격력 공속) // 나중에 스텟 포인트를 만들면 공격력과 공속은 따로 뺄예정
        maxHP = Mathf.Floor(maxHP * 1.1f);
        currentHP = maxHP;

        levelAttackPower += 5f;
        levelAttackSpeed += 0.05f;
        levelHPRegen += 0.5f;

        Debug.Log(
            $"[LEVEL UP] Lv.{level} | ATK:{GetFinalAttackPower()} | SPD:{GetFinalAttackSpeed()} | REGEN:{GetFinalHPRegen()}"
        );
    }

    /* ================= 저장/불러오기 ================= */
    
    void OnApplicationQuit()
    {
        SaveManager.SavePlayer(this);
    }

    void OnApplicationPause(bool pause)
    {
        if (pause)
        {
            SaveManager.SavePlayer(this);
        }
    }

    [ContextMenu("DEBUG / 강제 저장")]
    void DebugSave()
    {
        SaveManager.SavePlayer(this);
    }

    [ContextMenu("DEBUG / 강제 로드")]
    void DebugLoad()
    {
        SaveManager.LoadPlayer(this);
    }

}
