using System;
using System.Linq;
using System.Collections.Generic;

public static class PetDomainChecks
{
    static int count;
    static void Check(bool pass, string message) { if (!pass) throw new Exception(message); count++; }
    public static int Run()
    {
        count = 0;
        Check(PetCatalog.All.Count == 50 && PetCatalog.All.Select(p => p.Id).Distinct().Count() == 50, "50 unique pets");
        double sum = 0, lower = 0;
        for (int tier = 0; tier < PetCatalog.TierCount; tier++)
        {
            double chance = PetCatalog.TierProbability(tier);
            sum += PetCatalog.FormProbability(tier);
            if (tier > 0) Check(Math.Abs(chance * 4 - PetCatalog.TierProbability(tier - 1)) < 1e-14, "Adjacent probability is exactly one quarter");
            for (int family = 0; family < 5; family++)
            {
                var pet = PetCatalog.Roll((family + .5) / 5, lower + chance * .5);
                Check(pet.Tier == tier && (int)pet.Family == family, "Every draw interval reachable");
                Check(pet.Effects.Select(e => e.Stat).Distinct().Count() == pet.Effects.Count, "Unique buffs");
                if (family == 4) foreach (var effect in pet.Effects)
                {
                    var specialist = PetCatalog.All.First(p => p.Tier == tier && p.Family != PetFamily.Universal && p.Effects.Any(e => e.Stat == effect.Stat));
                    Check(Math.Abs(effect.Percent - specialist.Effects.First(e => e.Stat == effect.Stat).Percent * .4f) < .001, "Universal ratio");
                }
            }
            lower += chance;
        }
        Check(Math.Abs(sum - .2) < 1e-14 && Math.Abs(sum * 5 - 1) < 1e-14, "20% per family and 100% overall");
        Check(PetCatalog.Roll(0, 0).Id == "duster_0" && PetCatalog.Roll(.999999999, .999999999).Id == "soap_9", "Endpoints");
        Check(PetCatalog.Roll(double.NaN, 0) == null && PetCatalog.Roll(0, 1) == null, "Invalid rolls");
        var c = PetCollection.NewGame();
        Check(c.equippedId == "duster_0" && c.ownedIds.Count == 1, "Starter");
        Check(!c.Equip("soap_9") && !c.Grant("bad"), "Ownership validation");
        Check(!c.GrantStage(0, 1) && !c.GrantStage(1, 201), "Stage validation");
        Check(c.GrantStage(1, 5) && c.summonTokens == 1100 && c.ownedIds.Count == 1, "Stage rewards currency only");
        Check(!c.GrantStage(1, 5) && c.summonTokens == 1100, "Replay idempotent");
        Check(c.GrantStage(1, 6, 1.5f) && c.summonTokens == 1130, "Currency bonus");
        Check(c.Draw(0, 0, out bool duplicate).Id == "duster_0" && duplicate && c.enhancementMaterial == 10 && c.summonTokens == 1030, "Duplicate conversion and cost");
        Check(c.Draw(.21, .999999999, out duplicate).Id == "sponge_9" && !duplicate, "New pet");
        c.Normalize(); Check(!c.Owns("sponge_0"), "Gacha does not grant lower tiers on reload");
        float bonus = c.Bonus(PetBuff.Attack);
        Check(c.Enhance("duster_0", 0, out bool success) && success && c.enhancementMaterial == 0, "Exact cost enhancement");
        Check(Math.Abs(c.Bonus(PetBuff.Attack) - bonus - .06f) < .00001, "Small fixed increase");
        Check(!c.Enhance("duster_0", 0, out success), "Insufficient material");
        c.enhancementMaterial = 100;
        Check(c.Enhance("duster_0", .999, out success) && !success && c.Level("duster_0") == 1 && c.enhancementMaterial == 84, "Failure consumes cost only");
        Check(c.Enhancement("duster_0").spent == 26 && c.RefundFor("duster_0") == 23, "Refund includes failed attempts and floors");
        Check(c.ResetEnhancement("duster_0") && c.enhancementMaterial == 107 && c.Level("duster_0") == 0 && c.Bonus(PetBuff.Attack) == bonus, "Reset restores base and refunds");
        Check(!c.ResetEnhancement("duster_0") && c.enhancementMaterial == 107, "No double refund");
        Check(!c.Enhance("unknown", 0, out success) && !c.Enhance("duster_0", double.NaN, out success), "Invalid enhancement");
        c.enhancementMaterial = 10000000;
        for (int level = 0; level < 150; level++)
        {
            Check(c.Enhance("duster_0", 0, out success) && success, "All enhancement levels");
            Check(PetCatalog.EnhancementCost(level + 1) > PetCatalog.EnhancementCost(level), "Rising cost");
            Check(PetCatalog.EnhancementChance(level + 1) < PetCatalog.EnhancementChance(level), "Falling success rate");
        }
        Check(c.Level("duster_0") == 150 && c.Enhance("duster_0", 0, out success) && success, "Enhancement continues beyond 100");
        c.Normalize(); Check(c.Level("duster_0") == 151, "Normalize preserves levels above 100");
        var high = PetCollection.NewGame(); high.enhancementMaterial = PetCatalog.WalletLimit;
        high.enhancements.Add(new PetEnhancement { id = "duster_0", level = 1000000 });
        Check(high.Enhance("duster_0", 0, out success) && success && high.Level("duster_0") == 1000001, "No former wallet ceiling at high levels");
        Check(PetCatalog.EnhancementCost(int.MaxValue) > 0 && PetCatalog.EnhancementChance(int.MaxValue) > 0, "Large values do not overflow or produce zero probability");
        high.Enhancement("duster_0").level = int.MaxValue;
        Check(!high.Enhance("duster_0", 0, out success), "Numeric representation cannot wrap negative");
        high.summonTokens = PetCatalog.WalletLimit - 1; high.GrantStage(1, 1);
        Check(high.summonTokens == PetCatalog.WalletLimit, "Stage reward saturates without overflow");
        c.Equip("sponge_9"); Check(c.Bonus(PetBuff.Attack) == 0, "No unequipped bonus");
        c.Equip(""); Check(c.Bonus(PetBuff.Shield) == 0, "Unequip");
        c.summonTokens = 99;
        Check(c.Draw(0, 0, out duplicate) == null && c.summonTokens == 99, "Insufficient tokens");
        c.summonTokens = 100; c.enhancementMaterial = PetCatalog.WalletLimit;
        Check(c.Draw(0, 0, out duplicate) == null && c.summonTokens == 100, "Overflow cannot charge");
        var legacy = new PetCollection { ownedIds = new List<string> { "sprout", "fox", "aurora", "bad" }, equippedId = "aurora" };
        legacy.Normalize(); Check(legacy.version == 3 && legacy.equippedId == "soap_9" && legacy.ownedIds.Count == 13, "Legacy migration");
        legacy.summonTokens -= 100; legacy.Normalize(); Check(legacy.summonTokens == 900, "Migration grant only once");
        var broken = new PetCollection { version = 2, ownedIds = null, highestStage = -4, equippedId = "soap_9" };
        broken.Normalize(); Check(broken.ownedIds.Count == 1 && broken.equippedId == "" && broken.highestStage == 0, "Malformed save");
        return count;
    }
}
