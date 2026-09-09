using UnityEngine;
using System.Collections;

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

    [Header("장비 드롭")]
    [Tooltip("보스는 EquipmentRewardManager의 보스 드롭 확률을 사용합니다.")]
    public bool isBoss = false;

    [Header("디버그")]
    public bool logLifecycle = false;
    public bool logCombatDetails = false;

    public EnemySpawner spawner;
    // ===== 내부 상태 =====
    bool isDead = false;   // ★ 사망 중복 방지 플래그

    public bool IsDead => isDead;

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
        if (isDead) return;
        isDead = true;
        currentHP = 0f;

        // 모습은 잠시 남기되, 사망 판정과 반격 중단은 즉시 처리합니다.
        GetComponent<EnemyController>()?.StopAttack();

        LogLifecycle($"[Enemy] {enemyName} 사망");

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        CleanerSpriteAnimator attackAnimator = player != null
            ? player.GetComponent<CleanerSpriteAnimator>()
            : null;

        StartCoroutine(FinishDeathAfterAttack(player, attackAnimator));
    }

    IEnumerator FinishDeathAfterAttack(GameObject player, CleanerSpriteAnimator attackAnimator)
    {
        // 고정 지연 대신 실제 공격 완료를 기다려 공격 속도가 바뀌어도 맞춥니다.
        // 플레이어/애니메이터가 없어지거나 비활성화되면 기다림을 끝냅니다.
        while (attackAnimator != null && attackAnimator.isActiveAndEnabled && attackAnimator.IsAttacking)
            yield return null;

        if (player != null)
        {
            PlayerStats stats = player.GetComponent<PlayerStats>();
            PlayerController controller = player.GetComponent<PlayerController>();

            if (stats != null)
            {
                float earnedGold = stats.AddGold(rewardGold);
                float earnedExp = stats.AddExp(rewardExp);

                LogLifecycle($"[보상] 골드:{earnedGold} EXP:{earnedExp}");
            }

            GiveEquipmentReward(player);

            if (controller != null)
            {
                controller.ExitBattle();
            }
        }

        // 플레이어가 없어도 적은 정상적으로 처리
        spawner?.EnemyDead();
        Destroy(gameObject);
    }

    void GiveEquipmentReward(GameObject player)
    {
        EquipmentRewardManager rewardManager = player.GetComponent<EquipmentRewardManager>();
        if (rewardManager == null) return;

        int stageLevel = StageManager.Instance != null ? StageManager.Instance.currentStage : 1;
        OwnedEquipment reward = rewardManager.TryDropEquipment(stageLevel, isBoss);

        if (reward?.data != null)
            Debug.Log($"[장비 획득] {reward.data.equipmentName} ({reward.data.grade})");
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
