# Equipment pixel artwork: tiers 6-10

20 icons generated separately with built-in image_gen. See prompts.json for prompts and provenance.
Tier backgrounds: 6 orange, 7 red, 8 platinum, 9 obsidian, 10 seven-color rainbow.
64px logical grid, 48px maximum object extent, minimum 8px padding; 128px exports use exact 2x nearest-neighbor scaling.
ready/ contains colored icons and tier atlases; cutouts/ contains transparent variants; source/ preserves originals.
Unity assets: Assets/_Project/Art/Equipment/Icons/Generated/Tier06PixelV1 through Tier10PixelV1.

Artwork only. No inventory, drops, stats, rarity enum or gameplay data were modified. Existing tiers 1-5 are preserved.
Art tiers do not map directly onto the game's five-value rarity enum.
package_icons.py uses shared packaging helpers from the previous tier02-05-pixel-v1 set and requires Pillow, NumPy and Ruby YAML.
