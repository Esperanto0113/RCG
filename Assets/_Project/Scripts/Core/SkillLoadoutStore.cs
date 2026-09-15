using System;
using System.IO;
using UnityEngine;

// Separate from authored SkillData and the currently disabled whole-player SaveManager.
public static class SkillLoadoutStore
{
    public static SkillLoadoutData Load(string path)
        => File.Exists(path) ? JsonUtility.FromJson<SkillLoadoutData>(File.ReadAllText(path)) : null;

    public static void Save(string path, SkillLoadoutData data)
    {
        if (data == null || (data.version != 1 && data.version != 2) || data.equippedSkillIds == null ||
            (data.version == 2 && !SkillTreeProgress.TryRestore(data, out _)))
            throw new ArgumentException("Invalid skill loadout.", nameof(data));
        string directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
        // Preserve the previous successful save as .bak, and never truncate the live file in place.
        if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
        else File.Move(temporary, path);
    }
}
