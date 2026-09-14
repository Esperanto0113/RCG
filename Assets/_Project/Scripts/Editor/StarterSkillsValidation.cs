using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Invoked from SkillWindowValidation in Play Mode; no real save files or shared data are changed.
public static class StarterSkillsValidation
{
    static readonly List<GameObject> objects = new List<GameObject>();
    static PlayerSkillManager manager;
    static PlayerStats player;
    static SkillCatalog catalog;
    static int checks;

    public static int RunChecks()
    {
        checks = 0;
        catalog = AssetDatabase.LoadAssetAtPath<SkillCatalog>("Assets/_Project/Data/Skills/StarterSkillCatalog.asset");
        try
        {
            Require(catalog != null && catalog.IsValid(out _) && catalog.skills.Count == 6, "Six valid authored skill assets");
            string dataBefore = JsonUtility.ToJson(catalog.skills[0]);
            CheckSaveFiles();
            CheckCastLogs();
            CheckGroupBoundaries();
            NewPlayer();
            Require(manager.GetEquipped(0)?.skillId == "sweep_basic", "Initial loadout preserves existing sweep");
            Require(!manager.Equip("missing", 0) && !manager.Equip("wipe_focus", 5), "Unknown IDs and sixth slots rejected");
            Require(!manager.Equip("sweep_basic", 1), "Duplicate skill rejected");
            for (int i = 1; i < 5; i++) Require(manager.Equip(catalog.skills[i].skillId, i), "Equip slot " + (i + 1));
            Require(manager.Equip("spray_coating", 4) && manager.GetEquipped(4).skillId == "spray_coating", "Sixth known skill can replace one of five slots");
            SkillLoadoutData snapshot = manager.CaptureLoadout();
            snapshot.equippedSkillIds[0] = "bad";
            Require(manager.GetEquipped(0).skillId == "sweep_basic", "Export is a defensive copy");
            string json = JsonUtility.ToJson(manager.CaptureLoadout());
            manager.RestoreLoadout(new SkillLoadoutData());
            Require(manager.GetEquipped(0) == null, "All-empty loadout is allowed");
            Require(manager.RestoreLoadout(JsonUtility.FromJson<SkillLoadoutData>(json)) && manager.GetEquipped(4).skillId == "spray_coating", "JSON loadout round trip");
            Require(manager.RestoreLoadout(new SkillLoadoutData { equippedSkillIds = new[] { "wipe_focus", "wipe_focus", "missing" } }) &&
                manager.GetEquipped(0)?.skillId == "wipe_focus" && manager.GetEquipped(1) == null && manager.GetEquipped(2) == null,
                "Duplicate and obsolete save IDs are filtered");
            Require(!manager.RestoreLoadout(new SkillLoadoutData { version = 99 }) && manager.GetEquipped(0)?.skillId == "wipe_focus",
                "Unsupported save does not erase current loadout");

            Fresh("sweep_basic");
            var a = Enemy(1); var b = Enemy(2); var c = Enemy(3); var fourth = Enemy(4);
            var behind = Enemy(-1); var distant = Enemy(8); var offLane = Enemy(1.1f);
            offLane.transform.position += Vector3.forward * 2;
            var inactive = Enemy(0.5f); inactive.gameObject.SetActive(false);
            b.gameObject.AddComponent<BoxCollider>(); b.gameObject.AddComponent<SphereCollider>();
            Require(CastToRecovery(a, 1) && manager.LastHitCount == 3, "Cleave hits exactly three unique enemies");
            Require(a.currentHP == 850 && b.currentHP == 850 && c.currentHP == 850, "Cleave deals 150 percent to each");
            Require(fourth.currentHP == 1000 && behind.currentHP == 1000 && distant.currentHP == 1000 && offLane.currentHP == 1000 && inactive.currentHP == 1000,
                "Cleave excludes fourth, rear, distant, off-lane, and inactive enemies");
            manager.Unequip(0); manager.Equip("sweep_basic", 0);
            Require(!CastToRecovery(a, 1) && manager.GetCooldown("sweep_basic") == 5, "Re-equip cannot reset cooldown");
            manager.Unequip(0); manager.Tick(2); manager.Equip("sweep_basic", 0);
            Require(manager.GetCooldown("sweep_basic") == 3, "Unequipped cooldown continues ticking");
            manager.Tick(3);
            CompleteMotion();
            Require(CastToRecovery(a, 1), "Cooldown expires normally");

            Fresh("sweep_chain");
            a = Enemy(1, 50); b = Enemy(2, 60); c = Enemy(3); fourth = Enemy(4);
            Require(CastToRecovery(a, 1) && a.IsDead && b.IsDead && Mathf.Abs(c.currentHP - 910) < 0.01f && fourth.currentHP == 1000,
                "Chain carries only 200 minus 50 minus 60 power to third enemy");
            Fresh("sweep_chain");
            a = Enemy(1, 250); b = Enemy(2);
            CastToRecovery(a, 1);
            Require(a.currentHP == 50 && b.currentHP == 1000 && manager.LastHitCount == 1, "Chain stops at a surviving target");
            Fresh("sweep_chain");
            a = Enemy(1, 50); a.defenseRate = 50; b = Enemy(2);
            CastToRecovery(a, 1);
            Require(a.IsDead && b.currentHP == 900, "Chain converts mitigated overkill back to remaining raw power");

            Fresh("wipe_focus");
            a = Enemy(1); b = Enemy(2);
            CastToRecovery(a, 1);
            Require(a.currentHP == 700 && b.currentHP == 1000 && manager.LastDamageTicks == 3 && manager.LastHitCount == 1,
                "Focus applies three hits / 300 percent only to current enemy");
            Fresh("wipe_focus");
            a = Enemy(1, 50); b = Enemy(2);
            CastToRecovery(a, 1);
            Require(a.IsDead && manager.LastDamageTicks == 1 && b.currentHP == 1000, "Focus stops after death without jumping targets");

            Fresh("wipe_armor_strip");
            a = Enemy(1); a.defenseRate = 50;
            CastToRecovery(a, 1);
            Require(Mathf.Abs(a.currentHP - 883) < 0.01f, "Strip reduces 50 percent defense to 35 before 180 percent damage");
            Require(a.defenseRate == 50 && a.CalculateDamage(100, 0) == 65, "Armor debuff affects attacks without mutating base defense");
            a.GetComponent<EnemySkillEffects>().ApplyArmorReduction(30, 6);
            Require(a.CalculateDamage(100, 0) == 65, "Repeated armor reduction does not stack");
            manager.Tick(6);
            Require(a.CalculateDamage(100, 0) == 50, "Armor reduction expires and original defense returns");

            Fresh("spray_detergent");
            a = Enemy(1); b = Enemy(2); c = Enemy(3); fourth = Enemy(4);
            CastToRecovery(a, 1);
            Require(a.currentHP == 1000 && manager.LastHitCount == 3 && fourth.GetComponent<EnemySkillEffects>() == null,
                "Detergent applies to three enemies without damage or fourth-target effect");
            a.TakeDamage(100, 0);
            Require(a.currentHP == 900 && a.GetComponent<EnemySkillEffects>().WetRemaining == 6, "Basic attack does not consume wet status");
            manager.Equip("wipe_focus", 1);
            Require(!CastToRecovery(a, 1), "Detergent motion blocks another equipped skill");
            CompleteMotion();
            CastToRecovery(a, 1);
            Require(a.currentHP == 525 && a.GetComponent<EnemySkillEffects>().WetRemaining == 0,
                "One wet bonus buffs the whole focus cast (375 damage) then is consumed");
            a.TakeDamage(100, 0);
            Require(a.currentHP == 425, "Wet bonus does not leak to later attacks");
            manager.Tick(6);
            Require(b.GetComponent<EnemySkillEffects>().WetRemaining == 0, "Unused wet status expires");
            Fresh("spray_detergent");
            a = Enemy(1); b = Enemy(2); c = Enemy(3);
            CastToRecovery(a, 1); manager.Equip("sweep_basic", 1); CompleteMotion(); CastToRecovery(a, 1);
            Require(a.currentHP == 812.5f && b.currentHP == 812.5f && c.currentHP == 812.5f,
                "Each wet enemy receives one 25 percent cleave bonus");

            Fresh("spray_coating");
            a = Enemy(1);
            Require(CastToRecovery(a, 1) && manager.ShieldAmount == 250 && a.currentHP == 1000, "Coating grants 25 percent max HP shield and no damage");
            Require(!CastToRecovery(a, 1) && manager.ShieldAmount == 250, "Coating cannot stack by repeated cast");
            player.TakeDamage(105);
            Require(player.currentHP == 1000 && manager.ShieldAmount == 150, "Shield absorbs damage after player defense");
            player.TakeDamage(205);
            Require(player.currentHP == 950 && manager.ShieldAmount == 0, "Shield break passes only overflow damage to HP");
            manager.ResetCombat(); CastToRecovery(a, 1); manager.Tick(6);
            Require(manager.ShieldAmount == 0, "Unused shield expires");
            manager.ResetCombat(); CastToRecovery(a, 1); manager.ResetCombat();
            Require(manager.ShieldAmount == 0 && manager.GetCooldown("spray_coating") == 0, "Round reset clears shield and cooldown");

            Fresh("spray_detergent"); a = Enemy(1);
            CastToRecovery(a, 1); manager.ClearEffects();
            Require(a.GetComponent<EnemySkillEffects>().WetRemaining == 0, "Caster death/disable cleanup removes timed enemy effects");
            manager.ResetCombat();
            manager.RestoreLoadout(new SkillLoadoutData());
            Require(!CastToRecovery(a, 1), "No equipped skills means basic-attack fallback, not legacy auto skill");
            manager.Equip("sweep_basic", 0);
            Require(!CastToRecovery(a, -1) && manager.GetCooldown("sweep_basic") == 0, "No valid target consumes no cooldown");
            a.transform.position = Vector3.left;
            Require(CastToRecovery(a, -1), "Left-facing casts are supported");
            manager.ResetCombat(); player.currentHP = 0;
            Require(!CastToRecovery(a, -1), "Dead player cannot cast");
            Require(JsonUtility.ToJson(catalog.skills[0]) == dataBefore, "Gameplay never changes authored skill asset");
            return checks;
        }
        finally { Cleanup(); }
    }

