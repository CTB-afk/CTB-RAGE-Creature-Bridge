# CTB RAGE Creature Bridge — Current Handoff

Last updated: 2026-09-21

This file is the **first file a new chat should read** before continuing the project.

## Repository / branch

- Private repo: `CTB-afk/CTB-RAGE-Creature-Bridge`
- Active branch: `feature/milestone-02-geometry`
- Draft PR: **#2 — Creature Bridge: geometry, RDR-FULL skeleton and animation discovery**
- Production RSC7 YCD remains **BLOCKED intentionally**.

## Current override — 2026-09-21

Read this section before older historical sections below.

- **Verified source checkpoint:** `v0.7.45-alpha`
- **Current pending source checkpoint:** `v0.7.46-alpha`
- v0.7.46 has **not** yet been owner-built/preflighted.
- v0.7.45 compact-output run: **PASS** — 17 diagnostics -> one 1.93 MiB research bundle.
- Combined static transform evidence: 4/6 anchors top-1, 6/6 top-3, 104 assignments, 68 ambiguous, strict high-confidence=0.
- Research direction: search for an explicit animation-rig namespace / retarget-remap resource instead of further transform-weight tuning.
- RedM capture iteration is **frozen**; accepted v0.3.9 dataset remains available and no new RedM capture is currently required.
- Production RSC7 YCD bake remains **BLOCKED**.
- Reproducibility baseline is now committed under `upstream/`, `patches/`, `scripts/`, `repro/`, plus root `global.json`.
- CodeX is pinned by the exact `CodeX-main.7z` SHA-256 because no provable upstream Git revision exists in the supplied snapshot.

## Stable Golden Deer facts

- Ped: `A_C_Deer_01`
- Model hash: `0x423417A7`
- RDR-FULL runtime composite skeleton: **311 bones**
- Seed/native deer skeleton: **150 bones**
- SourceIndex -> ExportedIndex: **1:1**
- Visible assembly: **4 LODs / 7 models / 9 meshes / 9,052 vertices**
- Canonical animation set: **7 unique animations / 699 tracks**
- Body rotation namespace: **150 IDs = 46 direct known + 104 alternate**
- Latest CodeX preflight: **v0.7.45-alpha VERIFIED — compact output accepted; combined static evidence remains non-authoritative**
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

## RedM Lab v0.2.4 — VERIFIED BASELINE

Real session `ctb_A_C_Deer_01_free_1635740` passed the full acceptance test.

Verified:
- exactly 3 completed-session files;
- `complete=true`;
- 431/431 frames received;
- 44/44 chunks received;
- frame IDs 0..430 contiguous;
- 150/150 seed bones resolved;
- 64,650 bone samples;
- zero invalid bone slots;
- zero non-finite bone numbers;
- actual capture cadence 20.0047 Hz;
- mean interval 49.988 ms, median 50 ms;
- Player -> Deer remains stable.

v0.2.4 is now the **verified RedM capture baseline**.

Position-only evidence remains non-unique: 150 bones yielded 137 unique trajectories and 10 duplicate trajectory groups.

Detailed checkpoint:
`docs/checkpoints/REDM_LAB_V0.2.4_CAPTURE_RESULT.md`

## Immediate next work

1. Add **Ambient Native Deer Observer**:
   - discover an already-existing `A_C_Deer_01` from the RedM world;
   - observer-only: no TaskWander, no mission conversion, no behavior injection;
   - recorder target becomes `ambient`.
2. Add per-frame environment context:
   - player position/velocity/heading;
   - player-to-creature distance;
   - relative bearing;
   - line of sight;
   - player running/sprinting;
   - player armed / current weapon where runtime APIs prove reliable.
3. After Ambient AI capture is verified, add bone rotation/quaternion and true parent-local transforms.
4. Only then begin temporal solving of the 104 alternate RSC8 IDs.

Engineering rule: keep `v0.2.4` unchanged as the known-good baseline.


## Current source — RedM Lab v0.3.0

Status: **Ambient Native Observer source ready / real runtime test pending**.

v0.2.4 remains the verified baseline.

v0.3.0 adds:
- nearest live `A_C_Deer_01` selection from the RedM CPed pool;
- recorder target `ambient`;
- strict observer-only semantics for ambient animals;
- player/environment context per frame for non-player targets;
- NUI controls for selecting/clearing Ambient Native Deer.

No task, mission, protection or behavior mutation is applied to the ambient target.

Build ZIP SHA-256:
`dca2a7be52b3ee07b54adea3a71d1cc984ee2463f3c51e7793923a5cfc93f930`

Detailed checkpoint:
`docs/checkpoints/REDM_LAB_V0.3.0_AMBIENT_OBSERVER.md`

### Next acceptance test

Find a naturally spawned Deer with a human player, select it through **Find Nearest Ambient Deer**, record 10-30 seconds while changing distance/LOS, stop, and upload the 3 session files.


## v0.3.0 restore regression

Real runtime test showed `Restore Player` could report success while the player remained in an invisible / Deer-derived runtime state.

Do not treat v0.3.0 Restore Player as verified.

## Current source — RedM Lab v0.3.1

Status: **Hard Restore Player hotfix ready / real runtime retest pending**.

Changes:
- preserve original human model + health/max-health snapshot;
- hard Animal -> Human restore;
- local-player resurrection attempt;
- alpha/visibility/collision/freeze/invincibility reset;
- ped variation refresh;
- repeated post-swap normalization;
- second restore pass if needed;
- final model verification before success message.

ZIP SHA-256:
`7022138be5c157cdeabeaa4860b83a4e1f730d82a4aab9750f2cbd8dd9983a51`

Checkpoint:
`docs/checkpoints/REDM_LAB_V0.3.1_HARD_RESTORE.md`

### Immediate test

1. Start as normal human.
2. `Player -> Deer`.
3. Move briefly.
4. Click `Hard Restore Player`.
5. Verify visible human, normal movement/collision/camera and no invisible Deer state.
6. Only after that continue Ambient Native Observer testing.


## v0.3.1 real runtime result — FAILED VISUAL RESTORE

The owner tested v0.3.1 `Hard Restore Player`.

Observed:
- restore path ran;
- the human player remained invisible;
- v0.3.1 must NOT be treated as verified.

Diagnosis: entity-state reset was not enough; the restored human metaped needs an explicit outfit/body preset.

## Current source — RedM Lab v0.3.2

Status: **Visible Human Restore hotfix ready / real runtime retest pending**.

Adds:
- `SetPedOutfitPreset(PlayerPedId(), 0, 0)` after human model restore;
- ped variation update;
- alpha reset + alpha 255;
- visibility/collision/unfreeze state restoration;
- repeated appearance restore across several frames;
- success only after final model verification.

ZIP SHA-256:
`8af1e3e69ab09b6ef073c9e8ba4997699492f416b9ea223999c34ef0a672ea21`

Checkpoint:
`docs/checkpoints/REDM_LAB_V0.3.2_VISIBLE_HUMAN_RESTORE.md`

### Immediate test

Start normal human -> Player Deer -> move -> Hard Restore Player.

PASS only if the human is visible and behaves normally. Keep v0.2.4 as the known-good capture baseline regardless of restore experiments.


## v0.3.2 restore verification

Owner confirmed the visible-human restore works.

Verified runtime sequence:
- Human -> Player Deer works.
- Hard Restore Player returns the original human visibly.
- Human body/outfit is visible.
- The previous invisible-human restore regression is resolved.

Current restore implementation includes:
- original human model snapshot;
- outfit preset application;
- ped variation refresh;
- alpha/visibility/collision/unfreeze recovery;
- model verification.

## Immediate next test — Ambient Native Deer Observer

Use the owner as a normal human player.

1. Find a naturally spawned Deer in the RedM world.
2. Open Insert menu.
3. Click **Find Nearest Ambient Deer**.
4. Confirm Target becomes **Ambient Native**.
5. Click **Resolve 150 Bones**.
6. Start recording for 20–30 seconds.
7. During the recording:
   - begin around 40–60 m away if practical;
   - stand still for a few seconds;
   - walk closer slowly;
   - stop;
   - move sideways;
   - back away;
   - if safe, repeat once while sprinting;
   - do not use Spawn Test Deer for this AI baseline.
8. Stop + Save and wait for `REC SAVED ✓`.
9. Upload the 3 files:
   - `*_meta.json`
   - `*_frames.ndjson`
   - `*_summary.json`

Acceptance:
- targetMode=ambient;
- targetSource=ambient_native_observer;
- ambientObserverOnly=true;
- complete=true;
- environment context present;
- no CTB task injection into the ambient animal.


## v0.3.3 Research Utilities — source ready / runtime test pending

Owner requested faster field-research utilities for the private Vanilla RedM lab.

Added:
- **Research ESP** for the currently selected non-player target only;
- live target `X/Y/Z` and distance in the NUI;
- **Give All Research Weapons** using a broad common RDR2 research weapon set;
- **Spawn Research Horse + Auto Mount**;
- **Delete Research Horse**.

Research constraints:
- ESP is observer-only and does not task/modify the target.
- Weapons and the horse can alter Deer behavior, so collect an unarmed/on-foot Ambient baseline first.
- Research Horse is CTB-owned test utility, never a native-AI reference.

Preserved:
- v0.2.4 verified 3-file/finalize/20 Hz capture baseline;
- v0.3.0 Ambient Native Observer;
- v0.3.2 visible Human Hard Restore;
- 150 verified Deer bones + 104 alternate IDs.

v0.3.3 ZIP SHA-256:
`e26bebb53dfcc3470f26d4becd21fb8407cd22145583e9fe7fb1f2e775b14d2f`

Patch SHA-256:
`b10ed90b22d0c6c0d1a472339f34226cc6f90ea23dd85f331de6d95a4a624727`

