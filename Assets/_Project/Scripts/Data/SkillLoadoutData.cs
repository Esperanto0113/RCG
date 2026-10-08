using System;
using System.Collections.Generic;

// V1: equipped IDs. V2: original tree. V3: intro sweep actives. V4: early branches and achievement receipts.
[Serializable]
public sealed class SkillLoadoutData
{
    public int version = 1;
    public string[] equippedSkillIds = new string[5];
    public int[] earnedTreePoints;
    public List<SkillNodeRank> nodeRanks;
    public List<string> achievementReceipts = new List<string>();
}
