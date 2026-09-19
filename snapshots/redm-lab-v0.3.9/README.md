# RedM Creature Lab v0.3.9 — Project Primary Auto Capture

Status: **SOURCE READY / RUNTIME VALIDATION PENDING**

Core additions:
- automatic Personal Human PED snapshot;
- persistent last-known Human model across resource restarts;
- exact appearance clone/restore when RedM ClonePed APIs work;
- UI primary mode is one FREE AUTO capture;
- automatic Idle / Walk / Trot / Canter classification + transition tracking;
- live coverage tracker;
- entity quaternion;
- 150-bone transform-rich samples;
- native bone rotation when available;
- direction-derived swing quaternion fallback when native rotation is unavailable;
- parent-local position + quaternion;
- 5-frame latent chunks to account for the larger payload.

Important:
- locomotion names are kinematic labels, not authoritative Rockstar clip identities;
- derived rotation source does not contain authoritative axial twist;
- production RSC7 YCD stays blocked until the 104 alternate IDs are solved with evidence.

ZIP SHA-256:
`f4a31c1713423b090e9a212b6de4513bf8887ce6a7001ca47dec1342eb82c7a5`

Local exact patch SHA-256:
`1531b583e72caa3fb8091a39efe9e5734c80b1aae80bebaa10cc89a3014e36b2`

Checkpoint:
`docs/checkpoints/REDM_LAB_V0.3.9_PROJECT_PRIMARY_AUTO_CAPTURE.md`
