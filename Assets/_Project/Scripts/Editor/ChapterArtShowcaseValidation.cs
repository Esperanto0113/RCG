using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class ChapterArtShowcaseValidation
{
    const string Key = "RCG.ChapterArtShowcase";
    static bool running;
    static double deadline;
    static ChapterArtShowcaseValidation() { if (SessionState.GetBool(Key, false)) Listen(); }
    public static void Run() { SessionState.SetBool(Key + ".Floors", false); SessionState.SetBool(Key + ".Frames", false); Begin(15); }
    public static void RunFloorAlignment() { SessionState.SetBool(Key + ".Floors", true); SessionState.SetBool(Key + ".Frames", false); Begin(15); }
    public static void RunFrames() { SessionState.SetBool(Key + ".Frames", true); Begin(15); }
    public static void RunAvailable()
    {
        int last = 0;
        for (int chapter = 1; chapter <= 15; chapter++)
        {
            bool complete = true;
            foreach (EncounterMode mode in Enum.GetValues(typeof(EncounterMode)))
                complete &= ChapterArtLibrary.Background(chapter, mode) != null;
            for (int role = 0; role < 6; role++)
                complete &= ChapterArtLibrary.Monster(chapter, role == 5 ? EncounterMode.Promotion : role == 4 ? EncounterMode.ChapterBoss : EncounterMode.Normal, role < 3 ? role : 99, role >= 3) != null;
            if (!complete) break;
            last = chapter;
        }
        Begin(last);
    }
    static void Begin(int last)
    {
        SessionState.SetInt(Key + ".LastChapter", last);
        if (!Application.isBatchMode) throw new InvalidOperationException("Run this fixture in a separate batch project.");
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/SampleScene.unity");
        SessionState.SetBool(Key, true); Listen(); EditorApplication.isPlaying = true;
    }
    static void Listen()
    {
        deadline = EditorApplication.timeSinceStartup + 300;
        EditorApplication.update -= Poll; EditorApplication.update += Poll;
    }
    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Finish(new Exception("Showcase timed out")); return; }
        if (running || !EditorApplication.isPlaying || StageManager.Instance == null || StageManager.Instance.enemySpawner.AliveEnemyCount == 0) return;
        running = true;
        StageManager.Instance.StartCoroutine(Execute(Scenarios()));
    }
    static IEnumerator Execute(IEnumerator root)
    {
        var stack = new Stack<IEnumerator>(); stack.Push(root);
        while (stack.Count > 0)
        {
            object next;
            try
            {
                var current = stack.Peek();
                if (!current.MoveNext()) { stack.Pop(); continue; }
                next = current.Current;
            }
            catch (Exception error) { Finish(error); yield break; }
            if (next is IEnumerator nested) stack.Push(nested); else yield return next;
        }
        Finish(null);
    }
    static IEnumerator Scenarios()
    {
        var manager = StageManager.Instance;
        manager.fadeSpeed = 30;
        manager.baseStageClearExp = manager.baseStageClearGold = 0;
        Object.FindAnyObjectByType<PlayerController>().SetMoveEnabled(false);
        CheckAndCapture(manager, "ch00-promotion");
        for (int chapter = 1; chapter <= SessionState.GetInt(Key + ".LastChapter", 15); chapter++)
        {
            var progress = manager.Progress;
            Set(progress, "Chapter", chapter); Set(progress, "Rank", chapter - 1);
            Set(progress, "Cleared", 200); Set(progress, "BossCleared", false); Set(progress, "Completed", false);
            if (SessionState.GetBool(Key + ".Floors", false))
                foreach (int stage in new[] { 1, 51, 101, 151 })
                {
                    if (!manager.FarmStage(stage)) throw new Exception("Cannot enter floor validation district");
                    yield return Ready(manager);
                    CheckAndCapture(manager, $"ch{chapter:00}-normal", $"floor-ch{chapter:00}-stage{stage:000}");
                }
            if (!manager.FarmStage(200)) throw new Exception("Cannot enter showcase normal stage");
            yield return Ready(manager);
            CheckAndCapture(manager, $"ch{chapter:00}-normal");
            if (!manager.Challenge(EncounterMode.ChapterBoss)) throw new Exception("Cannot enter showcase boss");
            yield return Ready(manager);
            foreach (var enemy in Object.FindObjectsByType<EnemyStats>())
            {
                Object.DestroyImmediate(enemy.gameObject);
                manager.enemySpawner.EnemyDead();
            }
            CheckAndCapture(manager, $"ch{chapter:00}-boss");
            Set(progress, "BossCleared", true);
            if (!manager.Challenge(EncounterMode.Promotion)) throw new Exception("Cannot enter showcase promotion");
            yield return Ready(manager);
            CheckAndCapture(manager, $"ch{chapter:00}-promotion");
        }
        Debug.Log($"PASS chapter art showcase: {1 + 3 * SessionState.GetInt(Key + ".LastChapter", 15)} live encounters use original backgrounds and monster artwork; all captures written");
        if (SessionState.GetBool(Key + ".Floors", false))
            Debug.Log("PASS floor alignment: 46 backgrounds and 60 additional normal district entries; projected floor error below one pixel");
    }
    static IEnumerator Ready(StageManager manager)
    {
        while (manager.IsTransitioning) yield return null;
        Object.FindAnyObjectByType<PlayerController>().SetMoveEnabled(false);
        yield return null;
    }
    static void CheckAndCapture(StageManager manager, string name, string captureName = null)
    {
        var enemies = Object.FindObjectsByType<EnemyStats>();
        int expected = manager.Mode == EncounterMode.Normal ? EnemySpawner.EnemiesPerStage : 1;
        if (enemies.Length != expected) throw new Exception($"Wrong enemy count in {name}: {enemies.Length}, expected {expected}");
        foreach (var enemy in enemies)
        {
            var animator = enemy.GetComponent<EnemySpriteAnimator>();
            if (!animator.HasOriginalArtwork) throw new Exception("Legacy sprite in " + name + ": " + enemy.enemyName);
            if (SessionState.GetBool(Key + ".Frames", false) && !animator.HasFrameAnimation)
                throw new Exception("Missing authored frames in " + name + ": " + enemy.enemyName);
        }
        var background = Object.FindAnyObjectByType<SeamlessBackgroundManager>();
        if (background.backgroundMaterial.mainTexture != ChapterArtLibrary.Background(manager.Progress.Chapter, manager.Mode))
            throw new Exception("Procedural background in " + name);
        CheckFloor(manager, background, name);
        ChapterEncounterValidation.Capture(captureName ?? "original-" + name);
    }
    [Serializable] sealed class FloorLayout { public FloorEntry[] backgrounds; }
    [Serializable] sealed class FloorEntry { public string key; public float groundFromBottom; }
    static void CheckFloor(StageManager manager, SeamlessBackgroundManager background, string name)
    {
        var layout = JsonUtility.FromJson<FloorLayout>(Resources.Load<TextAsset>("ChapterArt/layout").text);
        var entries = Array.FindAll(layout.backgrounds, entry => entry.key == name);
        if (entries.Length != 1 || entries[0].groundFromBottom <= .05f || entries[0].groundFromBottom >= .6f)
            throw new Exception("Missing, duplicate or invalid authored floor in " + name);
        var camera = Camera.main;
        Vector3 foot = manager.enemySpawner.spawnStartPoint.position + Vector3.down * .5f;
        Vector3 paintedFloor = background.transform.TransformPoint(new Vector3(0,
            background.centerY + background.tileHeight * (entries[0].groundFromBottom - .5f), background.z));
        float error = Mathf.Abs(camera.WorldToViewportPoint(foot).y - camera.WorldToViewportPoint(paintedFloor).y);
        if (error * 1920 > 1)
            throw new Exception($"Painted floor misses actor feet in {name}: {error * 1920:F2}px");
    }
    static void Set(ChapterProgress progress, string property, object value) => typeof(ChapterProgress).GetProperty(property, BindingFlags.Public | BindingFlags.Instance).SetValue(progress, value);
    static void Finish(Exception error)
    {
        EditorApplication.update -= Poll; SessionState.SetBool(Key, false);
        if (error != null) Debug.LogException(error);
        EditorApplication.Exit(error == null ? 0 : 1);
    }
}
