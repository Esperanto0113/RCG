using UnityEngine;

public class UIWindowManager : MonoBehaviour
{
    [Header("UI 패널")]
    public GameObject playerInfoPanel;
    public GameObject upgradePanel;

    void Start()
    {
        ShowPlayerInfo(); // 게임 시작 시 기본 화면
    }

    /* ================= UI 전환 ================= */

    public void ShowPlayerInfo()
    {
        playerInfoPanel.SetActive(true);
        upgradePanel.SetActive(false);
    }

    public void ShowUpgrade()
    {
        playerInfoPanel.SetActive(false);
        upgradePanel.SetActive(true);
    }
}
