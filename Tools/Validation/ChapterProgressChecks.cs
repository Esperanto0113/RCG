using System;
public static class ChapterProgressChecks
{
    static int checks;
    static void Check(bool value, string label) { checks++; if (!value) throw new Exception(label); }
    public static void Main()
    {
        var p = new ChapterProgress();
        Check(p.Chapter == 0 && p.Rank == -1 && p.Mode == EncounterMode.Promotion, "Tutorial entry");
        Check(!p.CanChallengeBoss && !p.Farm(1), "Tutorial cannot bypass exam");
        p.Retreat(); Check(p.Mode == EncounterMode.Promotion, "Tutorial defeat retries exam");
        p.Clear(); Check(p.Chapter == 1 && p.Rank == 0, "Tutorial qualification");
        double lastOffset = -1;
        for (int chapter = 1; chapter <= 15; chapter++)
        {
            Check(!p.Challenge(EncounterMode.ChapterBoss) && !p.Challenge(EncounterMode.Promotion), "Locked challenges");
            Check(!p.Farm(201) && !p.Farm(0) && !p.Farm(2), "Locked stages");
            for (int stage = 1; stage <= 200; stage++)
            {
                Check(p.Stage == stage && p.Chapter == chapter, "Sequential stage");
                double offset = ChapterProgress.ScalingOffset(chapter, stage);
                Check(offset > lastOffset, "Difficulty monotonic across chapter boundary");
                Check(Math.Pow(1.15, offset) * 10000 < float.MaxValue, "Finite combat and rewards");
                lastOffset = offset;
                Check(!p.CanChallengeBoss && !p.CanPromote, "Cannot unlock early");
                p.Clear();
            }
            Check(p.CanChallengeBoss && p.Stage == 200 && p.Cleared == 200, "Stage 200 unlock");
            p.Clear(); Check(p.Chapter == chapter && p.Stage == 200, "Farming never advances chapter");
            Check(p.Farm(15), "Earlier stage farming"); p.Clear();
            Check(p.Stage == 15 && p.Cleared == 200 && p.CanChallengeBoss, "Repeat preserves progress");
            Check(p.Challenge(EncounterMode.ChapterBoss), "Boss entry");
            Check(p.CombatStage == 200, "Farming cannot lower boss difficulty");
            p.Retreat(); Check(!p.BossCleared && p.CanChallengeBoss, "Boss defeat preserves retry");
            p.Challenge(EncounterMode.ChapterBoss); p.Clear();
            Check(p.BossCleared && p.CanPromote && p.Mode == EncounterMode.Normal, "Boss clear unlocks promotion");
            Check(!p.Challenge(EncounterMode.ChapterBoss), "No duplicate boss completion");
            Check(p.Challenge(EncounterMode.Promotion), "Promotion entry");
            Check(p.CombatStage == 200, "Farming cannot lower promotion difficulty"); p.Retreat();
            Check(p.CanPromote && p.BossCleared, "Promotion defeat preserves qualification");
            p.Challenge(EncounterMode.Promotion); p.Clear();
            Check(p.Rank == chapter, "Certificate awarded");
            if (chapter < 15) Check(p.Chapter == chapter + 1 && p.Stage == 1 && p.Cleared == 0 && !p.BossCleared, "Next chapter reset");
        }
        Check(p.Completed && p.Chapter == 15 && p.Rank == 15, "Final chapter bounded");
        Check(!p.Challenge(EncounterMode.Promotion) && !p.Challenge(EncounterMode.ChapterBoss), "Final challenges closed");
        Check(p.Farm(200), "Postgame farming"); p.Clear(); Check(p.Completed && p.Chapter == 15, "Postgame no chapter 16");
        Console.WriteLine("PASS " + checks + " chapter progression checks");
    }
}
