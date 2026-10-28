---
name: rcg-player-motion
description: Create and review RCG player character poses and animations from natural-language action descriptions using the frozen current idle identity and exact idle palette. Use for player idle, movement, attacks, skills and defeat artwork; excludes monsters, pets, UI and equipment icons.
---

# RCG player character production

The user chose the **currently used idle alone** as the canonical appearance and palette on 2026-10-28. Read [reference/idle-v1/profile.json](reference/idle-v1/profile.json) and inspect [reference/idle-v1/idle.png](reference/idle-v1/idle.png) before making a player motion. The runtime selects `FormalCleaner/walk/frame_000.png` for idle, not the obsolete `Cleaner/east.png`.

Run `pipeline.py check-reference` first. It detects stale runtime source, changed import geometry, a changed idle selector, and changed palette. Never silently derive a new style from a later generation. `reference/idle-v1` is frozen. A deliberate reference change needs a new version rather than replacing v1.

## Read when relevant

- [../../../Docs/Design/PLAYER_CHARACTER_PIPELINE.md](../../../Docs/Design/PLAYER_CHARACTER_PIPELINE.md): operating commands, defaults, output meaning and backend availability.
- [reference/idle-v1/materials.json](reference/idle-v1/materials.json): existing authored material samples filtered to colors actually present in this idle. Interior samples are not complete masks and do not prove anatomical/material correctness.
- [../../../Docs/Design/CHARACTER_ANIMATION_REVIEW_STANDARD.md](../../../Docs/Design/CHARACTER_ANIMATION_REVIEW_STANDARD.md): existing visual and game integration review requirements. This user's newer idle-only reference overrides the older walk/run union as the palette authority.
- [../../../Docs/Design/FormalCleanerReference/arm-width-reference.json](../../../Docs/Design/FormalCleanerReference/arm-width-reference.json): supplemental anatomy measurements, not an alternative appearance or palette authority.

## Convert an action description into a motion

1. Infer the action, facing, tool, contact beats, anticipation, motion path, follow-through and recovery from the user's description. Use the idle's right-facing view and default 12 frames unless the request or an existing motion's timing requires otherwise. For a replacement, inspect current animation timing rather than imposing the new-job 1.2-second draft assumption. Record assumptions in the brief and proceed when they are routine.
2. Create a versioned work area with `pipeline.py new --name <motion> --action '<description>'`. Its `motion.json` and `prompt.txt` carry the fixed appearance and geometry constraints. Add the action-specific key-pose/timing plan to `brief.md` before generation. Edit durations to preserve actual contact timing. Intentional non-idle endpoints (defeat, a transition, a seamless walking loop) use `start_at_idle`/`end_at_idle: false` with an explanation in the brief.
3. **Actually use reference-conditioned generation.** Load the local idle with `view_image`. Use the available built-in image generation tool and imagegen skill, attaching the frozen local idle via `referenced_image_paths` when supported. Include palette.png and, when useful, the source-preserving reference preview. A filename in a text prompt is not an attached reference. Do not replace raster artwork with programmatically drawn generic shapes. Existing unchanged source pixels may be copied/reused for identity-preserving reconstruction.
4. Generate coherent key poses before completing intermediate frames. Keep each frame's scale, view and material shading consistent. Preserve the face, long brown hair, cream headscarf, olive blouse/skirt, apron with two pockets and X stitching, waist bow, boots and arm taper. Do not force a static torso onto actions that need body rotation or bending. Do not simulate the requested motion by simply translating one rigid full-body image.
5. Save untouched generated images in `source/`. Extract the requested frames into `raw/frame_000.png` onward. Align them on the common **640×512** combat canvas at **native 1px** density; standing foot anchor is **(320,430)** in top-left coordinates. Idle source is 256×288, placed at **(192,168)** without resizing. Do not crop/auto-fit/resize each pose independently. Distinguish motion of hair/tools from changes in body scale. Use shared integer translation for layout when appropriate and record it.
6. If generated dots are uneven, correct the grid before final palette enforcement. Sprite Fusion Pixel Snapper is an optional external backend; it is not bundled or claimed installed. Its automatic grid detection should not vary independently between frames. Fix the intended pixel size consistently across the set, then restore the common frame layout and revalidate. Never run it on already-approved native source merely to make it look different. If unavailable, use native-grid reconstruction/regeneration; report the actual method. IP-Adapter/InstantStyle is likewise an optional separately configured backend, not silently assumed present.
7. Run `pipeline.py normalize <job>`. It deterministically maps visible RGB to the **127 exact idle colors**, with no dithering, resizing or alpha changes; raw files remain intact. Optional binary native-size material masks in `material_masks/frame_000/<material-id>.png` restrict recoloring by material. Use authored masks when useful, not idle sample coordinates copied to moving limbs. Missing masks mean semantic placement is untested, never passed. Small-color palettes are not permission to lose face/eye/cloth details. No per-frame palette extraction or auto exposure.
8. Run `pipeline.py review <job>` for technical validation, transparent GIF, native-scale contact sheet with the idle, and GIF-to-PNG visible RGBA round-trip verification. Inspect both PNG and playback visually. Record findings in `brief.md`: face/head ratio; skin/hair/cloth shade roles; apron/bow/folds; arm thickness; hand/tool contact; feet; clipped or leftover pixels; continuity and flicker. A global palette pass does not establish visual consistency. Large color-projection corrections require closer visual review.
9. Show the requested motion GIF and same-scale comparison; report frame count, duration, reference version, fixes and remaining limitations. New files remain in the draft archive. Follow the user's actual integration authorization; when only a draft is requested, do not import it into Assets. Existing review standard uses `production → GIF review → corrections/approval → approved version import`. Approval of this pipeline does not approve every future motion.

## Effect and import boundaries

Character and tool colors default to the idle palette. Put genuinely new effect colors on explicit separate effect layers; do not expand the character whitelist to accommodate dust or water. New prop material colors require a documented intentional extension rather than silently borrowing unrelated walk/run colors.

For approved runtime import preserve GUIDs, exact frame order/timing, Point filtering, no compression/mipmaps, 224 PPU and the established world foot baseline (-23/48). The frozen profile records combat pivot. Artwork production does not authorize changing combat damage, hit timing, skills, movement, scenes or other characters. Check actual import code when applying a new category such as defeat, since the current importer distinguishes folder names.

## Tooling

`pipeline.py` requires Python with Pillow. Use the bundled workspace Python returned by the workspace dependency tool if system Python lacks Pillow. No network service, model download, API key or training is needed to freeze, normalize or validate. Do not claim a model has been installed, fine-tuned or tested when only using the built-in generation tool.

Commands: `freeze` (initial version only), `check-reference`, `new`, `normalize`, `validate`, `review`. Read `--help` as needed. Technical failures must be resolved before calling a result technically valid; visual quality and motion approval remain separate.
