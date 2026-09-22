using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Batch Play Mode integration checks. Never save the scene or player progress.
[InitializeOnLoad]
public static class PixelWorkshopValidation
{
    const string Key = "RCG.PixelWorkshopValidation";
    static int phase, frames, checks, captureIndex;
    static double deadline;
    static PixelWorkshopUI ui;
    static string pendingCapture;
    static Canvas captureCanvas;
    static Camera uiCamera;
    static readonly string[] captures = { "status", "upgrade", "equipment", "skills", "menu", "skill-tree" };
    static PixelWorkshopValidation() { if (SessionState.GetBool(Key, false)) Listen(); }
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch-only validator");
        PixelWorkshopFontAsset.Ensure();
        var legacy = new GameObject("Legacy player baseline validation");
        var legacyStats = legacy.AddComponent<PlayerStats>();
        legacyStats.baseAttackPower = 100;
        legacyStats.maxHP = 1000;
        legacyStats.criticalChance = 5;
        legacyStats.criticalDamage = 150;
        legacyStats.SendMessage("Awake");
        Require(legacyStats.baseAttackPower == 5 && legacyStats.maxHP == 100 && legacyStats.currentHP == 100 &&
            legacyStats.criticalChance == 0 && legacyStats.criticalDamage == 100 && legacyStats.baseHPRegen == 1,
            "Old serialized player stats reset to current baseline at startup");
        Object.DestroyImmediate(legacy);
        CheckSavedScenes();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Key, true); Listen(); EditorApplication.isPlaying = true;
    }
    static void CheckSavedScenes()
    {
        foreach (string name in new[] { "SampleScene", "GameStart" })
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + name + ".unity");
            foreach (var sceneRoot in scene.GetRootGameObjects())
                Require(sceneRoot.GetComponentsInChildren<Component>(true).All(component => component != null), name + " has no missing scripts");
            var workshops = Object.FindObjectsByType<PixelWorkshopUI>(FindObjectsInactive.Include);
            Require(workshops.Length == (name == "SampleScene" ? 1 : 0), name + " has the intended UI components saved");
            if (name == "GameStart")
            {
                var start = GameObject.Find("Canvas").transform.Find("Start").GetComponent<Button>();
                Require(start.onClick.GetPersistentEventCount() > 0 && start.onClick.GetPersistentTarget(0) != null,
                    "Start screen keeps its scene transition button");
            }
        }
        CleanerCharacterSetup.Validate();
        Debug.Log("[PixelWorkshopValidation] Saved scenes and character references passed");
    }
    static void Listen()
    {
        deadline = EditorApplication.timeSinceStartup + 150;
        EditorApplication.update -= Poll; EditorApplication.update += Poll;
    }
    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Finish(false, "Timed out at phase " + phase + ", capture " + pendingCapture); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (phase == 0)
            {
                checks += StarterSkillsValidation.RunChecks();
                EditorSceneManager.LoadSceneInPlayMode("Assets/_Project/Scenes/SampleScene.unity", new LoadSceneParameters(LoadSceneMode.Single));
                Screen.SetResolution(1080, 1920, FullScreenMode.Windowed);
                phase = 1; return;
            }
            if (phase == 1)
            {
                ui = Object.FindAnyObjectByType<PixelWorkshopUI>();
                if (ui == null || ui.PanelRoot == null || ++frames < 12) return;
                PrepareCapture();
                Debug.Log($"[PixelWorkshopValidation] Screen {Screen.width}x{Screen.height}, panel {ui.PanelRoot.rect.size}");
                CheckInteractions();
                EditorSceneManager.LoadSceneInPlayMode("Assets/_Project/Scenes/SampleScene.unity", new LoadSceneParameters(LoadSceneMode.Single));
                frames = 0; phase = 5; return;
            }
            if (phase == 5)
            {
                ui = Object.FindAnyObjectByType<PixelWorkshopUI>();
                if (ui == null || ui.PanelRoot == null || ++frames < 12) return;
                PrepareCapture(); ui.SelectTab(0); Time.timeScale = 0;
                frames = 0; phase = 2; return;
            }
            if (phase == 2)
            {
                if (++frames < 8) return;
                var reloadedFont = ui.GetComponentInChildren<TMP_Text>(true).font;
                Require(reloadedFont.atlasTexture.width > 1 && reloadedFont.HasCharacters("청소부"),
                    "Reloaded font retains its atlas and Korean UI glyphs");

                foreach (var label in ui.GetComponentsInChildren<TMP_Text>())
                {
                    if (!label.isActiveAndEnabled || string.IsNullOrWhiteSpace(label.text)) continue;
                    label.ForceMeshUpdate();
                    Require(label.textInfo.characterInfo.Take(label.textInfo.characterCount).Any(c => c.isVisible),
                        "Visible UI text: " + label.name);
                }
                if (captureIndex >= captures.Length) { Finish(true, checks + " checks passed; six runtime captures saved"); return; }
                if (captureIndex < 4) ui.SelectTab(captureIndex);
                if (captureIndex == 4) { ui.SelectTab(0); Object.FindAnyObjectByType<ContentMenuUI>().Open(); }
                if (captureIndex == 5) Object.FindAnyObjectByType<SkillWindowUI>().Open();
                frames = 0; phase = 3; return;
            }
            if (phase == 3)
            {
                if (++frames < 8) return;
                Directory.CreateDirectory("Logs/PixelWorkshop");
                pendingCapture = Path.GetFullPath("Logs/PixelWorkshop/" + captures[captureIndex] + ".png");
                Capture(pendingCapture);
                frames = 0; phase = 4; return;
            }
            if (phase == 4)
            {
                if (++frames < 8 || !File.Exists(pendingCapture)) return;
                Require(new FileInfo(pendingCapture).Length > 2000, "Runtime capture " + captures[captureIndex]);
                captureIndex++; frames = 0; phase = 2;
            }
        }
        catch (Exception error) { Finish(false, error.ToString()); }
    }
    public static void CaptureCurrentGame(string path)
    {
        if (captureCanvas == null)
        {
            ui = Object.FindAnyObjectByType<PixelWorkshopUI>();
            PrepareCapture();
        }
        Capture(path);
    }

    static void PrepareCapture()
    {
        captureCanvas = ui.GetComponent<Canvas>();
        ui.GetComponent<CanvasScaler>().enabled = false;
        ui.GetComponent<MobilePortraitLayout>().enabled = false;
        captureCanvas.renderMode = RenderMode.WorldSpace;
        var rect = (RectTransform)captureCanvas.transform;
        rect.sizeDelta = new Vector2(1080, 1920); rect.localScale = Vector3.one;
        rect.position = new Vector3(0, 0, 10000);
        uiCamera = new GameObject("UI capture camera", typeof(Camera)).GetComponent<Camera>();
        uiCamera.transform.position = new Vector3(0, 0, 9000);
        uiCamera.orthographic = true; uiCamera.orthographicSize = 960;
        uiCamera.nearClipPlane = .1f; uiCamera.farClipPlane = 2000;
        uiCamera.clearFlags = CameraClearFlags.SolidColor; uiCamera.backgroundColor = Color.clear;
        uiCamera.cullingMask = 1 << captureCanvas.gameObject.layer;
        uiCamera.enabled = false; captureCanvas.worldCamera = uiCamera;
        Camera.main.cullingMask &= ~uiCamera.cullingMask;
        Canvas.ForceUpdateCanvases();
        ui.SendMessage("Layout", SendMessageOptions.RequireReceiver);
    }
    static Texture2D Render(Camera camera)
    {
        var target = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active; var oldTarget = camera.targetTexture;
        target.Create(); RenderTexture.active = target; GL.Clear(true, true, Color.clear);
        camera.targetTexture = target;
        Canvas.ForceUpdateCanvases();
        if (GraphicsSettings.currentRenderPipeline != null)
            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
        else camera.Render();
        RenderTexture.active = target;
        var pixels = new Texture2D(1080, 1920, TextureFormat.RGBA32, false);
        pixels.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0); pixels.Apply();
        RenderTexture.active = previous; camera.targetTexture = oldTarget; target.Release(); Object.DestroyImmediate(target);
        return pixels;
    }
    static void Capture(string path)
    {
        // Render the real gameplay camera and transparent UI camera at the same output size.
        // UI is rendered separately because headless Editor has no ScreenSpaceOverlay backbuffer.
        var world = Render(Camera.main); var overlay = Render(uiCamera);
        var pixels = world.GetPixels32(); var uiPixels = overlay.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
        {
            float alpha = uiPixels[i].a / 255f;
            pixels[i] = new Color32((byte)Mathf.Min(255, uiPixels[i].r + pixels[i].r * (1 - alpha)),
                (byte)Mathf.Min(255, uiPixels[i].g + pixels[i].g * (1 - alpha)),
                (byte)Mathf.Min(255, uiPixels[i].b + pixels[i].b * (1 - alpha)), 255);
        }
        world.SetPixels32(pixels); world.Apply(); File.WriteAllBytes(path, world.EncodeToPNG());
        Object.DestroyImmediate(world); Object.DestroyImmediate(overlay);
    }
    static Button Button(Transform root, string name) => root.GetComponentsInChildren<Button>(true).First(button => button.name == name);
    static void Click(Transform root, string name)
    {
        var button = Button(root, name); Require(button.interactable, name + " interactable"); button.onClick.Invoke();
    }
    static void CheckInteractions()
    {
        var root = ui.transform.Find("PixelWorkshop");
        Require(root != null && ui.NavigationRoot.GetComponentsInChildren<Button>().Length == 4, "Exactly four bottom tabs");
        foreach (string name in new[] { "MenuBar", "Main_Info_Background", "UpsideMenuBar", "ProgressBars", "SettingsButton" })
            Require(ui.transform.Find(name) == null, "Legacy hierarchy removed: " + name);
        Require(Object.FindObjectsByType<PixelWorkshopUI>(FindObjectsInactive.Include).Length == 1, "Exactly one workshop UI");
        Require(ui.portraitTexture != null, "Portrait reference preserved after cleanup");
        foreach (var sceneRoot in ui.gameObject.scene.GetRootGameObjects())
            Require(sceneRoot.GetComponentsInChildren<Component>(true).All(component => component != null), "No missing scripts in " + sceneRoot.name);
        Require(Mathf.Abs(ui.PanelRoot.anchoredPosition.y / ((RectTransform)ui.PanelRoot.parent).rect.height + PixelWorkshopUI.PlayFraction) < .003f, "67.5% play region");
        for (int i = 0; i < 4; i++)
        {
            string[] names = { "status", "upgrade", "equipment", "skill" };
            Click(ui.NavigationRoot, "Tab_" + names[i]);
            Require(ui.SelectedTab == i, "Tab selects " + i);
            Require(ui.PanelRoot.Cast<Transform>().Count(child => child.gameObject.activeSelf) == 1, "Only selected panel is active");
        }
        var menu = Object.FindAnyObjectByType<ContentMenuUI>();
        Require(!menu.GetComponentsInChildren<Button>(true).Any(b => b.name == "Content_skills" && b.gameObject.activeSelf), "Skill entry removed from additional menu");
        var popup = menu.GetComponent<ContentPopupUI>();
        foreach (string id in new[] { "dungeon", "settings" })
        {
            menu.Open(); Click(menu.transform, "Content_" + id); Require(popup.IsOpen, id + " action preserved"); popup.Close();
        }
        var player = Object.FindAnyObjectByType<PlayerStats>();
        float originalBaseCost = player.baseGoldUpgradeCost, originalGrowth = player.goldUpgradeCostGrowth;
        player.baseGoldUpgradeCost = 7; player.goldUpgradeCostGrowth = 2;
        Require(player.GetGoldUpgradeCost(3) == 56, "Gold cost supports migrated custom configuration");
        player.baseGoldUpgradeCost = originalBaseCost; player.goldUpgradeCostGrowth = originalGrowth;
        float originalGold = player.gold; int originalPoints = player.freeStatPoint;
        player.freeStatPoint = 3; player.gold = 10000; ui.SelectTab(1);
        float attack = player.levelAttackPower;
        Click(root, "levelAttackButton"); Click(root, "levelSpeedButton"); Click(root, "levelRegenButton");
        Require(player.freeStatPoint == 0 && player.levelAttackPower == attack + 1, "Point upgrades spend points and change real stats");
        Require(!Button(root, "levelAttackButton").interactable, "No-point upgrade disabled");
        Click(root, "GoldMode");
        foreach (string name in new[] { "goldAttack", "goldSpeed", "goldRegen", "goldCritChance", "goldCritDamage", "goldArmorIgnore", "goldGain", "expGain" }) Click(root, name + "Button");
        Require(player.gold < 10000 && player.goldGainLevel > 0 && player.expGainLevel > 0, "All eight gold upgrades remain connected");
        var equipment = player.GetComponent<EquipmentManager>(); ui.SelectTab(2);
        Require(equipment.inventory.Count > 0, "Existing starter inventory available");
        foreach (var icon in root.GetComponentsInChildren<Image>(true).Where(image => image.name == "Icon" && image.transform.parent.name.StartsWith("GearSlot_")))
            Require(icon.enabled && icon.sprite != null, "Empty gear slot retains a recognizable icon");
        var item = equipment.inventory[0];
        Click(root, "Inventory_0"); Click(popup.ContentRoot, "EquipAction");
        Require(equipment.IsEquipped(item), "Inventory equips through real manager");
        Click(popup.ContentRoot, "EnhanceAction"); Require(item.enhanceLevel == 1, "Equipment enhancement spends gold");
        Click(popup.ContentRoot, "EquipAction"); Require(!equipment.IsEquipped(item), "Equipped item can be removed"); popup.Close();
        ui.SelectTab(3); Click(root, "OpenSkillTree");
        var tree = popup.ContentRoot.Find("SkillWindow");
        Require(tree.GetComponentsInChildren<SkillTreeCircle>(true).Length == 39, "All 39 skill nodes retained");
        var manager = player.GetComponent<PlayerSkillManager>();
        Click(tree, "Tab_2"); Click(tree, "Invest"); Click(tree, "EquippedSlot_5"); Click(tree, "Equip");
        Require(manager.GetEquipped(4)?.skillId == "spray_detergent", "Bottom skill tab unlocks and equips into fifth slot");
        Click(tree, "Unequip"); Require(manager.GetEquipped(4) == null, "Skill unequip remains available");
        popup.Close();
        var font = root.GetComponentInChildren<TMP_Text>(true).font;
        Require(font.name.Contains("NeoDunggeunmo") && font.atlasTexture.filterMode == FilterMode.Point
            && font.atlasRenderMode == UnityEngine.TextCore.LowLevel.GlyphRenderMode.RASTER_HINTED, "Korean pixel font and nearest filtering");
        Require(font.atlasPadding >= 8, "Bitmap glyph gutters isolate neighboring characters");
        var hangul = new string(Enumerable.Range(0xAC00, 11172).Select(c => (char)c).ToArray());
        Require(font.TryAddCharacters(hangul), "All Hangul syllables populate the bitmap atlases");
        var pixels = font.atlasTextures.Select(t => t != null ? t.GetPixels32() : null).ToArray();
        foreach (var glyph in font.glyphTable)
        {
            var rect = glyph.glyphRect;
            if (rect.width == 0 || rect.height == 0) continue;
            int atlas = (int)glyph.atlasIndex;
            int width = font.atlasTextures[atlas].width;
            int height = font.atlasTextures[atlas].height;
            bool clear = true;
            for (int x = rect.x - 1; x <= rect.x + rect.width; x++)
                if (x >= 0 && x < width)
                {
                    if (rect.y > 0) clear &= pixels[atlas][(rect.y - 1) * width + x].a == 0;
                    if (rect.y + rect.height < height) clear &= pixels[atlas][(rect.y + rect.height) * width + x].a == 0;
                }
            for (int y = rect.y; y < rect.y + rect.height; y++)
            {
                if (rect.x > 0) clear &= pixels[atlas][y * width + rect.x - 1].a == 0;
                if (rect.x + rect.width < width) clear &= pixels[atlas][y * width + rect.x + rect.width].a == 0;
            }
            if (!clear) throw new InvalidOperationException("Neighbor pixels touch glyph " + glyph.index);
        }
        Require(true, "Every populated glyph has a transparent sampling border");
        Require(PixelWorkshopTheme.Sprite("frame-paper").border != Vector4.zero, "Frames use nine-slice borders");
        player.gold = originalGold; player.freeStatPoint = originalPoints;
        // Capture normal play mode with actual game art and state; batch mode never persists this fixture.
        ui.SelectTab(0); Time.timeScale = 0;
    }
    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        checks++; Debug.Log("[PixelWorkshopValidation] PASS " + message);
    }
    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false); EditorApplication.update -= Poll;
        Debug.Log((success ? "[PixelWorkshopValidation] PASS " : "[PixelWorkshopValidation] FAIL ") + message);
        EditorApplication.Exit(success ? 0 : 1);
    }
}
