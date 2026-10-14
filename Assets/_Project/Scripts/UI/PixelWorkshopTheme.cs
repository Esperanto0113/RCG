using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Shared art direction for the HUD, four tabs, and content windows.
public static class PixelWorkshopTheme
{
    public static readonly Color Ink = Hex("18251e"), Paper = Hex("e5dcb5"), Light = Hex("fff1c5"),
        Green = Hex("76925b"), Muted = Hex("5b6853"), Orange = Hex("a25230"), Shade = Hex("979b78");
    static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    static Color Hex(string value) { ColorUtility.TryParseHtmlString("#" + value, out var color); return color; }
    public static Sprite Sprite(string name)
    {
        if (!sprites.TryGetValue(name, out var sprite))
        {
            sprite = Resources.Load<Sprite>("UI/PixelWorkshop/px-" + name);
            sprites[name] = sprite;
        }
        return sprite;
    }
    public static Sprite SkillIcon(SkillData skill) => skill == null ? Sprite("lock") :
        skill.icon != null ? skill.icon : Sprite(new[] { "sweep", "wipe", "spray" }[(int)skill.category]);
    public static Sprite PassiveIcon(SkillPassive passive)
    {
        switch (passive)
        {
            case SkillPassive.Gold: return Sprite("coin");
            case SkillPassive.MaxHP: case SkillPassive.HPRegen: case SkillPassive.LowHPReduction: return Sprite("status");
            case SkillPassive.Defense: case SkillPassive.SprayShield: return Sprite("equipment");
            case SkillPassive.WetBonus: case SkillPassive.WetDuration: case SkillPassive.SprayCooldown: return Sprite("spray");
            case SkillPassive.WipeDamage: case SkillPassive.SameTargetDamage: return Sprite("wipe");
            case SkillPassive.SweepDamage: case SkillPassive.MultiTargetDamage: case SkillPassive.SweepKillCooldown: return Sprite("sweep");
            default: return Sprite("upgrade");
        }
    }
    public static RectTransform Rect(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform)); obj.layer = parent.gameObject.layer;
        var rect = (RectTransform)obj.transform; rect.SetParent(parent, false); return rect;
    }
    public static void Box(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
    }
    public static void Stretch(RectTransform rect, float left = 0, float bottom = 0, float right = 0, float top = 0)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom); rect.offsetMax = new Vector2(-right, -top);
    }
    public static Image Panel(string name, Transform parent, float x, float y, float width, float height, string frame = "paper")
    {
        var rect = Rect(name, parent); Box(rect, x, y, width, height);
        var image = rect.gameObject.AddComponent<Image>(); Frame(image, frame); image.raycastTarget = false; return image;
    }
    public static void Frame(Image image, string frame = "paper", float scale = 1)
    {
        image.sprite = Sprite("frame-" + frame); image.type = Image.Type.Sliced;
        // Source sprites have two pixels per authored grid cell.
        image.pixelsPerUnitMultiplier = 2f / scale; image.color = Color.white;
    }
    public static TMP_Text Text(string name, Transform parent, string value, float size, float x, float y, float width, float height,
        TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
    {
        var rect = Rect(name, parent); Box(rect, x, y, width, height);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>(); KoreanFontApplier.Apply(text);
        text.text = value; text.fontSize = size; text.color = Ink; text.alignment = align;
        // Keep compact labels inside their boxes, including long Korean names.
        FitTextSize(text, size);
        text.fontStyle = FontStyles.Normal; text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap; text.overflowMode = TextOverflowModes.Ellipsis;
        return text;
    }
    public static void FitTextSize(TMP_Text text, float size)
    {
        text.fontSize = size; text.enableAutoSizing = true;
        text.fontSizeMin = size * .65f; text.fontSizeMax = size;
    }
    public static Image Icon(string name, Transform parent, Sprite sprite, float x, float y, float width, float height)
    {
        var rect = Rect(name, parent); Box(rect, x, y, width, height);
        var image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite;
        image.preserveAspect = true; image.raycastTarget = false; image.enabled = sprite != null; return image;
    }
    public static Button Button(string name, Transform parent, string label, float x, float y, float width, float height,
        UnityAction action, string frame = "paper")
    {
        var image = Panel(name, parent, x, y, width, height, frame); image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var colors = button.colors; colors.highlightedColor = Color.white; colors.selectedColor = Color.white;
        colors.pressedColor = new Color(.78f, .78f, .68f); colors.disabledColor = new Color(.68f, .68f, .62f); colors.fadeDuration = 0;
        button.colors = colors; button.onClick.AddListener(action);
        var text = Text("Label", button.transform, label, 16, 4, 2, width - 8, height - 4, TextAlignmentOptions.Center);
        if (frame == "green" || frame == "orange" || frame == "dark") text.color = Light;
        return button;
    }
    public static void Selected(Button button, bool selected)
    {
        Frame(button.GetComponent<Image>(), selected ? "orange" : "paper");
        button.GetComponentInChildren<TMP_Text>().color = selected ? Light : Ink;
    }
}
