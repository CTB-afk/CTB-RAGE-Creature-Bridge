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

- Latest real preflight run: **v0.6.9-alpha**
- v0.6.9 result: **SUCCESS for movement-metadata container discovery; RSC7 bake still blocked**
- Current source checkpoint: **v0.7.0-alpha — pending validation**
- Active area: **decode the effective movement metadata content and reconstruct the authoritative deer locomotion graph**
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

Broader locomotion discovery found genuine deer content but selected a dog transition because skeleton coverage outweighed species identity. Decoder was 48/48 finite, exposing a classification bug rather than a decode failure.

### v0.6.7 — verified species gate

- selected `pack:/mammal_q5@deer@0_1.anim`
- source `amb_creature_mammal@world_deer_tree_rub@walk_exit.ycd`
- 43 unique bone IDs / 41 matched / 2 missing
- skeleton coverage ~0.95349
- `TargetAnimalMatch = true`
- decode probe 48 / 48 finite
- `LocomotionCandidateReady = true`
- `ReadyForRsc7Bake = false`

Conclusion: wrong-animal selection is fixed.

### v0.6.8 — direct MovementClipSet hypothesis rejected

Ped metadata anchors:

```text
ClipDictionaryName = xkRBgQA_0x322DBB3B
MovementClipSet = NbzbDDA_0xBB22CDED
MotionTaskDataSetName = deer
GestureSettingsName = deer
AdditiveDamageClipSet = creatures@deer@dam_ad
FullBodyDamageClipSet = raElwPA_0x476483DA
```

v0.6.8 parsed `MovementClipSet` as `0xBB22CDED`, but the real probe returned:

```text
direct=0
ycd=0
dataFileHints=0
authoritativeYcd=NO
errors=0
```

Conclusion: `MovementClipSet` is not a directly exposed physical file/YCD hash in the tested graph.

Detailed evidence: [`checkpoints/V0.6.8_PREFLIGHT_RESULT.md`](checkpoints/V0.6.8_PREFLIGHT_RESULT.md).

## v0.6.9 — verified metadata-container discovery

The owner ran v0.6.9 on the real local environment and the test ended with `WEIGHT PREFLIGHT SUCCESS`.

The introspection pass reported:

```text
enabledTypes=256
interestingTypes=12
MotionTaskDataSetName=deer
motionHash=0x31E50E10
```

Most important effective registered resources:

```text
CLIP_SETS_FILE
update_4.rpf\x64\data\anim\clip_sets\clip_sets.ymt
fileHash=0x810F5B8F

MOTION_SETS_FILE
update_4.rpf\x64\data\anim\motion_sets\motion_sets.ymt
fileHash=0x87C70155

MOTION_TASK_DATA_FILE
update_1.rpf\common\data\motiontaskdata.meta
fileHash=0x41D02A30

TASK_LOCO_FILE
update_4.rpf\x64\data\loco\collections\archetypes\animal.ymt
fileHash=0xD12B643B
```

Additional relevant data-file families include `ANIMAL_TUNING_FILE`, `DEFAULT_TASK_DATA_FILE`, `PED_TASK_DATA_FILE`, `STRAFE_ANIMATION_FILE`, clip/motion dictionary budget flags and transport animation metadata.

No dedicated parser CLR type was found by the current type-name scan:

```text
MovementMetadataParserTypes = []
```

But the active CodeX `Rpf8FileManager` exposes the required materialization methods:

```text
Byte[] GetFileData(String path)
String GetFileUTF8Text(String path)
XmlDocument GetFileXml(String path)
T LoadMetaNode<T>(GameArchiveFileInfo file, Byte[] data)
```

This is the key result: the next step is **decoded metadata-content traversal**, not another guessed hash resolver.

The animation gate also remained stable:

```text
selected=pack:/mammal_q5@deer@0_1.anim
targetMatch=YES
decodeProbe=YES (48/48 finite)
locomotionCandidate=YES
readyForRsc7Bake=NO
```

Detailed evidence: [`checkpoints/V0.6.9_PREFLIGHT_RESULT.md`](checkpoints/V0.6.9_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.0-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.0 loads the effective movement metadata through CodeX itself:

- use `GetFileXml(path)` on registered movement metadata entries;
- fall back to `GetFileUTF8Text(path)` if XML materialization fails;
- focus on `CLIP_SETS_FILE`, `MOTION_SETS_FILE`, `MOTION_TASK_DATA_FILE`, `TASK_LOCO_FILE`, `ANIMAL_TUNING_FILE`, `DEFAULT_TASK_DATA_FILE`, `PED_TASK_DATA_FILE`, and `STRAFE_ANIMATION_FILE`;
- search raw/hex/bare-hex/decimal representations of `MovementClipSet=0xBB22CDED`;
- search `MotionTaskDataSetName=deer` and hash `0x31E50E10`;
- capture deer/buck/doe/animal/mammal context;
- correlate already-discovered target deer YCD/dictionary names;
- record bounded XML node path and parent context;
- keep `ReadyForRsc7Bake=NO` until a deterministic metadata edge to the selected deer locomotion source is proven.

Build kit:

`CTB-CreatureBridge-EngineBuild-v0.7.0-alpha.zip`

SHA-256:

`90d4119b0ec64afe162a7c88364a7a9b9aa228d65feb0437d22e34208cb8b31b`

## Immediate next test

1. Build `v0.7.0-alpha` against `F:\Project_and_myfile\app\CodeX-main`.
2. Run the same `CTB-Weight-Preflight-v0.4.2` Golden Deer test.
3. Capture especially:
   - `[RDR-ANIM] movement-xml ...`
   - `[RDR-ANIM] movement-xml-hit ...`
   - `[RDR-ANIM] movement-xml-error ...`
   - `[RDR-ANIM] Movement metadata content result: ...`
   - final `[RDR-ANIM] Summary:`
4. If exact metadata nodes reveal a deterministic relationship to deer locomotion YCDs, implement the authoritative resolver from those nodes.
5. Only after the relationship is proven should the first production RDR2 -> GTA RSC7 YCD bake be enabled.

## Next major sequence

`decoded movement metadata graph`
→ exact `MovementClipSet / MotionTaskDataSetName` relationship
→ authoritative deer locomotion source graph
→ first RDR2 AnimationIR / RSC7 YCD bake
→ reopen/inspect YCD
→ apply to 311-bone RDR-FULL deer
→ visually validate deformation/root motion
→ expand idle/walk/trot/run/sprint
→ materials/fur
→ physics/ragdoll
→ BehaviorIR / hunting / interactions / FiveM networking
