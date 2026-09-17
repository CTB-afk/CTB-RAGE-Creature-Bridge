# Current Status

Last updated: 2026-09-18

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.8-alpha**
- v0.7.8 result: **PARTIAL SUCCESS — deterministic DEER motion-task clip-set hashes resolved downstream into CLIP_SETS_FILE; bake still blocked**
- Current source checkpoint: **v0.7.9-alpha — pending local validation**
- Active area: **Ped MovementClipSet raw/CLIP_SETS resolution + exact fwClipSet -> DictionaryId -> YCD chain**
- Production RSC7 YCD bake: **still blocked until the exact MovementClipSet chain reaches the selected candidate YCD**

## Golden Deer — stable proven state

- logical ped: `A_C_Deer_01`
- MetaPed type: `MPT_ANIMAL`
- runtime composite skeleton: **311 bones**
- visible assembly: **4 LODs / 7 models / 9 meshes / 9,052 vertices**
- source index -> exported index: **1:1**
- semantic skeleton collapse: **0**
- RDR-FULL YDR succeeds
- target-species animation selection remains correct
- RSC8 decoder remains healthy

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

The remaining blocker is still authoritative metadata mapping to the selected candidate's exact YCD path.

## Verified Ped / task anchors

```text
MovementClipSet = NbzbDDA_0xBB22CDED
MotionTaskDataSetName = deer
```

Exact DEER motion-task record:

```text
Name = DEER
onFoot.Type = DEER_ON_FOOT
onFoot.FallClipSetHash = CLIPSET@CREATURES_MAMMAL@DEER@NORMAL@FALL
onFoot.QuadIdleNetworkName = DeerIdles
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
FleeStyleSets.OnMount = Deer
FleeStyleSets.InVehicle = Deer
```

## v0.7.8 — verified real result

The local run completed with `WEIGHT PREFLIGHT SUCCESS`.

Global raw scan:

```text
candidates=483
files=482
bytes=134,298,561
skippedLarge=0
rawHits=12
downstreamHits=7
semanticFiles=3
semanticHits=53
truncated=NO
errors=0
```

Seven exact DEER motion-task clip-set hashes occur downstream in `CLIP_SETS_FILE`:

```text
0x50447387  CLIPSET@CREATURES_MAMMAL@DEER@NORMAL@FALL
0x4AC356EA  DEER_EYES
0x5581A2DF  CLIPSET@CREATURES_MAMMAL@DEER@SWIMMING@SURFACE
0xA272991D  CLIPSET@CREATURES_MAMMAL@DEER@SWIMMING@SURFACE@BASE
0x6A11C893  DEER_TAIL
0x529C649D  DEER_LEFT_EAR_IDLES
0xA6FC2AD9  DEER_RIGHT_EAR_IDLES
```

This proves the deterministic edge:

```text
DEER motiontaskdata.meta
  -> exact clip-set identifier/hash
  -> CLIP_SETS_FILE / fwClipSet key
```

Semantic examples already recovered:

```text
DEER_EYES
  -> creatures_mammal@deer@normal@idle@idle_additive@eyes

DEER_LEFT_EAR_IDLES
  -> creatures_mammal@deer@normal@idle@idle_additive@ears

DEER_TAIL
  -> creatures_mammal@deer@normal@idle@idle_additive@tail

CLIPSET@CREATURES_MAMMAL@DEER@SWIMMING@SURFACE
  -> creatures_mammal@deer@swimming@surface

CLIPSET@CREATURES_MAMMAL@DEER@NORMAL@FALL
  -> DictionaryId collision hash 0x3624345F
```

Detailed evidence: [`checkpoints/V0.7.8_PREFLIGHT_RESULT.md`](checkpoints/V0.7.8_PREFLIGHT_RESULT.md).

## Important v0.7.8 omission

The all-DataFile raw scanner did not include the parsed Ped `MovementClipSet=0xBB22CDED` collision hash. Earlier probes tested that value under different hypotheses, but this new proven raw/CLIP_SETS path had not tested it.

## Current source checkpoint — v0.7.9-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.9:

- adds `MovementClipSet=0xBB22CDED` to the global raw scan using the parsed collision hash directly;
- adds the Ped ClipDictionary collision hash as a secondary raw diagnostic anchor;
- indexes `CLIP_SETS_FILE` by exact fwClipSet key hash;
- follows exact clip-set entries to `DictionaryIds`;
- resolves DictionaryIds to exact streamed/file-hash/name YCDs, including collision-label dictionary IDs;
- persists full `AuthoritativeClipSetLinks` in the animation report;
- permits **only** the exact Ped MovementClipSet branch to set `MovementClipSetAuthoritativeYcd`;
- preserves the final bake requirement that the authoritative MovementClipSet YCD path equal `SelectedCandidate.SourcePath`.

Expected diagnostics:

```text
[RDR-ANIM] raw-reference-token kind=ped-movement-clipset ...
[RDR-ANIM] raw-reference-hit ... token=NbzbDDA_0xBB22CDED ...
[RDR-ANIM] Authoritative clip-set chain probe: ...
[RDR-ANIM] authoritative-clipset-anchor ...
[RDR-ANIM] authoritative-clipset-link ...
[RDR-ANIM] Authoritative clip-set chain result: ...
[RDR-ANIM] Summary: ...
```

Build kit SHA-256:

`6776f6d4b62280d5c35965dde73042316abf6e4dd205502a90388e7bcb91d6c5`

Source patch SHA-256:

`25040bc709d4c9813e21cb893859a545f62d686f734593c896f0670820494b61`

Snapshot: `snapshots/v0.7.9-alpha/README.md`.

## Immediate next test

Build v0.7.9 against the local CodeX tree and run the same Golden Deer preflight.

Decision rule:

- if `0xBB22CDED` appears as an exact `CLIP_SETS_FILE` key and resolves to a dictionary/YCD, inspect that chain first;
- if its exact YCD equals the selected candidate source path, the existing gate may legitimately become `ReadyForRsc7Bake=YES`;
- if it resolves to another deer YCD, treat that YCD as the authoritative movement source and integrate/rank its animations next rather than forcing the old heuristic candidate;
- if `0xBB22CDED` still has no CLIP_SETS/raw hit, retain the proven fall/swim/idle chains as controls and move to the next reference layer without guessing.
