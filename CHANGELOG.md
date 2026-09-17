# Changelog

All versions are research/alpha checkpoints. **Verified** means a real local build/test result was observed. Source packages can exist before verification.

For exact pass/fail history see `docs/EXECUTION_LOG.md`.

## v0.7.1-alpha — structured DEER task + binary metadata object graph — pending validation

- Built from the real v0.7.0 result.
- Promote the exact `MotionTaskDataSetName=DEER` record to a structured report.
- Capture `DEER_ON_FOOT`, `DeerIdles`, deer fall/idle/eye/swim clip-set references and turn rates.
- Probe binary `CLIP_SETS_FILE`, `MOTION_SETS_FILE`, `TASK_LOCO_FILE`, and `ANIMAL_TUNING_FILE` through CodeX `GetFileDataBag()`.
- Probe the same resources through `Rpf8FileManager.AnalyzeFile()` using reflection.
- Walk decoded object graphs for `0xBB22CDED`, `DEER_ON_FOOT`, `DeerIdles`, and exact deer clip-set identifiers.
- Record CLR type, object path, source method and matched value.
- Preserve RDR-FULL 311-bone geometry/species/decode logic.
- Keep production RSC7 YCD bake blocked until a deterministic resource edge is proven.

Build kit SHA-256:

`c1ad5daad891d18a77202acb11eb95401f31f1f7c751eeebaa0fc8d4c5aac805`

## v0.7.0-alpha — decoded movement metadata content graph — verified preflight / partial success

- Real Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- `MOTION_TASK_DATA_FILE` materialized as `CMotionTaskDataManager`.
- Exact `Name=DEER` record found.
- Confirmed `onFoot.Type=DEER_ON_FOOT`.
- Confirmed `QuadIdleNetworkName=DeerIdles`.
- Confirmed deer fall/idle/eye/swim clip-set identifiers.
- Content probe: `probed=19, loaded=4, hits=35, movementExact=NO, motionTaskExact=YES, errors=15`.
- Direct XML materialization failed for binary `clip_sets.ymt`, `motion_sets.ymt`, and several `TASK_LOCO_FILE` YMTs.
- Selected deer animation remained `pack:/mammal_q5@deer@0_1.anim`.
- Target species remained correct; decoder remained 48/48 finite.
- `ReadyForRsc7Bake=false` remained correctly blocked.

Detailed evidence: `docs/checkpoints/V0.7.0_PREFLIGHT_RESULT.md`.

## v0.6.9-alpha — movement metadata / clip-set introspection — verified preflight

- Identified effective `CLIP_SETS_FILE`, `MOTION_SETS_FILE`, `MOTION_TASK_DATA_FILE`, and `TASK_LOCO_FILE` resources.
- Confirmed `MotionTaskDataSetName=deer -> 0x31E50E10`.
- Confirmed useful CodeX file/data/meta access methods.
- Preserved deer target selection and 48/48 decode.
- Bake remained blocked pending metadata-content traversal.

Detailed evidence: `docs/checkpoints/V0.6.9_PREFLIGHT_RESULT.md`.

## v0.6.8-alpha — MovementClipSet reference probe — partial success

- Parsed `MovementClipSet=0xBB22CDED`.
- Real result: `direct=0, ycd=0, dataFileHints=0, authoritativeYcd=NO, errors=0`.
- Rejected the simple direct hash-to-YCD/file hypothesis.
- Deer selection and decoder remained healthy.

## v0.6.7-alpha — target-species locomotion lock — verified

- Added hard deer/buck/doe species identity.
- Fixed v0.6.6 dog-selection bug.
- Selected `mammal_q5@deer@0_1.anim` with ~0.95349 skeleton coverage.
- Decode 48/48 finite.
- Bake remained blocked pending authoritative metadata.

## v0.6.6-alpha — broader locomotion discovery — partial success

- Added multi-YCD creature/mammal discovery and locomotion ranking.
- Found genuine deer YCDs.
- Incorrectly selected dog animation because skeleton coverage outweighed species identity.
- Decoder still proved healthy.

## v0.6.5-alpha — compile fix — verified

- Fixed `CS1628` caused by capturing an `out` parameter inside LINQ.
- Preserved animation discovery/decode behavior.

## v0.6.4-alpha — compile blocker

- Introduced authoritative hash/fallback handling.
- Local build failed with `CS1628`; superseded by v0.6.5.

## v0.6.3-alpha — animation decoder proof

- Fixed ambiguous `Math.Max(int, ushort)` compile issue.
- Decoder returned finite samples from real RDR2 animation data.
- Established that decode success does not prove correct motion class.

## v0.6.2-alpha — RDR animation discovery

- Enumerated YCD clips, embedded dictionaries/imported YADs, tracks, bone IDs and channel types.
- Added skeleton-tag coverage and decoder probe.

## v0.6.0–v0.6.1 — RDR-first skeleton

- Preserved full assembled 311-bone deer skeleton.
- Produced RDR-FULL source/export mapping.
- Recorded top-4 influence quality loss.

## v0.5.8–v0.5.9 — Hybrid research path

- Tested GTA host + required RDR bones.
- Kept Hybrid as fallback/research only.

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
- Later corrected the 25-vertex seed as a helper/base fragment, not the visible body.

## v0.2.x–v0.4.2 — foundation

- Archive scanning, seed selection, skeleton comparison, and initial geometry/weight preflight workflow.
