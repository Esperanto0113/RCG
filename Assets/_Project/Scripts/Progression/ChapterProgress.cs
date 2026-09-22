using System;

public enum EncounterMode { Normal, ChapterBoss, Promotion }

// Unity-independent rules: only promotion completion can advance a chapter.
[Serializable]
public sealed class ChapterProgress
{
    public const int StagesPerChapter = 200;
#if UNITY_5_3_OR_NEWER
    [field: UnityEngine.SerializeField]
#endif
    public int Chapter { get; private set; }
#if UNITY_5_3_OR_NEWER
    [field: UnityEngine.SerializeField]
#endif
    public int Stage { get; private set; } = 1;
#if UNITY_5_3_OR_NEWER
    [field: UnityEngine.SerializeField]
#endif
    public int Cleared { get; private set; }
#if UNITY_5_3_OR_NEWER
    [field: UnityEngine.SerializeField]
#endif
    public int Rank { get; private set; } = -1;
#if UNITY_5_3_OR_NEWER
    [field: UnityEngine.SerializeField]
#endif
    public bool BossCleared { get; private set; }
#if UNITY_5_3_OR_NEWER
    [field: UnityEngine.SerializeField]
#endif
    public bool Completed { get; private set; }
#if UNITY_5_3_OR_NEWER
    [field: UnityEngine.SerializeField]
#endif
    public EncounterMode Mode { get; private set; } = EncounterMode.Promotion;
    public int CombatStage => Chapter == 0 ? 1 : Mode == EncounterMode.Normal ? Stage : StagesPerChapter;
    public bool CanChallengeBoss => Chapter > 0 && Cleared == StagesPerChapter && !BossCleared && !Completed;
    public bool CanPromote => !Completed && (Chapter == 0 || BossCleared);

    // Used only through StageManager's editor/development guard. No Clear() calls or rewards.
    internal static ChapterProgress CreateDevelopmentEncounter(int chapter, int stage, EncounterMode mode)
    {
        if (chapter < 0 || chapter > 15 || stage < 1 || stage > StagesPerChapter ||
            !Enum.IsDefined(typeof(EncounterMode), mode) ||
            (chapter == 0 && (mode != EncounterMode.Promotion || stage != 1))) return null;
        return new ChapterProgress
        {
            Chapter = chapter,
            Stage = chapter == 0 ? 1 : mode == EncounterMode.Normal ? stage : StagesPerChapter,
            Cleared = chapter == 0 ? 0 : mode == EncounterMode.Normal ? stage - 1 : StagesPerChapter,
            Rank = chapter - 1,
            BossCleared = chapter > 0 && mode == EncounterMode.Promotion,
            Mode = mode,
            Completed = false
        };
    }

    public static double ScalingOffset(int chapter, int stage)
    {
        int offset = Math.Max(0, (Math.Max(1, chapter) - 1) * StagesPerChapter + stage - 1);
        return offset <= 199 ? offset : 199 + 60 * Math.Log(1 + (offset - 199) / 200.0);
    }

    public bool Challenge(EncounterMode mode)
    {
        if (mode == EncounterMode.ChapterBoss && !CanChallengeBoss ||
            mode == EncounterMode.Promotion && !CanPromote || mode == EncounterMode.Normal) return false;
        Mode = mode;
        return true;
    }

    public bool Farm(int stage)
    {
        if (Chapter == 0 || stage < 1 || stage > Math.Min(StagesPerChapter, Cleared + 1)) return false;
        Stage = stage;
        Mode = EncounterMode.Normal;
        return true;
    }

    public void Clear()
    {
        if (Mode == EncounterMode.Normal)
        {
            if (Stage == Cleared + 1) Cleared = Stage;
            // Replaying an earlier stage stays there; frontier clears keep advancing.
            if (Stage == Cleared && Stage < StagesPerChapter) Stage++;
        }
        else if (Mode == EncounterMode.ChapterBoss)
        {
            BossCleared = true;
            Mode = EncounterMode.Normal;
        }
        else
        {
            Rank = Chapter;
            if (Chapter == 15) { Completed = true; Mode = EncounterMode.Normal; return; }
            Chapter++;
            Stage = 1;
            Cleared = 0;
            BossCleared = false;
            Mode = EncounterMode.Normal;
        }
    }

    public void Retreat()
    {
        if (Chapter > 0) Mode = EncounterMode.Normal;
    }
}
