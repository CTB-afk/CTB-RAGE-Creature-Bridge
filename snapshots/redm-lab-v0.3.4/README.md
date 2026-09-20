# RedM Creature Lab v0.3.4 — createPed scope hotfix

Source state: **SOURCE READY / REAL RUNTIME RETEST PENDING**

Regression observed in v0.3.3:

`attempt to call a nil value (global 'createPedRdr')`

Root cause: `spawnResearchHorseAndMount` was defined before the local `createPedRdr` declaration, so its reference resolved as a global nil.

Fix: move the unchanged local `createPedRdr` helper above Research Horse.

Artifacts:

- ZIP SHA-256: `f37cc22fbd21348f682ffc5d8e3d179b3ea68e69b47da6deb2d104dd65b5788d`
- Patch SHA-256: `09e3aeefda7406c854a7af04eb84bf58a958d9ddf5870fed16ca6bf3ef3083a0`

Detailed checkpoint: `docs/checkpoints/REDM_LAB_V0.3.4_CREATEPED_SCOPE_HOTFIX.md`
