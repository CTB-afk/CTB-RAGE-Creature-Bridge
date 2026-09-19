# RedM Creature Lab v0.3.10 — Transform Capture Transport Drain Hotfix

Status: SOURCE READY / REAL RUNTIME VALIDATION PENDING

Built directly from the real v0.3.9 capture result.

v0.3.9 generated:
- 802 frames;
- 161 chunks.

Server received before old finalize timeout:
- 775 frames;
- 155 chunks.

The received 775-frame prefix is contiguous and scientifically useful, but the session is not canonical because complete=false.

v0.3.10:
- raises latent upload budget from 512000 to 1500000 B/s;
- raises hard finalize timeout from 30 s to 120 s;
- reports server drain progress every 5 s;
- keeps all transform recorder semantics unchanged.

ZIP SHA-256:
`8ed02ff90ba48620a9b4ccd1ba04bbdf98374c26df087cc7c27ff37a35b51916`

Checkpoint:
`docs/checkpoints/REDM_LAB_V0.3.9_CAPTURE_RESULT_V0.3.10_TRANSPORT.md`
