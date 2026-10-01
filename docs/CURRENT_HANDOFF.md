# CTB RAGE Creature Bridge — Current Handoff

Last updated: 2026-10-01

This is the **first file to read when continuing the project**.

## Repository

- repo: `CTB-afk/CTB-RAGE-Creature-Bridge`
- active branch: `feature/milestone-02-geometry`
- draft PR: **#2**
- latest owner-verified scientific checkpoint: **v0.7.53-alpha**
- next checkpoint target: **v0.7.54 — raw quaternion / quantization discriminator**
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

## Latest verified result — v0.7.53

Classification:

**VERIFIED PREFLIGHT / CENSUS PASS — WEAK NON-DISCRIMINATING ALTERNATE MOTION**

Owner Autopilot completed:

```text
pre-build gate=PASS
v0.7.53 reconstruction=PASS
build=PASS
Golden Deer=PASS
expected artifact=PASS
Autopilot=SUCCESS
```

Alternate-motion census:

```text
samples=22
successful=19
observations=1721
alternateObserved=104/104
alternateMoving=13
multiClipMoving=13
positionMoving=0
```

The same 13 alternate IDs move together in 8 successful contexts across 6 ClipSets with only tiny rotational ranges (~0.03956° or ~0.05595°). The other 91 are rotation-static in this census.

This is not an authoritative mapping.

Evidence:

`docs/checkpoints/V0.7.53_GOLDEN_DEER_RESULT.md`

## Current blocker

The 104 alternate RSC8 animation BoneIds still do not have an authoritative relation to the exported 311-bone skeleton.

```text
Rsc7TrackMapAuthoritative=false
ReadyForRsc7Bake=NO
ProductionRsc7Bake=BLOCKED
```

## Next research question — v0.7.54

Determine whether the 13 tiny synchronized rotation signals are:

- real source animation motion;
- source quantization/compression jitter;
- or decoder/reconstruction floor.

Required evidence:

- raw channel class;
- exact sequence/frame selection;
- QuatIndex;
- raw CachedQuaternion components;
- unique raw encoded states;
- decoded delta vs raw quantization step;
- direct known tags as controls.

No mapping promotion is allowed.

## Immediate next engineering action

Prepare **v0.7.54 Alternate Quaternion Raw-State / Quantization Discriminator** as a new evidence-only checkpoint.

Do not modify verified v0.7.53 patch bytes.
