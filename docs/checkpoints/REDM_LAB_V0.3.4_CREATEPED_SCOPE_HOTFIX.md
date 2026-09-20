# RedM Lab v0.3.3 runtime result / v0.3.4 createPed scope hotfix

Date: 2026-09-19

## Real v0.3.3 runtime evidence

Owner runtime log proved these paths execute:

- profile load: A_C_Deer_01, 150 seed bones, 104 alternates;
- Research ESP toggles ON/OFF;
- Research weapons callback completes without Lua error and reports 23/23 attempted;
- Ambient Native Deer selection succeeds in observer-only mode (observed distance 117.7 m);
- invincibility toggle remains functional.

Research Horse failed repeatedly with:

```text
SCRIPT ERROR: @ctb_creature_probe/client/main.lua:508:
attempt to call a nil value (global 'createPedRdr')
```

## Root cause

The v0.3.3 archive contains `createPedRdr`, but the local helper is declared later in `client/main.lua` than `spawnResearchHorseAndMount`.

The earlier function body therefore resolves `createPedRdr` as a global name. At runtime that global is nil.

This is a Lua lexical-scope/order bug, not a RedM CREATE_PED native failure.

## v0.3.4 hotfix

The helper is moved above `spawnResearchHorseAndMount`, before every call site.

No native arguments, horse model, capture format, Ambient Observer behavior, recorder transport, or restore behavior are changed.

Runtime version is advanced to v0.3.4.

ZIP SHA-256:

`f37cc22fbd21348f682ffc5d8e3d179b3ea68e69b47da6deb2d104dd65b5788d`

Patch SHA-256:

`09e3aeefda7406c854a7af04eb84bf58a958d9ddf5870fed16ca6bf3ef3083a0`

## Validation status

Static scope/order check: PASS.

Required real runtime acceptance test:

1. start as visible Human;
2. press Spawn Horse + Auto Mount;
3. no `createPedRdr` nil error;
4. horse entity appears and is visible;
5. auto-mount is requested / succeeds;
6. Delete Research Horse removes the CTB-owned horse;
7. Ambient Native Deer observer remains observer-only.

Until that runtime test passes, v0.3.4 is SOURCE READY / RUNTIME RETEST PENDING.
