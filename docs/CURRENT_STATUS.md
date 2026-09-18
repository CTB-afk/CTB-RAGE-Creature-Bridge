# Current Status

Last updated: 2026-09-18

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.20-alpha**
- v0.7.20 result: **VERIFIED PREFLIGHT / MAJOR PARTIAL SUCCESS — 11/11 normal-deer ClipSets exact; 8 exact YCDs hydrated; trot/canter primary dictionaries exposed with explicit FallbackIds**
- Current source checkpoint: **v0.7.21-alpha — pending local validation**
- Active area: **trot/canter fwClipSet FallbackId chains**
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

The old selected `tree_rub@walk_exit` candidate remains decoder-valid but heuristic.

## Verified authoritative normal-deer chain

```text
DEER TASK_LOCO
-> selector=normal
-> CollectionIdentifier=0xC780FE33
-> motions.ymt entry 1277
-> MotionSet=0x97F5DD77
-> exact per-motion ClipSet references
```

## v0.7.20 — verified real result

```text
Authoritative gait clip-set probe:
refs=32
uniqueClipSets=11
exactEntries=11
dictionaries=11
exactYcdLinks=8
loadedYcds=8
animationsAdded=16
errors=0
```

Eight deer idle/variation ClipSets resolved directly to exact physical YCDs, proving the exact `fwClipSet -> DictionaryId -> physical YCD` resolver works when the resource exists under that identity.

The high-signal gait records are now:

```text
trot:
  ClipSet=0x1244E7BC
  CLIP_SETS entry=2805
  DictionaryId=creatures_mammal@deer@normal@trot_slow
  DictionaryHash=0x78B09332
  FallbackId=0x0978B445
  primaryYcd=NO

canter:
  ClipSet=0x2257611B
  CLIP_SETS entry=5229
  DictionaryId=creatures_mammal@deer@normal@canter_slow
  DictionaryHash=0x1829EA97
  FallbackId=0xCBC5944A
  primaryYcd=NO
```

Base idle also remains exact at the metadata layer:

```text
ClipSet=0xBB22CDED
entry=28062
DictionaryId=creatures_mammal@deer@normal@idle
DictionaryHash=0x322DBB3B
primaryYcd=NO
```

Detailed evidence: [`checkpoints/V0.7.20_PREFLIGHT_RESULT.md`](checkpoints/V0.7.20_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.21-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.21 follows the explicit `fwClipSet.FallbackId` edge only when the primary gait dictionary does not resolve.

The new resolver:

- resolves `FallbackId` as an exact `CLIP_SETS_FILE` key;
- deep-expands the fallback fwClipSet;
- extracts fallback `DictionaryIds[] / Groups[].DictId / FallbackId`;
- recursively follows up to 4 hops with cycle protection;
- resolves exact fallback YCDs;
- hydrates fallback YCD clip/animation graphs;
- persists structured fallback links/counters;
- never promotes a fallback YCD as proof of the primary gait dictionary;
- leaves `ReadyForRsc7Bake` unchanged.

Build kit SHA-256:

`68acc1fe660bb728caff01e13c5f6da546e2aa43e7e0f8bc6659968fa27df296`

Source patch SHA-256:

`26a17599cd20cc861caed97d745bbe9a7b9ae55a45dc6f619d224474adc65b49`

Snapshot: `snapshots/v0.7.21-alpha/README.md`.

## Immediate next test

Build v0.7.21 and run the same Golden Deer preflight.

Inspect:

```text
[RDR-ANIM] authoritative-gait-fallback
[RDR-ANIM] authoritative-gait-fallback-link
[RDR-ANIM] authoritative-gait-fallback-ycd
[RDR-ANIM] Authoritative gait clip-set result:
[RDR-ANIM] Summary:
```

Highest-value questions:

- Does `trot 0x1244E7BC -> FallbackId 0x0978B445` resolve to an exact fallback ClipSet/YCD?
- Does `canter 0x2257611B -> FallbackId 0xCBC5944A` resolve to an exact fallback ClipSet/YCD?
- If yes, what dictionary names and animation graphs do those fallbacks contain?

Fallback success is evidence about runtime fallback behavior, not permission to bake the primary gait yet.
