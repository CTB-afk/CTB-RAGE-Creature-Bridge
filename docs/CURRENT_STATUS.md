# Current Status

Last updated: 2026-09-17

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For research history see [`RESEARCH_LOG.md`](RESEARCH_LOG.md). For exact pass/fail attempts see [`EXECUTION_LOG.md`](EXECUTION_LOG.md).

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.1-alpha**
- v0.7.1 result: **SUCCESS for binary metadata object decoding / DEER task-chain discovery; RSC7 bake still blocked**
- Current source checkpoint: **v0.7.2-alpha — pending local validation**
- Active area: **reconstruct full sibling context around exact binary DataBag deer entries and close the authoritative locomotion graph**
- Production RSC7 YCD bake: **still blocked intentionally**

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

This is valid deer animation content, but production bake remains blocked until the movement metadata graph proves the authoritative relationship to the actual locomotion resource.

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

## v0.7.1 — verified binary object graph

The real v0.7.1 run completed with `WEIGHT PREFLIGHT SUCCESS`.

Exact task record remained healthy:

```text
motion-task-exact
name=DEER
type=DEER_ON_FOOT
idleNetwork=DeerIdles
```

Binary metadata object result:

```text
sources=15
roots=30
hits=15
movementExact=NO
taskChain=YES
errors=0
```

Important result: CodeX `GetFileDataBag()` successfully decoded the binary YMT resources that failed direct XML conversion.

Examples found in `CLIP_SETS_FILE`:

```text
amb_creature_mammal@world_deer_drinking@idle0
amb_creature_mammal@world_deer_grazing_wanders@wander_d@walk_exit
amb_creature_mammal@world_deer_grazing_wanders@wander_a@walk_enter
amb_creature_mammal@world_deer_grazing_wanders@wander_c@walk_exit
face_creatures@deer@base
```

`TASK_LOCO_FILE` also exposed decoded entries containing `deer`.

### Interpretation

- binary metadata decoding is now proven;
- the exact DEER motion-task record and binary clip/loco resources are in the same diagnostic pipeline;
- the remaining problem is structural, not file access;
- the current walker only reported matching leaf values, so sibling fields that may contain the actual network/motion/clip references were not captured;
- `MovementClipSet=0xBB22CDED` still did not appear as an exact object value.

Detailed evidence: [`checkpoints/V0.7.1_PREFLIGHT_RESULT.md`](checkpoints/V0.7.1_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.2-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.2 adds binary DataBag entry-context reconstruction:

- parse the exact top-level entry index from each v0.7.1 `movement-object-hit` path;
- reopen the corresponding DataBag entry;
- flatten all bounded public scalar sibling values, not only members whose names look like hashes/motion fields;
- persist structured `MovementMetadataEntryContexts`;
- mark high-signal entries that contain:
  - `DEER_ON_FOOT`
  - `DeerIdles`
  - `CLIPSET@CREATURES_MAMMAL@DEER...`
  - a known target-deer locomotion YCD name;
- emit `movement-entry-context` diagnostics and a final `Movement entry context result` summary;
- preserve the 311-bone RDR-FULL path, target-species lock and RSC8 decoder unchanged;
- keep `ReadyForRsc7Bake=NO` until a deterministic resource edge is proven.

Build kit:

`CTB-CreatureBridge-EngineBuild-v0.7.2-alpha.zip`

SHA-256:

`b20af9ed3aa057e40cefaa2c3b856a437c7a7468e1b48027b4b4cc4d9ac2e297`

## Immediate next test

Build v0.7.2 against the local CodeX tree and run the same Golden Deer preflight. Capture especially:

```text
[RDR-ANIM] motion-task-exact ...
[RDR-ANIM] movement-object-hit ...
[RDR-ANIM] movement-entry-context ...
[RDR-ANIM] Movement entry context result: ...
[RDR-ANIM] Summary: ...
```

The useful exit condition is **not just finding another `deer` string**. The sibling context must reveal a deterministic referenced name/hash/network/motion set that can be followed to the true locomotion dictionaries/YCDs.

## Next major sequence

`DEER motion-task record`
→ decoded binary TASK_LOCO / CLIP_SETS entry context
→ deterministic movement/network/clip-set edge
→ authoritative deer locomotion resource graph
→ first RDR2 AnimationIR / RSC7 YCD bake
→ reopen/inspect YCD
→ apply to 311-bone RDR-FULL deer
→ visual deformation/root-motion validation
→ idle/walk/trot/run/sprint
→ materials/fur
→ physics/ragdoll
→ BehaviorIR / hunting / interactions / FiveM networking
