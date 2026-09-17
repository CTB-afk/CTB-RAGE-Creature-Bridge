# Current Status

Last updated: 2026-09-17

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For research history see [`RESEARCH_LOG.md`](RESEARCH_LOG.md). For exact pass/fail attempts see [`EXECUTION_LOG.md`](EXECUTION_LOG.md).

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.0-alpha**
- v0.7.0 result: **PARTIAL SUCCESS — exact `MotionTaskDataSetName=DEER` metadata record resolved**
- Current source checkpoint: **v0.7.1-alpha — pending local validation**
- Active area: **decode binary clip/motion/loco metadata and close the authoritative deer locomotion graph**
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

The candidate is valid deer animation content, but production bake remains blocked until the movement metadata graph proves the authoritative relationship to locomotion resources.

## v0.7.0 — verified metadata-content result

Ped metadata anchors remain:

```text
ClipDictionaryName = xkRBgQA_0x322DBB3B
MovementClipSet = NbzbDDA_0xBB22CDED
MotionTaskDataSetName = deer
```

The real v0.7.0 run decoded `MOTION_TASK_DATA_FILE` and found an exact record:

```text
Name = DEER
onFoot.Type = DEER_ON_FOOT
onFoot.FallClipSetHash = CLIPSET@CREATURES_MAMMAL@DEER@NORMAL@FALL
onFoot.QuadIdleNetworkName = DeerIdles
onFoot.IdleClipSets = DEER_TAIL / DEER_LEFT_EAR_IDLES / DEER_RIGHT_EAR_IDLES
onFoot.EyeIdleClipSetHash = DEER_EYES
inWater.SwimmingClipSetHash = CLIPSET@CREATURES_MAMMAL@DEER@SWIMMING@SURFACE
inWater.SwimmingClipSetBaseHash = CLIPSET@CREATURES_MAMMAL@DEER@SWIMMING@SURFACE@BASE
```

Metadata content summary:

```text
probed=19
loaded=4
hits=35
movementExact=NO
motionTaskExact=YES
errors=15
```

Interpretation:

- `MotionTaskDataSetName=deer` is now a confirmed authoritative metadata edge.
- The `DEER` record exposes `DEER_ON_FOOT`, `DeerIdles`, and deer-specific clip-set identifiers.
- The remaining errors are mainly binary `.ymt` resources that cannot be materialized with `GetFileXml()` directly.

Important binary resources still to decode:

```text
CLIP_SETS_FILE
update_4.rpf\x64\data\anim\clip_sets\clip_sets.ymt

MOTION_SETS_FILE
update_4.rpf\x64\data\anim\motion_sets\motion_sets.ymt

TASK_LOCO_FILE
update_4.rpf\x64\data\loco\collections\archetypes\animal.ymt
```

Detailed evidence: [`checkpoints/V0.7.0_PREFLIGHT_RESULT.md`](checkpoints/V0.7.0_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.1-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.1 adds:

- structured extraction of the exact `DEER` motion-task record;
- explicit reporting of `DEER_ON_FOOT`, `DeerIdles`, fall/idle/eye/swim clip-set identifiers and turn rates;
- binary metadata probing through CodeX `GetFileDataBag()`;
- binary metadata probing through `Rpf8FileManager.AnalyzeFile()` via reflection;
- bounded object-graph traversal for:
  - `MovementClipSet = 0xBB22CDED`
  - `DEER_ON_FOOT`
  - `DeerIdles`
  - exact deer clip-set identifiers from the authoritative motion-task record;
- source/CLR/object-path diagnostics for every hit;
- no change to the proven 311-bone RDR-FULL or target-species logic;
- `ReadyForRsc7Bake` remains closed until a deterministic edge is proven.

Build kit:

`CTB-CreatureBridge-EngineBuild-v0.7.1-alpha.zip`

SHA-256:

`c1ad5daad891d18a77202acb11eb95401f31f1f7c751eeebaa0fc8d4c5aac805`

## Immediate next test

Build v0.7.1 against the local CodeX tree and run the same Golden Deer preflight. Capture especially:

```text
[RDR-ANIM] motion-task-exact ...
[RDR-ANIM] movement-object-hit ...
[RDR-ANIM] movement-object-error ...
[RDR-ANIM] Movement metadata object result: ...
[RDR-ANIM] Summary: ...
```

## Next major sequence

`DEER motion-task record`
→ binary `clip_sets / motion_sets / TASK_LOCO` graph
→ deterministic deer locomotion resource edge
→ first RDR2 AnimationIR / RSC7 YCD bake
→ reopen/inspect YCD
→ apply to 311-bone RDR-FULL deer
→ visual deformation/root-motion validation
→ idle/walk/trot/run/sprint
→ materials/fur
→ physics/ragdoll
→ BehaviorIR / hunting / interactions / FiveM networking
