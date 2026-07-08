#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 역할: 에디터 메뉴에서 현재 씬 UI에 Kenney 스타일 스프라이트와 레이아웃을 일괄 적용합니다.
public class KenneySelectedUIApplier : EditorWindow
{
    const string UIAssetRoot = "Assets/_Project/Art/UI/KenneySelected";
    const string ButtonLongBeige = UIAssetRoot + "/Buttons/buttonLong_beige.png";
    const string ButtonLongBeigePressed = UIAssetRoot + "/Buttons/buttonLong_beige_pressed.png";
    const string ButtonLongBlue = UIAssetRoot + "/Buttons/buttonLong_blue.png";
    const string ButtonLongBluePressed = UIAssetRoot + "/Buttons/buttonLong_blue_pressed.png";
    const string ButtonSquareBlue = UIAssetRoot + "/Buttons/buttonSquare_blue.png";
    const string ButtonSquareBluePressed = UIAssetRoot + "/Buttons/buttonSquare_blue_pressed.png";

    const string PanelBeige = UIAssetRoot + "/Panels/panel_beige.png";
    const string PanelBeigeLight = UIAssetRoot + "/Panels/panel_beigeLight.png";
    const string PanelBrown = UIAssetRoot + "/Panels/panel_brown.png";
    const string PanelInsetBeige = UIAssetRoot + "/Panels/panelInset_beige.png";

    const string BarBack = UIAssetRoot + "/Bars/barBack_horizontalMid.png";
    const string BarRed = UIAssetRoot + "/Bars/barRed_horizontalMid.png";
    const string BarBlue = UIAssetRoot + "/Bars/barBlue_horizontalBlue.png";
    const string BarGreen = UIAssetRoot + "/Bars/barGreen_horizontalMid.png";

    const string IconGear = UIAssetRoot + "/Icons/gear.png";
    const string IconPlus = UIAssetRoot + "/Icons/plus.png";
    const string PlayerPortraitTransparent = "Assets/_Project/Art/Characters/Player/CleanerPortrait_Transparent.png";

    readonly string[] beigeLongButtons =
    {
        "LevelAttack",
        "LevelAttackSpeed",
        "LevelRegen",
        "GoldAttack",
        "GoldAttackSpeed",
        "GoldRegen",
        "Crit Chan",
        "Crit Dam",
        "Ignore Amor"
    };

    [MenuItem("RCG/UI/Apply Kenney Selected UI To Scene")]
    public static void ApplyToOpenScene()
    {
        KenneySelectedUIApplier applier = CreateInstance<KenneySelectedUIApplier>();
        applier.Apply();
        DestroyImmediate(applier);
    }

    void Apply()
    {
        // 필요한 UI 에셋을 불러온 뒤 씬의 기존 UI 오브젝트에 스타일을 입힙니다.
        ImportSelectedAssets();

        Sprite longBeige = LoadSprite(ButtonLongBeige);
        Sprite longBeigePressed = LoadSprite(ButtonLongBeigePressed);
        Sprite longBlue = LoadSprite(ButtonLongBlue);
        Sprite longBluePressed = LoadSprite(ButtonLongBluePressed);
        Sprite squareBlue = LoadSprite(ButtonSquareBlue);
        Sprite squareBluePressed = LoadSprite(ButtonSquareBluePressed);
        Sprite panelBeigeLight = LoadSprite(PanelBeigeLight);
        Sprite panelBrown = LoadSprite(PanelBrown);
        Sprite panelInsetBeige = LoadSprite(PanelInsetBeige);
        Sprite barBack = LoadSprite(BarBack);
        Sprite barRed = LoadSprite(BarRed);
        Sprite barBlue = LoadSprite(BarBlue);
        Sprite barGreen = LoadSprite(BarGreen);
        Sprite plus = LoadSprite(IconPlus);
        Sprite gear = LoadSprite(IconGear);

        foreach (string buttonName in beigeLongButtons)
        {
            ApplyButton(buttonName, longBeige, longBeigePressed, plus);
        }

        ApplyButton("LVUP_Button", longBlue, longBluePressed, null);
        ApplyButton("GDUP_Button", longBlue, longBluePressed, null);

        ApplyButton("PlayerMenu", squareBlue, squareBluePressed, null);
        ApplyButton("UpGradeMenu", squareBlue, squareBluePressed, null);
        ApplyButton("ItemMenu", squareBlue, squareBluePressed, null);

        ApplyMainWindowPanel(panelBeigeLight);
        ApplyPanel("MenuBar", panelBrown);
        DisableContainerGraphic("Player_Info");
        ApplyPlayerPortrait();
        DisableContainerGraphic("UPgrade");
        ApplyPanel("Item_Info", panelBeigeLight);
        ApplyTopHudPanel(panelBeigeLight);
        ApplyInsetPanels(panelInsetBeige);
        ApplyUpgradeLayout();
        EnsureProgressBars(barBack, barRed, barBlue, barGreen);
        EnsureSettingsButton(squareBlue, squareBluePressed, gear);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();

        Debug.Log("[KenneySelectedUIApplier] Kenney UI assets applied to the open scene.");
    }

