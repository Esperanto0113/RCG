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

// Real scene and isolated save file. Never reads or writes the user's progress.
[InitializeOnLoad]
public static class IdleRewardWindowValidation
{
    const string Key = "RCG.IdleRewardWindowValidation";
    const string Output = "Docs/Design/idle-reward-2026-10-13";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static int phase, frames, checks;
    static double deadline;
    static string directory, savePath;
    static QuestManager manager;
    static IdleRewardWindowUI window;
    static ContentMenuUI menu;
    static ContentPopupUI popup;
    static QuestProgress Progress => (QuestProgress)typeof(QuestManager).GetField("progress", Private).GetValue(manager);
    static IdleRewardWindowValidation() { if (SessionState.GetBool(Key, false)) Listen(); }
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Key, true); Listen(); EditorApplication.isPlaying = true;
    }
    static void Listen()
    {
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update -= Poll; EditorApplication.update += Poll;
    }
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
                var workshop = Object.FindAnyObjectByType<PixelWorkshopUI>();
                if (workshop == null || workshop.PanelRoot == null) return;
                Time.timeScale = 0;
                Capture("game.png");
                menu = Object.FindAnyObjectByType<ContentMenuUI>();
                window = menu.GetComponent<IdleRewardWindowUI>(); popup = menu.GetComponent<ContentPopupUI>();
                manager = QuestManager.Instance;
                Require(window != null && !window.IsOpen, "New player with no offline reward has no empty automatic popup");
                var quests = menu.GetComponent<QuestWindowUI>(); quests.Open();
                Require(!quests.PageRoot.GetComponentsInChildren<Button>(true).Any(b => b.name == "ClaimIdleReward"), "Quest page has no idle claim button");
                Capture("quests-separated.png"); popup.Close();
                directory = Path.Combine(Application.temporaryCachePath, "idle-ui-" + Guid.NewGuid());
                Directory.CreateDirectory(directory); savePath = Path.Combine(directory, "progress.json");
                var data = JsonUtility.FromJson<QuestSaveData>(JsonUtility.ToJson(Progress.Data));
                data.idleSeconds = 3600; data.lastSeenUtcTicks = DateTime.UtcNow.AddHours(-48).Ticks; data.highestStage = 10;
                File.WriteAllText(savePath, JsonUtility.ToJson(data));
                var player = manager.gameObject; Object.DestroyImmediate(manager);
                manager = player.AddComponent<QuestManager>(); manager.SavePathOverride = savePath;
                Require(manager.Ensure(), "Login loads isolated saved progress");
                Next(); return;
            }
            if (phase == 2)
            {
                Require(window.IsOpen, "Login automatically opens independent reward popup");
                Require(manager.IdleHoursAvailable == 12, "48 hours offline plus stored time is capped at 12 hours");
                Require(Label("IdleTime").text == "12시간 00분 00초", "Popup displays capped time");
                Require(Label("RewardStage").text.Contains("1-10"), "Popup shows highest stage used for rewards");
                var reward = manager.PreviewIdleReward(); var low = manager.BaselineReward(1, 12);
                Require(reward.gold > low.gold && reward.experience > low.experience, "Higher stage increases both rewards for equal time");
                Require(Label("GoldAmount").text == "+" + reward.gold.ToString("N0"), "Gold preview uses payout calculation");
                Require(Label("ExperienceAmount").text == "+" + reward.experience.ToString("N0"), "Experience preview uses payout calculation");
                Labels(); Capture("login-reward.png"); popup.Close(); Next(); return;
            }
            if (phase == 3)
            {
                Require(!window.IsOpen && manager.IdleHoursAvailable == 12, "Dismissal preserves rewards without repeating popup");
                menu.Open();
                Require(!menu.GetComponentsInChildren<Button>().Any(b => b.name == "Content_idle_rewards"), "Menu contains no idle reward entry");
                menu.Close();
                // Reopen directly only to exercise payout/retry on the already-tested login page.
                window.Open();
                Require(window.IsOpen, "Existing login reward page can be reused");
                var player = manager.GetComponent<PlayerStats>(); player.maxExp = 1e20f; player.currentExp = 0;
                float beforeGold = player.gold; var preview = manager.PreviewIdleReward();
                manager.SavePathOverride = directory; Click(window.PageRoot, "ClaimIdleReward");
                Require(window.IsOpen && manager.IdleHoursAvailable == 12 && player.gold == beforeGold && player.currentExp == 0,
                    "Failed save keeps popup and rolls back time, gold, experience");
                Require(Label("IdleRewardNotice").text.Contains("다시 시도"), "Save failure offers retry");
                manager.SavePathOverride = savePath; Click(window.PageRoot, "ClaimIdleReward");
                Require(!window.IsOpen && manager.IdleHoursAvailable == 0, "Successful reward claim closes popup and clears accrued time");
                Require(Math.Abs(player.gold - beforeGold - preview.gold) < 1, "Gold payout equals preview");
                Require(Math.Abs(player.currentExp - preview.experience) < 1, "Experience payout equals preview");
                var saved = JsonUtility.FromJson<QuestSaveData>(File.ReadAllText(savePath));
                Require(saved.idleSeconds == 0 && saved.daily.idleDays.Count == 1, "Receipt saved and idle quest tracks independent claim");
                float claimedGold = player.gold;
                window.PageRoot.GetComponentsInChildren<Button>(true).First(b => b.name == "ClaimIdleReward").onClick.Invoke();
                Require(player.gold == claimedGold, "Repeated click cannot grant a second payout");
                Next(); return;
            }
            if (phase == 4)
            {
                Require(!window.IsOpen, "Claimed login popup stays closed");
                window.Open(); Click(window.PageRoot, "ClaimIdleReward", false); Labels(); Capture("no-reward.png"); popup.Close();
                int session = manager.IdleRewardSession;
                manager.SendMessage("OnApplicationFocus", false); manager.SendMessage("OnApplicationFocus", true);
                Require(manager.IdleHoursAvailable == 0 && manager.IdleRewardSession == session, "Desktop focus change creates no offline reward or popup session");
                manager.SendMessage("OnApplicationPause", true);
                typeof(QuestManager).GetField("suspendedAt", Private).SetValue(manager, DateTime.UtcNow.AddHours(-2).Ticks);
                manager.SendMessage("OnApplicationPause", false);
                Require(manager.IdleRewardSession == session + 1 && Math.Abs(manager.IdleHoursAvailable - 2) < .01, "Mobile resume announces two accrued hours once");
                menu.GetComponent<QuestWindowUI>().Open(); Next(); return;
            }
            if (phase == 5)
            {
                Require(!window.IsOpen && popup.IsOpen, "Automatic reward waits for other content popup to close");
                popup.Close(); Next(); return;
            }
            if (phase == 6)
            {
                Require(window.IsOpen, "Deferred resume reward opens when popup becomes available");
                Labels(); Capture("resume-reward.png");
                foreach (var size in new[] { new Vector2(650, 840), new Vector2(360, 620), new Vector2(908, 380) })
                {
                    var page = window.PageRoot; page.anchorMin = page.anchorMax = new Vector2(0, 1); page.sizeDelta = size;
                    Canvas.ForceUpdateCanvases(); typeof(IdleRewardWindowUI).GetMethod("Layout", Private).Invoke(window, null); Canvas.ForceUpdateCanvases();
                    var scroll = page.GetComponentInChildren<ScrollRect>();
                    Require(scroll.viewport.rect.height > 0, "Scroll remains usable at " + size);
                    Require(Math.Abs(scroll.content.rect.width * scroll.content.localScale.x - size.x) < .1f, "No horizontal overflow at " + size);
                    Labels();
                }
                window.Open();
                Require(popup.ContentRoot.Cast<Transform>().Count(t => t.name == "IdleRewardWindow") == 1, "Repeated open reuses one reward page");
                Finish(true, checks + " checks passed");
            }
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }
    static TMP_Text Label(string name) => window.PageRoot.GetComponentsInChildren<TMP_Text>(true).First(t => t.name == name);
    static void Labels()
    {
        foreach (var label in window.PageRoot.GetComponentsInChildren<TMP_Text>())
        { label.ForceMeshUpdate(); Require(!label.isTextTruncated, "Readable label " + label.name); }
    }
    static void Click(Transform root, string name, bool expected = true)
    {
        var button = root.GetComponentsInChildren<Button>(true).First(b => b.name == name && b.gameObject.activeInHierarchy);
        Require(button.interactable == expected, "Button state " + name);
        if (expected) button.onClick.Invoke();
    }
    static void Next() { phase++; frames = 0; }
    static void Capture(string name) => PixelWorkshopValidation.CaptureCurrentGame(Path.GetFullPath(Output + "/" + name));
    static void Require(bool value, string message)
    { if (!value) throw new Exception(message); checks++; Debug.Log("[IdleRewardWindowValidation] PASS " + message); }
    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false); EditorApplication.update -= Poll;
        if (manager != null) manager.persist = false;
        if (directory != null && Directory.Exists(directory)) Directory.Delete(directory, true);
        if (directory != null && File.Exists(directory + ".tmp")) File.Delete(directory + ".tmp");
        Time.timeScale = 1;
        Debug.Log("[IdleRewardWindowValidation] " + (success ? "PASS " : "FAIL ") + message);
        EditorApplication.Exit(success ? 0 : 1);
    }
}
