# v0.7.8-alpha source checkpoint

Status: **pending local CodeX compile + Golden Deer preflight validation**.

Built from the real `v0.7.7-alpha` result.

## Why this checkpoint exists

v0.7.7 proved that named network anchors from the exact DEER motion-task record (`DeerIdles`, `MotionSwimming_Mammal`, `DEER_ON_FOOT`) do not appear as exact semantic values in the bounded set of files selected by readable network/loco/graph/state type/path names:

```text
tokens=4, types=4, files=15, entries=5,429,
directHits=0, exactHits=0, errors=0
```

It also decoded the two previous `creature` MOTION_SETS profiles as snake dictionaries, so those profiles are explicitly rejected as deer-locomotion evidence.

## v0.7.8 changes

- capture all leaf fields from the exact `DEER` `MOTION_TASK_DATA_FILE` record;
- resolve and capture the exact `DEER` `PED_TASK_DATA_FILE` record;
- emit `motion-task-ref` and `ped-task-ref` diagnostics for network/clipset/motion/loco/wander/flee/animation/group/style references;
- preserve the v0.7.7 motion-network semantic probe and now print every candidate file path;
- add a global raw-byte scan across every enabled DataFile entry, independent of readable type/path names;
- scan exact authoritative token strings plus their Jenk hashes;
- add source/self vs downstream classification;
- DataBag-decode only raw-hit files and emit exact semantic field context;
- cap the scan at 24,000 candidate files, 64 MiB per file, and 1.5 GiB total with explicit truncation/error metrics;
- keep every new result diagnostic-only; `ReadyForRsc7Bake` cannot be opened by this checkpoint.

## Expected new diagnostics

```text
[RDR-ANIM] motion-task-ref ...
[RDR-ANIM] ped-task-exact ...
[RDR-ANIM] ped-task-ref ...
[RDR-ANIM] movement-network-file ...
[RDR-ANIM] Global raw metadata probe: ...
[RDR-ANIM] raw-reference-token ...
[RDR-ANIM] raw-reference-hit ...
[RDR-ANIM] raw-reference-semantic ...
[RDR-ANIM] Global raw metadata result: ...
```

## Decision rule

- A raw hit in `motiontaskdata.meta` / `taskdata.meta` is expected self-evidence, not a downstream locomotion edge.
- A downstream raw hit must be decoded to field-level semantic context before it can be interpreted.
- If no downstream hits exist across all enabled DataFiles, the next resolver step moves outside `EnabledDataFiles` into the relevant stream/resource family instead of trying another DataFile hash guess.
- Production RSC7 YCD bake remains blocked until a deterministic metadata chain reaches the exact selected deer YCD path.

## Artifacts

Build kit SHA-256:

`8615d1a57e9461cb86ac3727147834110cb424bf1262522687be3c0a69605e2c`

Source patch SHA-256:

`c7d6ef885416811ea6eb0d3de6a0a1e92bb33057dcf56106accb5f4a69b38295`