    void ImportSelectedAssets()
    {
        // 선택해서 쓰는 UI 스프라이트들이 Sprite 타입으로 import되도록 맞춥니다.
        string[] paths =
        {
            ButtonLongBeige,
            ButtonLongBeigePressed,
            ButtonLongBlue,
            ButtonLongBluePressed,
            ButtonSquareBlue,
            ButtonSquareBluePressed,
            PanelBeige,
            PanelBeigeLight,
            PanelBrown,
            PanelInsetBeige,
            BarBack,
            BarRed,
            BarBlue,
            BarGreen,
            IconGear,
            IconPlus
        };

        foreach (string path in paths)
        {
            ConfigureTexture(path);
        }
    }

    static void ConfigureTexture(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = 100f;

        if (path.Contains("/Buttons/"))
            importer.spriteBorder = new Vector4(14f, 14f, 14f, 14f);
        else if (path.Contains("/Panels/"))
            importer.spriteBorder = new Vector4(18f, 18f, 18f, 18f);
        else
            importer.spriteBorder = Vector4.zero;

        importer.SaveAndReimport();
    }

    static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    void ApplyButton(string objectName, Sprite normal, Sprite pressed, Sprite leadingIcon)
    {
        // 이름으로 찾은 씬 버튼에 스프라이트, 전환 상태, 아이콘을 적용합니다.
        GameObject target = FindSceneObject(objectName);
        if (target == null) return;

        Button button = target.GetComponent<Button>();
        Image image = target.GetComponent<Image>();
        if (button == null || image == null) return;

        Undo.RecordObject(button, $"Apply Kenney button {objectName}");
        Undo.RecordObject(image, $"Apply Kenney button image {objectName}");

        image.sprite = normal;
        image.type = Image.Type.Sliced;
        image.raycastTarget = true;

        button.transition = Selectable.Transition.SpriteSwap;
        SpriteState state = button.spriteState;
        state.highlightedSprite = normal;
        state.pressedSprite = pressed;
        state.selectedSprite = normal;
        button.spriteState = state;

        if (leadingIcon != null)
        {
            EnsureLeadingIcon(target, leadingIcon);
            OffsetButtonText(target, 24f);
        }
    }

    void ApplyPanel(string objectName, Sprite sprite)
    {
        GameObject target = FindSceneObject(objectName);
        if (target == null) return;

        Image image = target.GetComponent<Image>();
        if (image == null)
        {
            image = Undo.AddComponent<Image>(target);
        }

        Undo.RecordObject(image, $"Apply Kenney panel {objectName}");
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.raycastTarget = false;
    }

    void ApplyTopHudPanel(Sprite sprite)
    {
        GameObject target = FindSceneObject("UM_Bar");
        if (target == null) return;

        RawImage rawImage = target.GetComponent<RawImage>();
        if (rawImage != null)
        {
            Undo.DestroyObjectImmediate(rawImage);
        }

        ApplyPanel("UM_Bar", sprite);
    }

