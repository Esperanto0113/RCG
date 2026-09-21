using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Batch-only import checks in an isolated project copy.
public static class EquipmentTier02To05ImportValidation
{
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch-only.");
        const string report = "/Users/tung/RCG_Project/RCG/output/equipment/tier02-05-pixel-v1/unity-import-validation.txt";
        int checks = 0;
        try
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string[] paths = {
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier02PixelV1/tool_sturdy_broom_tier02_128.png",
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier02PixelV1/detergent_multipurpose_tier02_128.png",
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier02PixelV1/gloves_thick_rubber_tier02_128.png",
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier02PixelV1/workwear_cotton_apron_tier02_128.png",
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier03PixelV1/tool_wide_floor_brush_tier03_128.png",
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier03PixelV1/detergent_stain_concentrate_tier03_128.png",
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier03PixelV1/gloves_grip_rubber_tier03_128.png",
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier03PixelV1/workwear_waterproof_apron_tier03_128.png",
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier04PixelV1/tool_modular_floor_brush_tier04_128.png",
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier04PixelV1/detergent_professional_degreaser_tier04_128.png",
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier04PixelV1/gloves_chemical_guard_tier04_128.png",
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier04PixelV1/workwear_reinforced_vest_tier04_128.png",
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier05PixelV1/tool_expert_wide_brush_tier05_128.png",
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier05PixelV1/detergent_premium_concentrate_tier05_128.png",
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier05PixelV1/gloves_expert_protection_tier05_128.png",
        "Assets/_Project/Art/Equipment/Icons/Generated/Tier05PixelV1/workwear_expert_coverall_tier05_128.png"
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
            File.WriteAllText(report, "PASS: 16 sprites imported; " + checks + " checks passed. No scenes or gameplay data modified.\n");
            Debug.Log("[EquipmentTier02To05ImportValidation] SUCCESS " + checks);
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
        Debug.Log("[EquipmentTier02To05ImportValidation] PASS " + message);
    }
}
