# RedM Creature Lab v0.3.0 — Ambient Native Observer

Date: 2026-09-19

Status: **SOURCE READY / REAL RUNTIME TEST PENDING**

Base: verified v0.2.4.

## New capability

Adds an observer-only target for a naturally existing RedM Deer.

### Ambient selection

- scan live `GetGamePool('CPed')`;
- select nearest existing `A_C_Deer_01` inside 120 m;
- exclude the player and CTB-spawned Test Deer;
- recorder target: `ambient`.

### Observer-only rule

CTB must NOT modify the selected Ambient Native Deer:
- no TaskWander;
- no task injection;
- no mission conversion;
- no freeze;
- no invincibility mutation;
- no variation/outfit mutation;
- no deletion.

The existing CTB-created animal remains named **Spawn Test Deer** and is not an AI ground-truth source.

## Environment context

For `spawned` and `ambient` targets, each frame adds observer/player context:

- observer position;
- observer velocity;
- observer heading;
- observer speed;
- distanceToCreature;
- planarDistanceToCreature;
- relativeBearingDeg;
- lineOfSight;
- running;
- sprinting;
- armed;
- selectedWeapon.

For `player` target, environment context is null because observer and target are the same entity.

## Preserved verified baseline

- exactly 3 files/session;
- server finalize ACK;
- 150 verified Deer seed bones;
- 104 alternate RSC8 IDs preserved;
- absolute-deadline 20 Hz scheduler;
- latent chunk transport;
- Player -> Deer / Restore Player;
- model validation;
- unresolved-bone protection.

## Static validation

PASS:
- Ambient state and target mode;
- CPed scan;
- no ambient mission conversion;
- environment capture;
- LOS / running / sprinting / armed context;
- NUI ambient controls;
- 3-file storage/finalize path preserved;
- 150 bones / 104 alternate IDs preserved.

Build ZIP SHA-256:
`dca2a7be52b3ee07b54adea3a71d1cc984ee2463f3c51e7793923a5cfc93f930`

## Runtime acceptance test

1. Use a normal human player.
2. Find a naturally spawned Deer in RedM.
3. Open Insert menu.
4. `Find Nearest Ambient Deer`.
5. Confirm target switches to `Ambient Native`.
6. Resolve 150 Bones.
7. Record while approaching/moving around the Deer.
8. Stop + Save.
9. Upload the 3 session files.

Acceptance:
- `targetMode=ambient`;
- `targetSource=ambient_native_observer`;
- `ambientObserverOnly=true`;
- complete=true;
- expected frames/chunks == server received;
- environment context present;
- Deer behavior not altered by CTB.
