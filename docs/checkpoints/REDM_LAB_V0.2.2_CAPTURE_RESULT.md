# RedM Lab v0.2.2 — real capture result

Date: 2026-09-19

## Result

**NETWORK TRANSPORT VERIFIED / CAPTURE TIMING NEEDS FIX**

The owner uploaded 20 real NDJSON chunk files from session `ctb_A_C_Deer_01_free_142138`.

```text
chunks              = 20/20 valid
frames              = 200
frame range         = 0..199 contiguous
JSON parse errors   = 0
target              = player
model               = 0x423417A7 (A_C_Deer_01)
bones/frame         = 150
bone samples        = 30,000
finite bone numbers = YES
capture span        = 12,057 ms
effective rate      = 16.505 Hz
sample delta        = 50..70 ms
mean delta          = 60.588 ms
median delta        = 65 ms
```

The previous `Reliable network event size overflow: ctb_lab:saveChunk` is not reproduced. This verifies the v0.2.2 latent-event / 10-frame transport path for at least 20 consecutive chunks / 200 frames.

## Timing issue

The intended interval is 50 ms / 20 Hz, but the real run averaged 60.588 ms/sample / 16.505 Hz.

Cause: v0.2.2 performs capture work and then waits the full 50 ms, so processing time is added to the desired interval.

## Position-only ambiguity

All 30,000 bone samples are finite. However 150 seed bones produced only 136 unique local-position trajectories and 9 exact duplicate trajectory groups in this run.

This is not proof of invalid bone resolution: helper/roll/muscle/control bones can share positions. It is evidence that position-only motion cannot be treated as a unique authoritative mapping signal.

## Manual capture labels

The same recording changed user-selected label during capture:
- FREE: 123 frames
- IDLE: 77 frames
- transition: frame 123, tMs 149663

These are user labels, not authoritative runtime animation identities.

## Next

v0.2.3 replaces the `capture -> Wait(50)` loop with an absolute-deadline scheduler and adds session-relative timing diagnostics.
