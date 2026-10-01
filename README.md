# CTB RAGE Creature Bridge

Private R&D project for a high-fidelity **Red Dead Redemption 2 -> GTA V / FiveM creature conversion pipeline**.

The goal is not a one-off deer export. The project is building a reusable bridge that can preserve as much RDR2 creature data as GTA V/FiveM can host: geometry, skeletons, skinning, animation, materials/fur, physics, behavior and gameplay interactions.

> **Active branch:** `feature/milestone-02-geometry`  
> **Latest owner-verified scientific checkpoint:** `v0.7.54-alpha` — **13-ID MOTION SIGNAL CLASSIFIED AS NUMERICAL METRIC FLOOR**  
> **Current source checkpoint:** `v0.7.55-alpha` — **SOURCE READY / PRE-BUILD GATE PENDING**  
> **Production RSC7 YCD:** **BLOCKED** until the 104 unresolved alternate animation BoneIds have an authoritative track mapping.

## Architecture

```text
RDR2 / RSC8
    |
    v
Creature discovery + MetaPed assembly
    |
    v
CreatureIR
    |
    +--> Geometry / Skeleton / Skin
    +--> AnimationIR
    +--> Materials / Fur
    +--> Physics / Ragdoll
    +--> BehaviorIR / Interactions
    |
    v
GTA V / RSC7
    |
    v
FiveM runtime + synchronization
```

## Golden regression creature

The first end-to-end regression target is `A_C_Deer_01`.

### Proven geometry / skeleton

- model hash: `0x423417A7`
- RDR-FULL composite skeleton: **311 bones**
- seed/native deer skeleton: **150 bones**
- SourceIndex -> ExportedIndex: **1:1**
- semantic skeleton collapse: **0**
- visible assembly: **4 source LODs / 7 models / 9 meshes / 9,052 vertices**
- explicit drawable assets resolved: **83**
- texture references discovered: **249**
- generated RDR-FULL YDR opens in CodeWalker

The current GTAV1 drawable path supports four skin influences per vertex. The full 311-bone skeleton is preserved, while influences beyond the strongest four are reduced and reported rather than silently discarded.

## Proven animation state

The project has moved well beyond basic decoder discovery.

Verified results include:

- authoritative normal-deer locomotion metadata chain;
- canonical gait source resolved inside the deer mega animation resource;
- **7 unique canonical animations / 699 tracks**;
- deterministic bake-input manifest research;
- 150-ID body rotation namespace split into:
  - **46 direct known native tags**
  - **104 alternate animation BoneIds**
- exact PED-linked Pose Matcher bridge:
  - 22 samples
  - 20 exact ClipSet rows
  - 19 exact YCD / typed clip / animation resolutions
  - 8 exact sample rows contain all **104/104** alternate BoneIds
- v0.7.52 direct-tag PointCloud calibration:
  - 19 successful calibration samples
  - 12 distinct successful ClipSets
  - ordered mapping wins controls: **19/19**
  - held-out similarity passes: **16/19**
  - moving animation beats bind: **15/19**
  - `DirectCalibrationGatePass=YES`

### Current blocker

The 104 alternate animation BoneIds are a coherent RSC8 animation namespace, but they are **not direct CPed bone tags** and do not yet have a proven authoritative mapping to the exported 311-bone skeleton. v0.7.54 additionally proved that the 13 tiny motion signals seen in v0.7.53 were numerical angular-distance false positives, not encoded alternate-bone motion.

Therefore:

```text
Rsc7TrackMapAuthoritative = false
ReadyForRsc7Bake = NO
Production RSC7 YCD = BLOCKED
```

No ordinal pairing, numeric-nearest mapping, arbitrary permutation search or heuristic mapping promotion is accepted as production evidence.

## Current checkpoint — v0.7.55-alpha

Checkpoint: **Norm-Safe Quaternion Motion Recensus**

v0.7.54 verified that all 13 previously moving alternate IDs have one unchanged `StaticQuaternion` raw state, zero raw transitions and zero frame-level angular range. The old ~0.04–0.056° signal came from an angular-distance formula that assumed float quaternions were exactly unit length.

v0.7.55 changes one measurement only:

```text
legacy:
2*acos(abs(dot(qA,qB)))

corrected:
2*acos(clamp(abs(dot(qA,qB))/(length(qA)*length(qB)),0,1))
```

Frozen:

- exact sample population;
- same 9 deterministic times;
- decoder;
- position metric;
- 1e-5 rad motion epsilon;
- direct controls;
- all mapping restrictions.

Current state:

