# Current Status

Last updated: 2026-09-17

For the full program-level plan and quality gates, see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For chronological history, see [`RESEARCH_LOG.md`](RESEARCH_LOG.md). For exact pass/fail attempts, see [`EXECUTION_LOG.md`](EXECUTION_LOG.md).

## Source-of-truth rule

A feature is marked **verified** only when it has been tested against the owner's real local CodeX tree / RDR2 / GTA V environment. Source-only changes stay **pending validation**.

Verification levels:

- **source checkpoint** — code exists, not yet validated locally;
- **build verified** — local CodeX compile succeeds;
- **preflight verified** — real test runs against the installed RDR2/GTA V data;
- **resource verified** — output reopens in CodeX/CodeWalker;
- **runtime verified** — output works in GTA V/FiveM.

## Current checkpoint summary

- Latest real preflight run: **v0.6.7-alpha**
- v0.6.7 result: **SUCCESS for target-species locomotion + decoder gate**
- Current source checkpoint: **v0.6.8-alpha — pending validation**
- Active area: **authoritative `MovementClipSet` resolution**
- Production RSC7 YCD bake: **still blocked intentionally**

## Golden Deer — proven geometry/skeleton state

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

This remains a measured quality constraint and must be visually validated under animation.

## Animation progression

### v0.6.6 lesson

v0.6.6 broadened locomotion discovery successfully but selected a dog transition because generic skeleton coverage outweighed species identity. The decoder still returned 48/48 finite samples, proving decode health but exposing a target-classification bug.

### v0.6.7 verified preflight

v0.6.7 added a hard target-species lock and the owner reran the real deer preflight.

Observed:

- `WEIGHT PREFLIGHT SUCCESS`
- locomotion search still ranked 160 YCDs / loaded 62 / detailed 60 / scanErrors=0
- top deer YCDs reported `target=YES`
- selected animation: `pack:/mammal_q5@deer@0_1.anim`
- selected source dictionary: `amb_creature_mammal@world_deer_tree_rub@walk_exit-0`
- selected source YCD: `amb_creature_mammal@world_deer_tree_rub@walk_exit.ycd`
- score: 998
- frames: 256
- duration: 17.0 s
- tracks: 49
- unique bone IDs: 43
- matched skeleton tags: 41
- missing skeleton tags: 2
- skeleton coverage: ~0.95349
- `TargetAnimalMatch = true`
- decoder probe: 48 / 48 finite

Final gates:

- `DecoderReady = true`
- `LocomotionCandidateReady = true`
- `TargetAnimalMatch = true`
- `ReadyForRsc7Bake = false`

Conclusion: **the wrong-animal selection bug is fixed.** The remaining blocker is authoritative metadata resolution, not species selection or decoder functionality.

Detailed evidence: [`checkpoints/V0.6.7_PREFLIGHT_RESULT.md`](checkpoints/V0.6.7_PREFLIGHT_RESULT.md).

## Authoritative metadata target

MetaPed metadata exposes:

- `ClipDictionaryName = xkRBgQA_0x322DBB3B`
- `MovementClipSet = NbzbDDA_0xBB22CDED`
- `MotionTaskDataSetName = deer`
- `GestureSettingsName = deer`
- `AdditiveDamageClipSet = creatures@deer@dam_ad`
- `FullBodyDamageClipSet = raElwPA_0x476483DA`

`MovementClipSet=0xBB22CDED` is now the active exact-reference target.

## Current source checkpoint — v0.6.8-alpha

Status: **pending local CodeX compile + deer preflight validation**

Changes:

- passes captured MetaPed animation metadata directly into the animation resolver;
- parses the `MovementClipSet` collision-label hash;
- checks exact RPF `FileHash` matches;
- probes CodeX `TryGetStreamEntry` across available RPF8 file-extension types;
- probes target-deer YCD dictionary/internal hash members for an exact `MovementClipSet` edge;
- if direct/YCD lookup fails, performs a bounded diagnostic scan of `EnabledDataFiles` for `0xBB22CDED`;
- records direct/YCD/data-file matches and probe errors in the animation JSON;
- only allows production bake readiness when the selected deer source has an authoritative exact metadata edge;
- leaves RDR-FULL geometry/skin unchanged.

Build kit:

`CTB-CreatureBridge-EngineBuild-v0.6.8-alpha.zip`

SHA-256:

`40b9054045cff3dd4922a0bcff3feadf81cd69d7a7341c68dcd68b585362026c`

## Immediate next test

1. Build `v0.6.8-alpha` against `F:\Project_and_myfile\app\CodeX-main`.
2. Run the same `CTB-Weight-Preflight-v0.4.2` test.
3. Capture:
   - `[RDR-ANIM] MovementClipSet probe:`
   - `[RDR-ANIM] MovementClipSet result:`
   - any `movement-direct` lines
   - any `movement-ycd` lines
   - any `movement-datafile` lines
   - final `readyForRsc7Bake` gate
4. If an exact MovementClipSet -> selected deer YCD edge is proven, start the first AnimationIR / RSC7 YCD bake.
5. If only a CodeX data-file owner/hint is found, implement the exact metadata graph resolver in the next checkpoint before baking.

## Next major sequence

`MovementClipSet exact resolution`
→ authoritative deer locomotion graph
→ first RDR2 AnimationIR / RSC7 YCD bake
→ reopen/inspect YCD
→ apply to 311-bone RDR-FULL deer
→ visually validate deformation/root motion
→ expand to idle/walk/trot/run/sprint
→ materials/fur
→ physics/ragdoll
→ BehaviorIR / hunting / interactions / FiveM networking
