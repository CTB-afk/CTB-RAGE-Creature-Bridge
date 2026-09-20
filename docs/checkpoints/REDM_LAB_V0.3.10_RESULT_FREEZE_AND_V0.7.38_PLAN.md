# RedM Lab v0.3.10 real result — capture phase frozen

Date: 2026-09-19

## Real owner runtime evidence

v0.3.10 booted successfully with:
- A_C_Deer_01 profile;
- 150 seed bones / 104 alternate animation BoneIds;
- Personal PED auto snapshot using clone_exact;
- Ambient Native observer;
- FREE AUTO transform recorder;
- DERIVED_DIRECTION_ONLY rotation path (native bone rotation unavailable).

Several sessions were attempted in one runtime:

1. 24 frames / 5 chunks -> REC SAVED PASS.
2. 7 frames / 2 chunks -> REC SAVED PASS.
3. 132 frames / 27 chunks -> REC SAVED PASS.
4. 542 frames / 109 chunks -> FINALIZE INCOMPLETE.

The long session had useful client-side coverage:
- IDLE 11.0 s;
- WALK 1.8 s;
- TROT 2.3 s;
- CANTER 12.8 s;
- 4 transitions;
- max speed 10.43 m/s.

But the server stalled at exactly:
- 50 / 542 frames;
- 10 / 109 chunks;
for the remainder of the 120 s finalize window.

The uploaded failed-session files confirm:
- expectedFrames=542;
- expectedChunks=109;
- serverFramesReceived=50;
- serverChunksReceived=10;
- complete=false;
- finalizeTimeout=true;
- rotationNativeAvailable=false;
- rotationMode=DERIVED_DIRECTION_ONLY.

The received NDJSON is exactly the first 50 frames (0..49), all IDLE, with:
- 150/150 bone records per frame;
- 7,500 derived rotation samples;
- zero unresolved bone slots;
- zero non-finite numeric values;
- ~50.3 ms mean interval over the received prefix.

## Transport diagnosis

This is no longer treated as a recorder-science blocker.

Small and medium sessions prove the v0.3.10 server format/finalize path works. The long-session behavior is consistent with too many simultaneous latent transfers / latent stream queue saturation: the server receives exactly ten 5-frame chunks, then no further chunks progress.

A future lab-only transport fix should use ACK-gated single-flight (or a very small sliding window) chunk upload rather than launching an unbounded sequence of independent latent transfers.

## Project decision

Do NOT spend another iteration on RedM transport now.

The earlier v0.3.9 dataset already provides a contiguous 775-frame runtime prefix with:
- strong IDLE / TROT / CANTER coverage;
- 12 transitions;
- 150/150 bones;
- 116,250 finite transform samples;
- parent-local position + derived swing quaternion data.

That is sufficient to begin the next core-project experiment.

## Next core checkpoint — v0.7.38-alpha

Return to CodeX.

Build an evidence-only **RSC8 temporal rotation fingerprint export** for the 7 authoritative canonical Deer animations:

- canter/canter_slow -> mammal_q2 family;
- trot/trot_slow -> zzz_fast_mammal_q3 family;
- idle -> zzz_fast_mammal_q5 family.

For every TypeId=1 / TrackId=1 rotation BoneId:
- sample the decoded quaternion curve through the animation;
- canonicalize quaternion sign continuity;
- derive time-normalized angular-velocity fingerprints;
- preserve the 46 direct seed-tag anchors;
- preserve the 104 alternate IDs;
- associate the paired static position row where available;
- emit a JSON fingerprint artifact only.

Then compare source fingerprints against the existing RedM runtime seed-bone fingerprints.

Calibration gate:
- known 46 anchors must demonstrate useful self-identification/ranking before any alternate mapping can be trusted.

No mapping is promoted in v0.7.38.
ReadyForRsc7Bake remains NO.
No production YCD is written.
