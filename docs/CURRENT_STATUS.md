# CTB RAGE Creature Bridge — Current Status

Last updated: 2026-10-01

## Status at a glance

| Area | State |
|---|---|
| Creature discovery / MetaPed assembly | **PASS for Golden Deer** |
| Geometry / RDR-FULL skeleton | **PASS** |
| GTA YDR serialization | **PASS / opens in CodeWalker** |
| Authoritative deer locomotion source | **PASS** |
| RSC8 animation decoding | **PASS** |
| Exact Pose Matcher sample -> animation bridge | **PASS** |
| Direct-tag PointCloud calibration | **PASS / reconfirmed in v0.7.53** |
| v0.7.53 alternate-motion census | **PREFLIGHT VERIFIED** |
| 104 alternate BoneId mapping | **BLOCKED / unresolved** |
| Current source experiment | **v0.7.54 SOURCE READY / PRE-BUILD GATE PENDING** |
| Complete authoritative RSC7 track map | **NO** |
| Production RSC7 YCD bake | **BLOCKED intentionally** |

## Latest owner-verified checkpoint — v0.7.53

Owner-verified HEAD:

`3b947115a1c757865bdb2c6fb94612e3a822a2df`

```text
PRE_BUILD_DELTA_GATE=PASS
RECONSTRUCTION=PASS
BUILD=PASS
GOLDEN_DEER=PASS
EXPECTED_ARTIFACT=PASS
AUTOPILOT=SUCCESS
```

Scientific result:

```text
alternateObserved=104/104
alternateMoving=13
multiClipMoving=13
positionMoving=0
91/104 rotation-static in the census
```

The 13 moving alternates exhibit tiny synchronized decoded rotation only. That is not identity evidence.

## Current source — v0.7.54

Checkpoint:

**Alternate Quaternion Raw-State / Quantization Discriminator**

Status:

```text
SOURCE_READY_PREBUILD_GATE_PENDING
buildVerified=false
goldenDeerVerified=false
readyForRsc7Bake=false
productionRsc7Bake=BLOCKED
```

Purpose:

- preserve exact v0.7.53 contexts and 9-time sampling;
- preserve quaternion decoder semantics;
- inspect raw encoded state behind the 13 tiny signals;
- compare raw-state transitions with decoded motion;
- use direct tags as controls.

Patch SHA-256:

`5c5892d2386a7dcd93ce6dfa6509045a079d6c0b71cec4b2985f90b195b33813`

Expected output:

`*.rsc8-pose-matcher-quaternion-raw-state.json`

## Production blocker

```text
Rsc7TrackMapAuthoritative=false
ReadyForRsc7Bake=NO
ProductionRsc7Bake=BLOCKED
```

No v0.7.54 outcome can promote a mapping by itself.

## Manual execution mode

The local Autopilot is not scheduled. The owner starts it manually.

Current one-line entry point:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\automation\ctb-autopilot.ps1
```

The Autopilot must fail closed at the v0.7.54 gate/build/artifact checks.
