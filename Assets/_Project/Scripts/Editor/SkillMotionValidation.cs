using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Isolated batch project only: -executeMethod SkillMotionValidation.Run (omit -quit).
[InitializeOnLoad]
public static class SkillMotionValidation
{
    const string ActiveKey = "RCG.SkillMotionValidation.Active";
    static readonly List<GameObject> objects = new List<GameObject>();
    static double deadline;
    static bool running;
    static int checks;
    static PlayerStats player;
    static PlayerController controller;
    static PlayerSkillManager manager;
    static CleanerSpriteAnimator animator;
    static SkillCatalog catalog;

    static SkillMotionValidation()
    {
        if (SessionState.GetBool(ActiveKey, false)) PollStart();
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch-only: exits the Editor.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(ActiveKey, true);
        PollStart();
        EditorApplication.isPlaying = true;
    }

    static void PollStart()
    {
        deadline = EditorApplication.timeSinceStartup + 90;
        EditorApplication.update -= Poll;
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Finish(false, "Timeout"); return; }
        if (running || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        running = true;
        Application.runInBackground = true;
        var host = new GameObject("Skill motion validation host", typeof(EnemyStats), typeof(EnemyController));
        Object.DontDestroyOnLoad(host);
        host.GetComponent<EnemyController>().StartCoroutine(Execute(Scenarios()));
    }

