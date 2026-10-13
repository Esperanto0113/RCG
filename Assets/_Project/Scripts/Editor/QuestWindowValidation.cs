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

// Batch-only UI integration checks: fixture progress is in memory, all managers disable persistence in batch mode.
[InitializeOnLoad]
public static class QuestWindowValidation
{
    const string Key = "RCG.QuestWindowValidation";
    const string Output = "Docs/Design/quest-ui-2026-10-06/runtime";
    static int phase, frames, checks;
    static double deadline;
    static QuestWindowUI window;
    static QuestManager manager;
    static QuestWindowValidation() { if (SessionState.GetBool(Key, false)) Listen(); }
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Key, true); Listen(); EditorApplication.isPlaying = true;
    }
    static void Listen()
    {
        deadline = EditorApplication.timeSinceStartup + 150;
        EditorApplication.update -= Poll; EditorApplication.update += Poll;
    }
    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Finish(false, "Timeout at phase " + phase); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (phase == 0)
            {
                Directory.CreateDirectory(Output);
                EditorSceneManager.LoadSceneInPlayMode("Assets/_Project/Scenes/SampleScene.unity", new LoadSceneParameters(LoadSceneMode.Single));
                phase = 1; return;
            }
            if (++frames < 14) return;
            if (phase == 1)
            {
                var ui = Object.FindAnyObjectByType<PixelWorkshopUI>();
                if (ui == null || ui.PanelRoot == null) return;
                Time.timeScale = 0;
                PixelWorkshopValidation.CaptureCurrentGame(Path.GetFullPath(Output + "/game-before-quest.png"));
                var menu = Object.FindAnyObjectByType<ContentMenuUI>(); menu.Open();
                Require(menu.GetComponentsInChildren<Button>(true).Count(b => b.name == "Content_quests" && b.gameObject.activeSelf) == 1, "Exactly one menu entry");
                Click(menu.transform, "Content_quests");
                window = menu.GetComponent<QuestWindowUI>(); manager = QuestManager.Instance;
                Require(window.PageRoot.gameObject.activeInHierarchy && manager != null, "Menu opens real quest window");
                Require(manager.GetQuests(QuestPeriod.Daily).Count == 12, "Daily tasks loaded from runtime API");
                manager.Report("kills", 300); manager.Report("groups", 5); manager.Report("combat", 300);
                manager.Report("casts", 20); manager.Report("growth", 1); manager.Report("equipment", 1);
                manager.Report("elite", 1);
                var progress = (QuestProgress)typeof(QuestManager).GetField("progress", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager);
                progress.Data.idleSeconds = 7200;
                InvokeWindow("Refresh");
                float goldBeforeIdle = manager.GetComponent<PlayerStats>().gold;
                Require(!window.PageRoot.GetComponentsInChildren<Button>(true).Any(b => b.name == "ClaimIdleReward"), "Idle reward action is separate from quests");
                Require(manager.ClaimIdleReward(), "Independent idle claim prepares daily task fixture");
                Require(manager.IdleHoursAvailable == 0 && manager.GetComponent<PlayerStats>().gold > goldBeforeIdle, "Idle payout clears accrued time");
                InvokeWindow("Refresh");
                for (int i = 0; i < 3; i++)
                    Click(window.PageRoot.GetComponentsInChildren<RectTransform>().First(t => t.name == "QuestRow_" + i), "Claim");
                Require(manager.Activity(QuestPeriod.Daily) == 30, "Three individual claims grant activity 30");
                Click(window.PageRoot, "ClaimMilestone");
                Require(manager.GetMilestones(QuestPeriod.Daily).First(m => m.threshold == 25).claimed, "Selected milestone pays through UI");
                Click(window.PageRoot, "ClaimMilestone", false);
                CheckLabels(); Capture("daily-ready.png");
                Click(window.PageRoot, "ClaimAllQuests");
                Require(manager.Activity(QuestPeriod.Daily) == 100, "UI claim all reaches activity 100 without dungeon");
                Require(manager.DungeonTickets == 1 && manager.Sparkles == 30, "UI claim all pays four real milestones");
                window.SelectTab(0); phase = 2; frames = 0; return;
            }
            if (phase == 2)
            {
                CheckLabels(); Capture("daily.png");
                Click(window.PageRoot, "ClaimAllQuests", false);
                Require(manager.DungeonTickets == 1 && manager.Sparkles == 30, "Already claimed rewards cannot be taken twice");
                var dailyScroll = window.PageRoot.GetComponentInChildren<ScrollRect>();
                dailyScroll.verticalNormalizedPosition = 0; Canvas.ForceUpdateCanvases(); Capture("daily-bottom.png");
                Require(dailyScroll.content.rect.height > dailyScroll.viewport.rect.height / dailyScroll.content.localScale.y, "All twelve rows available by scrolling");
                window.SelectTab(1); phase = 3; frames = 0; return;
            }
            if (phase == 3)
            {
                Require(manager.GetQuests(QuestPeriod.Weekly).Count == 12, "Weekly API contains 12 tasks");
                foreach (int threshold in QuestDefinitions.Thresholds)
                { Click(window.PageRoot, "Milestone_" + threshold); CheckLabels(); }
                Capture("weekly.png");
                window.SelectTab(2); manager.ReportAchievement("sweep_casts", 100);
                phase = 4; frames = 0; return;
            }
            if (phase == 4)
            {
                InvokeWindow("Refresh"); CheckLabels(); Capture("achievements-sweep.png");
                var achievement = manager.GetAchievements(SkillCategory.Sweep).First(a => a.id == "sweep_casts");
                Require(achievement.complete && !achievement.claimed, "Completed achievement displayed");
                Click(window.PageRoot, "ClaimAllQuests");
                Require(manager.GetAchievements(SkillCategory.Sweep).First(a => a.id == "sweep_casts").tier == achievement.tier + 2, "Achievement claim collects both completed tiers");
                window.SelectCategory(1); phase = 5; frames = 0; return;
            }
            if (phase == 5)
            {
                CheckLabels(); Capture("achievements-wipe.png"); window.SelectCategory(2);
                phase = 6; frames = 0; return;
            }
            if (phase == 6)
            {
                CheckLabels(); Capture("achievements-spray.png");
                var page = window.PageRoot;
                foreach (var size in new[] { new Vector2(650, 840), new Vector2(360, 620), new Vector2(908, 380) })
                {
                    page.anchorMin = page.anchorMax = new Vector2(0, 1); page.sizeDelta = size;
                    Canvas.ForceUpdateCanvases(); InvokeWindow("Layout"); Canvas.ForceUpdateCanvases();
                    var scroll = page.GetComponentInChildren<ScrollRect>();
                    Require(Mathf.Abs(scroll.content.rect.width * scroll.content.localScale.x - size.x) < .1f, "No horizontal overflow " + size);
                    Require(scroll.viewport.rect.height > 0, "Quest scroll usable " + size);
                    scroll.verticalNormalizedPosition = 0; Canvas.ForceUpdateCanvases(); CheckLabels();
                }
                var popup = window.GetComponent<ContentPopupUI>(); popup.Close(); window.Open();
                Require(popup.ContentRoot.Cast<Transform>().Count(t => t.name == "QuestWindow") == 1, "Repeated open reuses one UI");
                Finish(true, checks + " checks passed; fixture runtime captures saved");
            }
        }
        catch (Exception error) { Finish(false, error.ToString()); }
    }
    static void CheckLabels()
    {
        foreach (var text in window.PageRoot.GetComponentsInChildren<TMP_Text>())
        {
            if (string.IsNullOrEmpty(text.text)) continue;
            text.ForceMeshUpdate(); Require(!text.isTextTruncated, "No truncated text: " + text.name + " / " + text.text);
        }
    }
    static void InvokeWindow(string method) => typeof(QuestWindowUI).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(window, null);
    static void Click(Transform root, string name, bool expected = true)
    {
        var button = root.GetComponentsInChildren<Button>(true).First(b => b.name == name);
        Require(button.interactable == expected, name + " expected state");
        if (expected) button.onClick.Invoke();
    }
    static void Capture(string filename) => PixelWorkshopValidation.CaptureCurrentGame(Path.GetFullPath(Output + "/" + filename));
    static void Require(bool value, string message)
    { if (!value) throw new Exception(message); checks++; Debug.Log("[QuestWindowValidation] PASS " + message); }
    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false); EditorApplication.update -= Poll;
        Debug.Log("[QuestWindowValidation] " + (success ? "PASS " : "FAIL ") + message);
        Time.timeScale = 1; EditorApplication.Exit(success ? 0 : 1);
    }
}
