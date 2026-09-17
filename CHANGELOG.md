# Changelog

All versions are research/alpha checkpoints. **Verified** means a real build/test result was observed from the owner's local environment; source packages can exist before verification.

For the full project history see `docs/RESEARCH_LOG.md`. For the complete implementation plan see `docs/PROJECT_MASTER_PLAN.md`. For exact pass/fail attempts see `docs/EXECUTION_LOG.md`.

## v0.7.0-alpha — decoded movement metadata content graph — pending validation

- Start from the real v0.6.9 metadata-container discovery.
- Load effective registered movement resources through CodeX `Rpf8FileManager.GetFileXml(path)`.
- Fall back to `GetFileUTF8Text(path)` when XML materialization fails.
- Focus on `CLIP_SETS_FILE`, `MOTION_SETS_FILE`, `MOTION_TASK_DATA_FILE`, `TASK_LOCO_FILE`, `ANIMAL_TUNING_FILE`, `DEFAULT_TASK_DATA_FILE`, `PED_TASK_DATA_FILE`, and `STRAFE_ANIMATION_FILE`.
- Search the raw collision label plus hex/bare-hex/decimal forms of `MovementClipSet=0xBB22CDED`.
- Search `MotionTaskDataSetName=deer` and `0x31E50E10`.
- Capture deer/buck/doe/animal/mammal context and already-discovered target deer YCD/dictionary references.
- Record bounded XML node path and parent context for meaningful metadata hits.
- Add report fields for XML files probed/loaded/errors and exact movement/motion-task metadata hit gates.
- Preserve the verified target-species selection, RSC8 decoder and 311-bone RDR-FULL path.
- Keep production RSC7 YCD bake intentionally blocked until a deterministic metadata edge is proven.

Build kit SHA-256:

`90d4119b0ec64afe162a7c88364a7a9b9aa228d65feb0437d22e34208cb8b31b`

## v0.6.9-alpha — movement metadata / clip-set introspection — verified preflight

- Real Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Introspection found `enabledTypes=256`, `interestingTypes=12`.
- `MotionTaskDataSetName=deer` hashes to `0x31E50E10`.
- Confirmed effective registered metadata resources:
  - `CLIP_SETS_FILE -> update_4.rpf\x64\data\anim\clip_sets\clip_sets.ymt` (`0x810F5B8F`)
  - `MOTION_SETS_FILE -> update_4.rpf\x64\data\anim\motion_sets\motion_sets.ymt` (`0x87C70155`)
  - `MOTION_TASK_DATA_FILE -> update_1.rpf\common\data\motiontaskdata.meta` (`0x41D02A30`)
  - `TASK_LOCO_FILE -> update_4.rpf\x64\data\loco\collections\archetypes\animal.ymt` (`0xD12B643B`)
- No dedicated movement/clip-set parser CLR type was surfaced by name.
- Confirmed useful public CodeX APIs: `GetFileData`, `GetFileUTF8Text`, `GetFileXml`, and generic `LoadMetaNode<T>`.
- Selected deer animation stayed `pack:/mammal_q5@deer@0_1.anim`.
- Target species stayed correct and decoder stayed 48/48 finite.
- `ReadyForRsc7Bake = false` remained correctly blocked.

Conclusion: the correct next path is decoded metadata-content traversal, not another direct hash guess.

Detailed evidence: `docs/checkpoints/V0.6.9_PREFLIGHT_RESULT.md`.

## v0.6.8-alpha — MovementClipSet reference probe — real preflight completed / partial success

- Started from the successful v0.6.7 target-species gate.
- Parsed `MovementClipSet = NbzbDDA_0xBB22CDED` as `0xBB22CDED`.
- Probed exact archive `FileHash`, stream entries, target-deer YCD internal public hash members and bounded `EnabledDataFiles` hash ownership.
- Real result:
  - `direct=0`
  - `ycd=0`
  - `dataFileHints=0`
  - `authoritativeYcd=NO`
  - `errors=0`
- Selected deer animation remained `pack:/mammal_q5@deer@0_1.anim`.
- Target species remained correct.
- Decoder remained 48/48 finite.
- `ReadyForRsc7Bake = false` remained correctly blocked.

Conclusion: the simple direct-hash model is rejected. The next target is the actual movement/clip-set metadata container and parser, using both `MovementClipSet` and `MotionTaskDataSetName=deer` as anchors.

Detailed evidence: `docs/checkpoints/V0.6.8_PREFLIGHT_RESULT.md`.

## v0.6.7-alpha — target-species locomotion lock — verified preflight

- Created after the real v0.6.6 deer preflight exposed a wrong-animal selection bug.
- Added `TargetAnimalMatch` to animation candidates.
- Added target-species preference for `deer/buck/doe`.
- Prioritized target-species YCDs before generic mammal/dog/badger sources.
- Required target-species identity for the selected locomotion candidate and `LocomotionCandidateReady`.
- Kept non-target animal clips diagnostic only.
- Preserved production bake block until authoritative locomotion metadata is resolved.

### Real preflight result

- `WEIGHT PREFLIGHT SUCCESS`.
- Top locomotion YCDs reported `target=YES` for deer sources.
- Selected: `pack:/mammal_q5@deer@0_1.anim`.
- Source: `amb_creature_mammal@world_deer_tree_rub@walk_exit.ycd`.
- score: 998.
- 43 unique bone IDs / 41 matched / 2 missing.
- skeleton coverage: ~0.95349.
- decoder: 48/48 finite.
- `TargetAnimalMatch = true`.
- `LocomotionCandidateReady = true`.
- `ReadyForRsc7Bake = false` because authoritative movement metadata remained unresolved.

