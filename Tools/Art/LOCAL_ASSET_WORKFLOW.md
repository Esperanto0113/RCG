# Local Animation Archive

Approved editable animation copies belong in
`청소부_애니메이션_참고자료/확정/모션/<name>` or
`청소부_애니메이션_참고자료/확정/이펙트/<name>`.
This archive and pending drafts in `청소부_애니메이션_참고자료/임시`
are ignored by Git. Runtime assets under `Assets` remain shared with the game.

Run `NODE_PATH=<directory containing sharp> node Tools/Art/archive_approved_animation_assets.cjs`
to refresh approved local copies from current runtime frames and settings.
Ruby's standard YAML reader resolves Unity asset playback data. Copies include
individual transparent PNGs, metadata, a spaced sheet, a GIF and a JSON manifest.

Keep pending work in `임시` until the user reviews it. Delete rejected or
superseded drafts promptly after confirming they are not runtime dependencies
and that any adopted material is preserved in `확정`. Do not automatically
delete unreviewed drafts or unrelated user reference artwork. On approval,
archive the adopted files; only import into the game when requested. Preserve
source artwork needed to modify adopted work, not just flattened GIF previews.

After refreshing the archive, run `node Tools/Art/write_animation_retarget_contracts.cjs`
to refresh machine-readable motion/effect contracts and per-frame guides.
When producing a new appearance, read the archive's retargeting rules and
canonical frames first. Preserve the choreography and reuse existing effects;
do not redraw effects or overwrite the canonical appearance for a reskin.
