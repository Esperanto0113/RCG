using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Batch-only import checks in an isolated project copy.
public static class EquipmentTier06To10ImportValidation
{
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch-only.");
        const string report = "/Users/tung/RCG_Project/RCG/output/equipment/tier06-10-pixel-v1/unity-import-validation.txt";
        int checks = 0;
        try
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string[] paths = {
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier06PixelV1/tool_motor_brush_tier06_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier06PixelV1/detergent_foam_power_tier06_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier06PixelV1/gloves_shock_guard_tier06_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier06PixelV1/workwear_utility_coverall_tier06_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier07PixelV1/tool_twin_rotor_tier07_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier07PixelV1/detergent_industrial_purifier_tier07_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier07PixelV1/gloves_heavy_duty_tier07_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier07PixelV1/workwear_sealed_suit_tier07_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier08PixelV1/tool_platinum_brush_tier08_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier08PixelV1/detergent_platinum_formula_tier08_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier08PixelV1/gloves_platinum_guard_tier08_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier08PixelV1/workwear_platinum_suit_tier08_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier09PixelV1/tool_obsidian_sweeper_tier09_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier09PixelV1/detergent_obsidian_elixir_tier09_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier09PixelV1/gloves_obsidian_guard_tier09_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier09PixelV1/workwear_obsidian_guard_tier09_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier10PixelV1/tool_prismatic_broom_tier10_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier10PixelV1/detergent_prismatic_formula_tier10_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier10PixelV1/gloves_prismatic_guard_tier10_128.png",
                "Assets/_Project/Art/Equipment/Icons/Generated/Tier10PixelV1/workwear_prismatic_master_tier10_128.png"
            };
            foreach (string path in paths)
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Check(sprite != null, "Sprite loads: " + path, ref checks);
                Check(sprite.rect.size == new Vector2(128, 128), "Sprite size", ref checks);
                Check(sprite.texture.width == 128 && sprite.texture.height == 128, "Texture size", ref checks);
                Check(sprite.texture.filterMode == FilterMode.Point && sprite.texture.mipmapCount == 1, "Point filtering; no mipmaps", ref checks);
                Check(importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single, "Sprite/Single importer", ref checks);
                Check(importer.textureCompression == TextureImporterCompression.Uncompressed, "No compression", ref checks);
                string assetGuid;
                long localId;
                Check(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out assetGuid, out localId) && localId == 21300000, "Stable Sprite file ID", ref checks);
            }
            File.WriteAllText(report, "PASS: 20 sprites imported; " + checks + " checks passed. No scenes or gameplay data modified.\n");
            Debug.Log("[EquipmentTier06To10ImportValidation] SUCCESS " + checks);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            File.WriteAllText(report, "FAIL: " + error + "\n");
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    static void Check(bool condition, string message, ref int checks)
    {
        if (!condition) throw new Exception(message);
        checks++;
        Debug.Log("[EquipmentTier06To10ImportValidation] PASS " + message);
    }
}
