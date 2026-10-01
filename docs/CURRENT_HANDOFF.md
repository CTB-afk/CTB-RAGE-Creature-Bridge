# CTB RAGE Creature Bridge — Current Handoff

Last updated: 2026-10-01

This is the **first file to read when continuing the project**. Historical experiment details belong in `EXECUTION_LOG.md` and `docs/checkpoints/`, not here.

## Repository

- repo: `CTB-afk/CTB-RAGE-Creature-Bridge`
- active branch: `feature/milestone-02-geometry`
- draft PR: **#2**
- latest verified scientific checkpoint: **v0.7.52-alpha**
- current source checkpoint: **v0.7.53-alpha**
- production RSC7 YCD: **BLOCKED intentionally**

## Stable Golden Deer facts

- ped: `A_C_Deer_01`
- model hash: `0x423417A7`
- RDR-FULL composite skeleton: **311 bones**
- seed/native deer skeleton: **150 bones**
- SourceIndex -> ExportedIndex: **1:1**
- semantic collapse: **0**
- visible assembly: **4 LODs / 7 models / 9 meshes / 9,052 vertices**
- canonical animation population: **7 unique animations / 699 tracks**
- body rotation namespace: **150 IDs = 46 direct known + 104 alternate**

## Latest verified result — v0.7.52

Classification: **DIRECT-TAG POINTCLOUD CALIBRATION PASS**

Verified Golden Deer aggregate:

```text
samples=22
successful=19
distinctSuccessfulClipSets=12
orderedMappingWinsControls=19/19
heldOutSimilarityPasses=16/19
movingAnimationBeatsBind=15/19
DirectCalibrationGatePass=YES
```

Quaternion/channel coverage across successful samples:

```text
StaticQuaternion=178
CachedQuaternion1/QuatIndex=842
CachedQuaternion2=48
decoderFailures=0
```

Meaning: the exact clip-time ordered Pose Matcher PointCloud interpretation is supported for the known native direct-tag population.

It **does not** map the 104 alternate animation BoneIds.

Evidence:
`docs/checkpoints/V0.7.52_GOLDEN_DEER_CLIPTIME_RESULT.md`

## Current blocker

The 104 alternate RSC8 animation BoneIds remain unresolved.

Known constraints:

- 46 direct anchors are proven native CPed tags.
- 0/104 alternate IDs resolve through direct `GET_PED_BONE_INDEX`.
- alternate IDs appear coherently in canonical animation streams.
- v0.7.50 created the first exact typed bridge from PED-linked Pose Matcher samples to animations containing those alternate IDs.
- v0.7.52 calibrated PointCloud semantics using direct tags.
- no authoritative alternate -> native bone mapping has been proven.

Frozen safety state:

```text
Rsc7TrackMapAuthoritative=false
ReadyForRsc7Bake=NO
ProductionRsc7Bake=BLOCKED
```

## Current experiment — v0.7.53

Name: **Exact Sample Alternate Motion Census**

Status: **SOURCE READY / PRE-BUILD GATE PENDING**

Owner Autopilot gate attempt on 2026-10-01 reconstructed v0.7.52 successfully, then rejected v0.7.53 because three patch contexts did not match the canonical reconstructed v0.7.52 source. The contexts were corrected without changing the intended alternate-motion census logic. The pre-build gate must be rerun.

Method:

- exact v0.7.50 sample contexts only;
- Offset==0 only;
- 9 deterministic equally-spaced samples across exact clip StartTime..EndTime;
- local position motion from Type0/Track0;
- local quaternion rotation motion from Type1/Track1;
- v0.7.52 sequence-aware CachedQuaternion/QuatIndex semantics;
- recurrence measured across distinct ClipSets;
- direct tags used only as controls.

Forbidden in this checkpoint:

- alternate mapping;
- ordinal/index pairing;
- numeric-nearest assignment;
- Hungarian assignment;
- arbitrary permutation search;
- score-driven frame choice;
- mapping promotion.

Canonical patch:

`patches/v0.7.53/creaturebridge.incremental.patch`

SHA-256:

`de5d169c48e31e05b71f99e9f887d7f19ce158ecde3496e23eb25861cfcead17`

Expected new artifact:

`*.rsc8-pose-matcher-alternate-motion-census.json`

## Immediate owner action

Run one physical PowerShell line:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\verify-v0753-delta.ps1
```

Execution contract:

1. gate must PASS;
2. only then build v0.7.53;
3. build must report `BUILD SUCCESS`;
4. only then run Golden Deer;
5. inspect the alternate-motion census artifact;
6. classify evidence before defining the next checkpoint.

Do **not** run a production RSC7 bake in v0.7.53.

## After v0.7.53

The next step depends on the census:

- if alternate tracks show useful independent dynamic signal, design a controlled temporal/pose correlation experiment with direct-tag calibration;
- if they remain static/non-identifiable in the exact interaction sample population, move to another authoritative RSC8 binding/retarget source rather than forcing a numeric mapping.

Only after a complete authoritative track map exists:

```text
RSC8 animation
 -> AnimationIR
 -> authoritative 311-bone track map
 -> root-motion handling
 -> RSC7 YCD
 -> reopen/validate
 -> GTA/FiveM runtime test
```

## Preserve history

Do not re-expand this file with old experiments.

Use:

- `docs/EXECUTION_LOG.md` — pass/fail chronology
- `docs/checkpoints/` — detailed evidence
- `CHANGELOG.md` — checkpoint/version history
- `docs/RESEARCH_LOG.md` — research lessons
