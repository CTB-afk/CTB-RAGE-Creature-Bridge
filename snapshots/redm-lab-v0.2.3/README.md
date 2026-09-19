# CTB RedM Creature Lab v0.2.3

Status: **timing hotfix ready / real retest pending**.

Verified input from v0.2.2:
- 20/20 latent chunks valid;
- 200 contiguous frames;
- 150 bones/frame;
- prior reliable-event overflow resolved;
- actual cadence 16.505 Hz vs 20 Hz target.

v0.2.3 changes only timing/scheduler diagnostics:
- absolute-deadline scheduling;
- session-relative `sessionMs`;
- skipped-deadline count;
- max scheduler lateness;
- no change to latent transport, NUI, Deer model path, 150 seed bones or 104 alternate IDs.

Build ZIP SHA-256:
`d6798cb374fd9ef490efaa2342c7261d718fc0313e4d8e7af18e315441664565`

Apply the accompanying patch to the previously archived v0.2.2 source if the exact ZIP is unavailable.