Runtime validation is still pending; do not call v0.3.3 verified until the owner tests ESP, weapon grant and horse spawn/mount.


## v0.3.3 real runtime result — Research Horse scope regression

Real owner log verified:
- Research ESP toggles;
- weapon grant callback reaches 23/23 attempted without Lua error;
- Ambient Native Deer selection works in OBSERVER ONLY mode;
- Research Horse fails at `client/main.lua:508` with `global 'createPedRdr'` nil.

Root cause: the local `createPedRdr` helper is declared after `spawnResearchHorseAndMount`, so the earlier function resolves the name as a global.

## Current source — RedM Lab v0.3.4

Status: **createPed scope hotfix ready / real runtime retest pending**.

Fix:
- move the unchanged `createPedRdr` local helper above Research Horse;
- no horse/native/capture/observer semantics changed;
- runtime version advanced to v0.3.4.

ZIP SHA-256:
`f37cc22fbd21348f682ffc5d8e3d179b3ea68e69b47da6deb2d104dd65b5788d`

Patch SHA-256:
`09e3aeefda7406c854a7af04eb84bf58a958d9ddf5870fed16ca6bf3ef3083a0`

Checkpoint:
`docs/checkpoints/REDM_LAB_V0.3.4_CREATEPED_SCOPE_HOTFIX.md`

Immediate test: Human -> Spawn Horse + Auto Mount -> verify visible horse/no nil error -> Delete Research Horse.


## Current source — RedM Lab v0.3.5

Status: **Skeleton + Map ESP / Full Research Arsenal source ready — real runtime test pending**.

Requested research-utility upgrade:
- moving animal blip on the map/radar for the selected non-player target;
- screen-space 150-bone Skeleton ESP;
- skeleton rendering ignores LOS/occluders while the target entity remains streamed;
- large black live ESP HUD with target, distance, LOS, bones, map state and XYZ;
- Ambient scan radius increased from 120 m to 500 m;
- weapon catalog expanded from 23 names to 123 distinct RDR2/RedM weapon/held-item hashes;
- runtime `IsWeaponValid` filtering;
- RedM `GiveWeaponToPed_2` path;
- 42 ammo-type refill catalog.

Preserved:
- v0.2.4 capture baseline;
- v0.3.0 Ambient Native observer-only semantics;
- v0.3.2 visible Human restore;
- v0.3.4 Research Horse `createPedRdr` scope fix.

Important: far-distance ESP is still limited by RedM client entity streaming. The lab does not fabricate a target once the native Deer is no longer streamed.

ZIP SHA-256:
`cfe0c1d97db4a7acc1de697df0382824b60b25e047de7658c807241cb04d476c`

Local exact patch SHA-256:
`a8a327397f8a1ac84c21aad1821a4e055bf12cd59a9f1643746408cc2627de0e`

Checkpoint:
`docs/checkpoints/REDM_LAB_V0.3.5_SKELETON_MAP_ESP_ARSENAL.md`

Immediate test: Ambient Native -> Skeleton + Map ESP -> close menu -> verify through-occluder skeleton + map blip -> test Full Research Arsenal -> retest Research Horse.


## v0.3.5 real visual result

Owner screenshots verified that the ESP resolves and renders the Deer with **150/150 bones**, but the full parent graph is too dense around the torso. Owner also reported that the map tracking blip does not behave correctly on the full map.

The screenshot HUD showed a valid selected `SPAWNED` target and live distance/LOS/XYZ data. A nearby visible Deer is not automatically evidence of target confusion because it may be the player Deer while the selected target is the Test Deer.

## Current source — RedM Lab v0.3.6

Status: **map + clean anatomical Skeleton ESP hotfix source ready / runtime test pending**.

Changes:
- keep all 150 bones for capture;
- render only anatomical spine/neck/head/ears/legs/tail edges in ESP;
- moving coordinate blip replaces entity-attached blip;
- RedM blip display mode 3 = radar + full world map;
- blip coordinates refresh every 100 ms;
- NUI Skeleton/HUD hides during Pause/full Map and returns after closing it;
- v0.3.4 Horse scope fix and v0.3.5 arsenal are preserved.

ZIP SHA-256:
`a0b33947b5c144f5d19c2367abcc19d40f660a483ff19498ba29c6609d6914ea`

Checkpoint:
`docs/checkpoints/REDM_LAB_V0.3.6_MAP_CLEAN_SKELETON_HOTFIX.md`

Immediate test: enable ESP -> inspect clean skeleton -> open full Map -> confirm only Deer blip remains -> close Map -> confirm ESP returns.


## v0.3.6 real full-map result — FAILED NUI isolation

Owner screenshot confirms the clean anatomical ESP works in gameplay (150/150 resolved, 43 visible joints / 42 lines), but the full world map still receives the NUI Skeleton/HUD. The projected skeleton collapses into the map camera and looks like a false map icon.

Root cause: `IsPauseMenuActive()` alone does not reliably represent the owner's RedM full-map frontend state.

## Current source — RedM Lab v0.3.7

Status: **full-map overlay guard hotfix source ready / runtime retest pending**.

v0.3.7 adds a gameplay-camera gate:
- named/direct pause checks;
- `IS_GAMEPLAY_CAM_RENDERING` named/direct fallback;
- Skeleton/HUD/world marker are emitted only during real gameplay-camera rendering;
- native moving Deer blip remains active during full map/frontend.

ZIP SHA-256:
`be317984d65f5b2bc6e279e59df038a63e9f2c9d596636d7ff88d45d9c311f46`

Checkpoint:
`docs/checkpoints/REDM_LAB_V0.3.7_FULLMAP_OVERLAY_GUARD.md`


## v0.3.7 gameplay regression after map fix

Owner screenshot after manual Resolve proves **150/150 Bones** resolve successfully, but the Skeleton/HUD is still hidden in normal gameplay while ESP remains ON.

Conclusion: this is not a Bone-map issue. The mandatory `IS_GAMEPLAY_CAM_RENDERING` condition introduced in v0.3.7 is too strict for the owner's RedM runtime.

## Current source — RedM Lab v0.3.8

Status: **gameplay ESP guard hotfix source ready / runtime retest pending**.

Guard behavior:
- pause/frontend => hide NUI ESP;
- gameplayCam false **and** radar hidden => treat as full map and hide;
- otherwise allow gameplay Skeleton/HUD.

This preserves the verified v0.3.7 native map blip/full-map isolation while restoring gameplay ESP even if RedM reports gameplayCam=false in a playable research state.

ZIP SHA-256:
`d825444847f02695a17862509c07783a49ca83fba00346b02a1c3666ae5c35db`

Checkpoint:
`docs/checkpoints/REDM_LAB_V0.3.8_GAMEPLAY_ESP_GUARD.md`


## v0.3.8 runtime direction

Owner confirmed v0.3.8 ESP/map behavior is now acceptable and requested focus to return to the core Creature Bridge problem rather than utility expansion.

## Current source — RedM Lab v0.3.9

Status: **Project-primary FREE Auto Locomotion + Transform Recorder source ready / real runtime validation pending**.

Primary goal:
- collect temporal transform evidence for the unresolved **104 alternate RSC8 Deer BoneIds**.

v0.3.9 adds:

### Personal PED Auto Restore
- automatically snapshots the real Human player PED;
- refreshes snapshot immediately before Player -> Deer;
- persists last-known Human model through resource KVP;
- uses ClonePed/ClonePedToTarget for exact personal metaped appearance when the runtime supports it;
- falls back to the proven visible-human restore path otherwise.

### FREE AUTO locomotion
- UI no longer requires manual Idle/Walk/Trot/Canter selection;
- one FREE Auto capture classifies IDLE/WALK/TROT/CANTER from target speed;
- 250 ms debounce;
- automatic transition records;
- live per-state coverage seconds.

These are kinematic research labels, not authoritative Rockstar clip identities.

### Transform-rich recorder
Per resolved bone:
- world position;
- raw world Euler rotation when native rotation is available;
- world quaternion;
- parent-local position;
- parent-local quaternion;
- explicit rotation source.

Rotation source:
1. native GetEntityBoneRotation path;
2. direction-derived swing quaternion fallback (twist explicitly non-authoritative).

Entity quaternion is also recorded.

Transport remains latent at 20 Hz; chunk size is reduced to 5 because the bone frame payload is larger.

ZIP SHA-256:
`f4a31c1713423b090e9a212b6de4513bf8887ce6a7001ca47dec1342eb82c7a5`

Local exact patch SHA-256:
`1531b583e72caa3fb8091a39efe9e5734c80b1aae80bebaa10cc89a3014e36b2`

Checkpoint:
`docs/checkpoints/REDM_LAB_V0.3.9_PROJECT_PRIMARY_AUTO_CAPTURE.md`

Immediate acceptance test:
Human -> verify Personal PED READY -> Ambient Native Deer -> one FREE AUTO recording -> collect locomotion coverage -> stop/save -> return the 3 capture files plus rotation-path/coverage log lines.

Production RSC7 YCD remains blocked until the 104 alternate IDs are proven.


## v0.3.9 real project-primary capture result

Owner returned the first real transform-rich Ambient Native Deer dataset.

Verified runtime:
- Personal PED auto snapshot: clone_exact;
- Personal human restore: PASS;
- Ambient Native Deer observer: PASS;
- 150/150 bones;
- FREE AUTO classifier: PASS;
- rotation native unavailable;
- runtime rotation mode: DERIVED_DIRECTION_ONLY.

Client generated 802 frames / 161 chunks.

Server finalized incomplete at 775 frames / 155 chunks because the transform-rich latent upload still had a tail backlog when the old 30 s finalize timeout expired.

