# Changelog

All versions are research/alpha checkpoints. **Verified** means a real local build/test result was observed. Source packages can exist before verification.

For exact pass/fail history see `docs/EXECUTION_LOG.md`.

## v0.7.4-alpha — exact TASK_LOCO movement-reference cross-link — pending validation

- Built from the real v0.7.3 semantic DataBag result.
- Extract exact `CollectionIdentifier` and paired selector/reference hashes from verified deer `Loco__MotionReference[]` semantics.
- Index exact top-level keys from `MOTION_SETS_FILE` and `CLIP_SETS_FILE`.
- Follow exact TASK_LOCO -> motion-set key matches.
- Semantic-decode matched motion-set entries.
- Intersect exact motion-set semantic hashes with exact clip-set keys.
- Semantic-decode matched `fwClipSet` entries and correlate their dictionary names to discovered target-deer locomotion YCDs.
- Add report fields for seeds, metadata indexes, cross-links, authoritative YCD matches and errors.
- Add `movement-xref-seed`, `movement-xref-index`, `movement-xref-link`, and `Movement reference xref result` diagnostics.
- Preserve existing ClipDictionaryName / MovementClipSet authority checks.
- Add a strict TASK_LOCO authority route: it may open `ReadyForRsc7Bake` only when the deterministic metadata chain resolves to the selected candidate's exact source YCD path.
- No production YCD bake is performed by this checkpoint itself.

Build kit SHA-256:

`34c26b3993ad4d207e090f83b1920ccbc9f5fcabbbaf98e5019811ff0fc464ec`

Source patch SHA-256:

`40d12b8bd0775a6fd0d8effb30ce74f220de2f137e477dd169e041adfe59f501`

Snapshot: `snapshots/v0.7.4-alpha/README.md`.

## v0.7.3-alpha — semantic DataBag child-field decode — verified preflight / partial success

- Real Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Semantic context summary: `probed=15, contexts=15, highSignal=4, semanticHighSignal=4, movementSemanticExact=NO, errors=0`.
- Semantic walker successfully exposed real `fwClipSet` children: group item keys, `DictId`, `DictionaryIds`, flags, directions, fallback IDs and streaming policy.
- Verified target-deer clip-set dictionaries including drinking idle and grazing-wander walk-enter/walk-exit entries.
- Semantic TASK_LOCO traversal exposed `deer=0x31E50E10`, `FilterSetId=creature_mammal`, and concrete `Loco__MotionReference` collection/reference hashes.
- Example exact reference pairs: `0xAA72CC3D -> 0x1EC01CE0` and `0xB791301D -> 0x2187B493`.
- Exposed motion/gait keys including `idle`, `walk`, `trot`, `canter`, and `gallop` plus walk/jog/run/sprint controller parameter groups.
- Selected animation remained `pack:/mammal_q5@deer@0_1.anim`.
- Target species remained correct; decoder remained 48/48 finite.
- `MovementClipSet=0xBB22CDED` still did not appear as an exact semantic metadata value.
- `ReadyForRsc7Bake=false` remained correctly blocked.
- Remaining issue: exact TASK_LOCO reference hashes must be cross-linked through movement metadata to the exact selected YCD.

Detailed evidence: `docs/checkpoints/V0.7.3_PREFLIGHT_RESULT.md`.

## v0.7.2-alpha — binary DataBag entry-context reconstruction — verified preflight / partial success

- Real Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Entry-context summary: `probed=15, contexts=15, highSignal=3, errors=0`.
- Recovered exact high-signal `CLIP_SETS_FILE` entries for genuine deer grazing-wander walk-enter/walk-exit YCD names at indices 1831, 1921 and 2476.
- Confirmed those entries contain `Item` objects decoded as class `fwClipSet` with nine schema entries.
- Recovered `TASK_LOCO_FILE` deer entries at indices 40 and 68.
- Confirmed `MotionTaskDataSetName=deer` hash `0x31E50E10` inside those binary loco records.
- Confirmed `FilterSetId=creature_mammal`.
- Confirmed `MotionTypes` object arrays.
- Confirmed a struct-array field typed `Loco__MotionReference`.
- Confirmed entry 68 has `FallbackName` pointing to the name/hash of entry 40, establishing a fallback/inheritance edge between two deer loco records.
- Selected animation remained `pack:/mammal_q5@deer@0_1.anim`.
- Target species remained correct; decoder remained 48/48 finite.
- `ReadyForRsc7Bake=false` remained correctly blocked.
- Remaining issue: generic reflection flattening exposes class/schema metadata before the meaningful nested `fwClipSet` and `Loco__MotionReference` children, so the exact locomotion-resource edge is still not proven.

Detailed evidence: `docs/checkpoints/V0.7.2_PREFLIGHT_RESULT.md`.

## v0.7.1-alpha — structured DEER task + binary metadata object graph — verified preflight

- Real Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Exact structured task record remained: `DEER / DEER_ON_FOOT / DeerIdles`.
- `GetFileDataBag()` successfully decoded binary `CLIP_SETS_FILE` and `TASK_LOCO_FILE` content.
- Binary result: `sources=15, roots=30, hits=15, movementExact=NO, taskChain=YES, errors=0`.
- Found real deer clip-set/YCD-like entries including grazing wander walk-enter/walk-exit dictionaries.
- Found decoded `TASK_LOCO_FILE` entries containing `deer`.
- Selected animation remained `pack:/mammal_q5@deer@0_1.anim`.
- Target species remained correct; decoder remained 48/48 finite.
- `ReadyForRsc7Bake=false` remained correctly blocked.
- Remaining issue: leaf matches do not expose full sibling entry context, and `MovementClipSet=0xBB22CDED` was still not an exact object hit.

Detailed evidence: `docs/checkpoints/V0.7.1_PREFLIGHT_RESULT.md`.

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
- Rejected the simple direct-hash-to-YCD/file hypothesis.
- Deer selection and decoder remained healthy.

## v0.6.7-alpha — target-species locomotion lock — verified

- Added hard deer/buck/doe species identity.
- Fixed v0.6.6 dog-selection bug.
- Selected `mammal_q5@deer@0_1.anim` with ~0.95349 skeleton coverage.
- Decode 48/48 finite.
- Bake remained blocked pending authoritative metadata.

## v0.6.6-alpha — broader locomotion discovery — partial success

- Added multi-YCD creature/mammal locomotion discovery and locomotion ranking.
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
