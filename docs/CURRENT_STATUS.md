# Current Status

Last updated: 2026-09-18

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.15-alpha**
- v0.7.15 result: **VERIFIED PREFLIGHT / HYPOTHESIS REJECTED — complete YCD scan did not map 0x322DBB3B to a top-level/physical YCD dictionary identity**
- Current source checkpoint: **v0.7.16-alpha — pending local validation**
- Active area: **authoritative deer MotionSet -> DictionaryIds -> streamed YAD**
- Production RSC7 YCD bake: **still blocked intentionally**

## Golden Deer — stable proven state

- logical ped: `A_C_Deer_01`
- MetaPed type: `MPT_ANIMAL`
- runtime composite skeleton: **311 bones**
- visible assembly: **4 LODs / 7 models / 9 meshes / 9,052 vertices**
- source index -> exported index: **1:1**
- semantic skeleton collapse: **0**
- RDR-FULL YDR succeeds

## Animation status

```text
selected = pack:/mammal_q5@deer@0_1.anim
sourceYcd = amb_creature_mammal@world_deer_tree_rub@walk_exit.ycd
TargetAnimalMatch = true
Decode probe = 48/48 finite
LocomotionCandidateReady = true
ReadyForRsc7Bake = false
```

The selected `tree_rub@walk_exit` source remains heuristic and is not authoritative.

## Verified authoritative locomotion graph

```text
DEER TASK_LOCO
  deer=0x31E50E10
  selector=normal
  CollectionIdentifier=0xC780FE33
    -> motions.ymt entry 1277 exact=YES
    -> 16 motion definitions
    -> MotionSet=0x97F5DD77
    -> MOTION_SETS entry 440 exact=YES
```

The Ped movement branch is also exact through its logical dictionary reference:

```text
MovementClipSet=0xBB22CDED
  -> CLIP_SETS entry 28062 exact=YES
  -> DictionaryIds[0]=xkRBgQA_0x322DBB3B
```

## v0.7.15 — verified real result

The v0.7.15 Engine ran the Golden Deer preflight and completed with `WEIGHT PREFLIGHT SUCCESS`.

The semantic family test was complete:

```text
clip_creatures_mammal entries=1,314
loaded=1,314
exactMatches=0
truncated=NO
errors=0
```

The global streamed-YCD test was also complete:

```text
totalYcd=36,296
scanned=36,296
bytes=6,750,367,808
rawHashHits=3
loadedRawHits=3
internalExactMatches=0
ambiguous=NO
truncated=NO
errors=0
```

Therefore the working hypothesis that `0x322DBB3B` is itself a physical/top-level YCD dictionary identity is rejected by the complete current scan.

The hash also appears as a shared Ped `ClipDictionaryName` across multiple cervid records, while those peds can use different MovementClipSets. Treat it as a shared/base logical grouping until stronger evidence says otherwise.

Detailed evidence: [`checkpoints/V0.7.15_PREFLIGHT_RESULT.md`](checkpoints/V0.7.15_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.16-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.16 pivots to the stronger motion-set route:

```text
DEER TASK_LOCO
-> normal collection 0xC780FE33
-> MotionSet 0x97F5DD77
-> MOTION_SETS entry 440
-> DictionaryIds[]
-> streamed YAD
-> RSC8 animation dictionary
```

The new probe:

- deep-expands exact MOTION_SETS links discovered by the authoritative locomotion graph;
- prioritizes the normal deer collection;
- extracts `DictionaryIds[]` and `FallbackId`;
- resolves dictionary hashes to YAD and diagnostic YCD stream entries;
- loads exact YAD animation dictionaries;
- adds YAD animations to ranking as `authoritative-motion-set-yad`;
- logs the first animation names for direct inspection;
- does not change the production bake gate.

Build kit SHA-256:

`27947888640da2d84cca32fb8882a6d86b8c415d9175de3e050ee40104bea25a`

Source patch SHA-256:

`5d3b9d16721ff41fa5a0518fbb990f732b59b2f81e22f274fe8959174a051ca1`

Snapshot: `snapshots/v0.7.16-alpha/README.md`.

## Immediate next test

Build v0.7.16 and run the same Golden Deer preflight.

Inspect:

```text
[RDR-ANIM] Authoritative motion-set probe:
[RDR-ANIM] authoritative-motion-set-entry
[RDR-ANIM] authoritative-motion-dictionary
[RDR-ANIM] authoritative-motion-yad
[RDR-ANIM] authoritative-motion-yad-animation
[RDR-ANIM] Authoritative motion-set result:
[RDR-ANIM] Summary:
```

The strongest expected result is an exact `MOTION_SETS entry 440 -> DictionaryId -> YAD` link containing real deer locomotion animation dictionaries. Even if that succeeds, v0.7.16 remains diagnostic; the next gate will verify which YAD animations correspond to walk/trot/canter/gallop before the first production RSC7 YCD bake.
