using UnityEngine;

public class EnemyStats : MonoBehaviour
{
    [Header("기본 정보")]
    public string enemyName;
    public int enemyLevel = 1;

    [Header("체력")]
    public float maxHP = 500f;
    public float currentHP;

    [Header("방어력 (퍼센트)")]
    public float defenseRate = 0f;

    [Header("보상")]
    public float rewardGold = 3f; // 골드 획득 -> 강화되는 스텟들의 성장 추이 고려해서 조정 필요
    public float rewardExp = 5f; // 이것도

    void Awake()
    {
        currentHP = maxHP;
        Debug.Log($"[Enemy] {enemyName} 생성 | HP:{maxHP} DEF:{defenseRate}%");
    }

    public void TakeDamage(float attackPower, float armorIgnoreRate)
    {
        float effectiveDefense =
            defenseRate - (defenseRate * armorIgnoreRate / 100f);

        if (effectiveDefense >= 100f)
        {
            Debug.Log($"[Enemy] {enemyName} 데미지 무효 (방어율:{effectiveDefense}%)");
            return;
        }

        float blockedDamage = attackPower * (effectiveDefense / 100f);
        float finalDamage = Mathf.Max(attackPower - blockedDamage, 1f);

        currentHP -= finalDamage;

        Debug.Log($"[Enemy] {enemyName} 피해:{finalDamage} | HP:{currentHP}/{maxHP}");

        if (currentHP <= 0f)
        {
            OnDeath();
        }
    }

    void OnDeath()
    {
        Debug.Log($"[Enemy] {enemyName} 처치");

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            PlayerStats stats = player.GetComponent<PlayerStats>();
            PlayerController controller = player.GetComponent<PlayerController>();

            if (stats != null)
            {
                stats.gold += rewardGold;
                stats.AddExp(rewardExp);

                Debug.Log($"[보상] 골드:{rewardGold} EXP:{rewardExp * stats.level * 20}");
            }

            controller?.ExitBattle();
        }

        Destroy(gameObject);
    }
}