The 775 received frames are contiguous 0..774, contain 116,250 finite bone samples, and are useful diagnostic evidence. They are not the canonical dataset because complete=false.

Diagnostic uniqueness improved:
- world position: 136/150 unique trajectories;
- parent-local position: 137/150;
- derived parent-local quaternion: 139/150;
- combined parent-local pos + quaternion: 140/150.

The canonical 7-animation gait set is already represented by IDLE / TROT / CANTER families, so the session's short WALK coverage is not a blocker.

## Current source — RedM Lab v0.3.10

Status: **transport drain hotfix source ready / one runtime capture retest pending**.

Changes:
- LatentBps 512000 -> 1500000;
- hard finalize timeout 30 s -> 120 s;
- finalize still succeeds immediately when all chunks arrive;
- server/client report drain progress every 5 s.

ZIP SHA-256:
`8ed02ff90ba48620a9b4ccd1ba04bbdf98374c26df087cc7c27ff37a35b51916`

Checkpoint:
`docs/checkpoints/REDM_LAB_V0.3.9_CAPTURE_RESULT_V0.3.10_TRANSPORT.md`

After one complete v0.3.10 Ambient FREE AUTO session, freeze recorder development and return to CodeX temporal BoneId fingerprint solving.


## v0.3.10 real result — RedM capture phase frozen

Owner runtime proved:
- small captures 24/5 and 7/2 saved completely;
- a medium 132-frame / 27-chunk capture also saved completely;
- the long 542-frame / 109-chunk session stalled at 50 frames / 10 chunks until finalize timeout.

The uploaded failed-session prefix is valid but contains only the first 50 IDLE frames. This is a transport-queue issue, not a transform-recorder evidence failure.

Decision: **do not spend another main-project iteration on RedM transport**.

The prior v0.3.9 contiguous 775-frame dataset remains sufficient to start temporal BoneId research (150/150 bones, IDLE/TROT/CANTER, 12 transitions, 116,250 finite transform samples).

## Immediate core work — CodeX v0.7.38-alpha

Next checkpoint is an evidence-only RSC8 temporal rotation fingerprint exporter for the 7 authoritative canonical Deer animations.

It will:
- sample TypeId=1/TrackId=1 quaternion tracks;
- compute time-normalized angular-motion fingerprints;
- retain the 46 direct anchors and 104 alternates;
- attach the paired static position evidence;
- export JSON for comparison with the existing RedM runtime fingerprints.

The 46 known anchors are the calibration gate. No alternate mapping is promoted unless the fingerprint method first identifies anchors reliably.

Production RSC7 YCD remains intentionally blocked.


## Current source — CodeX v0.7.38-alpha

Status: **temporal rotation fingerprint source ready / pending owner local CodeX compile + Golden Deer preflight**.

v0.7.38 is built directly from the verified v0.7.37 EngineBuild baseline.

It exports temporal fingerprints for the seven authoritative canonical Deer animations:
- decoded TypeId=1/TrackId=1 quaternion curves;
- q/-q sign continuity;
- angular-step fingerprints;
- +Y swing fingerprints;
- phase-invariant spectra;
- paired static position evidence;
- exact direct-anchor labels.

The 46 direct anchors are the calibration gate before any of the 104 alternate IDs can be scored.

Build ZIP SHA-256:
`02867910f6d5ea80c6ff37e172ab55dc3ad572544aace493f2f4ff7f09cfa2cc`

Patch SHA-256:
`bbdd7d02eb67764eee156c7fd672d1d09127bc63b3363f3958688eebdd6f7b5b`

Checkpoint:
`docs/checkpoints/V0.7.38_SOURCE_CHECKPOINT.md`

Next owner action: build and run the Golden Deer preflight once, then return the new `*.rsc8-animation-temporal-rotation-fingerprints.json` plus the preflight console summary.


## v0.7.38 real preflight — temporal export plumbing PASS, quaternion decoder INVALID

Owner's real Golden Deer run completed with WEIGHT PREFLIGHT SUCCESS and produced:
- 7 canonical animations;
- 396 rotation tracks;
- 150 unique rotation IDs;
- 46 direct anchors;
- 104 alternates;
- 120,138/120,138 sampled rotation rows.

However review found the new v0.7.38 temporal diagnostic used `track.EvaluateVector(frame)` for TypeId=1/TrackId=1 orientation rows, then normalized that raw Vector4 as a quaternion.

The artifact itself proves this is unsafe:
- only 88,462 / 120,138 samples are unit-like (73.63%);
- root anchor `0x0000` has raw norm ~0.014..0.434 on the 503-frame body stream.

Therefore v0.7.38 temporal fingerprints are **not valid solver evidence**. No alternate mapping is promoted.

## Current source — CodeX v0.7.39-alpha

Status: **quaternion decoder correction source ready / pending owner local build + preflight**.

v0.7.39:
- resolves/invokes the track's real `EvaluateQuaternion(int)` path;
- has no raw-vector quaternion fallback;
- fails the temporal probe if that evaluator is unavailable;
- emits fingerprint format v2;
- logs the evaluator runtime type/path;
- preserves all prior discovery/static evidence;
- keeps ReadyForRsc7Bake blocked.

Build ZIP SHA-256:
`925ffd802b0ac1c89968cdbf87e481c080afc7e27ac32376952c881490c87ea4`

Patch SHA-256:
`cdcf2931190da249bc50cc8dbb60342ca5432f63f261451780a4af2bb7d8b4dd`

Next owner action: build/run v0.7.39 once and return the preflight log plus the new temporal fingerprint JSON.

Checkpoints:
- `docs/checkpoints/V0.7.38_PREFLIGHT_RESULT.md`
- `docs/checkpoints/V0.7.39_SOURCE_CHECKPOINT.md`


## v0.7.39 real preflight / current v0.7.40 source

Real v0.7.39 Golden Deer preflight completed with WEIGHT PREFLIGHT SUCCESS, but the temporal diagnostic failed safely because the owner's CodeX RSC8 `Rsc8AnimTrack` has no `EvaluateQuaternion(int)` method.

This invalidates only the attempted v0.7.39 decoder path; prior canonical gait/static/RedM evidence is unchanged.

Current source is **v0.7.40-alpha**:
- StaticQuaternion rows use their unit EvaluateVector payload;
- CachedQuaternion1 rows reconstruct omitted W using the positive-W hemisphere formula;
- unknown non-unit rotation channel forms fail closed;
- the +W decoder remains a hypothesis until the 46 direct anchors calibrate;
- no alternate mapping is promoted;
- ReadyForRsc7Bake stays NO.

ZIP SHA-256:
`822b9d58064e9cd0814108f51dc8888683c7548c083571c46a8d56fb3cb0b942`

Patch SHA-256:
`73ac67a521f93e6e8576dd7af1cb6db1cf1125b96046261e2bc83085557fa7fc`

Next owner action: build/run v0.7.40 once and return the preflight log plus the new temporal fingerprint v3 JSON.


## v0.7.40 real preflight / current v0.7.41 source

Real v0.7.40 Golden Deer preflight completed with WEIGHT PREFLIGHT SUCCESS.

The temporal decoder reached CachedQuaternion1 but failed safely at one sample:
`track 54 XYZ norm^2=1.0002022681576432`.

The prior v0.7.38 artifact shows this exact boundary as the only raw rotation track slightly above unit norm, consistent with quantization drift.

Current source is **v0.7.41-alpha**:
- CachedQuaternion1 norm^2 <= 1: normal +W reconstruction;
- tiny 1..1.001 overshoot: project XYZ to unit boundary / W=0;
- >1.001: fail closed;
- clamp count + max XYZ norm^2 recorded;
- fingerprint format v4;
- +W is still only a hypothesis;
- 46 anchors remain the calibration gate;
- no alternate mapping promoted;
- ReadyForRsc7Bake stays NO.

ZIP SHA-256:
`a333a399ae1ebb6b481e550199f450fa80fe87cc47e58ea098316ff35645bd03`

Patch SHA-256:
`22fb45c97a31a61b938e0f8f36edf6c5ae666bd563933d136f5d4c43a1b4348c`

Next owner action: build/run v0.7.41 and return the preflight log + temporal fingerprint v4 JSON.


## v0.7.41 real result / current v0.7.42 source

Real v0.7.41 Golden Deer preflight:
- WEIGHT PREFLIGHT SUCCESS;
- temporalRotation=YES;
- 7 canonical animations;
- 396 rotation tracks;
- 150 unique IDs;
- 46 direct anchors / 104 alternates;
- 120,138/120,138 valid and unit-like quaternion samples;
- 23 tiny CachedQuaternion1 quantization clamps;
- max XYZ norm^2=1.0002022681576432.

New structural finding from the v4 artifact:
- all 104 alternate rotation rows are static in both full-body canter and trot streams;
- 37/46 direct anchors move and 9/46 are static.

Therefore temporal motion is not the direct resolver for the 104 alternate IDs.

Current source is **v0.7.42-alpha — static rotation bind-pose evidence probe**.

It calibrates decoded static animation quaternions against seed SkeletonIR local-rest rotations using known static direct anchors, then emits a diagnostic 104x104 rotation-only assignment plus top-5 candidates.

No mapping is promoted.
ReadyForRsc7Bake remains NO.

ZIP SHA-256:
`881b4c70deb31e45644022cd3df351e4b9a96b8a79e5f824cf6d407d3894c5d8`

Patch SHA-256:
`c06eb572c48d0ed8d0cfbdd8681a8c8a0ec0bb084581ca972d95c366e7e40b67`

Next owner action:
build/run v0.7.42 once and return:
- preflight log;
- `*.rsc8-animation-static-rotation-bind-probe.json`.


## v0.7.42 real result / current v0.7.43 source

