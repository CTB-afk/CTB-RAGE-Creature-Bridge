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
| Direct-tag PointCloud calibration | **PASS** |
| v0.7.53 alternate-motion census | **SUPERSEDED for tiny-motion classification** |
| v0.7.54 raw-state discriminator | **PREFLIGHT VERIFIED** |
| v0.7.53 13-ID tiny motion signal | **NUMERICAL ANGULAR-METRIC FALSE POSITIVE** |
| 104 alternate BoneId mapping | **BLOCKED / unresolved** |
| Current source experiment | **v0.7.55 SOURCE READY / PRE-BUILD GATE PENDING** |
| Complete authoritative RSC7 track map | **NO** |
| Production RSC7 YCD bake | **BLOCKED intentionally** |

## Latest owner-verified checkpoint — v0.7.54

Research bundle creation time:

`2026-10-01T03:06:03.9001506Z`

Raw-state result:

```text
Samples=22
Observations=959
DirectControlObservations=855
DirectControlIdsObserved=45

TargetAlternateIds=13
TargetAlternateIdsObserved=13
TargetAlternateIdsWithDecodedMotion=13
TargetAlternateIdsWithRawStateChange=0
TargetAlternateIdsWithDecodedMotionWithoutRawStateChange=13

QuantizedScalarObservations=669
ObservationErrors=0
```

For all 13 target alternates:

```text
StaticQuaternion
UniqueRawStates=1
RawStateTransitions=0
QuantizedScalarChannels=0
MaxScalarValueStep=0
MaxDecodedFrameAngleRad=0
```

Legacy false-positive plateaus:

```text
11 IDs: 0.0006905339694324072 rad
 2 IDs: 0.0009765625097012770 rad
```

Independent direct control:

```text
9 direct observations:
RawStateChanged=false
UniqueRawStates=1
MaxDecodedFrameAngleRad=0
MaxScalarValueStep=0
Legacy sample angle=0.0006905339694324072 rad
```

Norm-corrected offline check over the uploaded samples:

```text
maximum target angle ~= 1.0745380149674385e-7 rad
maximum target angle ~= 0.00000616 degrees
frozen motion epsilon = 1e-5 rad
```

Conclusion:

**The 13-ID signal is a quaternion angular-distance numerical floor, not encoded alternate-bone motion.**

Detailed evidence:

`docs/checkpoints/V0.7.54_GOLDEN_DEER_RESULT.md`

## Current source — v0.7.55

Checkpoint:

**Norm-Safe Quaternion Motion Recensus**

Status:

```text
SOURCE_READY_PREBUILD_GATE_PENDING
buildVerified=false
goldenDeerVerified=false
readyForRsc7Bake=false
productionRsc7Bake=BLOCKED
```

v0.7.55 changes only quaternion angular-distance measurement and reruns all 104 alternates plus direct controls.

Expected artifact:

`*.rsc8-pose-matcher-normsafe-motion-recensus.json`

Patch SHA-256:

`0bbfc27ff12e6afbb79d1f04304c6e770f688b886496904ca21203224453c05e`

## Production blocker

The corrected motion classification does not identify the 104 alternate BoneIds.

```text
Rsc7TrackMapAuthoritative=false
ReadyForRsc7Bake=NO
ProductionRsc7Bake=BLOCKED
```

## Manual execution mode

The owner starts Autopilot manually:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\automation\ctb-autopilot.ps1
```
