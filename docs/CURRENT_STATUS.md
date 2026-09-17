# Current Status

Last updated: 2026-09-18

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.7-alpha**
- v0.7.7 result: **PARTIAL SUCCESS — named motion-network probe completed cleanly; readable DataFile type/path selection did not expose the authoritative network edge**
- Current source checkpoint: **v0.7.8-alpha — pending local validation**
- Active area: **exact DEER task-record expansion + global raw enabled-DataFile string/hash scan**
- Production RSC7 YCD bake: **still blocked intentionally**

## Golden Deer — stable proven state

- logical ped: `A_C_Deer_01`
- MetaPed type: `MPT_ANIMAL`
- runtime composite skeleton: **311 bones**
- visible assembly: **4 LODs / 7 models / 9 meshes / 9,052 vertices**
- source index -> exported index: **1:1**
- semantic skeleton collapse: **0**
- RDR-FULL YDR succeeds
- selected target-deer animation remains correct
- RSC8 decoder remains healthy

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

The remaining blocker is authoritative metadata mapping to the selected candidate's exact YCD path.

## Verified metadata anchors

Ped metadata:

```text
MovementClipSet = NbzbDDA_0xBB22CDED
MotionTaskDataSetName = deer
```

Exact DEER motion-task record:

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
```

TASK_LOCO:

```text
deer hash = 0x31E50E10
FilterSetId = creature_mammal
Loco__MotionReference[] = present
```

## v0.7.7 — verified real result

The local run completed with `WEIGHT PREFLIGHT SUCCESS` and preserved target deer selection plus 48/48 finite decode.

Named network tokens:

```text
DeerIdles              = 0xC9B3D637
MotionSwimming_Mammal  = 0x7CA58009
DEER_ON_FOOT           = 0x15B7AC77
```

Network probe result:

```text
tokens=4
types=4
files=15
entries=5,429
directHits=0
exactHits=0
errors=0
```

The two previous `creature` MOTION_SETS profiles were fully sampled and are actually:

```text
@creatures_reptile@snake@normal
@creatures_reptile_low_lod@snake@normal
```

They are therefore rejected as deer-locomotion evidence.

### What v0.7.7 proves

The tested heuristic is not sufficient:

```text
readable network/loco/graph/state DataFile type/path selection
  -> no exact DeerIdles / MotionSwimming_Mammal / DEER_ON_FOOT semantic hit
```

This is a clean relationship-model negative result, not a decoder/archive failure (`errors=0`). Relevant resources may use unresolved DataFile type labels or store identifiers only in raw binary form.

Detailed evidence: [`checkpoints/V0.7.7_PREFLIGHT_RESULT.md`](checkpoints/V0.7.7_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.8-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.8 removes the readable DataFile type/path assumption:

- capture **all leaf fields** from the exact DEER `MOTION_TASK_DATA_FILE` record;
- resolve and capture the exact DEER `PED_TASK_DATA_FILE` record;
- emit high-signal `motion-task-ref` and `ped-task-ref` fields;
- keep the v0.7.7 semantic network probe and additionally print every candidate file path;
- enumerate every enabled DataFile entry independent of type/path naming;
- scan raw bytes for exact authoritative strings and Jenk hashes;
- include motion-network identifiers plus deer clip-set/task anchors;
- distinguish source/self hits from downstream hits;
- DataBag-decode only raw-hit files and record exact field-level semantic context;
- cap the diagnostic scan at 24,000 candidate files, 64 MiB per file and 1.5 GiB total;
- keep all new evidence diagnostic-only.

Expected diagnostics:

```text
[RDR-ANIM] motion-task-ref ...
[RDR-ANIM] ped-task-exact ...
[RDR-ANIM] ped-task-ref ...
[RDR-ANIM] movement-network-file ...
[RDR-ANIM] Global raw metadata probe: ...
[RDR-ANIM] raw-reference-token ...
[RDR-ANIM] raw-reference-hit ...
[RDR-ANIM] raw-reference-semantic ...
[RDR-ANIM] Global raw metadata result: ...
[RDR-ANIM] Summary: ...
```

Build kit SHA-256:

`8615d1a57e9461cb86ac3727147834110cb424bf1262522687be3c0a69605e2c`

Source patch SHA-256:

`c7d6ef885416811ea6eb0d3de6a0a1e92bb33057dcf56106accb5f4a69b38295`

Snapshot: `snapshots/v0.7.8-alpha/README.md`.

## Immediate next test

Build v0.7.8 against the local CodeX tree and run the same Golden Deer preflight.

Decision rule:

- source/self hits in `motiontaskdata.meta` or `taskdata.meta` are expected and do not prove a downstream edge;
- if a downstream raw hit exists, inspect its exact DataBag field context before promoting the relationship;
- if no downstream hits exist across all enabled DataFiles, stop DataFile hash guessing and move the resolver into the relevant stream/resource family;
- do not open production RSC7 YCD bake until a deterministic authoritative chain reaches the exact selected YCD.
