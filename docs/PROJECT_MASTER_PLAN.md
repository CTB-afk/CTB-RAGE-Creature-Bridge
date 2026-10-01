# CTB RAGE Creature Bridge — Project Master Plan

Last updated: 2026-09-17

This document is the high-level source of truth for the full CTB RAGE Creature Bridge program. It captures the project goal, proven technical findings, current constraints, quality rules, active work, and the end-to-end plan from RDR2 source assets to a production FiveM creature runtime.

## 1. Mission

Build a reusable, high-fidelity **RDR2 -> GTA V / FiveM creature bridge**.

The project is not a one-off deer converter. The target is a framework that can accept a supported RDR2 creature and preserve as much of the original creature as the GTA/FiveM runtime can host:

- visible geometry and LODs;
- original composite skeleton structure;
- skinning and deformation quality;
- RDR2 animations;
- materials, textures and fur;
- collision, fragment and ragdoll behavior;
- animal behavior / AI;
- hunting, carcass and skinning lifecycle;
- pickup, carry and horse interactions;
- multiplayer/FiveM synchronization.

Long-term flow:

```text
RDR2 creature id
 -> archive / metadata discovery
 -> MetaPed assembly
 -> canonical creature data
 -> geometry + skeleton + skin translation
 -> animation discovery + bake
 -> materials / textures / fur
 -> physics / fragment / ragdoll
 -> behavior + interactions
 -> FiveM runtime packaging
 -> regression validation
```

## 2. Core architecture decision: RDR2-first

The preferred architecture is **RDR2-first**.

GTA V is primarily the target runtime/container. The converter should not force every RDR creature onto an existing GTA animal skeleton when that would destroy the source creature's proportions, deformation or animation semantics.

Preferred path:

```text
RDR2 / RSC8
  -> logical creature / MetaPed
  -> assembled source Piece
  -> full source skeleton
  -> source skin weights
  -> AnimationIR / MaterialIR / PhysicsIR / BehaviorIR
  -> GTA / RSC7 encoders
  -> FiveM runtime
```

Fallback/research paths remain useful:

- **GTA75** — retarget RDR deer to GTA deer skeleton; useful for proving the conversion pipeline.
- **Hybrid** — GTA base skeleton plus selected RDR extra bones; useful for studying deformation retention.
- **RDR-FULL** — preferred path; preserve the full assembled RDR skeleton and convert it to RSC7.

## 3. Golden regression creature: deer

The deer is the first end-to-end regression target.

### Proven source relationship

```text
PED_METADATA_FILE
 -> A_C_Deer_01
 -> FragName = META_Base_Deer_01
 -> MetaPed definition
 -> outfits / explicitAssets
 -> AssetOwnerMap
 -> YDD / YTD / YLD
 -> assembled visible Piece
```

Critical lesson: `meta_base_deer_01.yft` is not the visible deer body. It is a small base/helper fragment.

### Verified assembled deer metrics

- logical ped: `A_C_Deer_01`
- MetaPed type: `MPT_ANIMAL`
- outfits: 6
- runtime composite skeleton: 311 bones
- source LODs: 4
- models: 7
- meshes: 9
- vertices: 9,052
- explicit drawable assets: 83
- resolved YDD owners: 83
- texture references: 249
- cloth references: 0

## 4. Geometry / skin research results

### Base-fragment proof

The early 25-vertex `meta_base_deer_01.yft` geometry proved the first RSC8 -> RSC7 skin/geometry path, but must never be treated as the visible deer.

### Indexed skin semantics

RDR2 may expose repeated indexed skin semantics such as:

- `BLENDWEIGHTS0..3`
- `BLENDINDICES0..3`

The bridge aggregates them into canonical source weights before target encoding.

### Fur / auxiliary vertex channels

RDR2 deer fur geometry can contain `TANGENT0 + TANGENT1` while GTA GTAV1 has one tangent slot.

Rule: unsupported indexed semantics are preserved as auxiliary data rather than silently relabeled. Current deer result preserves fur `TANGENT1` for later material/fur translation.

### GTA75 proof path

Verified on all 9 assembled deer meshes:

- 27,042 input influences
- 15,013 output influences
- 11,906 collapsed influences
- 123 dropped influences
- unresolved influences: 0
- zero-weight target vertices: 0

Conclusion: pipeline proof only; too much RDR deformation detail is collapsed.

### Hybrid experiment

- GTA base bones: 75
- hybrid total: 195
- RDR extra bones added: 120
- semantic collapse reduced to 0
- dropped influences: 3,963

Conclusion: useful research result, not the preferred final architecture.

### RDR-FULL preferred path

