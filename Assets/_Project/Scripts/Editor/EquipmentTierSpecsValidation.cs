using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Run only in an isolated batch project; never save scene or asset changes.
public static class EquipmentTierSpecsValidation
{
    struct Spec
    {
        public string id;
        public int tier, stage;
        public EquipmentSlot slot;
        public EquipmentOption[] options;
        public Spec(string id, int tier, EquipmentSlot slot, int stage, EquipmentOption[] options)
        { this.id = id; this.tier = tier; this.slot = slot; this.stage = stage; this.options = options; }
    }
    static readonly Spec[] Specs = {
        new Spec("tool_sturdy_broom", 2, EquipmentSlot.CleaningTool, 5, new[] { new EquipmentOption((EquipmentStatType)0, 12f) }),
        new Spec("detergent_multipurpose", 2, EquipmentSlot.Detergent, 5, new[] { new EquipmentOption((EquipmentStatType)7, 2f), new EquipmentOption((EquipmentStatType)5, 1f) }),
        new Spec("gloves_thick_rubber", 2, EquipmentSlot.Gloves, 5, new[] { new EquipmentOption((EquipmentStatType)3, 4f), new EquipmentOption((EquipmentStatType)4, 0.4f) }),
        new Spec("workwear_cotton_apron", 2, EquipmentSlot.Workwear, 5, new[] { new EquipmentOption((EquipmentStatType)2, 70f) }),
        new Spec("tool_wide_floor_brush", 3, EquipmentSlot.CleaningTool, 10, new[] { new EquipmentOption((EquipmentStatType)0, 24f), new EquipmentOption((EquipmentStatType)6, 3f) }),
        new Spec("detergent_stain_concentrate", 3, EquipmentSlot.Detergent, 10, new[] { new EquipmentOption((EquipmentStatType)7, 3.5f), new EquipmentOption((EquipmentStatType)5, 1.5f) }),
        new Spec("gloves_grip_rubber", 3, EquipmentSlot.Gloves, 10, new[] { new EquipmentOption((EquipmentStatType)3, 7f), new EquipmentOption((EquipmentStatType)4, 0.7f), new EquipmentOption((EquipmentStatType)1, 0.02f) }),
        new Spec("workwear_waterproof_apron", 3, EquipmentSlot.Workwear, 10, new[] { new EquipmentOption((EquipmentStatType)2, 140f), new EquipmentOption((EquipmentStatType)3, 1f) }),
        new Spec("tool_modular_floor_brush", 4, EquipmentSlot.CleaningTool, 20, new[] { new EquipmentOption((EquipmentStatType)0, 42f), new EquipmentOption((EquipmentStatType)6, 6f) }),
        new Spec("detergent_professional_degreaser", 4, EquipmentSlot.Detergent, 20, new[] { new EquipmentOption((EquipmentStatType)7, 5f), new EquipmentOption((EquipmentStatType)5, 2.5f) }),
        new Spec("gloves_chemical_guard", 4, EquipmentSlot.Gloves, 20, new[] { new EquipmentOption((EquipmentStatType)3, 11f), new EquipmentOption((EquipmentStatType)4, 1.1f), new EquipmentOption((EquipmentStatType)1, 0.04f) }),
        new Spec("workwear_reinforced_vest", 4, EquipmentSlot.Workwear, 20, new[] { new EquipmentOption((EquipmentStatType)2, 250f), new EquipmentOption((EquipmentStatType)3, 2f) }),
        new Spec("tool_expert_wide_brush", 5, EquipmentSlot.CleaningTool, 35, new[] { new EquipmentOption((EquipmentStatType)0, 68f), new EquipmentOption((EquipmentStatType)6, 10f) }),
        new Spec("detergent_premium_concentrate", 5, EquipmentSlot.Detergent, 35, new[] { new EquipmentOption((EquipmentStatType)7, 7f), new EquipmentOption((EquipmentStatType)5, 3.5f) }),
        new Spec("gloves_expert_protection", 5, EquipmentSlot.Gloves, 35, new[] { new EquipmentOption((EquipmentStatType)3, 16f), new EquipmentOption((EquipmentStatType)4, 1.6f), new EquipmentOption((EquipmentStatType)1, 0.07f) }),
        new Spec("workwear_expert_coverall", 5, EquipmentSlot.Workwear, 35, new[] { new EquipmentOption((EquipmentStatType)2, 410f), new EquipmentOption((EquipmentStatType)3, 4f) }),
        new Spec("tool_motor_brush", 6, EquipmentSlot.CleaningTool, 55, new[] { new EquipmentOption((EquipmentStatType)0, 105f), new EquipmentOption((EquipmentStatType)6, 15f) }),
        new Spec("detergent_foam_power", 6, EquipmentSlot.Detergent, 55, new[] { new EquipmentOption((EquipmentStatType)7, 9.5f), new EquipmentOption((EquipmentStatType)5, 5f) }),
        new Spec("gloves_shock_guard", 6, EquipmentSlot.Gloves, 55, new[] { new EquipmentOption((EquipmentStatType)3, 23f), new EquipmentOption((EquipmentStatType)4, 2.3f), new EquipmentOption((EquipmentStatType)1, 0.1f) }),
        new Spec("workwear_utility_coverall", 6, EquipmentSlot.Workwear, 55, new[] { new EquipmentOption((EquipmentStatType)2, 640f), new EquipmentOption((EquipmentStatType)3, 7f) }),
        new Spec("tool_twin_rotor", 7, EquipmentSlot.CleaningTool, 80, new[] { new EquipmentOption((EquipmentStatType)0, 160f), new EquipmentOption((EquipmentStatType)6, 21f) }),
        new Spec("detergent_industrial_purifier", 7, EquipmentSlot.Detergent, 80, new[] { new EquipmentOption((EquipmentStatType)7, 12.5f), new EquipmentOption((EquipmentStatType)5, 6.5f) }),
        new Spec("gloves_heavy_duty", 7, EquipmentSlot.Gloves, 80, new[] { new EquipmentOption((EquipmentStatType)3, 32f), new EquipmentOption((EquipmentStatType)4, 3.2f), new EquipmentOption((EquipmentStatType)1, 0.14f) }),
        new Spec("workwear_sealed_suit", 7, EquipmentSlot.Workwear, 80, new[] { new EquipmentOption((EquipmentStatType)2, 960f), new EquipmentOption((EquipmentStatType)3, 11f) }),
        new Spec("tool_platinum_brush", 8, EquipmentSlot.CleaningTool, 110, new[] { new EquipmentOption((EquipmentStatType)0, 235f), new EquipmentOption((EquipmentStatType)6, 28f) }),
        new Spec("detergent_platinum_formula", 8, EquipmentSlot.Detergent, 110, new[] { new EquipmentOption((EquipmentStatType)7, 16f), new EquipmentOption((EquipmentStatType)5, 8f) }),
        new Spec("gloves_platinum_guard", 8, EquipmentSlot.Gloves, 110, new[] { new EquipmentOption((EquipmentStatType)3, 44f), new EquipmentOption((EquipmentStatType)4, 4.4f), new EquipmentOption((EquipmentStatType)1, 0.19f) }),
        new Spec("workwear_platinum_suit", 8, EquipmentSlot.Workwear, 110, new[] { new EquipmentOption((EquipmentStatType)2, 1400f), new EquipmentOption((EquipmentStatType)3, 16f) }),
        new Spec("tool_obsidian_sweeper", 9, EquipmentSlot.CleaningTool, 150, new[] { new EquipmentOption((EquipmentStatType)0, 340f), new EquipmentOption((EquipmentStatType)6, 36f) }),
        new Spec("detergent_obsidian_elixir", 9, EquipmentSlot.Detergent, 150, new[] { new EquipmentOption((EquipmentStatType)7, 20f), new EquipmentOption((EquipmentStatType)5, 10f) }),
        new Spec("gloves_obsidian_guard", 9, EquipmentSlot.Gloves, 150, new[] { new EquipmentOption((EquipmentStatType)3, 59f), new EquipmentOption((EquipmentStatType)4, 5.9f), new EquipmentOption((EquipmentStatType)1, 0.25f) }),
        new Spec("workwear_obsidian_guard", 9, EquipmentSlot.Workwear, 150, new[] { new EquipmentOption((EquipmentStatType)2, 2000f), new EquipmentOption((EquipmentStatType)3, 23f) }),
        new Spec("tool_prismatic_broom", 10, EquipmentSlot.CleaningTool, 200, new[] { new EquipmentOption((EquipmentStatType)0, 480f), new EquipmentOption((EquipmentStatType)6, 45f) }),
        new Spec("detergent_prismatic_formula", 10, EquipmentSlot.Detergent, 200, new[] { new EquipmentOption((EquipmentStatType)7, 25f), new EquipmentOption((EquipmentStatType)5, 12f) }),
        new Spec("gloves_prismatic_guard", 10, EquipmentSlot.Gloves, 200, new[] { new EquipmentOption((EquipmentStatType)3, 78f), new EquipmentOption((EquipmentStatType)4, 7.8f), new EquipmentOption((EquipmentStatType)1, 0.32f) }),
        new Spec("workwear_prismatic_master", 10, EquipmentSlot.Workwear, 200, new[] { new EquipmentOption((EquipmentStatType)2, 2800f), new EquipmentOption((EquipmentStatType)3, 32f) })
    };
    static int checks;
    static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
        checks++;
    }
    static void Near(float actual, float expected, string message)
        => Check(Mathf.Abs(actual - expected) < .001f, message + ": " + actual + " != " + expected);
    static float[] Read(PlayerStats player) => new[] {
        player.GetFinalAttackPower(), player.GetFinalAttackSpeed(), player.GetFinalMaxHP(),
        player.GetFinalDefense(), player.GetFinalHPRegen(), player.GetFinalCriticalChance(),
        player.GetFinalCriticalDamage(), player.GetFinalArmorIgnoreRate()
    };
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch-only");
        GameObject obj = null;
        try
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            obj = new GameObject("Equipment stats validation");
            var player = obj.AddComponent<PlayerStats>();
            var manager = obj.AddComponent<EquipmentManager>();
            manager.player = player;
            manager.addStartingInventoryOnStart = false;
            player.currentHP = player.GetFinalMaxHP() * .5f;
            var baseline = Read(player);
            Check(AssetDatabase.FindAssets("t:EquipmentData", new[] { "Assets/_Project/Data/Equipment/TierSpecs" }).Length == 36, "36 new assets");
            foreach (var spec in Specs)
            {
                var data = AssetDatabase.LoadAssetAtPath<EquipmentData>("Assets/_Project/Data/Equipment/TierSpecs/" + spec.id + ".asset");
                Check(data != null && data.equipmentId == spec.id, "Identity " + spec.id);
                Check(data.equipmentTier == spec.tier && data.slot == spec.slot && data.minStage == spec.stage, "Classification");
                Check((int)data.grade == Math.Min(spec.tier - 1, 4), "Legacy grade compatibility");
                Check(data.icon == null && data.synthesisResult == null, "No image or synthesis references");
                Check(data.options.Count == spec.options.Length, "Option count");
                for (int i = 0; i < spec.options.Length; i++)
                {
                    Check(data.options[i].statType == spec.options[i].statType, "Option type");
                    Near(data.options[i].value, spec.options[i].value, "Option value");
                }
                var owned = manager.AddEquipment(data);
                Check(manager.Equip(owned), "Equip");
                for (int level = 0; level <= 1; level++)
                {
                    if (level == 1)
                    {
                        player.gold = 1000;
                        var cost = manager.GetEnhanceCost(owned);
                        Check(manager.TryEnhance(owned), "Enhance succeeds");
                        Near(player.gold, 1000 - cost, "Enhance cost");
                    }
                    var expected = (float[])baseline.Clone();
                    foreach (var option in spec.options)
                        expected[(int)option.statType] += option.value * (1 + .1f * level);
                    var actual = Read(player);
                    for (int i = 0; i < expected.Length; i++) Near(actual[i], expected[i], "Applied stat " + i);
                    Near(player.currentHP / player.GetFinalMaxHP(), .5f, "HP ratio preserved");
                    manager.RefreshEquipmentStats();
                    for (int i = 0; i < expected.Length; i++) Near(Read(player)[i], expected[i], "Refresh does not stack");
                }
                manager.Unequip(spec.slot);
                for (int i = 0; i < baseline.Length; i++) Near(Read(player)[i], baseline[i], "Unequip restores");
                manager.inventory.Clear();
            }
            // Existing five-grade recipes must still function.
            foreach (var guid in AssetDatabase.FindAssets("t:EquipmentData", new[] { "Assets/_Project/Data/Equipment/Stage1" }))
            {
                var data = AssetDatabase.LoadAssetAtPath<EquipmentData>(AssetDatabase.GUIDToAssetPath(guid));
                Check(data.equipmentTier == 1 && data.icon != null, "Starter default and icon preserved");
                for (int grade = 0; grade < 4; grade++)
                {
                    manager.AddEquipment(data); manager.AddEquipment(data); manager.AddEquipment(data);
                    Check(manager.TrySynthesize(data, out var next), "Legacy synthesis works");
                    Check((int)next.data.grade == grade + 1, "Legacy result grade");
                    data = next.data;
                    manager.inventory.Clear();
                }
                Check(manager.GetSynthesisResult(data) == null, "Legacy terminal grade");
            }
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/equipment-tier-specs-validation.txt", "PASS: " + checks + " checks; 36 assets, equip, enhancement, unequip and legacy synthesis.\n");
            Debug.Log("[EquipmentTierSpecsValidation] PASS " + checks);
            Object.DestroyImmediate(obj);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            if (obj != null) Object.DestroyImmediate(obj);
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }
}