Real v0.7.42 Golden Deer preflight:
- WEIGHT PREFLIGHT SUCCESS;
- static rotation rows=113;
- direct static anchors=9;
- anchor top-1=3/9;
- anchor top-3=9/9;
- median direct-anchor error=0.0112929 deg;
- max direct-anchor error=3.0344 deg;
- static alternates=104/104;
- rotation-only assigned=104;
- rotation-only assigned-nearest=10;
- rotation ambiguity=54 rows;
- missing static alternate IDs=0;
- one alternate lacks paired position: 0xF9A0.

The 103 rows shared with the v0.7.37 position report show only 2/103 agreement between the independent Hungarian assignments and only 5/103 agreement between per-row independent nearest candidates. This confirms the two signals are independent rather than redundant.

Current source is **v0.7.43-alpha — combined static transform rank-fusion probe**.

It:
- calibrates position/rotation fusion weight only on known direct anchors with both modalities;
- competition-rank normalizes both modalities;
- solves a 104x104 one-to-one assignment;
- reports strict diagnostic high-confidence rows;
- uses rotation-only for 0xF9A0;
- does not apply hierarchy as a hard cost yet;
- promotes no mapping;
- keeps ReadyForRsc7Bake=NO.

ZIP SHA-256:
`8195cccd358e03ec61830ae5a13c41e25118b918db47ba69befc8361c5dd289d`

Patch SHA-256:
`645d52704dc6e85b7e84fd909b5de4da8f187bdbdbcbfc41dfa27b33e88e65fe`

Next owner action:
build/run v0.7.43 once and return:
- preflight log;
- `*.rsc8-animation-combined-static-transform-probe.json`.


## v0.7.43 owner build failure / current v0.7.44

Owner's real v0.7.43 build failed before runtime with:
- CS0128 duplicate local function `PositionDistance`;
- CS1503 Vector4 could not convert to BoneIR at the pairwise static-position call.

Root cause was a compile-only helper-name collision:
- existing `PositionDistance(Vector4, BoneIR)`;
- new `PositionDistance(Vector4, Vector4)`.

Current source is **v0.7.44-alpha compile hotfix**:
- renames only the Vector4/Vector4 helper to `VectorPositionDistance`;
- updates its one call site;
- combined static position+rotation rank-fusion logic is unchanged;
- production bake remains blocked.

ZIP SHA-256:
`ba15f7ced6eca2efa7eb6826f2ed8501999a9b02e6196d79c0a8a734c689ac81`

Patch SHA-256:
`90c64ee491b924a870a05333844d3e5d8e98cc936bcd823e1094753b3d1d3ded`

Next owner action: build v0.7.44. If build succeeds, run the same Golden Deer preflight and return the combined-static-transform JSON.


## v0.7.44 real result / current v0.7.45 compact output

v0.7.44 real preflight succeeded. Combined static transform:
- anchors 4/6 top-1, 6/6 top-3;
- position/rotation weights 0.5/0.5;
- 104/104 alternates assigned;
- only 7 assigned to each row's independent best;
- 68 ambiguous;
- highConfidence=0.

Therefore no mapping is promoted and production bake remains blocked.

Owner reported research artifact count growing too large.

Current source is **v0.7.45-alpha compact research output**:
- solver logic unchanged from v0.7.44;
- diagnostic JSON/TXT/CS files are zipped into one `*.research-bundle.zip`;
- bundle overwrites on each run;
- loose diagnostics are deleted by default;
- main preflight JSON + YDR candidates remain outside;
- `CTB_KEEP_LOOSE_DIAGNOSTICS=1` keeps loose copies when explicitly needed;
- downloadable build package omits historical HOTFIX-note clutter.

ZIP SHA-256: `45db0d3d83726058fcd656c193ff447dcd085eb6a046872d5f98bf646e602d79`
Patch SHA-256: `76a557d84b6e2d9d4e228bd9f956160c311fdee1f713898e02f10804ee710640`

Next owner action: build v0.7.45 and confirm COMPACT OUTPUT appears after the preflight.


## v0.7.45 owner run accepted / current v0.7.46 source

v0.7.45 compact-output workflow passed:
- WEIGHT PREFLIGHT SUCCESS;
- 17 research diagnostics bundled into one 1.93 MiB research-bundle ZIP;
- loose diagnostics removed;
- main preflight JSON + real candidate YDRs retained.

Combined-static evidence remained non-authoritative:
- anchors 4/6 top-1, 6/6 top-3;
- assigned 104;
- assignedBest 7;
- ambiguous 68;
- highConfidence 0.

Review of the complete bundle suggests the 104 alternates are a separate animation-rig namespace rather than a direct 104x104 seed-bone permutation: the IDs form structured banks and their static transforms are shared by the complete canter/trot body streams.

Current source: **v0.7.46-alpha animation namespace resource census**.

It scans real RDR2 metadata/animation resources for an explicit relation containing both:
- the 150 animation rotation IDs (46 direct + 104 alternate);
- the 150 seed native tags (46 shared + 104 seed-only).

Candidates are admitted by structure-aware evidence (direct-anchor identity pair patterns or structured alternate runs), then scored by anchor identity before alternate pairing.

No mapping is promoted.
ReadyForRsc7Bake stays NO.

ZIP SHA-256:
`a482e6294d6074cbf45ea5fc2a57a503444b355857ab549f5f01ebc863b850f4`

Patch SHA-256:
`07d454c5eb2cdc8334f7038ccda97d7ac4b4277aab732d3edb536ed1513dd244`

Next owner action: build/run v0.7.46 once and return the console log + compact research-bundle ZIP + main preflight JSON.


## v0.7.46 build failure override — 2026-09-21

The first owner build of v0.7.46 on `e065ad726ac21401bfdcb19ee0e1c3a3a3bc477b` failed before Golden Deer with CS0103 because the namespace-census startup log referenced out-of-scope local `prefilter`.

Corrected source keeps the same eight-file scope and only changes that logging expression to report:
- minAnchorIdentityPrefilter;
- structuredAlternateRunLength;
- pairDeltas.Length.

Previous gate PASS is superseded for the corrected patch. Rerun `scripts/verify-v0746-delta.ps1` after pulling the hotfix; do not build until it passes.

Corrected patch SHA-256: `57287261999c8db0be5eccf3d94e496e955ffb01bae0af54db44006becd2bc95`
ReadyForRsc7Bake remains NO.


## v0.7.46 gate false-positive override

After reconstructing the corrected v0.7.46 source, the gate falsely flagged the legacy token `prefilter={prefilter.Length:N0}` because that same text validly exists in an older verified v0.7.45 method.

The gate now scopes the CS0103 regression check specifically to `WriteRsc8AnimationNamespaceResourceCensus`.

No EngineBuild source or patch changed in this gate-only correction. Rerun the gate; do not build until it passes.


## v0.7.46 result override — classification B

Real CodeX build: PASS.

Namespace census result:
- 104 alternate + 104 seed-only namespaces do co-occur completely in multiple real YCD resources;
- strongest ranked deer-specific evidence is `a_c_deer.yed` with 30/46 identity anchors but only 5 paired alternates and 31 conflicts;
- full-namespace controls can pair up to ~62/104 alternates but with poor anchor calibration and dozens of conflicts;
- no clean authoritative remap was found;
- scan reached the 2 GiB budget and is not globally exhaustive.

Classification is B (evidence-only). Do not promote mappings or open the RSC7 bake gate.

Next research should parse typed YED/YCD structure around these candidates instead of widening raw ushort overlap scans.

---

## 2026-09-21 — v0.7.47 Typed Expression Track Bridge source checkpoint

GitHub was re-verified before implementation. The v0.7.46 handoff HEAD was `b28fe0d21eea7b15f9a03abe6353e01ff94761b0`. v0.7.47 source/gate infrastructure is committed through `83981a1d3520599ab3e68b59d7f0392162895488`; later documentation commits are non-functional and the branch HEAD must still be verified at the start of the next session.

### Reference result

- CodeX RDR2 loads `.yed` as `Rsc8ExpressionDictionary`.
- `Rsc8ExpressionTrack` is `BoneId + Track + TypeAndFlag`; CodeX exposes the high bit as `Flag`, but does not implement a RSC8 alias dictionary.
- Pinned CodeWalker RSC7 `485d56bec00262ed7fa472261cce7bbc6202b96e` maps a high-bit expression track to the most recent preceding unflagged track in `BuildBoneTracksDict()`.
- CodeWalker rendering consumes that alias dictionary specifically for animation tracks 24/25/26. Do not generalize this to RDR2 rotation track 1.
- `Rsc8ExpressionOpBone` stores `TrackIndex + BoneId + Track + Format + ComponentIndex + UseDefaults`; CodeX documents TrackIndex as the expression-track-array index.
- Sollumz RDR/GTA confirms the animation-side `BoneId + Track + format` convention but adds no independent YED high-bit alias semantic.

### v0.7.47 implementation

Incremental patch:

`patches/v0.7.47/creaturebridge.incremental.patch`

Canonical SHA-256:

`c3b266fd4def4216bbe50574753ed602c5f3fc6e4fffd3e2bfbfeb4a96641213`

The reconstructed EngineBuild delta is exactly 8 paths. The new output is:

`<rdrfull-prefix>.rsc8-typed-expression-track-bridge.json`

The probe keeps four relations independent:

1. flagged -> previous-unflagged (RSC7 reference hypothesis)
2. previous-unflagged -> flagged (control)
3. `op.BoneId -> Tracks[TrackIndex].BoneId`
4. `Tracks[TrackIndex].BoneId -> op.BoneId` (control)

The 46 direct anchors are the strict calibration gate. The 104 alternates are evidence-only. No mapping is promoted.

### Current safety / verification state

