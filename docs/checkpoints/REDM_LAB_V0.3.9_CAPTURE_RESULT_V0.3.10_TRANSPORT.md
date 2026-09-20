# RedM Creature Lab v0.3.9 real project-primary capture result / v0.3.10 transport hotfix

Date: 2026-09-19

## Owner runtime log

Real v0.3.9 run proved:

- profile load: A_C_Deer_01, 150 bones, 104 alternates;
- Personal PED auto snapshot: model 0x00B69710, source clone_exact;
- Personal human PED restore: PASS repeatedly;
- Ambient Native Deer observer selection: PASS;
- Skeleton / map path active;
- Bone map: 150/150;
- FREE AUTO capture: PASS;
- transform recorder rotation path: DERIVED_DIRECTION_ONLY;
- native GetEntityBoneRotation availability: false.

Client-side session summary before upload drain:

```text
AUTO COVERAGE | idle=16.7s walk=0.5s trot=19.4s canter=6.9s transitions=12 maxSpeed=7.92m/s | rotation=DERIVED_DIRECTION_ONLY
REC UPLOAD | waiting for server ACK | 802 frames | 161 chunks
```

Server finalize result:

```text
REC FINALIZE INCOMPLETE | server got 775 frames / 155 chunks
```

## Uploaded 3-file session

Session: `ctb_A_C_Deer_01_free_127366`

Meta proves:
- format CTB-REDM-CREATURE-LAB-v3;
- transformRecorderSchema=3;
- targetMode=ambient;
- targetSource=ambient_native_observer;
- ambientObserverOnly=true;
- resolvedBoneCount=150;
- personalPedRestore.ready=true;
- personalPedRestore.source=clone_exact;
- rotation source codes preserve native vs derived evidence.

Summary:
- expectedFrames=802;
- expectedChunks=161;
- serverFramesReceived=775;
- serverChunksReceived=155;
- complete=false;
- finalizeTimeout=true;
- rotationNativeAvailable=false;
- rotationNativeSuccesses=0;
- rotationDerivedSamples=120300;
- locomotionTransitions=12;
- max speed 7.92085981369018 m/s.

## Offline integrity analysis of the received NDJSON

Received file:
- 775 valid JSON frames;
- frame ids 0..774 contiguous;
- no internal frame gaps;
- 150/150 bone records present in every received frame;
- 116,250 bone samples total;
- all bone numeric values finite;
- all 116,250 bone samples use rotationSource=2 (derived swing);
- derived world and parent-local quaternion norms are numerically unit length;
- received time span from first to last frame: 41.688 s;
- 774 intervals;
- mean interval 53.860 ms;
- median interval 54 ms;
- effective received cadence ~=18.57 Hz.

Received locomotion state coverage measured from frame timestamps:
- IDLE ~=16.77 s;
- WALK ~=0.50 s;
- TROT ~=17.55 s;
- CANTER ~=6.87 s;
- 12 confirmed state transitions.

The client summary contains ~1.8 s more TROT because the final 27 generated frames did not reach the server before finalize timeout.

## Diagnostic transform uniqueness

Using deterministic rounding to 1e-5 only as a research diagnostic:

- world-position trajectories: 136 unique / 150;
- parent-local-position trajectories: 137 unique / 150;
- parent-local-derived-quaternion trajectories: 139 unique / 150;
- combined parent-local position + derived quaternion: 140 unique / 150.

Interpretation:
- transform-rich capture adds discrimination beyond position-only recording;
- the remaining duplicate groups mean this is not by itself an authoritative BoneId resolver;
- derived swing quaternions still do not prove axial twist.

## Canonical gait relevance

The previously verified authoritative deer gait mappings already cover the 7 canonical unique animations through three relevant gait families:

- canter/canter_slow -> mammal_q2@deer@0_0 / 0_1;
- trot/trot_slow -> zzz_fast_mammal_q3@deer@0_0 / 0_1 / 0_2;
- idle -> zzz_fast_mammal_q5@deer@0_0 / 0_1.

Therefore the very short WALK coverage in this v0.3.9 session is not a blocker for the current 7-animation BoneId solver. WALK can remain optional diagnostic coverage.

## Main failure

The capture data itself is useful, but this session must NOT be promoted as the canonical runtime dataset because transport finalization is incomplete.

Generated payload rate for transform-rich frames exceeds the old conservative latent drain budget closely enough that a tail backlog remained when the 30 s finalize timeout expired.

The server deleted the session after timeout, so the final 6 chunks / 27 frames could not be accepted afterward.

## Current source — RedM Lab v0.3.10

Status: **transport drain hotfix source ready / runtime validation pending**.

Changes:
- latent BPS: 512000 -> 1500000;
- hard finalize timeout: 30 s -> 120 s;
- finalization still completes immediately when all expected chunks arrive;
- server emits finalize drain progress every 5 s;
- client logs:
  `REC DRAIN | server=X/Y frames | A/B chunks`.

Recorder schema, Personal PED, Ambient Observer, FREE AUTO classifier and transform semantics are unchanged.

ZIP SHA-256:

`8ed02ff90ba48620a9b4ccd1ba04bbdf98374c26df087cc7c27ff37a35b51916`

## Acceptance for next run

One new Ambient Native FREE AUTO session is enough.

PASS requires:
- complete=true;
- serverFramesReceived == expectedFrames;
- serverChunksReceived == expectedChunks;
- no finalizeTimeout;
- 150 bones/frame;
- no non-finite transform data.

The user does NOT need to chase WALK. Prefer natural IDLE + TROT + CANTER transitions.

After one complete v0.3.10 session, freeze RedM capture development and move back to the main CodeX solver:
- emit per-RSC8-rotation-track temporal fingerprints for the 7 canonical animations;
- compare those fingerprints against the runtime seed-bone temporal fingerprints;
- combine temporal cost with the calibrated v0.7.37 static-position cost;
- use 46 direct anchors for calibration;
- do not promote mappings unless confidence / bijection / anchor checks pass.
