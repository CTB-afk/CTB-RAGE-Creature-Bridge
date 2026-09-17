# Current Status

Last updated: 2026-09-18

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.10-alpha**
- v0.7.10 result: **VERIFIED PREFLIGHT / PARTIAL SUCCESS — exact DEER TASK_LOCO -> motions collection edge exposed; bake remains blocked**
- v0.7.9 result: **COMPILE FAILED (`CS1628`) before preflight**; fixed in v0.7.10
- Current source checkpoint: **v0.7.11-alpha — pending local validation**
- Active area: **authoritative DEER TASK_LOCO CollectionIdentifier -> `motions.ymt` -> ClipSet/MotionSet graph**
- Production RSC7 YCD bake: **still blocked intentionally**

## Golden Deer — stable proven state

- logical ped: `A_C_Deer_01`
- MetaPed type: `MPT_ANIMAL`
- runtime composite skeleton: **311 bones**
- visible assembly: **4 LODs / 7 models / 9 meshes / 9,052 vertices**
- source index -> exported index: **1:1**
- semantic skeleton collapse: **0**
- RDR-FULL YDR succeeds
- selected target-deer decoder candidate remains healthy

### Top-4 skin constraint

- vertices with >4 source influences: 2,127 / 9,052
- total omitted normalized source weight: 146.215691
- average omitted weight per vertex: ~0.016153
- maximum local per-vertex loss: ~0.325490

## Animation status

```text
selected = pack:/mammal_q5@deer@0_1.anim
sourceYcd = amb_creature_mammal@world_deer_tree_rub@walk_exit.ycd
TargetAnimalMatch = true
Decode probe = 48/48 finite
LocomotionCandidateReady = true
ReadyForRsc7Bake = false
```

Important: the selected `tree_rub@walk_exit` animation is still a **heuristic deer decoder candidate**, not an authoritative locomotion source.

## Verified Ped / task anchors

Ped metadata:

```text
MovementClipSet = NbzbDDA_0xBB22CDED
MotionTaskDataSetName = deer
ClipDictionaryName = xkRBgQA_0x322DBB3B
```

Exact DEER motion-task record includes:

```text
Name = DEER
onFoot.Type = DEER_ON_FOOT
onFoot.QuadIdleNetworkName = DeerIdles
onFoot.FallClipSetHash = CLIPSET@CREATURES_MAMMAL@DEER@NORMAL@FALL
onFoot.IdleClipSets = DEER_TAIL / DEER_LEFT_EAR_IDLES / DEER_RIGHT_EAR_IDLES
onFoot.EyeIdleClipSetHash = DEER_EYES
inWater.SwimmingNetworkName = MotionSwimming_Mammal
inWater.DivingNetworkName = MotionSwimming_Mammal
inWater.SwimmingClipSetHash = CLIPSET@CREATURES_MAMMAL@DEER@SWIMMING@SURFACE
inWater.SwimmingClipSetBaseHash = CLIPSET@CREATURES_MAMMAL@DEER@SWIMMING@SURFACE@BASE
```

Exact PED task record:

```text
Name = DEER
TaskWanderConditionalAnimsGroup = WANDER_DEER
FleeStyleSets.Base = Deer
```

## v0.7.10 — verified real result

