# Equipment Pixel Art: Tiers 2-5

Created with the built-in image generation tool. The exact 16 prompts and original
generation locations are recorded in `prompts.json`; untouched generated source
images are preserved in `source/`. No Higgsfield generation was used for this set.

## Tier Colors

| Art Tier | Color | Background | Status |
| --- | --- | --- | --- |
| 1 | Gray | `#707780` | Existing four icons preserved |
| 2 | Green | `#4F805A` | Four new everyday tools |
| 3 | Blue | `#416B9E` | Four new durable utility tools |
| 4 | Purple | `#7754A0` | Four new professional tools |
| 5 | Gold | `#B28A3F` | Four new premium professional tools |
| 6-9 | Undecided | Undecided | Not generated |
| 10 | Rainbow | Multicolor, never a single solid color | Reserved highest tier |

Tier 5 is the midpoint, NOT the highest or legendary grade. The rainbow swatch
in the overview is a design reminder, not a generated tier-10 equipment asset.
Names and item IDs for tiers 2-5 are art proposals, not new gameplay definitions.

## Files

- `ready/`: 16 individual icons at 64px and integer-enlarged 128px, plus four
  256x64 horizontal atlases ordered CleaningTool, Detergent, Gloves, Workwear.
- `cutouts/`: corresponding transparent object sprites at 64px and 128px.
- `previews/`: one four-item comparison per new tier.
- `equipment-tiers01-05-preview.png`: all 20 icons including unchanged tier 1.
- `manifest.json`: proposed names, slots, tier colors, asset paths, GUIDs, hashes.
- `equipment-tiers02-05-pixel-v1.zip`: ready images, cutouts, previews and docs.

Unity sprite assets are in
`Assets/_Project/Art/Equipment/Icons/Generated/Tier02PixelV1/` through
`Tier05PixelV1/`. Import metadata follows the already validated tier-1 settings:
Sprite/Single, Point filtering, no mipmaps, no compression, centered pivot,
full-rect mesh, 128px texture holding the 64px logical icon.

## Validation

Unity 6000.5.0f1 imported all 16 new sprites in an isolated copy: 112 checks passed.
Checks cover non-null sprites, 128px rects/textures, Point filtering, no mipmaps,
Sprite/Single import, uncompressed textures and stable Sprite local file IDs.
See `unity-import-validation.txt` and `unity-import-validation.log`.
Pixel checks also passed for exact background colors, binary transparency,
eight-pixel minimum padding, integer 2x enlargement and all 31 protected files.
The delivery ZIP passed its integrity check. No in-game tier integration was tested,
because this task intentionally adds artwork only.

## Scope

This is an artwork delivery. Existing equipped icons, tier-1 PNGs, equipment
data, stats, drops, scenes and runtime scripts are not changed. New images are
not added to the current inventory or reward pool. Do not map art tiers directly
to `EquipmentGrade`: the existing five-entry rarity enum is separate from the
requested ten-tier progression; `minStage` is stage eligibility, not item tier.

## Reproduction

Run `package_icons.py` using the bundled Python runtime with Pillow and NumPy;
it uses macOS Ruby's standard YAML parser for Unity metadata. Source artwork is
fitted into a 48px safe area, normalized onto a 64px grid, palette-limited without
dither, and enlarged with nearest-neighbor only. Solid tier backgrounds are
exact; transparent variants retain binary alpha for future recoloring.
The script checks protected tier-1 and gameplay files remain unchanged.
