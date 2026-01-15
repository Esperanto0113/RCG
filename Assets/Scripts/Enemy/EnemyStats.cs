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

    [Header("방어력 (퍼센트)")] // 퍼센티지 만큼 피해가 감소
    public float defenseRate = 0f;

    [Header("보상")]
    public float rewardGold = 3f;
    public float rewardExp = 5f;

    void Awake() // 초기화
    {
        currentHP = maxHP;
        Debug.Log($"[Enemy] {enemyName} 생성");
    }

    public void TakeDamage(float attackPower, float armorIgnoreRate) // 받는 데미지 계산(식은 여기 있는데 불러서 작동하는건 컨트롤러가 함)
    {
        float effectiveDefense =
            defenseRate - (defenseRate * armorIgnoreRate / 100f); // 방어력과 방어무시로 감소되는 데미지 계산

        float finalDamage =
            attackPower - (attackPower * effectiveDefense / 100f); // 최종 데미지 계산

        currentHP -= finalDamage;

        Debug.Log($"[Enemy HIT] {enemyName} -{finalDamage} HP:{currentHP}/{maxHP}");

        if (currentHP <= 0f)
        {
            OnDeath();
        }
    }

    void OnDeath()
    {
        Debug.Log($"[Enemy] {enemyName} 사망");

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            PlayerStats stats = player.GetComponent<PlayerStats>();
            PlayerController controller = player.GetComponent<PlayerController>();

            stats.gold += rewardGold; // 보상지급
            stats.AddExp(rewardExp);

            Debug.Log($"[보상] 골드:{rewardGold} EXP:{rewardExp}");

            controller.ExitBattle(); // 전투 종료
        }

        Destroy(gameObject);
    }
}
