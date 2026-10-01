# CTB RAGE Creature Bridge — Current Handoff

Last updated: 2026-10-01

This is the **first file to read when continuing the project**.

## Repository

- repo: `CTB-afk/CTB-RAGE-Creature-Bridge`
- active branch: `feature/milestone-02-geometry`
- draft PR: **#2**
- latest owner-verified scientific checkpoint: **v0.7.54-alpha**
- current source checkpoint: **v0.7.55-alpha**
- current source status: **SOURCE READY / PRE-BUILD GATE PENDING**
- production RSC7 YCD: **BLOCKED intentionally**
- local Autopilot mode: **MANUAL ONLY**

## Latest verified result — v0.7.54

Classification:

**PREFLIGHT VERIFIED — v0.7.53 13-ID motion signal is a quaternion angular-distance numerical floor**

Uploaded v0.7.54 research bundle:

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
ObservationErrors=0
```

All 13 target alternates are:

```text
ChannelLayout=StaticQuaternion
UniqueRawStates=1
RawStateTransitions=0
MaxScalarValueStep=0
MaxDecodedFrameAngleRad=0
```

The legacy sample-angle plateaus (~0.03956° / ~0.05595°) survive only because `2*acos(abs(dot(qA,qB)))` assumes exactly unit float quaternions.

Using a norm-corrected comparison on the supplied sample quaternions reduces the maximum target range to about:

```text
1.0745380149674385e-7 rad
~0.00000616°
```

well below the frozen 1e-5 rad motion epsilon.

Nine direct-control observations reproduce the same false-positive pattern with unchanged raw state and zero frame angle.

Evidence:

`docs/checkpoints/V0.7.54_GOLDEN_DEER_RESULT.md`

## Current research question — v0.7.55

**Norm-Safe Quaternion Motion Recensus**

Question:

After correcting quaternion angular distance for actual quaternion norms, do any of the 104 alternate IDs show real motion in the exact Pose Matcher sample population?

Only one measurement changes:

```text
legacy:
2 * acos(abs(dot(qA,qB)))

v0.7.55:
cosHalf = abs(dot(qA,qB)) / (length(qA) * length(qB))
angle = 2 * acos(clamp(cosHalf,0,1))
```

Frozen:

- exact sample population;
- same 9 deterministic sample times;
- decoder semantics;
- position metric;
- 1e-5 rad rotation epsilon;
- direct controls;
- mapping restrictions.

## Frozen safety state

```text
Rsc7TrackMapAuthoritative=false
ReadyForRsc7Bake=NO
ProductionRsc7Bake=BLOCKED
```

## Checkpoint package

Patch:

`patches/v0.7.55/creaturebridge.incremental.patch`

Patch SHA-256:

`0bbfc27ff12e6afbb79d1f04304c6e770f688b886496904ca21203224453c05e`

Gate:

`scripts/verify-v0755-delta.ps1`

Expected artifact:

`*.rsc8-pose-matcher-normsafe-motion-recensus.json`

## Immediate owner action

Autopilot remains manual.

From the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\automation\ctb-autopilot.ps1
```

It must run the v0.7.55 gate first and fail closed on any gate/build/artifact error.

Do not run production RSC7 bake.


## Approved post-v0.7.55 direction

Do **not** start v0.7.56 before v0.7.55 is owner-verified.

After v0.7.55 is classified:

```text
v0.7.56A
Causal Perturbation Calibration
10 known direct IDs
1 ID / trial
3 repetitions
local-space relative-to-parent measurement
unique dictionary/clip identity or proven reload
PASS only on 10/10 expected wins with no unrelated local bone above noise
        ↓
v0.7.56B
Alternate Causal Fingerprinting
8–16 IDs / batch
orthogonal temporal codes
guard frames
local-space correlation
        ↓
Effect Classification
        ↓
Authoritative Effect Map
```

Primary identity evidence must be local-space transform response. World-space is secondary only.

Allowed effect classes:

```text
DIRECT_BONE_EFFECT
PARENT_CHAIN_EFFECT
MULTI_BONE_EFFECT
CONTROL_HELPER
IK_EFFECT
PHYSICS_EFFECT
NO_RUNTIME_EFFECT
AMBIGUOUS
```

Independent future GTA research path:

```text
ResearchPartialBake=YES
ProductionBake=NO
Direct resolved tracks=256
Unresolved tracks=420 -> ExplicitDrop only
SilentDrop=false
```

The 23 zero/special tracks are not automatically discarded; root/special semantics must be classified first.

Full approved plan:

`docs/plans/V0.7.56_CAUSAL_PERTURBATION_PLAN.md`
