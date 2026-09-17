# Changelog

All versions are research/alpha checkpoints. "Verified" means a real build/test result was observed from the owner's local environment; source packages can exist before verification.

For the full project history, see `docs/RESEARCH_LOG.md`. For the complete implementation plan, see `docs/PROJECT_MASTER_PLAN.md`.

## v0.6.8-alpha — MovementClipSet reference probe — pending validation

- Start from the successful v0.6.7 target-species gate.
- Pass captured MetaPed animation metadata into the animation discovery probe.
- Parse `MovementClipSet = NbzbDDA_0xBB22CDED` as hash `0xBB22CDED`.
- Probe exact archive `FileHash` and CodeX stream-entry matches.
- Probe target-deer YCD dictionary/internal public hash members for an exact MovementClipSet edge.
- If direct/YCD matching fails, perform a bounded `EnabledDataFiles` hash search for diagnostic ownership hints.
- Record all matches and probe errors in the animation JSON.
- Keep production RSC7 bake blocked unless the selected deer source is authoritative through exact `ClipDictionaryName` or exact `MovementClipSet -> YCD` evidence.
- Preserve the proven 311-bone RDR-FULL geometry/skin path unchanged.

## v0.6.7-alpha — target-species locomotion lock — verified preflight

- Created after the real v0.6.6 deer preflight exposed a wrong-animal selection bug.
- Add `TargetAnimalMatch` to animation candidates.
- Add target-species preference for `deer/buck/doe`.
- Prioritize target-species YCDs before generic mammal/dog/badger sources.
- Require target-species identity for the selected locomotion candidate and `LocomotionCandidateReady`.
- Keep non-target animal clips diagnostic only.
- Preserve production bake block until authoritative locomotion metadata is resolved.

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
- `ReadyForRsc7Bake = false` because the authoritative movement-metadata edge is still unresolved.

Conclusion: v0.6.7 fixes the wrong-species selection bug. The active blocker becomes exact `MovementClipSet` resolution.

## v0.6.6-alpha — locomotion discovery — partial success / preflight run completed

- Continue from v0.6.5 hash/CS1628 fixes.
- Treat `ClipDictionaryName` as one reference source, not proof of locomotion.
- Add bounded multi-YCD creature/mammal discovery.
- Add deer/buck/doe aliases and locomotion keyword scoring.
- Strongly reject pickup/carry/skinning/carcass/cougar-prey/eat interaction contexts.
- Include dictionary context and full-skeleton coverage in animation ranking.
- Penalize root-only helper animations.
- Capture additional CPedModelInfo motion/loco metadata.
- Split decoder / locomotion-candidate / RSC7-bake readiness gates.
- Preserve the proven 311-bone RDR-FULL geometry path unchanged.

### Real preflight result

- `WEIGHT PREFLIGHT SUCCESS`.
- RDR-FULL stayed at 311 bones / 9,052 vertices / semanticCollapse=0.
- Locomotion search ranked 160 YCDs, loaded 62, detailed 60, scanErrors=0.
- Genuine deer YCDs were discovered, including `creatures_mammal@deer@agitated@walk@one_step@back/forward`.
- Final candidate ranking incorrectly selected `pack:/mammal_q3@dog@0_1.anim` because high skeleton coverage outweighed species identity.
- Dog candidate decoded 48/48 finite samples.
- `ReadyForRsc7Bake` correctly remained `NO`.
- Captured `MovementClipSet = NbzbDDA_0xBB22CDED` and `MotionTaskDataSetName = deer` for the next authoritative-resolution step.

Conclusion: discovery improved and the decoder remained healthy, but target-species classification required another gate.

## v0.6.5-alpha — verified

- Fix CS1628 caused by capturing an `out` parameter inside LINQ.
- Preserve exact/fallback animation hash-resolution logic.
- Verified local build/preflight progressed past the v0.6.4 compile blocker.
- Important remaining issue: a fallback source can still be valid/decodable but belong to synchronized interaction choreography instead of general deer locomotion.

## v0.6.4-alpha — compile blocker observed locally

- Parse authoritative hash from CodeX/Jenkins collision labels such as `xkRBgQA_0x322DBB3B`.
- Try exact DataFile stream hash, then RPF FileHash/name resolution.
- Make ranked YCD fallback diagnostic only.
- Prefer animal/mammal/quadruped animation candidates and reject human/biped candidates.
- Local build exposed `CS1628` in `Rdr2AnimationDiscoveryProbe.cs`: `requestedHash` (`out` parameter) was captured inside a LINQ/lambda expression.
- Superseded by the v0.6.5 compile fix.

## v0.6.3-alpha — verified animation decoder proof

- Fix ambiguous `Math.Max(int, ushort)` animation sequence-size compile errors by normalizing the sequence size to `int`.
- Resolve and inspect `mech_skin@deer@pickup_body@lt.ycd`.
- Enumerate deer `mammal_q5` and human `biped_q5` tracks from the interaction dictionary.
- Decoder probe returned 18/18 finite samples.
- Research lesson: decoder success and zero missing skeleton tags do not prove that the selected track is the correct deer locomotion actor/motion.

## v0.6.2-alpha — RDR animation discovery

- Enumerate RDR2 YCD clips, embedded animation dictionaries and imported YADs.
- Inspect frame count, duration, tracks, bone IDs and channel types.
- Add skeleton-tag coverage and decoder probe.
- Write `.candidate.rdrfull.animations.json` diagnostics.

## v0.6.0–v0.6.1 — RDR-first skeleton

- Add preferred RDR-FULL candidate path.
- Preserve full assembled 311-bone deer skeleton.
- Produce source/exported skeleton map.
- Record top-4 skin influence quality loss.
- RDR-FULL candidate opens in CodeWalker.

## v0.5.8–v0.5.9 — Hybrid research path

- Combine GTA host base with weighted RDR extra bones and required parent closure.
- Eliminate semantic collapse in the experiment.
- Record increased top-4 influence loss.
- Keep Hybrid as a comparison/fallback experiment rather than the preferred architecture.

## v0.5.7 — first serialized GTA YDR

- Write first real RSC7 YDR containing assembled RDR2 deer geometry.
- Open/inspect candidate in CodeWalker.
- Temporary/default materials only.

## v0.5.4–v0.5.6 — assembled skin transfer

- Resolve composite source skeleton.
- Transfer all nine deer meshes.
- Reach zero unresolved/zero-weight target vertices on the GTA75 proof path.

## v0.5.3 — fur auxiliary vertex data

- Preserve RDR2 `TANGENT1` instead of silently relabeling it.

## v0.5.2 — assembled GTAV1 layout probe

- Normalize assembled MetaPed geometry into a GTA-compatible vertex layout.

## v0.4.7–v0.5.1 — MetaPed resolver

- Move from heuristic deer fragment selection to logical ped metadata/MetaPed relationship resolution.
- Resolve explicit assets/YDD ownership for the visible deer.
- Reproduce the correct CodeX archive/DataFileMgr initialization sequence required by `RDR2Peds`.

## v0.4.6 — indexed skin semantics

- Support repeated RDR2 blend weight/index semantic sets.

## v0.4.3 — real deer weight preflight

- Prove skin-weight extraction from live RDR2 data.
- Important later correction: the 25-vertex seed geometry is a MetaPed base/helper fragment, not the visible deer body.

## v0.2.x–v0.4.2 — scanner/tester foundation

- Archive scan tooling.
- Seed selection.
- Skeleton comparison.
- Initial geometry/weight preflight workflow.
