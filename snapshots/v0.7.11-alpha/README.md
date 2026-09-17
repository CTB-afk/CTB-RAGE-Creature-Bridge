# v0.7.11-alpha source checkpoint

Status: **SOURCE CHECKPOINT / PENDING LOCAL VALIDATION**

Built from the verified real v0.7.10 Golden Deer result.

## Purpose

v0.7.10 proved that `MovementClipSet=0xBB22CDED` is not a top-level `CLIP_SETS_FILE` key. It occurs as a fallback/base ClipSet and inside `data/loco/collections/motions.ymt` child motion records.

The same run exposed a stronger exact edge:

```text
DEER TASK_LOCO
  -> CollectionIdentifier 0xC780FE33 / selector normal
  -> motions.ymt top-level collection 0xC780FE33
```

v0.7.11 follows this exact collection graph.

## Added probe

`ProbeAuthoritativeLocoCollectionGraph`:

- re-opens only already-proven DEER `TASK_LOCO` entries with a larger semantic budget;
- extracts `Loco__MotionReference` CollectionIdentifier + selector pairs;
- locates `data/loco/collections/motions.ymt` independent of its obfuscated DataFile type name;
- indexes its exact top-level collection keys;
- deep-decodes only exact TASK_LOCO-linked motion collections;
- records each motion/base/variant `Name`, `Motion`, `MotionSet`, `ClipSet`, `MoveNetwork`, gait values and scores;
- records exact uses of Ped `MovementClipSet=0xBB22CDED` inside those authoritative deer-linked collections;
- indexes `CLIP_SETS_FILE` and `MOTION_SETS_FILE` top-level keys;
- cross-links every referenced ClipSet/MotionSet hash from the exact deer collection to those indices;
- persists structured `LocoCollectionSeeds` and `LocoCollectionGraphEntries` in the animation JSON.

## Expected diagnostics

```text
[RDR-ANIM] loco-task-collection ...
[RDR-ANIM] Authoritative loco collection graph: ...
[RDR-ANIM] loco-motion ...
[RDR-ANIM] loco-clipset-key ...
[RDR-ANIM] loco-motionset-key ...
[RDR-ANIM] loco-collection-link ... exact=YES ...
[RDR-ANIM] Authoritative loco collection result: ...
[RDR-ANIM] Summary: ...
```

## Safety

This checkpoint is deliberately diagnostic-only.

It does **not** set `MovementClipSetAuthoritativeYcd` and does **not** open `ReadyForRsc7Bake`. The currently selected `tree_rub@walk_exit` animation remains heuristic until the exact deer motion graph reaches authoritative streamed animation sources.

## Package hashes

Build kit SHA-256:

`d59338483d9ed472cfa71a22b38d687e1103c7b0ad8b24149b20c9b906870394`

Source patch SHA-256:

`f617b73ae009c3558ace6128611abe590c94a6f79f80fb84222b28080c2562c2`

Local CodeX build + Golden Deer preflight required before this checkpoint is called build/preflight verified.