# RedM Lab v0.2.4 — real capture verification

Date: 2026-09-19

Session: `ctb_A_C_Deer_01_free_1635740`

## Acceptance result

**PASS — v0.2.4 DATA INTEGRITY + TIMING VERIFIED**

Uploaded completed-session files:
- `*_meta.json`
- `*_frames.ndjson`
- `*_summary.json`

Exactly 3 session files were produced.

### Finalization integrity

```text
complete                  = true
expectedFrames            = 431
serverFramesReceived      = 431
expectedChunks            = 44
serverChunksReceived      = 44
captureFileCount          = 3
```

The v0.2.4 finalize/ACK protocol therefore closes the v0.2.2 loss observed at stop.

### Timing

```text
frames                    = 431
frame IDs                 = 0..430 contiguous
session span              = 21,495 ms
target interval           = 50 ms
effective rate            = 20.0047 Hz
mean interval             = 49.988 ms
median interval           = 50 ms
min / max interval        = 33 / 67 ms
schedulerSkippedDeadlines = 1
schedulerMaxLatenessMs    = 67
```

The absolute-deadline scheduler fixes the v0.2.2 ~16.5 Hz cadence error.

### Model / bone integrity

```text
target                    = player
model                     = 0x423417A7 (A_C_Deer_01)
resolved bones            = 150/150
bones per frame           = 150
bone samples              = 64,650
invalid/unresolved slots  = 0
non-finite values         = 0
JSON parse errors         = 0
```

### Position-only ambiguity remains

150 seed bones produced **137 unique positional trajectories** in this session.

There are **10 exact duplicate trajectory groups**, including:
- SKEL_ROOT / SKEL_Spine_Root / OH_TorsoDir / OH_Incline
- SKEL_Head / OH_LookDir / PH_HeadProp
- MS_Muscle_003 / MB_Muscle_003
- MS_Muscle_005 / MB_Muscle_005
- SKEL_R_UpperArm / RB_R_ArmRoll
- MS_Muscle_004 / MB_Muscle_004
- MS_Muscle_001 / MB_Muscle_001
- RB_R_BumRoll / RB_R_ThighRoll
- RB_L_ThighRoll / RB_L_BumRoll
- OH_FacingDir / OH_UpperFixup

Conclusion: position-only temporal matching is still not sufficiently unique for authoritative 104-ID resolution. Rotation/quaternion/hierarchy evidence remains necessary.

## File hashes

- frames NDJSON: `4285107ed51a152d1dcaa539b8c5bf8018e04b87fce39d63d65adab865241817`
- meta JSON: `1982edfbb2a37807328bfe1f87861e3ea160804571fd91add28412b932b0462e`
- summary JSON: `d7d30d2fa70f2840d2d3c17d9d69f45bad64515c7aea9054c79cf5016a41f145`

## Next

v0.2.4 becomes the verified baseline.

Next research feature:
1. Ambient Native Deer Observer without task injection.
2. Environment context per frame.
3. Then bone rotation/quaternion and true parent-local transforms.
