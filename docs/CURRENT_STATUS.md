# Current Status

Last updated: 2026-09-17

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.6-alpha**
- v0.7.6 result: **PARTIAL SUCCESS — second-order TASK_LOCO graph extracted; direct second-order resource-ID model rejected**
- Current source checkpoint: **v0.7.7-alpha — pending local validation**
- Active area: **motion-network resource discovery (`DeerIdles` / `MotionSwimming_Mammal`) + detailed MOTION_SETS schema capture**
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

## v0.7.6 — verified real result

The local run completed with `WEIGHT PREFLIGHT SUCCESS`.

```text
seeds=24
motionKeys=754
clipKeys=11,991
semanticTargets=25
localSelectorHits=6
derivedSeeds=30
derivedTopMotion=0
derivedTopClip=0
motionScanned=754
motionSemanticHits=0
derivedMotionHits=0
clipScanned=78
clipSemanticHits=0
derivedClipHits=2
motionProfiles=2
links=0
authoritativeYcd=NO
ycdMatches=0
errors=0
```

### What v0.7.6 proves

The local TASK_LOCO selector traversal works: 30 second-order keys were extracted from real child/motion-type branches.

However, none of those keys resolved to MOTION_SETS top-level keys or semantic values, and none resolved to CLIP_SETS top-level keys.

The only two CLIP_SETS semantic hits were `0x83504C9C`, which is the literal state key `walk`, inside unrelated human wander clip sets. Therefore readable gait hashes such as `walk` are generic state labels rather than the missing creature resource identifier.

Two MOTION_SETS profiles contained a generic `creature` signal, but both had:

```text
clipKeyIntersections = 0
firstOrderHits = 0
derivedHits = 0
```

Detailed evidence: [`checkpoints/V0.7.6_PREFLIGHT_RESULT.md`](checkpoints/V0.7.6_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.7-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.7 pivots away from generic gait hashes and follows the other authoritative edge from `motiontaskdata.meta`:

```text
DeerIdles
MotionSwimming_Mammal
DEER_ON_FOOT
```

It:

- computes exact Jenk hashes for these network/type identifiers;
- enumerates enabled DataFileMgr families and paths that look like network/loco/graph/state/blend/move resources;
- records exact direct file/path/name/hash matches;
- DataBag-decodes a bounded set of relevant resources and searches semantic values for exact network string/hash hits;
- records entry key, field paths and bounded semantic context for each hit;
- persists `SignalScalars` and bounded `SemanticScalars` for the ranked `creature` MOTION_SETS profiles;
- keeps all network results diagnostic-only.

Expected diagnostics:

```text
[RDR-ANIM] Motion network probe:
[RDR-ANIM] movement-network-token ...
[RDR-ANIM] movement-network-type ...
[RDR-ANIM] movement-network-direct ...
[RDR-ANIM] movement-network-hit ...
[RDR-ANIM] Motion network result: ...
[RDR-ANIM] movement-xref-motion-profile-detail ...
[RDR-ANIM] Summary: ...
```

Build kit SHA-256:

`dd811ddc61fd7aa654e340b522c2cbf0528b163f699a01e55735c69cf60b60a9`

Source patch SHA-256:

`522ed7b432a2e06f1b765ac285518bb3746e046fc18893d1d51fac37cc580080`

Snapshot: `snapshots/v0.7.7-alpha/README.md`.

## Immediate next test

Build v0.7.7 against the local CodeX tree and run the same Golden Deer preflight.

Decision rule:

- if `DeerIdles` or `MotionSwimming_Mammal` resolves inside a concrete data-file family, decode that exact schema and follow its references;
- if no network hit exists, use `movement-xref-motion-profile-detail` to decode the actual `creature` MOTION_SETS field structure;
- do not open production RSC7 YCD bake until a deterministic authoritative chain reaches the exact selected YCD.
