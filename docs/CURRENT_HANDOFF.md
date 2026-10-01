# CTB RAGE Creature Bridge — Current Handoff

Last updated: 2026-10-01

This is the **first file to read when continuing the project**.

## Repository

- repo: `CTB-afk/CTB-RAGE-Creature-Bridge`
- active branch: `feature/milestone-02-geometry`
- draft PR: **#2**
- latest owner-verified scientific checkpoint: **v0.7.55-alpha**
- current executable checkpoint: **v0.7.55-alpha — OWNER VERIFIED / CLOSED**
- prepared candidate: **v0.7.56A-alpha — OFFLINE VERIFIED / ATTEMPT #1 INVALID + CRASH / runtime-r3 DEPLOY PASS / SAFE PROBE PENDING**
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

## Latest verified result — v0.7.55

**Norm-Safe Quaternion Motion Recensus: PASS**

```text
Samples=22
Observations=1721
DirectIdsObserved=45
LegacyDirectIdsWithMotion=41
NormSafeDirectIdsWithMotion=41

AlternateNamespaceIds=104
AlternateIdsObserved=104
LegacyAlternateIdsWithMotion=13
NormSafeAlternateIdsWithMotion=0
NormSafeAlternateIdsWithRotationMotion=0
NormSafeAlternateIdsWithPositionMotion=0
AlternateIdsClearedByNormSafeMetric=13
```

Official closure:

```text
13 moving -> 0 moving
```

The direct-control count remains `41 -> 41`, so the norm-safe correction removes the numerical false positives without suppressing real control motion.

Maximum norm-safe alternate residual:

`1.6858739404357617e-7 rad`

Frozen threshold:

`1e-5 rad`

Evidence:

`docs/checkpoints/V0.7.55_GOLDEN_DEER_RESULT.md`

## Prepared checkpoint — v0.7.56A

**OFFLINE GATE-1 + GATE-2 VERIFIED. Runtime GATE-3/GATE-4 remain NOT_RUN. Automatic Autopilot remains PAUSED.**

The active build checkpoint remains `v0.7.55-alpha` intentionally. The prepared v0.7.56A candidate is recorded in `BUILD_MANIFEST.scientificState.preparedCandidate`.

Offline source now implements only:

- GATE-1 Normalization Fidelity;
- GATE-2 Target-Only Offline Delta.

Runtime GATE-3 Cache Identity and GATE-4 True Local Rotation remain `NOT_RUN`. Their RedM harness source is now prepared, but owner source verification is still pending.

Prepared patch SHA-256:

`c9f0af38b875dd3b80f7cf0c9fa27196cb6a943e7329872c3045cdc6b3a5e961`

Pre-build gate:

`scripts/verify-v0756a-delta.ps1`

## Next authorized checkpoint — v0.7.56A

**Causal Perturbation Calibration**

v0.7.56B remains blocked until v0.7.56A passes.

Frozen calibration requirements:

- 10 known direct IDs;
- one ID per independent trial;
- 3 repetitions per ID;
- local-space child-relative-parent transforms as primary evidence;
- unique dictionary/clip identity or proven reload for every trial;
- PASS only on 10/10 expected-bone wins;
- no unrelated local bone above the frozen noise threshold;
- no Hungarian, nearest, numeric, ordinal or similarity-based identity inference.

The CodeX RDR2 stack contains a real RSC8 YCD write path through `YcdFile.Save()` / `Rsc8DataWriter.Build(58)`. Runtime parent-local rotation capability must still be owner-proven and therefore remains part of the v0.7.56A fail-closed capability gate.

Design lock: `docs/checkpoints/V0.7.56A_CAUSAL_PERTURBATION_SOURCE.md`.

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


## v0.7.56A pre-build gate history

Owner run:

```text
v0.7.55 reconstruction = PASS
v0.7.56A reconstruction = PASS
v0.7.56A OFFLINE PRE-BUILD DELTA GATE = PASS
```

The PASS above was against the superseded patch SHA `04bd789344da78ec32b0c3ea9498f8c7cf160ddd599babdf1894d92ec0d3dd5b`. The first real owner build then exposed compile-only CS0019 in `AxisForCase`. The canonical patch was corrected without changing scientific semantics; amended SHA: `c9f0af38b875dd3b80f7cf0c9fa27196cb6a943e7329872c3045cdc6b3a5e961`. The pre-build gate must therefore be rerun.

Current state:

```text
PRE-BUILD GATE                    PASS
GATE-1 Normalization Fidelity     PASS
GATE-2 Target-Only Offline Delta  PASS
GATE-3 Runtime Cache Identity     NOT RUN
GATE-4 True Local Rotation        NOT RUN
Automatic Autopilot              PAUSED
v0.7.56B                          LOCKED
```

### v0.7.56A offline result

