using System;

// Stable IDs only; no scene references, shared asset mutation, cooldowns, or skill levels.
[Serializable]
public sealed class SkillLoadoutData
{
    public int version = 1;
    public string[] equippedSkillIds = new string[5];
}