    void ApplyMainWindowPanel(Sprite sprite)
    {
        GameObject canvas = FindSceneObject("Canvas");
        if (canvas == null) return;

        Transform target = canvas.transform.Find("Main_Info_Background");

        if (target == null)
        {
            foreach (Transform child in canvas.transform)
            {
                if (child.name == "RawImage" && child.GetComponent<RawImage>() != null)
                {
                    target = child;
                    break;
                }
            }
        }

        if (target == null) return;

        Undo.RecordObject(target.gameObject, "Rename main info background");
        target.gameObject.name = "Main_Info_Background";

        RawImage rawImage = target.GetComponent<RawImage>();
        if (rawImage != null)
        {
            Undo.DestroyObjectImmediate(rawImage);
        }

        Image image = target.GetComponent<Image>();
        if (image == null)
        {
            image = Undo.AddComponent<Image>(target.gameObject);
        }

        Undo.RecordObject(image, "Apply main info background");
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = new Color(0.925f, 0.925f, 0.851f, 0.92f);
        image.raycastTarget = false;
    }

    void DisableContainerGraphic(string objectName)
    {
        GameObject target = FindSceneObject(objectName);
        if (target == null) return;

        Image image = target.GetComponent<Image>();
        if (image == null) return;

        Undo.RecordObject(image, $"Disable container graphic {objectName}");
        image.enabled = false;
        image.raycastTarget = false;
    }

    void ApplyPlayerPortrait()
    {
        GameObject target = FindSceneObject("Player_image");
        if (target == null) return;

        RawImage rawImage = target.GetComponent<RawImage>();
        if (rawImage == null) return;

        Texture2D portrait = AssetDatabase.LoadAssetAtPath<Texture2D>(PlayerPortraitTransparent);

        Undo.RecordObject(rawImage, "Apply player portrait");
        rawImage.texture = portrait;
        rawImage.material = null;
        rawImage.enabled = portrait != null;
        rawImage.raycastTarget = false;
    }

    void ApplyUpgradeLayout()
    {
        SetRect("LVUP_Button", new Vector2(-85f, 258f), new Vector2(150f, 32f));
        SetRect("GDUP_Button", new Vector2(85f, 258f), new Vector2(150f, 32f));
        SetLabel("LVUP_Button", "Level", 20f);
        SetLabel("GDUP_Button", "Gold", 20f);

        SetRect("LevelAttack", new Vector2(-150f, -90f), new Vector2(300f, 34f));
        SetRect("LevelAttackSpeed", new Vector2(-150f, -132f), new Vector2(300f, 34f));
        SetRect("LevelRegen", new Vector2(-150f, -174f), new Vector2(300f, 34f));

        SetLabel("LevelAttack", "ATK", 18f);
        SetLabel("LevelAttackSpeed", "SPD", 18f);
        SetLabel("LevelRegen", "REGEN", 18f);

        SetRect("GoldAttack", new Vector2(-150f, 86f), new Vector2(300f, 34f));
        SetRect("GoldAttackSpeed", new Vector2(-150f, 46f), new Vector2(300f, 34f));
        SetRect("GoldRegen", new Vector2(-150f, 6f), new Vector2(300f, 34f));
        SetRect("Crit Dam", new Vector2(-150f, -34f), new Vector2(300f, 34f));
        SetRect("Crit Chan", new Vector2(-150f, -74f), new Vector2(300f, 34f));
        SetRect("Ignore Amor", new Vector2(-150f, -114f), new Vector2(300f, 34f));

        SetLabel("GoldAttack", "GOLD ATK", 18f);
        SetLabel("GoldAttackSpeed", "GOLD SPD", 18f);
        SetLabel("GoldRegen", "GOLD REGEN", 18f);
        SetLabel("Crit Dam", "CRIT DMG", 18f);
        SetLabel("Crit Chan", "CRIT RATE", 18f);
        SetLabel("Ignore Amor", "ARMOR IGNORE", 18f);
    }

    void SetRect(string objectName, Vector2 anchoredPosition, Vector2 size)
    {
        GameObject target = FindSceneObject(objectName);
        if (target == null) return;

        RectTransform rect = target.GetComponent<RectTransform>();
        if (rect == null) return;

        Undo.RecordObject(rect, $"Place {objectName}");
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
    }

