# Current Status

Last updated: 2026-09-18

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.12-alpha**
- v0.7.12 result: **VERIFIED PREFLIGHT / MAJOR PARTIAL SUCCESS — exact movement fwClipSet and DictionaryId resolved; physical authoritative YCD still unresolved**
- v0.7.13 local build: **FAILED BEFORE PREFLIGHT — CS0103 helper-scope error**
- Current source checkpoint: **v0.7.14-alpha — compile-only hotfix pending local validation**
- Active area: **logical clip-dictionary hash 0x322DBB3B -> physical streamed YCD**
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

The selected `tree_rub@walk_exit` source is still heuristic. It must not be promoted unless the authoritative metadata graph reaches that exact source path.

## Verified authoritative locomotion graph

The v0.7.11 chain remains valid:

```text
DEER TASK_LOCO
  deer=0x31E50E10
  selector=normal
  CollectionIdentifier=0xC780FE33
    -> motions.ymt entry 1277 / key 0xC780FE33 exact=YES
    -> 16 motion definitions
    -> 11 referenced ClipSets
    -> 11/11 exact CLIP_SETS key links
    -> MotionSet=0x97F5DD77
    -> MOTION_SETS entry 440 exact=YES
```

## v0.7.12 — verified real result

The local build and Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.

The authoritative CLIP_SETS probe now reaches entry 28,062:

```text
entryBudget=40,000
MovementClipSet=0xBB22CDED
entry=28062
key=NbzbDDA_0xBB22CDED
semanticScalars=45
movementEntry=YES
```

The exact fwClipSet contains:

```text
DictionaryIds[0] = xkRBgQA_0x322DBB3B
DictionaryHash   = 0x322DBB3B
StreamingPolicy  = 1
GetupSet         = nmbs_deer_getups
```

Final control result:

```text
anchors=8
exactEntries=8
dictionaries=8
exactYcdLinks=7
movementEntry=YES
movementYcd=NO
errors=0
```

The seven fall/eyes/swim/tail/ear control ClipSets still resolve to exact YCDs. The only unresolved edge is movement DictionaryId `0x322DBB3B`.

Important: `0x322DBB3B` is also the Ped `ClipDictionaryName` hash. Direct physical YCD lookup by stream hash, file hash and file name still fails. This strongly motivates checking the YCD's **internal logical clip-dictionary identity** rather than its physical filename/hash.

Detailed evidence: [`checkpoints/V0.7.12_PREFLIGHT_RESULT.md`](checkpoints/V0.7.12_PREFLIGHT_RESULT.md).

## v0.7.13 local build result

Status: **FAILED BEFORE PREFLIGHT**

The new logical-YCD resolver called `ReadUInt32LE` / `ReadUInt32BE`, but those helpers were local functions inside a different method and therefore out of scope. No v0.7.13 runtime/preflight result exists.

## Current source checkpoint — v0.7.14-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.14 preserves the v0.7.13 bounded logical-YCD dictionary resolver and only fixes the compile blocker. The raw hash prefilter now decodes LE/BE uint values inline inside `ResolveYcdByLogicalClipDictionaryHash`.

The intended resolver still:

- enumerate physical YCD entries;
- raw-prefilter YCD bytes for `0x322DBB3B`;
- load only raw-hit YCDs;
- compare internal `Clips.Name` plus reflected `NameHash / DictionaryHash / Hash`;
- persist every exact logical dictionary match;
- treat ambiguous or truncated scans as diagnostic only;
- when exactly one complete match exists, promote it as the authoritative movement YCD;
- hydrate that YCD's clips, embedded dictionaries and YAD imports before ranking;
- retain the existing exact source-path bake gate.

Build kit SHA-256:

`232b582e2a705fe5320d87d8e33916a88d8cb649256d497e327db07b60b8160e`

Source patch SHA-256:

`58c90bedd99d628fbe4814586cfed98223b32087b6c0cfea527de08c3b216796`

Snapshot: `snapshots/v0.7.14-alpha/README.md`.

## Immediate next test

Build v0.7.14 and, if compilation succeeds, run the same Golden Deer preflight.

Inspect:

```text
[RDR-ANIM] Logical YCD dictionary scan:
[RDR-ANIM] logical-ycd-dictionary-match
[RDR-ANIM] Logical YCD dictionary result:
[RDR-ANIM] authoritative-movement-ycd-hydrate
[RDR-ANIM] Authoritative movement YCD hydration result:
[RDR-ANIM] authoritative-clipset-link kind=ped-movement-clipset
[RDR-ANIM] Summary:
```

Decision rule:

- **1 exact match + truncated=NO**: accept the internal dictionary -> physical YCD edge as authoritative;
- **multiple matches**: keep bake blocked and resolve stream precedence/override semantics;
- **0 matches**: inspect another internal YCD identity field / YAD indirection rather than guessing;
- only open the production bake gate if the selected decoded candidate comes from the exact authoritative movement YCD.
