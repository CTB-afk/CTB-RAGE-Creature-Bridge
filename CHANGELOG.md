# Changelog

All versions are research/alpha checkpoints. **Verified** means a real local build/test result was observed. Source packages can exist before verification.

For exact pass/fail history see `docs/EXECUTION_LOG.md`.

## v0.7.6-alpha — second-order TASK_LOCO graph probe — pending validation

- Built from the real v0.7.5 local-selector result.
- Follow exact local TASK_LOCO selector branches one level deeper.
- Harvest descendant `Key` hashes as diagnostic `task-loco-selector-child-key` seeds.
- Harvest TASK_LOCO motion-type/gait map keys as a separate diagnostic class.
- Test derived hashes against MOTION_SETS and CLIP_SETS top-level keys.
- Search all MOTION_SETS semantic values for derived hashes.
- Search bounded target-deer CLIP_SETS semantics for derived hashes.
- Rank MOTION_SETS semantic profiles using deer/mammal/creature/gait signals and exact CLIP_SETS key intersections.
- Persist derived seeds and motion profiles in the animation report.
- Add `movement-xref-derived`, `movement-xref-derived-top`, `movement-xref-derived-semantic-hit`, and `movement-xref-motion-profile` diagnostics.
- Add summary fields `derivedSeeds`, `derivedTopMotion`, `derivedTopClip`, `derivedMotionHits`, `derivedClipHits`, and `motionProfiles`.
- All second-order results are diagnostic-only; v0.7.6 does not allow them to open `ReadyForRsc7Bake`.

Build kit SHA-256:

`f4b0ecde3c9c8087a2977cb6e3e42cd57d62d6da6f46fa805af2f76415c6d204`

Source patch SHA-256:

`54db67f9092eb92dd479a92a577df9f9acb2dc7fce36321bba5f06058aba4f8c`

Snapshot: `snapshots/v0.7.6-alpha/README.md`.

## v0.7.5-alpha — nested semantic movement-reference resolver — verified preflight / partial success

- Real Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Stable animation gate preserved: `mammal_q5@deer@0_1.anim`, target=YES, decode 48/48 finite, locomotionCandidate=YES.
- Xref summary: `seeds=24, motionKeys=754, clipKeys=11,991, semanticTargets=25, localSelectorHits=6, motionScanned=754, motionSemanticHits=0, clipScanned=78, clipSemanticHits=0, links=0, authoritativeYcd=NO, ycdMatches=0, errors=0`.
- Confirmed that several selector hashes reappear locally inside the same authoritative deer TASK_LOCO record.
- `0x1EC01CE0` reappears as local map keys.
- `0x2187B493` reappears as a controller key.
- `0x4F485502` reappears as a local normal-state hash.
- `0x86E63FC0` reappears as a nested local map key.
- Rejected the first-order external semantic-hash hypothesis: none of the verified first-order hashes or the Ped MovementClipSet target appeared in all 754 MOTION_SETS semantic entries or the 78 target-deer CLIP_SETS semantic entries.
- `ReadyForRsc7Bake=false` remains correctly blocked.

Detailed evidence: `docs/checkpoints/V0.7.5_PREFLIGHT_RESULT.md`.

## v0.7.4-alpha — first-order TASK_LOCO movement-reference cross-link — verified preflight / hypothesis rejected

- Real Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Indexed 754 MOTION_SETS keys and 11,991 CLIP_SETS keys from the real game metadata.
- Extracted 24 verified TASK_LOCO collection/selector seeds.
- Result: `links=0, authoritativeYcd=NO, ycdMatches=0, errors=0`.
- Rejected direct `TASK_LOCO hash == MOTION_SETS/CLIP_SETS top-level key` relationship.
- Preserved target deer selection and 48/48 decoder result.
- Additional local TASK_LOCO evidence motivated the v0.7.5 nested semantic probe.

Detailed evidence: `docs/checkpoints/V0.7.4_PREFLIGHT_RESULT.md`.

## v0.7.3-alpha — semantic DataBag child-field decode — verified preflight / partial success

- Real Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Semantic context summary: `probed=15, contexts=15, highSignal=4, semanticHighSignal=4, movementSemanticExact=NO, errors=0`.
- Semantic walker exposed real `fwClipSet` group item keys, DictIds and supporting fields.
- TASK_LOCO traversal exposed `deer=0x31E50E10`, `FilterSetId=creature_mammal`, concrete `Loco__MotionReference` collection/reference hashes, gait keys and controller groups.
- Example exact pairs: `0xAA72CC3D -> 0x1EC01CE0`, `0xB791301D -> 0x2187B493`.
- Selected animation remained target deer and decoder remained 48/48 finite.
- `MovementClipSet=0xBB22CDED` still did not appear as an exact semantic metadata value.
- `ReadyForRsc7Bake=false` remained correctly blocked.

Detailed evidence: `docs/checkpoints/V0.7.3_PREFLIGHT_RESULT.md`.

## v0.7.2-alpha — binary DataBag entry-context reconstruction — verified preflight / partial success

