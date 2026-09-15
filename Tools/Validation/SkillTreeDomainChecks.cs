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
        Check(definitions.Count == 39, "39 nodes");
        Check(definitions.Select(n => n.id).Distinct().Count() == 39, "Unique stable IDs");
        foreach (SkillCategory category in Enum.GetValues(typeof(SkillCategory)))
        {
            var group = definitions.Where(n => n.category == category).ToArray();
            Check(group.Length == 13 && group.Count(n => n.IsActive) == 5, "Five active / eight passive per tree");
            Check(group.Sum(n => n.maxRank) == 45, "45 points to max a tree");
            foreach (var node in group)
                Check(node.parents.All(id => SkillTreeDefinition.Find(id)?.category == category), "Parents stay in tree");
        }
        var tree = SkillTreeProgress.Fresh();
        Check(tree.Available(SkillCategory.Sweep) == 1, "One starter point");
        Check(!tree.Invest("sweep_combo") && !tree.Invest("sweep_p0"), "Cannot skip ancestors");
        Check(!tree.Invest("missing") && !tree.Grant((SkillCategory)99, 3), "Unknown input rejected");
        Check(!tree.Grant(SkillCategory.Sweep, 0) && !tree.Grant(SkillCategory.Sweep, -1), "Invalid grant rejected");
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
        Check(tree.Earned(SkillCategory.Sweep) == 11, "Snapshot arrays defensive");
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
        Check(tree.Reset(SkillCategory.Sweep) && tree.Available(SkillCategory.Sweep) == 11 && tree.Bonus(SkillPassive.Gold) == 0, "Reset fully refunds and removes bonuses");
        Check(!tree.Reset(SkillCategory.Sweep) && tree.Available(SkillCategory.Sweep) == 11, "Repeated reset cannot mint points");
        foreach (SkillCategory category in Enum.GetValues(typeof(SkillCategory)))
        {
            var full = new SkillTreeProgress(); full.Grant(category, 45);
            foreach (var node in definitions.Where(n => n.category == category))
                for (int i = 0; i < node.maxRank; i++) Check(full.Invest(node.id), "Every authored rank reachable");
            Check(full.Spent(category) == 45 && full.Available(category) == 0, "Exact full-tree cost");
            full.Capture(data); data.nodeRanks.Reverse();
            Check(SkillTreeProgress.TryRestore(data, out var copy) && copy.Spent(category) == 45, "Restore independent of JSON node order");
        }
        var legacy = SkillTreeProgress.MigrateLegacy(new[] { "sweep_chain", "wipe_armor_strip", "spray_coating", "spray_detergent" });
        Check(legacy.Rank("sweep_chain") == 1 && legacy.Spent(SkillCategory.Sweep) == 5, "Legacy second-tier prerequisite credit");
        Check(legacy.Rank("spray_detergent") == 1 && legacy.Earned(SkillCategory.Spray) == 1, "Legacy coating maps once to spray");
        legacy.Capture(data);
        for (int i = 0; i < 5; i++)
        {
            Check(SkillTreeProgress.TryRestore(data, out var copy) && copy.Earned(SkillCategory.Sweep) == 5, "Repeated restore doesn't mint migration points");
            copy.Capture(data);
        }
        var huge = new SkillTreeProgress(); huge.Grant(SkillCategory.Sweep, int.MaxValue);
        Check(!huge.Grant(SkillCategory.Sweep, 1), "Point overflow rejected");
        return checks;
    }
}
