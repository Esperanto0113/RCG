using System;
using System.Collections.Generic;

// Version 1: equipped IDs. Version 2: equipped IDs and the complete tree transaction.
[Serializable]
public sealed class SkillLoadoutData
{
    public int version = 1;
    public string[] equippedSkillIds = new string[5];
    public int[] earnedTreePoints;
    public List<SkillNodeRank> nodeRanks;
}
