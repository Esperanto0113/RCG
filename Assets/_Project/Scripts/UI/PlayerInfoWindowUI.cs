using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 역할: 플레이어 정보창을 카드형 UI로 만들고, PlayerStats 값을 읽어 표시합니다.
public class PlayerInfoWindowUI : MonoBehaviour
{
    public PlayerStats player;
    public Texture portraitTexture;

    [Header("UI 에셋")]
    public Sprite panelSprite;
    public Sprite insetPanelSprite;
    public Sprite accentPanelSprite;

    [Header("갱신")]
    public float refreshInterval = 0.1f;

    readonly Dictionary<string, TMP_Text> valueTexts = new Dictionary<string, TMP_Text>();

    RectTransform root;
    RawImage portraitImage;
    float nextRefreshTime;

    void OnEnable()
    {
        EnsurePlayer();
        BuildIfNeeded();
        nextRefreshTime = 0f;
        Refresh();
    }

    void Update()
    {
        if (Time.unscaledTime < nextRefreshTime) return;

        nextRefreshTime = Time.unscaledTime + Mathf.Max(0.02f, refreshInterval);
        Refresh();
    }

    void EnsurePlayer()
    {
        if (player == null)
            player = FindAnyObjectByType<PlayerStats>();
    }

    void BuildIfNeeded()
    {
        // 처음 열릴 때만 UI 오브젝트를 코드로 만들고 이후에는 재사용합니다.
        if (root != null) return;

        HideLegacyPlayerInfo();

        root = CreateRect("PlayerInfoWindowRoot", transform);
        Stretch(root, new Vector2(18f, 18f), new Vector2(-18f, -18f));

        RectTransform portraitPanel = CreatePanel("PortraitPanel", root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(300f, 640f), panelSprite);
        CreateText("PortraitTitle", portraitPanel, "청소부", 34f, new Vector2(0f, 286f), new Vector2(260f, 52f), TextAlignmentOptions.Center);

        Sprite portraitFrameSprite = accentPanelSprite != null ? accentPanelSprite : insetPanelSprite;
        RectTransform portraitFrame = CreatePanel("PortraitFrame", portraitPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 42f), new Vector2(260f, 400f), portraitFrameSprite);
        portraitImage = CreateRawImage("Portrait", portraitFrame, ResolvePortraitTexture(), Vector2.zero, new Vector2(236f, 376f));
        CreateText("JobTitle", portraitPanel, "초보 청소부", 28f, new Vector2(0f, -250f), new Vector2(260f, 44f), TextAlignmentOptions.Center);

        RectTransform statsPanel = CreatePanel("StatsPanel", root, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(640f, 640f), panelSprite);
        CreateText("StatsTitle", statsPanel, "플레이어 정보", 34f, new Vector2(0f, 286f), new Vector2(600f, 52f), TextAlignmentOptions.Center);

        CreateStatCard(statsPanel, "레벨", "level", new Vector2(-200f, 226f), new Vector2(180f, 68f));
        CreateStatCard(statsPanel, "포인트", "point", new Vector2(0f, 226f), new Vector2(180f, 68f));
        CreateStatCard(statsPanel, "골드", "gold", new Vector2(200f, 226f), new Vector2(180f, 68f));

        CreateStatCard(statsPanel, "체력", "hp", new Vector2(0f, 148f), new Vector2(580f, 72f));