- Immutable baseline `3cf856cd4d7a05546824dd577705bdd77504aa24`: untouched.
- v0.7.45 protected source/reference content: untouched.
- v0.7.46 patch/result/gate: untouched.
- `promotesMappings = false`
- `ReadyForRsc7Bake = NO`
- Production RSC7 bake = **BLOCKED**
- v0.7.47 Build verification = **PENDING OWNER**
- v0.7.47 Golden Deer verification = **PENDING OWNER**

Next action: run `scripts/verify-v0747-delta.ps1`, reconstruct/build v0.7.47, then run the same Golden Deer preflight. Do not label v0.7.47 verified until those owner-side results are reviewed.

### Operator convention

For this project, any PowerShell command sent to the owner in chat must be provided as **one physical line only**, even if it chains multiple operations.

### v0.7.47 pre-build gate result

Owner ran the committed `scripts/verify-v0747-delta.ps1` gate and it passed completely.

v0.7.47 is now **CLEARED FOR OWNER BUILD**.

Do not classify the typed-expression experiment until the real CodeX build and Golden Deer preflight complete.

### v0.7.47 owner build verified

Owner pulled `c42ff796ed750a7512dfef6f91860e498d3b7655`, reconstructed v0.7.47 and completed the real CodeX build successfully.

`BUILD SUCCESS.`

EngineHost verified the `weight-preflight` command. AssetBrowser.cs was restored by the build wrapper. Warnings were non-blocking (NETSDK1138 and two CS8321 unused-local-function warnings).

Current next action: run the Golden Deer v0.7.47 preflight and review the typed-expression report before assigning any scientific classification.

`ReadyForRsc7Bake` remains NO. Mapping promotion remains disabled. Production bake remains blocked.

### v0.7.47 Golden Deer result — Classification C

Owner completed the real Golden Deer v0.7.47 run and supplied the main preflight JSON, RDR-FULL skeleton, YDR candidates, console log, and compact research bundle.

Typed YED scan:
- 797/797 candidate YED files loaded;
- 0 parse errors;
- 3,580 expressions / 412,055 tracks;
- 144,372 flagged tracks;
- 1,041,212 ExpressionOpBone records with valid TrackIndex.

RSC7-style flagged -> previous-unflagged:
- 40/46 anchors comparable;
- 39 identity anchors, but only 6 identity-only;
- 34 conflicting anchors;
- Full46 gate FAIL;
- only 1/104 alternate row, and its target is not seed-only.

ExpressionOpBone -> indexed track:
- 44/46 anchors comparable;
- 44/44 identity-only;
- zero conflicts;
- Full46 gate FAIL;
- 0/104 alternate rows.

All 1,041,212 OpBone records preserve BoneId + Track + Format against the indexed track. This validates typed YED internal linkage but does not translate the animation BoneId namespace.

Cross-path comparable unique alternates: 0.

Classification: **C — typed-expression remap hypothesis rejected**.

Important scope: this rejects YED flag/OpBone records as the missing 104-ID remap source. It does not reject the overall project or another RSC8 animation-binding mechanism.

No mapping promoted. The canonical track map still has 104 unresolved non-zero BoneIds. `ReadyForRsc7Bake=NO`; production bake remains blocked.

Result document:
`docs/checkpoints/V0.7.47_BUILD_AND_TYPED_EXPRESSION_RESULT.md`

Next research direction: stop widening YED expression scans and inspect the typed RSC8 animation binding/evaluation path that connects animation track BoneIds to skeleton/rig identity. The 46 direct anchors remain the mandatory calibration gate.

Operator convention remains: every PowerShell command sent to the owner must be one physical line.

### v0.7.48 source checkpoint — Typed Frame-Filter Binding Probe

v0.7.47 remains frozen as Classification C for the typed YED expression-remap hypothesis.

Reference review for the next path found:
- CodeX RDR2 `Rsc8Anim` assigns `BoneIds[]` to sequence tracks by array index and evaluates track values, but does not expose an RDR2 animator that resolves those IDs into `Rsc8Skeleton.BonesMap`;
- `Rsc8Skeleton.BonesMap` is keyed by native bone `Tag`;
- typed YFD frame filters expose `Rsc8FrameFilterTrackIdIndex` with `Track + BoneId + WeightValue + Rsc8StrA`;
- v0.7.32 already proved the 150 rotation IDs are numerically sorted rather than model-bone order, so ordinal mapping must not be retried.

v0.7.48 therefore tests one narrow typed hypothesis: exact case-insensitive YFD label == seed bone Name.

Strict rules:
- no fuzzy matching;
- no substring/token matching;
- no ordinal pairing;
- no numeric-nearest mapping;
- 46 direct anchors remain the mandatory calibration gate;
- 104 alternates remain evidence-only;
- no mapping promotion;
- `ReadyForRsc7Bake=NO`;
- production bake remains BLOCKED.

Canonical v0.7.48 patch SHA-256:
`1feb4d369fc6799ebffe08136b0cace0cb6a294335f772417a41e7501e0b7b20`

New output:
`<rdrfull-prefix>.rsc8-typed-frame-filter-binding.json`

Pre-build gate:
`scripts/verify-v0748-delta.ps1`

Current action: owner must pull and run the v0.7.48 pre-build gate only. Do not build until it passes.

Operator convention remains: every PowerShell command sent to the owner must be one physical line.

### v0.7.48 pre-build gate — VERIFIED

Owner pulled `c356a004cc3fc28f9ca2d34e542cd96d46d35afa` and ran the committed `scripts/verify-v0748-delta.ps1`.

Result: **PASS**

Verified:
- immutable baseline ancestry;
- v0.7.45 / v0.7.46 / v0.7.47 protected checkpoints unchanged;
- canonical v0.7.48 patch SHA `1feb4d369fc6799ebffe08136b0cace0cb6a294335f772417a41e7501e0b7b20`;
- exact approved eight-file EngineBuild delta;
- manifest safety contract;
- `ReadyForRsc7Bake` assignment unchanged;
- typed YFD exact-label probe and strict 46-anchor calibration gate present;
- compact research bundle wiring present.

v0.7.48 is now **CLEARED FOR OWNER BUILD**.

Do not run Golden Deer until the real CodeX build reports `BUILD SUCCESS.`

Mapping promotion remains disabled. `ReadyForRsc7Bake=NO`. Production bake remains BLOCKED.

Operator convention remains: every PowerShell command sent to the owner must be one physical line.

### v0.7.48 owner build — VERIFIED

Owner pulled `d83de0cc3eda217ab5d042b5f2afb088348196ed`, reconstructed v0.7.48, and completed the real CodeX build.

Result: **BUILD SUCCESS**

Verified:
- CodeX.Core built;
- CodeX.Games.GTA5 built;
- CodeX.Games.RDR2 built;
- CodeX.Games.CreatureBridge built;
- EngineHost win-x64 published;
- `weight-preflight` command present;
- AssetBrowser customization restored after build.

Warnings are non-blocking and match the known build environment: NETSDK1138 plus two CS8321 unused-local-function warnings.

Current next action: run **Golden Deer v0.7.48** and review `*.rsc8-typed-frame-filter-binding.json` before assigning a scientific classification.

Do not promote any mapping before reviewing the real artifact. `ReadyForRsc7Bake=NO`. Production bake remains BLOCKED.

Operator convention remains: every PowerShell command sent to the owner must be one physical line.

### v0.7.48 Golden Deer result — Classification C

Owner completed the real Golden Deer v0.7.48 run and supplied the console log, main preflight JSON, RDR-FULL skeleton, YDR candidates, and compact research bundle.

Typed YFD scan:
- 20/20 YFD files loaded;
- 0 parse errors;
- 360 filters;
- 22,377 entries;
- 7,610 target-namespace entries;
- only 4 non-empty labels;
- 0 exact seed-bone-name labels.

Exact-label path:
- all tracks: 0/46 comparable anchors, Full46 FAIL, 0/104 alternate rows;
- Track==1 control: 0/46 comparable anchors, Full46 FAIL, 0/104 alternate rows.

Important deer-specific negative evidence:
- creature_mammal.yfd sees 46/46 direct anchors but 0 alternate IDs and 6 seed-only IDs.

Classification: **C — exact-label typed YFD frame-filter bridge rejected**.

Scope is narrow: this does not prove every YFD field or every RSC8 runtime binding mechanism is irrelevant.

Track map remains unchanged:
- 699 tracks;
- 420 unresolved tracks;
- 104 unique unresolved non-zero BoneIds;
- authoritative=NO;
- `ReadyForRsc7Bake=NO`.

Result document:
`docs/checkpoints/V0.7.48_BUILD_AND_FRAME_FILTER_RESULT.md`

Next action: do not widen YFD scans. Run the generated Story Mode `CTB_RDR2_RuntimeBoneIndexProbe.cs`, which calls `PED.GET_PED_BONE_INDEX` for all 150 canonical IDs. Trust alternate results only if anchors calibrate 46/46, alternate indexes are valid/non-sentinel, collisions=0, and out-of-range=0.

Production bake remains BLOCKED.

Operator convention remains: every PowerShell command sent to the owner must be one physical line.

### v0.7.48 post-result correction — do not rerun legacy runtime BoneId probe

Owner attempted to compile the regenerated `CTB_RDR2_RuntimeBoneIndexProbe.cs` under the current Community Script Hook RDR2 .NET V2 API. The script failed to compile at the two `Screen.PrintSubtitle(..., 10000)` calls because the installed API exposes `PrintSubtitle(params string[])`.

This is an infrastructure compatibility bug in the old generated helper, not a scientific result.

More importantly, the exact `PED.GET_PED_BONE_INDEX` experiment was already completed and verified in **v0.7.35-alpha**:
- anchors: **46/46 exact**;
- alternates resolved: **0/104**;
- all 104 alternate IDs returned `-1`;
- sentinels returned `-1`;
- direct CPed bone-tag lookup hypothesis rejected.

