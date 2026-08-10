using UnityEngine;

// 역할: 정보/강화/장비 패널 중 어떤 창을 보여줄지 전환합니다.
public class UIWindowManager : MonoBehaviour
{
    [Header("UI 패널")]
    public GameObject playerInfoPanel;
    public GameObject upgradePanel;
    public GameObject itemPanel;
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
        // 기본 정보 화면만 켜고 나머지 패널은 숨깁니다.
        SetActive(playerInfoPanel, true);
        SetActive(upgradePanel, false);
        SetActive(itemPanel, false);

        SetActive(LvUpgradePanel, false);
        SetActive(GoldupgradePanel, false);

        SetActive(LvUpbutton, false);
        SetActive(GoldUpbutton, false);
    }

    public void ShowUpgrade()
    {
        // 강화 창을 열고, 새 UpgradeWindowUI가 있으면 그쪽 탭 시스템을 사용합니다.
        SetActive(playerInfoPanel, false);
        SetActive(upgradePanel, true);
        SetActive(itemPanel, false);

        UpgradeWindowUI upgradeWindow = GetUpgradeWindow();
        if (upgradeWindow != null)
        {
            upgradeWindow.ShowLevelUpgrade();
            SetActive(LvUpgradePanel, false);
            SetActive(GoldupgradePanel, false);
            SetActive(LvUpbutton, false);
            SetActive(GoldUpbutton, false);
            return;
        }

        SetActive(LvUpgradePanel, true);
        SetActive(GoldupgradePanel, false);

        SetActive(LvUpbutton, true);
        SetActive(GoldUpbutton, true);
    }

    public void ShowItem()
    {
        // 장비/아이템 화면으로 전환합니다.
        SetActive(playerInfoPanel, false);
        SetActive(upgradePanel, false);
        SetActive(itemPanel, true);

        SetActive(LvUpgradePanel, false);
        SetActive(GoldupgradePanel, false);

        SetActive(LvUpbutton, false);
        SetActive(GoldUpbutton, false);
    }

    public void ShowLVUpgrade()
    {
        UpgradeWindowUI upgradeWindow = GetUpgradeWindow();
        if (upgradeWindow != null)
        {
            upgradeWindow.ShowLevelUpgrade();
            return;
        }

        SetActive(LvUpgradePanel, true);
        SetActive(GoldupgradePanel, false);
    }

    public void ShowGoldUpgrade()
    {
        UpgradeWindowUI upgradeWindow = GetUpgradeWindow();
        if (upgradeWindow != null)
        {
            upgradeWindow.ShowGoldUpgrade();
            return;
        }

        SetActive(LvUpgradePanel, false);
        SetActive(GoldupgradePanel, true);
    }

    void SetActive(GameObject target, bool isActive)
    {
        if (target != null)
            target.SetActive(isActive);
    }

    UpgradeWindowUI GetUpgradeWindow()
    {
        return upgradePanel != null ? upgradePanel.GetComponent<UpgradeWindowUI>() : null;
    }
}