The local CodeX build and Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS` after the v0.7.10 CS1628 hotfix.

Global raw scan:

```text
candidates=483
files=482
bytes=134,298,561
skippedLarge=0
rawHits=17
downstreamHits=12
semanticFiles=5
semanticHits=70
truncated=NO
errors=0
```

### Exact control chains remain healthy

The authoritative ClipSet control probe resolved seven exact DEER task ClipSets to exact YCDs:

```text
anchors=8
exactEntries=7
dictionaries=7
exactYcdLinks=7
movementEntry=NO
movementYcd=NO
errors=0
```

These controls include fall, eyes, swimming surface/base, tail and ear idle ClipSets.

### MovementClipSet relationship corrected

The new all-DataFile scan proved `0xBB22CDED` exists downstream, but **not as a top-level CLIP_SETS key**.

In `clip_sets.ymt`:

```text
entry key = 0x0AC25092
DictionaryIds[0] = creatures_mammal@deer@normal@idle@slope@down
FallbackId = 0xBB22CDED
```

In `data/loco/collections/motions.ymt`, the same value appears in child `Base.ClipSet` / variant `ClipSet` fields. Some of those records use:

```text
MoveNetwork = taskmotioncreature_locoidle
```

Therefore `MovementClipSet=0xBB22CDED` is currently best treated as a base/idle/fallback ClipSet reference, not the top-level identity of the entire deer locomotion resource.

### Strongest new authoritative edge

The exact DEER `TASK_LOCO` record contains:

```text
deer = 0x31E50E10
FilterSetId = creature_mammal
CollectionIdentifier = 0xC780FE33
selector = normal (0x4F485502)
```

and `data/loco/collections/motions.ymt` contains an exact top-level collection entry:

```text
0xC780FE33
```

That entry contains actual motion definitions with `Motion`, `MotionSet`, `ClipSet`, `MoveNetwork`, gait ranges, Base records and variants. This is now the strongest proven route toward authoritative locomotion.

Detailed evidence: [`checkpoints/V0.7.10_PREFLIGHT_RESULT.md`](checkpoints/V0.7.10_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.11-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.11 adds a targeted `ProbeAuthoritativeLocoCollectionGraph` that:

- re-opens only already-proven DEER `TASK_LOCO` entries with a deeper semantic budget;
- extracts exact CollectionIdentifier + selector pairs;
- locates `data/loco/collections/motions.ymt` independently of its obfuscated DataFile type;
- matches TASK_LOCO CollectionIdentifiers to exact motions collection keys;
- deep-decodes each exact matched collection;
- emits compact per-motion/base/variant `Name`, `Motion`, `MotionSet`, `ClipSet`, `MoveNetwork` and gait data;
- records uses of Ped `MovementClipSet=0xBB22CDED` inside exact deer-linked motion collections;
- cross-links referenced ClipSet hashes against `CLIP_SETS_FILE` top-level keys;
- cross-links referenced MotionSet hashes against `MOTION_SETS_FILE` top-level keys;
- persists structured `LocoCollectionSeeds` and `LocoCollectionGraphEntries`.

Safety: **v0.7.11 does not open the bake gate**. Exact collection linkage is necessary evidence, but the graph must still reach authoritative streamed animation dictionaries/YCDs.

Build kit SHA-256:

`d59338483d9ed472cfa71a22b38d687e1103c7b0ad8b24149b20c9b906870394`

Source patch SHA-256:

`f617b73ae009c3558ace6128611abe590c94a6f79f80fb84222b28080c2562c2`

Snapshot: `snapshots/v0.7.11-alpha/README.md`.

## Immediate next test

Build v0.7.11 against the local CodeX tree and run the same Golden Deer preflight.

Inspect:

```text
[RDR-ANIM] loco-task-collection ...
[RDR-ANIM] Authoritative loco collection graph: ...
[RDR-ANIM] loco-motion ...
[RDR-ANIM] loco-clipset-key ...
[RDR-ANIM] loco-motionset-key ...
[RDR-ANIM] loco-collection-link ... exact=YES ...
[RDR-ANIM] Authoritative loco collection result: ...
[RDR-ANIM] Summary: ...
```

Decision rule:

- exact `0xC780FE33 -> motions.ymt 0xC780FE33` should appear if the new resolver is correct;
- identify the exact motion index/name that uses `0xBB22CDED` and whether it is idle/base/fallback;
- follow exact `MotionSet` and direct `ClipSet` key links rather than promoting generic gait hashes;
- do not promote the old heuristic YCD unless the authoritative graph reaches it.