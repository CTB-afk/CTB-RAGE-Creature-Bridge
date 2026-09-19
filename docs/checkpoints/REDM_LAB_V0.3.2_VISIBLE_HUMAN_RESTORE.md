# RedM Lab v0.3.2 — visible human restore hotfix

Date: 2026-09-19

## Real runtime regression

The owner tested v0.3.1 after `Player -> Deer` and then `Hard Restore Player`.

Observed result:
- player model transitioned away from the visible Deer state;
- the restored human remained **invisible**;
- therefore v0.3.1 Hard Restore is **NOT verified**.

## Diagnosis

The failure is now narrowed from entity visibility/state to **human metaped appearance reconstruction**.

`SetPlayerModel(originalHumanModel)` can return a valid human player ped without a visible body/outfit setup. Resetting entity alpha, collision, freeze, invincibility and visibility is not sufficient when the human metaped has no applied outfit/body preset.

Public RedM tooling uses the pattern:

```text
SetPlayerModel(...)
SetPedOutfitPreset(PlayerPedId(), outfitPreset, 0)
```

This checkpoint therefore adds an explicit visible-human appearance restore step.

## v0.3.2 source changes

Status: **SOURCE READY / REAL RUNTIME RETEST PENDING**

Restore sequence:
1. Load/apply original human model.
2. Verify `PlayerPedId()` owns the original model.
3. Attempt `NetworkResurrectLocalPlayer`.
4. Apply `SetPedOutfitPreset(ped, 0, 0)`.
5. Call RDR2 ped variation update.
6. `ResetEntityAlpha`.
7. Force alpha 255.
8. Force visible/collision/unfreeze/non-invincible state.
9. Repeat appearance restoration on several post-swap frames.
10. Final model verification before success message.

## Scope / limitation

This is intended to restore a **visible default human** on the Vanilla RedM research server.

It does not yet claim exact preservation of custom clothing/components from a future character framework.

## Build

ZIP SHA-256:
`8af1e3e69ab09b6ef073c9e8ba4997699492f416b9ea223999c34ef0a672ea21`

## Acceptance test

1. Start as normal visible human.
2. `Player -> Deer`.
3. Move briefly.
4. `Hard Restore Player`.
5. PASS only if:
   - human is visible;
   - movement works;
   - collision works;
   - player is not frozen;
   - no invisible Deer/human shell remains.

Do not mark v0.3.2 verified until the owner runs this test.
