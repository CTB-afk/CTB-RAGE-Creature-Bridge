# Current Status

Last updated: 2026-09-18

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.14-alpha**
- v0.7.14 result: **VERIFIED PREFLIGHT / PARTIAL SUCCESS — logical YCD raw scan executes cleanly, but 12,000 / 36,296 entries is incomplete**
- v0.7.13 result: **compile failed before preflight; fixed in v0.7.14**
- Current source checkpoint: **v0.7.15-alpha — pending local validation**
- Active area: **DictionaryId 0x322DBB3B -> physical streamed YCD**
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

The v0.7.12 movement branch also remains exact:

```text
MovementClipSet=0xBB22CDED
  -> CLIP_SETS entry 28062 exact=YES
  -> DictionaryIds[0]=xkRBgQA_0x322DBB3B
  -> DictionaryHash=0x322DBB3B
  -> physical YCD unresolved
```

## v0.7.14 — verified real result

The local build succeeded after the v0.7.13 compile hotfix and the Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.

Logical YCD scan:

```text
target      = 0x322DBB3B
totalYcd    = 36,296
entryBudget = 12,000
scanned     = 12,000
bytes       = 1,234,638,784
rawHits     = 0
loaded      = 0
exactMatches= 0
ambiguous   = NO
truncated   = YES
errors      = 0
```

This result is intentionally **inconclusive**, not a rejection:

1. 24,296 YCD entries were not scanned;
2. if the logical dictionary is stored as a string, its Jenkins hash may not occur as a literal 4-byte value in raw YCD bytes.

The exact movement fwClipSet remains healthy and the final gate remains:

```text
movementEntry=YES
movementYcd=NO
readyForRsc7Bake=NO
```

Detailed evidence: [`checkpoints/V0.7.14_PREFLIGHT_RESULT.md`](checkpoints/V0.7.14_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.15-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.15 adds a semantic-first resolution path before the large raw scan:

- enumerate every YCD in the verified `clip_creatures_mammal` stream family;
- load each family YCD and inspect internal `Clips.Name / NameHash / DictionaryHash / Hash`;
- compare the resulting identity directly to `0x322DBB3B`;
- accept only a unique non-truncated family match;
- if no family match exists, expand the raw scan to **40,000 entries / 8 GiB**, enough to cover the currently observed 36,296 YCD set;
- use `Span.IndexOf` for faster LE/BE raw-hash search;
- preserve the exact selected-source-path production bake gate.

Build kit SHA-256:

`5e5e8279e4ac7ee1a549471a3441b92a6e32ba12c51879b6113e5a86a8bf5f97`

Source patch SHA-256:

`84cf24e8d33a3600f179909bd04cc97ffb8716d696de3281bbdf6e969933d160`

Snapshot: `snapshots/v0.7.15-alpha/README.md`.

## Immediate next test

Build v0.7.15 and run the same Golden Deer preflight.

Inspect:

```text
[RDR-ANIM] Logical YCD family scan:
[RDR-ANIM] logical-ycd-family-match
[RDR-ANIM] Logical YCD family result:
[RDR-ANIM] Logical YCD dictionary result:
[RDR-ANIM] authoritative-movement-ycd-hydrate
[RDR-ANIM] Authoritative movement YCD hydration result:
[RDR-ANIM] authoritative-clipset-link kind=ped-movement-clipset
[RDR-ANIM] Summary:
```

Decision rule:

- **family exactMatches=1 + family truncated=NO**: resolve that physical YCD and hydrate it;
- **family exactMatches>1**: keep bake blocked and resolve precedence/override;
- **family exactMatches=0**: let the full raw scan run and inspect whether the global scan completes;
- only open the production bake gate if the selected decoded candidate comes from the exact authoritative movement YCD.
