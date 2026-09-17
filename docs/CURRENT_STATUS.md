# Current Status

Last updated: 2026-09-17

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.4-alpha**
- v0.7.4 result: **PARTIAL SUCCESS / top-level TASK_LOCO -> MOTION_SETS/CLIP_SETS key hypothesis rejected**
- Current source checkpoint: **v0.7.5-alpha — pending local validation**
- Active area: **nested semantic movement-reference resolution**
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

The remaining gate is deterministic metadata authority for the selected candidate's exact YCD path.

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

Example verified reference pairs:

```text
CollectionIdentifier = 0xAA72CC3D
selector/reference    = 0x1EC01CE0

CollectionIdentifier = 0xB791301D
selector/reference    = 0x2187B493
```

The same TASK_LOCO semantic graph exposes movement/gait keys such as `idle`, `walk`, `trot`, `canter`, and `gallop`, plus walk/jog/run/sprint controller groups.

## v0.7.4 — verified real result

The real local run completed with `WEIGHT PREFLIGHT SUCCESS`.

Exact xref result:

```text
TASK_LOCO seeds        = 24
MOTION_SETS top keys   = 754
CLIP_SETS top keys     = 11,991
links                  = 0
authoritativeYcd       = NO
ycdMatches             = 0
errors                 = 0
```

This rejects the specific v0.7.4 relationship assumption:

```text
TASK_LOCO reference hash != direct MOTION_SETS top-level key
TASK_LOCO reference hash != direct CLIP_SETS top-level key
```

No archive/DataBag/decoder error occurred. The failure is at the relationship-model layer, so the next step is to inspect semantic child values rather than guess another physical hash mapping.

Additional evidence from the same TASK_LOCO record shows that some selector hashes reappear locally inside the record itself, e.g. `0x1EC01CE0`, `0x2187B493`, and `0x86E63FC0`. This means at least part of `Loco__MotionReference` is an internal TASK_LOCO graph.

Detailed evidence: [`checkpoints/V0.7.4_PREFLIGHT_RESULT.md`](checkpoints/V0.7.4_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.5-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.5 expands the resolver one layer deeper:

- preserve the rejected v0.7.4 top-level-key test as measurable history;
- resolve selector hashes back inside the same TASK_LOCO semantic graph and report local selector hits;
- include the exact Ped `MovementClipSet=0xBB22CDED` as a semantic target without assuming it is a file/YCD hash;
- scan semantic values of all MOTION_SETS entries for exact verified reference hashes;
- record exact field paths for semantic hits;
- follow exact semantic hashes from matched MOTION_SETS entries into CLIP_SETS top-level keys;
- correlate resolved target-deer `fwClipSet` dictionary names to discovered real deer YCD paths;
- if the stronger motion route does not resolve, scan only target-deer CLIP_SETS entries for exact semantic hits;
- keep `ReadyForRsc7Bake` false unless the chain reaches `SelectedCandidate.SourcePath` exactly.

Expected diagnostics:

```text
[RDR-ANIM] movement-xref-local-selector ...
[RDR-ANIM] movement-xref-semantic-hit ...
[RDR-ANIM] movement-xref-link ...
[RDR-ANIM] Movement reference xref result: ...
[RDR-ANIM] Summary: ...
```

Build kit SHA-256:

`7cd32478942537f968a3ae1f2a30456a454a302332c5569bc62b42853ed375b6`

Source patch SHA-256:

`ff2396a96e935a15b3149c1a731625c8f11bd2763edf854870e86ad653b6c363`

Snapshot: `snapshots/v0.7.5-alpha/README.md`.

## Immediate next test

Build v0.7.5 against the local CodeX tree and run the same Golden Deer preflight.

Key result fields:

```text
semanticTargets=...
localSelectorHits=...
motionScanned=...
motionSemanticHits=...
clipScanned=...
clipSemanticHits=...
authoritativeYcd=YES|NO
readyForRsc7Bake=YES|NO
```

If an exact metadata chain reaches the selected candidate's exact YCD path, the next stage is the first RDR2 AnimationIR -> GTA RSC7 YCD bake. If not, the logged semantic-hit layer determines the next resolver step without inventing a new hash relationship.