Therefore **do not spend owner runtime time rerunning v0.7.35 as if it were a new solver**.

Correct next direction after v0.7.48 Classification C:
- no wider YFD exact-label scan;
- no direct `GET_PED_BONE_INDEX` retry;
- inspect a different RSC8 animation-binding / retarget path above CPed bone tags;
- retain 46 direct anchors as mandatory calibration;
- no mapping promotion;
- `ReadyForRsc7Bake=NO`;
- production bake BLOCKED.

Operator convention remains: every PowerShell command sent to the owner must be one physical line.

### v0.7.49 multi-reference research — Pose Matcher path selected

No source patch has been prepared yet.

Cross-reference review:
- CodeX RDR2: PED metadata has `PoseMatcherName`; `.ypmd` is parsed as `Rsc8PoseMatcherDictionary`; matcher items contain samples `ClipSet + Clip + Offset + PointCloud` and weight entries `uint Tag + float Weight`.
- pinned CodeWalker RSC7: GTA5 pose-matcher data explicitly carries `ushort[] BoneTags`, weights, and clip/offset point clouds; observed cardinalities couple BoneTags to weights and point-cloud points.
- Sollumz_RDR: ordinary YCD retarget resolves numeric animation IDs only through armature bone tags and contains no independent RDR2 BoneId resolver / YPMD implementation.
- CodeX GTA5 RSC7: animation BoneId resolves directly through skeleton BonesMap; this is a control only and must not be projected onto RSC8.
- Golden Deer: 104 unresolved IDs form a coherent animation namespace; all 104 have rotation channels and 103 also have position channels.

Important correction: current MetaPed animation-metadata logging omitted `PoseMatcherName` because its diagnostic keyword filter does not include pose/matcher. v0.7.48 console silence therefore does not prove Deer has no PoseMatcher.

Selected v0.7.49 experiment:
**Typed Pose-Matcher Namespace Calibration**.

It will first test only typed structural evidence:
- direct Deer `PoseMatcherName`;
- exact linked YPMD resolution;
- raw 32-bit WeightSet tags;
- independent overlap with 46 anchors / 104 alternates / 104 seed-only native tags;
- sample ClipSet/Clip/Offset;
- point/tag/weight cardinality;
- authoritative Deer gait clip overlap.

Forbidden:
- assuming YPMD Tag is a BoneTag without calibration;
- ordinal YCD<->YPMD pairing;
- fuzzy names;
- numeric-nearest mapping;
- automatic mapping promotion.

Research document:
`docs/checkpoints/V0.7.49_MULTI_REF_POSE_MATCHER_RESEARCH.md`

`ReadyForRsc7Bake=NO`. Production bake remains BLOCKED.

### v0.7.49 source checkpoint — Typed Pose-Matcher Namespace Calibration

Multi-reference research is complete and the source checkpoint is committed.

Base: `v0.7.48-alpha`

Canonical patch:
`patches/v0.7.49/creaturebridge.incremental.patch`

SHA-256:
`703961d9b32023468eb2d7976c1f8dcacf4da6ee7cbc21348a1abbb407dcc0e9`

Approved EngineBuild delta: exactly 8 paths / 3 functional files.

The new probe:
- reads Deer `PoseMatcherName` directly through RDR2 PED metadata;
- parses typed YPMD through `YpmdFile`;
- preserves every `Rsc8PoseMatcherWeightSet.Tag` as the full uint value;
- refuses low-16 truncation as evidence;
- measures exact overlap with direct / alternate / seed-only / composite namespaces;
- records high-word distribution, matcher/sample counts, point-vs-tag cardinality, and authoritative gait clip hits;
- carries CodeX RDR2 + pinned CodeWalker RSC7 + Sollumz_RDR + historical runtime evidence explicitly in the report.

No YCD BoneId is paired to YPMD tags by ordinal/index.

Pre-build gate:
`scripts/verify-v0749-delta.ps1`

Current state:
- source: **COMMITTED**
- pre-build gate: **PENDING OWNER RUN**
- build: **PENDING**
- Golden Deer: **PENDING**
- mapping promotion: **disabled**
- `ReadyForRsc7Bake=NO`
- production RSC7 bake: **BLOCKED**

Do not build until the v0.7.49 pre-build gate passes.

Operator convention remains: every PowerShell command sent to the owner must be one physical line.

## v0.7.49 pre-build gate — VERIFIED

Owner ran the committed v0.7.49 delta gate after pulling repository head `0423876212634b07b9102a542de4d6bcc4e74ee7`.

Result: **PASS**

Verified by the real owner gate:
- immutable baseline `3cf856cd4d7a05546824dd577705bdd77504aa24` ancestry preserved;
- v0.7.45 / v0.7.46 / v0.7.47 / v0.7.48 protected checkpoints unchanged;
- canonical v0.7.49 patch SHA-256 `703961d9b32023468eb2d7976c1f8dcacf4da6ee7cbc21348a1abbb407dcc0e9`;
- exact approved eight-path EngineBuild delta;
- manifest safety contract;
- successful v0.7.48 and v0.7.49 reconstruction;
- reconstructed v0.7.49 differs from v0.7.48 in exactly eight approved paths;
- normalized `ReadyForRsc7Bake` assignment unchanged;
- direct PED `PoseMatcherName`, typed YPMD parsing, 32-bit tag preservation, and multi-reference controls present;
- new Pose Matcher namespace report wired into the compact research bundle.

Current stage: **CLEARED FOR OWNER BUILD / GOLDEN DEER PENDING**.

Mapping promotion remains disabled. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

Next action: reconstruct v0.7.49 and run the real CodeX owner build. Stop after the build and review the full output before Golden Deer.

## v0.7.49 real owner build — VERIFIED

Owner pulled repository head `6d493995021b205446b538d79f2069f14a2429fd`, reconstructed v0.7.49 from committed Git blobs, and ran the real CodeX build.

Result: **BUILD SUCCESS**

Verified:
- CodeX.Core: PASS
- CodeX.Games.RDR2: PASS
- CodeX.Games.GTA5: PASS
- CodeX.Games.CreatureBridge: PASS
- EngineHost win-x64: PASS
- `weight-preflight` command present
- temporary CodeX.Core AssetBrowser customization restored after build
- build duration: 11.0 s
- warnings: 5, non-blocking

Warnings:
- NETSDK1138 for `net7.0-windows` end-of-support;
- CS8321 for unused `ReadQuaternionObject`;
- CS8321 for unused `EscapeCSharp`.

Current stage: **BUILD VERIFIED / GOLDEN DEER PENDING**.

No Pose Matcher scientific classification exists yet. No mapping is promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

Next action: run Golden Deer v0.7.49 and inspect `*.rsc8-typed-pose-matcher-namespace.json` before assigning any result.

## v0.7.49 Golden Deer result — VERIFIED / Classification B

Golden Deer completed successfully and the typed Pose Matcher artifact was reviewed.

PED-linked result:
- `A_C_Deer_01 -> PoseMatcherName=Deer`;
- exact linked YPMD: `anim_0.rpf\anim\posematchers.rpf\deer.ypmd`;
- linked YPMD parsed successfully;
- 2 matcher items / 22 samples / 14 unique raw tags;
- all 14/14 linked tags are exact native Deer runtime-composite OriginalTags;
- linked alternate hits: 0/104;
- linked seed-only hits: 0/104;
- point/tag cardinality: 22/22 exact;
- all linked offsets: 0.

All-YPMD typed census:
- 155/155 loaded;
- 0 parse/read errors;
- 65 unique raw tags;
- all raw tags fit UInt16;
- 28 direct-anchor hits;
- 0/104 alternate hits;
- 0/104 seed-only hits.

Classification: **B — Pose Matcher confirmed as a native-tag structural subsystem, but the typed YPMD tag list is not the missing 104-ID remap.**

Important correction for future work:
bare Clip hashes are not species-authoritative. The linked Deer YPMD itself has repeated Clip hashes under different ClipSets, and global gait Clip-hash hits occur in unrelated species. Future resolution must use exact `ClipSet + Clip` pairs.

Track map remains 699 tracks / 420 unresolved / 104 unique unresolved non-zero BoneIds / authoritative=NO.

Result:
`docs/checkpoints/V0.7.49_BUILD_AND_POSE_MATCHER_RESULT.md`

Next research direction:
resolve the 22 exact PED-linked Deer `ClipSet + Clip` samples to actual YCD clips/animations and inspect their BoneId namespaces. Only if those exact sample animations contain the alternate namespace should a later point-cloud pose bridge be attempted.

No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.50 source checkpoint — PED-linked Pose Matcher Sample Clip Resolver

v0.7.49 is closed as **Classification B**: the exact Deer Pose Matcher is a calibrated native-tag subsystem, but its tag list is not the missing 104-ID remap.

The next multi-reference checkpoint is now source-ready.

Base: `v0.7.49-alpha`

Canonical patch:
`patches/v0.7.50/creaturebridge.incremental.patch`

SHA-256:
`c08f31c019e2fe3ab7a821935a5f9a8e55981bf39b1003eaef74e8c5acf1e503`

The new resolver follows only the exact PED-linked Deer sample chain:

`A_C_Deer_01 -> PoseMatcherName Deer -> deer.ypmd -> ClipSet + Clip -> exact CLIP_SETS entry -> DictionaryId/fallback -> exact YCD -> typed RSC8 clip -> animation`

It records the BoneId namespace of each exact resolved sample animation.

Important rules:
- bare Clip hash alone is never authoritative;
- all exact clip matches are preserved; ambiguity is reported, not silently selected;
- point-cloud matching is deferred;
- no ordinal or numeric-nearest mapping;
- no mapping promotion;
- `ReadyForRsc7Bake=NO`;
- production bake BLOCKED.

