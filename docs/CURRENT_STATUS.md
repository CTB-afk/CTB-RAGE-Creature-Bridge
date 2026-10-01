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
| v0.7.55 norm-safe recensus | **OWNER VERIFIED — 13 -> 0** |
| v0.7.53 13-ID tiny motion signal | **NUMERICAL ANGULAR-METRIC FALSE POSITIVE** |
| 104 alternate BoneId mapping | **BLOCKED / unresolved** |
| Prepared candidate | **v0.7.56A — OFFLINE VERIFIED / ATTEMPT #1 INVALID + CRASH / runtime-r3 DEPLOY PASS / SAFE PROBE PENDING** |
| v0.7.56A pre-build gate | **PASS — amended canonical patch** |
| Autopilot | **PAUSED / manual candidate switch only** |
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

## Latest verified checkpoint — v0.7.55

```text
Samples=22
Observations=1721

Direct:
LegacyMoving=41
NormSafeMoving=41

Alternates:
Observed=104/104
LegacyMoving=13
NormSafeMoving=0
RotationMoving=0
PositionMoving=0
ClearedByNormSafeMetric=13
```

Maximum alternate norm-safe residual:

`1.6858739404357617e-7 rad`

Frozen epsilon:

`1e-5 rad`

Conclusion:

**v0.7.55 closes the motion-census branch. The 13 legacy movers were numerical false positives.**

Detailed evidence:

`docs/checkpoints/V0.7.55_GOLDEN_DEER_RESULT.md`

## Next authorized experiment — v0.7.56A

**Causal Perturbation Calibration**

Only the 10 known direct-ID calibration stage is authorized. v0.7.56B alternates remain blocked until 56A passes.

Primary response evidence:

```text
LocalPosition(child relative to parent)
LocalRotation(child relative to parent)
DeltaLocalTransform
```

World-space movement is secondary diagnostic evidence only.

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


### v0.7.56A offline source preparation

```text
GATE-1 Normalization Fidelity     PASS
GATE-2 Target-Only Offline Delta  PASS
GATE-3 Runtime Cache Identity     NOT RUN
GATE-4 True Local Rotation        NOT RUN

Trial pairs expected = 30
Generated YCDs      = 60
v0.7.56B            = LOCKED
Autopilot            = PAUSED
```

The active `BUILD_MANIFEST.currentSourceCheckpoint` remains `v0.7.55-alpha` until explicit activation.

### v0.7.56A compile-only owner-build finding

The first owner build reached the prepared v0.7.56A source and failed before GATE-1/GATE-2 execution with `CS0019` at `Rdr2CausalPerturbationOfflineProbe.cs:853`.

Canonical fix: `caseIndex % 3 switch` -> `(caseIndex % 3) switch`. This is compile-only; the deterministic X/Y/Z axis policy and all frozen scientific parameters are unchanged.

The prior pre-build PASS is superseded because the canonical patch bytes changed. New patch SHA-256: `c9f0af38b875dd3b80f7cf0c9fa27196cb6a943e7329872c3045cdc6b3a5e961`. Next action: rerun `scripts/verify-v0756a-delta.ps1`. Autopilot remains paused.


### v0.7.56A offline owner result

```text
Trials=30/30
GeneratedResources=60/60
NormalizationGatePass=PASS
TargetOnlyDeltaGatePass=PASS
ReopenGatePass=PASS
OfflineGatePass=PASS
Classification=OFFLINE_READY_RUNTIME_PENDING
RuntimeCacheIdentityGate=NOT_RUN
TrueLocalRotationGate=NOT_RUN
```

The writable RSC8 normalization/pulse path is now offline-verified. This does not identify any alternate BoneId. Runtime GATE-3/GATE-4 remain mandatory before v0.7.56A can be considered complete; v0.7.56B and production RSC7 bake remain locked.

Detailed evidence: `docs/checkpoints/V0.7.56A_OFFLINE_RESULT.md`.


### v0.7.56A runtime GATE-3/GATE-4 source

