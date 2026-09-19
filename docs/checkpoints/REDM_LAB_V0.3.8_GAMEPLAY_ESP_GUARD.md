# RedM Lab v0.3.7 gameplay result / v0.3.8 ESP guard hotfix

Date: 2026-09-19

## Real v0.3.7 evidence

Owner provided live screenshots after pressing **Resolve 150 Bones**.

Verified:
- selected Test Deer exists;
- target distance / XYZ update correctly;
- Bone map resolves **150 / 150**;
- Skeleton + Map ESP remains toggled ON;
- full world-map isolation from v0.3.7 remains fixed.

Failed behavior:
- after returning to ordinary gameplay and closing the menu, the Skeleton/HUD remains hidden even though Bone resolution is 150/150.

Therefore the missing Skeleton is **not** a Bone-resolution failure.

## Root cause

v0.3.7 required:

`IS_GAMEPLAY_CAM_RENDERING == true`

before emitting any ESP frame.

The owner's real RedM runtime can report gameplay-camera rendering false in ordinary playable research states, including player-Deer/runtime states. That made the v0.3.7 map guard too strict and suppressed valid gameplay ESP.

## v0.3.8 guard

New logic:

1. if pause/frontend reports active => hide ESP;
2. otherwise query gameplay-camera rendering;
3. query `IS_RADAR_HIDDEN`;
4. only treat it as full-map/frontend when:
   `gameplayCam == false AND radarHidden == true`;
5. otherwise allow gameplay ESP.

RDR native hashes used:

- `IS_PAUSE_MENU_ACTIVE = 0x535384D6067BA42E`
- `IS_GAMEPLAY_CAM_RENDERING = 0x8660EA714834E412`
- `IS_RADAR_HIDDEN = 0x1B82FD5FFA4D666E`

This keeps the v0.3.7 full-map protection while no longer making gameplayCam=true mandatory in normal gameplay.

## Preserved

- 150/150 Bone resolution and capture;
- clean anatomical 43-joint / 42-line ESP;
- moving native Deer coordinate blip;
- full-map label `CTB Research Deer`;
- v0.3.4 Horse fix;
- v0.3.5 arsenal;
- v0.3.7 map overlay isolation architecture.

ZIP SHA-256:
`d825444847f02695a17862509c07783a49ca83fba00346b02a1c3666ae5c35db`

## Runtime acceptance

1. restart v0.3.8;
2. select/spawn Deer;
3. enable Skeleton + Map ESP;
4. Bone resolution should auto-resolve when the ESP frame resumes; manual Resolve remains available;
5. close Insert menu;
6. PASS if Skeleton/HUD is visible in gameplay;
7. open full world map;
8. PASS if Skeleton/HUD disappears and only `CTB Research Deer` native blip remains;
9. close map;
10. PASS if Skeleton/HUD returns automatically.