```text
Trials                   = 30 / 30
GeneratedResources       = 60 / 60
NormalizationGatePass    = PASS
TargetOnlyDeltaGatePass  = PASS
ReopenGatePass           = PASS
OfflineGatePass          = PASS
Classification           = OFFLINE_READY_RUNTIME_PENDING
RuntimeCacheIdentityGate = NOT_RUN
TrueLocalRotationGate    = NOT_RUN
```

Evidence: `docs/checkpoints/V0.7.56A_OFFLINE_RESULT.md`.

### Runtime GATE-3/GATE-4 source

Prepared and frozen:

- `docs/checkpoints/V0.7.56A_RUNTIME_GATE34_SOURCE.md`
- `docs/checkpoints/V0.7.56A_RUNTIME_GATE34_EXECUTION_CONTRACT.md`
- kit SHA-256 `ac6b2e3156eb2fffeecd9dc08335b07c832d013c0e69290980e3602b676b3d79`
- `scripts/verify-v0756a-runtime-source.ps1`
- `scripts/prepare-v0756a-redm-runtime.ps1`

The repository-side reconstructed snapshot bytes match the frozen SHA.

Owner Windows source gate: **PASS**

```text
Runtime source fingerprint:
00ae2222af55fb8c707333a2598f5829fe0a5f74ad7555172f3baab01fb6ee0f

Runtime kit SHA-256:
ac6b2e3156eb2fffeecd9dc08335b07c832d013c0e69290980e3602b676b3d79
```

GATE-3/GATE-4 themselves remain NOT_RUN.

### Runtime source-gate launcher fix

The first owner source-gate attempt did not execute the gate. PowerShell evaluated `$PSScriptRoot` as empty inside the `RepoRoot` parameter default, causing `Join-Path` to stop before runtime-kit reconstruction.

Both repository wrappers now resolve the script directory after parameter binding from `$MyInvocation.MyCommand.Path`.

Classification: **launcher-only fix**. The frozen runtime kit bytes and SHA-256 are unchanged, and GATE-3/GATE-4 remain NOT_RUN.

### Next owner action

```powershell
git pull --ff-only; powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\prepare-v0756a-redm-runtime.ps1 -NoDeploy
```

Owner staging result: **PASS**

```text
Verified YCD identities = 60 / 60
Seed bone profile       = 150 / 150
Offline artifact SHA256 = 329a20716dc05a6af8e41f02438118b909cf43cb1c41d202d399a45d8872995a
Runtime fingerprint     = 00ae2222af55fb8c707333a2598f5829fe0a5f74ad7555172f3baab01fb6ee0f
Package SHA256          = 1d550bc2efb8a36898bcb0b623d5bb6622028e1e65a722263e149a3a97af71e2
Deployment              = NOT RUN
```

The deployment wrapper now preflights `server.cfg` before copying any resource. Next authorized action is deployment only; runtime GATE-3/GATE-4 still remain NOT_RUN. v0.7.56B remains locked and Autopilot remains paused.


### Evidence packaging note

The compact research bundle from the owner run does not include the new causal-offline JSON or the generated 60-YCD package. The standalone causal artifact was generated and parsed successfully because loose diagnostics were retained. This is non-blocking for the verified offline result, but preserve the standalone artifact separately.


### Staging owner PASS

```text
[PASS] v0.7.56A RedM runtime package prepared.
Verified YCD identities: 60 / 60
Seed bone profile: 150 / 150
Package SHA256: 1d550bc2efb8a36898bcb0b623d5bb6622028e1e65a722263e149a3a97af71e2
NoDeploy selected; resource was staged only.
```

Deployment has not happened yet. GATE-3/GATE-4 remain NOT_RUN.


### RedM deployment owner PASS

```text
Resource: ctb_v0756a_gate34
ServerDataRoot: F:\Redm(standlone)\server-data
Deployed resource: F:\Redm(standlone)\server-data\resources\[ctb]\ctb_v0756a_gate34
Verified YCD identities: 60 / 60
Seed bone profile: 150 / 150
Deployed package SHA256: d255eb0b34c85acf3543b4ff08bec63246ca8702eab231b01acfcad77edb158c
```

Deployment is verified only. No runtime causal trial has run yet.

Next manual runtime sequence:

```text
FXServer console:
refresh
ensure ctb_v0756a_gate34

RedM F8 after joining:
ctb56a_gate34
```

Do not open v0.7.56B unless the resulting runtime artifact satisfies the frozen 30/30 PASS contract.


### First RedM runtime start — INVALID before GATE-3/GATE-4

FXServer rejected `ctb_v0756a_gate34` before creating its script environment:

```text
Resource ctb_v0756a_gate34 does not contain the RedM pre-release warning in fxmanifest.lua.
Couldn't start resource ctb_v0756a_gate34.
```

Classification: **INVALID BEFORE GATE / MANIFEST-ONLY COMPATIBILITY**.

No GATE-3 cache evidence, GATE-4 local-rotation evidence, baseline capture, or pulse capture ran.

Compatibility-r2 is now implemented deterministically by the repository wrappers while keeping the frozen kit bytes unchanged:

