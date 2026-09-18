# Current Status

Last updated: 2026-09-18

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.22-alpha**
- v0.7.22 result: **VERIFIED PREFLIGHT / RESOURCE-IDENTITY HYPOTHESIS REJECTED — 5 gait DictionaryIds match neither top-level/internal YCD Clips identity nor YAD Anims identity**
- Current source checkpoint: **v0.7.23-alpha — pending local validation**
- Active area: **authoritative gait DictionaryId -> individual RSC8 clip DictHash / motion NameHash**
- Production RSC7 YCD bake: **still blocked intentionally**

## Golden Deer — stable proven state

- logical ped: `A_C_Deer_01`
- MetaPed type: `MPT_ANIMAL`
- runtime composite skeleton: **311 bones**
- visible assembly: **4 LODs / 7 models / 9 meshes / 9,052 vertices**
- source index -> exported index: **1:1**
- semantic skeleton collapse: **0**
- RDR-FULL YDR succeeds

## Current animation state

```text
selected = pack:/mammal_q5@deer@0_1.anim
TargetAnimalMatch = true
Decode probe = 48/48 finite
LocomotionCandidateReady = true
ReadyForRsc7Bake = false
```

The old `tree_rub@walk_exit` candidate remains decoder-valid but heuristic.

## Verified authoritative locomotion chain

```text
DEER TASK_LOCO
-> selector=normal
-> CollectionIdentifier=0xC780FE33
-> motions.ymt entry 1277
-> MotionSet=0x97F5DD77
-> per-motion exact ClipSets
```

High-signal gait metadata remains:

```text
trot:
  primary ClipSet 0x1244E7BC
  primary DictionaryId 0x78B09332 = creatures_mammal@deer@normal@trot_slow
  fallback ClipSet 0x0978B445
  fallback DictionaryId 0x24F29F3A = creatures_mammal@deer@normal@trot

canter:
  primary ClipSet 0x2257611B
  primary DictionaryId 0x1829EA97 = creatures_mammal@deer@normal@canter_slow
  fallback ClipSet 0xCBC5944A
  fallback DictionaryId 0xF36640B6 = creatures_mammal@deer@normal@canter
```

## v0.7.22 — verified real result

The Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.

Authoritative gait dictionary resource scan:

```text
targets=5
YCD family scan=1,314/1,314
YCD matches=0
YAD scan=12,996/12,996
YAD matches=0
uniqueTargets=0
loaded=0
animationsAdded=0
truncated=NO
errors=0
```

All five targets reported `matches=0 authoritative=NO`.

Therefore these two interpretations are rejected:

```text
fwClipSet DictionaryId == top-level/internal YCD Clips identity
fwClipSet DictionaryId == streamed YAD Anims identity
```

Detailed evidence: [`checkpoints/V0.7.22_PREFLIGHT_RESULT.md`](checkpoints/V0.7.22_PREFLIGHT_RESULT.md).

## Why v0.7.23 moves to clip entries

The already-resolved deer idle-variation YCDs expose a more precise semantic layer: an individual RSC8 clip carries a logical `DictHash` plus a logical clip `NameHash`.

That suggests the authoritative gait DictionaryIds may identify **clip-level dictionaries**, even though they do not identify the YCD container or YAD dictionary itself.

## Current source checkpoint — v0.7.23-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.23:

- gathers unresolved primary/fallback gait DictionaryIds;
- scans every YCD in the complete `clip_creatures_mammal` family;
- inspects every individual `Rsc8Clip`;
- exact-compares `clip.DictHash` to gait DictionaryIds;
- derives exact normal-deer motion hashes from `motions.ymt`;
- exact-compares `clip.NameHash` against the relevant motion hash for trot/canter/idle;
- records physical YCD, clip type and referenced animation hashes;
- hydrates every YCD containing an exact clip-dictionary match;
- persists structured clip-entry evidence;
- leaves `ReadyForRsc7Bake` unchanged.

Build kit SHA-256:

`6a551eac1aecfe8504590dcca5632875533ad45e5c6b7a689d36c4539d41a4c5`

Source patch SHA-256:

`ea11e0dcf4eeea0c0a0996c05b365de1be981c3e53f31c6efb6c4b3f89ca11cd`

Snapshot: `snapshots/v0.7.23-alpha/README.md`.

## Immediate next test

Build v0.7.23 and run the same Golden Deer preflight.

Inspect:

```text
[RDR-ANIM] Authoritative gait clip-entry probe:
[RDR-ANIM] authoritative-gait-clip-entry-target
[RDR-ANIM] authoritative-gait-clip-entry-match
[RDR-ANIM] authoritative-gait-clip-entry-ycd
[RDR-ANIM] Authoritative gait clip-entry result:
[RDR-ANIM] Summary:
```

Highest-value result:

```text
dict=creatures_mammal@deer@normal@trot
clip=trot
motionMatch=YES
```

or the equivalent canter pair. That would connect exact deer gait metadata to a physical YCD clip entry and its referenced animation hashes. It would still require exact animation/decode validation before opening the production bake gate.
