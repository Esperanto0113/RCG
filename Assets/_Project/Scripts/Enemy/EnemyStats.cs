using UnityEngine;
using System.Collections;

// 역할: 적의 체력/방어/보상 정보를 들고, 피격과 사망 처리를 담당합니다.
[RequireComponent(typeof(EnemySpriteAnimator))]
public class EnemyStats : MonoBehaviour
{
    [Header("기본 정보")]
    public string enemyName;
    public int enemyLevel = 1;

    [Header("전투")]
    public float maxHP = 15f;
    public float currentHP;
    public float attackPower = 10f;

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
    public int SpawnGroupIndex { get; private set; } = -1;

    public void AssignSpawnGroup(EnemySpawner owner, int groupIndex)
    {
        spawner = owner;
        SpawnGroupIndex = groupIndex;
    }

    // 배치 간격이나 스킬 사거리와 관계없이 같은 묶음만 함께 타격합니다.
    // 수동 배치된 적들(null 스포너, -1)은 기존처럼 서로 같은 묶음으로 취급합니다.
    public bool SharesSpawnGroup(EnemyStats other) => other != null &&
        spawner == other.spawner && SpawnGroupIndex == other.SpawnGroupIndex;
    // ===== 내부 상태 =====
    bool isDead = false;   // ★ 사망 중복 방지 플래그

    public bool IsDead => isDead;

    void Awake()
    {
        // 기존 씬/프리팹에도 런타임 시각 컴포넌트를 보장합니다.
        if (GetComponent<EnemySpriteAnimator>() == null) gameObject.AddComponent<EnemySpriteAnimator>();
        currentHP = maxHP;
        LogLifecycle($"[Enemy] {enemyName} 생성");
    }

    public float CalculatePlayerDamage(PlayerStats source, float attack, float armorIgnoreRate)
        => CalculateDamage(attack * (source != null ? source.GetBossDamageMultiplier(isBoss) : 1), armorIgnoreRate);

    public void TakePlayerDamage(PlayerStats source, float attack, float armorIgnoreRate)
        => TakeResolvedDamage(CalculatePlayerDamage(source, attack, armorIgnoreRate));

    public void TakeDamage(float attackPower, float armorIgnoreRate)
    {
        // 플레이어의 방어 무시율을 반영해 최종 피해를 계산합니다.
        if (isDead) return;   // ★ 이미 죽었으면 추가 처리 금지

        float finalDamage = CalculateDamage(attackPower, armorIgnoreRate);
        TakeResolvedDamage(finalDamage);
    }

    // Continuous damage is already mitigated and must not restart hit-stun every frame.
    public void TakeResolvedDamage(float finalDamage, bool react = true)
    {
        if (isDead || finalDamage <= 0 || float.IsNaN(finalDamage)) return;
        currentHP -= finalDamage;

        LogCombat($"[Enemy HIT] {enemyName} -{finalDamage} HP:{currentHP}/{maxHP}");

        if (currentHP <= 0f)
        {
            OnDeath();
        }
        else if (react) GetComponent<EnemySpriteAnimator>()?.PlayHit();
    }

    public float CalculateDamage(float attack, float armorIgnoreRate)
    {
        float reduction = GetComponent<EnemySkillEffects>()?.ArmorReductionPercent ?? 0f;
        float effectiveDefense = Mathf.Max(0f, defenseRate) * (1f - reduction / 100f)
            * (1f - Mathf.Clamp01(armorIgnoreRate / 100f));
        return Mathf.Max(attack * (1f - effectiveDefense / 100f), 1f);
    }

    void OnDeath()
    {
        if (isDead) return;
        isDead = true;
        QuestManager.Instance?.ReportKilled(this);
        currentHP = 0f;

        // 모습은 잠시 남기되, 사망 판정과 반격 중단은 즉시 처리합니다.
        GetComponent<EnemyController>()?.StopAttack();
        GetComponent<EnemySpriteAnimator>()?.PlayDeath();

        LogLifecycle($"[Enemy] {enemyName} 사망");

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        CleanerSpriteAnimator attackAnimator = player != null
            ? player.GetComponent<CleanerSpriteAnimator>()
            : null;

        int attackSequence = attackAnimator != null ? attackAnimator.AttackSequence : 0;
        StartCoroutine(FinishDeathAfterAttack(player, attackAnimator, attackSequence));
    }

    IEnumerator FinishDeathAfterAttack(GameObject player, CleanerSpriteAnimator attackAnimator, int attackSequence)
    {
        // 다수 타격 전체가 적용된 뒤 보상/스테이지 전환을 처리합니다.
        yield return null;
        // IsAttacking에는 스킬도 포함됩니다. 해당 행동의 마지막 프레임까지 기다립니다.
        // 행동 번호로 구분해 다음 스킬이 바로 시작되어도 이전 적의 제거가 계속 밀리지 않습니다.
        // 플레이어/애니메이터가 없어지거나 비활성화되면 기다림을 끝냅니다.
        while (attackAnimator != null && attackAnimator.isActiveAndEnabled && attackAnimator.IsAttacking &&
            attackAnimator.AttackSequence == attackSequence)
            yield return null;

        EnemySpriteAnimator deathAnimator = GetComponent<EnemySpriteAnimator>();
        while (deathAnimator != null && deathAnimator.isActiveAndEnabled && !deathAnimator.DeathComplete)
            yield return null;

        if (player != null)
        {
            PlayerStats stats = player.GetComponent<PlayerStats>();

            if (stats != null)
            {
                float earnedGold = stats.AddGold(rewardGold);
                float earnedExp = stats.AddExp(rewardExp, isBoss || GetComponent<EliteMonster>() != null);

                LogLifecycle($"[보상] 골드:{earnedGold} EXP:{earnedExp}");
            }

            GiveEquipmentReward(player);

            // 전투 유지/대상 교체는 PlayerController가 판단합니다.
            // 후방 적의 사망으로 살아 있는 주 대상과의 전투를 끝내지 않습니다.
        }

        // 플레이어가 없어도 적은 정상적으로 처리
        spawner?.EnemyDead(this);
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
