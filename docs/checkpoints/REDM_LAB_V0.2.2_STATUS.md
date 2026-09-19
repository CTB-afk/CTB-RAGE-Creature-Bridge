# RedM Lab v0.2.2 — Runtime Status

Date: 2026-09-19

## Why RedM was introduced

Story Mode repeatedly reverted direct player model changes back to Arthur/John. RedM was introduced as a clean Vanilla runtime laboratory for controlled creature probing without that Story Mode model-revert script.

## Server setup

- txAdmin / FXServer
- RedM Basic Server (CFX Default)
- Vanilla, no RP framework
- resource: `ctb_creature_probe`
- `ensure ctb_creature_probe`

## Version timeline

### v0.1.0
- first RedM Creature Lab;
- command-driven;
- player-deer / spawned-deer targets;
- 150 verified seed bones;
- 104 alternate animation IDs preserved;
- 20 Hz capture.

### v0.2.0
- added NUI menu opened with Insert;
- normal use no longer requires chat commands.

### v0.2.1
Initial start failed because RedM required the prerelease acknowledgement in `fxmanifest.lua`.

Added:

```lua
rdr3_warning 'I acknowledge that this is a prerelease build of RedM, and I am aware my resources *will* become incompatible once RedM ships.'
```

After this fix the resource loaded.

### Verified runtime behavior on v0.2.1

- NUI menu works.
- Player -> `A_C_Deer_01` works and persists in RedM.
- Restore Player works.
- This directly solves the Story Mode player-model-revert blocker.

### v0.2.1 capture failure

Starting recording disconnected the client with:

```text
Reliable network event size overflow: ctb_lab:saveChunk
```

This is a transport/payload problem, not a creature-model problem.

## v0.2.2 network hotfix

Status: **PENDING REAL RETEST**.

Changes:
- save chunks use `TriggerLatentServerEvent`;
- 10 frames/chunk instead of 20;
- `CTB.LatentBps=512000`;
- per-frame bone sample compacted to six numeric values;
- identity/native-index metadata stored once in session meta;
- server rejects >20-frame chunks.

Expected flow:
- 20 Hz capture;
- 10 frames/chunk;
- about 2 latent chunks/sec;
- no reliable-event overflow/disconnect.

ZIP SHA-256:
`59ac614a7068cf672cd0f7ee5751f88c90c35792178a84b133c0a81e7daeed43`

## Next acceptance test

Pass criteria:
- Player -> Deer remains active;
- Resolve Bones completes;
- 10-second IDLE recording completes;
- Stop + Save completes;
- no disconnect;
- meta/chunk/summary files are written.

Do not call v0.2.2 verified until those criteria pass.