Status: **SOURCE READY / OWNER SOURCE GATE PENDING / RUNTIME NOT RUN**.

Frozen kit SHA-256:

`ac6b2e3156eb2fffeecd9dc08335b07c832d013c0e69290980e3602b676b3d79`

The harness proves exact runtime dictionary/clip identity and animation-time progression for GATE-3, then uses full `GET_PED_BONE_MATRIX` basis data to derive parent-local transforms for GATE-4. Any cache/measurement/native failure is INVALID rather than scientific FAIL. All 30 baseline identities run before pulse interpretation so the noise model is frozen first.

Owner source gate is still pending:

`scripts/verify-v0756a-runtime-source.ps1`

GATE-3/GATE-4 remain NOT_RUN; v0.7.56B and production RSC7 remain locked.


### Runtime source-gate first attempt

The first owner attempt stopped before source verification because `$PSScriptRoot` was empty inside the wrapper parameter-default expression. No runtime kit was executed and no scientific gate ran.

Classification: **INVALID BEFORE GATE / LAUNCHER-ONLY**.

Both `verify-v0756a-runtime-source.ps1` and `prepare-v0756a-redm-runtime.ps1` now resolve `RepoRoot` in the script body via `$MyInvocation.MyCommand.Path`. The frozen kit SHA remains `ac6b2e3156eb2fffeecd9dc08335b07c832d013c0e69290980e3602b676b3d79`.

Owner source gate: **PENDING RETRY**. GATE-3/GATE-4 remain NOT_RUN.


### v0.7.56A runtime source gate owner PASS

```text
[PASS] v0.7.56A runtime GATE-3/GATE-4 source gate passed.
Runtime source fingerprint = 00ae2222af55fb8c707333a2598f5829fe0a5f74ad7555172f3baab01fb6ee0f
Runtime kit SHA-256        = ac6b2e3156eb2fffeecd9dc08335b07c832d013c0e69290980e3602b676b3d79
```

Safety verifier confirmed no `DERIVED_DIRECTION_ONLY` fallback, no `GetPedBoneIndex` mapping, v0.7.56B locked, and production RSC7 blocked.

This is **source verification only**. GATE-3 and GATE-4 remain NOT_RUN. Next authorized action is staging/verification of the 60 YCDs and 150/150 seed-bone profile with `-NoDeploy`.


### v0.7.56A runtime staging owner PASS

```text
Runtime source gate       = PASS
Verified YCD identities   = 60 / 60
Seed bone profile         = 150 / 150
Offline artifact SHA256   = 329a20716dc05a6af8e41f02438118b909cf43cb1c41d202d399a45d8872995a
Runtime source fingerprint= 00ae2222af55fb8c707333a2598f5829fe0a5f74ad7555172f3baab01fb6ee0f
Package SHA256            = 1d550bc2efb8a36898bcb0b623d5bb6622028e1e65a722263e149a3a97af71e2
Deployment                = NOT RUN
```

This proves the runtime package can be reconstructed and staged from the owner evidence without changing the frozen runtime source. The next step is deployment into the manual RedM lab only. GATE-3/GATE-4 themselves remain NOT_RUN.


### v0.7.56A RedM deployment owner PASS

```text
Resource                 = ctb_v0756a_gate34
Verified YCD identities  = 60 / 60
Seed bone profile        = 150 / 150
Deployed package SHA256  = d255eb0b34c85acf3543b4ff08bec63246ca8702eab231b01acfcad77edb158c
Deployment path          = F:\Redm(standlone)\server-data\resources\[ctb]\ctb_v0756a_gate34
GATE-3                    = NOT_RUN
GATE-4                    = NOT_RUN
```

The next evidence level is manual RedM runtime execution. Deployment success alone does not validate cache identity or local-rotation capability.


### v0.7.56A first RedM start — manifest INVALID

FXServer refused to start `ctb_v0756a_gate34` because its `fxmanifest.lua` did not include the mandatory RedM prerelease `rdr3_warning` acknowledgement.