Infrastructure:
- reconstruction supports v0.7.50;
- manifest committed;
- `scripts/verify-v0750-delta.ps1` committed;
- source + execution docs committed;
- output `*.rsc8-pose-matcher-sample-clip-resolver.json` is wired into the compact research bundle.

Current stage: **SOURCE READY / PRE-BUILD GATE PENDING / BUILD PENDING / GOLDEN DEER PENDING**.

Do not build until the v0.7.50 gate passes.

Operator convention remains: every PowerShell command sent to the owner must be one physical line.

## v0.7.50 pre-build gate — VERIFIED / CLEARED FOR BUILD

Owner executed `scripts/verify-v0750-delta.ps1` after pulling repository head `022ceca8f933ba68993f68efcfe2379e9a40055d`.

Result: **PASS**

Confirmed:
- immutable baseline ancestry;
- protected checkpoints through v0.7.49 unchanged;
- canonical patch SHA `c08f31c019e2fe3ab7a821935a5f9a8e55981bf39b1003eaef74e8c5acf1e503`;
- exact approved eight-path EngineBuild delta;
- manifest safety contract;
- successful v0.7.49 and v0.7.50 reconstruction;
- exact reconstructed v0.7.50 vs v0.7.49 delta;
- unchanged `ReadyForRsc7Bake` assignment;
- exact PED-linked Pose Matcher sample chain and CLIP_SETS/YCD resolver present;
- pair-context rules present;
- point-cloud mapping remains deferred;
- new resolver report is wired into compact output.

Current stage: **CLEARED FOR OWNER BUILD / GOLDEN DEER PENDING**.

Do not run Golden Deer until the real CodeX build reports `BUILD SUCCESS.`

No scientific result exists yet for v0.7.50. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

PowerShell operator convention remains: every command sent to the owner must be one physical line.

## v0.7.50 owner build attempt 1 — COMPILE FAILURE / HOTFIX READY

The real owner build reached CodeX.Games.CreatureBridge and failed with **6 CS0123 errors**. This is an infrastructure/source bug, not scientific evidence.

Exact cause:
- six `ushort` collections used `.Select(FormatHash)`;
- existing helper is `FormatHash(uint)`;
- method-group binding cannot satisfy `Func<ushort,string>`.

Fix committed:
- six sites now use `.Select(x => FormatHash(x))`;
- scientific resolver semantics are unchanged.

New canonical patch SHA:
`c08f31c019e2fe3ab7a821935a5f9a8e55981bf39b1003eaef74e8c5acf1e503`

The previous pre-build gate PASS covered the old patch bytes and is therefore invalidated.

Current stage:
**COMPILE HOTFIX COMMITTED / GATE REVERIFY PENDING / BUILD RETEST PENDING / GOLDEN DEER PENDING**.

Do not build yet. Rerun `scripts/verify-v0750-delta.ps1` after pulling the hotfix. The gate now explicitly protects against this delegate-binding regression.

No v0.7.50 scientific classification. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake BLOCKED.

PowerShell operator convention: every owner command remains one physical line.

## v0.7.50 hotfixed pre-build gate — VERIFIED

Owner reran `scripts/verify-v0750-delta.ps1` after pulling hotfix head `087d5f9181e6d60916b98ecfa83637187b1ca3c8`.

Result: **PASS**

Canonical patch:
`c08f31c019e2fe3ab7a821935a5f9a8e55981bf39b1003eaef74e8c5acf1e503`

The gate verified the updated patch bytes, exact eight-path scope, historical protection through v0.7.49, v0.7.49/v0.7.50 reconstruction, unchanged `ReadyForRsc7Bake`, pair-context sample resolver, deferred point-cloud mapping, compact-bundle wiring, and the explicit `ushort -> uint` FormatHash lambda fix.

Current stage:
**GATE REVERIFIED / CLEARED FOR BUILD ATTEMPT 2 / GOLDEN DEER PENDING**.

Do not run Golden Deer until build attempt 2 reports `BUILD SUCCESS.`

No scientific result exists yet for v0.7.50. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

PowerShell operator convention remains: one physical line per owner command.

## v0.7.50 owner build attempt 2 — VERIFIED

Owner pulled repository head `10d4d3f79a0e1f78ef523fd70797e386a0428bd2`, reconstructed the hotfixed v0.7.50 source and completed the real CodeX build.

Result: **BUILD SUCCESS**

- CodeX.Core: succeeded
- CodeX.Games.RDR2: succeeded
- CodeX.Games.GTA5: succeeded
- CodeX.Games.CreatureBridge: succeeded
- EngineHost win-x64: succeeded
- `weight-preflight`: verified present
- build time: 6.3 s
- warnings: 5, non-blocking
- AssetBrowser customization restored

The prior CS0123 failure is resolved by the explicit `Select(x => FormatHash(x))` hotfix.

Current stage: **BUILD VERIFIED / GOLDEN DEER PENDING**.

Next action: run Golden Deer v0.7.50 and inspect `*.rsc8-pose-matcher-sample-clip-resolver.json` before assigning any scientific classification.

No mapping promoted. `ReadyForRsc7Bake=NO`. Production bake remains BLOCKED.

## v0.7.50 Golden Deer result — VERIFIED / Classification A

Golden Deer v0.7.50 completed successfully.

Exact PED-linked Pose Matcher sample resolver:

- 22 samples total;
- 20 exact ClipSet rows;
- 19 exact YCD / typed clip / animation resolutions;
- 0 ambiguous exact clip matches;
- 0 resolver errors;
- all successful YCD resolutions are exact-stream-hash;
- 19/19 resolved samples contain direct anchors and alternate IDs;
- **8 exact sample rows contain all 104/104 alternate BoneIds**;
- 11 exact sample rows contain a 2-ID alternate subset.

This is the first strong typed structural bridge where the same exact Pose Matcher sample context gives both calibrated native-tag point-cloud features and an exact animation object carrying the alternate namespace.

Classification: **A — exact sample -> animation bridge confirmed.**

Important limit: no alternate -> native mapping has been proven. Point-cloud mapping has not yet been performed.

Three samples remain unresolved only at the metadata/YCD reference-chain level and are not negative BoneId evidence.

Result document:
`docs/checkpoints/V0.7.50_BUILD_AND_SAMPLE_CLIP_RESULT.md`

Next research direction:
**v0.7.51 calibrated Pose Matcher point-cloud / animation-pose bridge**, with strict direct-tag calibration before any alternate inference.

No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.51 research checkpoint — calibrated Pose Matcher PointCloud semantics

v0.7.50 is now closed as **Classification A** for the exact PED-linked sample -> animation structural bridge.

A multi-reference v0.7.51 research plan is committed, but **no source patch exists yet**.

Research document:
`docs/checkpoints/V0.7.51_MULTI_REF_POINTCLOUD_CALIBRATION_RESEARCH.md`

Selected question:

**Can the ordered Deer Pose Matcher PointCloud be calibrated against the ordered native Tag/Weight list and the exact v0.7.50-resolved animation pose using only already-known direct native tags?**

Reference basis:
- Golden Deer v0.7.49/v0.7.50;
- CodeX RDR2 RSC8 Pose Matcher typed arrays and RSC8 point flags;
- CodeX Core skeleton hierarchy / absolute animated transforms;
- CodeX RDR2 typed animation decoder and previously verified quaternion path;
- pinned CodeWalker RSC7 Pose Matcher BoneTags / weights / point-cloud cardinality;
- Sollumz_RDR negative control.

Important limitation:
the linked Deer PointCloud contains only 12/13 native feature tags, not 104 target bones. v0.7.51 is therefore a **direct-tag semantic calibration**, not a 104-ID mapping checkpoint.

Proposed first-order test:
- preserve arrays in original order;
- reconstruct exact known native-tag animation pose;
- compare PointCloud and animation feature geometry through rigid-invariant pairwise distances;
- compare against bind-pose and fixed ordering controls;
- only then test a cross-validated similarity/Kabsch fit;
- census RSC8 `Point.Unknown_0Ch` flags without assigning meaning prematurely.

No source/build/gate action should be sent to the owner until the calibration implementation is reviewed.

No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.51 source checkpoint — READY / PRE-BUILD GATE PENDING

Canonical patch: `patches/v0.7.51/creaturebridge.incremental.patch`
Patch SHA-256: `cc975f120917fa2029083b2bd78044a7c82e5acec8eae99cb760c6bfe5bee437`
New report: `*.rsc8-pose-matcher-pointcloud-calibration.json`

Implementation uses only exact typed v0.7.50 sample contexts, preserves original RSC8 feature order, reconstructs frame-zero poses for known native tags, performs pairwise calibration first, bind/fixed-order controls, held-out Horn similarity validation, and Point.Unknown_0Ch census.

No alternate analysis/mapping, no 104x104 assignment, and no mapping promotion.

Current stage: **SOURCE READY / PRE-BUILD GATE PENDING**.

Next owner action only:
`powershell -ExecutionPolicy Bypass -File .\scripts\verify-v0751-delta.ps1`

Do not build until the gate passes. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.51 pre-build gate — VERIFIED

Owner ran the committed v0.7.51 pre-build delta gate after pulling the latest branch.

Result:

`[PASS] v0.7.51 PRE-BUILD DELTA GATE PASSED.`

Verified by the gate:
- canonical v0.7.50 source reconstructs successfully;
- canonical v0.7.51 source reconstructs successfully;
- exact v0.7.51 EngineBuild delta passes;
- protected v0.7.50 evidence remains intact;
- `ReadyForRsc7Bake` assignment remains unchanged;
- the PointCloud calibration artifact is wired into the research bundle;
- no alternate assignment solver is present in the v0.7.51 calibration block.

