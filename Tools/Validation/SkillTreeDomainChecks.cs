using System;
using System.Collections.Generic;
using System.Linq;

public static class SkillTreeDomainChecks
{
    static int checks;
    static void Check(bool value, string message)
    { if (!value) throw new Exception(message); checks++; }
    public static int Run()
    {
        checks = 0;
        var definitions = SkillTreeDefinition.Nodes;
        Check(definitions.Count == 60, "60 nodes");
        Check(definitions.Select(n => n.id).Distinct().Count() == 60, "Unique stable IDs");
        foreach (SkillCategory category in Enum.GetValues(typeof(SkillCategory)))
        {
            var group = definitions.Where(n => n.category == category).ToArray();
            int actives = category == SkillCategory.Sweep ? 12 : 7;
            Check(group.Length == actives + (category == SkillCategory.Sweep ? 18 : 8) && group.Count(n => n.IsActive) == actives, "Active/passive counts");
            Check(group.Sum(n => n.maxRank) == SkillTreeDefinition.PointsToMaxTree(category), "Exact category cost");
            foreach (var node in group)
                Check(node.parents.All(id => SkillTreeDefinition.Find(id)?.category == category), "Parents stay in tree");
        }
        var tree = SkillTreeProgress.Fresh();
        Check(tree.Available(SkillCategory.Sweep) == 1, "One starter point");
        Check(!tree.Invest("sweep_combo") && !tree.Invest("sweep_p0"), "Cannot skip ancestors");
        Check(!tree.Invest("missing") && !tree.Grant((SkillCategory)99, 3), "Unknown input rejected");
        Check(!tree.Grant(SkillCategory.Sweep, 0) && !tree.Grant(SkillCategory.Sweep, -1), "Invalid grant rejected");
        Check(!tree.Invest("sweep_basic"), "National sweep requires all five restored skills");
        tree.Grant(SkillCategory.Sweep, 10);
        for(int i=0;i<5;i++)
        {
            Check(tree.Invest(SkillTreeDefinition.IntroSweepIds[i]), "Ordered intro unlock");
            Check(!tree.Invest(i==4?"sweep_basic":SkillTreeDefinition.IntroSweepIds[i+1]), "Early branch required");
            Check(tree.Invest("sweep_intro_p"+(i*2+1)), "Right-only early branch connects");
        }
        Check(tree.Invest("sweep_basic") && !tree.Invest("sweep_basic"), "Active bought once");
        Check(!tree.Invest("sweep_p0") && tree.Available(SkillCategory.Sweep) == 0, "No negative points");
        Check(tree.Grant(SkillCategory.Sweep, 10), "Grant category points");
        Check(tree.Invest("sweep_p1") && !tree.Invest("sweep_chain"), "OR parent alone doesn't bypass spent requirement");
        tree.Invest("sweep_p1"); tree.Invest("sweep_p1");
        Check(tree.Invest("sweep_chain") && tree.Rank("sweep_p0") == 0, "Right-only branch unlocks at four spent, without rank five");
        tree.Invest("sweep_p1"); tree.Invest("sweep_p1");
        Check(!tree.Invest("sweep_p1") && tree.Rank("sweep_p1") == 5, "Passive max rank");
        Check(tree.Earned(SkillCategory.Wipe) == 1 && tree.Spent(SkillCategory.Wipe) == 0, "Point pools isolated");
        var data = new SkillLoadoutData(); tree.Capture(data);
        Check(SkillTreeProgress.TryRestore(data, out var restored), "Valid snapshot restores");
        Check(restored.Available(SkillCategory.Sweep) == tree.Available(SkillCategory.Sweep), "Remaining points restored");
        data.earnedTreePoints[0] = 0;
        Check(tree.Earned(SkillCategory.Sweep) == 21, "Snapshot arrays defensive");
        Check(!SkillTreeProgress.TryRestore(data, out _), "Over-budget save rejected");
        tree.Capture(data); data.nodeRanks.Add(new SkillNodeRank { nodeId = "sweep_p1", rank = 1 });
        Check(!SkillTreeProgress.TryRestore(data, out _), "Duplicate saved rank rejected");
        tree.Capture(data); data.nodeRanks.Add(new SkillNodeRank { nodeId = "missing", rank = 1 });
        Check(!SkillTreeProgress.TryRestore(data, out _), "Unknown saved node rejected");
        tree.Capture(data); data.nodeRanks[0].rank = 2;
        Check(!SkillTreeProgress.TryRestore(data, out _), "Over-ranked active rejected");
        tree.Capture(data); data.nodeRanks = new List<SkillNodeRank> { new SkillNodeRank { nodeId = "sweep_combo", rank = 1 } };
        data.earnedTreePoints[0] = 500;
        Check(!SkillTreeProgress.TryRestore(data, out _), "Large balance cannot validate missing predecessors");
        tree.Capture(data); data.version = 99;
        Check(!SkillTreeProgress.TryRestore(data, out _), "Future schema rejected");
        Check(tree.Reset(SkillCategory.Sweep) && tree.Available(SkillCategory.Sweep) == 21 && tree.Bonus(SkillPassive.Gold) == 0, "Reset fully refunds and removes bonuses");
        Check(!tree.Reset(SkillCategory.Sweep) && tree.Available(SkillCategory.Sweep) == 21, "Repeated reset cannot mint points");
        foreach (SkillCategory category in Enum.GetValues(typeof(SkillCategory)))
        {
            int cost = SkillTreeDefinition.PointsToMaxTree(category);
            var full = new SkillTreeProgress(); full.Grant(category, cost);
            foreach (var node in definitions.Where(n => n.category == category))
                for (int i = 0; i < node.maxRank; i++) Check(full.Invest(node.id), "Every authored rank reachable");
            Check(full.Spent(category) == cost && full.Available(category) == 0, "Exact full-tree cost");
            full.Capture(data); data.nodeRanks.Reverse();
            Check(SkillTreeProgress.TryRestore(data, out var copy) && copy.Spent(category) == cost, "Restore independent of JSON node order");
        }
        var legacy = SkillTreeProgress.MigrateLegacy(new[] { "sweep_chain", "wipe_armor_strip", "spray_coating", "spray_detergent" });
        Check(legacy.Rank("sweep_chain") == 1 && legacy.Spent(SkillCategory.Sweep) == 15, "Legacy second-tier prerequisite credit");
        Check(legacy.Rank("spray_detergent") == 1 && legacy.Earned(SkillCategory.Spray) == 1, "Legacy coating maps once to spray");
        legacy.Capture(data);
        for (int i = 0; i < 5; i++)
        {
            Check(SkillTreeProgress.TryRestore(data, out var copy) && copy.Earned(SkillCategory.Sweep) == 15, "Repeated restore doesn't mint migration points");
            copy.Capture(data);
        }
        var huge = new SkillTreeProgress(); huge.Grant(SkillCategory.Sweep, int.MaxValue);
        Check(!huge.Grant(SkillCategory.Sweep, 1), "Point overflow rejected");
        CheckPreviousSchema();
        return checks;
    }
    static void CheckPreviousSchema()
    {
        var old = new SkillLoadoutData { version = 2, earnedTreePoints = new[] { 12, 1, 1 },
            equippedSkillIds = new[] { "sweep_chain" }, nodeRanks = new List<SkillNodeRank> {
                new SkillNodeRank { nodeId="sweep_basic", rank=1 },
                new SkillNodeRank { nodeId="sweep_p1", rank=3 },
                new SkillNodeRank { nodeId="sweep_chain", rank=1 } } };
        Check(SkillTreeProgress.TryRestore(old, out var migrated), "Version 2 migrates");
        Check(migrated.Available(SkillCategory.Sweep)==7 && migrated.Rank("sweep_chain")==1, "Old balance and unlocked skills preserved");
        Check(old.version==2 && old.earnedTreePoints[0]==12 && old.nodeRanks.Count==3, "Migration does not mutate input");
        foreach (string id in SkillTreeDefinition.IntroSweepIds) Check(migrated.Rank(id)==1, "Prerequisites credited " + id);
        var saved=new SkillLoadoutData(); migrated.Capture(saved);
        Check(saved.version==4, "Capture current schema");
        for(int i=0;i<5;i++)
        {
            Check(SkillTreeProgress.TryRestore(saved,out migrated) && migrated.Earned(SkillCategory.Sweep)==22, "No repeated grant");
            migrated.Capture(saved);
        }
        var v3=new SkillLoadoutData {version=3,earnedTreePoints=new[]{5,1,1},nodeRanks=new List<SkillNodeRank>(),equippedSkillIds=new string[5]};
        foreach(string id in SkillTreeDefinition.IntroSweepIds)v3.nodeRanks.Add(new SkillNodeRank{nodeId=id,rank=1});
        Check(SkillTreeProgress.TryRestore(v3,out var v4) && v4.Spent(SkillCategory.Sweep)==9 && v4.Available(SkillCategory.Sweep)==0,"Version3 early progress keeps balance");
        Check(v4.Rank("sweep_intro_p8")==0 && v4.Rank("sweep_intro_p6")==1,"Only purchased active prerequisites credited");
        old.nodeRanks.RemoveAt(0);
        Check(!SkillTreeProgress.TryRestore(old,out _), "Invalid old graph cannot gain prerequisites");
        old.nodeRanks.Clear();
        Check(SkillTreeProgress.TryRestore(old,out migrated) && migrated.Earned(SkillCategory.Sweep)==12 && migrated.Rank("sweep_intro_basic")==0, "Unstarted tree receives no migration grant");
        old.nodeRanks.Add(new SkillNodeRank {nodeId="sweep_intro_basic",rank=1});
        Check(!SkillTreeProgress.TryRestore(old,out _), "Old schema rejects new node IDs");
    }
}
