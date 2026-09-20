# CTB Creature Bridge

## v0.7.24-alpha — global raw-assisted gait clip-entry resolver

v0.7.23 completed the full `clip_creatures_mammal` individual-clip scan: 1,314/1,314 YCDs and 4,895 clips, with zero authoritative gait `clip.DictHash` matches. Earlier global YCD scanning had already found three raw occurrences of the idle gait DictionaryId `0x322DBB3B` across the full 36,296-YCD set. v0.7.24 combines those results: it raw-prefilters every streamed YCD for all five unresolved gait DictionaryIds, loads only raw-hit YCDs, inspects every individual `Rsc8Clip.DictHash` / `NameHash`, records where raw hits live even when they are not clip fields, and hydrates exact matches only as diagnostic evidence. Production `ReadyForRsc7Bake` remains unchanged.

## v0.7.23-alpha — authoritative gait clip-entry resolver

v0.7.22 proved that the unresolved gait DictionaryIds do not match top-level/internal YCD Clips identities or YAD Anims identities. v0.7.23 scans individual RSC8 clip entries in the complete `clip_creatures_mammal` family and matches `clip.DictHash` against the authoritative gait DictionaryIds. It also compares `clip.NameHash` to the exact normal-deer motion hashes from `motions.ymt` (notably trot/canter/idle), records referenced animation hashes, and hydrates matched YCD graphs as diagnostic evidence. Production `ReadyForRsc7Bake` remains unchanged.

## v0.7.22-alpha — authoritative gait dictionary resource identity

v0.7.21 resolved the explicit fallback ClipSets for trot and canter but neither the primary nor fallback gait dictionary names mapped to physical YCDs. v0.7.22 scans the complete `clip_creatures_mammal` YCD family and the complete streamed YAD set for exact internal dictionary identities matching the unresolved gait `DictionaryIds`. A complete unique YCD or YAD match is hydrated into animation ranking as diagnostic gait evidence. The production bake gate remains unchanged.

# CodeX.Games.CreatureBridge

First implementation slice of **RAGE Creature Bridge**.

Current scope:

- Game-neutral `CreatureBundle` manifest.
- RDR2 and GTA V scanner adapters.
- Re-use of CodeX `GetDependencyList()` for direct PiecePack texture dependencies.
- Conservative archive-wide candidate discovery for YFT/YDD/YDR/YTD/YCD/YED/YLD/YBN/YPT/YMT and interaction-like assets.
- Confidence/evidence on every discovered candidate.
- Discovery validation and a text diagnostic report.

Not implemented yet:

- Metadata-reference graph traversal.
- RDR composite skeleton flattening.
- Bone-tag compatibility mapping.
- Animation retargeting.
- Material/fur translation.
- Interaction SceneGraph.
- FiveM resource generation.

## First intended test

Use an initialized `Rpf8FileManager`, load the deer seed PiecePack, then run `Rdr2CreatureScanner` with `CreatureId = "deer"`. Review `CreatureBundleReport.Build(bundle)` and promote false negatives/positives into scanner rules before beginning SkeletonComposer.

## Skeleton foundation added

- `Rdr2SkeletonAdapter` converts `Rsc8Skeleton` into game-neutral `SkeletonIR`.
- `Gta5SkeletonAdapter` converts `Rsc7Skeleton` into the same IR.
- `SkeletonCompatibilityAnalyzer` maps exact non-zero bone tags first, then exact/normalized names.
- Ambiguous normalized names are intentionally left unmatched rather than guessed.

Next: topology + rest-pose scoring for unresolved extra animal bones and RDR composite skeleton composition through `ParentBoneTag`.


## v0.7.18-alpha — logical MotionSet dictionary -> YAD resolver

After v0.7.16 exposed exact MotionSet DictionaryIds but no direct YAD file-hash match, v0.7.18 scans loaded YAD internal animation-dictionary identities (`Anims.NameHash`). It records all exact matches and hydrates only a unique, complete match. This remains a diagnostic/authority-resolution checkpoint and does not open the production RSC7 bake gate.


## v0.7.19-alpha — MotionSet DictionaryId metadata cross-reference

v0.7.18 proved that the authoritative MotionSet DictionaryIds are not streamed YAD internal NameHash identities. v0.7.19 scans all enabled RDR2 DataFiles for those exact IDs, classifies MOTION_SETS self-hits versus downstream references, and semantically decodes only hit files. Any downstream semantic entry becomes the next authoritative relationship to investigate. The production bake gate remains unchanged.


## v0.7.20-alpha — authoritative normal-deer per-motion ClipSet chains

v0.7.19 proved that the exact MotionSet DictionaryIds have no downstream enabled-DataFile references. v0.7.20 follows the concrete ClipSet fields on the verified normal-deer `motions.ymt` record instead. It groups exact per-motion ClipSet references, deep-expands their `CLIP_SETS_FILE` entries, extracts `DictionaryIds[]` / `Groups[].DictId`, resolves exact YCDs, and hydrates those YCD animation graphs. Trot `0x1244E7BC` and canter `0x2257611B` are explicit gait anchors. Diagnostic only: the production bake gate is unchanged.

## v0.7.22-alpha — authoritative gait FallbackId chains

v0.7.20 resolved 8/11 exact normal-deer per-motion ClipSets to physical YCDs and exposed the remaining high-signal gait dictionaries: `trot_slow` on ClipSet `0x1244E7BC` with `FallbackId=0x0978B445`, and `canter_slow` on `0x2257611B` with `FallbackId=0xCBC5944A`. v0.7.22 follows those explicit `fwClipSet.FallbackId` edges recursively, deep-expands exact fallback `CLIP_SETS_FILE` entries, resolves fallback dictionary YCDs, and hydrates them as fallback evidence. The production bake gate remains unchanged; a fallback YCD is not treated as proof of the primary gait dictionary.
