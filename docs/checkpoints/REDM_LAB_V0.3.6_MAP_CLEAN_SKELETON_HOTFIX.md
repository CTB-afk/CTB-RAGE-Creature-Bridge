# RedM Lab v0.3.5 visual result / v0.3.6 map + clean skeleton hotfix

Date: 2026-09-19

## Real v0.3.5 screenshot evidence

Owner provided live RedM screenshots with Research ESP enabled.

Observed:
- selected target resolves **150/150** seed bones;
- screen-space ESP is functioning and follows the selected Deer;
- through-occluder state is reported by the HUD;
- at close range the previous all-bones rendering is visually too dense around the torso because ribs/helper/physics/muscle branches are all drawn;
- owner reports the full-map tracking blip is not working as expected;
- v0.3.5 NUI ESP remains independent of the pause/full-map screen, so it can interfere with map viewing.

One screenshot shows the selected target as `SPAWNED` at ~153 m while another Deer is visible near the camera. This is not automatically treated as a target-selection failure because the visible near Deer may be the player Deer while the selected Research target remains the spawned Test Deer.

## v0.3.6 changes

### Clean anatomical ESP

All **150 bones remain resolved and captured**.

The visual ESP no longer draws all 150 parent links. It renders a deterministic anatomical graph built from:
- root / pelvis / spine;
- neck / head / jaw;
- ears;
- left/right front legs;
- left/right hind legs;
- tail.

This removes rib, muscle, roll, gore, IK/PH helper-web clutter from the visible overlay while preserving the full recorder data.

### Full-map blip hotfix

The previous entity-attached blip path is replaced with a moving coordinate blip:

```text
BLIP_ADD_FOR_COORDS = 0x554D9D53F696D002
SET_BLIP_COORDS     = 0x4FF674F5E23D49CE
SET_BLIP_DISPLAY    = 0xA1509A8E850B0347
display = 3  (radar + full world map)
sprite  = blip_animal (-1646261997)
```

The coordinate blip refreshes from the selected Deer position every 100 ms.

### Pause / map behavior

When `IsPauseMenuActive()` is true:
- NUI Skeleton ESP is hidden;
- black ESP HUD is hidden;
- native map blip remains active.

When gameplay resumes, the NUI ESP returns automatically.

## Static validation

- JS syntax: PASS;
- deer profile JSON: PASS;
- v0.3.4 Horse `createPedRdr` scope fix preserved;
- all 150 seed-bone resolution/capture paths preserved;
- manifest / server / client version advanced to v0.3.6.

ZIP SHA-256:

`a0b33947b5c144f5d19c2367abcc19d40f660a483ff19498ba29c6609d6914ea`

Local exact patch SHA-256:

`e97fdb5ee07524718585a7e988930b5f8959fbc2a0f71b37bc167fc2d7f6c382`

## Runtime acceptance

1. restart v0.3.6;
2. select Test Deer or Ambient Native Deer;
3. enable Skeleton + Map ESP;
4. confirm the visible skeleton is clean/anatomical;
5. open the full map:
   - NUI overlay must disappear;
   - Deer blip must remain visible;
6. close map:
   - NUI ESP must return;
7. move target and verify map/radar blip follows it;
8. test behind-world-occluder skeleton again.

Do not mark v0.3.6 verified until this test passes.