- Real Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Entry-context summary: `probed=15, contexts=15, highSignal=3, errors=0`.
- Recovered exact high-signal deer CLIP_SETS entries and real `fwClipSet` objects.
- Recovered TASK_LOCO deer entries 40 and 68 with `deer=0x31E50E10`, `FilterSetId=creature_mammal`, MotionTypes, and `Loco__MotionReference[]`.
- Confirmed entry 68 fallback to entry 40.
- Remaining issue was semantic child extraction.

Detailed evidence: `docs/checkpoints/V0.7.2_PREFLIGHT_RESULT.md`.

## v0.7.1-alpha — structured DEER task + binary metadata graph — verified preflight

- Exact structured task remained `DEER / DEER_ON_FOOT / DeerIdles`.
- `GetFileDataBag()` decoded binary CLIP_SETS and TASK_LOCO content.
- Binary result: `sources=15, roots=30, hits=15, movementExact=NO, taskChain=YES, errors=0`.
- Target deer selection and 48/48 decoder remained healthy.
- Remaining issue was incomplete parent/sibling context.

Detailed evidence: `docs/checkpoints/V0.7.1_PREFLIGHT_RESULT.md`.

## v0.7.0-alpha — decoded movement metadata graph — verified preflight / partial success

- Found exact `DEER` MotionTaskDataSet record.
- Confirmed `DEER_ON_FOOT`, `DeerIdles`, and deer fall/idle/eye/swim clip-set identifiers.
- Content result: `probed=19, loaded=4, hits=35, movementExact=NO, motionTaskExact=YES, errors=15`.
- XML materialization failed for binary YMT resources, leading to DataBag decoding in v0.7.1.

Detailed evidence: `docs/checkpoints/V0.7.0_PREFLIGHT_RESULT.md`.

## v0.6.9-alpha — movement metadata introspection — verified preflight

- Identified CLIP_SETS, MOTION_SETS, MOTION_TASK_DATA and TASK_LOCO resources.
- Confirmed `MotionTaskDataSetName=deer -> 0x31E50E10`.
- Identified useful CodeX file/DataBag/meta access APIs.
- Preserved target deer and 48/48 decode.

Detailed evidence: `docs/checkpoints/V0.6.9_PREFLIGHT_RESULT.md`.

## v0.6.8-alpha — MovementClipSet direct resolver — partial success / hypothesis rejected

- Parsed `MovementClipSet=0xBB22CDED`.
- Result: `direct=0, ycd=0, dataFileHints=0, authoritativeYcd=NO, errors=0`.
- Rejected direct physical-file/YCD hash interpretation.

## v0.6.7-alpha — target-species locomotion lock — verified

- Added hard deer/buck/doe target identity.
- Fixed v0.6.6 dog-selection bug.
- Selected `mammal_q5@deer@0_1.anim`; decode 48/48 finite.
- Bake remained blocked pending authoritative metadata.

## v0.6.6-alpha — broader locomotion discovery — partial success

- Added multi-YCD creature/mammal discovery and ranking.
- Found genuine deer YCDs.
- Incorrectly selected dog animation because skeleton coverage outweighed species identity.

## v0.6.5-alpha — compile fix — verified

- Fixed `CS1628` caused by capturing an `out` parameter inside LINQ.
- Preserved geometry and animation discovery.

## v0.6.4-alpha — compile blocker

- Local build failed with `CS1628`; fixed in v0.6.5.

## v0.6.3-alpha — animation decoder proof

- Fixed ambiguous `Math.Max(int, ushort)` compile issue.
- Decoder returned finite samples from real RDR2 animation data.

## v0.6.2-alpha — RDR animation discovery

- Enumerated YCD clips, animation dictionaries/imports, tracks, bone IDs and channel types.
- Added skeleton coverage and decoder probe.

## v0.6.0–v0.6.1 — RDR-first skeleton

- Preserved full assembled 311-bone deer skeleton.
- Produced RDR-FULL source/export mapping and measured top-4 skin influence loss.

## v0.5.8–v0.5.9 — Hybrid research path

- Tested GTA host + required RDR bones.
- Hybrid remains fallback/research only.

## v0.5.7 — first serialized GTA YDR

- Wrote first RSC7 YDR containing assembled RDR2 deer geometry.
- Candidate opened in CodeWalker.

## v0.5.4–v0.5.6 — assembled skin transfer

- Resolved composite source skeleton and transferred all nine deer meshes.

## v0.5.3 — fur auxiliary vertex data

- Preserved RDR2 `TANGENT1` auxiliary semantics.

## v0.5.2 — assembled GTAV1 layout probe

- Normalized assembled MetaPed geometry into GTA-compatible vertex layout.

## v0.4.7–v0.5.1 — MetaPed resolver

- Replaced heuristic fragment selection with logical ped/MetaPed relationship resolution.
- Resolved explicit assets/YDD ownership and required archive startup sequence.

## v0.4.6 — indexed skin semantics

- Added repeated RDR2 blend weight/index semantic sets.

## v0.4.3 — real deer weight preflight

- Proved skin-weight extraction from live RDR2 data.
- Later corrected the 25-vertex seed as helper/base fragment, not visible body.

## v0.2.x–v0.4.2 — foundation

- Archive scanning, seed selection, skeleton comparison and initial geometry/weight preflight workflow.
