# Approved Skill Animations

## Stationary Basic Floor Sweep

The basic attack now uses eight approved poses: four rightward sweep entries
followed by the same four in reverse. Its 1.44-second authoring reference is
scaled to the existing attack-speed cycle in gameplay; damage retains the old
two-thirds-cycle timing. The upright character and planted feet never move
the player root. Eight tiny dust overlays play on the same clock, independently
of character artwork, and clear on completion, skill override, defeat or disable.
Character frames use the standard 640x512 canvas, 224 PPU and existing Formal
foot-baseline pivot; dust uses the same canvas and pivot. Local editable source
is kept under `확정/모션/기본공격/source`, with the reusable dust under
`확정/이펙트/기본공격`. Local retargeting contracts explain how to replace only
the character appearance while retaining motion choreography and shared effects.

## Spray Water Column (2026-10-04)

All seven Spray skills use `Spray_WaterColumn.asset`. Its 12 transparent
448x240 frames are imported from the approved water-column v2 draft, with
128 PPU, point filtering and a fixed nozzle pivot (48,120). The full stream
appears immediately at 24% of motion playback and disperses by 54%, before
the bottle is lowered. It uses a caster-feet offset of (0.36,0.695,-0.15).
After visual feedback, the stream is lowered by 0.25 world units and its
horizontal scale is reduced to 0.6. Vertical thickness and timing are unchanged.
A further 0.3-unit downward adjustment follows the requested chest-height origin.
Water thickness is subsequently reduced by 30% with scale 0.7 and horizontal
multiplier 0.85714286, keeping the effective X scale at 0.6. Origin and timing
remain unchanged.
Damage, cooldowns, target selection and character motion are unchanged.
Local editable source and settings are archived under
`청소부_애니메이션_참고자료/확정/이펙트/쏘기`, ignored by Git.

## Unused Asset Cleanup (2026-10-02)

The runtime skill set contains three Formal motion assets and two effect assets
(Sweep_DustWave and Wipe_PaleDown). Removed nine legacy motion assets, five
superseded effect assets, 86 unused frame images and the orphan Spray_Coating
skill asset, together with their metadata. Serialized references outside the
removed set were checked before deletion. Recovery copies and a manifest are
stored locally in ignored `output/validation/unused-skill-assets-2026-10-02`.
Reference artwork and previews remain outside the runtime set. The character
motion importer preserves effect bindings and no longer creates tornado assets.

## Descending Pale Wipe Water (2026-10-02)

All seven wipe skills use `Wipe_PaleDown.asset`, imported from the approved
`wipe-pale-crescent-down-v2` preview. Its 12 transparent 360x360 frames use 160
PPU and a caster-relative origin 0.4 units forward and 0.8 units above the feet.
Visibility spans 43% to 70% of motion playback, matching the fast downward stroke
after the raised-rag hold. All 12 effect frames play within that window, including
the fading droplets. The renderer stays hidden during the rest of the action;
the effect is cleared before recovery and on cancel.

## Sweep Dust Wave (2026-10-02)

On 2026-10-03, sweep horizontal scale is set to 0.575: its 4-unit canvas
becomes 2.3 units wide (two 0.65 enemy center spacings plus one 1-unit body).
Vertical scale, sprite pixels, timings and gameplay targeting are unchanged.
On 2026-10-04, horizontal scale increases by 30% from 0.575 to 0.7475,
making the canvas 2.99 units wide. Vertical scale and gameplay remain unchanged.

