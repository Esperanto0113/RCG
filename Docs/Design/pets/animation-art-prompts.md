# Pet frame animation artwork

Current run motion is the one-hop loop in `hop-animation-prompts.md` (2026-10-15).
The run ordering and added-lift notes below describe the earlier version. They are
retained as source history; the current packer preserves hop order and copies the
first drawing into the closing cell exactly.

Current playback tuning: run cycle 8/15s, with uniform 15fps cadence at 30/60/120Hz.
The intermediate tuning was 0.56s (originally 0.4s). Ground lifts
`[2, 0, 0, 0, 1, 2, 3, 1]` source-pixel units (previously `[10, 0, 0, 0, 3, 10, 14, 5]`).
The authored limb drawings, walk/idle motion and 0.624 world scale are retained.

Loop continuity correction: `index_pet_animation_atlases.py` registers each run pose horizontally
against the face region, preserving the average follow distance and fixed foot baseline. It then
orders the eight intact drawings by minimizing the largest transition plus total low-frequency
silhouette/color difference, including the last-to-first transition. No drawings are interpolated
or deformed. Rebuild diagnostics (source order, pixel offsets, before/after transition scores) are
written to `output/validation/pets/run-loop-report.json`. Runtime playback caps a hitch to one pose
and does not accumulate a catch-up backlog. Continuous playback tests cover six full loops each
at 30, 60 and 120Hz, plus hitches at every position including the seam.

Generated using the built-in `image_gen` tool. The source catalogue is unchanged.
Reference images are exact per-tier crops from `evolution-sheet.png`, stored in `animation-references/`.
Ten separate calls use the following prompt, with `tier-0.png` through `tier-9.png` as the respective reference.
Final atlases: `Assets/_Project/Resources/Pets/Animation/tier-0.png` through `tier-9.png`.
The original version used four idle, four walk and four run poses. The dynamic movement revision below replaces walk/run with eight poses each.
Generated source atlases are retained in `animation-source/`. `Tools/Art/index_pet_animation_atlases.py` identifies individual characters and their detached decorations from alpha components. `Tools/Art/pack_pet_animation_atlases.swift` copies those pixels into padded 192×192 cells without resizing, stretching or redrawing them. This avoids cutting tails or including neighboring sprites where source spacing is irregular. Near-transparent matte noise is excluded; retained pixels keep their source color and alpha. Runtime `layout.json` provides the fixed foot pivots and shared scale.

Rebuild from the repository root (Python requires Pillow and numpy; the packer requires macOS AppKit):

```sh
swift Tools/Art/prepare_pet_movement_source.swift
swift Tools/Art/prepare_pet_hop_source.swift
python3 Tools/Art/index_pet_animation_atlases.py
swift Tools/Art/pack_pet_animation_atlases.swift
```

## Final prompt

Create a pixel-art sprite animation atlas for a Unity game. The reference strip contains exactly FIVE characters, stacked vertically. Each of these is ONE FIXED character design. Reproduce those exact five designs, their clothing, headgear, tails, bottles and equipment. Equipment never changes between frames. Do not invent evolutionary variations.

Transparent PNG, wide 3072x1280, EXACT 12 equal columns x 5 equal rows. No labels, lines, shadows or background. All characters face LEFT. Keep silhouettes wholly inside cells with generous margin. Row1 fox, row2 turtle, row3 mole, row4 dragon, row5 rabbit spirit, matching the reference order.
Every cell is a NEW HAND-PIXELLED POSE of that same row's character. Draw crisp visible square pixel clusters at 64x64 native resolution, with stepped outlines, not painted or shaded smoothly.
Columns1-4: idle (eyes open; tail/ear relaxed shift; blink eyes closed; eyes open).
Columns5-8: four-frame WALK, feet visibly alternate front/back, with knees bending during passing poses and one foot planted; keep torso stable.
Columns9-12: four-frame RUN, spread legs in flight, front feet touchdown with rear feet tucked, gathered push-off, tucked airborne.
Keep head size, body volume, accessories identical across each row. Move joints by DRAWING NEW LIMB SHAPES, never rubber deformation or resizing. A complete loop with distinct leg silhouettes, not twelve still poses. Equal cell centers; common ground line at82% of cell height for idle/walk. Run flight frames lift paws a little. EXACTLY 60 sprites.

## Dynamic movement revision (2026-10-14)

Built-in `image_gen`, ten identity-reference calls (one per tier). Generated sources are in
`animation-movement-source/tier-0..9.png`. Only the walk/run poses are replaced; the original
four idle poses are copied unchanged from `animation-source`. The packer copies original pixels,
without stretching, into 20 × 5 cells (3840 × 960): idle 4, walk 8, run 8. Movement sheets have
one fixed pixel-density correction per pet, shared across both gaits. Airborne run poses are
placed above the common foot anchor. All world companions use 0.624 scale, 80% of the previous 0.78.

### Movement prompt

