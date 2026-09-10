#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ContentPopupValidationTemp
{
    const string Output = "/private/tmp/rcg-content-popup-check.lPqcRs";
    const string ActiveKey = "RCG.ContentPopup.Validation";
    static double next;
    static int phase;
    static int checks;
    static ContentMenuUI menu;
    static ContentPopupUI popup;

    static ContentPopupValidationTemp()
    {
        if (SessionState.GetBool(ActiveKey, false))
        {
            next = EditorApplication.timeSinceStartup + 3;
            EditorApplication.update += Boot;
        }
    }

    public static void Run()
    {
        SessionState.SetBool(ActiveKey, true);
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/SampleScene.unity");
        menu = UnityEngine.Object.FindAnyObjectByType<ContentMenuUI>();
        popup = UnityEngine.Object.FindAnyObjectByType<ContentPopupUI>();
        Require(menu != null && popup != null, "Prefab has menu and popup components");
        Require(GameObject.Find("SettingsButton") == null, "Legacy settings object removed from scene");

        var applier = ScriptableObject.CreateInstance<KenneySelectedUIApplier>();
        typeof(KenneySelectedUIApplier).GetMethod("EnsureSettingsButton", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(applier, new object[] { null, null, null });
        UnityEngine.Object.DestroyImmediate(applier);
        Require(GameObject.Find("SettingsButton") == null, "UI applier does not recreate settings when content menu exists");

        SetSize(1080, 1920);
        EditorApplication.update -= Boot;
        EditorApplication.update += Boot;
        EditorApplication.isPlaying = true;
    }

    static void Boot()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        var runner = UnityEngine.Object.FindAnyObjectByType<UIManager>();
        if (runner == null) return;
        Application.runInBackground = true;
        EditorApplication.update -= Boot;
        runner.StartCoroutine(RunFrames());
    }

    static IEnumerator RunFrames()
    {
        while (SessionState.GetBool(ActiveKey, false))
        {
            yield return new WaitForEndOfFrame();
            if (Time.frameCount < 10 || EditorApplication.timeSinceStartup < next) continue;
            next = EditorApplication.timeSinceStartup + 1.4;
            try { Tick(); }
            catch (Exception error)
            {
                File.WriteAllText(Output + "/result.txt", "FAIL at phase " + (phase - 1) + ": " + error);
                Debug.LogException(error);
                SessionState.SetBool(ActiveKey, false);
                EditorApplication.Exit(1);
            }
        }
    }

    static void Tick()
    {
        menu = UnityEngine.Object.FindAnyObjectByType<ContentMenuUI>();
        popup = UnityEngine.Object.FindAnyObjectByType<ContentPopupUI>();
        switch (phase++)
        {
            case 0:
                Require(!menu.IsOpen && !popup.IsOpen, "Both windows start closed");
                CheckMenu(false);
                Shot("01-menu-button.png");
                Click(MenuButton());
                break;
            case 1:
                CheckMenu(true);
                Require(Find("MenuRoot/ContentDrawer/Viewport/Content").childCount == 3, "Exactly skills, dungeon and settings rows");
                Shot("02-menu-entries.png");
                Click(Entry("skills"));
                break;
            case 2:
                CheckPopup("스킬");
                Shot("03-skills-popup.png");
                Click(CloseButton());
                Require(!popup.IsOpen, "X closes skills popup");
                Require(EventSystem.current.currentSelectedGameObject == MenuButton().gameObject, "Close restores menu button focus");
                Click(MenuButton());
                Click(Entry("dungeon"));
                break;
            case 3:
                CheckPopup("던전");
                Shot("04-dungeon-popup.png");
                InputSystem.QueueStateEvent(Keyboard.current ?? InputSystem.AddDevice<Keyboard>(), new KeyboardState(Key.Escape));
                break;
            case 4:
                Require(!popup.IsOpen, "Escape closes dungeon popup");
                InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
                Click(MenuButton());
                Click(Entry("settings"));
                break;
            case 5:
                CheckPopup("설정");
                Require(GameObject.Find("SettingsButton") == null, "No duplicate HUD settings button");
                Shot("05-settings-popup.png");
                Button upgrade = menu.GetComponentInParent<Canvas>().transform.Find("MenuBar/UpGradeMenu").GetComponent<Button>();
                int clicked = 0;
                upgrade.onClick.AddListener(() => clicked++);
                ClickAt(Bounds(upgrade.transform).center);
                Require(clicked == 0 && popup.IsOpen, "Modal blocks clicks to underlying upgrade UI");
                Click(CloseButton());
                SetSize(1080, 1440);
                break;
            case 6:
                Click(MenuButton());
                CheckMenu(true);
                Click(Entry("skills"));
                break;
            case 7:
                CheckPopup("스킬");
                Shot("06-popup-short-1080x1440.png");
                Click(CloseButton());
                SetSize(1080, 2400);
                break;
            case 8:
                Click(MenuButton());
                CheckMenu(true);
                Click(Entry("settings"));
                break;
            case 9:
                CheckPopup("설정");
                Shot("07-popup-tall-1080x2400.png");
                menu.gameObject.SetActive(false);
                menu.gameObject.SetActive(true);
                break;
            case 10:
                Require(!menu.IsOpen && !popup.IsOpen, "Re-enable closes both windows");
                Require(menu.transform.childCount == 2, "Only one menu root and one popup overlay");
                Click(MenuButton());
                Click(Entry("dungeon"));
                break;
            case 11:
                CheckPopup("던전");
                Require(menu.transform.childCount == 2, "Repeated opening reuses existing popup");
                Click(CloseButton());
                File.WriteAllText(Output + "/result.txt", "PASS: " + checks + " checks.\nSizes: 1080x1920, 1080x1440, 1080x2400.\n");
                SessionState.SetBool(ActiveKey, false);
                EditorApplication.Exit(0);
                break;
        }
    }

    static void CheckMenu(bool open)
    {
        Canvas.ForceUpdateCanvases();
        Rect button = Bounds(MenuButton().transform);
        Rect safe = Screen.safeArea;
        Require(Contains(safe, button), "Menu button stays inside safe area");
        Require(safe.yMax - button.yMax <= 22f, "Menu occupies former top-right settings slot");
        Transform canvas = menu.GetComponentInParent<Canvas>().transform;
        foreach (string path in new[] { "UpsideMenuBar/Gold", "UpsideMenuBar/StageText", "ProgressBars", "Main_Info_Background" })
            Require(!button.Overlaps(Bounds(canvas.Find(path))), "Menu button avoids " + path);
        if (!open) return;
        Require(menu.IsOpen, "Menu drawer opens");
        Rect drawer = Bounds(Find("MenuRoot/ContentDrawer"));
        Require(Contains(safe, drawer), "Drawer stays inside safe area");
        foreach (string path in new[] { "UpsideMenuBar", "ProgressBars", "Main_Info_Background" })
            Require(!drawer.Overlaps(Bounds(canvas.Find(path))), "Drawer avoids " + path);
        Require(!drawer.Overlaps(button), "Drawer avoids menu button");
    }

    static void CheckPopup(string title)
    {
        Canvas.ForceUpdateCanvases();
        Require(popup.IsOpen && !menu.IsOpen, "Popup replaces open drawer");
        Require(Find("ContentPopupOverlay/PopupPanel/Title").GetComponent<TMP_Text>().text == title, "Correct popup title: " + title);
        Rect panel = Bounds(Find("ContentPopupOverlay/PopupPanel"));
        Rect safe = Screen.safeArea;
        Require(Contains(safe, panel), "Popup is inside safe area");
        Require(Mathf.Abs(panel.width / safe.width - 0.9f) < 0.01f, "Popup width is 90 percent");
        Require(Mathf.Abs(panel.height / safe.height - 0.9f) < 0.01f, "Popup height is 90 percent");
        Rect close = Bounds(CloseButton().transform);
        Require(Contains(panel, close) && close.center.x > panel.center.x && close.center.y > panel.center.y, "X is inside upper-right corner");
        Require(Contains(panel, Bounds(popup.ContentRoot)), "Future content area fits in panel");
        Require(EventSystem.current.currentSelectedGameObject == CloseButton().gameObject, "Keyboard focus stays in popup");
        GameObject edgeHit = Raycast(new Vector2(5f, Screen.height - 5f));
        Require(edgeHit != null && edgeHit.transform.IsChildOf(Find("ContentPopupOverlay")), "Dim background catches outside pointer hits");
        Debug.Log("[ContentPopupCheck] " + title + " screen=" + Screen.width + "x" + Screen.height + " panel=" + panel);
    }

    static void Click(Button button)
    {
        Canvas.ForceUpdateCanvases();
        Require(button != null && button.IsInteractable(), "Clickable button " + button.name);
        Vector2 point = Bounds(button.transform).center;
        GameObject hit = Raycast(point);
        Require(hit != null && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit) == button.gameObject, "Pointer reaches " + button.name);
        EventSystem.current.SetSelectedGameObject(button.gameObject);
        ClickAt(point);
    }

    static void ClickAt(Vector2 point)
    {
        GameObject hit = Raycast(point);
        if (hit == null) return;
        ExecuteEvents.ExecuteHierarchy(hit, new PointerEventData(EventSystem.current) { position = point, button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
    }

    static GameObject Raycast(Vector2 point)
    {
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
        return hits.Count > 0 ? hits[0].gameObject : null;
    }

    static Rect Bounds(Transform target)
    {
        var corners = new Vector3[4];
        ((RectTransform)target).GetWorldCorners(corners);
        Vector2 min = corners[0];
        Vector2 max = min;
        foreach (Vector3 corner in corners)
        {
            min = Vector2.Min(min, corner);
            max = Vector2.Max(max, corner);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    static bool Contains(Rect outer, Rect inner) => outer.xMin <= inner.xMin + 1f && outer.xMax >= inner.xMax - 1f && outer.yMin <= inner.yMin + 1f && outer.yMax >= inner.yMax - 1f;
    static Transform Find(string path) => menu.transform.Find(path);
    static Button MenuButton() => Find("MenuRoot/MenuButton").GetComponent<Button>();
    static Button CloseButton() => Find("ContentPopupOverlay/PopupPanel/CloseButton").GetComponent<Button>();
    static Button Entry(string id) => Find("MenuRoot/ContentDrawer/Viewport/Content/Content_" + id).GetComponent<Button>();
    static void Shot(string path) => ScreenCapture.CaptureScreenshot(Output + "/" + path);

    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
        Debug.Log("[ContentPopupCheck] PASS " + message);
    }

    static void SetSize(int width, int height)
    {
        Assembly assembly = typeof(Editor).Assembly;
        Type sizesType = assembly.GetType("UnityEditor.GameViewSizes");
        Type singletonType = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        object sizes = singletonType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy).GetValue(null);
        Type groupType = assembly.GetType("UnityEditor.GameViewSizeGroupType");
        string groupName = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? "Android" : "Standalone";
        object group = sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(groupType, groupName) });
        Type sizeType = assembly.GetType("UnityEditor.GameViewSize");
        object size = Activator.CreateInstance(sizeType, Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), width, height, "ContentPopupCheck");
        group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
        int total = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
        Type viewType = assembly.GetType("UnityEditor.GameView");
        EditorWindow view = EditorWindow.GetWindow(viewType);
        viewType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(view, total - 1);
        view.Show();
        view.Focus();
        view.Repaint();
    }
}
#endif