        CreateStatCard(statsPanel, "공격력", "attack", new Vector2(-150f, 64f), new Vector2(280f, 72f));
        CreateStatCard(statsPanel, "공격속도", "speed", new Vector2(150f, 64f), new Vector2(280f, 72f));
        CreateStatCard(statsPanel, "체력 회복", "regen", new Vector2(-150f, -18f), new Vector2(280f, 72f));
        CreateStatCard(statsPanel, "방어력", "defense", new Vector2(150f, -18f), new Vector2(280f, 72f));
        CreateStatCard(statsPanel, "치명타 확률", "critChance", new Vector2(-150f, -100f), new Vector2(280f, 72f));
        CreateStatCard(statsPanel, "치명타", "critDamage", new Vector2(150f, -100f), new Vector2(280f, 72f));
        CreateStatCard(statsPanel, "관통", "armorIgnore", new Vector2(-150f, -182f), new Vector2(280f, 72f));
        CreateStatCard(statsPanel, "경험치", "exp", new Vector2(150f, -182f), new Vector2(280f, 72f));
    }

    void HideLegacyPlayerInfo()
    {
        // 새 카드형 UI와 기존 스크롤 UI가 겹치지 않도록 기존 표시물만 숨긴다.
        SetLegacyObjectActive("Player_Scroll View", false);
        SetLegacyObjectActive("Player_image", false);
    }

    void SetLegacyObjectActive(string objectName, bool active)
    {
        Transform child = transform.Find(objectName);
        if (child != null)
            child.gameObject.SetActive(active);
    }

    Texture ResolvePortraitTexture()
    {
        if (portraitTexture != null) return portraitTexture;

        Transform legacyPortrait = transform.Find("Player_image");
        RawImage legacyRawImage = legacyPortrait != null ? legacyPortrait.GetComponent<RawImage>() : null;
        return legacyRawImage != null ? legacyRawImage.texture : null;
    }

    void Refresh()
    {
        // 현재 플레이어 스탯을 읽어 카드 값만 갱신합니다.
        if (player == null || valueTexts.Count == 0) return;

        // PlayerStats의 최종값을 그대로 읽어 장비 보너스까지 반영한다.
        SetValue("level", player.level.ToString());
        SetValue("point", player.freeStatPoint.ToString());
        SetValue("gold", player.gold.ToString("F0"));
        SetValue("hp", $"{player.currentHP:F0} / {player.GetFinalMaxHP():F0}");
        SetValue("attack", player.GetFinalAttackPower().ToString("F0"));
        SetValue("speed", player.GetFinalAttackSpeed().ToString("F2"));
        SetValue("regen", $"{player.GetFinalHPRegen():F1}/s");
        SetValue("defense", player.GetFinalDefense().ToString("F1"));
        SetValue("critChance", $"{player.GetFinalCriticalChance():F1}%");
        SetValue("critDamage", $"{player.GetFinalCriticalDamage():F0}%");
        SetValue("armorIgnore", $"{player.GetFinalArmorIgnoreRate():F1}%");
        SetValue("exp", $"{player.currentExp:F0}/{player.maxExp:F0}");

        if (portraitImage != null && portraitImage.texture == null)
            portraitImage.texture = ResolvePortraitTexture();
    }

    void SetValue(string key, string value)
    {
        if (valueTexts.TryGetValue(key, out TMP_Text text))
        {
            if (text.text != value)
                text.text = value;
        }
    }

    void CreateStatCard(RectTransform parent, string label, string key, Vector2 anchoredPosition, Vector2 size)
    {
        RectTransform card = CreatePanel($"{key}Card", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPosition, size, insetPanelSprite);
        CreateText($"{key}Label", card, label, 21f, new Vector2(0f, 17f), new Vector2(size.x - 20f, 26f), TextAlignmentOptions.Center).color = new Color(0.38f, 0.31f, 0.22f, 1f);
        TMP_Text valueText = CreateText($"{key}Value", card, "-", 28f, new Vector2(0f, -15f), new Vector2(size.x - 20f, 34f), TextAlignmentOptions.Center);
        valueTexts[key] = valueText;
    }

    RectTransform CreateRect(string name, Transform parent)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    RectTransform CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size, Sprite sprite)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, anchorMin, anchorMax, pivot, anchoredPosition, size);

        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.color = sprite != null ? Color.white : new Color(0.92f, 0.86f, 0.72f, 0.92f);
        image.raycastTarget = false;
        return rect;
    }

    RawImage CreateRawImage(string name, Transform parent, Texture texture, Vector2 anchoredPosition, Vector2 size)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPosition, size);

        RawImage image = rect.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        return image;
    }

    TMP_Text CreateText(string name, Transform parent, string text, float fontSize, Vector2 anchoredPosition, Vector2 size, TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateRect(name, parent);
        SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPosition, size);

        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.color = new Color(0.196f, 0.196f, 0.196f, 1f);
        label.alignment = alignment;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.Normal;
        KoreanFontApplier.Apply(label);
        return label;
    }

    void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
    }
}