```text
Required manifest line:
rdr3_warning 'I acknowledge that this is a prerelease build of RedM, and I am aware my resources *will* become incompatible once RedM ships.'

compat fxmanifest SHA256:
4f242288d01a4d2e26a0bfb1c4b48d03afd49f36907f239bb6f564559dfb2a15

expected runtime fingerprint:
304faf4e2d4c2da5c19bd87c3928eecfc496d4a328410f68c02400ec0c926aab
```

The previous source fingerprint `00ae2222af55fb8c707333a2598f5829fe0a5f74ad7555172f3baab01fb6ee0f` and deploy remain preserved as historical evidence but are superseded for runtime start.

### Next owner action

```powershell
git pull --ff-only; powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify-v0756a-runtime-source.ps1
```

Only after compatibility-r2 source gate PASS should the RedM resource be rebuilt/redeployed.


### Runtime Attempt #1 — INVALID + owner crash

Preserved evidence: `evidence/runtime/v0.7.56A/v0756a_gate34_20261001T162918Z_1.json`

Checkpoint: `docs/checkpoints/V0.7.56A_RUNTIME_ATTEMPT1_INVALID_CRASH.md`

```text
Source fingerprint      = 304faf4e2d4c2da5c19bd87c3928eecfc496d4a328410f68c02400ec0c926aab
Classification          = INVALID
ValidIdentityProofs     = 0 / 60
ValidTrials             = 0 / 30
First baseline          = ctb56a_db88_r01_base
Loaded                  = true
Playing                 = false
TimeProgression         = false
PhaseControl            = false
Elapsed harness time    = 2100 ms
Gate-4 pose capture     = NOT REACHED
Owner client crash      = OBSERVED shortly after command
```

The result proves the first custom dictionary loaded but the expected clip never entered playing state. Full `ctb56a_gate34` playback is therefore blocked; do not retry it.

### runtime-r3 crash-safe path

Prepared source transform:

```text
Mode                     = RESOLVE_ONLY_NO_TASK_PLAY_ANIM
Full command             = BLOCKED
Safe probe command       = ctb56a_gate34_probe
Probe identities         = 1 (first baseline only)
Spawn deer               = NO
TaskPlayAnim             = NO
GATE-4 matrix capture    = NO
fxmanifest SHA256        = 1853c136f3d1fc8dae1f17caaa6b3b70a29b1e05366cd977799949ef654b794c
client/main.lua SHA256   = 152208391e18f9b71384d564eb6885699e92698b8df09f03ae99bfa76a503ada
expected fingerprint     = 8a774033c824e02642d89433bf10c08c300192a2587bb797bcc618840da0bd31
```

The safe probe checks dictionary load plus clip resolution only. A successful probe is diagnostic and does not pass GATE-3/GATE-4.

### Next owner action

```powershell
git pull --ff-only; powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify-v0756a-runtime-source.ps1
```

Do not redeploy or invoke either RedM runtime command until runtime-r3 source gate passes.


### runtime-r3 source gate — OWNER PASS

Owner reran the source gate after the crash-safe transform.

```text
RedM manifest compatibility   = PASS
fxmanifest SHA256             = 1853c136f3d1fc8dae1f17caaa6b3b70a29b1e05366cd977799949ef654b794c
runtime-r3 client SHA256      = 152208391e18f9b71384d564eb6885699e92698b8df09f03ae99bfa76a503ada
Runtime source fingerprint    = 8a774033c824e02642d89433bf10c08c300192a2587bb797bcc618840da0bd31
Canonical runtime kit SHA256  = ac6b2e3156eb2fffeecd9dc08335b07c832d013c0e69290980e3602b676b3d79
Source gate                   = PASS
```

Safety remains enforced:

```text
ctb56a_gate34       = BLOCKED
ctb56a_gate34_probe = AUTHORIZED AFTER DEPLOY
TaskPlayAnim        = DISABLED in probe
GATE-3              = INVALID / NOT PROVEN
GATE-4              = INVALID / NOT PROVEN
v0.7.56B            = LOCKED
Production RSC7     = BLOCKED
```

Next authorized action is runtime-r3 deployment only.


### runtime-r3 deployment — OWNER PASS

```text
Runtime source fingerprint = 8a774033c824e02642d89433bf10c08c300192a2587bb797bcc618840da0bd31
Verified YCD identities     = 60 / 60
Seed bone profile           = 150 / 150
Package SHA256              = fb80f9faa27b4ee2d42d82015629d9cf6c2cae8f61a4733ccfb07856588fa21e
Deployed resource           = F:\Redm(standlone)\server-data\resources\[ctb]\ctb_v0756a_gate34
```

Next authorized action is **resolve-only probe only**:

```text
FXServer: refresh; ensure ctb_v0756a_gate34
RedM F8: ctb56a_gate34_probe
```

Do not run `ctb56a_gate34`; full playback remains blocked after the owner crash.
