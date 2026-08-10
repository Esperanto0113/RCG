using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 역할: 하단 메뉴바의 버튼 배치, 라벨, 선택된 탭의 시각 상태를 관리합니다.
public class MenuBarUI : MonoBehaviour
{
    enum MenuTab
    {
        Player,
        Upgrade,
        Item
    }

    public Sprite panelSprite;
    public Sprite normalButtonSprite;
    public Sprite normalButtonPressedSprite;
    public Sprite activeButtonSprite;
    public Sprite activeButtonPressedSprite;

    Button playerButton;
    Button upgradeButton;
    Button itemButton;
    MenuTab selectedTab = MenuTab.Player;

    void OnEnable()
    {
        CacheButtons();
        ApplyLayout();
        SelectPlayer();
    }

    void CacheButtons()
    {
        playerButton = FindButton("PlayerMenu");
        upgradeButton = FindButton("UpGradeMenu");
        itemButton = FindButton("ItemMenu");
    }

    void ApplyLayout()
    {
        // 세로 화면 하단에서 세 버튼이 같은 폭과 충분한 터치 높이를 갖도록 배치합니다.
        RectTransform rect = GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(-48f, 150f);
        }

        Image background = GetComponent<Image>();
        if (background != null)
        {
            background.sprite = panelSprite;
            background.type = panelSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            background.color = panelSprite != null ? Color.white : new Color(0.92f, 0.86f, 0.72f, 0.92f);
            background.raycastTarget = false;
        }

        ConfigureButton(playerButton, "정보", 0);
        ConfigureButton(upgradeButton, "강화", 1);
        ConfigureButton(itemButton, "장비", 2);

        SetTabListener(playerButton, SelectPlayer);
        SetTabListener(upgradeButton, SelectUpgrade);
        SetTabListener(itemButton, SelectItem);
    }

    void ConfigureButton(Button button, string label, int index)
    {
        if (button == null) return;

        RectTransform rect = button.GetComponent<RectTransform>();
        if (rect != null)
        {
            float minX = index / 3f;
            float maxX = (index + 1f) / 3f;
            rect.anchorMin = new Vector2(minX, 0f);
            rect.anchorMax = new Vector2(maxX, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(-16f, -20f);
        }

        TMP_Text text = button.GetComponentInChildren<TMP_Text>();
        if (text != null)
        {
            text.text = label;
            text.fontSize = 36f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.196f, 0.196f, 0.196f, 1f);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            KoreanFontApplier.Apply(text);
        }
    }

    void SelectPlayer()
    {
        selectedTab = MenuTab.Player;
        RefreshButtons();
    }

    void SelectUpgrade()
    {
        selectedTab = MenuTab.Upgrade;
        RefreshButtons();
    }

    void SelectItem()
    {
        selectedTab = MenuTab.Item;
        RefreshButtons();
    }

    void RefreshButtons()
    {
        // 선택된 탭은 강조 스프라이트, 나머지는 기본 스프라이트로 표시합니다.
        SetButtonVisual(playerButton, selectedTab == MenuTab.Player);
        SetButtonVisual(upgradeButton, selectedTab == MenuTab.Upgrade);
        SetButtonVisual(itemButton, selectedTab == MenuTab.Item);
    }

    void SetButtonVisual(Button button, bool active)
    {
        if (button == null) return;

        Sprite normal = active ? activeButtonSprite : normalButtonSprite;
        Sprite pressed = active ? activeButtonPressedSprite : normalButtonPressedSprite;
        Image image = button.targetGraphic as Image;

        if (image != null)
        {
            image.sprite = normal;
            image.type = normal != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = normal != null ? Color.white : new Color(0.86f, 0.78f, 0.62f, 1f);
            image.raycastTarget = true;
        }

        if (pressed != null)
        {
            button.transition = Selectable.Transition.SpriteSwap;
            SpriteState state = button.spriteState;
            state.highlightedSprite = normal;
            state.pressedSprite = pressed;
            state.selectedSprite = normal;
            button.spriteState = state;
        }
    }

    Button FindButton(string objectName)
    {
        Transform child = transform.Find(objectName);
        return child != null ? child.GetComponent<Button>() : null;
    }

    void SetTabListener(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;

        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }
}
