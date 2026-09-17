# Changelog

All versions are research/alpha checkpoints. **Verified** means a real local build/test result was observed. Source packages can exist before verification.

For exact pass/fail history see `docs/EXECUTION_LOG.md`.

## v0.7.8-alpha — global raw metadata reference scan — pending validation

- Built from the real v0.7.7 result.
- Capture all leaf fields from the exact DEER `MOTION_TASK_DATA_FILE` record.
- Resolve and capture the exact DEER `PED_TASK_DATA_FILE` record.
- Emit high-signal `motion-task-ref` and `ped-task-ref` diagnostics for network/clipset/motion/loco/wander/flee/animation/group/style references.
- Preserve the v0.7.7 semantic network probe and print every candidate file path.
- Enumerate **all enabled DataFile entries** independent of readable type/path naming.
- Raw-scan exact authoritative strings plus their Jenk hashes.
- Distinguish source/self hits from downstream hits.
- DataBag-decode only raw-hit files and report exact semantic field context.
- Bound the diagnostic scan to 24,000 candidate files, 64 MiB/file and 1.5 GiB total, with explicit truncation/error metrics.
- Keep all new evidence diagnostic-only; this checkpoint cannot open `ReadyForRsc7Bake`.

Build kit SHA-256:

`8615d1a57e9461cb86ac3727147834110cb424bf1262522687be3c0a69605e2c`

Source patch SHA-256:

`c7d6ef885416811ea6eb0d3de6a0a1e92bb33057dcf56106accb5f4a69b38295`

Snapshot: `snapshots/v0.7.8-alpha/README.md`.

## v0.7.7-alpha — motion-network resolver probe — verified preflight / partial success

- Real Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Stable gate preserved: selected `pack:/mammal_q5@deer@0_1.anim`, target=YES, decoder 48/48 finite, `ReadyForRsc7Bake=false`.
- Exact network tokens: `DeerIdles=0xC9B3D637`, `MotionSwimming_Mammal=0x7CA58009`, `DEER_ON_FOOT=0x15B7AC77`.
- Motion-network result: `tokens=4, types=4, files=15, entries=5,429, directHits=0, exactHits=0, errors=0`.
- Rejected the bounded readable DataFile type/path selection model: no exact network name/hash hit was found in those semantic entries.
- The two previous MOTION_SETS profiles that scored only on `creature` were decoded as `@creatures_reptile@snake@normal` and `@creatures_reptile_low_lod@snake@normal`; both are explicitly rejected as deer-locomotion evidence.
- The two second-order CLIP_SETS hits remain the generic `walk` state key inside unrelated human wander clip sets.
- Production RSC7 YCD bake remains blocked pending a deterministic authoritative chain.

Detailed evidence: `docs/checkpoints/V0.7.7_PREFLIGHT_RESULT.md`.

## v0.7.6-alpha — second-order TASK_LOCO graph probe — verified preflight / partial success

- Real Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Stable gate preserved: selected `pack:/mammal_q5@deer@0_1.anim`, target=YES, decoder 48/48 finite, `ReadyForRsc7Bake=false`.
- Derived 30 second-order TASK_LOCO child/motion-type keys.
- Result: `derivedTopMotion=0`, `derivedTopClip=0`, `derivedMotionHits=0`, `derivedClipHits=2`, `motionProfiles=2`, `links=0`, `authoritativeYcd=NO`, `errors=0`.
- The two derived CLIP_SETS hits were both literal `walk` hash `0x83504C9C` inside unrelated human wander clip sets.
- Rejected the second-order `gait/state hash == creature resource identifier` hypothesis.
- Only two MOTION_SETS profiles signaled `creature`; both had zero first-order hits, zero derived hits and zero clip-key intersections.
- Next step moved to authoritative motion-network names from `motiontaskdata.meta`.

Detailed evidence: `docs/checkpoints/V0.7.6_PREFLIGHT_RESULT.md`.

## v0.7.5-alpha — nested semantic movement-reference resolver — verified preflight / partial success

- Confirmed six local TASK_LOCO selector hits.
- All 754 MOTION_SETS and 78 target-deer CLIP_SETS entries had zero first-order semantic hash hits.
- Rejected first-order external semantic-hash model.
- Preserved target deer + decoder gate.

Detailed evidence: `docs/checkpoints/V0.7.5_PREFLIGHT_RESULT.md`.

## v0.7.4-alpha — first-order TASK_LOCO cross-link — verified preflight / hypothesis rejected

- Indexed 754 MOTION_SETS keys and 11,991 CLIP_SETS keys.
- Extracted 24 verified TASK_LOCO collection/selector seeds.
- `links=0, authoritativeYcd=NO, ycdMatches=0, errors=0`.
- Rejected direct top-level-key relationship.

