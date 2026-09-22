using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Play Mode integration tests; only isolated test objects and temporary save files are used.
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
            Require(catalog != null && catalog.IsValid(out _) && catalog.skills.Count == 15, "Fifteen valid active skill assets");
            string before = JsonUtility.ToJson(catalog.skills[0]);
            Fresh();
            Require(manager.GetEquipped(0) == null && manager.TreePoints(SkillCategory.Sweep) == 1, "Fresh game offers a starter point, with locked skills");
            Require(!manager.Equip("sweep_basic", 0) && !manager.InvestNode("sweep_combo"), "Locked equip and skipped tiers rejected");
            Require(manager.InvestNode("sweep_basic") && manager.Equip("sweep_basic", 0), "Invest unlocks and equips first skill");
            Require(!manager.Equip("sweep_basic", 1) && !manager.Equip("missing", 0) && !manager.Equip("sweep_basic", 5), "Duplicate, unknown and sixth slot rejected");
            Require(manager.GrantTreePoints(SkillCategory.Sweep, 10) && manager.InvestNode("sweep_p0"), "Point grant and passive investment");
            float attack = player.GetFinalAttackPower();
            Require(Mathf.Abs(attack - 102) < .001f && player.baseAttackPower == 100, "Passive derives attack without changing base stat");
            var snapshot = manager.CaptureLoadout();
            manager.RestoreLoadout(snapshot); manager.RestoreLoadout(snapshot);
            Require(player.GetFinalAttackPower() == attack, "Repeated loads never stack passives");
            snapshot.earnedTreePoints[0] = 0;
            Require(!manager.RestoreLoadout(snapshot) && player.GetFinalAttackPower() == attack, "Invalid save cannot mutate live progress");
            int earned = manager.TreeEarned(SkillCategory.Sweep);
            Require(manager.ResetTree(SkillCategory.Sweep) && manager.TreePoints(SkillCategory.Sweep) == earned &&
                manager.GetEquipped(0) == null && player.GetFinalAttackPower() == 100, "Reset refunds, unequips, and removes passive");
            Require(!manager.ResetTree(SkillCategory.Sweep), "Empty tree reset doesn't mint points");
            Require(manager.RestoreLoadout(new SkillLoadoutData { equippedSkillIds = new[] { "spray_coating", "spray_detergent" } }) &&
                manager.GetEquipped(0)?.skillId == "spray_detergent" && manager.GetEquipped(1) == null, "Legacy coating migration and deduplication");
            CheckSaveFiles();

            Fresh("sweep_basic");
            var a = Enemy(1); var b = Enemy(2); var c = Enemy(3); var fourth = Enemy(4);
            var behind = Enemy(-1); var distant = Enemy(8); var offLane = Enemy(1.1f);
            offLane.transform.position += Vector3.forward * 2;
            b.gameObject.AddComponent<BoxCollider>(); b.gameObject.AddComponent<SphereCollider>();
            Require(CastAtImpact(a, 1) && manager.LastHitCount == 3, "Cleave hits three unique targets");
            Require(a.currentHP == 850 && b.currentHP == 850 && c.currentHP == 850 && fourth.currentHP == 1000 &&
                behind.currentHP == 1000 && distant.currentHP == 1000 && offLane.currentHP == 1000, "Cleave damage and spatial exclusions");
            Require(!manager.ResetTree(SkillCategory.Sweep), "Cannot reset during skill motion");
            manager.Unequip(0); manager.Equip("sweep_basic", 0);
            Require(!CastAtImpact(a, 1) && manager.GetCooldown("sweep_basic") == 5, "Re-equip preserves cooldown and action lock");
            manager.Tick(5); CompleteMotion(); Require(CastAtImpact(a, 1), "Cooldown and animation both complete before recast");

            Fresh("sweep_chain");
            a = Enemy(1, 50); b = Enemy(2, 60); c = Enemy(3);
            Require(CastAtImpact(a, 1) && a.IsDead && b.IsDead && Mathf.Abs(c.currentHP - 910) < .01f, "Chain carries only unused power");
            Fresh("sweep_chain"); a = Enemy(1, 250); b = Enemy(2); CastAtImpact(a, 1);
            Require(a.currentHP == 50 && b.currentHP == 1000, "Chain stops at living target");
            Fresh("wipe_focus"); a = Enemy(1); b = Enemy(2); CastAtImpact(a, 1);
            Require(a.currentHP == 700 && b.currentHP == 1000 && manager.LastDamageTicks == 3, "Focus single target and total damage");
            Fresh("wipe_armor_strip"); a = Enemy(1); a.defenseRate = 50; CastAtImpact(a, 1);
            Require(Mathf.Abs(a.currentHP - 883) < .01f && a.defenseRate == 50, "Armor strip before damage, no base mutation");
            manager.Tick(6); Require(a.CalculateDamage(100, 0) == 50, "Armor strip expires");

            Fresh("spray_detergent", "wipe_focus"); a = Enemy(1); b = Enemy(2);
            CastAtImpact(a, 1);
            Require(a.currentHP == 1000 && manager.LastHitCount == 1 && b.GetComponent<EnemySkillEffects>() == null, "Spray only wets one target");
            Require(!CastAtImpact(a, 1), "Another ready skill cannot interrupt current skill");
            CompleteMotion(); CastAtImpact(a, 1);
            Require(a.currentHP == 625 && a.GetComponent<EnemySkillEffects>().WetRemaining == 0, "Wet boosts entire wipe once then consumes");
            Fresh("spray_serious"); a = Enemy(1, 10000); b = Enemy(2); CastAtImpact(a, 1);
            Require(a.GetComponent<EnemySkillEffects>().AttackReductionPercent == 15 && b.currentHP == 1000, "Advanced spray weakens only its target");
            manager.Tick(20); Require(a.GetComponent<EnemySkillEffects>().AttackReductionPercent == 0, "Weakness expires");

            // Every newly authored active must be reachable, equippable, castable, and motion-locked.
            foreach (var skill in catalog.skills)
            {
                Fresh(skill.skillId); a = Enemy(1, 1000000);
                Require(CastAtImpact(a, 1) && manager.LastCastId == skill.skillId, "Cast " + skill.skillId);
                Require(!CastAtImpact(a, 1), "Shared action lock " + skill.skillId);
                Require(manager.LastHitCount == 1 && (skill.damageMultiplier == 0 || manager.LastDamageTicks == skill.hitCount), "Hit counts " + skill.skillId);
            }
            Fresh("spray_detergent");
            Prepare(manager, new[] { "spray_detergent" }, true);
            float maxHP = player.GetFinalMaxHP(); player.currentHP = maxHP;
            a = Enemy(1); CastAtImpact(a, 1);
            Require(Mathf.Abs(manager.ShieldAmount - maxHP * .1f) < .01f, "Coating passive creates ten-percent shield");
            float shield = manager.ShieldAmount;
            Require(manager.AbsorbDamage(shield + 20) == 20 && manager.ShieldAmount == 0, "Shield overflow exact");
            CompleteMotion(); manager.Tick(1); manager.RestoreLoadout(manager.CaptureLoadout());
            Require(manager.ShieldAmount == 0, "Restore doesn't refresh shield");
            player.currentHP = maxHP * .3f;
            Require(Mathf.Abs(manager.AbsorbDamage(100) - 85) < .01f, "Low-HP passive reduces damage by fifteen percent");
            player.currentHP = 0; manager.RestoreLoadout(manager.CaptureLoadout());
            Require(player.currentHP == 0 && !CastAtImpact(a, 1), "Restoring stats never revives dead player");
            Require(JsonUtility.ToJson(catalog.skills[0]) == before, "Shared authored assets never mutated");
            return checks;
        }
        finally { Cleanup(); }
    }

    // Supply legal purchased progress for combat fixtures; second-tier tests choose the utility branch.
    public static void Prepare(PlayerSkillManager owner, string[] ids, bool full = false)
    {
        var tree = SkillTreeProgress.Fresh();
        for (int c = 0; c < 3; c++) tree.Grant((SkillCategory)c, 100);
        foreach (string id in ids)
        {
            var target = SkillTreeDefinition.ForSkill(id);
            if (target == null) throw new Exception("Unknown test skill " + id);
            if (!full && target.tier <= 1)
            {
                if (target.tier == 1)
                {
                    var parent = SkillTreeDefinition.Find(target.parents[1]);
                    if (tree.Rank(parent.parents[0]) == 0) tree.Invest(parent.parents[0]);
                    while (tree.Spent(target.category) < 4) tree.Invest(parent.id);
                }
                if (tree.Rank(id) == 0) tree.Invest(id);
            }
            else
            {
                foreach (var node in SkillTreeDefinition.Nodes)
                {
                    if (node.category != target.category || (!full && node.tier > target.tier)) continue;
                    while (tree.Rank(node.id) < node.maxRank && tree.Invest(node.id)) { }
                }
            }
        }
        var data = new SkillLoadoutData { equippedSkillIds = ids };
        tree.Capture(data);
        if (!owner.RestoreLoadout(data)) throw new Exception("Invalid combat fixture progress");
    }
    static void Fresh(params string[] ids)
    {
        Cleanup();
        var obj = new GameObject("Skill validation player", typeof(PlayerStats), typeof(PlayerSkillManager)); objects.Add(obj);
        player = obj.GetComponent<PlayerStats>(); player.baseAttackPower = 100; player.criticalChance = 0; player.criticalDamage = 100; player.baseHPRegen = 0;
        manager = obj.GetComponent<PlayerSkillManager>(); manager.catalog = catalog; manager.persistLoadout = false; manager.showEffects = false;
        manager.EnsureInitialized(); if (ids.Length > 0) Prepare(manager, ids);
    }
    static bool CastAtImpact(EnemyStats target, int direction)
    {
        if (!manager.TryCast(target, direction)) return false;
        var animator = manager.GetComponent<CleanerSpriteAnimator>();
        var motion = animator.ActiveSkillMotion;
        int frame = motion.impactFrames != null && motion.impactFrames.Length > 0 ? motion.impactFrames[0] : motion.frames.Length / 2;
        float elapsed = .0001f;
        for (int i = 0; i < frame; i++) elapsed += motion.frameDurations[i];
        typeof(CleanerSpriteAnimator).GetMethod("UpdateSkillAnimation", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(animator, new object[] { elapsed });
        return true;
    }

    static void CompleteMotion()
    {
        var animator = manager.GetComponent<CleanerSpriteAnimator>();
        typeof(CleanerSpriteAnimator).GetMethod("UpdateSkillAnimation", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(animator, new object[] { animator.SkillTimeRemaining + .001f });
    }
    static EnemyStats Enemy(float x, float hp = 1000)
    {
        var obj = new GameObject("Skill validation enemy"); objects.Add(obj); obj.tag = "Enemy"; obj.transform.position = Vector3.right * x;
        var enemy = obj.AddComponent<EnemyStats>(); enemy.maxHP = enemy.currentHP = hp; return enemy;
    }
    static void CheckSaveFiles()
    {
        string directory = Path.Combine(Path.GetTempPath(), "rcg-skill-tree-" + Guid.NewGuid().ToString("N")), path = Path.Combine(directory, "save.json");
        try
        {
            Require(SkillLoadoutStore.Load(path) == null, "Missing save is first launch");
            var first = manager.CaptureLoadout(); SkillLoadoutStore.Save(path, first);
            manager.GrantTreePoints(SkillCategory.Spray, 10); var second = manager.CaptureLoadout(); SkillLoadoutStore.Save(path, second);
            Require(SkillLoadoutStore.Load(path).earnedTreePoints[2] == second.earnedTreePoints[2], "Tree JSON file round trip");
            Require(SkillLoadoutStore.Load(path + ".bak").earnedTreePoints[2] == first.earnedTreePoints[2] && !File.Exists(path + ".tmp"), "Atomic replacement keeps previous backup");
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }
    static void Cleanup() { foreach (var obj in objects) if (obj != null) Object.DestroyImmediate(obj); objects.Clear(); }
    static void Require(bool value, string message)
    { if (!value) throw new Exception(message); checks++; Debug.Log("[StarterSkillsValidation] PASS " + message); }
}
