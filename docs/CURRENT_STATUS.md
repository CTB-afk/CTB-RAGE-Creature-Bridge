# Current Status

Last updated: 2026-09-18

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.11-alpha**
- v0.7.11 result: **VERIFIED PREFLIGHT / MAJOR PARTIAL SUCCESS — authoritative DEER TASK_LOCO -> motions collection graph resolved; bake remains blocked**
- Current source checkpoint: **v0.7.12-alpha — pending local validation**
- Active area: **exact Ped MovementClipSet fwClipSet -> DictionaryId / Groups.DictId -> streamed YCD**
- Production RSC7 YCD bake: **still blocked intentionally**

## Golden Deer — stable proven state

- logical ped: `A_C_Deer_01`
- MetaPed type: `MPT_ANIMAL`
- runtime composite skeleton: **311 bones**
- visible assembly: **4 LODs / 7 models / 9 meshes / 9,052 vertices**
- source index -> exported index: **1:1**
- semantic skeleton collapse: **0**
- RDR-FULL YDR succeeds
- selected target-deer decoder candidate remains healthy

### Top-4 skin constraint

- vertices with >4 source influences: 2,127 / 9,052
- total omitted normalized source weight: 146.215691
- average omitted weight per vertex: ~0.016153
- maximum local per-vertex loss: ~0.325490

## Animation status

```text
selected = pack:/mammal_q5@deer@0_1.anim
sourceYcd = amb_creature_mammal@world_deer_tree_rub@walk_exit.ycd
TargetAnimalMatch = true
Decode probe = 48/48 finite
LocomotionCandidateReady = true
ReadyForRsc7Bake = false
```

Important: the selected `tree_rub@walk_exit` animation is still a **heuristic deer decoder candidate**, not yet the authoritative locomotion source.

## Verified Ped / task anchors

Ped metadata:

```text
MovementClipSet = NbzbDDA_0xBB22CDED
MotionTaskDataSetName = deer
ClipDictionaryName = xkRBgQA_0x322DBB3B
```

Exact DEER motion-task record includes:

```text
Name = DEER
onFoot.Type = DEER_ON_FOOT
onFoot.QuadIdleNetworkName = DeerIdles
onFoot.FallClipSetHash = CLIPSET@CREATURES_MAMMAL@DEER@NORMAL@FALL
onFoot.IdleClipSets = DEER_TAIL / DEER_LEFT_EAR_IDLES / DEER_RIGHT_EAR_IDLES
onFoot.EyeIdleClipSetHash = DEER_EYES
inWater.SwimmingNetworkName = MotionSwimming_Mammal
inWater.DivingNetworkName = MotionSwimming_Mammal
inWater.SwimmingClipSetHash = CLIPSET@CREATURES_MAMMAL@DEER@SWIMMING@SURFACE
inWater.SwimmingClipSetBaseHash = CLIPSET@CREATURES_MAMMAL@DEER@SWIMMING@SURFACE@BASE
```

## v0.7.11 — verified real result

The owner's local CodeX build and Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.

Authoritative locomotion-collection result:

```text
taskEntries=2
seeds=14
motionsIndex=1,600
exactMatches=9
motionDefs=47
movementUses=12
clipRefs=29
clipKeyLinks=15
motionSetRefs=8
motionSetKeyLinks=4
errors=0
```

### Exact normal deer chain

```text
DEER TASK_LOCO
  deer=0x31E50E10
  selector=normal (0x4F485502)
  CollectionIdentifier=0xC780FE33
    -> motions.ymt entry 1277 / key 0xC780FE33 exact=YES
    -> 16 motion definitions
    -> 11 referenced ClipSets
    -> 11/11 exact CLIP_SETS key links
    -> MotionSet=0x97F5DD77
    -> MOTION_SETS entry 440 exact=YES
```

The collection exposes real motion definitions including `trot`, `canter`, `gallop`, `idle`, slope-idle branches, gait ranges, Base records and variants.

### Critical correction to v0.7.10

v0.7.11 proves:

```text
MovementClipSet=0xBB22CDED
  -> CLIP_SETS_FILE entry 28062
  -> key=NbzbDDA_0xBB22CDED
  -> exact=YES
```

Therefore the v0.7.10 conclusion that `0xBB22CDED` was not a top-level CLIP_SETS key was a **bounded-scan false negative**.

The cause is now known: the earlier authoritative ClipSet resolver enumerated only the first **28,000** CLIP_SETS entries, while the real key is at **28,062**.

The same value is also used inside exact deer normal-motion Base/Variant records for:

```text
taskmotioncreature_locoidle
taskmotioncreature_locoidle_slope
```

So both observations were valid: it is a real fwClipSet key **and** a nested Base/Variant ClipSet reference.

Detailed evidence: [`checkpoints/V0.7.11_PREFLIGHT_RESULT.md`](checkpoints/V0.7.11_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.12-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.12 is a narrow follow-up to the newly proven entry-28062 boundary:

- raises the authoritative CLIP_SETS entry budget from 28,000 to **40,000**;
- records the scan budget in the report;
- deep-expands only the exact Ped MovementClipSet fwClipSet entry;
- persists exact movement entry index/key/scalar count;
- reuses the existing exact `fwClipSet -> DictionaryId / Groups.DictId -> YCD` resolver;
- keeps the verified TASK_LOCO -> motions collection graph unchanged;
- keeps the final production bake gate unchanged.

Build kit SHA-256:

`4801addcc2e087315a02113278a5a8617588519e4cbf67eeeae4b3ee3a5c0b3e`

Source patch SHA-256:

`285e8aebb207a40dc3d20641353fb9c82cb65116d9316816ab41d6d5da314ca8`

Snapshot: `snapshots/v0.7.12-alpha/README.md`.

## Immediate next test

Build v0.7.12 against the local CodeX tree and run the same Golden Deer preflight.

Inspect:

```text
[RDR-ANIM] Authoritative clip-set chain probe: ... entryBudget=40,000
[RDR-ANIM] authoritative-movement-clipset-entry entry=28062 ...
[RDR-ANIM] authoritative-clipset-link kind=ped-movement-clipset ...
[RDR-ANIM] Authoritative clip-set chain result: ... movementEntry=YES ...
[RDR-ANIM] Authoritative loco collection result: ...
[RDR-ANIM] Summary: ...
```

Decision rule:

- if entry 28062 yields an exact DictionaryId/YCD and that YCD equals the selected candidate source path, the existing bake gate may legitimately become `ReadyForRsc7Bake=YES`;
- if it resolves to a different deer YCD, that authoritative source wins — do not force the old `tree_rub` candidate;
- if the exact fwClipSet has no direct DictionaryId/YCD, inspect its expanded Groups/Fallback structure and continue the authoritative chain without guessing.
