# Research Log

Last updated: 2026-09-17

This document records the important technical breakthroughs, failed assumptions, local build blockers and verified evidence from the Creature Bridge research cycle.

The goal is to preserve context so future work does not repeat already-solved problems.

## Early foundation

### v0.2.x — scanner / tester foundation

Built the first headless/tester workflow around CodeX.

Key fixes included:

- PowerShell interpolation problems;
- reserved `$Host` variable conflict;
- manifest/list handling;
- deep RPF scan;
- EngineHost packaging;
- compare-skeleton and skeleton JSON export commands.

Verified live archive scale:

RDR2:

- 89 physical RPF archives;
- 493,592 files;
- 4,960 archive nodes.

GTA V:

- 179 physical RPF archives;
- 394,508 files;
- 5,378 archive nodes.

## Skeleton comparison breakthrough

RDR2 deer base fragment:

- 150 bones.

GTA deer host:

- 75 bones.

Initial comparison:

- exact tag matches: 4
- exact name matches: 34
- normalized name matches: 2
- topology/rest matches: 2
- total matched: 42

The direct skeleton comparison was useful, but later MetaPed work proved the base 150-bone fragment was not the complete assembled RDR creature rig.

## v0.4.3 — first real deer skin preflight

Verified live skin-weight extraction from the seed fragment:

- 1 LOD
- 1 model
- 1 skinned model
- 1 geometry
- 25 vertices
- 25 input influences
- 25 output influences
- unresolved: 0
- zero-weight vertices: 0

Important correction: this was only the tiny MetaPed base/helper geometry, not the visible deer body.

## v0.4.4–v0.4.6 — RSC8 vertex semantics

### Problem

Exact layout copying failed because an RDR2 vertex declaration is not necessarily representable byte-for-byte as GTA GTAV1.

### Discovery

RDR2 has indexed semantic ranges, including repeated blend-weight/index sets.

Implemented:

- semantic layout conversion;
- indexed `BLENDWEIGHTS` / `BLENDINDICES` occurrence support;
- multi-set skin aggregation;
- single GTA skin-set synthesis.

v0.4.6 verified the seed/helper geometry round-trip.

## v0.4.7–v0.5.1 — MetaPed discovery

### Failed assumption

Searching only outward dependencies from `meta_base_deer_01.yft` does not find the complete visual creature.

### Correct relationship

Use logical MetaPed metadata and reverse relationships:

```text
PED_METADATA_FILE
 -> A_C_Deer_01
 -> FragName = META_Base_Deer_01
 -> MetaPed YMT
 -> outfit / explicitAssets
 -> AssetOwnerMap
 -> YDD / YTD / YLD
```

### CodeX startup lesson

`RDR2Peds.Init()` initially returned zero logical peds because the custom headless path skipped the same startup sequence CodeX normally performs.

Required order includes:

```text
Init
 -> InitArchives
 -> InitArchivesComplete
 -> InitGameFiles
 -> DataFileMgr
 -> RDR2Peds
```

After fixing the startup path:

- logical peds loaded: 1,982;
- `A_C_Deer_01` reverse relation resolved;
- six outfits discovered.

## Assembled deer breakthrough

CodeX assembled the real MetaPed Piece:

- 311-bone runtime composite skeleton;
- 4 LODs;
- 7 models;
- 9 meshes;
- 9,052 vertices;
- 83 explicit drawable assets;
- 83 resolved YDD owners;
- 249 texture references.

This is the source-of-truth deer geometry for the conversion project.

## v0.5.2–v0.5.3 — assembled GTAV1 layout

All nine assembled deer meshes were probed.

Seven converted immediately. Two high-detail fur meshes exposed:

`TANGENT0 + TANGENT1`

GTA GTAV1 provides one tangent slot.

Decision:

- keep `TANGENT0` as the GTA tangent;
- preserve `TANGENT1` losslessly as an auxiliary channel;
- flag those meshes for later fur/material adaptation.

Result:

- 9/9 assembled meshes normalize to GTAV1;
- two fur auxiliary channels preserved.

## v0.5.4–v0.5.6 — full assembled skin transfer

### First failure

Several models failed with missing source tags such as `0x02CC` and `0x2AA6`.

### Root cause

The bridge was using serialized/base `BoneData` instead of CodeX's runtime-composed MetaPed skeleton.

### Fix

Use `Rsc8Skeleton.Bones` and CodeX runtime rig/palette resolution.

Verified result:

- runtime skeleton: 311 bones;
- all 9 meshes transferred;
- all 9,052 vertices processed;
- unresolved influences: 0;
- unresolved weight: 0;
- target zero-weight vertices: 0;
- skin round-trip: 9/9 successful.

## v0.5.7 — first real GTA YDR

The first serialized GTA candidate was generated from the assembled RDR deer.

Result:

- 3 serialized target LODs in the candidate;
- 7 models;
- 9 meshes;
- 9,052 vertices;
- 46,461 indices;
- YDR size ~320 KB;
- opened successfully in CodeWalker.

Materials were intentionally temporary/default.

