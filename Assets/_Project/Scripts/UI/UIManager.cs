using UnityEngine;
using TMPro;
using UnityEngine.UI;

// 역할: 상단 HUD와 기본 강화 버튼을 연결하고, 플레이어 스탯 표시를 갱신합니다.
public class UIManager : MonoBehaviour
{
    public PlayerStats player;

    [Header("기본")]
    public TMP_Text levelText;
    public TMP_Text pointText;
    public TMP_Text hpText;
    public TMP_Text goldText;

    [Header("게이지")]
    public Image hpBarFill;
    public Image expBarFill;
    public Image cleanProgressBarFill;
    [Range(0f, 1f)] public float cleanProgressNormalized = 0f;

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

    [Header("갱신")]
    [Tooltip("HP, 경험치, 청소 진행 게이지처럼 자주 바뀌는 값의 표시 갱신 간격입니다.")]
    public float liveRefreshInterval = 0.1f;

    float nextLiveRefreshTime;

    void Start()
    {
        RefreshStatsUI();
    }

    void Update()
    {
        if (Time.unscaledTime < nextLiveRefreshTime) return;

        nextLiveRefreshTime = Time.unscaledTime + Mathf.Max(0.02f, liveRefreshInterval);
        UpdateLiveUI();
    }

    float GetCost(int level)
        => Mathf.Floor(baseCost * Mathf.Pow(costGrowth, level));

    public void RefreshStatsUI()
    {
        // 레벨업, 강화, 장비 변경처럼 스탯이 바뀐 순간 호출하는 전체 갱신입니다.
        if (player == null) return;

        // 스탯이 바뀐 뒤 화면 텍스트를 한 번에 최신값으로 맞춘다.
        SetText(levelText, $"레벨 {player.level}");
        SetText(pointText, $"포인트 {player.freeStatPoint}");
        SetText(goldText, $"골드 {player.gold:F0}");

        SetText(attackText, $"공격력 {player.GetFinalAttackPower():F0}");
        SetText(speedText, $"공격속도 {player.GetFinalAttackSpeed():F2}");
        SetText(regenText, $"체력 회복 {player.GetFinalHPRegen():F1}/s");

        SetText(criticalChanceText, $"치명타 확률 {player.GetFinalCriticalChance():F1}%");
        SetText(criticalDamageText, $"치명타 {player.GetFinalCriticalDamage():F1}%");
        SetText(armorIgnoreRateText, $"관통 {player.GetFinalArmorIgnoreRate():F1}%");
        SetText(defenseText, $"방어력 {player.GetFinalDefense():F1}");

        UpdateLiveUI();
    }

    void UpdateLiveUI()
    {
        // HP/경험치처럼 자주 바뀌는 값은 별도 주기로 가볍게 갱신합니다.
        if (player == null) return;

        SetText(hpText, $"체력 {player.currentHP:F0} / {player.GetFinalMaxHP():F0}");
        UpdateProgressBars();
    }

    void UpdateProgressBars()
    {
        if (player == null) return;

        // 게이지 이미지는 fillAmount만 바꿔 현재 상태를 표시한다.
        SetFill(hpBarFill, player.currentHP, player.GetFinalMaxHP());
        SetFill(expBarFill, player.currentExp, player.maxExp);
        SetFill(cleanProgressBarFill, cleanProgressNormalized);
    }

    public void SetCleanProgress(float normalized)
    {
        // 외부 청소 진행 시스템이 생기면 여기로 진행률을 넘기면 됩니다.
        cleanProgressNormalized = Mathf.Clamp01(normalized);
        SetFill(cleanProgressBarFill, cleanProgressNormalized);
    }

    void SetFill(Image image, float value, float max)
    {
        float normalized = max <= 0f ? 0f : value / max;
        SetFill(image, normalized);
    }

    void SetFill(Image image, float normalized)
    {
        if (image == null) return;

        float clamped = Mathf.Clamp01(normalized);
        if (!Mathf.Approximately(image.fillAmount, clamped))
            image.fillAmount = clamped;
    }

    void SetText(TMP_Text text, string value)
    {
        if (text != null && text.text != value)
            text.text = value;
    }

    /* ===== 자유 스탯 버튼 (✅ 이번에 추가된 핵심) ===== */

    public void OnClick_AddAttackPower()
        => player?.AddAttackPower();

    public void OnClick_AddAttackSpeed()
        => player?.AddAttackSpeed();

    public void OnClick_AddHPRegen()
        => player?.AddHPRegen();

    /* ===== 골드 강화 버튼 ===== */

    public void OnClick_GoldAttackPower()
    {
        if (player != null)
            player.UpgradeAttackPower(GetCost(player.goldAttackPowerLevel));
    }

    public void OnClick_GoldAttackSpeed()
    {
        if (player != null)
            player.UpgradeAttackSpeed(GetCost(player.goldAttackSpeedLevel));
    }

    public void OnClick_GoldHPRegen()
    {
        if (player != null)
            player.UpgradeHPRegen(GetCost(player.goldHPRegenLevel));
    }

    public void OnClick_GoldCriticalChance()
    {
        if (player != null)
            player.UpgradeCriticalChance(GetCost(player.goldCriticalChanceLevel));
    }

    public void OnClick_GoldCriticalDamage()
    {
        if (player != null)
            player.UpgradeCriticalDamage(GetCost(player.goldCriticalDamageLevel));
    }

    public void OnClick_GoldArmorIgnore()
    {
        if (player != null)
            player.UpgradeArmorIgnore(GetCost(player.goldArmorIgnoreLevel));
    }
}
