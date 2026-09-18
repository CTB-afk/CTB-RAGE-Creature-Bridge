# Current Status

Last updated: 2026-09-18

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real preflight run: **v0.7.21-alpha**
- v0.7.21 result: **VERIFIED PREFLIGHT / MAJOR PARTIAL SUCCESS — exact trot/canter fallback fwClipSets resolved; fallback gait dictionaries still have no physical YCD**
- Current source checkpoint: **v0.7.22-alpha — pending local validation**
- Active area: **authoritative gait DictionaryId -> internal YCD/YAD resource identity**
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
TargetAnimalMatch = true
Decode probe = 48/48 finite
LocomotionCandidateReady = true
ReadyForRsc7Bake = false
```

The old `tree_rub@walk_exit` candidate remains decoder-valid but heuristic.

## Verified authoritative locomotion chain

```text
DEER TASK_LOCO
-> selector=normal
-> CollectionIdentifier=0xC780FE33
-> motions.ymt entry 1277
-> MotionSet=0x97F5DD77
-> per-motion exact ClipSets
```

## v0.7.21 — verified real result

The fallback graph is exact:

```text
trot:
  primary ClipSet 0x1244E7BC
  primary dict creatures_mammal@deer@normal@trot_slow / 0x78B09332
  FallbackId 0x0978B445
  -> CLIP_SETS entry 1472
  -> creatures_mammal@deer@normal@trot / 0x24F29F3A
  -> next fallback none
  -> YCD none

canter:
  primary ClipSet 0x2257611B
  primary dict creatures_mammal@deer@normal@canter_slow / 0x1829EA97
  FallbackId 0xCBC5944A
  -> CLIP_SETS entry 30541
  -> creatures_mammal@deer@normal@canter / 0xF36640B6
  -> next fallback none
  -> YCD none
```

Probe result:

```text
exactEntries=11
exactYcdLinks=8
loadedYcds=8
animationsAdded=16
fallbackEntries=2
fallbackDicts=2
fallbackYcdLinks=0
fallbackLoaded=0
fallbackAnimations=0
errors=0
```

Detailed evidence: [`checkpoints/V0.7.21_PREFLIGHT_RESULT.md`](checkpoints/V0.7.21_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.22-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.22 tests the unresolved gait dictionary IDs as internal resource identities rather than physical file names/hashes.

The new probe:

- collects unresolved primary/fallback gait DictionaryIds;
- semantic-scans the complete `clip_creatures_mammal` YCD family for exact loaded internal `Clips` identity;
- scans the complete streamed YAD set for exact loaded internal `Anims` identity;
- records every exact resource match;
- hydrates only a unique target from complete non-truncated scans;
- logs animation names when a unique YAD is found;
- leaves `ReadyForRsc7Bake` unchanged.

Primary target set includes:

```text
0x78B09332 = creatures_mammal@deer@normal@trot_slow
0x24F29F3A = creatures_mammal@deer@normal@trot
0x1829EA97 = creatures_mammal@deer@normal@canter_slow
0xF36640B6 = creatures_mammal@deer@normal@canter
0x322DBB3B = creatures_mammal@deer@normal@idle
```

Build kit SHA-256:

`090883bf2fb29204ecc77a075498d36820db5e308c0e5f4c248b0dd6200c8e86`

Source patch SHA-256:

`cd29f4efdcd40418219fbf223b1feb657f0dbd07da8e878333a832063347cdf8`

Snapshot: `snapshots/v0.7.22-alpha/README.md`.

## Immediate next test

Build v0.7.22 and run the same Golden Deer preflight.

Inspect:

```text
[RDR-ANIM] Authoritative gait dictionary resource probe:
[RDR-ANIM] authoritative-gait-dictionary-target
[RDR-ANIM] authoritative-gait-dictionary-resource-match
[RDR-ANIM] authoritative-gait-dictionary-target-result
[RDR-ANIM] authoritative-gait-dictionary-resource
[RDR-ANIM] authoritative-gait-dictionary-animation
[RDR-ANIM] Authoritative gait dictionary resource result:
[RDR-ANIM] Summary:
```

A complete unique YAD/YCD match for `trot` or `canter` would be the strongest locomotion-resource proof so far. It is still diagnostic evidence, not an automatic production-bake approval.