    static IEnumerator Execute(IEnumerator root)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            object next;
            try
            {
                var iterator = stack.Peek();
                if (!iterator.MoveNext()) { stack.Pop(); continue; }
                next = iterator.Current;
            }
            catch (Exception error) { Finish(false, error.ToString()); yield break; }
            if (next is IEnumerator nested) stack.Push(nested);
            else yield return next;
        }
        Finish(true, checks + " checks passed");
    }

    static IEnumerator Scenarios()
    {
        catalog = AssetDatabase.LoadAssetAtPath<SkillCatalog>("Assets/_Project/Data/Skills/StarterSkillCatalog.asset");
        Require(catalog != null && catalog.IsValid(out _), "Catalog and all motion references load");
        foreach (var skill in catalog.skills)
        {
            string motionName = skill.name + "_East";
            Require(skill.motion.name == motionName && skill.motion.frames.Length >= 8 &&
                skill.motion.impactFrames.Length == (skill.behavior == SkillBehavior.Focus ? skill.hitCount : 1),
                "Unique authored motion and impact count: " + skill.skillId);
            foreach (Sprite sprite in skill.motion.frames)
                Require(sprite.rect.size == new Vector2(68, 68) && sprite.pixelsPerUnit == 48 &&
                    Vector2.Distance(sprite.pivot, new Vector2(27, 33)) < 0.001f &&
                    sprite.texture.filterMode == FilterMode.Point && sprite.texture.mipmapCount == 1,
                    "Pixel import, body pivot and baseline: " + motionName + "/" + sprite.name);
        }

        NewPlayer(false, "sweep_basic", "wipe_focus", "spray_detergent");
        var target = Enemy("Main", 1, 10000);
        var corpse = Enemy("Basic-attack casualty", 2, 1);
        animator.PlayBasicAttack(10f);
        int action = animator.AttackSequence;
        corpse.TakeDamage(100, 0);
        Require(manager.TryCast(target, 1), "Ready skill interrupts a basic animation");
        Require(animator.IsPlayingSkill && animator.IsAttacking && animator.AttackSequence == action,
            "Skill priority retains pending death's action ticket");
        Require(target.currentHP == 10000 && manager.CastCount == 1, "Windup does not deal early damage");
        Sprite first = player.GetComponentInChildren<SpriteRenderer>().sprite;
        animator.PlayBasicAttack(0.01f);
        animator.SetMoving(true);
        Require(player.GetComponentInChildren<SpriteRenderer>().sprite == first && !animator.IsWalking && controller.IsMotionInProgress,
            "Basic and movement cannot overwrite skill");
        Require(!manager.TryCast(target, 1) && manager.CastCount == 1 && manager.GetCooldown("wipe_focus") == 0,
            "Another slot is blocked without damage, cooldown or slot advance");
        manager.Unequip(1); manager.Equip("wipe_focus", 1);
        Require(!manager.TryCast(target, 1), "Changing equipment cannot bypass animation lock");
        yield return null;
        Require(corpse != null && corpse.IsDead && player.gold == 0, "Dead enemy stays visible without early reward");
        Advance(animator.SkillTimeRemaining - 0.01f);
        Require(target.currentHP == 9850 && manager.LastDamageTicks == 1, "Impact frame deals exactly one hit");
        Require(animator.IsPlayingSkill && player.GetComponentInChildren<SpriteRenderer>().sprite == catalog.Find("sweep_basic").motion.frames[7],
            "Last resting frame still owns action lock for its duration");
        Require(!manager.TryCast(target, 1), "Last-frame hold blocks the next skill");
        Advance(0.011f);
        Require(!animator.IsAttacking && manager.CastTimeRemaining == 0, "Actual final-frame completion releases lock");
        Require(manager.TryCast(target, 1) && manager.LastCastId == "wipe_focus" && animator.AttackSequence == action + 1,
            "Next skill starts immediately after previous completion");
        // Enemy death art has its own 0.72s clock, independent of the manually advanced player clock.
        yield return Until(() => corpse == null);
        Require(corpse == null && player.gold == 3 && animator.IsPlayingSkill,
            "Previous casualty finalizes once even when another skill is already playing");

        // Actual frame-driven combat: a ten-second basic interval must not extend skill recovery.
        Cleanup();
        NewPlayer(true, "spray_detergent", "wipe_focus", "sweep_basic");
        player.baseAttackSpeed = 0.1f;
        target = Enemy("Slow basic / skill chain", 1, 100000);
        yield return Until(() => manager.CastCount == 1);
        Require(manager.LastCastId == "spray_detergent" && animator.AttackSequence == 1,
            "Automatic combat selects skill before starting any basic motion");
        float start = Time.time;
        float remaining = manager.CastTimeRemaining;
        float x = player.transform.position.x;
        yield return new WaitForSeconds(0.15f);
        Require(manager.CastCount == 1 && manager.IsCasting && Mathf.Abs(player.transform.position.x - x) < 0.001f,
            "No overlap or movement during spray playback");
        yield return Until(() => manager.CastCount == 2);
        Require(manager.LastCastId == "wipe_focus" && Time.time - start >= remaining - 0.05f && Time.time - start < 1.5f,
            "Spray-to-wipe delay follows 0.82s motion, not 10s basic interval");
        start = Time.time; remaining = manager.CastTimeRemaining;
        yield return Until(() => manager.CastCount == 3);
        Require(manager.LastCastId == "sweep_basic" && Time.time - start >= remaining - 0.05f && Time.time - start < 1.5f,
            "Wipe-to-sweep delay follows revised 0.85s rag motion");
        yield return Until(() => animator.IsAttacking && !animator.IsPlayingSkill);
        Require(manager.CastCount == 3, "Basic attack resumes when all equipped skills are cooling down");
        manager.Tick(20f);
        Require(manager.TryCast(target, 1) && manager.CastCount == 4,
            "External ready skill can replace the running ten-second basic attack");
        start = Time.time; remaining = manager.CastTimeRemaining;
        yield return Until(() => manager.CastCount == 5);
        Require(Time.time - start >= remaining - 0.05f && Time.time - start < 1.5f,
            "Preempting skill discards the old basic attack's remaining wait");

        Cleanup();
        NewPlayer(true, "wipe_focus", "spray_detergent");
        player.baseAttackSpeed = 100f;
        target = Enemy("Fast basic / full motion", 1, 100000);
        yield return Until(() => manager.CastCount == 1);
        start = Time.time; remaining = manager.CastTimeRemaining;
        yield return new WaitForSeconds(0.2f);
        Require(manager.CastCount == 1 && animator.IsPlayingSkill, "100 attacks/s cannot shorten the skill animation");
        yield return Until(() => manager.CastCount == 2);
        Require(Time.time - start >= remaining - 0.05f, "Fast attack speed still waits for skill completion");

        // Lethal multi-target skill: hold all bodies, rewards and the stage until completion.
        Cleanup();
        NewPlayer(true, "sweep_basic");
        player.baseAttackSpeed = 100f;
        var canvas = Make("Canvas").AddComponent<Canvas>();
        Make("UpsideMenuBar").transform.SetParent(canvas.transform, false);
        var stage = Make("StageManager").AddComponent<StageManager>();
        stage.enabled = false; stage.fadeSpeed = 100;
        var spawner = Make("Spawner").AddComponent<EnemySpawner>();
        spawner.EnemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Enemy.prefab");
        spawner.spawnStartPoint = Make("Spawn point").transform;
        spawner.spawnStartPoint.position = Vector3.right * 10;
        stage.enemySpawner = spawner;
        stage.playerRb = player.GetComponent<Rigidbody>();
        stage.playerStartPoint = Make("Player start").transform;
        typeof(EnemySpawner).GetField("aliveEnemyCount", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(spawner, 3);
        var a = Enemy("Final A", 1, 1); var b = Enemy("Final B", 2, 1); var c = Enemy("Final C", 3, 1);
        a.spawner = b.spawner = c.spawner = spawner;
        yield return Until(() => manager.LastHitCount == 3);
        Require(a.IsDead && b.IsDead && c.IsDead && animator.IsPlayingSkill, "All selected enemies die while sweep is playing");
        yield return new WaitForSeconds(0.3f);
        Require(a != null && b != null && c != null && player.gold == 0 && stage.currentStage == 1,
            "Lethal skill preserves bodies and defers rewards and stage transition");
        yield return Until(() => stage.currentStage == 2);
        Require(a == null && b == null && c == null && player.gold == 109 && !animator.IsPlayingSkill,
            "Completion removes all three enemies and awards kills plus stage exactly once");
        yield return new WaitForSeconds(0.2f);
        Require(stage.currentStage == 2 && player.gold == 109, "No duplicate deferred rewards");

        Cleanup();
        NewPlayer(false, "wipe_focus", "spray_detergent");
        target = Enemy("Death interrupt", 1, 10000);
        manager.TryCast(target, 1);
        player.TakeDamage(10000000);
        Require(controller.currentState == PlayerController.PlayerState.Dead && !animator.IsPlayingSkill && !animator.IsAttacking,
            "Player defeat cancels skill and takes highest priority");
        Require(!manager.TryCast(target, 1), "Defeated player cannot cast");
        controller.RestoreAfterRoundRestart();
        Require(!manager.IsCasting && manager.CastTimeRemaining == 0 && manager.GetCooldown("wipe_focus") == 0,
            "Round restart clears motion lock and cooldown");
        Require(manager.TryCast(target, 1), "No stale cast lock after reset");
        animator.enabled = false;
        Require(!manager.IsCasting && !controller.IsMotionInProgress && !manager.TryCast(target, 1),
            "Disabled animator releases pending action but cannot start invisible skills");
        Cleanup();
        // Verify three separate impacts, pause, direction and cancellation using the same frame clock.
        NewPlayer(false, "wipe_focus");
        target = Enemy("Timed focus", -1, 10000);
        Require(manager.TryCast(target, -1), "Left-facing focus begins");
        var visual = player.GetComponentInChildren<SpriteRenderer>();
        Require(visual.flipX && target.currentHP == 10000, "Left-facing windup is mirrored with no damage");
        Advance(0.281f);
        Require(target.currentHP == 9900 && manager.LastDamageTicks == 1, "First scrub deals one third");
        controller.SetMoveEnabled(false);
        float paused = manager.CastTimeRemaining;
        Advance(1f);
        Require(target.currentHP == 9900 && manager.CastTimeRemaining == paused, "Pause freezes pending hits and pose");
        controller.SetMoveEnabled(true);
        Advance(0.14f);
        Require(target.currentHP == 9800 && manager.LastDamageTicks == 2, "Second scrub is a distinct hit");
        Advance(0.14f);
        Require(target.currentHP == 9700 && manager.LastDamageTicks == 3, "Third scrub completes original total damage");
        manager.ResetCombat();
        Require(visual.transform.localPosition == Vector3.zero && visual.transform.localRotation == Quaternion.identity && !visual.flipX,
            "Reset restores baseline visual pose");
        Require(manager.TryCast(target, -1), "New focus can begin after reset");
        manager.enabled = false;
        Advance(2f);
        Require(target.currentHP == 9700 && !animator.IsPlayingSkill, "Disabled manager cancels all pending hits");
        Cleanup();
        yield return CheckStageWaves();
    }

    static IEnumerator CheckStageWaves()
    {
        foreach (int stageNumber in new[] { 1, 10, 20 })
        {
            NewPlayer(false);
            var canvas = Make("Wave canvas").AddComponent<Canvas>();
            Make("UpsideMenuBar").transform.SetParent(canvas.transform, false);
            var stage = Make("Wave stage").AddComponent<StageManager>();
            stage.enabled = false;
            stage.currentStage = stageNumber;
            stage.fadeSpeed = 100;
            stage.playerRb = player.GetComponent<Rigidbody>();
            stage.playerStartPoint = Make("Wave player start").transform;
            var spawner = Make("Wave spawner").AddComponent<EnemySpawner>();
            spawner.EnemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Enemy.prefab");
            spawner.spawnStartPoint = Make("Wave spawn start").transform;
            spawner.spawnStartPoint.position = Vector3.right * 10;
            stage.enemySpawner = spawner;
            spawner.SpawnEnemy();
            var enemies = new List<EnemyStats>(Object.FindObjectsByType<EnemyStats>(FindObjectsSortMode.None));
            enemies.RemoveAll(enemy => enemy.spawner != spawner);
            enemies.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
            Require(enemies.Count == 100 && spawner.AliveEnemyCount == 100, "All 100 enemies exist from stage start");
            int elites = 0, bosses = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                bool boss = stageNumber % 10 == 0 && i == 99;
                bool elite = i == 99 && !boss;
                Require((enemies[i].GetComponent<BossMonster>() != null) == boss && enemies[i].isBoss == boss &&
                    (enemies[i].GetComponent<EliteMonster>() != null) == elite, $"Correct monster at {stageNumber}/{i + 1}");
                if (elite) elites++;
                if (boss) bosses++;
                Require(enemies[i].SpawnGroupIndex == i / 20, "Each enemy retains its authored group index");
                if (i > 0)
                {
                    float gap = i % 20 == 0 ? 12f : 0.65f;
                    Require(Mathf.Abs(enemies[i].transform.position.x - enemies[i - 1].transform.position.x - gap) < 0.001f,
                        "Compact groups separated by twelve-unit gaps");
                }
            }
            Require(elites == (stageNumber % 10 == 0 ? 0 : 1) && bosses == (stageNumber % 10 == 0 ? 1 : 0),
                "Only the hundredth enemy is elite or boss");
            for (int group = 0; group < 5; group++)
            {
                float beforeGold = player.gold;
                float killGold = 0;
                Vector3 beforePosition = player.transform.position;
                for (int i = group * 20; i < (group + 1) * 20; i++)
                {
                    killGold += enemies[i].rewardGold;
                    enemies[i].TakeDamage(10000000, 100);
                }
                if (group < 4)
                {
                    int expected = 100 - (group + 1) * 20;
                    yield return Until(() => spawner.AliveEnemyCount == expected);
                    Require(!stage.IsTransitioning && stage.currentStage == stageNumber &&
                        player.transform.position == beforePosition && stage.fadeImage.color.a == 0,
                        "Group clear does not fade, teleport or advance stage");
                    Require(enemies[(group + 1) * 20] != null, "Next group keeps its original spawned objects");
                }
                else yield return Until(() => !stage.IsTransitioning && stage.currentStage == stageNumber + 1);
                float clearGold = group == 4 ? Mathf.Ceil(stage.baseStageClearGold * Mathf.Pow(stage.stageClearGoldGrowth, stageNumber - 1)) : 0;
                Require(Mathf.Abs(player.gold - beforeGold - killGold - clearGold) < 0.01f,
                    "Clear bonus is paid only after all hundred enemies");
            }
            Require(spawner.AliveEnemyCount == 100, "Next stage places all five groups at once");
            float savedGold = player.gold;
            stage.RestartCurrentRound();
            yield return Until(() => !stage.IsTransitioning);
            Require(stage.currentStage == stageNumber + 1 && spawner.AliveEnemyCount == 100 && player.gold == savedGold,
                "Defeat retry restores entire stage with no clear bonus");
            foreach (var enemy in Object.FindObjectsByType<EnemyStats>(FindObjectsSortMode.None))
                if (enemy.spawner == spawner) Object.DestroyImmediate(enemy.gameObject);
            Cleanup();
        }
    }

    static void NewPlayer(bool automatic, params string[] loadout)
    {
        var obj = Make("Skill motion player"); obj.tag = "Player";
        obj.AddComponent<Rigidbody>().useGravity = false;
        player = obj.AddComponent<PlayerStats>();
        player.maxHP = player.currentHP = 100000; player.maxExp = 100000;
        player.baseHPRegen = 0; player.criticalChance = -1;
        manager = obj.AddComponent<PlayerSkillManager>();
        manager.catalog = catalog; manager.persistLoadout = false; manager.showEffects = false;
        manager.EnsureInitialized(); manager.RestoreLoadout(new SkillLoadoutData { equippedSkillIds = loadout });
        controller = obj.AddComponent<PlayerController>(); controller.enabled = automatic;
        animator = obj.GetComponent<CleanerSpriteAnimator>(); animator.SetMoving(false);
    }

    static EnemyStats Enemy(string name, float x, float hp)
    {
        var obj = Make(name); obj.tag = "Enemy"; obj.transform.position = Vector3.right * x;
        var stats = obj.AddComponent<EnemyStats>(); stats.maxHP = stats.currentHP = hp; stats.attackPower = 10;
        obj.AddComponent<EnemyController>(); return stats;
    }

    static void Advance(float deltaTime) => typeof(CleanerSpriteAnimator)
        .GetMethod("UpdateSkillAnimation", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(animator, new object[] { deltaTime });

    static IEnumerator Until(Func<bool> condition)
    {
        float timeout = Time.realtimeSinceStartup + 8;
        while (!condition())
        {
            if (Time.realtimeSinceStartup > timeout) throw new Exception("Scenario timed out");
            yield return null;
        }
    }

    static GameObject Make(string name) { var obj = new GameObject(name); objects.Add(obj); return obj; }
    static void Cleanup()
    {
        foreach (var obj in objects) if (obj != null) Object.DestroyImmediate(obj);
        objects.Clear(); StageManager.Instance = null;
    }
    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++; Debug.Log("[SkillMotionValidation] PASS " + message);
    }
    static void Finish(bool success, string message)
    {
        SessionState.SetBool(ActiveKey, false); EditorApplication.update -= Poll;
        Debug.Log("[SkillMotionValidation] " + (success ? "SUCCESS " : "FAIL ") + message);
        EditorApplication.Exit(success ? 0 : 1);
    }
}
