using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Run only in an isolated project copy; no gameplay scene or save writes.
[InitializeOnLoad]
public static class EquipmentTier01Validation
{
    const string Key = "RCG.EquipmentTier01Validation";
    const string Output = "/Users/tung/RCG_Project/RCG/output/equipment/tier01-pixel-v1";
    static readonly string[] Names = { "Tool_OldBroom", "Detergent_CheapLemon", "Gloves_ThinRubber", "Workwear_FadedApron" };
    static readonly string[] Ids = { "tool_old_broom", "detergent_cheap_lemon", "gloves_thin_rubber", "workwear_faded_apron" };
    static readonly string[] StyleFields = { "panelSprite", "insetPanelSprite", "slotButtonSprite", "slotButtonPressedSprite", "actionButtonSprite", "actionButtonPressedSprite", "confirmButtonSprite", "cancelButtonSprite" };
    static EquipmentWindowUI ui;
    static EquipmentManager manager;
    static Canvas canvas;
    static int checks, phase, frames;
    static double deadline;

    static EquipmentTier01Validation()
    {
        if (SessionState.GetBool(Key, false)) Polling();
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch-only validator.");
        try
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            for (int i = 0; i < Names.Length; i++)
            {
                EquipmentData data = Load(i);
                string path = "Assets/_Project/Art/Equipment/Icons/Generated/Tier01PixelV1/" + Ids[i] + "_tier01_128.png";
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Require(data != null && data.equipmentId == Ids[i], "Equipment data loads: " + Ids[i]);
                Require(sprite != null && data.icon == sprite, "Serialized icon resolves: " + Ids[i]);
                Require(sprite.rect.size == new Vector2(128, 128), "128px texture: " + Ids[i]);
                Require(importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single, "Sprite importer: " + Ids[i]);
                Require(importer.filterMode == FilterMode.Point && !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed, "Pixel-safe import: " + Ids[i]);
                Require(data.grade == EquipmentGrade.Common && data.minStage == 1, "Rarity and stage preserved: " + Ids[i]);
            }
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/SampleScene.unity");
            var sceneUI = Object.FindAnyObjectByType<EquipmentWindowUI>(FindObjectsInactive.Include);
            Require(sceneUI != null && sceneUI.equipmentManager != null, "SampleScene equipment UI is connected");
            for (int i = 0; i < Names.Length; i++)
            {
                Require(sceneUI.startingInventoryData.Contains(Load(i)), "Scene UI includes " + Ids[i]);
                Require(sceneUI.equipmentManager.startingInventoryData.Contains(Load(i)), "Scene inventory includes " + Ids[i]);
            }
            SessionState.SetString(Key + ".styles", string.Join("\n", StyleFields.Select(field => AssetDatabase.GetAssetPath(typeof(EquipmentWindowUI).GetField(field).GetValue(sceneUI) as Sprite))));
            SessionState.SetInt(Key + ".checks", checks);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SessionState.SetBool(Key, true);
            Polling();
            EditorApplication.isPlaying = true;
        }
        catch (Exception ex) { Finish(false, ex.ToString()); }
    }

    static EquipmentData Load(int i) => AssetDatabase.LoadAssetAtPath<EquipmentData>("Assets/_Project/Data/Equipment/Stage1/" + Names[i] + ".asset");

    static void Polling()
    {
        deadline = EditorApplication.timeSinceStartup + 90;
        EditorApplication.update -= Poll;
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Finish(false, "Timeout"); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (phase == 0)
            {
                checks = SessionState.GetInt(Key + ".checks", 0);
                manager = new GameObject("Equipment preview owner", typeof(PlayerStats), typeof(EquipmentManager)).GetComponent<EquipmentManager>();
                manager.addStartingInventoryOnStart = false;
                for (int i = 0; i < Names.Length; i++) Require(manager.Equip(manager.AddEquipment(Load(i))), "Equip " + Ids[i]);
                canvas = new GameObject("Equipment preview canvas", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                ((RectTransform)canvas.transform).sizeDelta = new Vector2(1120, 740);
                var window = new GameObject("Equipment preview window", typeof(RectTransform));
                window.SetActive(false);
                window.transform.SetParent(canvas.transform, false);
                ((RectTransform)window.transform).sizeDelta = new Vector2(1080, 700);
                ui = window.AddComponent<EquipmentWindowUI>();
                ui.equipmentManager = manager;
                ui.addStartingInventoryIfEmpty = false;
                string[] paths = SessionState.GetString(Key + ".styles", "").Split('\n');
                for (int i = 0; i < StyleFields.Length; i++) typeof(EquipmentWindowUI).GetField(StyleFields[i]).SetValue(ui, AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]));
                window.SetActive(true);
                phase = 1; frames = 0;
                return;
            }
            if (++frames < 3) return;
            if (phase == 1)
            {
                CheckIcons();
                Capture();
                manager.Unequip(EquipmentSlot.CleaningTool);
                phase = 2; frames = 0;
                return;
            }
            if (phase == 2)
            {
                Require(EquippedIcon(0).sprite == null, "Unequip clears broom icon");
                Transform grid = ui.transform.Find("EquipmentWindowRoot/InventoryPanel/InventoryGrid");
                Require(grid.childCount == 4, "No duplicate inventory cards after refresh");
                grid.GetChild(0).GetComponent<Button>().onClick.Invoke();
                ui.transform.Find("EquipmentWindowRoot/ConfirmPopup/ConfirmYes").GetComponent<Button>().onClick.Invoke();
                phase = 3; frames = 0;
                return;
            }
            CheckIcons();
            Require(manager.GetEquipped(EquipmentSlot.CleaningTool)?.data == Load(0), "Inventory click and confirm re-equip broom");
            Require(Mathf.Approximately(manager.player.equipmentBonus.attackPower, 5) && Mathf.Approximately(manager.player.equipmentBonus.maxHP, 30) && Mathf.Approximately(manager.player.equipmentBonus.defense, 2), "Starter equipment bonuses preserved");
            Finish(true, checks + " checks passed; real EquipmentWindowUI rendered in isolated Play Mode.");
        }
        catch (Exception ex) { Finish(false, ex.ToString()); }
    }

    static Image EquippedIcon(int i) => ui.transform.Find("EquipmentWindowRoot/EquippedSlots/" + ((EquipmentSlot)i) + "Slot/" + ((EquipmentSlot)i) + "Icon").GetComponent<Image>();

    static void CheckIcons()
    {
        Transform grid = ui.transform.Find("EquipmentWindowRoot/InventoryPanel/InventoryGrid");
        Require(grid.childCount == 4, "Four inventory cards");
        for (int i = 0; i < Names.Length; i++)
        {
            Image inventory = grid.GetChild(i).Find("Icon").GetComponent<Image>();
            Require(inventory.sprite == Load(i).icon && inventory.color == Color.white, "Inventory icon and tint: " + Ids[i]);
            Require(EquippedIcon(i).sprite == Load(i).icon && EquippedIcon(i).color == Color.white, "Equipped icon and tint: " + Ids[i]);
        }
    }

    static void Capture()
    {
        Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "Graphics device available");
        var camera = new GameObject("Equipment preview camera", typeof(Camera)).GetComponent<Camera>();
        camera.transform.position = new Vector3(0, 0, -10);
        camera.orthographic = true;
        camera.orthographicSize = 370;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.12f, 0.14f, 0.17f);
        camera.nearClipPlane = 0.1f; camera.farClipPlane = 100;
        canvas.worldCamera = camera;
        var target = new RenderTexture(1120, 740, 24);
        var texture = new Texture2D(1120, 740, TextureFormat.RGB24, false);
        camera.targetTexture = target;
        Canvas.ForceUpdateCanvases();
        RenderTexture previous = RenderTexture.active;
        if (GraphicsSettings.currentRenderPipeline != null)
            RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
        else camera.Render();
        RenderTexture.active = target;
        texture.ReadPixels(new Rect(0, 0, 1120, 740), 0, 0);
        texture.Apply();
        File.WriteAllBytes(Output + "/unity-equipment-applied.png", texture.EncodeToPNG());
        RenderTexture.active = previous;
        camera.targetTexture = null;
        target.Release();
        Object.Destroy(texture); Object.Destroy(target); Object.Destroy(camera.gameObject);
    }

    static void Require(bool value, string message)
    {
        if (!value) throw new Exception(message);
        checks++;
        Debug.Log("[EquipmentTier01Validation] PASS " + message);
    }

    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false);
        EditorApplication.update -= Poll;
        File.WriteAllText(Output + "/unity-validation.txt", (success ? "PASS: " : "FAIL: ") + message + "\n");
        Debug.Log("[EquipmentTier01Validation] " + (success ? "SUCCESS " : "FAIL ") + message);
        EditorApplication.Exit(success ? 0 : 1);
    }
}
