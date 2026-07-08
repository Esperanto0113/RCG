# Equipment Icon Workflow

Use this folder for cleaning-equipment icons.

## Folders

- `SourceCaptures`: Store reference screenshots or cropped source images here.
- `Generated`: Pixel-converted Unity Sprite PNG files are exported here.

## Unity Tool

Open `RCG > Tools > Pixel Icon Converter`.

Recommended settings:

- Output Size: `64`
- Center Square Crop: `On`
- Remove Corner Background: `On`
- Background Tolerance: `0.10` to `0.18`
- Reduce Colors: `On`
- Color Levels: `6` to `8`
- Add Pixel Outline: `On`

Use copyrighted screenshots only as loose reference. For release assets, repaint or edit the generated result enough that the icon becomes original to this project.

## Generated Stage 1 Icons

The current recommended set is in:

- `Generated/UnifiedStyle/tool_old_broom_unified_128.png`
- `Generated/UnifiedStyle/detergent_cheap_lemon_unified_128.png`
- `Generated/UnifiedStyle/gloves_thin_rubber_unified_128.png`
- `Generated/UnifiedStyle/workwear_faded_apron_unified_128.png`

Use the `128` versions for inventory/detail UI and the `64` versions for compact slots.

Preview:

- `Generated/UnifiedStyle/equipment_stage1_unified_preview.png`
