using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PixelWorkshopTheme;

[DisallowMultipleComponent, RequireComponent(typeof(ContentPopupUI))]
public sealed class PlayerProfileWindowUI : MonoBehaviour
{
    const string NicknameKey = "RCG.PlayerProfile.Nickname";
    const float Width = 360;
    string nickname;
    public string Nickname => nickname ?? (nickname = Application.isBatchMode ? "청소부" : PlayerPrefs.GetString(NicknameKey, "청소부"));
    public RectTransform PageRoot => root;
    ContentPopupUI popup;
    PlayerStats player;
    RectTransform root, viewport, board, editor;
    ScrollRect scroll;
    RawImage portrait;
    TMP_Text nameLabel, levelLabel, certificate, frontier, attack, health, notice;
    TMP_InputField nameInput;
    float nextRefresh;

    public void Open(PlayerStats owner, Texture portraitTexture)
    {
        if (owner == null) return;
        player = owner; popup = GetComponent<ContentPopupUI>();
        popup.Open("청소부 프로필", new Vector2(972, 1660));
        if (root == null) Build();
        portrait.texture = portraitTexture; portrait.enabled = portraitTexture != null;
        editor.gameObject.SetActive(false); notice.text = "";
        popup.ShowContent(root); Canvas.ForceUpdateCanvases(); Layout(); Refresh();
        scroll.StopMovement(); scroll.verticalNormalizedPosition = 1;
    }
    void Build()
    {
        root = Rect("PlayerProfileWindow", popup.ContentRoot); Stretch(root);
        viewport = Rect("ProfileViewport", root); Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>(); viewport.gameObject.AddComponent<Image>().color = Color.clear;
        board = Rect("ProfileBoard", viewport);
        scroll = viewport.gameObject.AddComponent<ScrollRect>(); scroll.viewport = viewport; scroll.content = board;
        scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
        var frame = Panel("PortraitFrame", board, 121, 4, 118, 146, "dark");
        portrait = Rect("Portrait", frame.transform).gameObject.AddComponent<RawImage>();
        Box(portrait.rectTransform, 9, 7, 100, 125); portrait.raycastTarget = false;
        levelLabel = Text("Level", frame.transform, "", 12, 9, 123, 100, 19, TextAlignmentOptions.MidlineRight); levelLabel.color = PixelWorkshopTheme.Light;
        nameLabel = Text("Nickname", board, "", 20, 0, 162, Width, 30, TextAlignmentOptions.Center);
        Button("EditNickname", board, "닉네임 수정", 123, 198, 114, 36, () =>
        { editor.gameObject.SetActive(true); nameInput.text = Nickname; nameInput.ActivateInputField(); notice.text = ""; });
        editor = Rect("NicknameEditor", board); Box(editor, 0, 240, Width, 44);
        var fieldImage = Panel("NicknameInput", editor, 0, 0, 268, 44); fieldImage.raycastTarget = true;
        nameInput = fieldImage.gameObject.AddComponent<TMP_InputField>();
        var textArea = Rect("TextArea", fieldImage.transform); Stretch(textArea, 8, 2, 8, 2); textArea.gameObject.AddComponent<RectMask2D>();
        var inputText = Text("Text", textArea, "", 16, 0, 0, 250, 40); Stretch(inputText.rectTransform); inputText.richText = false;
        nameInput.targetGraphic = fieldImage; nameInput.textViewport = textArea; nameInput.textComponent = inputText;
        nameInput.fontAsset = inputText.font; nameInput.characterLimit = 24; nameInput.lineType = TMP_InputField.LineType.SingleLine;
        nameInput.onSubmit.AddListener(_ => SaveNickname());
        Button("SaveNickname", editor, "확인", 276, 0, 84, 44, SaveNickname, "green");
        Icon("RankIcon", board, Sprite("promotion"), 50, 292, 26, 26);
        certificate = Text("Certificate", board, "", 14, 82, 290, 260, 30);
        frontier = Fact("Frontier", "최고 일반 스테이지", 334);
        attack = Fact("Attack", "공격력", 373);
        health = Fact("Health", "최대 체력", 412);
        notice = Text("ProfileNotice", board, "", 12, 0, 456, Width, 36, TextAlignmentOptions.Center);
        notice.textWrappingMode = TextWrappingModes.Normal; notice.color = Orange;
        Button("ProfileConfirm", board, "확인", 0, 502, Width, 44, () => popup.Close(), "green");
        editor.gameObject.SetActive(false);
    }
    TMP_Text Fact(string id, string caption, float y)
    {
        Text(id + "Title", board, caption, 13, 0, y, 210, 32).color = Muted;
        var value = Text(id, board, "", 16, 216, y, 144, 32, TextAlignmentOptions.MidlineRight);
        var line = Rect(id + "Divider", board).gameObject.AddComponent<Image>(); Box(line.rectTransform, 0, y + 36, Width, 1); line.color = Shade; line.raycastTarget = false;
        return value;
    }
    public bool SetNickname(string value)
    {
        value = (value ?? "").Trim();
        if (value.Length == 0 || StringInfo.ParseCombiningCharacters(value).Length > 12 ||
            Array.Exists(value.ToCharArray(), c => char.IsControl(c) || c == '<' || c == '>')) return false;
        try
        {
            if (!Application.isBatchMode) { PlayerPrefs.SetString(NicknameKey, value); PlayerPrefs.Save(); }
            nickname = value; return true;
        }
        catch (Exception e) { Debug.LogWarning("[Profile] 닉네임 저장 실패: " + e.Message); return false; }
    }
    void SaveNickname()
    {
        if (!SetNickname(nameInput.text)) { notice.text = "닉네임은 태그 없이 1~12자로 입력해주세요."; return; }
        editor.gameObject.SetActive(false); notice.text = "닉네임을 변경했습니다."; Refresh();
    }
    void LateUpdate()
    {
        if (root == null || !root.gameObject.activeInHierarchy) return;
        Layout(); if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + .2f; Refresh(); }
    }
    void Layout()
    {
        float scale = Mathf.Max(.1f, root.rect.width / Width);
        board.anchorMin = board.anchorMax = board.pivot = new Vector2(0, 1);
        board.localScale = Vector3.one * scale; board.sizeDelta = new Vector2(Width, 556);
    }
    void Refresh()
    {
        if (player == null) return;
        nameLabel.text = Nickname; levelLabel.text = "Lv." + player.level;
        var progress = StageManager.Instance?.Progress;
        certificate.text = progress == null || progress.Rank < 0 ? "수습 청소부" : ChapterCatalog.Get(progress.Rank).Certificate;
        int highest = QuestManager.Instance != null ? QuestManager.Instance.IdleRewardStage : 1;
        frontier.text = $"{(highest - 1) / 200 + 1}-{(highest - 1) % 200 + 1}";
        attack.text = player.GetFinalAttackPower().ToString("N0"); health.text = player.GetFinalMaxHP().ToString("N0");
    }
}
