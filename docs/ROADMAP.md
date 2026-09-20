# Project Roadmap

This document is the implementation map for CTB RAGE Creature Bridge. The deer is the golden regression creature; later milestones generalize the pipeline to other RDR2 creatures.

## Milestone 0 — Research baseline

**Goal:** establish RSC8/RSC7 tooling and identify reusable CodeX capabilities.

Status: **done / ongoing reference**

- Inspect CodeX RDR2/GTA V readers and writers.
- Confirm GTA YCD save path exists.
- Confirm RDR2 YCD save/read path exists.
- Confirm GTA YDR/YDD/YTD/YED/YLD/YBN writers.
- Record GTA top-level YFT writer limitations.
- Use CodeWalker/Sollumz as independent validation references.

## Milestone 1 — Creature discovery foundation

**Goal:** given a creature name/seed, build a deterministic dependency manifest.

Status: **done**

- `CreatureBundle` / game-neutral discovery manifest.
- RDR2 and GTA scanner adapters.
- Candidate classification by RAGE resource type.
- Metadata reference graph foundation.
- Interaction-hint discovery.
- Skeleton normalization to `SkeletonIR`.
- Validation and diagnostics.

## Milestone 2 — MetaPed assembly and geometry

**Goal:** resolve the real visible RDR2 animal instead of treating the tiny base fragment as the body.

Status: **done for golden deer**

- Resolve `A_C_Deer_01` through `PED_METADATA_FILE`.
- Resolve MetaPed YMT and outfit/explicit assets.
- Resolve YDD/YTD/YLD ownership.
- Assemble visible deer Piece.
- Validate LOD/model/mesh/vertex counts.

Golden deer checkpoint:

- 311-bone composite rig
- 7 models
- 9 meshes
- 9,052 vertices
- 83 explicit drawables
- 249 texture references

## Milestone 3 — Vertex layout and skin transfer

**Goal:** translate RDR2 skinned geometry into a GTA-compatible vertex layout with measured quality loss.

Status: **done for golden deer**

- Aggregate indexed RDR blend weight/index semantics.
- Normalize target layout to GTAV1.
- Preserve unsupported auxiliary channels such as fur `TANGENT1`.
- Build GTA75 transfer for proof of concept.
- Build Hybrid experiment.
- Build RDR-FULL preferred path.
- Produce skeleton map for later animation conversion.

Quality follow-up:

- investigate whether any alternative RSC7 declaration can carry >4 influences;
- otherwise keep deterministic strongest-four reduction and validate deformation visually.

## Milestone 4 — RDR-first GTA drawable

**Goal:** serialize a real RDR2 assembled creature into a GTA RSC7 drawable.

Status: **done as geometry proof**

- First GTA YDR opens in CodeWalker.
- RDR-FULL 311-bone candidate opens in CodeWalker.
- No semantic bone collapse in RDR-FULL.
- Materials remain default/temporary.

## Milestone 5 — Animation source discovery

**Goal:** find true creature animation sources and prove RSC8 decoding against the RDR-FULL rig.

Status: **active**

Completed:

- YCD clip enumeration.
- Embedded/imported animation dictionary enumeration.
- Track/channel inspection.
- CodeX frame/track decoder probe.
- Exact/fallback YCD-resolution diagnostics.
- Jenkins collision-label hash handling.

Current v0.6.6 task:

- distinguish general locomotion from synchronized interactions;
- discover/rank true deer idle/walk/trot/run/sprint sources;
- use skeleton coverage as a quality signal;
- inspect additional MetaPed movement/loco metadata;
- keep non-exact/fallback references from being treated as ready for final bake.

**Exit criteria:** at least one verified deer locomotion animation decodes correctly against the 311-bone source rig and its source relationship is understood well enough to reproduce deterministically.

## Milestone 6 — First RDR2 -> GTA YCD bake

**Goal:** emit a GTA RSC7 YCD containing one real deer motion.

Status: **not started**

Tasks:

- define `AnimationIR` canonical channels;
- map RDR bone IDs through the RDR-FULL skeleton map;
- sample/bake unsupported RSC8 encodings if direct translation is not safe;
- preserve root motion rules;
- emit RSC7 animation dictionary/clip;
- reopen output through CodeX/CodeWalker;
- visually validate bind/rest/deformation.

Then expand:

- idle
- walk
- trot
- run/sprint
- turn/start/stop if required
- attack
- hit reaction
- death

## Milestone 7 — Materials, textures and fur

**Goal:** make the translated deer visually match the RDR2 source instead of rendering with a default GTA material.

Status: **not started**

Tasks:

- material dependency resolver;
- RDR -> GTA shader mapping table;
- texture dictionary translation;
- fur shader research;
- use preserved auxiliary tangent/fur channels;
- LOD-consistent material assignment;
- visual validation screenshots.

## Milestone 8 — Fragment, collision, physics and ragdoll

**Goal:** create a runtime creature body that reacts correctly to collision, hits and death.

Status: **not started**

Tasks:

- collision primitives/meshes;
- fragment hierarchy;
- ragdoll constraints;
- mass/inertia tuning;
- death-state transition;
- investigate/complete GTA YFT writer path or implement a compatible alternative.

## Milestone 9 — BehaviorIR / animal AI

**Goal:** reproduce usable RDR-like animal behavior in GTA/FiveM.

Status: **not started**

Core states:

- idle/ambient
- awareness
- flee
- chase/attack for predators
- injured
- death/carcass

The implementation may mix translated metadata with a custom runtime controller when GTA cannot natively host an RDR behavior directly.

## Milestone 10 — Hunting lifecycle

**Goal:** reproduce the complete hunting loop.

Status: **not started**

Flow:

```text
alive
 -> injured/dead
 -> carcass
 -> inspect/pickup
 -> skinning interaction
 -> pelt/meat outputs
 -> remaining carcass state
```

Tasks:

- carcass variants/state;
- synchronized skinning animation scenes;
- detachable/alternative visual assets where required;
- inventory/runtime hooks for FiveM.

## Milestone 11 — Carry and horse interaction

**Goal:** support RDR-style pickup/carry/stow interactions.

Status: **not started**

- player pickup/body carry;
- animal/body positioning constraints;
- horse stow/unstow;
- synchronized multi-actor clips;
- interruption/cancel/failure handling;
- multiplayer ownership rules.

## Milestone 12 — FiveM runtime and networking

**Goal:** make the creature system production-usable in multiplayer.

Status: **not started**

- resource packaging/streaming;
- spawn lifecycle;
- network ownership;
- behavior state synchronization;
- death/carcass persistence policy;
- interaction scene synchronization;
- server-authoritative rewards/inventory;
- bandwidth/performance profiling.

## Milestone 13 — Generalized creature conversion

**Goal:** stop being deer-specific and become a reusable conversion framework.

Status: **future**

Candidate regression set:

- deer / buck / doe
- wolf
- cougar
- bear
- boar
- horse

For each creature record:

- MetaPed structure differences;
- skeleton size and extra components;
- skin influence distribution;
- fur/material family;
- locomotion family;
- predator/prey behaviors;
- hunting/carry compatibility.

## Long-term definition of success

A new supported RDR2 creature should be able to move through a mostly deterministic pipeline:

```text
creature id
 -> discover
 -> assemble
 -> validate
 -> convert geometry/skeleton/skin
 -> resolve and bake animations
 -> translate materials/physics
 -> generate runtime behavior/interactions
 -> package FiveM resource
 -> regression test
```

Manual authoring should be reserved for exceptions and quality tuning, not required for every basic conversion step.
