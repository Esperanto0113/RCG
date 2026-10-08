using System;
using System.Collections.Generic;

[Serializable]
public sealed class SkillNodeRank
{
    public string nodeId;
    public int rank;
}

// Pure domain logic, also exercised outside Unity by the standalone validation harness.
public sealed class SkillTreeProgress
{
    readonly int[] earned = new int[3];
    readonly Dictionary<string, int> ranks = new Dictionary<string, int>();
    public int Rank(string id) => id != null && ranks.TryGetValue(id, out int value) ? value : 0;
    public int Earned(SkillCategory category) => SkillTreeDefinition.ValidCategory(category) ? earned[(int)category] : 0;
    public int Spent(SkillCategory category)
    {
        int value = 0;
        foreach (var node in SkillTreeDefinition.Nodes) if (node.category == category) value += Rank(node.id);
        return value;
    }
    public int Available(SkillCategory category) => Earned(category) - Spent(category);
    public bool Grant(SkillCategory category, int amount)
    {
        if (!SkillTreeDefinition.ValidCategory(category) || amount <= 0 || amount > int.MaxValue - earned[(int)category]) return false;
        earned[(int)category] += amount;
        return true;
    }
    public string InvestmentBlock(string id) => InvestmentBlock(id, 4);
    string InvestmentBlock(string id, int schema)
    {
        var node = SkillTreeDefinition.Find(id);
        if (node == null) return "알 수 없는 노드입니다.";
        if (Rank(id) >= node.maxRank) return "최대 단계입니다.";
        if (node.parents.Length > 0 && !(schema < 4 && (id == "sweep_basic" || Array.IndexOf(SkillTreeDefinition.IntroSweepIds, id) >= 0)))
        {
            bool connected = false;
            foreach (string parent in node.parents) connected |= Rank(parent) > 0;
            if (!connected) return node.IsActive ? "연결된 선행 노드를 먼저 해금하세요." : "위의 액티브를 먼저 해금하세요.";
        }
        int required = node.requiredSpent - (node.IsActive && node.category == SkillCategory.Sweep ? schema == 2 ? 10 : schema == 3 ? (Array.IndexOf(SkillTreeDefinition.IntroSweepIds, id) >= 0 ? node.tier : 5) : 0 : 0);
        if (Spent(node.category) < required) return $"이 트리에 누적 {required}포인트 투자 필요 (현재 {Spent(node.category)})";
        if (Available(node.category) < 1) return "이 트리의 포인트가 부족합니다.";
        return null;
    }
    public bool Invest(string id) => Invest(id, 4);
    bool Invest(string id, int schema)
    {
        if (InvestmentBlock(id, schema) != null) return false;
        ranks[id] = Rank(id) + 1;
        return true;
    }
    public bool Reset(SkillCategory category)
    {
        if (!SkillTreeDefinition.ValidCategory(category) || Spent(category) == 0) return false;
        foreach (var node in SkillTreeDefinition.Nodes) if (node.category == category) ranks.Remove(node.id);
        return true;
    }
    public float Bonus(SkillPassive effect)
    {
        float total = 0;
        foreach (var node in SkillTreeDefinition.Nodes) if (node.passive == effect) total += Rank(node.id) * node.perRank;
        return total;
    }
    public void Capture(SkillLoadoutData data)
    {
        data.version = 4;
        data.earnedTreePoints = (int[])earned.Clone();
        data.nodeRanks = new List<SkillNodeRank>();
        foreach (var node in SkillTreeDefinition.Nodes)
            if (Rank(node.id) > 0) data.nodeRanks.Add(new SkillNodeRank { nodeId = node.id, rank = Rank(node.id) });
    }
    public static bool TryRestore(SkillLoadoutData data, out SkillTreeProgress progress)
    {
        progress = null;
        if (data == null || (data.version < 2 || data.version > 4) || data.earnedTreePoints == null || data.earnedTreePoints.Length != 3 || data.nodeRanks == null) return false;
        int schema = data.version;
        var candidate = new SkillTreeProgress();
        for (int i = 0; i < 3; i++)
        {
            if (data.earnedTreePoints[i] < 0) return false;
            candidate.earned[i] = data.earnedTreePoints[i];
        }
        var desired = new Dictionary<string, int>();
        int remaining = 0;
        foreach (var entry in data.nodeRanks)
        {
            var node = entry == null ? null : SkillTreeDefinition.Find(entry.nodeId);
            if (node == null || entry.rank <= 0 || entry.rank > node.maxRank || desired.ContainsKey(entry.nodeId)) return false;
            if (schema < 4 && node.id.StartsWith("sweep_intro_p", StringComparison.Ordinal)) return false;
            if (schema == 2 && Array.IndexOf(SkillTreeDefinition.IntroSweepIds, node.id) >= 0) return false;
            desired.Add(entry.nodeId, entry.rank); remaining += entry.rank;
        }
        // Replay legal purchases, rather than trusting totals from a malformed save.
        while (remaining > 0)
        {
            int before = remaining;
            foreach (var node in SkillTreeDefinition.Nodes)
            {
                if (!desired.TryGetValue(node.id, out int target)) continue;
                while (candidate.Rank(node.id) < target && candidate.Invest(node.id, schema)) remaining--;
            }
            if (before == remaining) return false;
        }
        // Only after validating the old graph: preserve its purchases and available balance.
        // Inserted prerequisites are credited once; capturing version 4 prevents repeat grants.
        if (schema == 2 && candidate.Rank("sweep_basic") > 0 && !candidate.CreditIntroSweep()) return false;
        if (schema < 4)
        {
            for (int i=0; i<5; i++)
            {
                string next=i==4?"sweep_basic":SkillTreeDefinition.IntroSweepIds[i+1];
                if (candidate.Rank(next)>0)
                {
                    if(!candidate.Grant(SkillCategory.Sweep,1)) return false;
                    candidate.ranks["sweep_intro_p"+(i*2)]=1;
                }
            }
        }
        progress = candidate;
        return true;
    }
    bool CreditIntroSweep()
    {
        if (!Grant(SkillCategory.Sweep, 5)) return false;
        foreach (string id in SkillTreeDefinition.IntroSweepIds) ranks[id] = 1;
        return true;
    }
    public static SkillTreeProgress Fresh()
    {
        var result = new SkillTreeProgress();
        for (int i = 0; i < 3; i++) result.Grant((SkillCategory)i, 1);
        return result;
    }
    public static SkillTreeProgress MigrateLegacy(string[] slots)
    {
        var result = Fresh();
        if (slots == null) return result;
        foreach (string oldId in slots)
        {
            var node = SkillTreeDefinition.ForSkill(oldId == "spray_coating" ? "spray_detergent" : oldId);
            if (node == null || Array.IndexOf(SkillTreeDefinition.IntroSweepIds, node.id) >= 0) continue;
            int offset = node.category == SkillCategory.Sweep ? 10 : 0;
            int originalTier = node.tier - (node.category == SkillCategory.Sweep ? 5 : 0);
            if (originalTier > 1 || result.Rank(node.id) > 0) continue;
            if (offset > 0 && result.Rank(SkillTreeDefinition.IntroSweepIds[0]) == 0)
            {
                result.CreditIntroSweep(); result.Grant(SkillCategory.Sweep,5);
                for(int i=0;i<5;i++) result.ranks["sweep_intro_p"+(i*2)]=1;
            }
            // Old saves only contained the first two tiers. Preserve these equipped skills
            // with exactly the prerequisite credit needed; don't infer any achievements.
            if (originalTier == 1)
            {
                var parent = SkillTreeDefinition.Find(node.parents[0]);
                string first = parent.parents[0];
                if (result.Rank(first) == 0) result.Invest(first);
                result.Grant(node.category, Math.Max(1, 5 + offset - result.Earned(node.category)));
                while (result.Spent(node.category) < 4 + offset) result.Invest(parent.id);
            }
            result.Invest(node.id);
        }
        return result;
    }
}
