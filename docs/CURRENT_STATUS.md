# Current Status

Last updated: 2026-09-17

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For research history see [`RESEARCH_LOG.md`](RESEARCH_LOG.md). For exact pass/fail attempts see [`EXECUTION_LOG.md`](EXECUTION_LOG.md).

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.3-alpha**
- v0.7.3 result: **SUCCESS for semantic DataBag decode / exact TASK_LOCO motion-reference discovery; RSC7 bake still blocked**
- Current source checkpoint: **v0.7.4-alpha — pending local validation**
- Active area: **exact TASK_LOCO -> MOTION_SETS -> CLIP_SETS -> deer YCD cross-linking**
- Production RSC7 YCD bake: **still blocked intentionally until the exact metadata chain reaches the selected candidate YCD**

## Golden Deer — stable proven state

- logical ped: `A_C_Deer_01`
- MetaPed type: `MPT_ANIMAL`
- runtime composite skeleton: **311 bones**
- visible assembly: **4 LODs / 7 models / 9 meshes / 9,052 vertices**
- source index -> exported index: 1:1
- semantic skeleton collapse: 0
- RDR-FULL YDR succeeds
- target-species animation selection remains correct
- RSC8 decoder remains healthy

### Top-4 skin constraint

- vertices with >4 source influences: 2,127 / 9,052
- total omitted normalized source weight: 146.215691
- average omitted weight per vertex: ~0.016153
- maximum local per-vertex loss: ~0.325490

## Animation status

Current selected candidate remains:

```text
pack:/mammal_q5@deer@0_1.anim
TargetAnimalMatch = true
Decode probe = 48/48 finite
LocomotionCandidateReady = true
ReadyForRsc7Bake = false
```

This is valid deer animation content. The remaining gate is not decoder health or species identity; it is deterministic metadata authority for the exact source YCD.

## Verified metadata chain so far

Ped metadata anchors:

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

## v0.7.3 — verified semantic metadata result

The real v0.7.3 run completed with `WEIGHT PREFLIGHT SUCCESS`.

Semantic context summary:

```text
probed=15
contexts=15
highSignal=4
semanticHighSignal=4
movementSemanticExact=NO
errors=0
```

### CLIP_SETS semantics

The semantic walker now exposes real `fwClipSet` fields rather than schema bookkeeping. Examples include:

```text
amb_creature_mammal@world_deer_drinking@idle0
  -> item key = idle_d
  -> DictId = same deer dictionary

amb_creature_mammal@world_deer_grazing_wanders@wander_d@walk_exit
  -> item key = exit
  -> DictId = same dictionary

amb_creature_mammal@world_deer_grazing_wanders@wander_a@walk_enter
  -> item key = enter
  -> DictId = same dictionary

amb_creature_mammal@world_deer_grazing_wanders@wander_c@walk_exit
  -> item key = exit
  -> DictId = same dictionary
```

### TASK_LOCO semantics

The authoritative deer `animal.ymt` records now expose semantic `Loco__MotionReference[]` children.

Verified values include:

```text
MotionTaskDataSetName/deer hash = 0x31E50E10
FilterSetId = creature_mammal
Loco__MotionReference[] = present
```

Example exact reference pairs:

```text
CollectionIdentifier = 0xAA72CC3D
paired reference      = 0x1EC01CE0

CollectionIdentifier = 0xB791301D
paired reference      = 0x2187B493
```

The same graph exposes movement/gait keys including:

```text
idle
walk
trot
canter
gallop
```

and controller parameter groups for walk/jog/run/sprint. The previously verified fallback edge from TASK_LOCO entry 68 to entry 40 remains intact.

### What v0.7.3 proves

- semantic DataBag child decoding works against real RDR2 metadata;
- real `fwClipSet` child fields and dictionary IDs are visible;
- the DEER TASK_LOCO record supplies concrete `Loco__MotionReference` hashes that can be followed as graph edges;
- the active blocker is now **cross-link resolution**, not binary parsing or semantic decoding.

`MovementClipSet=0xBB22CDED` still does not occur as an exact semantic metadata value, so that route remains unproven and the bake gate correctly stays closed.

Detailed evidence: [`checkpoints/V0.7.3_PREFLIGHT_RESULT.md`](checkpoints/V0.7.3_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.4-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.4 adds an exact metadata cross-link resolver:

- extract exact `CollectionIdentifier` and paired reference/selector hashes only from verified deer `Loco__MotionReference` semantics;
- build exact top-level key indexes for `MOTION_SETS_FILE` and `CLIP_SETS_FILE`;
- resolve TASK_LOCO reference hashes into exact motion-set entries;
- semantic-decode the resolved motion-set entries;
- intersect exact motion-set semantic hashes with exact clip-set keys;
- semantic-decode the resulting `fwClipSet` entries;
- correlate resolved dictionary names with already discovered target-deer locomotion YCDs;
- persist the reference seeds, cross-links, resolved YCD matches and errors in the animation report;
- preserve all existing ClipDictionaryName / MovementClipSet authority checks;
- add a strict TASK_LOCO authority route that can open `ReadyForRsc7Bake` only if the exact metadata chain resolves to `SelectedCandidate.SourcePath`.

Expected diagnostics:

```text
[RDR-ANIM] Movement reference xref: ...
[RDR-ANIM] movement-xref-seed ...
[RDR-ANIM] movement-xref-index ...
[RDR-ANIM] movement-xref-link ...
[RDR-ANIM] Movement reference xref result: ...
[RDR-ANIM] Summary: ...
```

Build kit:

`CTB-CreatureBridge-EngineBuild-v0.7.4-alpha.zip`

SHA-256:

`34c26b3993ad4d207e090f83b1920ccbc9f5fcabbbaf98e5019811ff0fc464ec`

Source patch SHA-256:

`40d12b8bd0775a6fd0d8effb30ce74f220de2f137e477dd169e041adfe59f501`

## Immediate next test

Build v0.7.4 against the owner's local CodeX tree and run the same Golden Deer preflight.

Useful success condition:

```text
Movement reference xref result: ... authoritativeYcd=YES ...
...
readyForRsc7Bake=YES
```

This is valid only if the logged exact reference chain reaches the **same YCD path** as the selected candidate. If the first exact hop fails, record that failure and expand the index at that specific layer rather than guessing another hash.

## Next major sequence

`DEER motion-task record`
→ TASK_LOCO `Loco__MotionReference`
→ exact MOTION_SETS cross-link
→ exact CLIP_SETS cross-link
→ authoritative deer locomotion YCD
→ first RDR2 AnimationIR / RSC7 YCD bake
→ reopen/inspect YCD
→ apply to 311-bone RDR-FULL deer
→ visual deformation/root-motion validation
→ idle/walk/trot/run/sprint
→ materials/fur
→ physics/ragdoll
→ BehaviorIR / hunting / interactions / FiveM networking
