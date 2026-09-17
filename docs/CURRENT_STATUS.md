# Current Status

Last updated: 2026-09-17

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For research history see [`RESEARCH_LOG.md`](RESEARCH_LOG.md). For exact pass/fail attempts see [`EXECUTION_LOG.md`](EXECUTION_LOG.md).

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.2-alpha**
- v0.7.2 result: **PARTIAL SUCCESS — exact binary `fwClipSet` and TASK_LOCO structures recovered; RSC7 bake still blocked**
- Current source checkpoint: **v0.7.3-alpha — pending local validation**
- Active area: **semantic decode of `fwClipSet`, `MotionTypes`, and `Loco__MotionReference` child fields**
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

## v0.7.2 — verified DataBag entry reconstruction

The real v0.7.2 run completed with `WEIGHT PREFLIGHT SUCCESS`.

Entry-context summary:

```text
probed=15
contexts=15
highSignal=3
errors=0
```

Three high-signal `CLIP_SETS_FILE` entries correlate directly with genuine deer locomotion-adjacent YCD names:

```text
index=1831
amb_creature_mammal@world_deer_grazing_wanders@wander_d@walk_exit

index=1921
amb_creature_mammal@world_deer_grazing_wanders@wander_a@walk_enter

index=2476
amb_creature_mammal@world_deer_grazing_wanders@wander_c@walk_exit
```

Each contains an `Item` decoded as CodeX class `fwClipSet` with nine schema entries.

More important, two decoded `TASK_LOCO_FILE` entries in `animal.ymt` now expose the actual animal-locomotion structure:

```text
MotionTaskDataSetName hash = 0x31E50E10
resolved string = deer
FilterSetId = creature_mammal
MotionTypes = array/object
motion-reference field type = Loco__MotionReference[]
```

Observed relevant TASK_LOCO entry indices:

```text
40
68
```

Entry `68` has a `FallbackName` equal to the name/hash of entry `40`, giving us an explicit fallback/inheritance relation between two deer locomotion archetype records.

### What v0.7.2 proves

- binary `clip_sets.ymt` lookup reaches real `fwClipSet` objects;
- binary `animal.ymt` lookup reaches real deer locomotion archetype records;
- the exact `deer` motion-task identity is embedded in those records;
- the records contain `MotionTypes` and `Loco__MotionReference[]` children;
- remaining work is semantic child-value extraction rather than archive access or binary decoding.

Detailed evidence: [`checkpoints/V0.7.2_PREFLIGHT_RESULT.md`](checkpoints/V0.7.2_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.3-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.3 replaces the generic reflection dump for focused movement entries with a semantic DataBag walker:

- traverse `AllValues` using resolved schema field names;
- recurse into the actual field `Value`;
- skip `Class`, `Schema`, `FieldsLookup`, `Objects`, `IndexInfo`, offsets and unknown bookkeeping;
- preserve CodeX hash wrappers as resolved string + hash/hex/decimal evidence;
- persist `SemanticScalars` for each movement entry context;
- add `SemanticHighSignal` and `ExactMovementClipSetSemanticHit` flags;
- emit `[RDR-ANIM] movement-entry-semantic ...` diagnostics;
- summary adds `semanticHighSignal` and `movementSemanticExact`;
- update the stale diagnostic version label to v0.7.3;
- keep the production bake gate closed.

Build kit:

`CTB-CreatureBridge-EngineBuild-v0.7.3-alpha.zip`

SHA-256:

`2bf03e3ab13cba46171f5c1bf81551531f31354edabf4b6f87a0a21d91105d1d`

Source patch SHA-256:

`d51d10dfc5b287f465fba288daa752a8bd19af891bbec21c465d628289d7336b`

## Immediate next test

Build v0.7.3 against the local CodeX tree and run the same Golden Deer preflight. Capture especially:

```text
[RDR-ANIM] movement-entry-semantic ...
[RDR-ANIM] Movement entry context result: ...
[RDR-ANIM] Summary: ...
```

The key fields in the context summary are now:

```text
semanticHighSignal=...
movementSemanticExact=YES|NO
```

The useful exit condition is a deterministic chain such as:

```text
DEER / DEER_ON_FOOT
-> TASK_LOCO deer archetype
-> MotionType / Loco__MotionReference
-> fwClipSet / dictionary reference
-> genuine deer locomotion YCD
```

## Next major sequence

`DEER motion-task record`
→ semantic TASK_LOCO motion-reference decode
→ semantic fwClipSet decode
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
