using UnityEngine;

// 역할: 적의 체력/방어/보상 정보를 들고, 피격과 사망 처리를 담당합니다.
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

    [Header("디버그")]
    public bool logLifecycle = false;
    public bool logCombatDetails = false;

    public EnemySpawner spawner;
    // ===== 내부 상태 =====
    bool isDead = false;   // ★ 사망 중복 방지 플래그

    void Awake()
    {
        currentHP = maxHP;
        LogLifecycle($"[Enemy] {enemyName} 생성");
    }

    public void TakeDamage(float attackPower, float armorIgnoreRate)
    {
        // 플레이어의 방어 무시율을 반영해 최종 피해를 계산합니다.
        if (isDead) return;   // ★ 이미 죽었으면 추가 처리 금지

        float ignoreRatio = Mathf.Clamp01(armorIgnoreRate / 100f);
        float effectiveDefense = Mathf.Max(0f, defenseRate * (1f - ignoreRatio));

        float finalDamage = Mathf.Max(attackPower * (1f - effectiveDefense / 100f), 1f);

        currentHP -= finalDamage;

        LogCombat($"[Enemy HIT] {enemyName} -{finalDamage} HP:{currentHP}/{maxHP}");

        if (currentHP <= 0f)
        {
            OnDeath();
        }
    }

    void OnDeath()
    {
        // 보상 지급과 플레이어 전투 종료를 한 번만 처리합니다.
        if (isDead) return;   // ★ 중복 사망 방지
        isDead = true;

        LogLifecycle($"[Enemy] {enemyName} 사망");

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            PlayerStats stats = player.GetComponent<PlayerStats>();
            PlayerController controller = player.GetComponent<PlayerController>();

            if (stats != null)
            {
                stats.gold += rewardGold;
                stats.AddExp(rewardExp);
                stats.uiManager?.RefreshStatsUI();
            }

            LogLifecycle($"[보상] 골드:{rewardGold} EXP:{rewardExp}");

            if (controller != null)
            {
                controller.ExitBattle();
            }
            //적이 죽었다고 스포너에게 알림
            spawner?.EnemyDead();

            Destroy(gameObject);
        }
    }

    void LogLifecycle(string message)
    {
        if (logLifecycle)
            Debug.Log(message);
    }

    void LogCombat(string message)
    {
        if (logCombatDetails)
            Debug.Log(message);
    }
}
