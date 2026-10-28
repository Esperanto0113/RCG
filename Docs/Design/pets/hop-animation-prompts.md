# One-hop loop artwork (2026-10-15)

Generated with the built-in `image_gen` tool. Each pet's run cycle is now one gentle
hop: prepare, push off, rise, apex, descend, land, settle, return to the opening pose.
All 50 pets use this choreography. Idle and walk are unchanged; world scale remains 0.624.

Originals: `animation-hop-source/tier-0-original.png` through `tier-9-original.png`.
`Tools/Art/prepare_pet_hop_source.swift` uniformly samples each entire sheet at 3:4 using
nearest-neighbor pixels. The prepared `tier-0.png` through `tier-9.png` are then packed
into `Assets/_Project/Resources/Pets/Animation/tier-0.png` through `tier-9.png`.
There is no per-frame resizing, mesh deformation, image blending, or runtime sprite bobbing.

The packed source order is `[0,1,2,3,4,5,6,0]`: the last cell copies the first drawing
and its placement exactly, including tail and ears. Head registration removes source-cell
jitter before a single low arc `[0,2,8,12,9,3,0,0]` (source pixel density units) is baked
into the atlas. No similarity-based frame sorting. The 8-frame cycle plays in 8/15s.
One fixed pixel-density correction per pet preserves its previous average world height.

Unity validation compares first/last pixel arrays and sprite pivots/scale for all 50 pets,
checks a different airborne pose exists, and runs the 30/60/120Hz continuous playback tests.

## Final base prompt

Use case: precise-object-edit. Game asset: seamless pixel-art HOP sprite sheet.
The reference contains FIVE fixed pet designs vertically. Preserve their exact identities, colors, faces and gear: orange fox, green sponge turtle, brown recycling mole, teal vacuum dragon, cream mint rabbit. All face LEFT.
Create a transparent PNG, exactly 8 columns x 5 rows (40 complete isolated sprites), landscape 1536x960. Row order is fox, turtle, mole, dragon, rabbit. Same scale, torso volume and horizontal head position in every frame. Crisp square pixel clusters and stepped outlines. Clear transparent gutters; no background, shadows, text, grid, dust or speed streaks.
Each row is exactly ONE SMALL TWO-FOOT HOP from a crouch back to that SAME CROUCH. A single push-off, single apex, single landing. This is NOT alternating running or galloping. The legs must be newly drawn at each joint pose, never whole-image squash/stretch.
Column 1: stable shallow ready crouch, all feet at ground, hind knees slightly bent, face looking ahead.
Column 2: push-off, rear legs extending down/back, front paws beginning to fold. Head and torso stay the same shape.
Column 3: rising, both pairs of paws folding beneath the belly with visible bent elbows/knees.
Column 4: ONE apex, paws gently gathered beneath the belly, body level.
Column 5: descending, front paws begin reaching down, rear knees still bent.
Column 6: soft landing, front paws touch down, rear paws reaching the ground, body still level.
Column 7: weight settles into the shallow ready crouch, almost exactly column1.
Column 8: EXACTLY MATCH COLUMN1 — same ready crouch, face, ears, tail, body silhouette and position. This is the closing key pose for the loop, not a second hop.
Keep the shoulder/head height nearly identical within each source cell; these are joint-pose drawings, vertical hop placement will be applied when packing the game atlas. Tail and ears may follow through subtly but must also return seamlessly to column1. Modest limb changes between adjacent columns, low gentle playful hop, never a high leap. Preserve ALL accessories in every frame. Each row animates ONE character design, never an evolution progression.

## Per-tier suffix (tiers 1–9)

This is rarity tier N. Image1 is the REQUIRED character identity and equipment reference. Image2 is ONLY the completed tier-zero HOP choreography reference; transfer its ONE gentle hop cycle while keeping Image1's costumes, accessories and silhouettes in every column. Do not copy tier-zero appearance. Column8 must match Column1 exactly.

For tiers 8 and 9 also append:

The turtle MUST keep its transparent cyan bubble shield dome around its body and cargo in ALL EIGHT poses. Preserve its continuous cyan arcing rim and reflections above the head and bottles, including the airborne poses. Do not omit the shield.

Tier 0 uses `animation-references/tier-0.png`. Other tiers use their corresponding
`animation-references/tier-N.png` and `animation-hop-source/tier-0-original.png` as the gait reference.

