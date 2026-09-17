# Current Status

Last updated: 2026-09-17

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.5-alpha**
- v0.7.5 result: **PARTIAL SUCCESS — local TASK_LOCO selector graph confirmed; first-order external semantic-hash hypothesis rejected**
- Current source checkpoint: **v0.7.6-alpha — pending local validation**
- Active area: **second-order TASK_LOCO graph traversal + MOTION_SETS semantic profiling**
- Production RSC7 YCD bake: **still blocked intentionally**

## Golden Deer — stable proven state

- logical ped: `A_C_Deer_01`
- MetaPed type: `MPT_ANIMAL`
- runtime composite skeleton: **311 bones**
- visible assembly: **4 LODs / 7 models / 9 meshes / 9,052 vertices**
- source index -> exported index: **1:1**
- semantic skeleton collapse: **0**
- RDR-FULL YDR succeeds
- target-species animation selection remains correct
- RSC8 decoder remains healthy

### Top-4 skin constraint

- vertices with >4 source influences: 2,127 / 9,052
- total omitted normalized source weight: 146.215691
- average omitted weight per vertex: ~0.016153
- maximum local per-vertex loss: ~0.325490

## Animation status

```text
selected = pack:/mammal_q5@deer@0_1.anim
TargetAnimalMatch = true
Decode probe = 48/48 finite
LocomotionCandidateReady = true
ReadyForRsc7Bake = false
```

The remaining blocker is authoritative metadata mapping to the selected candidate's exact YCD path, not species identity, geometry, skeleton preservation or decoder health.

## Verified metadata anchors

Ped metadata:

```text
MovementClipSet = NbzbDDA_0xBB22CDED
MotionTaskDataSetName = deer
```

Exact motion-task record:

```text
Name = DEER
onFoot.Type = DEER_ON_FOOT
onFoot.QuadIdleNetworkName = DeerIdles
onFoot.FallClipSetHash = CLIPSET@CREATURES_MAMMAL@DEER@NORMAL@FALL
onFoot.IdleClipSets = DEER_TAIL / DEER_LEFT_EAR_IDLES / DEER_RIGHT_EAR_IDLES
onFoot.EyeIdleClipSetHash = DEER_EYES
inWater.SwimmingClipSetHash = CLIPSET@CREATURES_MAMMAL@DEER@SWIMMING@SURFACE
```

Binary/semantic TASK_LOCO evidence:

```text
deer hash = 0x31E50E10
FilterSetId = creature_mammal
Loco__MotionReference[] = present
```

Example first-order reference pairs:

```text
CollectionIdentifier = 0xAA72CC3D
selector/reference    = 0x1EC01CE0

CollectionIdentifier = 0xB791301D
selector/reference    = 0x2187B493
```

The same authoritative TASK_LOCO record exposes gait/motion keys including `idle`, `walk`, `trot`, `canter`, `gallop` and controller groups for walk/jog/run/sprint.

## v0.7.5 — verified real result

The local run completed with `WEIGHT PREFLIGHT SUCCESS`.

```text
seeds = 24
motionKeys = 754
clipKeys = 11,991
semanticTargets = 25
localSelectorHits = 6
motionScanned = 754
motionSemanticHits = 0
clipScanned = 78
clipSemanticHits = 0
links = 0
authoritativeYcd = NO
ycdMatches = 0
errors = 0
```

### What v0.7.5 proves

Several selector hashes are internal identifiers inside the same TASK_LOCO record:

```text
0x1EC01CE0 -> local TASK_LOCO map keys
0x2187B493 -> Controllers key
0x4F485502 -> local normal-state hash
0x86E63FC0 -> nested local map key
```

This strengthens the model:

```text
DEER TASK_LOCO
  -> Loco__MotionReference
  -> local selector/collection graph
  -> descendant motion/state keys
  -> next resource layer
```

### Rejected relation

The verified first-order hashes and the Ped `MovementClipSet=0xBB22CDED` semantic target did **not** occur inside the semantic values of all 754 MOTION_SETS entries or the 78 bounded target-deer CLIP_SETS entries.

So the tested relationship is rejected:

```text
first-order TASK_LOCO reference hash
  != direct MOTION_SETS semantic value
  != direct target-deer CLIP_SETS semantic value
```

No DataBag/archive/decoder error occurred; the result is a relationship-model negative result with `errors=0`.

Detailed evidence: [`checkpoints/V0.7.5_PREFLIGHT_RESULT.md`](checkpoints/V0.7.5_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.6-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.6 follows the now-proven local selector graph one step deeper:

- collect descendant `Key` hashes under exact local selector branches;
- separately collect TASK_LOCO motion-type/gait map keys;
- test derived hashes against MOTION_SETS and CLIP_SETS top-level keys;
- search all MOTION_SETS semantic values for derived hashes;
- search target-deer CLIP_SETS semantic values for derived hashes;
- rank real MOTION_SETS entries by deer/mammal/creature/gait text and exact CLIP_SETS key intersections;
- persist derived seeds and motion profiles in the animation JSON report;
- keep all derived/second-order results **diagnostic-only** in this checkpoint.

Expected new diagnostics:

```text
[RDR-ANIM] movement-xref-derived ...
[RDR-ANIM] movement-xref-derived-top ...
[RDR-ANIM] movement-xref-derived-semantic-hit ...
[RDR-ANIM] movement-xref-motion-profile ...
[RDR-ANIM] Movement reference xref result: ...
```

New xref summary fields:

```text
derivedSeeds
derivedTopMotion
derivedTopClip
derivedMotionHits
derivedClipHits
motionProfiles
```

Build kit SHA-256:

`f4b0ecde3c9c8087a2977cb6e3e42cd57d62d6da6f46fa805af2f76415c6d204`

Source patch SHA-256:

`54db67f9092eb92dd479a92a577df9f9acb2dc7fce36321bba5f06058aba4f8c`

Snapshot: `snapshots/v0.7.6-alpha/README.md`.

## Immediate next test

Build v0.7.6 locally and run the same Golden Deer preflight.

Decision rule:

- if derived exact intersections appear, inspect the exact metadata field/entry meaning before promoting any edge;
- if all derived intersections remain zero, stop direct hash-matching experiments and decode the collection/selector relationship itself;
- do not start production RSC7 YCD bake until a deterministic authoritative chain is established.
