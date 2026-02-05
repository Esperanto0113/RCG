using UnityEngine;

public class UIWindowManager : MonoBehaviour
{
    [Header("UI 패널")]
    public GameObject playerInfoPanel;
    public GameObject upgradePanel;
    public GameObject LvUpgradePanel;
    public GameObject LvUpbutton;
    public GameObject GoldupgradePanel;
    public GameObject GoldUpbutton;
    void Start()
    {
        ShowPlayerInfo(); // 게임 시작 시 기본 화면
    }

    /* ================= UI 전환 ================= */

    public void ShowPlayerInfo()
    {
        playerInfoPanel.SetActive(true);
        upgradePanel.SetActive(false);

        LvUpgradePanel.SetActive(false);
        GoldupgradePanel.SetActive(false);

        LvUpbutton.SetActive(false);
        GoldUpbutton.SetActive(false);
    }

    public void ShowUpgrade()
    {
        playerInfoPanel.SetActive(false);
        upgradePanel.SetActive(true);

        LvUpgradePanel.SetActive(true);
        GoldupgradePanel.SetActive(false);

        LvUpbutton.SetActive(true);
        GoldUpbutton.SetActive(true);
    }

    public void ShowLVUpgrade()
    {
        LvUpgradePanel.SetActive(true);
        GoldupgradePanel.SetActive(false);
    }

    public void ShowGoldUpgrade()
    {
        LvUpgradePanel.SetActive(false);
        GoldupgradePanel.SetActive(true);
    }
}
