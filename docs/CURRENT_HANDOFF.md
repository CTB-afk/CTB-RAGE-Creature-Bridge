# CTB RAGE Creature Bridge — Current Handoff

Last updated: 2026-10-01

This is the **first file to read when continuing the project**.

## Repository

- repo: `CTB-afk/CTB-RAGE-Creature-Bridge`
- active branch: `feature/milestone-02-geometry`
- draft PR: **#2**
- latest owner-verified scientific checkpoint: **v0.7.53-alpha**
- current source checkpoint: **v0.7.54-alpha**
- current source status: **SOURCE READY / PRE-BUILD GATE PENDING**
- production RSC7 YCD: **BLOCKED intentionally**
- local Autopilot mode: **MANUAL ONLY**

## Latest verified result — v0.7.53

```text
samples=22
successful=19
observations=1721
alternateObserved=104/104
alternateMoving=13
multiClipMoving=13
positionMoving=0
```

The same 13 alternate IDs moved together in 8 successful contexts across 6 ClipSets with only ~0.03956 to ~0.05595 degree decoded angular range.

Evidence:

`docs/checkpoints/V0.7.53_GOLDEN_DEER_RESULT.md`

## Current research question — v0.7.54

Name:

**Alternate Quaternion Raw-State / Quantization Discriminator**

Question:

Do the 13 tiny synchronized v0.7.53 signals come from:

1. real encoded source animation changes;
2. quantization/compression state changes;
3. or decoder/interpolation floor behavior?

Frozen target set:

```text
0x4A20 0x5D7A 0x5D7C 0x5DA0 0x5DAC
0x5DD1 0x5DD9 0x5DDE 0x5DEE 0x5DEF
0x5DF2 0x5DFF 0x5E00
```

New evidence records:

- exact sequence/global/local frame;
- Frame0 / Frame1 / alpha;
- channel layout;
- CachedQuaternion type;
- QuatIndex;
- encoded scalar state;
- Quantum / Offset;
- IndirectQuantize selector state;
- raw-state uniqueness/transitions;
- decoded frame/sample angular range;
- decoded motion without observed raw-state change;
- direct native tags as controls.

## Frozen safety state

```text
Rsc7TrackMapAuthoritative=false
ReadyForRsc7Bake=NO
ProductionRsc7Bake=BLOCKED
```

v0.7.54 may discriminate raw-state behavior. It may not map an alternate BoneId.

Forbidden:

- ordinal/index pairing;
- numeric-nearest mapping;
- Hungarian assignment;
- arbitrary permutation search;
- score-driven frame selection;
- decoder-semantic changes;
- sample-time changes;
- mapping promotion.

## Checkpoint package

Patch:

`patches/v0.7.54/creaturebridge.incremental.patch`

Patch SHA-256:

`5c5892d2386a7dcd93ce6dfa6509045a079d6c0b71cec4b2985f90b195b33813`

Gate:

`scripts/verify-v0754-delta.ps1`

Expected artifact:

`*.rsc8-pose-matcher-quaternion-raw-state.json`

## Immediate owner action

The Autopilot is intentionally manual.

From the repository root, run one physical PowerShell line:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\automation\ctb-autopilot.ps1
```

It must run the v0.7.54 gate first and stop automatically on any failure.

Do not run a production RSC7 bake.