- source skeleton: 311 bones
- exported RSC7 skeleton: 311 bones
- source -> exported index mapping preserved 1:1
- semantic bone collapse: 0
- duplicate-tag handling recorded in skeleton manifest
- candidate opens in CodeWalker

Current GTAV1 skin constraint:

- one BLENDWEIGHTS / BLENDINDICES pair;
- strongest 4 influences retained per vertex;
- 2,127 / 9,052 deer vertices originally contain more than 4 influences;
- total omitted normalized source weight: 146.215691;
- average omitted weight per vertex: ~0.016153;
- maximum local per-vertex omitted weight: ~0.325490;
- maximum local bone palette observed: 77.

This loss must be evaluated visually under animation before finalizing the skin path.

## 5. Generated research artifacts

Current deer pipeline can generate or has generated these useful checkpoints:

```text
CTB-deer-weight-preflight.json
CTB-deer-weight-preflight.candidate.ydr
CTB-deer-weight-preflight.candidate.hybrid.ydr
CTB-deer-weight-preflight.candidate.rdrfull.ydr
CTB-deer-weight-preflight.candidate.rdrfull.skeleton.json
CTB-deer-weight-preflight.candidate.rdrfull.animations.json
```

Purpose:

- `candidate.ydr` — GTA75 proof path;
- `candidate.hybrid.ydr` — hybrid research comparison;
- `candidate.rdrfull.ydr` — preferred full RDR skeleton drawable;
- `rdrfull.skeleton.json` — source/exported bone identity map for animation conversion;
- `rdrfull.animations.json` — animation-source discovery and decoder diagnostics.

## 6. Animation research status

### Proven animation/source state

The project has progressed beyond basic decoder/source discovery.

Verified results now include:

- real RSC8 YCD/YAD discovery and finite channel evaluation;
- authoritative normal-deer locomotion metadata chain;
- complete deer mega-resource identification for the canonical gait set;
- **5/5 canonical gait mappings**;
- **10/10 animation references**;
- **7 unique canonical animations / 699 tracks**;
- exact PED-linked Pose Matcher sample -> animation bridge;
- direct-tag PointCloud calibration PASS in v0.7.52.

The body animation namespace currently contains:

```text
150 IDs total
46 direct known native tags
104 alternate RSC8 animation BoneIds
```

The 46 direct IDs are calibrated. The 104 alternates remain the production blocker.

### Historical decoder lesson

Early decoder work successfully evaluated interaction dictionaries such as deer pickup/skinning choreography. That established an important rule which still applies:

**decoder success is not proof of locomotion classification, and source identity is not proof of authoritative track mapping.**

Historical v0.6.x discovery/compile failures are preserved in `EXECUTION_LOG.md` and `docs/checkpoints/`.

### v0.7.50 structural bridge

The exact PED-linked Pose Matcher sample resolver produced:

- 22 samples;
- 20 exact ClipSet rows;
- 19 exact YCD / typed clip / animation resolutions;
- 0 ambiguous exact clip matches;
- 19/19 successful rows containing direct anchors and alternate IDs;
- 8 exact rows containing all **104/104** alternate IDs.

Classification: **A — exact sample -> animation bridge confirmed**.

This created a typed structural context for later calibration without relying on loose/global hash matching.

### v0.7.52 verified direct-tag calibration

Golden Deer v0.7.52 passed the frozen direct-tag PointCloud gate:

```text
samples=22
successful=19
distinctSuccessfulClipSets=12
orderedMappingWinsControls=19/19
heldOutSimilarityPasses=16/19
movingAnimationBeatsBind=15/19
DirectCalibrationGatePass=YES
decoderFailures=0
```

Meaning: exact clip-time ordered Pose Matcher PointCloud semantics are supported on the known native direct-tag population.

This does **not** map the 104 alternate BoneIds.

### Current source checkpoint: v0.7.53-alpha

Checkpoint: **Exact Sample Alternate Motion Census**

Status: **SOURCE READY / PRE-BUILD GATE PENDING**.

Purpose:

- reuse only exact v0.7.50 Pose Matcher sample contexts;
- use v0.7.52 exact clip-time / CachedQuaternion semantics;
- sample 9 deterministic times over exact clip StartTime..EndTime;
- measure Type0/Track0 local position motion;
- measure Type1/Track1 local quaternion motion;
- record recurrence across distinct ClipSets;
- use direct tags as controls;
- gather evidence only.

Explicitly forbidden in v0.7.53:

- alternate mapping promotion;
- ordinal/index pairing;
- numeric-nearest assignment;
- Hungarian assignment;
- arbitrary permutation search;
- score-driven frame selection.