    static void CheckGroupBoundaries()
    {
        foreach (string id in new[] { "sweep_basic", "sweep_chain", "spray_detergent" })
        foreach (int remaining in new[] { 1, 2 })
        {
            Fresh(id);
            var owner = new GameObject("Group test spawner"); objects.Add(owner);
            var spawner = owner.AddComponent<EnemySpawner>();
            var primary = Enemy(1, id == "sweep_chain" ? 50 : 1000);
            primary.AssignSpawnGroup(spawner, 0);
            if (remaining == 2)
                Enemy(1.5f, id == "sweep_chain" ? 50 : 1000).AssignSpawnGroup(spawner, 0);
            // Deliberately within the seven-unit skill range: isolation must not depend on distance.
            var next = Enemy(2); next.AssignSpawnGroup(spawner, 1);
            var nextSecond = Enemy(3); nextSecond.AssignSpawnGroup(spawner, 1);
            Require(CastToRecovery(primary, 1) && manager.LastHitCount == remaining,
                id + " hits only " + remaining + " remaining enemies in the current group");
            Require(next.currentHP == 1000 && nextSecond.currentHP == 1000 &&
                next.GetComponent<EnemySkillEffects>() == null && nextSecond.GetComponent<EnemySkillEffects>() == null,
                id + " cannot damage or debuff the next group even within range");
            manager.ResetCombat();
            Require(CastToRecovery(next, 1) && manager.LastHitCount > 0,
                "The next group becomes eligible when it is the primary target");
        }
        foreach (int remaining in new[] { 1, 2 })
        {
            Fresh("sweep_basic");
            var owner = new GameObject("Legacy group spawner"); objects.Add(owner);
            var spawner = owner.AddComponent<EnemySpawner>();
            var primary = Enemy(1); primary.AssignSpawnGroup(spawner, 0);
            if (remaining == 2) Enemy(1.5f).AssignSpawnGroup(spawner, 0);
            var next = Enemy(2); next.AssignSpawnGroup(spawner, 1);
            var legacy = new TripleStrikeSkill { showEffect = false };
            Require(legacy.TryAttack(player, primary, 1) == remaining && next.currentHP == 1000,
                "Legacy three-target skill also respects group boundaries");
        }
        Cleanup();
    }