Conclusion: v0.6.7 fixed the wrong-species selection bug.

## v0.6.6-alpha — locomotion discovery — partial success / preflight completed

- Continued from v0.6.5 hash/CS1628 fixes.
- Treated `ClipDictionaryName` as one reference source, not proof of locomotion.
- Added bounded multi-YCD creature/mammal discovery.
- Added deer/buck/doe aliases and locomotion keyword scoring.
- Rejected pickup/carry/skinning/carcass/cougar-prey/eat interaction contexts strongly.
- Included dictionary context and full-skeleton coverage in animation ranking.
- Penalized root-only helper animations.
- Captured additional CPedModelInfo motion/loco metadata.
- Split decoder / locomotion-candidate / RSC7-bake readiness gates.
- Preserved the 311-bone RDR-FULL geometry path.

### Real preflight result

- `WEIGHT PREFLIGHT SUCCESS`.
- RDR-FULL stayed 311 bones / 9,052 vertices / semanticCollapse=0.
- Locomotion search ranked 160 YCDs, loaded 62, detailed 60, scanErrors=0.
- Genuine deer YCDs were discovered.
- Final ranking incorrectly selected `pack:/mammal_q3@dog@0_1.anim` because skeleton coverage outweighed species identity.
- Dog candidate decoded 48/48 finite samples.
- `ReadyForRsc7Bake` correctly remained `NO`.
- Captured `MovementClipSet = NbzbDDA_0xBB22CDED` and `MotionTaskDataSetName = deer`.

## v0.6.5-alpha — verified

- Fixed CS1628 caused by capturing an `out` parameter inside LINQ.
- Preserved exact/fallback animation hash-resolution logic.
- Verified local build/preflight progressed past v0.6.4.
- Remaining issue: fallback sources can be decodable but belong to synchronized interaction choreography rather than general deer locomotion.

## v0.6.4-alpha — compile blocker observed locally

- Parsed authoritative hash from CodeX/Jenkins collision labels such as `xkRBgQA_0x322DBB3B`.
- Tried exact DataFile stream hash, then RPF FileHash/name resolution.
- Made ranked YCD fallback diagnostic only.
- Preferred animal/mammal/quadruped candidates and rejected human/biped candidates.
- Local build exposed `CS1628` in `Rdr2AnimationDiscoveryProbe.cs`.
- Superseded by v0.6.5.

## v0.6.3-alpha — verified animation decoder proof

- Fixed ambiguous `Math.Max(int, ushort)` animation sequence-size compile errors.
- Resolved and inspected `mech_skin@deer@pickup_body@lt.ycd`.
- Enumerated deer `mammal_q5` and human `biped_q5` tracks from the interaction dictionary.
- Decoder probe returned 18/18 finite samples.
- Lesson: decoder success and zero missing skeleton tags do not prove correct actor/motion class.

## v0.6.2-alpha — RDR animation discovery

- Enumerated RDR2 YCD clips, embedded animation dictionaries and imported YADs.
- Inspected frame count, duration, tracks, bone IDs and channel types.
- Added skeleton-tag coverage and decoder probe.
- Wrote `.candidate.rdrfull.animations.json` diagnostics.

## v0.6.0–v0.6.1 — RDR-first skeleton

- Added preferred RDR-FULL candidate path.
- Preserved full assembled 311-bone deer skeleton.
- Produced source/exported skeleton map.
- Recorded top-4 skin influence quality loss.
- RDR-FULL candidate opens in CodeWalker.

## v0.5.8–v0.5.9 — Hybrid research path

- Combined GTA host base with weighted RDR extra bones and parent closure.
- Eliminated semantic collapse in the experiment.
- Recorded increased top-4 influence loss.
- Kept Hybrid as comparison/fallback, not preferred architecture.

## v0.5.7 — first serialized GTA YDR

- Wrote first real RSC7 YDR containing assembled RDR2 deer geometry.
- Opened/inspected candidate in CodeWalker.
- Temporary/default materials only.

## v0.5.4–v0.5.6 — assembled skin transfer

- Resolved composite source skeleton.
- Transferred all nine deer meshes.
- Reached zero unresolved/zero-weight target vertices on the GTA75 proof path.

## v0.5.3 — fur auxiliary vertex data

- Preserved RDR2 `TANGENT1` instead of silently relabeling it.

## v0.5.2 — assembled GTAV1 layout probe

- Normalized assembled MetaPed geometry into a GTA-compatible vertex layout.

## v0.4.7–v0.5.1 — MetaPed resolver

- Moved from heuristic deer fragment selection to logical ped metadata/MetaPed relationship resolution.
- Resolved explicit assets/YDD ownership for the visible deer.
- Reproduced the correct CodeX archive/DataFileMgr startup sequence required by `RDR2Peds`.

## v0.4.6 — indexed skin semantics

- Added repeated RDR2 blend weight/index semantic sets.

## v0.4.3 — real deer weight preflight

- Proved skin-weight extraction from live RDR2 data.
- Later correction: the 25-vertex seed geometry is a MetaPed base/helper fragment, not the visible deer body.

## v0.2.x–v0.4.2 — scanner/tester foundation

- Archive scan tooling.
- Seed selection.
- Skeleton comparison.
- Initial geometry/weight preflight workflow.
