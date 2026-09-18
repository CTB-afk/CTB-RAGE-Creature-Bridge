# Current Status

Last updated: 2026-09-18

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.16-alpha**
- v0.7.16 result: **VERIFIED PREFLIGHT / MAJOR PARTIAL SUCCESS — exact normal-deer MotionSet DictionaryId exposed; direct YAD/YCD file-hash mapping rejected**
- v0.7.17 local build: **FAILED BEFORE PREFLIGHT — CS7036 helper-argument error**
- Current source checkpoint: **v0.7.18-alpha — compile-only hotfix pending local validation**
- Active area: **MotionSet DictionaryId -> internal RSC8 YAD dictionary identity**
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
sourceYcd = amb_creature_mammal@world_deer_tree_rub@walk_exit.ycd
TargetAnimalMatch = true
Decode probe = 48/48 finite
LocomotionCandidateReady = true
ReadyForRsc7Bake = false
```

The selected `tree_rub@walk_exit` animation remains decoder-valid but heuristic.

## Verified authoritative locomotion chain

```text
DEER TASK_LOCO
  deer=0x31E50E10
  selector=normal
  CollectionIdentifier=0xC780FE33
    -> motions.ymt entry 1277 exact=YES
    -> MotionSet=0x97F5DD77
    -> MOTION_SETS entry 440 exact=YES
    -> DictionaryIds[0]=0x30F6D52C
```

## v0.7.16 — verified real result

The Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.

The exact MotionSet probe produced:

```text
normal:
  collection=0xC780FE33
  MotionSet=0x97F5DD77
  MOTION_SETS entry=440
  DictionaryId=0x30F6D52C
  direct YAD=NO
  direct YCD=NO

injured:
  MotionSet=0x664E766C
  entry=289
  DictionaryId=0xD838F35A
  direct YAD/YCD=NO

alternate:
  MotionSet=0xB4E7F076
  entry=532
  DictionaryId=0x72C1DF54
  direct YAD/YCD=NO
```

Final probe:

```text
links=4
entries=3
dictionaryReferences=3
exactYads=0
loadedYads=0
animationsAdded=0
errors=0
```

This preserves the exact MotionSet chain but rejects the assumption that `DictionaryIds[]` equal physical YAD/YCD stream hashes.

Detailed evidence: [`checkpoints/V0.7.16_PREFLIGHT_RESULT.md`](checkpoints/V0.7.16_PREFLIGHT_RESULT.md).

## v0.7.17 local build result

Status: **FAILED BEFORE PREFLIGHT**

The logical MotionSet -> YAD resolver called `TryGetHashLikeUInt(dict.NameHash, out internalHash)` but the existing helper requires a third `out string text` argument. No v0.7.17 runtime/preflight result exists.

## Current source checkpoint — v0.7.18-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.18 preserves the v0.7.17 internal/logical YAD dictionary resolver and only fixes the compile blocker. The call is now `TryGetHashLikeUInt(dict.NameHash, out internalHash, out _)`.

The new resolver:

- gathers unresolved authoritative MotionSet DictionaryIds;
- enumerates streamed YADs with a 50,000-entry budget;
- loads each `YadFile` and reads `Anims.NameHash`;
- exact-compares that internal dictionary identity to `0x30F6D52C`, `0xD838F35A`, `0x72C1DF54`, etc.;
- records every physical YAD match;
- promotes a target only if the scan is complete and exactly one YAD matches;
- hydrates a unique YAD into animation ranking as `authoritative-motion-set-yad-internal`;
- logs up to 24 animation names from a promoted authoritative YAD;
- keeps `ReadyForRsc7Bake` unchanged.

Build kit SHA-256:

`2f8005ed181423305ea1371a1c8f738c68660ff74f2de6d318d4eaef4eec430f`

Source patch SHA-256:

`5c214e8d6b4eb81b5c402f717bad7a117acd71c58d679fdf10ab7b78662fe56c`

Snapshot: `snapshots/v0.7.18-alpha/README.md`.

## Immediate next test

Build v0.7.18 and, if compilation succeeds, run the same Golden Deer preflight.

Inspect:

```text
[RDR-ANIM] Logical motion YAD scan:
[RDR-ANIM] logical-motion-yad-match
[RDR-ANIM] logical-motion-yad-target
[RDR-ANIM] authoritative-motion-yad
[RDR-ANIM] authoritative-motion-yad-animation
[RDR-ANIM] Logical motion YAD result:
[RDR-ANIM] Authoritative motion-set result:
[RDR-ANIM] Summary:
```

The strongest desired result is a **unique, complete internal YAD dictionary match for `0x30F6D52C`**. If found, the next checkpoint will map the normal-deer motion definitions (walk/trot/canter/gallop) to exact animations inside that authoritative YAD before any production RSC7 bake.
