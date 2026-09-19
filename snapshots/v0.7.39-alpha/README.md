# v0.7.39-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

v0.7.39 fixes only the v0.7.38 temporal rotation decoder.

Real v0.7.38 output proved the export plumbing/cardinality, but only 88,462 / 120,138 raw rotation samples were unit-like because the diagnostic used `EvaluateVector(frame)` and normalized the raw result.

v0.7.39:
- uses the track's real `EvaluateQuaternion(int)` path;
- fails closed if that evaluator is unavailable;
- emits fingerprint format v2;
- records evaluator paths;
- keeps the 46 anchors as the calibration gate;
- promotes no alternate mapping;
- keeps production RSC7 bake blocked.

Build ZIP SHA-256:
`925ffd802b0ac1c89968cdbf87e481c080afc7e27ac32376952c881490c87ea4`

Patch SHA-256:
`cdcf2931190da249bc50cc8dbb60342ca5432f63f261451780a4af2bb7d8b4dd`

Detailed checkpoints:
- `docs/checkpoints/V0.7.38_PREFLIGHT_RESULT.md`
- `docs/checkpoints/V0.7.39_SOURCE_CHECKPOINT.md`