    static void CheckCastLogs()
    {
        var messages = new List<string>();
        Application.LogCallback capture = (message, stack, type) =>
        {
            if (type == LogType.Log && message.StartsWith("[스킬 사용] ")) messages.Add(message);
        };
        Application.logMessageReceived += capture;
        try
        {
            foreach (SkillData data in catalog.skills)
            {
                Fresh(data.skillId);
                var enemy = Enemy(1);
                messages.Clear();
                Require(CastToRecovery(enemy, 1) && messages.Count == 1 &&
                    messages[0] == "[스킬 사용] " + data.skillName + " (1번 슬롯)",
                    "One successful cast log with skill name: " + data.skillId);
                Require(!CastToRecovery(enemy, 1) && messages.Count == 1,
                    "Cooldown rejection produces no extra cast log: " + data.skillId);
            }
        }
        finally
        {
            Application.logMessageReceived -= capture;
            Cleanup();
        }
    }

    static void Fresh(string id)
    {
        Cleanup();
        NewPlayer();
        manager.RestoreLoadout(new SkillLoadoutData { equippedSkillIds = new[] { id } });
    }

    // 이 동기식 효과 검사는 시계만 명시적으로 진행합니다. 실제 프레임 간 잠금은
    // SkillMotionValidation의 Play Mode 코루틴에서 별도로 검증합니다.
    static bool CastToRecovery(EnemyStats target, int direction)
    {
        bool cast = manager.TryCast(target, direction);
        if (cast)
        {
            var animator = manager.GetComponent<CleanerSpriteAnimator>();
            typeof(CleanerSpriteAnimator).GetMethod("UpdateSkillAnimation", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(animator, new object[] { animator.SkillTimeRemaining - 0.001f });
        }
        return cast;
    }

    static void CompleteMotion()
    {
        var animator = manager.GetComponent<CleanerSpriteAnimator>();
        typeof(CleanerSpriteAnimator).GetMethod("UpdateSkillAnimation", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(animator, new object[] { animator.SkillTimeRemaining + 0.001f });
    }

    static void CheckSaveFiles()
    {
        string directory = Path.Combine(Path.GetTempPath(), "rcg-skill-loadout-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(directory, "loadout.json");
        try
        {
            Require(SkillLoadoutStore.Load(path) == null, "Missing loadout file is a clean first launch");
            SkillLoadoutStore.Save(path, new SkillLoadoutData { equippedSkillIds = new[] { "sweep_basic" } });
            Require(SkillLoadoutStore.Load(path).equippedSkillIds[0] == "sweep_basic", "Real JSON file save and reload in isolated temp directory");
            SkillLoadoutStore.Save(path, new SkillLoadoutData { equippedSkillIds = new[] { "wipe_focus" } });
            Require(SkillLoadoutStore.Load(path + ".bak").equippedSkillIds[0] == "sweep_basic", "Atomic replacement keeps previous loadout backup");
            SkillLoadoutStore.Save(path, new SkillLoadoutData());
            Require(SkillLoadoutStore.Load(path).equippedSkillIds.Length == 5 &&
                SkillLoadoutStore.Load(path + ".bak").equippedSkillIds[0] == "wipe_focus" && !File.Exists(path + ".tmp"),
                "Repeated save updates backup and preserves an empty five-slot loadout");
        }
        finally
        {
            foreach (string file in new[] { path, path + ".bak", path + ".tmp" })
                if (File.Exists(file)) File.Delete(file);
            if (Directory.Exists(directory)) Directory.Delete(directory);
        }
    }

    static void NewPlayer()
    {
        var obj = new GameObject("Skill validation player", typeof(PlayerStats), typeof(PlayerSkillManager));
        objects.Add(obj);
        player = obj.GetComponent<PlayerStats>();
        player.criticalChance = -1;
        player.baseHPRegen = 0;
        manager = obj.GetComponent<PlayerSkillManager>();
        manager.catalog = catalog;
        manager.persistLoadout = false;
        manager.showEffects = false;
        manager.EnsureInitialized();
    }

    static EnemyStats Enemy(float x, float hp = 1000)
    {
        var obj = new GameObject("Skill validation enemy");
        objects.Add(obj);
        obj.tag = "Enemy";
        obj.transform.position = Vector3.right * x;
        var enemy = obj.AddComponent<EnemyStats>();
        enemy.maxHP = enemy.currentHP = hp;
        return enemy;
    }

    static void Cleanup()
    {
        foreach (var obj in objects) if (obj != null) Object.DestroyImmediate(obj);
        objects.Clear();
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
        Debug.Log("[StarterSkillsValidation] PASS " + message);
    }
}
