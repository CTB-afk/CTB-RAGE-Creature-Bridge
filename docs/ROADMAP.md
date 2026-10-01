# CTB RAGE Creature Bridge — Roadmap

Last updated: 2026-10-01

The deer is the golden regression creature. A milestone is considered complete only when its required owner-side build/runtime evidence has passed.

## Milestone 0 — RSC8/RSC7 research baseline

Status: **DONE / reference maintained**

- CodeX RDR2/GTA resource readers inspected.
- GTA drawable and animation writer capabilities identified.
- CodeWalker/Sollumz retained as independent references.
- Reproducible checkpoint/patch workflow established.

## Milestone 1 — Creature discovery foundation

Status: **DONE**

- game-neutral creature bundle/IR foundation;
- RDR2 and GTA archive scanning;
- dependency/reference graph;
- interaction-hint discovery;
- skeleton normalization and validation.

## Milestone 2 — MetaPed visual assembly

Status: **DONE for Golden Deer**

- `A_C_Deer_01` resolved through PED/MetaPed metadata;
- visible outfit/explicit drawable assembly recovered;
- YDD/YTD/YLD ownership tracked;
- tiny base fragment is not treated as the visible animal.

Golden Deer:

```text
311 composite bones
4 source LODs
7 models
9 meshes
9052 vertices
83 explicit drawable assets
249 texture references
```

## Milestone 3 — Vertex layout / skin transfer

Status: **DONE for Golden Deer geometry proof**

- indexed RDR blend weights/indices decoded;
- GTAV1 vertex layout normalized;
- auxiliary fur-related `TANGENT1` preserved;
- GTA75 and Hybrid research paths completed;
- RDR-FULL selected as preferred path;
- 311 -> 311 exported bones;
- semantic collapse = 0;
- strongest-four influence reduction is explicit/measured.

## Milestone 4 — RDR-first GTA drawable

Status: **DONE as static geometry proof**

- generated GTA YDR;
- RDR-FULL candidate opens in CodeWalker;
- source/exported skeleton indices remain 1:1.

Materials/fur are not complete; that belongs to Milestone 7.

## Milestone 5 — Animation source + namespace research

Status: **ACTIVE — late stage; v0.7.54 verified / v0.7.55 source prepared**

### Completed

- real RSC8 YCD/YAD discovery and decoding;
- authoritative normal-deer locomotion metadata chain;
- deer mega-resource located;
- 5/5 canonical gait mappings;
- 10/10 animation references;
- 7 unique canonical animations;
- 699 canonical tracks;
- exact PED-linked Pose Matcher sample -> animation bridge;
- v0.7.52 direct-tag PointCloud calibration PASS.

### Current blocker

The body animation namespace contains:

```text
46 direct known native IDs
104 alternate animation BoneIds
```

The 104 alternate IDs are not direct CPed tags and do not yet have an authoritative mapping to the 311-bone exported skeleton.

### Current checkpoint

`v0.7.53-alpha — Exact Sample Alternate Motion Census`

Status: **OWNER VERIFIED / PREFLIGHT PASS**

Result: `alternateObserved=104/104`, `alternateMoving=13`, `positionMoving=0`, mapping promotion **NO**.

Next target: `v0.7.54-alpha — Alternate Quaternion Raw-State / Quantization Discriminator`

### Approved post-v0.7.55 causal plan

v0.7.56 is **future plan only** until v0.7.55 owner verification completes.

```text
v0.7.56A Causal Perturbation Calibration
  10 known direct IDs
  3 repetitions each
  local-space relative-to-parent response
  cache/reload proof
        ↓
v0.7.56B Alternate Causal Fingerprinting
  8–16 IDs / batch
  orthogonal temporal codes
  guard frames
  local-space correlation
        ↓
Effect Classification
        ↓
Authoritative Effect Map
```

World-space motion is not primary identity evidence.

Independent future research path: direct-only Partial RSC7 Bake with explicit unresolved-track drops, `SilentDrop=false`, and no automatic discard of the 23 zero/special tracks.

See `docs/plans/V0.7.56_CAUSAL_PERTURBATION_PLAN.md`.

Exit criteria for Milestone 5:

