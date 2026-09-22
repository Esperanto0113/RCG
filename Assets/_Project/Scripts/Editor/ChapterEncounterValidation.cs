using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class ChapterEncounterValidation
{
    static double deadline;
    static bool runningFlow;
    const string SessionKey = "RCG.ChapterValidation";
    [InitializeOnLoadMethod]
    static void Resume()
    {
        if (!SessionState.GetBool(SessionKey, false)) return;
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update -= CheckPlay;
        EditorApplication.update += CheckPlay;
    }
    // Use an isolated project copy; this enters Play Mode. Omit -quit.
    [MenuItem("RCG/Validate Chapter Encounters (Play Mode)")]
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/SampleScene.unity");
        SessionState.SetBool(SessionKey, true);
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update += CheckPlay;
        EditorApplication.isPlaying = true;
    }

    static void CheckPlay()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Finish(new Exception("Play mode timeout")); return; }
        if (runningFlow || !EditorApplication.isPlaying || StageManager.Instance == null) return;
        var m = StageManager.Instance;
        if (m.enemySpawner == null || m.enemySpawner.AliveEnemyCount == 0) return;
        runningFlow = true;
        m.StartCoroutine(ValidateEncounterAndStartFlow(m));
    }

    static IEnumerator ValidateEncounterAndStartFlow(StageManager m)
    {
        yield return null;
        try
        {
            Object.FindAnyObjectByType<PlayerController>().SetMoveEnabled(false);
            Require(m.Progress.Chapter == 0 && Enemies().Length == 1 && Enemies()[0].isBoss, "Tutorial boss only");
            m.Progress.Clear();
            foreach (int stage in new[] { 1, 10, 199, 200 })
            {
                while (m.Progress.Stage < stage) m.Progress.Clear();
                Spawn(m);
                Require(Enemies().Length == 100 && Enemies().Count(e => e.GetComponent<EliteMonster>() != null) == 1 &&
                    Enemies().All(e => !e.isBoss), "Normal stage " + stage + " has no bosses");
            }
            m.Progress.Clear();
            Require(m.Progress.Challenge(EncounterMode.ChapterBoss), "Boss challenge unlocked");
            Spawn(m);
            Require(Enemies().Length == 99 && Enemies().All(e => !e.isBoss && e.GetComponent<EliteMonster>() == null), "Boss approach has no elite");
            var normals = Enemies();
            foreach (var enemy in normals) { Object.DestroyImmediate(enemy.gameObject); m.enemySpawner.EnemyDead(); }
            Require(Enemies().Length == 1 && Enemies()[0].isBoss && m.enemySpawner.AliveEnemyCount == 1, "Boss appears after all normals");
            Require(Enemies()[0].enemyName == m.Chapter.Boss, "Chapter boss identity");
            float chapterBossHP = Enemies()[0].maxHP, chapterBossAttack = Enemies()[0].attackPower;
            Require(chapterBossHP == 4167 && chapterBossAttack == 1881, "Chapter 1 stage boss uses 9x stage-200 stats");
            m.Progress.Clear();
            Require(m.Progress.Challenge(EncounterMode.Promotion), "Promotion unlocked");
            Spawn(m);
            Require(Enemies().Length == 1 && Enemies()[0].isBoss && Enemies()[0].enemyName == m.Chapter.PromotionBoss, "Separate promotion boss");
            Require(Enemies()[0].GetComponent<EliteMonster>() == null, "Promotion has no elite");
            Require(Enemies()[0].maxHP == chapterBossHP * 2 && Enemies()[0].attackPower == chapterBossAttack * 2,
                "Promotion combat stats are exactly twice chapter boss stats");
            for (int chapter = 0; chapter <= 15; chapter++)
            foreach (EncounterMode mode in Enum.GetValues(typeof(EncounterMode)))
            {
                var texture = ChapterBackdrop.Create(chapter, 3, mode);
                Require(texture.width == 480 && texture.height == 120, "Backdrop builds");
                Object.DestroyImmediate(texture);
                Require(ChapterCatalog.Get(chapter).Boss != ChapterCatalog.Get(chapter).PromotionBoss, "Independent boss names");
            }
            Require(Object.FindAnyObjectByType<PixelWorkshopUI>() != null, "Workshop UI present");
            Debug.Log("PASS chapter encounter integration: tutorial, 1/10/199/200, delayed boss, promotion, 48 backdrops");
            runningFlow = true;
            m.StartCoroutine(Execute(Flow(m)));
        }
        catch (Exception e) { Finish(e); }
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
            if (next is IEnumerator nested) stack.Push(nested);
            else yield return next;
        }
        Debug.Log("PASS chapter gameplay flow: real deaths, challenge buttons, defeat/retry, advancement, no duplicate enemies");
        Finish(null);
    }

    static IEnumerator Flow(StageManager m)
    {
        // Suppress economy changes in the isolated test fixture, while retaining actual death/transition routines.
        m.baseStageClearGold = m.baseStageClearExp = 0;
        m.fadeSpeed = 20;
        KillEnemies();
        yield return Until(() => m.Progress.Chapter == 2 && !m.IsTransitioning);
        Require(Enemies().Length == 100 && m.currentStage == 1, "Promotion advances and spawns next chapter exactly once");
        while (m.Progress.Stage < 200) m.Progress.Clear();
        Require(!m.Progress.CanChallengeBoss, "Stage 200 must actually clear");
        Require(m.FarmStage(200), "Move to normal frontier");
        yield return Until(() => !m.IsTransitioning);
        KillEnemies();
        yield return Until(() => m.Progress.CanChallengeBoss && !m.IsTransitioning);
        Require(m.currentStage == 200 && m.Progress.Chapter == 2, "Stage 200 repeats until boss challenge");
        Capture("normal-200");
        Click("ChapterBossChallenge");
        yield return Until(() => !m.IsTransitioning);
        Require(Enemies().Length == 99 && Enemies().All(e => !e.isBoss), $"Button enters boss approach: count={Enemies().Length}, mode={m.Mode}");
        Object.FindAnyObjectByType<PlayerStats>().TakeDamage(float.MaxValue);
        yield return Until(() => m.Mode == EncounterMode.Normal && !m.IsTransitioning);
        Require(m.Progress.CanChallengeBoss && Enemies().Length == 100, "Boss defeat returns to farming without locking retry");
        Click("ChapterBossChallenge");
        yield return Until(() => !m.IsTransitioning);
        KillEnemies();
        yield return Until(() => Enemies().Length == 1 && Enemies()[0].isBoss);
        Capture("chapter-boss");
        KillEnemies();
        yield return Until(() => m.Progress.CanPromote && !m.IsTransitioning);
        Require(m.Progress.Chapter == 2 && Enemies().Length == 100, "Boss clear does not advance chapter");
        Click("PromotionChallenge");
        yield return Until(() => !m.IsTransitioning);
        Require(Enemies().Length == 1 && Enemies()[0].enemyName == m.Chapter.PromotionBoss, "Button enters distinct promotion");
        Capture("promotion");
        Object.FindAnyObjectByType<PlayerStats>().TakeDamage(float.MaxValue);
        yield return Until(() => m.Mode == EncounterMode.Normal && !m.IsTransitioning);
        Require(m.Progress.CanPromote && m.Progress.BossCleared, "Promotion defeat preserves boss clear");
        Click("PromotionChallenge");
        yield return Until(() => !m.IsTransitioning);
        KillEnemies();
        yield return Until(() => m.Progress.Chapter == 3 && !m.IsTransitioning);
        Require(m.currentStage == 1 && m.Progress.Rank == 2 && Enemies().Length == 100, "Only promotion advances chapter");
        yield return DeveloperNavigation(m);
    }

    static IEnumerator DeveloperNavigation(StageManager m)
    {
        var stats = Object.FindAnyObjectByType<PlayerStats>();
        float gold = stats.gold;
        float experience = stats.currentExp;
        int level = stats.level;
        var before = m.Progress;
        StageManager.Instance = null;
        Require(StageManager.Instance == m, "Manager reconnects after static reset");
        var restored = JsonUtility.FromJson<ChapterProgress>(JsonUtility.ToJson(before));
        Require(restored.Chapter == before.Chapter && restored.Stage == before.Stage && restored.Rank == before.Rank,
            "Progress survives Unity serialization");
        foreach (int stage in new[] { -1, 0, 201, 500 })
            Require(!m.DevelopmentJumpToEncounter(1, stage, EncounterMode.Normal, out _) && m.Progress == before,
                "Invalid developer stage leaves progress unchanged");
        Require(!m.DevelopmentJumpToEncounter(16, 1, EncounterMode.Normal, out _), "Invalid chapter rejected");
        Require(!m.DevelopmentJumpToEncounter(0, 1, EncounterMode.Normal, out _), "Tutorial is promotion only");
        Require(!m.DevelopmentJumpToEncounter(1, 1, (EncounterMode)99, out _), "Invalid mode rejected");
        m.fadeSpeed = 200;
        Time.timeScale = 20;
        for (int chapter = 0; chapter <= 15; chapter++)
        foreach (EncounterMode mode in Enum.GetValues(typeof(EncounterMode)))
        {
            if (chapter == 0 && mode != EncounterMode.Promotion) continue;
            int stage = chapter == 0 ? 1 : 200;
            Require(m.DevelopmentJumpToEncounter(chapter, stage, mode, out _), "Developer jump accepted");
            Require(!m.DevelopmentJumpToEncounter(1, 1, EncounterMode.Normal, out _), "Repeated jump during transition rejected");
            yield return Until(() => !m.IsTransitioning);
            Require(m.Progress.Chapter == chapter && m.Mode == mode && m.currentStage == stage,
                "Developer jump reaches requested chapter, mode and stage");
            Require(m.Progress.Rank == chapter - 1 && !m.Progress.Completed, "Jump sets prerequisite certificate only");
            Require(stats.gold == gold && stats.currentExp == experience && stats.level == level, "Jump gives no gold or experience");
            var enemies = Enemies();
            double offset = m.ScalingOffset;
            float baseHP = (float)Math.Ceiling(15 * (1 + .15 * offset) - 1e-6);
            float baseAttack = (float)Math.Ceiling(10 * (1 + .10 * offset) - 1e-6);
            foreach (var enemy in enemies)
            {
                int multiplier = chapter == 0 ? 1 : mode == EncounterMode.Promotion ? 18 :
                    enemy.GetComponent<EliteMonster>() != null ? 3 : 1;
                Require(enemy.maxHP == baseHP * multiplier && enemy.attackPower == baseAttack * multiplier,
                    $"Base stats and rank scaling: chapter {chapter}, {mode}, multiplier {multiplier}");
            }
            Require(enemies.Length == (mode == EncounterMode.Normal ? 100 : mode == EncounterMode.ChapterBoss ? 99 : 1),
                "Developer jump replaces old encounter without duplicate enemies");
            Require(enemies.Count(e => e.GetComponent<EliteMonster>() != null) == (mode == EncounterMode.Normal ? 1 : 0),
                "Developer jump respects elite composition");
            if (mode == EncounterMode.Promotion)
                Require(enemies[0].isBoss && enemies[0].enemyName == m.Chapter.PromotionBoss && m.Progress.CanPromote,
                    "Promotion jump uses target boss and unlocks retry");
            if (mode == EncounterMode.ChapterBoss)
                Require(m.Progress.CanChallengeBoss && enemies.All(e => !e.isBoss), "Boss jump prepares normal approach and retry");
        }
        Require(m.DevelopmentJumpToStage(50), "Legacy stage shortcut now bypasses locks");
        yield return Until(() => !m.IsTransitioning);
        Require(m.Progress.Chapter == 15 && m.currentStage == 50 && m.Progress.Cleared == 49, "Normal jump seeds previous stage clears");
        var preserved = m.Progress;
        Require(m.DevelopmentRestartEncounter(out _), "Developer retry accepted");
        yield return Until(() => !m.IsTransitioning);
        Require(m.Progress == preserved && m.Progress.Cleared == 49, "Retry preserves progress");
        Time.timeScale = 1;
        var opponent = Enemies()[0];
        opponent.attackPower = 1;
        opponent.rewardGold = opponent.rewardExp = 0;
        opponent.currentHP = opponent.maxHP = 100000;
        stats.baseHPRegen = stats.levelHPRegen = stats.goldHPRegen = 0;
        stats.currentHP = stats.GetFinalMaxHP();
        float health = stats.currentHP;
        var attacker = opponent.GetComponent<EnemyController>();
        attacker.StartAttack(stats);
        yield return new WaitForSeconds(.10f);
        opponent.TakeDamage(1, 0);
        yield return new WaitForSeconds(.14f);
        Require(stats.currentHP == health, "Enemy deals no damage during delayed windup");
        yield return new WaitForSeconds(.15f);
        Require(stats.currentHP < health, "Enemy damage follows resumed impact animation");
        attacker.StopAttack();
        health = stats.currentHP;
        attacker.StartAttack(stats);
        opponent.TakeDamage(float.MaxValue, 100);
        yield return new WaitForSeconds(.4f);
        Require(stats.currentHP == health, $"Lethal hit cancels pending retaliation ({health} -> {stats.currentHP})");
        Debug.Log("PASS live enemy timing: recoil delays damage, impact hits once, death cancels retaliation");
        Debug.Log("PASS developer navigation: 46 encounters at 20x, invalid inputs, prerequisites, retry, no jump rewards");

    }

    static IEnumerator Until(Func<bool> predicate)
    {
        float end = Time.realtimeSinceStartup + 12;
        while (!predicate())
        {
            if (Time.realtimeSinceStartup > end) throw new Exception("Gameplay flow timed out");
            yield return null;
        }
        Object.FindAnyObjectByType<PlayerController>().SetMoveEnabled(false);
    }
    static void KillEnemies()
    {
        foreach (var enemy in Enemies())
        {
            enemy.rewardGold = enemy.rewardExp = 0;
            enemy.TakeDamage(float.MaxValue, 100);
        }
    }
    static void Click(string name)
    {
        var ui = Object.FindAnyObjectByType<PixelWorkshopUI>();
        ui.SendMessage("UpdateValues");
        if (name == "ChapterBossChallenge" || name == "PromotionChallenge")
        {
            ui.GetComponentsInChildren<Button>(true).Single(b => b.name == "Tab_promotion").onClick.Invoke();
            // Until pauses the actor for stable captures; UI entry requires live combat.
            Object.FindAnyObjectByType<PlayerController>().SetMoveEnabled(true);
            var mode = name == "ChapterBossChallenge" ? EncounterMode.ChapterBoss : EncounterMode.Promotion;
            var window = Object.FindAnyObjectByType<PromotionWindowUI>();
            string reason = window.BlockReason(StageManager.Instance.Progress.Chapter, mode);
            Require(reason.Length == 0, name + " eligibility: " + reason);
            name += "_" + StageManager.Instance.Progress.Chapter;
        }
        var button = ui.GetComponentsInChildren<Button>(true).Single(b => b.name == name);
        Require(button.gameObject.activeInHierarchy && button.interactable, name + " available");
        button.onClick.Invoke();
    }
    public static void Capture(string name)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        var ui = Object.FindAnyObjectByType<PixelWorkshopUI>(); ui.SendMessage("UpdateValues");
        System.IO.Directory.CreateDirectory("Logs/ChapterValidation");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var body = player.GetComponent<Rigidbody>();
        var camera = Camera.main;
        var playerPosition = body.position; var cameraPosition = camera.transform.position;
        var enemy = Enemies().OrderBy(e => e.transform.position.x).First();
        float shift = enemy.transform.position.x - 1.4f - playerPosition.x;
        body.position += Vector3.right * shift;
        player.transform.position = body.position;
        camera.transform.position += Vector3.right * shift;
        Physics.SyncTransforms();
        var background = Object.FindAnyObjectByType<SeamlessBackgroundManager>();
        background.PrepareTilesAroundTarget();
        PixelWorkshopValidation.CaptureCurrentGame("Logs/ChapterValidation/" + name + ".png");
        body.position = playerPosition; player.transform.position = playerPosition;
        camera.transform.position = cameraPosition;
        Physics.SyncTransforms(); background.PrepareTilesAroundTarget();
    }

    static EnemyStats[] Enemies() => Object.FindObjectsByType<EnemyStats>();
    static void Spawn(StageManager manager)
    {
        foreach (var enemy in Enemies()) Object.DestroyImmediate(enemy.gameObject);
        manager.currentStage = manager.Progress.Stage;
        manager.enemySpawner.SpawnEnemy();
    }
    static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Finish(Exception error)
    {
        EditorApplication.update -= CheckPlay;
        SessionState.SetBool(SessionKey, false);
        if (error != null) Debug.LogException(error);
        if (Application.isBatchMode) EditorApplication.Exit(error == null ? 0 : 1);
        else EditorApplication.isPlaying = false;
    }
}
