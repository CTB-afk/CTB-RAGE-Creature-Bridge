# CTB RAGE Creature Bridge — Current Handoff

Last updated: 2026-09-19

This file is the **first file a new chat should read** before continuing the project.

## Repository / branch

- Private repo: `CTB-afk/CTB-RAGE-Creature-Bridge`
- Active branch: `feature/milestone-02-geometry`
- Draft PR: **#2 — Creature Bridge: geometry, RDR-FULL skeleton and animation discovery**
- Production RSC7 YCD remains **BLOCKED intentionally**.

## Stable Golden Deer facts

- Ped: `A_C_Deer_01`
- Model hash: `0x423417A7`
- RDR-FULL runtime composite skeleton: **311 bones**
- Seed/native deer skeleton: **150 bones**
- SourceIndex -> ExportedIndex: **1:1**
- Visible assembly: **4 LODs / 7 models / 9 meshes / 9,052 vertices**
- Canonical animation set: **7 unique animations / 699 tracks**
- Body rotation namespace: **150 IDs = 46 direct known + 104 alternate**
- Latest CodeX preflight: **v0.7.37-alpha VERIFIED**
- Static/global position assignment was calibrated but too ambiguous to promote.
- Production bake gate remains closed.

## Runtime proof before RedM pivot

Story Mode `GET_PED_BONE_INDEX` proof:
- 46/46 known anchor IDs resolved to the exact expected composite indexes.
- 0/104 alternate IDs resolved.
- all 104 alternates returned native not-found `-1`, exactly like sentinels.
- conclusion: the 104 IDs are **not direct CPed bone tags**.

Story Mode player-model morphing was then tested. `SET_PLAYER_MODEL -> A_C_Deer_01` does not persist reliably because Story Mode re-applies Arthur/John. This is why runtime research moved to RedM.

## RedM research lab — current active path

Server:
- txAdmin / FXServer
- recipe: **RedM Basic Server (CFX Default)**
- Vanilla research server; do **not** add VORP/RSG/QBR for this research path.
- resource name: `ctb_creature_probe`
- server.cfg: `ensure ctb_creature_probe`

Resource history:
1. **v0.1.0** — command-driven RedM lab.
2. **v0.2.0** — NUI menu on Insert.
3. **v0.2.1** — added required `rdr3_warning` manifest acknowledgement.
4. **v0.2.2** — current network-capture hotfix.

## VERIFIED RedM results

From the owner's real RedM server/screenshots:
- NUI menu opens and renders correctly.
- `Player -> Deer` works.
- **RedM keeps the player as `A_C_Deer_01`** instead of reverting to Arthur/John.
- `Restore Player` works and restores the original player.
- This is a major proof: RedM removes the specific Story Mode player-model revert blocker for the CTB runtime lab.

## v0.2.1 recording failure — preserved evidence

Starting capture caused a disconnect:

```text
Reliable network event size overflow: ctb_lab:saveChunk
```

Cause:
- ordinary reliable `TriggerServerEvent`;
- ~20 frames in one chunk;
- each frame contained 150 bone records;
- msgpack/network event exceeded the reliable-event size limit.

## Current resource — v0.2.2 network hotfix

Status: **SOURCE READY / REAL RECORDING RETEST PENDING**.

Changes:
- `TriggerServerEvent('ctb_lab:saveChunk', ...)` -> `TriggerLatentServerEvent(...)`
- chunk size: **20 -> 10 frames**
- latent bandwidth: **512000 bytes/sec**
- bone identity/native index remains in `meta.json`
- per-frame bone payload compacted to:
  `[worldX, worldY, worldZ, localX, localY, localZ]`
- 20 Hz capture retained.
- server rejects unreasonable chunks above 20 frames.
- 150 verified seed bones preserved.
- 104 alternate animation IDs preserved as metadata.
- NUI menu / Player Deer / Spawned Deer paths preserved.

Current ZIP SHA-256:
`59ac614a7068cf672cd0f7ee5751f88c90c35792178a84b133c0a81e7daeed43`

Exact current ZIP snapshot is stored at:
`snapshots/redm-lab-v0.2.2/CTB-RedM-Creature-Lab-v0.2.2-network-hotfix.zip`

## v0.2.2 real capture result — VERIFIED TRANSPORT

The owner uploaded 20 real chunks from `ctb_A_C_Deer_01_free_142138`.

Verified:
- 20/20 valid chunks;
- 200 contiguous frames (0..199);
- no JSON parse failures;
- player remained `A_C_Deer_01` / model `0x423417A7`;
- 150 bones/frame;
- 30,000 bone samples;
- all bone numeric data finite;
- prior reliable-event overflow did not recur.

Measured cadence:
- target 20 Hz / 50 ms;
- actual 16.505 Hz;
- mean 60.588 ms;
- median 65 ms;
- range 50..70 ms.

Position-only evidence remains ambiguous: 150 bones produced 136 unique local-position trajectories with 9 exact duplicate trajectory groups.

Detailed checkpoint:
`docs/checkpoints/REDM_LAB_V0.2.2_CAPTURE_RESULT.md`

## Current source — RedM Lab v0.2.3

Status: **TIMING HOTFIX READY / REAL RETEST PENDING**.

Changes:
- absolute-deadline capture scheduler;
- deadlines advance from prior target time, not prior capture completion;
- missed deadlines after stalls are skipped, not burst-captured;
- each frame adds `sessionMs`;
- summary adds `schedulerSkippedDeadlines` and `schedulerMaxLatenessMs`;
- latent transport, 10-frame chunks, NUI menu, 150 seed bones and 104 alternate IDs unchanged.

v0.2.3 ZIP SHA-256:
`d6798cb374fd9ef490efaa2342c7261d718fc0313e4d8e7af18e315441664565`

## Immediate next test

1. Install RedM Lab v0.2.3.
2. Restart `ctb_creature_probe`.
3. Player -> Deer.
4. Resolve 150 Bones.
5. Select IDLE and stay as stationary as practical.
6. Record about 10 seconds.
7. Stop + Save.
8. Upload meta + chunks + summary.
9. Acceptance: no disconnect and cadence averages close to 20 Hz.

After timing passes: add bone rotation/quaternion / parent-local transform evidence before attempting temporal resolution of the 104 alternate IDs.


## RedM Lab v0.2.4 — data integrity / 3-file capture

Source ready; real validation pending.

This checkpoint responds to the real finalization mismatch observed in the uploaded session:
- client: 543 frames / 55 chunks
- server: 540 frames / 54 chunks

Completed sessions now produce exactly:
- meta.json
- frames.ndjson
- summary.json

The server waits for all expected latent chunks and only then sends FINALIZE ACK. The client no longer displays SAVED before server verification.

Also added target-model validation, invalid-bone suppression, safe Restore Player sequencing, Test Deer naming, and profile-schema/version separation.

Ambient Native Creature Observer is the next feature step, not part of this integrity hotfix.

ZIP SHA-256:
`5eeb2925386f93bc41ead2e51accefeb189c6f023d3e92a23cf5e8a7375359f1`

Checkpoint:
`docs/checkpoints/REDM_LAB_V0.2.4_DATA_INTEGRITY.md`

Snapshot:
`snapshots/redm-lab-v0.2.4/CTB-RedM-Creature-Lab-v0.2.4-data-integrity.zip`
