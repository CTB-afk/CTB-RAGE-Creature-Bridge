# Current Status

Last updated: 2026-09-18

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.18-alpha**
- v0.7.18 result: **VERIFIED PREFLIGHT / HYPOTHESIS REJECTED — MotionSet DictionaryIds do not match streamed YAD internal Anims.NameHash**
- Current source checkpoint: **v0.7.19-alpha — pending local validation**
- Active area: **MotionSet DictionaryId metadata cross-reference**
- Production RSC7 YCD bake: **still blocked intentionally**

## Golden Deer — stable proven state

- logical ped: `A_C_Deer_01`
- MetaPed type: `MPT_ANIMAL`
- runtime composite skeleton: **311 bones**
- visible assembly: **4 LODs / 7 models / 9 meshes / 9,052 vertices**
- source index -> exported index: **1:1**
- semantic skeleton collapse: **0**
- RDR-FULL YDR succeeds

## Current animation state

```text
selected = pack:/mammal_q5@deer@0_1.anim
sourceYcd = amb_creature_mammal@world_deer_tree_rub@walk_exit.ycd
TargetAnimalMatch = true
Decode probe = 48/48 finite
LocomotionCandidateReady = true
ReadyForRsc7Bake = false
```

The selected `tree_rub@walk_exit` animation remains decoder-valid but heuristic.

## Verified authoritative locomotion chain

```text
DEER TASK_LOCO
  selector=normal
  CollectionIdentifier=0xC780FE33
    -> motions.ymt entry 1277 exact=YES
    -> MotionSet=0x97F5DD77
    -> MOTION_SETS entry 440 exact=YES
    -> DictionaryIds[0]=0x30F6D52C
```

Other exact MotionSet DictionaryIds observed:

```text
injured  -> 0xD838F35A
alternate -> 0x72C1DF54
```

## v0.7.18 — verified real result

The Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.

The logical MotionSet -> YAD internal dictionary scan covered the complete current YAD set:

```text
targets=3
totalYad=12,996
scanned=12,996 / 12,996
budget=50,000

0x30F6D52C -> matches=0
0xD838F35A -> matches=0
0x72C1DF54 -> matches=0

truncated=NO
errors=0
```

Final MotionSet state:

```text
links=4
entries=3
dictionaries=3
exactYads=0
loadedYads=0
animationsAdded=0
yadScan=12,996/12,996
yadMatches=0
yadTruncated=NO
errors=0
```

Therefore the interpretation

```text
MOTION_SETS DictionaryId == YadFile.Anims.NameHash
```

is rejected by a complete non-truncated scan.

Detailed evidence: [`checkpoints/V0.7.18_PREFLIGHT_RESULT.md`](checkpoints/V0.7.18_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.19-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.19 stops assigning another streamed-resource interpretation and instead asks the metadata graph where the exact MotionSet DictionaryIds are referenced.

The new probe:

- collects authoritative MotionSet DictionaryIds;
- enumerates every enabled RDR2 DataFile;
- raw-scans for exact uint hashes;
- marks MOTION_SETS occurrences as self/source evidence;
- records exact downstream references in any other DataFile;
- DataBag-decodes only raw-hit files;
- reports exact semantic entry index, entry key and matching field paths;
- summarizes downstream DataFile types;
- keeps `ReadyForRsc7Bake` unchanged.

Build kit SHA-256:

`5722da5a4f6ee62cabab246b803564265411d33c302f3e883e6fc1a75b6694bd`

Source patch SHA-256:

`709a39c81a88f2d8008092820df15592f0b879cc7034d76ad84bb176c54308e2`

Snapshot: `snapshots/v0.7.19-alpha/README.md`.

## Immediate next test

Build v0.7.19 and run the same Golden Deer preflight.

Inspect:

```text
[RDR-ANIM] Motion dictionary metadata probe:
[RDR-ANIM] motion-dict-meta-target
[RDR-ANIM] motion-dict-meta-hit
[RDR-ANIM] motion-dict-meta-semantic
[RDR-ANIM] Motion dictionary metadata result:
[RDR-ANIM] Summary:
```

Decision rule:

- **downstreamSemantic > 0**: follow that exact DataFile / entry / field relationship next;
- **downstreamRaw > 0 but downstreamSemantic = 0**: inspect the raw-hit resource with a more targeted decoder;
- **no downstream hits at all**: the DictionaryIds are likely local selectors/indices rather than cross-DataFile resource identities, and the next step should derive motion animation mapping from the normal collection's per-motion records instead.
