using System;
using System.Collections.Generic;

// Version 1: equipped IDs. Version 2: original tree. Version 3: five introductory sweep prerequisites.
[Serializable]
public sealed class SkillLoadoutData
{
    public int version = 1;
    public string[] equippedSkillIds = new string[5];
    public int[] earnedTreePoints;
    public List<SkillNodeRank> nodeRanks;
}
