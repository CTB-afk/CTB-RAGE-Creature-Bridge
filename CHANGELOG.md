# Changelog

All versions are research/alpha checkpoints. "Verified" means a real build/test result was observed from the owner's local environment; source packages can exist before verification.

## v0.6.6-alpha — locomotion discovery — pending validation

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

## v0.6.5-alpha — verified

- Fix CS1628 caused by capturing an `out` parameter inside LINQ.
- Preserve exact/fallback animation hash-resolution logic.
- Verified local build/preflight progressed past the compile blocker.

## v0.6.4-alpha

- Parse authoritative hash from CodeX/Jenkins collision labels such as `xkRBgQA_0x322DBB3B`.
- Try exact DataFile stream hash, then RPF FileHash/name resolution.
- Make ranked YCD fallback diagnostic only.
- Prefer animal/mammal/quadruped animation candidates and reject human/biped candidates.

## v0.6.3-alpha

- Fix ambiguous `Math.Max(int, ushort)` animation sequence-size compile errors by normalizing the sequence size to `int`.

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

## v0.5.8–v0.5.9 — Hybrid research path

- Combine GTA host base with weighted RDR extras and parent closure.
- Eliminate semantic collapse in the experiment.
- Record increased top-4 influence loss.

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

## v0.4.6 — indexed skin semantics

- Support repeated RDR2 blend weight/index semantic sets.

## v0.4.3 — real deer weight preflight

- Prove skin-weight extraction from live RDR2 data.

## v0.2.x–v0.4.2 — scanner/tester foundation

- Archive scan tooling.
- Seed selection.
- Skeleton comparison.
- Initial geometry/weight preflight workflow.