```text
Classification = INVALID BEFORE GATE
GATE-3         = NOT_RUN
GATE-4         = NOT_RUN
Baseline       = NOT_RUN
Pulse          = NOT_RUN
```

A deterministic compatibility transform is now applied by both runtime wrappers. It adds only the required RedM manifest acknowledgement and changes the resource version label from `runtime-r1` to `runtime-r2`; client/server causal logic and all scientific thresholds remain unchanged.

```text
Canonical kit SHA (unchanged) = ac6b2e3156eb2fffeecd9dc08335b07c832d013c0e69290980e3602b676b3d79
Compat fxmanifest SHA          = 4f242288d01a4d2e26a0bfb1c4b48d03afd49f36907f239bb6f564559dfb2a15
Expected compat fingerprint    = 304faf4e2d4c2da5c19bd87c3928eecfc496d4a328410f68c02400ec0c926aab
```

Source gate must be rerun before redeployment.


### v0.7.56A Runtime Attempt #1 — INVALID + crash safety freeze

Owner runtime artifact is preserved at `evidence/runtime/v0.7.56A/v0756a_gate34_20261001T162918Z_1.json` and classified **INVALID**, not scientific FAIL.

```text
ValidIdentityProofs        = 0 / 60
ValidTrials                = 0 / 30
RuntimeCacheIdentityGate   = INVALID / NOT PROVEN
TrueLocalRotationGate      = INVALID / NOT PROVEN
First dictionary loaded    = YES
First clip playing         = NO
TaskPlayAnim attempt       = YES
GATE-4 pose capture        = NO
Owner client crash         = YES
```

The first baseline stopped after about 2.1 seconds. No pulse trial was reached. Offline GATE-1/GATE-2 remain PASS and are not invalidated by this runtime apparatus failure.

Full playback is now **BLOCKED**. runtime-r3 introduces only a one-identity resolve-only diagnostic using dictionary load + `GET_ANIM_DURATION`; it does not spawn the deer and does not call `TaskPlayAnim`.

```text
runtime-r3 fxmanifest SHA = 1853c136f3d1fc8dae1f17caaa6b3b70a29b1e05366cd977799949ef654b794c
runtime-r3 client SHA     = 152208391e18f9b71384d564eb6885699e92698b8df09f03ae99bfa76a503ada
expected fingerprint      = 8a774033c824e02642d89433bf10c08c300192a2587bb797bcc618840da0bd31
next source gate          = scripts/verify-v0756a-runtime-source.ps1
```

v0.7.56B remains LOCKED and production RSC7 remains BLOCKED.


### runtime-r3 crash-safe source gate — PASS

Owner-verified values:

```text
fxmanifest SHA256          = 1853c136f3d1fc8dae1f17caaa6b3b70a29b1e05366cd977799949ef654b794c
client/main.lua SHA256     = 152208391e18f9b71384d564eb6885699e92698b8df09f03ae99bfa76a503ada
runtime source fingerprint = 8a774033c824e02642d89433bf10c08c300192a2587bb797bcc618840da0bd31
runtime kit SHA256         = ac6b2e3156eb2fffeecd9dc08335b07c832d013c0e69290980e3602b676b3d79
```

This PASS validates the crash-safe source transform only. It does not change the scientific runtime status: GATE-3 and GATE-4 remain INVALID / NOT PROVEN from attempt #1. Full playback remains blocked. Next action: deploy runtime-r3, then run only `ctb56a_gate34_probe`.


### runtime-r3 crash-safe deployment — PASS

```text
Package SHA256     = fb80f9faa27b4ee2d42d82015629d9cf6c2cae8f61a4733ccfb07856588fa21e
Resource path      = F:\Redm(standlone)\server-data\resources\[ctb]\ctb_v0756a_gate34
Safe probe         = ctb56a_gate34_probe
Full playback      = BLOCKED
Runtime probe      = NOT_RUN
```

Deployment does not change GATE-3/GATE-4 status. They remain INVALID / NOT PROVEN from attempt #1 until a new validated apparatus exists.
