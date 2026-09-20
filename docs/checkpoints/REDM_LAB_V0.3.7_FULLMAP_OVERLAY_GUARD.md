# RedM Lab v0.3.6 full-map result / v0.3.7 overlay guard hotfix

Date: 2026-09-19

## Real v0.3.6 screenshot evidence

Owner provided two live RedM screenshots.

Gameplay view:
- clean anatomical Skeleton ESP is working;
- target is SPANWED/Test Deer;
- 150/150 bones remain resolved;
- visible ESP uses 43 joints / 42 lines;
- HUD, LOS, distance and XYZ update correctly.

Full world-map view:
- the NUI ESP/HUD did **not** hide;
- the projected world skeleton collapsed into the map camera and appeared at the target position like a false/skeleton map icon;
- this visually masked/confused the intended native Deer blip.

Therefore v0.3.6 pause-map isolation is FAILED.

## Root cause

v0.3.6 relied on `IsPauseMenuActive()` as the only NUI-hide condition.

On the owner's RedM full world-map screen that condition did not become true reliably, even though the frontend/map camera was active.

The projection code therefore continued calling world-to-screen while the map camera was rendering.

## v0.3.7 fix

Add `isResearchGameplayViewActive()`.

The NUI Skeleton/HUD is now allowed to render only when BOTH are true:

1. pause/frontend is not reported active; and
2. `IS_GAMEPLAY_CAM_RENDERING` is true.

Checks:
- named `IsPauseMenuActive()` when available;
- direct RDR native `0x535384D6067BA42E` as a second pause check;
- named `IsGameplayCamRendering()` when available;
- direct RDR native `0x8660EA714834E412` fallback.

If gameplay camera is not rendering:
- `espFrame active=false` is sent;
- no bone world-to-screen projection runs;
- no research world marker is drawn;
- the native moving coordinate Deer blip remains alive.

This prevents the Skeleton overlay from masquerading as the map blip.

## Preserved

- clean anatomical 43-joint / 42-line visual ESP;
- full 150-bone resolution/capture;
- moving coordinate `blip_animal`;
- display mode 3 (radar + full map);
- 100 ms blip coordinate updates;
- v0.3.4 Horse scope fix;
- v0.3.5 full arsenal.

ZIP SHA-256:
`be317984d65f5b2bc6e279e59df038a63e9f2c9d596636d7ff88d45d9c311f46`

Patch SHA-256:
`5e10927c5ae5c6ef38b8bbbad33758b319dadf22284091ecf5257f1b70a396ca`

## Required runtime test

1. restart v0.3.7;
2. select Deer and enable Skeleton + Map ESP;
3. verify Skeleton/HUD in gameplay;
4. open full world map;
5. PASS only if:
   - black ESP HUD disappears;
   - no Skeleton lines/points are visible anywhere on map;
   - only the native Deer blip remains;
6. close map;
7. Skeleton/HUD returns automatically.


## Real v0.3.7 runtime result — full-map isolation PASS

Owner screenshots verified:

- full world map contains a normal native Deer blip labeled `CTB Research Deer`;
- NUI black ESP HUD is absent from the full map;
- no projected Skeleton lines/points appear on the full map;
- therefore the v0.3.7 gameplay-camera overlay guard fixed the v0.3.6 full-map projection regression.

Additional screenshot evidence after returning to gameplay:

- selected target remains `Test Deer`;
- target tracking / XYZ / distance remain live;
- `Skeleton + Map ESP` remains ON;
- current Bone state is `0 / 150`.

This means the map fix is verified, while the missing gameplay Skeleton in that screenshot is explained by the target's Bone map not being resolved yet. The next test is to run `Resolve 150 Bones` for the currently selected/newly spawned Test Deer and confirm the gameplay Skeleton returns.

v0.3.7 full-map overlay guard: **VERIFIED PASS**.