The approved `sweep-reference-v4` effect is bound to all 12 current sweep skills
through `Assets/_Project/Data/SkillEffects/Sweep_DustWave.asset`. Its 12 transparent
frames live under `Assets/_Project/Art/Effects/Skills/SweepDustWave` (448x292,
112 PPU). The origin is the caster's feet, offset 0.25 world units forward and
0.25 units downward so the fading dust stays closer to the ground.
The current `sweep-original-opening-v7` revision restores frames 1-8 directly
from the original `exec-035c4015-02ca-46a6-be76-9706e7a32bcd.png` sheet using
the original v4 extraction rectangles and nearest-neighbor export. Their RGBA
pixels are verified equal to the original export; they are not redrawn or
realigned. Frames 9-12 retain the flattening and settling edits from v6.
The `sweep-color-matched-v9` update replaces only frames 9-12 with a pale
ivory and muted taupe recolor made using built-in image generation. Frames
1-8 are kept unchanged. Runtime frame dimensions, GUIDs and timing remain
unchanged; the review sheet retains 256-pixel horizontal spacing.
The `sweep-sparse-ending-v11` revision changes only frames 9-12 into separated
wisps and drifting dust fragments. Their alpha-weighted filled area is reduced
by approximately 43%, 68%, 62% and 56% relative to v9. Frames 1-8 and sprite
metadata are unchanged. The review sheet keeps v10's 384-pixel horizontal gaps.
The `sweep-original-spacing-v8` review sheet uses 256-pixel horizontal gaps
and 64-pixel vertical gaps, preserving all 12 v7 frames pixel-for-pixel;
its JSON manifest records explicit frame rectangles. Runtime sprites retain
their existing GUIDs and 448x292 canvases. Pixel verification is saved with the
local preview as `verification.json`.
Playback shares the character motion clock and ends before recovery. Existing
motion timing, recovery, damage and cooldowns are unchanged. Other skill families
are not changed by this import.

Sweep visibility starts at 28% of playback, after the left-side windup. The
remaining effect frames fit into the rest of the action, so no effect persists
into recovery. `SkillEffectData.startProgress` defaults to zero for other effects.

Imported on 2026-09-29. Runtime artwork is separate from skill effect artwork.

| Family | Approved preview | Playback entries | Unique poses |
| --- | --- | --- | --- |
| Sweep | sweep-12-aligned-preview.gif | 12 | 12 |
| Wipe | wipe-overhead-fast-preview.gif | 14 | 12 |
| Spray | spray-more-frames-v2.gif | 13 | 10 |

Character poses live in `Assets/_Project/Resources/Characters/FormalCleaner/skills`.
They use 640x512 transparent canvases, 224 pixels per unit and a shared foot
anchor at (320,430), preserving the walking character's world foot baseline.
The approved sweep trails remain part of the character poses.

On 2026-10-02 Wipe was changed to a broad overhead rag attack after approval
of the preparation pose. The approved preparation PNG is preserved as pose 0.
Six additional in-between poses expand the sequence to 14 playback entries:
pose indices 5,4,6,7,0,1,8,9,2,3,10,4,11,5. The original six poses are preserved.
The added poses connect the raise, shoulder-height swing, downward arc and recovery.
The descending swing now takes 0.08 seconds instead of 0.16 seconds. The overhead
anticipation holds 0.08 seconds longer to preserve the gameplay impact timing.
The 1.18-second authored timeline reaches the strike at 0.59 seconds, matching
the gameplay midpoint after proportional playback scaling. All seven Wipe
variants use this motion with the descending pale-water effect described above.
Source, prompts, packaging script and GIF are in the workspace's
`../output/cleaner-motions/wipe-overhead-v2` directory.

All 26 current catalog skills share their category's approved motion.
Cooldown, damage and target count remain unchanged. Playback lasts at least
115% of the approved motion duration (or the authored actionDuration when longer).
Damage occurs at the playback midpoint. A 0.25-second idle recovery blocks the
next action after playback finishes. Cancellation, defeat or disable clear
the current animation. Basic attack remains unanimated.

`Tools/Art/import_approved_skill_frames.cjs` packs the approved local review
PNGs using Sharp (`NODE_PATH` may be used to locate it). Drafts are deliberately
ignored under `청소부_애니메이션_참고자료/임시/`; committed runtime frames do not
depend on those drafts at build time. The importer removes the review matte,
normalizes canvas placement, writes deterministic GUIDs, and binds skill data.
For Wipe it copies the prepared transparent canvases directly. Use `--wipe-only`
to reimport just the overhead motion and Wipe motion bindings. Existing effect
bindings are preserved by both import modes.

Validation: run `RevisedSkillsValidation.Run` in an isolated Unity batch project.
It checks combat behavior, imported references, playback, impact count,
cancellation, locomotion and renders `Logs/ApprovedSkills.png`.
