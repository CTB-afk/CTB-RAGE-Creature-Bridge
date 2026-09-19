# RedM Creature Lab v0.2.4 — Data Integrity + 3-File Capture

Date: 2026-09-19

## Motivation

Real session summary proved a finalization race in the previous design:

- client frames: 543
- server frames received: 540
- client chunks: 55
- server chunks received: 54

Therefore a normal stop event could finalize/delete the server session before the final latent chunk arrived.

## v0.2.4 changes

### Exactly 3 completed-session files

Each session now produces:

```text
<session>_meta.json
<session>_frames.ndjson
<session>_summary.json
```

The server appends all ordered chunk data into one `frames.ndjson`; it no longer creates `frames_000001.ndjson`, `frames_000002.ndjson`, etc.

### Reliable finalize protocol

```text
Capture
-> latent chunk upload
-> Stop / finalize request with expectedFrames + expectedChunks
-> server waits for every expected chunk
-> server writes summary
-> FINALIZE ACK
-> client UI says REC SAVED
```

If the wait times out, summary is written with `complete=false`; the client is not told the capture is complete.

### Data integrity

- recording start requires target model == active CreatureProfile model;
- target model mismatch during capture stops the session;
- unresolved bone tags are never queried;
- unresolved bone slots are explicit `false`;
- Restore Player during recording waits for finalization;
- Spawn Wild Deer renamed **Spawn Test Deer** to avoid overstating its AI provenance;
- profile metadata separates `ProfileSchemaVersion` from `GeneratedByLabVersion`.

## Deferred

Ambient Native Creature Observer is intentionally deferred to the next feature version. Spawned Test Deer is not treated as native ambient AI ground truth.

## Preserved

- NUI menu;
- Player -> Deer;
- Restore Player;
- 150 verified seed bones;
- 104 alternate animation IDs;
- v0.2.3 absolute-deadline timing scheduler;
- latent network transport.

## Acceptance test

1. Player -> Deer.
2. Resolve 150 Bones.
3. Record 10-30 seconds.
4. Stop + Save.
5. Wait for `REC SAVED ✓`.
6. Confirm exactly 3 session files.
7. Confirm:
   - `complete=true`
   - `serverFramesReceived == expectedFrames`
   - `serverChunksReceived == expectedChunks`

ZIP SHA-256:
`5eeb2925386f93bc41ead2e51accefeb189c6f023d3e92a23cf5e8a7375359f1`
