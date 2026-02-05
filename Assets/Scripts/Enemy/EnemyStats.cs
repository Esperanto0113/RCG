using UnityEngine;

public class EnemyStats : MonoBehaviour
{
    [Header("기본 정보")]
    public string enemyName;
    public int enemyLevel = 1;

    [Header("전투")]
    public float maxHP = 500f;
    public float currentHP;
    public float attackPower = 110f;

    [Header("방어력 (퍼센트)")]
    public float defenseRate = 0f;

    [Header("보상")]
    public float rewardGold = 3f;
    public float rewardExp = 5f;

    // ===== 내부 상태 =====
    bool isDead = false;   // ★ 사망 중복 방지 플래그

    void Awake()
    {
        currentHP = maxHP;
        Debug.Log($"[Enemy] {enemyName} 생성");
    }

    public void TakeDamage(float attackPower, float armorIgnoreRate)
    {
        if (isDead) return;   // ★ 이미 죽었으면 추가 처리 금지

        float effectiveDefense =
            defenseRate - (defenseRate * armorIgnoreRate / 100f);

        float finalDamage =
            attackPower - (attackPower * effectiveDefense / 100f);

        currentHP -= finalDamage;

        Debug.Log($"[Enemy HIT] {enemyName} -{finalDamage} HP:{currentHP}/{maxHP}");

        if (currentHP <= 0f)
        {
            OnDeath();
        }
    }

    void OnDeath()
    {
        if (isDead) return;   // ★ 중복 사망 방지
        isDead = true;

        Debug.Log($"[Enemy] {enemyName} 사망");

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            PlayerStats stats = player.GetComponent<PlayerStats>();
            PlayerController controller = player.GetComponent<PlayerController>();

            if (stats != null)
            {
                stats.gold += rewardGold;
                stats.AddExp(rewardExp);
            }

            Debug.Log($"[보상] 골드:{rewardGold} EXP:{rewardExp}");

            if (controller != null)
            {
                controller.ExitBattle();
            }
        }

        Destroy(gameObject);
    }
}
