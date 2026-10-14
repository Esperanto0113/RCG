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

// Real UI callbacks and in-memory fixtures. Run in an isolated clone, without -quit.
[InitializeOnLoad]
public static class WorkshopRefreshValidation
{
    const string Key = "RCG.WorkshopRefreshValidation";
    const string Output = "Docs/Design/ui-refresh-2026-10-14/runtime";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static int phase, frames, checks;
    static double deadline;
    static PixelWorkshopUI ui;
    static ContentPopupUI popup;
    static PlayerStats player;
    static PlayerSkillManager skills;
    static SkillWindowUI tree;
    static PlayerProfileWindowUI profile;
    static PromotionWindowUI promotion;
    static WorkshopRefreshValidation() { if (SessionState.GetBool(Key, false)) Listen(); }
    public static void Run()
    {
        if (!Application.isBatchMode) throw new Exception("Batch only");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Key, true); Listen(); EditorApplication.isPlaying = true;
    }
    static void Listen() { deadline = EditorApplication.timeSinceStartup + 180; EditorApplication.update -= Poll; EditorApplication.update += Poll; }
    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Finish(false, "Timeout phase " + phase); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (phase == 0)
            {
                Directory.CreateDirectory(Output);
                EditorSceneManager.LoadSceneInPlayMode("Assets/_Project/Scenes/SampleScene.unity", new LoadSceneParameters(LoadSceneMode.Single));
                Next(); return;
            }
            if (++frames < 14) return;
            if (phase == 1)
            {
                ui = Object.FindAnyObjectByType<PixelWorkshopUI>(); if (ui == null || ui.PanelRoot == null) return;
                player = Object.FindAnyObjectByType<PlayerStats>(); skills = player.GetComponent<PlayerSkillManager>();
                popup = Object.FindAnyObjectByType<ContentPopupUI>(); tree = popup.GetComponent<SkillWindowUI>(); profile = popup.GetComponent<PlayerProfileWindowUI>();
                Time.timeScale = 0; player.gold = 100000; player.freeStatPoint = 3; player.currentHP = player.GetFinalMaxHP() * .7f;
                Invoke(ui, "UpdateValues"); Capture("play.png");
                var label = ui.GetComponentsInChildren<TMP_Text>().First(t => t.name == "HPValue");
                Check(label.transform.parent.name == "HP" && label.rectTransform.offsetMin == Vector2.zero && label.rectTransform.offsetMax == Vector2.zero, "HP numbers live inside the bar");
                Check(label.text.Contains("70") && label.text.Contains("100"), "HP text reflects real player stats");
                Check(Mathf.Abs(PixelWorkshopUI.PlayFraction - .675f) < .001, "Open play field ratio retained");
                Click(ui.transform, "OpenPlayerProfile");
                Check(profile.PageRoot.gameObject.activeInHierarchy, "Top-left identity opens profile");
                Check(!profile.SetNickname("<b>이름</b>") && !profile.SetNickname(new string('가', 13)) && !profile.SetNickname(" "), "Nickname rejects markup, overlength and empty values");
                Click(profile.PageRoot, "EditNickname");
                profile.PageRoot.GetComponentInChildren<TMP_InputField>().text = "먼지잡는 청소부";
                Click(profile.PageRoot, "SaveNickname");
                Check(profile.Nickname == "먼지잡는 청소부", "Nickname editor accepts and saves Korean value");
                Invoke(ui, "UpdateValues"); Invoke(profile, "Refresh"); Labels(profile.PageRoot); Capture("profile.png");
                popup.Close(); ui.SelectTab(1); ui.SetPanelExpanded(true, false);
                Check(ui.IsPanelExpanded, "Upgrade tab expands the workshop");
                float attack = player.GetFinalAttackPower();
                Click(ui.PanelRoot, "levelAttackButton"); Click(ui.PanelRoot, "levelSpeedButton"); Click(ui.PanelRoot, "levelRegenButton");
                Check(player.freeStatPoint == 0 && player.GetFinalAttackPower() > attack, "Point rows spend actual points and improve stats");
                Check(!Find(ui.PanelRoot, "levelAttackButton").interactable, "No-points row disables its action");
                Capture("upgrade-points.png"); Next(); return;
            }
            if (phase == 2)
            {
                Click(ui.PanelRoot, "GoldMode"); float gold = player.gold;
                foreach (string id in new[] { "goldAttack", "goldSpeed", "goldRegen", "goldCritChance", "goldCritDamage", "goldArmorIgnore", "goldGain", "expGain" })
                {
                    var row = ui.PanelRoot.GetComponentsInChildren<RectTransform>().First(t => t.name == id + "Card");
                    string preview = row.GetComponentsInChildren<TMP_Text>().First(t => t.name == "Value").text;
                    Check(preview.Contains("→"), "Current and next values shown for " + id);
                    float expected = float.Parse(preview.Split('→')[1].Trim().TrimEnd('%'), System.Globalization.CultureInfo.InvariantCulture);
                    Click(ui.PanelRoot, id + "Button");
                    float actual = id == "goldAttack" ? player.GetFinalAttackPower() : id == "goldSpeed" ? player.GetFinalAttackSpeed() : id == "goldRegen" ? player.GetFinalHPRegen() :
                        id == "goldCritChance" ? player.GetFinalCriticalChance() : id == "goldCritDamage" ? player.GetFinalCriticalDamage() : id == "goldArmorIgnore" ? player.GetFinalArmorIgnoreRate() :
                        id == "goldGain" ? player.GetGoldGainMultiplier() * 100 : player.GetExpGainMultiplier() * 100;
                    Check(Math.Abs(actual - expected) <= .051f, "Preview matches real upgrade result " + id);
                }
                Check(player.gold < gold && player.goldGainLevel == 1 && player.expGainLevel == 1, "Eight gold row actions retain their real effects");
                Labels(ui.PanelRoot); Capture("upgrade-gold.png");
                Click(ui.NavigationRoot, "Tab_skill");
                Check(popup.IsOpen && popup.ContentRoot.Find("SkillWindow").gameObject.activeInHierarchy, "Bottom skill tab opens the tree directly");
                skills.GrantTreePoints(SkillCategory.Sweep, 2); tree.OpenSlot(0);
                var root = popup.ContentRoot.Find("SkillWindow");
                Check(root.GetComponentsInChildren<SkillTreeCircle>(true).Length == SkillTreeDefinition.Nodes.Count, "All 60 nodes retained");
                Check(!root.GetComponentsInChildren<Button>(true).Any(b => b.name == "DevelopmentPoints"), "Trial +10 button removed");
                Click(root, "Invest"); Click(root, "Equip");
                Check(skills.GetEquipped(0)?.skillId == "sweep_intro_basic", "Skill unlock and equip retain runtime callbacks");
                Click(root, "Node_sweep_intro_p0"); Click(root, "Invest");
                Check(skills.NodeRank("sweep_intro_p0") == 1, "Passive branch investment retained");
                tree.OpenCategory(1); Click(root, "Invest"); Click(root, "EquippedSlot_5"); Click(root, "Equip");
                Check(skills.GetEquipped(4)?.skillId == "wipe_focus", "Empty fifth slot equips the selected skill");
                Click(root, "Unequip"); Check(skills.GetEquipped(4) == null && skills.NodeRank("wipe_focus") == 1, "Unequip retains unlocked rank");
                tree.OpenCategory(0); Next(); return;
            }
            if (phase == 3) { Labels(popup.ContentRoot.Find("SkillWindow")); Capture("skills-sweep.png"); tree.OpenCategory(1); Next(); return; }
            if (phase == 4) { Labels(popup.ContentRoot.Find("SkillWindow")); Capture("skills-wipe.png"); tree.OpenCategory(2); Next(); return; }
            if (phase == 5)
            {
                Labels(popup.ContentRoot.Find("SkillWindow")); Capture("skills-spray.png");
                popup.Close();
                var progress = new ChapterProgress(); progress.Clear(); for (int i = 0; i < 126; i++) progress.Clear();
                typeof(StageManager).GetProperty("Progress").GetSetMethod(true).Invoke(StageManager.Instance, new object[] { progress });
                Click(ui.NavigationRoot, "Tab_promotion"); promotion = popup.GetComponent<PromotionWindowUI>();
                var root = popup.ContentRoot.Find("PromotionPage");
                Check(root.GetComponentsInChildren<Button>(true).Count(b => b.name.StartsWith("ChapterCard_")) == 16, "All certificate chapters selectable");
                Check(promotion.BlockReason(1, EncounterMode.Promotion).Contains("126/200"), "Incomplete promotion uses existing stage requirements");
                Check(root.Find("CurrentCertificate/CurrentRankName").GetComponent<TMP_Text>().text == ChapterCatalog.Get(0).Certificate, "Earned certificate stays separate from next target");
                Labels(root); Capture("promotion.png");
                Click(root, "ChapterCard_2"); Click(root, "PromotionChallenge_2");
                var reason = root.GetComponentsInChildren<TMP_Text>().First(t => t.name == "Requirements");
                Check(reason.text.Contains(ChapterCatalog.Get(1).Certificate), "Future certificate explains its prerequisite");
                Labels(root); Capture("promotion-locked.png"); Click(root, "ConditionClose");
                Next(); return;
            }
            if (phase == 6)
            {
                popup.enabled = false;
                foreach (var size in new[] { new Vector2(908, 1518), new Vector2(650, 840), new Vector2(908, 380) })
                foreach (int page in new[] { 0, 1, 2 })
                {
                    if (page == 0) tree.OpenCategory(0); else if (page == 1) promotion.Open(); else profile.Open(player, ui.portraitTexture);
                    var content = popup.ContentRoot; content.anchorMin = content.anchorMax = new Vector2(0, 1); content.sizeDelta = size;
                    Canvas.ForceUpdateCanvases(); Invoke(page == 0 ? (object)tree : page == 1 ? promotion : profile, "Layout"); Canvas.ForceUpdateCanvases();
                    var active = content.Cast<Transform>().First(t => t.gameObject.activeSelf);
                    var scroll = active.GetComponentInChildren<ScrollRect>();
                    Check(scroll != null && scroll.viewport.rect.height > 0, "Scrollable page " + page + " at " + size);
                    Check(active.GetComponentsInChildren<Button>().All(b => ((RectTransform)b.transform).rect.width > 0), "Positive touch widths " + page + " at " + size);
                }
                Finish(true, checks + " checks passed; runtime captures saved");
            }
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }
    static void Labels(Transform root)
    {
        foreach (var t in root.GetComponentsInChildren<TMP_Text>())
        {
            if (t.name == "Description") continue; // Long skill text can be expanded with the existing detail toggle.
            t.ForceMeshUpdate(); Check(!t.isTextTruncated, "Text fits " + t.name + ": " + t.text);
        }
    }
    static Button Find(Transform root, string name) => root.GetComponentsInChildren<Button>(true).First(b => b.name == name && b.gameObject.activeInHierarchy);
    static void Click(Transform root, string name) { var b = Find(root, name); Check(b.interactable, "Action enabled " + name); b.onClick.Invoke(); }
    static void Invoke(object owner, string method) => owner.GetType().GetMethod(method, Private).Invoke(owner, null);
    static void Capture(string name) => PixelWorkshopValidation.CaptureCurrentGame(Path.GetFullPath(Output + "/" + name));
    static void Next() { phase++; frames = 0; }
    static void Check(bool value, string text) { if (!value) throw new Exception(text); checks++; Debug.Log("[WorkshopRefreshValidation] PASS " + text); }
    static void Finish(bool ok, string text)
    {
        SessionState.SetBool(Key, false); EditorApplication.update -= Poll; Time.timeScale = 1;
        Debug.Log("[WorkshopRefreshValidation] " + (ok ? "PASS " : "FAIL ") + text); EditorApplication.Exit(ok ? 0 : 1);
    }
}
