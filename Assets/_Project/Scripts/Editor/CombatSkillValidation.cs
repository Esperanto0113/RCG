using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// 배치 전용: -executeMethod CombatSkillValidation.Run (검사가 끝나면 종료하므로 -quit는 생략)
// 빈 임시 씬에서 실제 Update/FixedUpdate/공격/사망 코루틴을 검증합니다. 씬/세이브를 저장하지 않습니다.
[InitializeOnLoad]
public static class CombatSkillValidation
{
    const string ActiveKey = "RCG.CombatSkillValidation.Active";
    static double deadline;
    static bool running;
    static int checks;
    static readonly List<GameObject> objects = new List<GameObject>();
    static PlayerStats player;
    static PlayerController controller;

    static CombatSkillValidation()
    {
        if (SessionState.GetBool(ActiveKey, false)) StartPolling();
    }

    public static void Run()
    {
        if (!Application.isBatchMode)
            throw new InvalidOperationException("CombatSkillValidation is batch-only; it exits the Editor.");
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
        if (EditorApplication.timeSinceStartup > deadline)
        {
            Finish(false, "90-second timeout");
            return;
        }
        if (running || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        running = true;
        Application.runInBackground = true;
        var hostObject = new GameObject("Combat validation runner");
        Object.DontDestroyOnLoad(hostObject);
        hostObject.AddComponent<EnemyStats>();
        var host = hostObject.AddComponent<EnemyController>();
        host.StartCoroutine(Execute(Scenarios()));
    }

    static IEnumerator Execute(IEnumerator root)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            object next = null;
            try
            {
                IEnumerator current = stack.Peek();
                if (!current.MoveNext()) { stack.Pop(); continue; }
                next = current.Current;
            }
            catch (Exception error)
            {
                Finish(false, error.ToString());
                yield break;
            }
            if (next is IEnumerator nested) stack.Push(nested);
            else yield return next;
        }
        Finish(true, checks + " checks passed");
    }

    static IEnumerator Scenarios()
    {
        NewPlayer(false);
        var a = Enemy("A", 1);
        var b = Enemy("B", 2);
        var c = Enemy("C", 3);
        var fourth = Enemy("Fourth", 4);
        var behind = Enemy("Behind", -1);
        var far = Enemy("Far", 8);
        var otherLane = Enemy("Other lane", 2);
        otherLane.transform.position += Vector3.forward * 2;
        var inactive = Enemy("Inactive", 0.3f);
        inactive.gameObject.SetActive(false);
        var dead = Enemy("Dead", 0.4f);
        dead.currentHP = 0;
        b.gameObject.AddComponent<BoxCollider>();
        b.gameObject.AddComponent<SphereCollider>();
        var skill = controller.tripleStrike;
        Require(skill.TryAttack(player, a, 1) == 3, "Exactly three targets despite extra colliders");
        Require(a.currentHP == 850 && b.currentHP == 850 && c.currentHP == 850, "150 percent damage to each target");
        Require(fourth.currentHP == 1000 && behind.currentHP == 1000 && far.currentHP == 1000 && otherLane.currentHP == 1000,
            "Fourth/behind/out-of-range/off-lane targets excluded");
        Require(inactive.currentHP == 1000 && dead.currentHP == 0, "Inactive/dead targets excluded");
        Require(skill.TryAttack(player, a, 1) == 0, "No repeat cast during cooldown");
        skill.TickCooldown(4.9f);
        Require(skill.TryAttack(player, a, 1) == 0, "Cooldown still blocks at 4.9 seconds");
        skill.TickCooldown(0.2f);
        Require(skill.TryAttack(player, a, 1) == 3, "Cast available after five seconds");
        skill.ResetCooldown();
        Require(skill.TryAttack(player, behind, -1) == 1 && behind.currentHP == 850, "Left-facing cast and fewer than three targets");
        skill.ResetCooldown();
        Require(skill.TryAttack(player, far, 1) == 0 && skill.RemainingCooldown == 0, "No eligible main target consumes no cooldown");
        skill.enabled = false;
        Require(skill.TryAttack(player, a, 1) == 0, "Disabled skill does not attack");
        skill.enabled = true;
        player.criticalChance = 100;
        player.armorIgnoreRate = 20;
        a.currentHP = 1000;
        a.defenseRate = 50;
        Require(skill.TryAttack(player, a, 1) == 3 && Mathf.Abs(a.currentHP - 865) < 0.01f,
            "Critical damage and target armor/armor-ignore applied once");

        Cleanup();
        NewPlayer(true);
        a = Enemy("Surviving main", 1, 10000);
        b = Enemy("Rear B", 2, 1);
        c = Enemy("Rear C", 3, 1);
        fourth = Enemy("Distant survivor", 4, 10000);
        yield return Until(() => controller.tripleStrike.LastHitCount == 3);
        controller.tripleStrike.enabled = false;
        Require(a.currentHP == 9850, "Skill replaces one basic attack, no extra basic hit");
        yield return Until(() => player.currentHP < player.maxHP);
        Require(player.currentHP == player.maxHP - 5, "Only living main target retaliates");
        yield return Until(() => b == null && c == null);
        Require(controller.CurrentTarget == a && controller.currentState == PlayerController.PlayerState.Fighting,
            "Rear deaths do not end fight against living main target");
        Require(player.gold == 6 && player.currentExp == 10, "Two rear deaths each grant rewards once");

        var nearby = Enemy("Next nearby target", 1.2f, 10000);
        a.TakeDamage(100000, 100);
        a.TakeDamage(100000, 100);
        yield return Until(() => controller.CurrentTarget == nearby && a == null);
        Require(controller.currentState == PlayerController.PlayerState.Fighting, "Retarget to nearby enemy without moving");
        Require(player.gold == 9, "Duplicate lethal damage does not duplicate rewards");
        Require(nearby.currentHP < 10000, "New main target receives basic attacks");
        Require(GetField<Coroutine>(nearby.GetComponent<EnemyController>(), "attackCoroutine") != null,
            "New main target starts its own counterattack");

        controller.SetMoveEnabled(false);
        float hp = player.currentHP;
        float targetHP = nearby.currentHP;
        float cooldown = controller.tripleStrike.RemainingCooldown;
        yield return new WaitForSeconds(0.25f);
        Require(player.currentHP == hp && nearby.currentHP == targetHP, "Pause stops both attack loops");
        Require(controller.tripleStrike.RemainingCooldown == cooldown, "Pause freezes skill cooldown");
        controller.SetMoveEnabled(true);
        yield return Until(() => nearby.currentHP < targetHP);
        Require(controller.tripleStrike.RemainingCooldown < cooldown, "Resume restarts combat and cooldown");
        nearby.TakeDamage(100000, 100);
        yield return Until(() => controller.currentState == PlayerController.PlayerState.Moving);
        float startX = player.transform.position.x;
        yield return new WaitForSeconds(0.15f);
        Require(player.transform.position.x > startX && controller.CurrentTarget == null,
            "No close target: clear stale target and resume movement");

        // Destroy/비활성화로 사망 콜백 자체가 오지 않아도 전투가 풀려야 합니다.
        Cleanup();
        NewPlayer(true);
        a = Enemy("Deactivated main", 1, 10000);
        yield return Until(() => controller.CurrentTarget == a && controller.tripleStrike.LastHitCount > 0);
        a.gameObject.SetActive(false);
        yield return Until(() => controller.currentState == PlayerController.PlayerState.Moving);
        Require(controller.CurrentTarget == null, "Deactivated target cannot leave the player stuck");

        Cleanup();
        NewPlayer(true);
        a = Enemy("Destroyed main", 1, 10000);
        yield return Until(() => controller.CurrentTarget == a && controller.tripleStrike.LastHitCount > 0);
        Object.Destroy(a.gameObject);
        yield return Until(() => controller.currentState == PlayerController.PlayerState.Moving);
        Require(controller.CurrentTarget == null, "Destroyed target does not throw or leave stale combat state");

        // 마지막 세 적 동시 처치: 실제 StageManager/Spawner로 보상과 다음 라운드를 검증합니다.
        Cleanup();
        NewPlayer(true);
        var canvas = Make("Canvas").AddComponent<Canvas>();
        var hud = Make("UpsideMenuBar");
        hud.transform.SetParent(canvas.transform, false);
        var stage = Make("StageManager").AddComponent<StageManager>();
        stage.enabled = false; // Start의 자동 스폰 대신 아래 세 마리만 넣습니다.
        stage.fadeSpeed = 100;
        var spawner = Make("Spawner").AddComponent<EnemySpawner>();
        spawner.EnemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Enemy.prefab");
        Require(spawner.EnemyPrefab != null, "Real enemy prefab available for next round");
        spawner.spawnStartPoint = Make("Spawn point").transform;
        spawner.spawnStartPoint.position = Vector3.right * 10;
        stage.enemySpawner = spawner;
        stage.playerRb = player.GetComponent<Rigidbody>();
        stage.playerStartPoint = Make("Player start").transform;
        SetField(spawner, "aliveEnemyCount", 3);
        a = Enemy("Final A", 1, 1);
        b = Enemy("Final B", 2, 1);
        c = Enemy("Final C", 3, 1);
        a.spawner = b.spawner = c.spawner = spawner;
        yield return Until(() => stage.currentStage == 2 && controller.currentState != PlayerController.PlayerState.Paused);
        Require(a == null && b == null && c == null, "All three final enemies finalized");
        Require(player.gold == 109 && player.currentExp == 315, "Three kills plus exactly one stage reward");
        Require(spawner.AliveEnemyCount == 100, "Next stage begins with all one hundred enemies");
        yield return new WaitForSeconds(0.2f);
        Require(stage.currentStage == 2 && player.gold == 109, "No duplicate stage transition or reward");

        var delayedReward = Enemy("Pending reward at death", 20, 1);
        player.currentExp = 0;
        player.maxExp = 5;
        delayedReward.TakeDamage(1000000, 100);
        player.TakeDamage(1000000);
        cooldown = controller.tripleStrike.RemainingCooldown;
        yield return new WaitForSeconds(0.2f);
        Require(controller.currentState == PlayerController.PlayerState.Dead && controller.tripleStrike.RemainingCooldown == cooldown,
            "Death stops attacks and freezes skill cooldown");
        yield return Until(() => delayedReward == null);
        Require(player.level == 2 && player.currentHP <= 0, "Delayed kill XP levels up without resurrecting a defeated player");
        yield return Until(() => controller.currentState != PlayerController.PlayerState.Dead &&
            controller.currentState != PlayerController.PlayerState.Paused);
        Require(stage.currentStage == 2 && player.currentHP == player.GetFinalMaxHP(), "Defeat restarts same round and restores HP");
        Require(controller.tripleStrike.RemainingCooldown == 0, "Round restart resets trial skill cooldown");

        // 무적 시험 대상에 이펙트를 생성하고 수명 종료 후 제거되는지 확인합니다.
        controller.SetMoveEnabled(false);
        var visualTarget = Enemy("Effect target", player.transform.position.x + 1, 10000);
        controller.tripleStrike.showEffect = true;
        Require(controller.tripleStrike.TryAttack(player, visualTarget, 1) > 0, "Visual cast still deals damage");
        Require(Object.FindObjectsByType<TripleStrikeEffect>().Length == 1, "One effect per cast");
        yield return new WaitForSeconds(0.35f);
        Require(Object.FindObjectsByType<TripleStrikeEffect>().Length == 0, "Effect cleans itself up");

        Cleanup();
        EditorSceneManager.LoadSceneInPlayMode("Assets/_Project/Scenes/SampleScene.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        controller = Object.FindAnyObjectByType<PlayerController>();
        var skillManager = controller != null ? controller.GetComponent<PlayerSkillManager>() : null;
        Require(skillManager != null && skillManager.GetEquipped(0)?.skillId == "sweep_basic" && skillManager.showEffects,
            "SampleScene has data-driven sweep equipped without manual setup");
        yield return Until(() => skillManager.LastHitCount > 0, 30);
        Require(skillManager.LastHitCount == 3, "SampleScene first auto-cast hits three actual spawned enemies");
        Require(controller.currentState == PlayerController.PlayerState.Fighting &&
            Mathf.Abs(controller.GetComponent<Rigidbody>().linearVelocity.x) < 0.001f,
            "SampleScene stays stationary during the skill");
        int damaged = 0;
        foreach (var obj in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            var enemy = obj.GetComponent<EnemyStats>();
            if (enemy.currentHP < enemy.maxHP) damaged++;
        }
        Require(damaged == 3, "SampleScene first cast damages only its three selected targets");
        controller.SetMoveEnabled(false);
        float remaining = skillManager.GetCooldown("sweep_basic");
        yield return new WaitForSeconds(0.2f);
        Require(skillManager.GetCooldown("sweep_basic") == remaining, "Data-driven skill clock freezes while paused");
        controller.SetMoveEnabled(true);
        yield return new WaitForSeconds(0.2f);
        Require(skillManager.GetCooldown("sweep_basic") < remaining, "Data-driven skill clock resumes");
        var sceneSpawner = Object.FindAnyObjectByType<EnemySpawner>();
        Require(sceneSpawner.AliveEnemyCount == 100 && GameObject.FindGameObjectsWithTag("Enemy").Length == 100,
            "Actual scene contains all five groups at once");
        var follow = Object.FindAnyObjectByType<CameraFollow>();
        Require(follow != null && !follow.limitX, "Camera follows the full continuous stage");
        controller.SetMoveEnabled(false);
        var body = controller.GetComponent<Rigidbody>();
        Vector3 farPosition = body.position;
        farPosition.x = sceneSpawner.spawnStartPoint.position.x + sceneSpawner.GetSpawnOffset(99);
        body.position = farPosition;
        Physics.SyncTransforms();
        yield return new WaitForSeconds(0.8f);
        Require(follow.transform.position.x > 70 && Mathf.Abs(body.position.y - farPosition.y) < 0.001f,
            "Camera and player remain valid at the final group beyond the old boundary");
    }

    static void NewPlayer(bool automatic)
    {
        var obj = Make("Validation player");
        obj.tag = "Player";
        var body = obj.AddComponent<Rigidbody>();
        body.useGravity = false;
        player = obj.AddComponent<PlayerStats>();
        player.maxHP = player.currentHP = 100000;
        player.maxExp = 100000;
        player.baseHPRegen = 0;
        player.baseAttackSpeed = 8;
        player.criticalChance = -1; // Random == 0일 때도 우발적인 치명타가 나오지 않게 합니다.
        controller = obj.AddComponent<PlayerController>();
        controller.enabled = automatic;
        controller.tripleStrike.showEffect = false;
        obj.GetComponent<CleanerSpriteAnimator>().SetMoving(false);
    }

    static EnemyStats Enemy(string name, float x, float hp = 1000)
    {
        var obj = Make(name);
        obj.tag = "Enemy";
        obj.transform.position = new Vector3(x, 0, 0);
        var enemy = obj.AddComponent<EnemyStats>();
        enemy.currentHP = enemy.maxHP = hp;
        enemy.attackPower = 10;
        obj.AddComponent<EnemyController>();
        return enemy;
    }

    static IEnumerator Until(Func<bool> condition, float seconds = 5)
    {
        float timeout = Time.realtimeSinceStartup + seconds;
        while (!condition())
        {
            if (Time.realtimeSinceStartup > timeout) throw new Exception("Scenario timed out");
            yield return null;
        }
    }

    static GameObject Make(string name)
    {
        var obj = new GameObject(name);
        objects.Add(obj);
        return obj;
    }

    static void Cleanup()
    {
        foreach (var obj in objects) if (obj != null) Object.DestroyImmediate(obj);
        objects.Clear();
        StageManager.Instance = null;
    }

    static T GetField<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(obj);
    static void SetField(object obj, string name, object value) => obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(obj, value);
    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
        Debug.Log("[CombatSkillValidation] PASS " + message);
    }

    static void Finish(bool success, string message)
    {
        SessionState.SetBool(ActiveKey, false);
        EditorApplication.update -= Poll;
        Debug.Log("[CombatSkillValidation] " + (success ? "SUCCESS " : "FAIL ") + message);
        EditorApplication.Exit(success ? 0 : 1);
    }
}