    void SetLabel(string objectName, string label, float fontSize)
    {
        GameObject target = FindSceneObject(objectName);
        if (target == null) return;

        TextMeshProUGUI text = target.GetComponentInChildren<TextMeshProUGUI>();
        if (text == null) return;

        Undo.RecordObject(text, $"Set {objectName} label");
        text.text = label;
        text.fontSize = fontSize;
        text.fontSizeMin = Mathf.Min(text.fontSizeMin, fontSize);
        text.color = new Color(0.196f, 0.196f, 0.196f, 1f);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
    }

    void ApplyInsetPanels(Sprite sprite)
    {
        foreach (string name in new[] { "Player_Scroll View", "Scroll View" })
        {
            ApplyPanel(name, sprite);
        }
    }

    void EnsureProgressBars(Sprite backSprite, Sprite hpSprite, Sprite expSprite, Sprite cleanSprite)
    {
        // HP/EXP/청소 진행 게이지가 없으면 만들고, UIManager와 연결합니다.
        GameObject canvas = FindSceneObject("Canvas");
        UIManager uiManager = canvas != null ? canvas.GetComponent<UIManager>() : null;
        if (canvas == null || uiManager == null) return;

        Transform existingRoot = canvas.transform.Find("ProgressBars");
        bool rootWasCreated = existingRoot == null;
        GameObject root = GetOrCreateChild(canvas.transform, "ProgressBars", typeof(RectTransform));
        RectTransform rootRect = root.GetComponent<RectTransform>();

        if (rootWasCreated)
        {
            Undo.RecordObject(rootRect, "Place progress bars");
            rootRect.anchorMin = new Vector2(0.5f, 0f);
            rootRect.anchorMax = new Vector2(0.5f, 0f);
            rootRect.pivot = Vector2.zero;
            rootRect.anchoredPosition = new Vector2(-190f, 589f);
            rootRect.sizeDelta = new Vector2(380f, 42f);
        }

        Image hpFill = EnsureBar(root.transform, "HP_Bar", backSprite, hpSprite, new Vector2(12f, 29f));
        Image expFill = EnsureBar(root.transform, "EXP_Bar", backSprite, expSprite, new Vector2(12f, 17f));
        Image cleanFill = EnsureBar(root.transform, "CleanProgress_Bar", backSprite, cleanSprite, new Vector2(12f, 5f));

        Undo.RecordObject(uiManager, "Connect progress bar fills");
        uiManager.hpBarFill = hpFill;
        uiManager.expBarFill = expFill;
        uiManager.cleanProgressBarFill = cleanFill;
        EditorUtility.SetDirty(uiManager);
    }

