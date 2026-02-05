using UnityEngine;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("플레이어")]
    public PlayerStats player;

    [Header("스탯 텍스트 (TMP)")]
    public TMP_Text levelText;
    public TMP_Text pointText;
    public TMP_Text attackText;
    public TMP_Text speedText;
    public TMP_Text regenText;
    public TMP_Text hpText;
    public TMP_Text goldText;

    void Start()
    {
        RefreshStatsUI();
    }

    void Update()
    {
        UpdateHPUI(); // HP는 실시간
    }

    /* ================= UI 갱신 ================= */

    public void RefreshStatsUI()
    {
        levelText.text = $"Lv. {player.level}";
        pointText.text = $"STAT POINT : {player.freeStatPoint}";

        attackText.text = $"ATK : {player.GetFinalAttackPower()}";
        speedText.text = $"SPD : {player.GetFinalAttackSpeed():F2}";
        regenText.text = $"REGEN : {player.GetFinalHPRegen():F1}/s";
        goldText.text = $"GOLD : {player.gold:F0}";

        UpdateHPUI();
    }

    void UpdateHPUI()
    {
        hpText.text =
            $"HP : {player.currentHP:F0} / {player.maxHP:F0}";
    }

    /* ================= 버튼 ================= */

    public void OnClick_AddAttackPower()
    {
        if (player.AddAttackPower())
        {
            RefreshStatsUI();
        }
    }

    public void OnClick_AddAttackSpeed()
    {
        if (player.AddAttackSpeed())
        {
            RefreshStatsUI();
        }
    }

    public void OnClick_AddHPRegen()
    {
        if (player.AddHPRegen())
        {
            RefreshStatsUI();
        }
    }
}