Current production state:

```text
Rsc7TrackMapAuthoritative=false
ReadyForRsc7Bake=NO
ProductionRsc7Bake=BLOCKED
```

Canonical v0.7.53 patch SHA-256:

`55412ef7f1c566011e12cc1fc758b718115873797bcf78582af4686f6087ceb2`

## 7. Immediate execution plan

### Gate A — validate v0.7.53

1. Run `scripts/verify-v0753-delta.ps1`.
2. Require pre-build gate PASS.
3. Build against the owner's pinned real CodeX tree.
4. Require `BUILD SUCCESS`.
5. Run Golden Deer.
6. Inspect `*.rsc8-pose-matcher-alternate-motion-census.json`.
7. Classify the dynamic evidence before defining the next experiment.

Exit condition: v0.7.53 has a real owner-side result and the alternate-motion population is characterized.

### Gate B — authoritative 104-ID resolution

Use the v0.7.53 result to choose the next evidence-backed resolver.

Requirements:

- retain the 46 direct tags as mandatory controls;
- use exact typed source relationships where available;
- reject ambiguous relations rather than forcing a full assignment;
- do not promote similarity-only or ordinal/numeric-nearest mappings;
- produce a complete authoritative track map for every production-required animation track.

Exit condition:

```text
Rsc7TrackMapAuthoritative=true
```

### Gate C — first RDR2 -> GTA YCD bake

Only after Gate B passes:

1. finalize production `AnimationIR` channels;
2. map RSC8 tracks through the authoritative RDR-FULL track map;
3. preserve/handle root motion explicitly;
4. bake unsupported RSC8 compression/channel forms into a safe canonical representation;
5. encode GTA RSC7 animation dictionary/clip;
6. save the YCD;
7. reopen the generated YCD through CodeX/CodeWalker;
8. apply it to the 311-bone RDR-FULL deer;
9. inspect deformation, root drift and track loss.

Exit condition: one real RDR2 deer animation plays correctly from a generated RSC7 YCD on the RDR-FULL candidate.

### Gate D — locomotion / reaction set

After the first validated RSC7 animation:

- idle;
- walk;
- trot;
- run/canter;
- sprint;
- start/stop;
- turn;
- attack;
- hit reaction;
- injured movement;
- death.

## 8. Material / texture / fur plan

After animation viability is proven:

1. Build deterministic material dependency resolver.
2. Inspect RDR `ped_standard` and `ped_standard_fur` parameters.
3. Resolve albedo / normal / material / palette textures from YTD ownership graph.
4. Convert RSC8 textures to GTA-compatible texture resources.
5. Build RDR -> GTA shader-semantic mapping.
6. Use preserved `TANGENT1` / auxiliary fur channels.
7. Produce `candidate.ydr + candidate.ytd` with real deer appearance.
8. Compare visually against RDR2 source.

## 9. Physics / fragment / ragdoll plan

The preferred creature skeleton/animation architecture must be stable before final fragment work.

Tasks:

- study RDR creature fragment and collision relationships;
- create GTA-compatible collision hierarchy;
- translate or recreate joint constraints;
- preserve sensible mass/inertia;
- support hit/death transition;
- support carcass state;
- solve GTA top-level YFT output limitation in CodeX or implement a compatible writer/patch path.

Important: the first runtime path may reuse selected GTA fragment infrastructure only as a host/container while retaining the RDR creature skeleton/animation semantics where possible.

## 10. BehaviorIR / AI plan

Canonical creature states:

```text
spawn
 -> ambient / idle
 -> awareness
 -> flee OR chase/attack
 -> injured
 -> death
 -> carcass
```

Behavior data should not depend on a matching GTA animal existing.

Needed systems:

- perception / threat evaluation;
- navigation / locomotion selection;
- herd/flee logic;
- predator targeting;
- attack windows;
- injured behavior;
- death handoff to physics/carcass;
- deterministic FiveM state ownership.

## 11. Hunting / carcass / skinning plan

Target lifecycle:

```text
alive
 -> injured/dead
 -> carcass
 -> inspect/pickup
 -> skinning interaction
 -> pelt/meat outputs
 -> remaining carcass state
```

Key principle: RDR skinning is choreography, not one animation. It may require multiple actors, scene anchors, carcass/pelt variants, props and exit states.

Planned `InteractionSceneGraph` must support:

- player + creature synchronized clips;
- scene anchors / contact points;
- pickup/carry;
- field dressing / skinning;
- pelt/carcass swaps;
- interruption/cancel;
- horse stow/unstow.

## 12. FiveM runtime plan

Runtime responsibilities:

