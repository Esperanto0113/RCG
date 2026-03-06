using UnityEngine;
using TMPro;

public class UIManager : MonoBehaviour
{
    public PlayerStats player;

    [Header("기본")]
    public TMP_Text levelText;
    public TMP_Text pointText;
    public TMP_Text hpText;
    public TMP_Text goldText;

    [Header("전투")]
    public TMP_Text attackText;
    public TMP_Text speedText;
    public TMP_Text regenText;

    [Header("보조")]
    public TMP_Text criticalChanceText;
    public TMP_Text criticalDamageText;
    public TMP_Text armorIgnoreRateText;
    public TMP_Text defenseText;

    [Header("골드 강화 비용")]
    public float baseCost = 1f;
    public float costGrowth = 1.1f;

    void Start()
    {
        RefreshStatsUI();
    }

    void Update()
    {
        UpdateHPUI();
    }

    float GetCost(int level)
        => Mathf.Floor(baseCost * Mathf.Pow(costGrowth, level));

    public void RefreshStatsUI()
    {
        if (player == null) return;

        levelText.text = $"Lv {player.level}";
        pointText.text = $"POINT {player.freeStatPoint}";
        goldText.text = $"GOLD {player.gold:F0}";

        attackText.text = $"ATK {player.GetFinalAttackPower()}";
        speedText.text = $"SPD {player.GetFinalAttackSpeed():F2}";
        regenText.text = $"REGEN {player.GetFinalHPRegen():F1}/s";

        criticalChanceText.text = $"CRIT {player.criticalChance:F1}%";
        criticalDamageText.text = $"CRIT DMG {player.criticalDamage:F1}%";
        armorIgnoreRateText.text = $"ARMOR IGNORE {player.armorIgnoreRate:F1}%";
        defenseText.text = $"DEF {player.defense:F1}";

        UpdateHPUI();
    }

    void UpdateHPUI()
    {
        hpText.text = $"HP {player.currentHP:F0} / {player.maxHP:F0}";
    }

    /* ===== 자유 스탯 버튼 (✅ 이번에 추가된 핵심) ===== */

    public void OnClick_AddAttackPower()
        => player.AddAttackPower();

    public void OnClick_AddAttackSpeed()
        => player.AddAttackSpeed();

    public void OnClick_AddHPRegen()
        => player.AddHPRegen();

    /* ===== 골드 강화 버튼 ===== */

    public void OnClick_GoldAttackPower()
        => player.UpgradeAttackPower(GetCost(player.goldAttackPowerLevel));

    public void OnClick_GoldAttackSpeed()
        => player.UpgradeAttackSpeed(GetCost(player.goldAttackSpeedLevel));

    public void OnClick_GoldHPRegen()
        => player.UpgradeHPRegen(GetCost(player.goldHPRegenLevel));

    public void OnClick_GoldCriticalChance()
        => player.UpgradeCriticalChance(GetCost(player.goldCriticalChanceLevel));

    public void OnClick_GoldCriticalDamage()
        => player.UpgradeCriticalDamage(GetCost(player.goldCriticalDamageLevel));

    public void OnClick_GoldArmorIgnore()
        => player.UpgradeArmorIgnore(GetCost(player.goldArmorIgnoreLevel));
}
