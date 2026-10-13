using System;
using System.Linq;

public static class PetDomainChecks
{
    static int count;
    static void Check(bool pass, string message) { if (!pass) throw new Exception(message); count++; }
    public static int Run()
    {
        count = 0;
        Check(PetCatalog.All.Count == 50 && PetCatalog.All.Select(p => p.Id).Distinct().Count() == 50, "50 unique forms");
        int[] effectCounts = { 5, 5, 4, 1, 15 };
        foreach (var pet in PetCatalog.All)
        {
            Check(pet.Effects.Count == effectCounts[(int)pet.Family], "Effect set " + pet.Id);
            Check(pet.Effects.Select(e => e.Stat).Distinct().Count() == pet.Effects.Count, "No duplicate buffs");
            if (pet.Tier > 0)
            {
                var previous = PetCatalog.Get(pet.Family, pet.Tier - 1);
                foreach (var effect in pet.Effects)
                    Check(effect.Percent > previous.Effects.First(e => e.Stat == effect.Stat).Percent, "Growth is monotonic");
            }
            if (pet.Family == PetFamily.Universal)
                foreach (var effect in pet.Effects)
                {
                    var specialist = PetCatalog.All.First(p => p.Tier == pet.Tier && p.Family != PetFamily.Universal && p.Effects.Any(e => e.Stat == effect.Stat));
                    float expected = specialist.Effects.First(e => e.Stat == effect.Stat).Percent * .4f;
                    Check(Math.Abs(effect.Percent - expected) < .001f, "Universal is 40% of specialist");
                }
        }
        var c = PetCollection.NewGame();
        Check(c.equippedId == "duster_0" && c.ownedIds.Count == 1, "Starter");
        Check(!c.Equip("vacuum_0") && !c.Equip(null) && !c.Grant("unknown"), "Reject invalid ownership");
        Check(!c.GrantStage(0, 1) && !c.GrantStage(1, 201), "Reject invalid stages");
        Check(c.GrantStage(1, 4) && !c.Owns("sponge_0"), "Before unlock");
        Check(c.GrantStage(1, 5) && c.Owns("sponge_0"), "At unlock");
        Check(!c.GrantStage(1, 5), "Replay idempotent");
        c.GrantStage(1, 30);
        Check(c.ownedIds.Count == 5, "Five starter species");
        float gold = 99999999;
        Check(!c.Evolve(PetFamily.Attack, ref gold) && gold == 99999999, "Stage gate does not charge");
        c.GrantStage(1, 40); gold = 99;
        Check(!c.Evolve(PetFamily.Attack, ref gold) && gold == 99, "Insufficient gold does not mutate");
        gold = 100;
        Check(c.Evolve(PetFamily.Attack, ref gold) && gold == 0 && c.equippedId == "duster_1", "Exact cost and auto upgrade equipped");
        Check(!c.Evolve(PetFamily.Attack, ref gold), "No accidental double evolution");
        c.Equip("sponge_0");
        Check(c.Bonus(PetBuff.Attack) == 0 && c.Bonus(PetBuff.Shield) == 1, "Switch replaces buffs");
        c.Equip(""); Check(c.Bonus(PetBuff.Shield) == 0, "Unequip clears buffs");
        c.GrantStage(9, 200); gold = 99999999;
        for (int family = 0; family < 5; family++)
        {
            var kind = (PetFamily)family;
            while (c.CanEvolve(kind, gold)) Check(c.Evolve(kind, ref gold), "Evolve each tier");
            Check(c.Current(kind).Tier == 9, "Final tier reachable");
            float before = gold;
            Check(!c.Evolve(kind, ref gold) && gold == before, "Max tier no charge");
        }
        Check(c.ownedIds.Count == 50, "Complete collection");
        c.GrantStage(1, 1); Check(c.highestStage == 1800, "Replay cannot lower record");
        c.ownedIds.Add("unknown"); c.ownedIds.Add("duster_0"); c.equippedId = "unknown";
        c.Normalize(); Check(c.ownedIds.Count == 50 && c.equippedId == "", "Sanitize save");
        var legacy = new PetCollection { ownedIds = new System.Collections.Generic.List<string> { "sprout", "fox", "aurora", "bad" }, equippedId = "aurora" };
        legacy.Normalize();
        Check(legacy.version == 2 && legacy.equippedId == "soap_9" && legacy.Current(PetFamily.Attack).Tier == 2, "Legacy migration preserves rarity and equipment");
        Check(legacy.ownedIds.Count == 13, "Migration includes discovered prior forms");
        var broken = new PetCollection { version = 2, ownedIds = null, highestStage = -4, equippedId = "soap_9" };
        broken.Normalize(); Check(broken.ownedIds.Count == 1 && broken.equippedId == "" && broken.highestStage == 0, "Malformed save safely normalized");
        return count;
    }
}
