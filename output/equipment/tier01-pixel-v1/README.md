# Tier 01 Equipment Pixel Art

Created with the built-in image generation tool after the requested Higgsfield
generation was rejected by the account's plan restriction. See `prompts.json`
for the exact four prompts and `source/` for the unmodified generated images.

## Deliverables

- `ready/`: four gray-background icons, in 64px and nearest-neighbor 128px.
- `cutouts/`: the same four objects with binary transparency at both sizes.
- `tier01-equipment-preview.png`: a labeled overview at 4x logical scale.
- `manifest.json`: item IDs, equipment data paths, new sprite GUIDs and checks.
- `package_icons.py`: deterministic packaging from the generated sources.

Unity-ready 128px sprites and their import metadata are in:
`Assets/_Project/Art/Equipment/Icons/Generated/Tier01PixelV1/`.
They use Sprite/Single, Point filtering, no mipmaps, no compression, full-rect
meshes and a centered pivot. They have a shared 64px logical resolution and
at least eight logical pixels of padding.

## Integration Boundary

Applied to the four matching Stage1 `EquipmentData.icon` references. Equipment
stats, scripts, scenes and previous art remain unchanged. The mapping is in
`manifest.json`.

Unity 6000.5.0f1 validation passed 60 checks in an isolated project copy, including
sprite import, SampleScene inventory references, inventory and equipped icons,
untinted colors, unequip/re-equip through UI buttons and equipment bonuses.
`unity-equipment-applied.png` shows the real EquipmentWindowUI in Play Mode with
the scene's existing UI art. See `unity-validation.txt` and `unity-validation.log`.
`EquipmentTier01Validation.cs` is an isolated-copy test runner, not a game script.
The existing long-name text wrapping was not changed by this icon-only update.

## Tier Backgrounds

Tier 1 uses exact stone gray `#707780`. The transparent versions preserve the
option to compose future tier colors independently from the item silhouette.
Tiers 2-10 have not been generated or assigned final colors.

Equipment tier is a proposed art/progression concept, NOT the current five-value
`EquipmentGrade` rarity enum and NOT `minStage` (stage eligibility). All four
current equipment assets are still Common with minStage 1. No new progression
field or 10-tier gameplay behavior was added by this art task.
