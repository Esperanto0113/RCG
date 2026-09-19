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
        Require(menu.transform.Find("MenuRoot/ContentDrawer/Viewport/Content/Content_skills") == null,
            "Skill entry lives only in the bottom navigation");
        skill.Open();
        Require(popup.IsOpen, "Skill tab destination opens popup");
        RectTransform root = popup.ContentRoot.Find("SkillWindow") as RectTransform;
        Require(root != null && root.gameObject.activeSelf, "Skill action opens dedicated content");
        Require(!popup.ContentRoot.Find("Placeholder").gameObject.activeSelf, "Generic placeholder hidden on skill page");
        Require(root.Find("EquippedPanel/Slots").childCount == 5, "Exactly five equipped slots");
        Transform trees = root.Find("SkillScroll/Viewport/Trees");
        Require(trees.childCount == 3, "Three authored trees");
        Require(root.GetComponentsInChildren<SkillTreeCircle>(true).Length == 39, "39 circular nodes");
        var invest = root.Find("SkillDetails/Actions/Invest").GetComponent<Button>();
        var equip = root.Find("SkillDetails/Actions/Equip").GetComponent<Button>();
        var unequip = root.Find("SkillDetails/Actions/Unequip").GetComponent<Button>();
        root.Find("TreeTabs/Tab_2").GetComponent<Button>().onClick.Invoke();
        Require(!equip.interactable && invest.interactable, "Locked root cannot equip, starter point can unlock");
        invest.onClick.Invoke();
        Require(manager.NodeRank("spray_detergent") == 1 && manager.TreePoints(SkillCategory.Spray) == 0, "UI spends exactly one point");
        root.Find("EquippedPanel/Slots/EquippedSlot_5").GetComponent<Button>().onClick.Invoke();
        equip.onClick.Invoke();
        Require(manager.GetEquipped(4)?.skillId == "spray_detergent" && !equip.interactable, "UI equips unlocked active without duplicates");
        unequip.onClick.Invoke(); Require(manager.GetEquipped(4) == null, "UI unequips selected slot");
        manager.GrantTreePoints(SkillCategory.Spray, 10);
        trees.Find("Tree_2/Node_spray_p0/Circle").GetComponent<Button>().onClick.Invoke();
        invest.onClick.Invoke(); Require(manager.NodeRank("spray_p0") == 1, "Small node invests passive");
        Require(!equip.interactable && root.Find("SkillDetails/Description").GetComponent<TMP_Text>().text.Contains("다음"), "Passive details show next rank without equip");
        foreach (Vector2 size in new[] { new Vector2(1240, 900), new Vector2(908, 1562), new Vector2(650, 840), new Vector2(360, 620), new Vector2(908, 380) })
        {
            var contentRect = popup.ContentRoot;
            contentRect.anchorMin = contentRect.anchorMax = new Vector2(.5f, .5f);
            contentRect.sizeDelta = size; contentRect.anchoredPosition = Vector2.zero;
            Canvas.ForceUpdateCanvases(); RefreshLayout(skill); Canvas.ForceUpdateCanvases();
            var viewport = (RectTransform)root.Find("SkillScroll/Viewport");
            Require(viewport.rect.height > 0, "Positive scroll viewport at " + size);
            int visible = 0;
            foreach (Transform tree in trees) if (tree.gameObject.activeSelf) visible++;
            Require(visible == (root.rect.width >= 1000 ? 3 : 1), "Responsive columns/tabs at " + size);
            var equipped = (RectTransform)root.Find("EquippedPanel");
            var scroll = root.Find("SkillScroll").GetComponent<ScrollRect>(); Vector3 position = equipped.position;
            scroll.verticalNormalizedPosition = 0; Canvas.ForceUpdateCanvases();
            Require(equipped.position == position, "Scrolling leaves equipment fixed at " + size);
            var first = (RectTransform)trees.Find("Tree_2/Node_spray_detergent/Circle");
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, first);
            Require(bounds.max.y > viewport.rect.yMin && bounds.min.y < viewport.rect.yMax, "First active reachable at bottom " + size);
            scroll.verticalNormalizedPosition = 1; Canvas.ForceUpdateCanvases();
            var last = (RectTransform)trees.Find("Tree_2/Node_spray_combo/Circle");
            bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, last);
            // Very short windows may require a small scroll below the heading.
            if (viewport.rect.height > 150)
                Require(bounds.max.y > viewport.rect.yMin && bounds.min.y < viewport.rect.yMax, "Final active reachable at top " + size);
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
        popup.ContentRoot.anchorMin = Vector2.zero;
        popup.ContentRoot.anchorMax = Vector2.one;
        popup.ContentRoot.offsetMin = new Vector2(32, 32);
        popup.ContentRoot.offsetMax = new Vector2(-32, -178);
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
        typeof(SkillWindowUI).GetMethod("Layout", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(skill, null);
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
