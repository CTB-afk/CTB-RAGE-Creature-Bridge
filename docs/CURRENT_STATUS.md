# Current Status

Last updated: 2026-09-18

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.19-alpha**
- v0.7.19 result: **VERIFIED PREFLIGHT / HYPOTHESIS REJECTED — MotionSet DictionaryIds only self-reference inside MOTION_SETS; no downstream enabled-DataFile references**
- Current source checkpoint: **v0.7.20-alpha — pending local validation**
- Active area: **authoritative normal-deer per-motion ClipSet -> fwClipSet -> DictionaryId -> YCD**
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

## Verified authoritative locomotion graph

```text
DEER TASK_LOCO
  selector=normal
  CollectionIdentifier=0xC780FE33
    -> motions.ymt entry 1277 exact=YES
    -> MotionSet=0x97F5DD77
    -> MOTION_SETS entry 440 exact=YES
    -> DictionaryIds[0]=0x30F6D52C
```

## v0.7.19 — verified real result

The Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.

MotionSet DictionaryId metadata cross-reference:

```text
targets=3
candidateFiles=483
files=482
bytes=134,298,561
rawHits=3
downstreamRaw=0
semanticFiles=1
semanticHits=3
downstreamSemantic=0
truncated=NO
errors=0
downstreamTypes=-
```

The only semantic hits are their source fields in `MOTION_SETS_FILE`:

```text
entry 289 -> DictionaryIds[0]=0xD838F35A
entry 440 -> DictionaryIds[0]=0x30F6D52C
entry 532 -> DictionaryIds[0]=0x72C1DF54
```

Therefore the current evidence rejects treating MotionSet `DictionaryIds[]` as cross-DataFile resource identifiers.

Detailed evidence: [`checkpoints/V0.7.19_PREFLIGHT_RESULT.md`](checkpoints/V0.7.19_PREFLIGHT_RESULT.md).

## Stronger per-motion gait anchors

The exact normal-deer collection itself exposes gait-specific ClipSets:

```text
trot:
  Motion=trot
  MotionSet=0x97F5DD77
  ClipSet=0x1244E7BC
  CLIP_SETS entry=2805 exact=YES

canter:
  Motion=canter
  MotionSet=0x97F5DD77
  ClipSet=0x2257611B
  CLIP_SETS entry=5229 exact=YES
```

These are stronger than MotionSet DictionaryIds because gait identity and ClipSet reference occur on the same authoritative motion record.

## Current source checkpoint — v0.7.20-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.20:

- focuses exact normal-deer collection `0xC780FE33 / normal`;
- gathers Item/Base/Variant ClipSet references;
- requires exact `CLIP_SETS_FILE` key links;
- deep-expands each exact fwClipSet;
- extracts `DictionaryIds[]`, `Groups[].DictId`, and `FallbackId`;
- resolves exact streamed YCD by stream hash, file hash, or exact physical name;
- hydrates exact gait-linked YCD clips / embedded animations / YAD imports;
- persists source motion labels, gait ranges, dictionary IDs and YCD paths;
- does **not** change `ReadyForRsc7Bake` yet.

Build kit SHA-256:

`00c5f290253094c6a2c20c956f6b9eeb953c3cbbd7c169359c8ca3436c26a310`

Source patch SHA-256:

`8c0004977082dfe0b3b0429f3aa5f12b994c17eb70fda05cf8934281d1bb1039`

Snapshot: `snapshots/v0.7.20-alpha/README.md`.

## Immediate next test

Build v0.7.20 and run the same Golden Deer preflight.

Inspect:

```text
[RDR-ANIM] Authoritative gait clip-set probe:
[RDR-ANIM] authoritative-gait-clipset
[RDR-ANIM] authoritative-gait-clipset-link
[RDR-ANIM] authoritative-gait-ycd
[RDR-ANIM] Authoritative gait clip-set result:
[RDR-ANIM] Summary:
```

Highest-value outcomes:

- `trot 0x1244E7BC -> exact YCD`
- `canter 0x2257611B -> exact YCD`

If exact gait-linked YCDs resolve, the next checkpoint should map the authoritative gait motion records to exact animation entries before opening any production RSC7 bake gate.