- complete authoritative mapping for every production-required animation track;
- direct-tag controls remain satisfied;
- no ambiguous mapping is silently promoted;
- `Rsc7TrackMapAuthoritative=true`.

## Milestone 6 — First RDR2 -> GTA RSC7 YCD

Status: **BLOCKED by Milestone 5**

Tasks after authoritative track mapping:

- formalize AnimationIR production channels;
- map all RSC8 tracks through the authoritative RDR-FULL mapping;
- handle root motion deterministically;
- sample/bake RSC8 encodings that cannot translate directly;
- emit GTA RSC7 animation dictionary/clip;
- reopen output through CodeX/CodeWalker;
- visually validate deformation.

Exit criteria:

- one genuine RDR2 deer animation exists as a valid RSC7 YCD;
- generated YCD reopens cleanly;
- deformation passes on the 311-bone deer;
- missing/dropped channels are explicitly reported.

Then expand:

- idle
- walk
- trot
- run/canter
- sprint
- turn/start/stop
- attack
- hit reaction
- injured/death

## Milestone 7 — Materials / textures / fur

Status: **NOT STARTED as production translation**

Tasks:

- RDR material dependency resolver;
- RDR shader -> GTA shader mapping;
- YTD/texture translation;
- normal/specular parameter translation;
- fur shader research;
- use preserved auxiliary fur vertex data;
- LOD-consistent material assignment;
- visual regression comparison.

## Milestone 8 — Collision / YFT / ragdoll

Status: **NOT STARTED**

Tasks:

- collision translation;
- fragment hierarchy;
- ragdoll constraints;
- mass/inertia tuning;
- death animation -> ragdoll transition;
- reliable GTA YFT writer/integration path.

## Milestone 9 — BehaviorIR / animal AI

Status: **NOT STARTED**

Core states:

- ambient/idle
- awareness
- flee
- chase/attack
- injured
- death/carcass

Use native GTA behavior where viable and a FiveM runtime controller where RDR semantics cannot be hosted directly.

## Milestone 10 — Hunting lifecycle

Status: **NOT STARTED**

```text
alive
 -> injured/dead
 -> carcass
 -> inspect/pickup
 -> skinning synchronized scene
 -> pelt/meat outputs
 -> remaining carcass
```

## Milestone 11 — Carry / horse interactions

Status: **NOT STARTED**

- player carry;
- body positioning/constraints;
- horse stow/unstow;
- synchronized multi-actor clips;
- cancel/interruption/failure handling.

## Milestone 12 — FiveM runtime / networking

Status: **NOT STARTED as integrated production layer**

- resource streaming/package;
- spawn/despawn lifecycle;
- network ownership/migration;
- behavior-state replication;
- synchronized interaction scenes;
- carcass persistence;
- server-authoritative reward/inventory hooks;
- bandwidth/performance profiling.

## Milestone 13 — Generalization

Status: **AFTER Golden Deer vertical slice**

Regression family:

- deer
- buck
- doe

Then:

- wolf
- cougar
- boar
- bear
- horse
- other RDR2 creatures

Goal: conversion should become deterministic enough that manual work is mainly creature-specific tuning/exceptions rather than rebuilding the pipeline.

## Critical path

```text
NOW
v0.7.54 raw quaternion / quantization discriminator
        |
        v
authoritative 104-ID resolution
        |
        v
complete 699-track RSC7 map
        |
        v
first real RSC7 YCD
        |
        v
full locomotion/death animation set
        |
        +--> materials/fur
        +--> physics/ragdoll
        +--> AI/BehaviorIR
        |
        v
hunting/carry/horse
        |
        v
FiveM networking/runtime
        |
        v
multi-creature generalization
```

## Quality gates

- Never use the 25-vertex base fragment as the visible deer body.
- Never silently discard unsupported semantics.
- Failed hypotheses remain recorded.
- A source checkpoint is not verified until the owner builds/tests it in the real environment.
- Decoder success alone does not prove source classification or track mapping.
- Similarity alone does not authorize alternate BoneId promotion.
- Production RSC7 bake stays closed until the track map is authoritative.
- Runtime success requires generated resources to be reopened/inspected/tested.
