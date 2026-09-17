# Current Status

Last updated: 2026-09-17

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For research history see [`RESEARCH_LOG.md`](RESEARCH_LOG.md). For exact pass/fail attempts see [`EXECUTION_LOG.md`](EXECUTION_LOG.md).

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

Verification levels:

- **source checkpoint** — code exists, not yet validated locally;
- **build verified** — local CodeX compile succeeds;
- **preflight verified** — real test runs against installed RDR2/GTA V data;
- **resource verified** — generated output reopens in CodeX/CodeWalker;
- **runtime verified** — generated resource works in GTA V/FiveM.

## Current checkpoint summary

- Latest real preflight run: **v0.6.8-alpha**
- v0.6.8 result: **PARTIAL SUCCESS — direct MovementClipSet hash hypothesis rejected**
- Current source checkpoint: **v0.6.9-alpha — pending validation**
- Active area: **identify CodeX/RDR2 clip-set / motion-task metadata container and parser**
- Production RSC7 YCD bake: **still blocked intentionally**

## Golden Deer — proven state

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

### RDR-FULL preferred path

- source bones: 311
- exported bones: 311
- source index -> exported index: 1:1
- semantic skeleton collapse: 0
- generated RDR-FULL YDR succeeds
- skeleton manifest preserves original/exported identity

### GTAV1 top-4 influence constraint

- vertices with >4 source influences: 2,127 / 9,052
- total omitted normalized source weight: 146.215691
- average omitted weight per vertex: ~0.016153
- maximum local per-vertex loss: ~0.325490
- max local palette: 77

This remains a measured quality constraint and must be visually validated under real animation.

## Animation progression

### v0.6.6

Broader locomotion discovery succeeded but selected a dog transition because skeleton coverage outweighed species identity. Decoder was 48/48 finite, exposing a classification bug rather than a decode failure.

### v0.6.7 — verified species gate

Observed on the real local installs:

- `WEIGHT PREFLIGHT SUCCESS`
- selected `pack:/mammal_q5@deer@0_1.anim`
- source `amb_creature_mammal@world_deer_tree_rub@walk_exit.ycd`
- 43 unique bone IDs / 41 matched / 2 missing
- skeleton coverage ~0.95349
- `TargetAnimalMatch = true`
- decode probe 48 / 48 finite
- `LocomotionCandidateReady = true`
- `ReadyForRsc7Bake = false`

Conclusion: wrong-animal selection is fixed.

### v0.6.8 — real MovementClipSet probe

Authoritative metadata anchors:

```text
ClipDictionaryName = xkRBgQA_0x322DBB3B
MovementClipSet = NbzbDDA_0xBB22CDED
MotionTaskDataSetName = deer
GestureSettingsName = deer
AdditiveDamageClipSet = creatures@deer@dam_ad
FullBodyDamageClipSet = raElwPA_0x476483DA
```

v0.6.8 parsed the MovementClipSet collision label correctly:

```text
0xBB22CDED
```

Real probe result:

```text
direct=0
ycd=0
dataFileHints=0
authoritativeYcd=NO
errors=0
```

The selected deer animation and decoder remained healthy:

```text
selected=pack:/mammal_q5@deer@0_1.anim
targetMatch=YES
decodeProbe=YES
locomotionCandidate=YES
readyForRsc7Bake=NO
```

Detailed evidence: [`checkpoints/V0.6.8_PREFLIGHT_RESULT.md`](checkpoints/V0.6.8_PREFLIGHT_RESULT.md).

## What v0.6.8 changed in our model

The direct-hash assumption is now rejected. `MovementClipSet=0xBB22CDED` does not resolve as:

- a physical RPF file hash;
- a generic stream entry under the tested extensions;
- an exposed hash member in the already-ranked deer YCD graphs;
- or a bounded hash member in the current `EnabledDataFiles` registration graph.

The next working hypothesis is that `MovementClipSet` is an identifier inside a movement/clip-set metadata table. `MotionTaskDataSetName=deer` is a second authoritative anchor that should be followed through the same metadata graph.

## Current source checkpoint — v0.6.9-alpha

Status: **pending local CodeX compile + deer preflight validation**

v0.6.9 adds introspection rather than another guessed hash resolver:

- enumerate `EnabledDataFiles` keys related to clip/motion/move/anim/task metadata;
- surface `CLIP_SETS_FILE`, `MOTION_TASK_DATA_FILE`, `DEFAULT_TASK_DATA_FILE`, `MOVE_NETWORK_DEFS` when present;
- record container CLR type, entry CLR type, path/name/file hash and deer/animal/mammal-relevant entries;
- record `MotionTaskDataSetName=deer` and its Jenkins hash for correlation;
- enumerate CodeX RDR2 CLR types related to clip sets, motion tasks, move networks and locomotion;
- enumerate useful `Rpf8FileManager` load/extract/file/data methods so the next checkpoint can load the exact metadata file using the correct API;
- keep the RDR-FULL geometry path and target-species selection unchanged;
- keep `ReadyForRsc7Bake=NO` in this diagnostic stage.

Build kit:

`CTB-CreatureBridge-EngineBuild-v0.6.9-alpha.zip`

SHA-256:

`3c6b26037fded4bcf591b2950b4f063ca976261cd5bad6f08874563caaa3fd82`

## Immediate next test

1. Build `v0.6.9-alpha` against `F:\Project_and_myfile\app\CodeX-main`.
2. Run `CTB-Weight-Preflight-v0.4.2`.
3. Capture especially:
   - `[RDR-ANIM] Movement metadata introspection:`
   - `[RDR-ANIM] movement-meta-type ...`
   - `[RDR-ANIM] movement-meta-entry ...`
   - `[RDR-ANIM] movement-parser-type ...`
   - `[RDR-ANIM] movement-manager-method ...`
   - final `[RDR-ANIM] Summary:`
4. Use those concrete CodeX types/resources to implement the authoritative metadata parser/resolver in the following checkpoint.

## Next major sequence

`CodeX movement metadata container discovery`
→ exact `MovementClipSet / MotionTaskDataSetName` relationship
→ authoritative deer locomotion graph
→ first RDR2 AnimationIR / RSC7 YCD bake
→ reopen/inspect YCD
→ apply to 311-bone RDR-FULL deer
→ visually validate deformation/root motion
→ expand idle/walk/trot/run/sprint
→ materials/fur
→ physics/ragdoll
→ BehaviorIR / hunting / interactions / FiveM networking