- source prepared;
- canonical patch SHA-256: `0bbfc27ff12e6afbb79d1f04304c6e770f688b886496904ca21203224453c05e`;
- pre-build gate pending;
- build not yet verified;
- Golden Deer v0.7.55 result does not yet exist;
- production RSC7 bake remains blocked.

Expected artifact:

`*.rsc8-pose-matcher-normsafe-motion-recensus.json`

### Next owner action

Run the manual Autopilot:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\automation\ctb-autopilot.ps1
```


## Roadmap

1. **Current:** resolve the 104 alternate animation BoneIds authoritatively.
2. Build the complete authoritative RSC7 track map.
3. Bake and reopen the first real RDR2 -> GTA RSC7 YCD.
4. Validate deformation on the 311-bone RDR-FULL rig.
5. Expand locomotion and combat/death animation classes.
6. Translate materials, textures and fur.
7. Implement collision, fragment, physics and ragdoll.
8. Build BehaviorIR / animal AI.
9. Add hunting, carcass and skinning lifecycle.
10. Add carry and horse synchronized interactions.
11. Implement FiveM runtime/network synchronization.
12. Generalize from deer to other RDR2 creatures.

See [docs/ROADMAP.md](docs/ROADMAP.md) for milestone details.

## Source model

The repository intentionally contains three different source roles:

```text
src/CodeX.Games.CreatureBridge/
    CTB-owned foundation/static-pipeline source.
    It may lag active animation research.

patches/ + pinned CodeX dependency
    Canonical active EngineBuild research source.
    Reconstruct with scripts/reconstruct-enginebuild.ps1.

Ref/
    Research/reference mirrors used for cross-checking.
    Not automatically an authoritative build source.
```

The current dependency provenance authority is `upstream/CODEX_REVISION`. The machine-readable distinction between live scientific state and the older fresh-clone reproducibility baseline is in `repro/BUILD_MANIFEST.json`.

## Repository layout

```text
src/CodeX.Games.CreatureBridge/   foundation/static-pipeline source
    Adapters/
    ArchiveScanning/
    Diagnostics/
    Geometry/
    IR/
    Scanning/
    Skeleton/
    Validation/

tools/CTB-CreatureBridge.EngineHost/
    local CodeX build / preflight host

docs/
    CURRENT_HANDOFF.md
    CURRENT_STATUS.md
    ROADMAP.md
    EXECUTION_LOG.md
    RESEARCH_LOG.md
    checkpoints/

patches/
    canonical checkpoint deltas for active EngineBuild reconstruction

scripts/
    reconstruction / verification gates

repro/
    machine-readable build state
```

## Documentation source of truth

Read in this order when continuing work:

1. [AGENT.MD](AGENT.MD) — repository operating rules for agents/automation.
2. [docs/CURRENT_HANDOFF.md](docs/CURRENT_HANDOFF.md) — what to do next.
3. [docs/CURRENT_STATUS.md](docs/CURRENT_STATUS.md) — proven state and blocker.
4. [docs/checkpoints/V0.7.54_GOLDEN_DEER_RESULT.md](docs/checkpoints/V0.7.54_GOLDEN_DEER_RESULT.md) — latest verified scientific result.
5. [docs/checkpoints/V0.7.53_EXACT_SAMPLE_ALTERNATE_MOTION_SOURCE.md](docs/checkpoints/V0.7.53_EXACT_SAMPLE_ALTERNATE_MOTION_SOURCE.md) — current experiment.
6. [docs/EXECUTION_LOG.md](docs/EXECUTION_LOG.md) — chronological pass/fail history.
7. [docs/PROJECT_MASTER_PLAN.md](docs/PROJECT_MASTER_PLAN.md) — long-term architecture and success definition.

Historical failures and rejected hypotheses are intentionally preserved in the execution log/checkpoints instead of being duplicated in the live status files.

## Local Autopilot

The repository includes a Windows local Autopilot that can run the current checkpoint pipeline without manual interaction:

```text
git pull --ff-only
 -> checkpoint gate
 -> canonical EngineBuild reconstruction
 -> CodeX / EngineHost build
 -> Golden Deer preflight
 -> expected research artifact validation
 -> logs + machine-readable summary
```

See [automation/README.md](automation/README.md).

The Autopilot is deliberately fail-closed: it does not reset/stash owner work, merge branches, promote mappings, or enable production RSC7 bake.

## Engineering rules

- RDR2-first architecture.
- Preserve unsupported semantics where possible; report loss explicitly.
- Never promote a mapping from similarity alone when an authoritative relationship is required.
- Failed experiments remain documented.
- Source changes are not “verified” until owner build/preflight succeeds on the real local environment.
- Generated resources are not runtime-verified until reopened/inspected/tested.
- Production bake stays closed while the track map is incomplete.

---

Private research repository owned by **CTB-afk**.