Detailed evidence: `docs/checkpoints/V0.7.4_PREFLIGHT_RESULT.md`.

## v0.7.3-alpha — semantic DataBag child-field decode — verified preflight / partial success

- Exposed real `fwClipSet` fields and TASK_LOCO `Loco__MotionReference` hashes.
- Exposed gait keys `idle`, `walk`, `trot`, `canter`, `gallop` and controller groups.
- Bake remained blocked.

Detailed evidence: `docs/checkpoints/V0.7.3_PREFLIGHT_RESULT.md`.

## v0.7.2-alpha — DataBag entry reconstruction — verified preflight / partial success

- Recovered real deer `fwClipSet` entries and TASK_LOCO entries 40/68.
- Confirmed `deer=0x31E50E10`, `FilterSetId=creature_mammal`, `MotionTypes`, `Loco__MotionReference[]`, and fallback 68 -> 40.

Detailed evidence: `docs/checkpoints/V0.7.2_PREFLIGHT_RESULT.md`.

## v0.7.1-alpha — binary movement metadata — verified preflight

- `GetFileDataBag()` decoded binary CLIP_SETS/TASK_LOCO resources.
- Preserved exact `DEER / DEER_ON_FOOT / DeerIdles` task chain.

Detailed evidence: `docs/checkpoints/V0.7.1_PREFLIGHT_RESULT.md`.

## v0.7.0-alpha — movement metadata content graph — verified preflight / partial success

- Found exact DEER motion-task record.
- Confirmed `DEER_ON_FOOT`, `DeerIdles`, and deer fall/idle/eye/swim clip-set identifiers.
- Binary YMTs required DataBag rather than XML.

Detailed evidence: `docs/checkpoints/V0.7.0_PREFLIGHT_RESULT.md`.

## v0.6.9-alpha — metadata container introspection — verified preflight

- Identified CLIP_SETS, MOTION_SETS, MOTION_TASK_DATA and TASK_LOCO resources and CodeX access APIs.

Detailed evidence: `docs/checkpoints/V0.6.9_PREFLIGHT_RESULT.md`.

## v0.6.8-alpha — MovementClipSet direct resolver — partial success / hypothesis rejected

- Parsed `0xBB22CDED`; direct/YCD/DataFile matches remained zero.

## v0.6.7-alpha — target-species locomotion lock — verified

- Fixed v0.6.6 dog-selection bug.
- Selected `mammal_q5@deer@0_1.anim`; decode 48/48 finite.

## v0.6.6-alpha — broader locomotion discovery — partial success

- Found real deer YCDs but ranking incorrectly selected dog animation.

## v0.6.5-alpha — compile fix — verified

- Fixed `CS1628` and preserved geometry/animation discovery.

## v0.6.4-alpha — compile blocker

- Local build failed with `CS1628`; fixed in v0.6.5.

## v0.6.3-alpha — animation decoder proof

- Fixed ambiguous `Math.Max`; real RSC8 animation samples decoded finite.

## v0.6.2-alpha — RDR animation discovery

- Enumerated YCD clips/dictionaries/imports, tracks, bone IDs and channel types.

## v0.6.0–v0.6.1 — RDR-first skeleton

- Preserved full assembled 311-bone deer skeleton and measured top-4 skin influence loss.

## v0.5.8–v0.5.9 — Hybrid research path

- Tested GTA host + required RDR bones; Hybrid remains research-only.

## v0.5.7 — first serialized GTA YDR

- Wrote first RSC7 YDR containing assembled RDR2 deer geometry; opened in CodeWalker.

## v0.5.4–v0.5.6 — assembled skin transfer

- Resolved composite source skeleton and transferred all nine deer meshes.

## v0.5.3 — fur auxiliary vertex data

- Preserved RDR2 `TANGENT1` auxiliary semantics.

## v0.5.2 — assembled GTAV1 layout probe

- Normalized assembled MetaPed geometry to GTA-compatible vertex layout.

## v0.4.7–v0.5.1 — MetaPed resolver

- Replaced heuristic fragment selection with logical ped/MetaPed relationship resolution.

## v0.4.6 — indexed skin semantics

- Added repeated RDR2 blend weight/index semantic sets.

## v0.4.3 — real deer weight preflight

- Proved live RDR2 skin-weight extraction; later identified the 25-vertex seed as helper/base fragment rather than visible body.

## v0.2.x–v0.4.2 — foundation

- Archive scanning, seed selection, skeleton comparison and initial geometry/weight preflight workflow.