Use case: precise-object-edit. Asset: hand-pixelled Unity movement sprite atlas.
Reference image: identity reference only, five fixed pet designs vertically: orange duster fox, sponge-shell green turtle, brown recycling mole, teal vacuum dragon, cream mint soap rabbit. Preserve precisely these species, colors, faces and accessories.
Create NEW vigorously animated poses, all facing LEFT. Genuine transparent alpha background. Exactly 8 columns and 10 rows, 80 isolated full-body sprites, square equal cells, overall portrait 1536x1920. No labels, lines, shadows, dust, speed streaks or detached effects. Pixel-art stepped outlines and solid pixel clusters. Fit every silhouette fully within its cell; leave empty margins.
Rows 1-5 = WALK for fox/turtle/mole/dragon/rabbit. Rows 6-10 = RUN in the same species order.
Every row is an 8-frame loop. DO NOT draw eight near-identical standing mascots. Legs MUST extend well outside the belly silhouette, alternate front and back, show dark far-side limbs clearly. New articulated limb drawings, preserve head size, body volume and equipment.
WALK columns: (1) left forepaw reaches far forward, rear paw pushes back; (2) weight settles onto front paw, opposite hind leg lifts; (3) opposite forepaw swings beneath belly with bent elbow; (4) opposite forepaw swings forward, rear foot pushes; (5) reversed-leg contact; (6) reversed-leg weight-down; (7) reversed passing; (8) reversed up. Tails swing with clear follow-through, rabbit ears lag one pose, turtle feet take broad alternating strides, mole claws step decisively.
RUN columns: (1) fully extended flight, forelegs reaching LEFT and hindlegs kicked RIGHT; (2) front paws land, elbows bent, hindlegs still back; (3) body passes over forefeet, rear legs swing beneath belly; (4) tightly gathered crouch before push-off; (5) rear feet push off hard, forefeet reach ahead; (6) upward flight, forelegs folded and rear legs trail; (7) extended leap at apex, feet visibly off the ground; (8) forward reach to next landing. A low forward lean, stronger than walk, large clear leg silhouettes; fox bounds, turtle scampers, mole sprints, dragon gallops, rabbit hops. All movement shown through newly drawn poses, no whole-image stretching. Same character size throughout. Nominal planted foot baseline 84% of each cell, airborne frames visibly above it.

Per-call suffix: The reference is rarity tier N. Exactly preserve its costume and equipment,
this is not a progression sheet. Keep generous gaps between columns, no overlapping sprites.

### Tier 8 correction prompt (selected final)

The first tier-8 generation mixed species and omitted rows; it was discarded. The replacement uses:

Create a TRANSPARENT pixel-art 8-column x TEN-row (10-row) animation sheet for the exact FIVE pets in this reference. Exactly EIGHTY sprites. Portrait 1536x1920. Keep EACH pet's entire appearance identical to its reference: head, costume, equipment and tails; only animate articulated joints. Every character faces LEFT. Crisp stepped pixel outlines, no ground shadow, no labels, no grid, NO effects, NO overlapping sprites. Generous transparent margins.
This is the mandatory TEN-row order, do not skip or combine rows:
ROW 1 orange fox WALK; ROW 2 green sponge turtle WALK; ROW 3 brown recycling mole WALK; ROW 4 teal vacuum dragon WALK; ROW 5 white mint rabbit WALK;
ROW 6 orange fox RUN; ROW 7 green sponge turtle RUN; ROW 8 brown recycling mole RUN; ROW 9 teal vacuum dragon RUN; ROW 10 white mint rabbit RUN.
Eight frames for WALK: left contact, down, passing, up, right contact, down, passing, up. BIG obvious alternating strides, far-side paws visible, knees bent while passing, planted paw pushes backward, ears/tail lag behind. Each frame has a distinct leg silhouette.
Eight frames for RUN: stretched flying bound with paws spread; front landing; weight-down with hindlegs passing under belly; gathered crouch; hindleg push-off; rising flight; extended flight apex; descending reach. Strong forward lean, rear legs kicked backward, obvious leaping poses. A rabbit HOPS and folds its hindlegs; the fox gallops; turtle scampers; mole sprints; dragon bounds. Maintain identical anatomy, body volume, face and equipment through the loop. Newly DRAW every pose; no repetitive standing images or rubber stretching. Feet baseline 84% per cell; flight poses hover over it.
The fifth row and tenth row MUST be the white rabbit. The third row and eighth row MUST be the brown mole. EXACTLY TEN rows, EIGHT columns.

### Highest-tier shield turtle correction (selected final)

The ten-species-row sheet omitted this turtle's bubble dome. Its 16 movement poses are replaced
by `sponge-9-original.png`, generated separately with the prompt below. Run
`swift Tools/Art/prepare_pet_movement_source.swift` before indexing: it performs one uniform
2:1 nearest-neighbor conversion to `sponge-9.png` so this higher-resolution source fits the same
192px padded cells. The packer otherwise copies pixels directly. The four idle poses remain unchanged.

Create a genuine transparent pixel-art movement sheet of ONLY THE SECOND CHARACTER in this reference strip: the green turtle carrying a golden sponge, green cleaning packs and bottles, ENTIRELY enclosed by its large translucent blue dome bubble shield. Keep that bubble dome in EVERY pose; the domed cyan rim extends from near the front foot OVER all cargo down behind the rear foot, with white reflections and blue translucent interior. Do not omit the bubble. This is the highest-tier turtle, exactly preserve its gear, shield and face.
Exactly 4 columns x 4 rows, sixteen isolated complete turtles, square equal cells, square image 1024x1024. Facing LEFT. Transparent between sprites, no text, no ground shadow or extra effects, generous margins. Crisp pixel clusters with stepped outlines. Every cell same scale.
Reading order row-major: cells 1-8 are an 8-frame WALK: extended front-left contact, weight down, bent passing leg, lifted step, reversed contact, reversed down, reversed passing, reversed up. Feet clearly extend from the shell and alternate; shield tracks rigidly with the shell.
Cells 9-16 an 8-frame RUN: stretched low flying scamp, forefoot landing, weight passes forward, tucked crouch, rear-feet push-off, rising flight, extended airborne stride, reach to next landing. Much wider leg movements than walk, firm push, lively cute scurrying. Draw new limb poses, no resize/deformation. Feet baseline 84% of each cell; airborne paws above baseline. ALL sixteen poses retain the SAME LARGE CLEAR BLUE DOME SHIELD. Only turtle sprites, none of the other four animals.
