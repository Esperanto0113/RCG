using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Batch-only, no scene/save writes. Omit -quit; this runner exits after Play Mode validation.
// -executeMethod SkillWindowValidation.Run; GPU runs also render Logs/SkillWindowPreview.png.
[InitializeOnLoad]
public static class SkillWindowValidation
{
    const string ActiveKey = "RCG.SkillWindowValidation.Active";
    static double deadline;
    static int phase;
    static int checks;
    static int renderFrames;
    static Canvas previewCanvas;
    static readonly List<string> textIssues = new List<string>();

    static SkillWindowValidation()
    {
        if (SessionState.GetBool(ActiveKey, false)) StartPolling();
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch-only; this runner exits the Editor.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(ActiveKey, true);
        StartPolling();
        EditorApplication.isPlaying = true;
    }

    static void StartPolling()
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
                phase = 1;
                checks += StarterSkillsValidation.RunChecks();
                CheckWireframe();
                return;
            }
            if (phase == 1)
            {
                // Give Unity's canvas render batches time to reflect the final active page.
                if (++renderFrames < 3) return;
                Capture(previewCanvas);
                Require(textIssues.Count == 0, "No clipped text: " + string.Join("; ", textIssues));
                phase = 2;
                EditorSceneManager.LoadSceneInPlayMode("Assets/_Project/Scenes/SampleScene.unity", new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
            if (SceneManager.GetActiveScene().name != "SampleScene") return;
            var skill = Object.FindAnyObjectByType<SkillWindowUI>();
            Require(skill != null, "SampleScene inherits the skill page from ContentMenu prefab");
            skill.Open();
            var popup = skill.GetComponent<ContentPopupUI>();
            Require(popup.IsOpen && popup.ContentRoot.Find("SkillWindow").gameObject.activeInHierarchy,
                "SampleScene opens the skill page without manual setup");
            Require(Object.FindAnyObjectByType<PlayerController>() != null, "Existing combat controller remains in the scene");
            Finish(true, checks + " checks passed");
        }
        catch (Exception error) { Finish(false, error.ToString()); }
    }

    static void CheckWireframe()
    {
        var playerObject = new GameObject("UI skill owner", typeof(PlayerStats), typeof(PlayerSkillManager));
        var manager = playerObject.GetComponent<PlayerSkillManager>();
        manager.catalog = AssetDatabase.LoadAssetAtPath<SkillCatalog>("Assets/_Project/Data/Skills/StarterSkillCatalog.asset");
        manager.persistLoadout = false;
        manager.EnsureInitialized();
        new GameObject("EventSystem", typeof(EventSystem));
        var canvasObject = new GameObject("Skill preview canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080, 1920);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/ContentMenu.prefab");
        Require(prefab != null, "Real menu prefab loads");
        GameObject menu = Object.Instantiate(prefab, canvas.transform);
        var popup = menu.GetComponent<ContentPopupUI>();
        var skill = menu.GetComponent<SkillWindowUI>();
        var entry = menu.transform.Find("MenuRoot/ContentDrawer/Viewport/Content/Content_skills").GetComponent<Button>();
        entry.onClick.Invoke();
        Require(popup.IsOpen, "Serialized skill menu action opens popup");
        RectTransform root = popup.ContentRoot.Find("SkillWindow") as RectTransform;
        Require(root != null && root.gameObject.activeSelf, "Skill action opens dedicated content");
        Require(!popup.ContentRoot.Find("Placeholder").gameObject.activeSelf, "Generic placeholder hidden on skill page");
        Require(root.Find("EquippedPanel/Slots").childCount == 5, "Exactly five equipped slots");
        Transform categories = root.Find("SkillScroll/Viewport/Categories");
        Require(categories.childCount == 3, "Three category sections");
        string[] titles = { "쓸기", "닦기", "뿌리기" };
        for (int i = 0; i < 3; i++)
        {
            Transform section = categories.GetChild(i);
            Require(section.Find("Title").GetComponent<TMP_Text>().text == titles[i], "Category order: " + titles[i]);
            Transform slots = section.Find("Slots");
            Require(slots.childCount == 5, "Five placeholder skills in " + titles[i]);
            Image active = slots.GetChild(0).Find("Frame/Fill").GetComponent<Image>();
            Image second = slots.GetChild(1).Find("Frame/Fill").GetComponent<Image>();
            Image locked = slots.GetChild(2).Find("Frame/Fill").GetComponent<Image>();
            Require(second.color.grayscale == active.color.grayscale && slots.GetChild(1).GetComponent<Button>().interactable,
                "Second skill implemented and selectable in " + titles[i]);
            Require(active.color.grayscale > locked.color.grayscale + 0.3f, "Locked slot is visibly darker in " + titles[i]);
            Require(slots.GetChild(2).Find("Frame/Locked") != null && !slots.GetChild(2).GetComponent<Button>().interactable,
                "Unimplemented slots stay disabled in " + titles[i]);
        }
        var equip = root.Find("SkillDetails/Equip").GetComponent<Button>();
        var unequip = root.Find("SkillDetails/Unequip").GetComponent<Button>();
        categories.GetChild(2).Find("Slots/SkillSlot_2").GetComponent<Button>().onClick.Invoke();
        root.Find("EquippedPanel/Slots/EquippedSlot_5").GetComponent<Button>().onClick.Invoke();
        equip.onClick.Invoke();
        Require(manager.GetEquipped(4)?.skillId == "spray_coating", "UI equips selected skill into fifth slot");
        Require(!equip.interactable, "UI prevents duplicate equip");
        unequip.onClick.Invoke();
        Require(manager.GetEquipped(4) == null, "UI unequips selected slot");
        categories.GetChild(1).Find("Slots/SkillSlot_2").GetComponent<Button>().onClick.Invoke();
        root.Find("EquippedPanel/Slots/EquippedSlot_1").GetComponent<Button>().onClick.Invoke();
        equip.onClick.Invoke();
        Require(manager.GetEquipped(0)?.skillId == "wipe_armor_strip", "UI replaces an occupied slot");
        Require(root.Find("SkillDetails/Description").GetComponent<TMP_Text>().text.Contains("30%"), "UI shows selected data description");

        foreach (Vector2 size in new[] { new Vector2(908, 1562), new Vector2(908, 1030), new Vector2(650, 840), new Vector2(908, 380) })
        {
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.sizeDelta = size;
            root.anchoredPosition = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            RefreshLayout(skill);
            Canvas.ForceUpdateCanvases();
            var viewport = (RectTransform)root.Find("SkillScroll/Viewport");
            Require(viewport.rect.height > 0, "Positive scroll viewport at " + size);
            var equipped = (RectTransform)root.Find("EquippedPanel");
            Bounds equippedBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(root, equipped);
            Bounds viewportBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(root, viewport);
            Require(equippedBounds.min.y >= viewportBounds.max.y, "Fixed equipped row stays above scroll region at " + size);
            var scroll = root.Find("SkillScroll").GetComponent<ScrollRect>();
            Vector3 position = equipped.position;
            scroll.verticalNormalizedPosition = 0;
            Canvas.ForceUpdateCanvases();
            Require(equipped.position == position, "Scrolling leaves equipped slots fixed at " + size);
            var lastSlot = (RectTransform)categories.GetChild(2).Find("Slots/SkillSlot_5");
            Bounds last = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, lastSlot);
            Require(last.max.y > viewport.rect.yMin && last.min.y < viewport.rect.yMax,
                "Last spray skill is reachable by scrolling at " + size);
            scroll.verticalNormalizedPosition = 1;
        }

        int childCount = root.GetComponentsInChildren<Transform>(true).Length;
        popup.Open("던전");
        Require(!root.gameObject.activeSelf && popup.ContentRoot.Find("Placeholder").gameObject.activeSelf,
            "Dungeon restores placeholder, no skill content leakage");
        popup.Open("설정");
        Require(!root.gameObject.activeSelf, "Settings does not show skill page");
        for (int i = 0; i < 4; i++) { popup.Close(); skill.Open(); }
        Require(root.GetComponentsInChildren<Transform>(true).Length == childCount, "Repeated opens do not duplicate UI");
        var close = popup.ContentRoot.parent.Find("CloseButton").GetComponent<Button>();
        close.onClick.Invoke();
        Require(!popup.IsOpen, "Existing close button still works");
        skill.Open();

        // Render the actual generated UI, without modifying the prefab or gameplay scene.
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        var panel = (RectTransform)popup.ContentRoot.parent;
        panel.sizeDelta = new Vector2(972, 1728);
        panel.anchoredPosition = Vector2.zero;
        popup.enabled = false;
        // Disabling the shell invokes OnDisable/Close; only the capture disables its auto-layout.
        popup.ContentRoot.parent.parent.gameObject.SetActive(true);
        menu.GetComponent<ContentMenuUI>().enabled = false;
        menu.transform.Find("MenuRoot").gameObject.SetActive(false);
        Canvas.ForceUpdateCanvases();
        RefreshLayout(skill);
        Canvas.ForceUpdateCanvases();
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>())
        {
            text.ForceMeshUpdate();
            if (text.isTextTruncated)
                textIssues.Add(text.text + " rect=" + text.rectTransform.rect.size + " preferred=" + text.GetPreferredValues());
        }
        Require(popup.IsOpen && root.gameObject.activeInHierarchy, "Preview render keeps the skill page visible");
        previewCanvas = canvas;
    }

    static void Capture(Canvas canvas)
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
        {
            Debug.Log("[SkillWindowValidation] Screenshot skipped: no graphics device");
            return;
        }
        var cameraObject = new GameObject("Preview camera", typeof(Camera));
        var camera = cameraObject.GetComponent<Camera>();
        camera.transform.position = new Vector3(0, 0, -10);
        camera.orthographic = true;
        camera.orthographicSize = 960;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.13f, 0.19f, 0.23f);
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 100;
        canvas.worldCamera = camera;
        var target = new RenderTexture(1080, 1920, 24);
        var texture = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            Canvas.ForceUpdateCanvases();
            if (GraphicsSettings.currentRenderPipeline != null)
                RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
            else camera.Render();
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            texture.Apply();
            Directory.CreateDirectory("Logs");
            File.WriteAllBytes("Logs/SkillWindowPreview.png", texture.EncodeToPNG());
            Debug.Log("[SkillWindowValidation] Rendered Logs/SkillWindowPreview.png");
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = null;
            Object.DestroyImmediate(texture);
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(cameraObject);
        }
    }

    static void RefreshLayout(SkillWindowUI skill)
    {
        // SendMessage would also invoke the menu/popup LateUpdate on this same GameObject.
        typeof(SkillWindowUI).GetMethod("ApplyLayout", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(skill, null);
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
        Debug.Log("[SkillWindowValidation] PASS " + message);
    }

    static void Finish(bool success, string message)
    {
        SessionState.SetBool(ActiveKey, false);
        EditorApplication.update -= Poll;
        Debug.Log("[SkillWindowValidation] " + (success ? "SUCCESS " : "FAIL ") + message);
        EditorApplication.Exit(success ? 0 : 1);
    }
}