This was the first visual proof that real assembled RDR2 deer geometry could become an RSC7 drawable.

## v0.5.8–v0.5.9 — Hybrid skeleton experiment

Goal: preserve more RDR deformation while keeping GTA base bones.

Result:

- GTA base: 75 bones;
- RDR extras added: 120;
- hybrid total: 195 bones;
- semantic collapse: 11,906 -> 0;
- dropped influences: 3,963;
- candidate serialized and opened in CodeWalker.

Conclusion: proves the value of preserving RDR bones, but the architecture still inherits unnecessary GTA skeleton assumptions and does not solve the target top-4 influence limit.

## v0.6.0–v0.6.1 — RDR-FULL direction

Architecture changed to RDR2-first.

The full assembled RDR skeleton is exported into RSC7 instead of retargeting onto GTA75.

Verified RDR-FULL result:

- 311 source bones;
- 311 exported bones;
- index mapping preserved 1:1;
- semantic skeleton collapse: 0;
- one duplicate tag required GTA-safe retagging;
- skeleton manifest preserves original/exported identity;
- 9,052 vertices;
- candidate opens in CodeWalker.

### GTAV1 skin constraint measured

RDR geometry can expose more than four influences per vertex, while the normal GTAV1 path emits one blend-weight/index set.

Measured deer loss:

- vertices with >4 source influences: 2,127 / 9,052;
- total omitted normalized weight: 146.215691;
- average omitted weight / vertex: ~0.016153;
- maximum local vertex loss: ~0.325490;
- max local palette: 77.

This is now a measurable quality constraint, not a hidden one.

## v0.6.2–v0.6.3 — first RDR animation discovery

Added RDR2 YCD/YAD discovery and channel inspection.

### First discovered dictionary

The initial `ClipDictionaryName` path resolved to:

`mech_skin@deer@pickup_body@lt.ycd`

This is a pickup/skinning interaction dictionary, not general locomotion.

The dictionary contained:

- deer `mammal_q5` tracks;
- human `biped_q5` tracks;
- synchronized multi-actor choreography.

### Decoder proof

A selected low-track biped animation had:

- 64 frames;
- 4.2 s duration;
- 6 tracks;
- 6 unique bone IDs;
- 6 matched skeleton tags;
- 0 missing tags.

CodeX evaluation probe:

- 18 samples;
- 18 finite samples;
- decoder probe: success.

Important lesson: **perfect decode/coverage does not mean the animation is the correct creature motion**.

The ranking/classification layer must understand dictionary context and actor role.

## v0.6.4 — animation hash/source-resolution work

Direction:

- parse authoritative hash from CodeX/Jenkins collision labels;
- exact DataFile stream hash resolution;
- exact FileHash/name resolution before fallback;
- avoid treating ranked fallback as proof of source identity;
- prefer animal/mammal/quadruped animation candidates over biped tracks.

### Local compile blocker

A local build exposed:

```text
CS1628: Cannot use ref, out, or in parameter 'requestedHash'
inside an anonymous method, lambda expression, query expression,
or local function
```

Location:

`Rdr2AnimationDiscoveryProbe.cs`

This was a compile issue in the animation-source resolver implementation, not a geometry/skeleton failure.

## v0.6.5 — compile/hash checkpoint

Recorded as locally verified:

- fixes the CS1628 `out` parameter / LINQ capture issue;
- keeps exact/fallback hash-resolution diagnostics;
- progresses past the v0.6.4 compile blocker.

A later fallback still demonstrated the underlying classification problem by selecting cougar/deer interaction content instead of general locomotion.

Conclusion: source resolution and motion classification must be separate gates.

## v0.6.6 — current source checkpoint

Status: pending local CodeX build/preflight validation.

Current research direction:

- bounded creature/mammal YCD discovery;
- deer/buck/doe aliases;
- locomotion keyword scoring;
- strong interaction-context rejection;
- 311-bone skeleton coverage scoring;
- root-only helper rejection;
- additional CPedModelInfo motion/loco metadata capture;
- separate decoder readiness, locomotion readiness and final RSC7-bake readiness.

## Current preferred architecture

```text
RDR2 MetaPed
 -> assemble real creature
 -> RDR-FULL skeleton
 -> original RDR skin semantics
 -> AnimationIR
 -> Material/Fur IR
 -> Physics IR
 -> BehaviorIR
 -> InteractionSceneGraph
 -> GTA/RSC7 encoders
 -> FiveM runtime
```

GTA75 and Hybrid remain comparison/fallback research paths only.

## Rules learned from failures

1. Never treat `meta_base_*` helper geometry as the full visible creature.
2. Never rely on filenames alone when metadata relationships exist.
3. Never silently reinterpret unsupported vertex semantics.
4. Never assume a low error count means the right animation was selected.
5. Decoder success and motion-source correctness are separate gates.
6. Preserve original bone identity through conversion manifests.
7. Report all measurable quality loss.
8. Do not mark source-only changes verified before a real local CodeX build/preflight.
9. Do not call a serialized file runtime-successful until it is actually inspected or run.
10. Prefer a general creature architecture over deer-specific hacks.
