# RedM Creature Lab v0.3.9 — Project Primary Auto Capture

Date: 2026-09-19

Status: **SOURCE READY / REAL RUNTIME VALIDATION PENDING**

## Purpose

v0.3.9 stops expanding research utilities and returns the RedM lab to the core CTB RAGE Creature Bridge blocker:

- canonical Deer animation set: 7 unique animations / 699 tracks;
- body rotation namespace: 150 IDs;
- 46 direct IDs already proven;
- 104 alternate RSC8 BoneIds still unresolved;
- production RSC7 YCD remains intentionally blocked.

The new recorder is designed to collect temporal transform evidence for solving those 104 IDs.

## 1. Personal PED auto restore

The old visible-human restore path is extended so the user does not need to configure a human PED manually.

Behavior:

- after resource startup, if the player is Human, capture the current human PED automatically;
- immediately before `Player -> Deer`, refresh the snapshot;
- save the human model hash in a resource KVP so a resource restart while already transformed to Deer can still restore the last known human model;
- when RedM exposes `ClonePed`, keep an invisible local appearance template;
- on restore, use `ClonePedToTarget` / native `0xE952D6431689AD9A` when available to copy the personal metaped appearance back to the restored player;
- if exact appearance cloning is unavailable (or the resource was restarted), fall back to the already-proven model + visible outfit restore path.

UI button is now:

`Restore Personal PED (AUTO)`

The exact clone path must still be verified on the owner's real RedM runtime.

## 2. FREE AUTO locomotion capture

The normal UI recorder path is reduced to one project-primary mode:

`FREE AUTO — Full Locomotion Session`

The user no longer has to manually select Idle / Walk / Trot / Canter.

Every frame is assigned a kinematic locomotion label from runtime speed:

- IDLE;
- WALK;
- TROT;
- CANTER.

State changes are debounced for 250 ms before being promoted, and transitions such as `WALK->TROT` are recorded automatically.

Initial research thresholds:

- Idle max: 0.18 m/s;
- Walk max: 2.20 m/s;
- Trot max: 5.00 m/s;
- above Trot max: Canter.

These are **kinematic research labels**, not claims that Rockstar's exact internal clip/state name has been identified.

The menu shows:

- current classified state;
- Idle coverage seconds;
- Walk coverage seconds;
- Trot coverage seconds;
- Canter coverage seconds;
- transition count;
- maximum target speed;
- current rotation capture mode.

Coverage target is initially 2 seconds per state.

## 3. Transform-rich 150-bone recorder

v0.3.9 changes the frame schema from position-only evidence to temporal transform evidence.

For each resolved Deer bone the compact frame record is:

```text
[
  worldX, worldY, worldZ,
  worldEulerX, worldEulerY, worldEulerZ,
  worldQx, worldQy, worldQz, worldQw,
  parentLocalX, parentLocalY, parentLocalZ,
  parentLocalQx, parentLocalQy, parentLocalQz, parentLocalQw,
  rotationSource
]
```

Root parent-local transform is relative to the Deer entity transform.

All other parent-local transforms use the profile's preserved `ParentSeedIndex` hierarchy.

### Rotation source code 1 — native

If the owner's RedM/CFX runtime exposes `GetEntityBoneRotation` (or the legacy alias), the recorder stores:

- raw world Euler rotation;
- deterministic quaternion converted from the raw Euler;
- parent-local quaternion.

Raw Euler is preserved so quaternion conversion can be calibrated before production promotion.

### Rotation source code 2 — derived fallback

If RedM does not expose a bone-rotation native, v0.3.9 derives a quaternion from the animated bone direction.

This is intentionally marked:

`swing only / axial twist NOT authoritative`

The fallback is useful for temporal correlation but must never be promoted as proof of full bone rotation.

Runtime console reports the actual path:

`Transform recorder rotation path -> ...`

## 4. Entity transform

Every frame also records:

- entity world position;
- entity Euler rotation;
- entity quaternion;
- velocity;
- heading;
- speed;
- health/dead state;
- observer/environment context where applicable.

## 5. Transport

Because transform samples are larger than the v0.2.4 position-only baseline:

- latent event transport is preserved;
- capture target remains 20 Hz;
- chunk size is reduced from 10 to 5 frames.

Real runtime cadence and transport integrity must be re-verified before the dataset is used for solving.

## 6. Primary acceptance test

Preferred target: **Ambient Native Deer**.

1. Start resource as Human.
2. Confirm Personal PED snapshot becomes READY.
3. Find/select a natural Ambient Deer.
4. Start **FREE AUTO Capture** once.
5. Let the animal naturally produce as many locomotion states/transitions as possible.
6. Stop after useful coverage.
7. Wait for `REC SAVED ✓`.
8. Upload:
   - `*_meta.json`
   - `*_frames.ndjson`
   - `*_summary.json`

Also preserve the console lines:

- `Transform recorder rotation path -> ...`
- `AUTO COVERAGE | ...`

## 7. Validation already completed before packaging

Static:
- `client/main.lua`: Lua parse PASS;
- `server/main.lua`: Lua parse PASS;
- `ui/app.js`: Node syntax PASS;
- `profiles/deer.json`: JSON parse PASS.

No runtime result is claimed yet.

ZIP SHA-256:

`f4a31c1713423b090e9a212b6de4513bf8887ce6a7001ca47dec1342eb82c7a5`

Local exact patch SHA-256:

`1531b583e72caa3fb8091a39efe9e5734c80b1aae80bebaa10cc89a3014e36b2`