- resource streaming and packaging;
- spawn/despawn lifecycle;
- animation/state machine control;
- network ownership;
- server-authoritative gameplay rewards;
- carcass persistence policy;
- synchronized interaction scenes;
- bandwidth/performance profiling;
- graceful fallback when a native GTA behavior cannot represent the RDR behavior.

## 13. Generalization strategy

The project must not become deer-specific.

Regression expansion order after deer:

1. wolf
2. cougar
3. bear
4. boar
5. horse
6. additional animals without a close GTA equivalent

For every creature record:

- MetaPed assembly differences;
- skeleton size/components;
- number of LODs/models/meshes;
- skin influence distribution;
- animation dictionaries/families;
- material/fur family;
- physics/fragment structure;
- behavior class;
- hunting/carry support;
- runtime-specific exceptions.

This is especially important for creatures with no useful GTA skeleton equivalent: they should use the RDR-first path rather than be forced onto an unrelated GTA host rig.

## 14. Quality gates

A feature is not considered complete merely because it serialized.

### Build gate

- local CodeX compile succeeds;
- headless EngineHost runs;
- source-only changes remain pending until verified.

### Geometry gate

- output reopens in CodeX/CodeWalker;
- vertex/index counts are preserved or intentional changes are reported;
- unsupported semantics are preserved or explicitly reported;
- no silent skin-weight loss.

### Skeleton gate

- hierarchy is valid;
- source/exported identity is traceable;
- duplicate tags/names are documented;
- visible bind/rest pose is correct.

### Skin gate

Report:

- input/output influences;
- collapsed influences;
- dropped influences;
- omitted normalized weight;
- zero-weight vertices;
- local palette size;
- round-trip error.

### Animation gate

- exact/deterministic source relationship understood;
- correct motion class;
- decoder finite;
- bone-tag coverage measured;
- root motion measured;
- output YCD reopens;
- visible deformation inspected.

### Material gate

- texture dependencies resolved;
- output resources reopen;
- material assignment correct per LOD;
- fur fallback/translation documented.

### Runtime gate

- FiveM spawn test;
- movement/animation test;
- death/ragdoll test;
- network ownership test;
- interaction synchronization test;
- performance regression recorded.

## 15. Known technical constraints / risks

### GTAV1 top-4 skin influences

Current normal GTA drawable path exposes one weight/index set. RDR vertices may use more influences. Mitigation: deterministic strongest-four reduction plus quality reporting and animation validation; continue researching alternative target declarations/paths.

### GTA YFT writer gap

CodeX top-level GTA YFT save is not yet the same level of completeness as the YDR/YCD paths. Mitigation: validate drawable/animation first, then implement or patch the required fragment writer path.

### MetaPed composition

RDR creatures can be assembled from base + components + extra skeleton references. Mitigation: always resolve logical metadata and runtime assembly; never assume the seed YFT is the complete body.

### Animation source ambiguity

Clip dictionary references can lead to interactions rather than locomotion. Mitigation: deterministic metadata relationship resolution plus classification/context gates.

### Fur mismatch

RDR fur semantics do not map 1:1 to GTA shaders. Mitigation: preserve auxiliary channels, translate shader intent and provide quality fallback paths.

## 16. Verification policy

Use these labels in documentation and PRs:

- **source checkpoint** — code exists, not yet locally validated;
- **build verified** — compiles successfully against the owner's real CodeX tree;
- **preflight verified** — test command runs successfully against real RDR2/GTA installs;
- **resource verified** — generated output reopens in CodeX/CodeWalker;
- **runtime verified** — generated resource works in GTA/FiveM.

Never promote one level to the next without evidence.

## 17. Branch / PR policy

Current research branch:

`feature/milestone-02-geometry`

Draft PR:

`#2 — Creature Bridge: geometry, RDR-FULL skeleton and animation discovery`

Keep the PR draft until the current RDR-FULL + animation checkpoint is reproducible and clean. Do not merge source-only experiments that have not passed local CodeX build/preflight validation.

## 18. Definition of project success

The project reaches its intended architecture when a new supported RDR2 creature can move through a mostly deterministic pipeline with only quality tuning/manual exceptions:

```text
creature id
 -> discover logical source
 -> assemble visible creature
 -> preserve/translate skeleton and skin
 -> discover and bake animation set
 -> translate materials/fur
 -> build physics/fragment
 -> attach BehaviorIR
 -> attach interaction/hunting lifecycle
 -> package FiveM resource
 -> run automated + visual regression tests
```

The final quality target is not "a model that opens in GTA". It is an RDR-like creature system operating inside GTA/FiveM with measurable, documented quality loss wherever the engines differ.
