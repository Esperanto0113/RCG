using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Isolated batch Play Mode tests. Does not write scenes or player saves. Omit -quit.
[InitializeOnLoad]
public static class EquipmentSynthesisValidation
{
    const string Key = "RCG.EquipmentSynthesisValidation";
    static int phase, frames, checks;
    static double deadline;
    static PixelWorkshopUI ui;
    static ContentPopupUI popup;
    static EquipmentManager manager;
    static EquipmentData source;
    static EquipmentSynthesisValidation() { if (SessionState.GetBool(Key, false)) Listen(); }
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch-only validator");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Key, true); Listen(); EditorApplication.isPlaying = true;
    }
    static void Listen()
    {
        deadline = EditorApplication.timeSinceStartup + 120;
        EditorApplication.update -= Poll; EditorApplication.update += Poll;
    }
    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Finish(false, "Timeout"); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (phase == 0)
            {
                CheckDomain();
                EditorSceneManager.LoadSceneInPlayMode("Assets/_Project/Scenes/SampleScene.unity", new LoadSceneParameters(LoadSceneMode.Single));
                Screen.SetResolution(1080, 1920, FullScreenMode.Windowed);
                phase = 1; return;
            }
            if (phase == 1)
            {
                ui = Object.FindAnyObjectByType<PixelWorkshopUI>();
                if (ui == null || ui.PanelRoot == null || ++frames < 12) return;
                Time.timeScale = 0;
                manager = Object.FindAnyObjectByType<EquipmentManager>();
                popup = Object.FindAnyObjectByType<ContentPopupUI>();
                manager.AddEquipment(source); manager.AddEquipment(source); manager.AddEquipment(source);
                ui.SelectTab(2);
                ui.SetPanelExpanded(true, false);
                Require(ui.IsPanelExpanded, "Existing panel expansion preserved");
                Click(ui.transform, "Synthesis");
                Require(popup.IsOpen && popup.ContentRoot.Find("EquipmentSynthesis").gameObject.activeInHierarchy, "Equipment button opens synthesis");
                Require(Find(popup.ContentRoot, "Combine").interactable, "Ready recipe enabled");
                // Use the existing project's real runtime capture harness.
                var harness = typeof(PixelWorkshopValidation);
                harness.GetField("ui", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, ui);
                harness.GetMethod("PrepareCapture", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                frames = 0; phase = 2; return;
            }
            if (phase == 2)
            {
                if (++frames < 8) return;
                Capture("equipment-synthesis-ready.png");
                var root = (RectTransform)popup.ContentRoot.Find("EquipmentSynthesis");
                foreach (var text in root.GetComponentsInChildren<TMP_Text>())
                {
                    text.ForceMeshUpdate();
                    Require(!text.isTextTruncated, "Text fits: " + text.name);
                }
                int before = manager.inventory.Count;
                Click(popup.ContentRoot, "Combine");
                Require(manager.inventory.Count == before - 2, "UI consumes three and adds one");
                Require(root.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains("합성 완료!")), "Success feedback visible");
                Require(!Find(root, "Combine").interactable, "No accidental second synthesis");
                frames = 0; phase = 3; return;
            }
            if (phase == 3)
            {
                if (++frames < 8) return;
                Capture("equipment-synthesis-result.png");
                var window = ui.GetComponent<EquipmentSynthesisUI>();
                var page = (RectTransform)popup.ContentRoot.Find("EquipmentSynthesis");
                var scroll = page.GetComponent<ScrollRect>();
                foreach (var size in new[] { new Vector2(908, 1518), new Vector2(650, 840), new Vector2(360, 620), new Vector2(908, 380) })
                {
                    page.anchorMin = page.anchorMax = new Vector2(0, 1); page.sizeDelta = size;
                    Canvas.ForceUpdateCanvases(); window.SendMessage("Layout"); Canvas.ForceUpdateCanvases();
                    scroll.verticalNormalizedPosition = 0; Canvas.ForceUpdateCanvases(); window.SendMessage("Layout");
                    Require(scroll.content.rect.height * scroll.content.localScale.y >= size.y || scroll.content.anchoredPosition.y == 0,
                        "Responsive scroll at " + size);
                    Require(Mathf.Abs(scroll.content.rect.width * scroll.content.localScale.x - size.x) < .1f, "No horizontal overflow " + size);
                }
                popup.Open("설정"); Require(!page.gameObject.activeSelf, "Other popup hides synthesis");
                popup.Close(); ui.SelectTab(2);
                Click(ui.transform, "Inventory_0"); Click(popup.ContentRoot, "SynthesisAction");
                Require(page.gameObject.activeSelf, "Equipment detail opens synthesis");
                Require(popup.ContentRoot.GetComponentsInChildren<EquipmentSynthesisUI>(true).Length == 0 && ui.GetComponents<EquipmentSynthesisUI>().Length == 1,
                    "One shared synthesis controller");
                Finish(true, checks + " checks passed");
            }
        }
        catch (Exception error) { Finish(false, error.ToString()); }
    }
    static void CheckDomain()
    {
        source = AssetDatabase.LoadAssetAtPath<EquipmentData>("Assets/_Project/Data/Equipment/Stage1/Tool_OldBroom.asset");
        var obj = new GameObject("Synthesis test", typeof(PlayerStats), typeof(EquipmentManager));
        var m = obj.GetComponent<EquipmentManager>(); m.addStartingInventoryOnStart = false;
        try
        {
            int events = 0; m.EquipmentChanged += () => events++;
            var a = m.AddEquipment(source); var b = m.AddEquipment(source);
            int before = events;
            Require(!m.TrySynthesize(source, out _) && m.inventory.Count == 2 && events == before, "Insufficient materials are atomic");
            m.inventory.Add(a);
            Require(!m.TrySynthesize(source, out _), "Duplicate reference is not a third item"); m.inventory.RemoveAt(2);
            var c = m.AddEquipment(source); m.Equip(a);
            Require(!m.TrySynthesize(source, out _) && m.IsEquipped(a), "Equipped item protected");
            m.Unequip(source.slot); b.enhanceLevel = 1;
            Require(!m.TrySynthesize(source, out _) && b.enhanceLevel == 1, "Enhanced item protected");
            b.enhanceLevel = 0;
            var other = AssetDatabase.LoadAssetAtPath<EquipmentData>("Assets/_Project/Data/Equipment/Stage1/Gloves_ThinRubber.asset");
            var protectedItem = m.AddEquipment(other); m.Equip(protectedItem);
            float gold = m.player.gold, attack = m.player.GetFinalAttackPower(); before = events;
            Require(m.TrySynthesize(source, out var result), "Synthesis succeeds");
            Require(m.inventory.Count == 2 && !m.inventory.Contains(a) && !m.inventory.Contains(b) && !m.inventory.Contains(c), "Exactly three materials consumed");
            Require(result.data == source.synthesisResult && result.enhanceLevel == 0 && result.instanceId != a.instanceId, "Fresh higher grade result");
            Require(events == before + 1 && gold == m.player.gold && attack == m.player.GetFinalAttackPower() && m.IsEquipped(protectedItem), "Single event and unrelated state preserved");
            Require(!m.TrySynthesize(source, out _), "Repeat execution cannot duplicate rewards");
            Require(m.Equip(result) && m.player.GetFinalAttackPower() > attack, "Result equips with higher stats");
            foreach (var id in AssetDatabase.FindAssets("t:EquipmentData", new[] { "Assets/_Project/Data/Equipment/Stage1" }))
            {
                var data = AssetDatabase.LoadAssetAtPath<EquipmentData>(AssetDatabase.GUIDToAssetPath(id));
                for (int grade = 0; grade < 4; grade++)
                {
                    var next = m.GetSynthesisResult(data);
                    Require(next != null && next.slot == data.slot && (int)next.grade == grade + 1 && next.options[0].value > data.options[0].value,
                        "Valid progression: " + data.equipmentId);
                    data = next;
                }
                Require(m.GetSynthesisResult(data) == null, "Legendary cannot synthesize");
            }
            var invalid = ScriptableObject.CreateInstance<EquipmentData>();
            invalid.synthesisResult = other;
            Require(m.GetSynthesisResult(invalid) == null && !m.TrySynthesize(invalid, out _), "Invalid recipe rejected");
            Object.DestroyImmediate(invalid);
        }
        finally { Object.DestroyImmediate(obj); }
    }
    static Button Find(Transform root, string name) => root.GetComponentsInChildren<Button>(true).First(b => b.name == name);
    static void Click(Transform root, string name) { var b = Find(root, name); Require(b.interactable, name + " enabled"); b.onClick.Invoke(); }
    static void Capture(string name)
    {
        Directory.CreateDirectory("Logs/Synthesis");
        typeof(PixelWorkshopValidation).GetMethod("Capture", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { Path.GetFullPath("Logs/Synthesis/" + name) });
    }
    static void Require(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
        checks++; Debug.Log("[EquipmentSynthesisValidation] PASS " + message);
    }
    static void Finish(bool ok, string message)
    {
        SessionState.SetBool(Key, false); EditorApplication.update -= Poll;
        Debug.Log("[EquipmentSynthesisValidation] " + (ok ? "SUCCESS " : "FAIL ") + message);
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