    Image EnsureBar(Transform parent, string barName, Sprite backSprite, Sprite fillSprite, Vector2 anchoredPosition)
    {
        GameObject bar = GetOrCreateChild(parent, barName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform barRect = bar.GetComponent<RectTransform>();
        Image backImage = bar.GetComponent<Image>();

        Undo.RecordObject(barRect, $"Place {barName}");
        Undo.RecordObject(backImage, $"Apply {barName} background");

        barRect.anchorMin = Vector2.zero;
        barRect.anchorMax = Vector2.zero;
        barRect.pivot = Vector2.zero;
        barRect.anchoredPosition = anchoredPosition;
        barRect.sizeDelta = new Vector2(356f, 8f);

        backImage.sprite = backSprite;
        backImage.type = Image.Type.Sliced;
        backImage.raycastTarget = false;

        GameObject fill = GetOrCreateChild(bar.transform, "Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        Image fillImage = fill.GetComponent<Image>();

        Undo.RecordObject(fillRect, $"Place {barName} fill");
        Undo.RecordObject(fillImage, $"Apply {barName} fill");

        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.anchoredPosition = Vector2.zero;
        fillRect.sizeDelta = Vector2.zero;

        fillImage.sprite = fillSprite;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = 0;
        fillImage.fillAmount = barName == "HP_Bar" ? 1f : 0f;
        fillImage.raycastTarget = false;

        return fillImage;
    }

    void EnsureLeadingIcon(GameObject buttonObject, Sprite sprite)
    {
        Transform existing = buttonObject.transform.Find("Icon_Plus");
        GameObject iconObject = existing != null ? existing.gameObject : new GameObject("Icon_Plus", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

        if (existing == null)
        {
            Undo.RegisterCreatedObjectUndo(iconObject, "Create button plus icon");
            iconObject.transform.SetParent(buttonObject.transform, false);
        }

        RectTransform rect = iconObject.GetComponent<RectTransform>();
        Image image = iconObject.GetComponent<Image>();

        Undo.RecordObject(rect, "Place button plus icon");
        Undo.RecordObject(image, "Apply button plus icon");

        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(20f, 0f);
        rect.sizeDelta = new Vector2(20f, 20f);

        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.raycastTarget = false;
    }

    void OffsetButtonText(GameObject buttonObject, float leftPadding)
    {
        TMPro.TextMeshProUGUI text = buttonObject.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        if (text == null) return;

        RectTransform rect = text.GetComponent<RectTransform>();
        Undo.RecordObject(rect, "Offset button text");
        rect.offsetMin = new Vector2(leftPadding, rect.offsetMin.y);
    }

    void EnsureSettingsButton(Sprite buttonSprite, Sprite pressedSprite, Sprite gearSprite)
    {
        if (FindSceneObject("SettingsButton") != null) return;

        GameObject canvas = FindSceneObject("Canvas");
        if (canvas == null) return;

        GameObject buttonObject = new GameObject("SettingsButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        Undo.RegisterCreatedObjectUndo(buttonObject, "Create settings button");
        buttonObject.transform.SetParent(canvas.transform, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-16f, -16f);
        rect.sizeDelta = new Vector2(44f, 44f);

        Image image = buttonObject.GetComponent<Image>();
        image.sprite = buttonSprite;
        image.type = Image.Type.Sliced;

        Button button = buttonObject.GetComponent<Button>();
        button.transition = Selectable.Transition.SpriteSwap;
        SpriteState state = button.spriteState;
        state.highlightedSprite = buttonSprite;
        state.pressedSprite = pressedSprite;
        state.selectedSprite = buttonSprite;
        button.spriteState = state;

        GameObject iconObject = new GameObject("Icon_Gear", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        Undo.RegisterCreatedObjectUndo(iconObject, "Create settings gear icon");
        iconObject.transform.SetParent(buttonObject.transform, false);

        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(24f, 24f);

        Image iconImage = iconObject.GetComponent<Image>();
        iconImage.sprite = gearSprite;
        iconImage.raycastTarget = false;
    }

    GameObject GetOrCreateChild(Transform parent, string childName, params System.Type[] componentTypes)
    {
        Transform existing = parent.Find(childName);
        if (existing != null)
            return existing.gameObject;

        GameObject child = new GameObject(childName, componentTypes);
        Undo.RegisterCreatedObjectUndo(child, $"Create {childName}");
        child.transform.SetParent(parent, false);
        return child;
    }

    static GameObject FindSceneObject(string objectName)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            Transform result = FindInChildren(root.transform, objectName);
            if (result != null)
                return result.gameObject;
        }

        return null;
    }

    static Transform FindInChildren(Transform parent, string objectName)
    {
        if (parent.name == objectName)
            return parent;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform result = FindInChildren(parent.GetChild(i), objectName);
            if (result != null)
                return result;
        }

        return null;
    }
}

public class KenneySelectedUIImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        // 선별된 Kenney UI 폴더 안의 텍스처는 자동으로 UI용 Sprite 설정을 적용합니다.
        if (!assetPath.StartsWith("Assets/_Project/Art/UI/KenneySelected/")) return;

        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;

        if (assetPath.Contains("/Buttons/"))
            importer.spriteBorder = new Vector4(14f, 14f, 14f, 14f);
        else if (assetPath.Contains("/Panels/"))
            importer.spriteBorder = new Vector4(18f, 18f, 18f, 18f);
    }
}
#endif