Current stage: **PRE-BUILD GATE VERIFIED / OWNER BUILD PENDING**.

No scientific PointCloud result exists yet. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.51 owner build — VERIFIED

Owner reconstructed the canonical v0.7.51 source and completed the real CodeX build.

Result: **BUILD SUCCESS**

- CodeX.Core: PASS
- CodeX.Games.RDR2: PASS
- CodeX.Games.GTA5: PASS
- CodeX.Games.CreatureBridge: PASS
- EngineHost win-x64: PASS
- `weight-preflight` command present
- AssetBrowser customization restored
- build duration: 10.5 s
- warnings: 5, non-blocking

EngineHost:
`F:\Project_and_myfile\Project\Github\CTB-CreatureBridge-EngineBuild-v0.7.51-alpha\Engine\CTB-CreatureBridge.EngineHost.exe`

Current stage: **BUILD VERIFIED / GOLDEN DEER PENDING**.

No PointCloud scientific classification yet. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.51 Golden Deer — EXECUTED / IMPLEMENTATION-LIMITED

Golden Deer v0.7.51 completed and emitted the PointCloud calibration report.

Observed:
- samples: 22
- successful calibration rows: 7
- distinct successful ClipSets: 5
- ordered mapping wins controls: 7/7 successful
- held-out similarity passes: 4/7
- moving samples where animation beats bind: 4/7
- aggregate direct calibration gate: **NO**

Classification: **INCONCLUSIVE / IMPLEMENTATION-LIMITED, WITH STRONG POSITIVE DIRECT-TAG EVIDENCE**.

The gate failure is not treated as a hypothesis rejection. Twelve exact sample-linked rows hit an overly narrow CachedQuaternion decoder that assumed the cached component was always omitted W. Pinned CodeX exposes `QuatIndex` and pinned Sollumz_RDR reconstructs the cached component at that index. v0.7.51 also evaluated global animation frame zero instead of preserving the exact clip's own `StartTime`.

Three successful rows produced near-identity direct-tag PointCloud geometry fits (ordered NRMSE approximately 3.5e-5 to 2.1e-4).

Point-flag census: 273 observed rows, all raw `Unknown_0Ch=0`; 14/14 native tags have stable observed raw flag sets. No semantics assigned.

v0.7.51 is frozen as historical evidence.

Next research checkpoint: **v0.7.52 Exact Clip-Time / CachedQuaternion Calibration Correction**.

Safety unchanged: no alternate mapping promoted; 104 animation BoneIds remain unresolved; `ReadyForRsc7Bake=NO`; production RSC7 bake BLOCKED.

## v0.7.52 source checkpoint — READY / PRE-BUILD GATE PENDING

v0.7.52 source is prepared as an eight-path incremental EngineBuild delta on top of immutable v0.7.51.

Purpose: correct the two implementation limits exposed by Golden Deer v0.7.51 without changing the scientific thresholds:
- exact typed clip StartTime now selects the animation frame deterministically;
- CachedQuaternion decoding now honors CodeX QuatIndex and CachedQuaternion1/2 channel layout.

Pinned Sollumz_RDR is used only as an independent semantics control.

Forbidden paths remain forbidden: no arbitrary frame search, no alternate mapping, no Hungarian assignment, no arbitrary permutation, no numeric-nearest mapping, no threshold tuning on alternates.

Current stage: **SOURCE READY / PRE-BUILD GATE PENDING**.

No v0.7.52 build or Golden Deer result exists yet. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.51 Golden Deer — REVIEWED / decoder coverage limitation

Golden Deer completed and emitted the PointCloud calibration artifact.

Aggregate:
- samples=22
- successful=7
- distinct successful ClipSets=5
- orderWins=7/7 successful
- similarity cross-validation=4/7
- moving animation beats bind=4/7
- DirectCalibrationGatePass=NO

The v0.7.50 sample resolver stayed healthy at 19 exact animation resolutions with zero ambiguity/errors.

Review of the research bundle found 12 calibration failures inside the new frame-zero quaternion helper: it applied the v0.7.41 omitted-W CachedQuaternion assumption to broader exact Pose Matcher animations where EvaluateVector returned non-zero W payloads.

Classification: **INCONCLUSIVE — DECODER COVERAGE LIMITATION**.

This is not treated as a PointCloud-order rejection. The successful subset contains very strong positive ordered-geometry evidence, including multiple samples with ~1e-4 or lower normalized geometric error.

Next: characterize CachedQuaternion channel/payload forms on direct native tags before changing the decoder and rerunning calibration.

No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.52 operator status — SOURCE READY / PRE-BUILD GATE NEXT

The v0.7.52 source checkpoint already exists and was prepared from the independently researched v0.7.51 result.

The broader correction is evidence-backed rather than speculative:
- pinned CodeX exposes CachedQuaternion `QuatIndex` and exact clip `StartTime/EndTime/Speed`;
- pinned Sollumz_RDR independently reconstructs the cached component at `quat_index` and treats CachedQuaternion1/2 separately;
- v0.7.51's frame-zero assumption is replaced by deterministic exact clip StartTime -> `Animation.GetFramePosition`;
- no frame search or score-driven frame selection is permitted;
- decoder path / QuatIndex histograms are retained for verification.

Historical v0.7.51 evidence remains frozen. A later raw-payload census is reserved as a fail-closed follow-up if v0.7.52 encounters an unsupported channel layout; it is not used to justify alternate mapping.

Current stage: **v0.7.52 SOURCE READY / PRE-BUILD GATE PENDING**.

No v0.7.52 build or Golden Deer result yet. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.52 pre-build gate — VERIFIED

Owner pulled the latest branch and ran the committed v0.7.52 delta gate.

Result:

`[PASS] v0.7.52 PRE-BUILD DELTA GATE PASSED.`

Verified:
- v0.7.51 reconstruction PASS;
- v0.7.52 reconstruction PASS;
- canonical v0.7.52 patch SHA and exact delta PASS;
- protected v0.7.51 evidence unchanged;
- `ReadyForRsc7Bake` assignment unchanged;
- no alternate mapping / Hungarian / arbitrary frame search introduced;
- clip-time calibration artifact is bundled.

Current stage: **PRE-BUILD GATE VERIFIED / OWNER BUILD PENDING**.

No v0.7.52 Golden Deer result exists yet. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.52 owner build — VERIFIED

Owner reconstructed canonical v0.7.52 and completed the real CodeX build.

Result: **BUILD SUCCESS**

- CodeX.Core: PASS
- CodeX.Games.RDR2: PASS
- CodeX.Games.GTA5: PASS
- CodeX.Games.CreatureBridge: PASS
- CTB-CreatureBridge.EngineHost win-x64: PASS
- `weight-preflight` command present
- AssetBrowser customization restored
- build duration: 11.9 s
- warnings: 5, non-blocking

Warnings:
- NETSDK1138 for `net7.0-windows` end-of-support;
- CS8321 for unused `ReadQuaternionObject`;
- CS8321 for unused `EscapeCSharp`.

EngineHost:
`F:\Project_and_myfile\Project\Github\CTB-CreatureBridge-EngineBuild-v0.7.52-alpha\Engine\CTB-CreatureBridge.EngineHost.exe`

Current stage: **BUILD VERIFIED / GOLDEN DEER PENDING**.

No v0.7.52 scientific classification yet. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.52 Golden Deer — DIRECT-TAG CALIBRATION PASS

Golden Deer v0.7.52 completed.

Frozen aggregate gate:
- samples=22
- successful=19
- distinct successful ClipSets=12
- ordered mapping wins controls=19/19
- held-out similarity passes=16/19
- moving animation beats bind=15/19
- DirectCalibrationGatePass=YES

The v0.7.51 quaternion coverage limitation is closed for all 19 exact-resolved samples. The only three unsuccessful samples are the same historical exact-clip resolver gaps.

Observed decoder coverage across successful samples:
- StaticQuaternion=178
- CachedQuaternion1/QuatIndex/reconstructed-XYZW=842
- CachedQuaternion2/extended-four-component-XYZW=48
- QuatIndex histogram: 0=50, 1=14, 2=1, 3=825
- decoder failures=0

Classification: **DIRECT-TAG POINTCLOUD CALIBRATION PASS**.

Meaning: exact clip-time PointCloud order/geometry semantics are supported on known native direct tags under the frozen v0.7.51 gate.

This does **not** map alternate animation BoneIds. The 104 alternates remain unresolved. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.53 source checkpoint — READY / PRE-BUILD GATE PENDING

v0.7.52 proved exact clip-time direct-tag PointCloud semantics. Existing temporal reports cover canonical gait, not per-track motion in the 19 exact Pose Matcher animations.

v0.7.53 adds **Exact Sample Alternate Motion Census**:
- 9 deterministic equally-spaced samples across exact StartTime..EndTime;
- Type0/Track0 position and Type1/Track1 rotation motion;
- v0.7.52 sequence/CachedQuaternion semantics;
- direct tags as controls;
- per-alternate raw maxima and recurrence across ClipSets.

No alternate-to-native assignment is performed. Current stage: **SOURCE READY / PRE-BUILD GATE PENDING**.

No v0.7.53 build or Golden Deer result exists yet. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.
### v0.7.53 patch-integrity correction

The first owner pre-build gate correctly rejected the initial v0.7.53 incremental patch as syntactically corrupt before any build occurred. The cause was incorrect unified-diff hunk line counts only; the intended EngineBuild code content was unchanged. The canonical v0.7.53 patch headers were corrected and its SHA-256 was re-pinned to `55412ef7f1c566011e12cc1fc758b718115873797bcf78582af4686f6087ceb2`. v0.7.53 remains **SOURCE READY / PRE-BUILD GATE PENDING** until the owner reruns the gate.

