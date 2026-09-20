# v0.6.9-alpha source checkpoint

Status: **pending local CodeX compile + deer preflight validation**.

Starting point: v0.6.8 parsed `MovementClipSet=NbzbDDA_0xBB22CDED` correctly, but found no direct RPF file, stream entry, YCD internal hash, or generic `EnabledDataFiles` object-graph match. Target-species selection and the RSC8 decoder remained healthy.

## Objective

Identify the actual CodeX/RDR2 metadata containers and parser types that own the Golden Deer movement definitions before attempting another exact-reference resolver.

Current metadata anchors:

```text
MovementClipSet = NbzbDDA_0xBB22CDED
MotionTaskDataSetName = deer
```

## v0.6.9 changes

- enumerate `EnabledDataFiles` keys related to clip/motion/move/anim/task metadata;
- explicitly surface `CLIP_SETS_FILE`, `MOTION_TASK_DATA_FILE`, `DEFAULT_TASK_DATA_FILE`, `MOVE_NETWORK_DEFS` when present;
- record data-file container CLR type, entry CLR type, entry path/name/file hash and deer/animal/mammal-relevant entries;
- compute and record the Jenkins hash for `MotionTaskDataSetName=deer` for correlation;
- enumerate `CodeX.Games.RDR2` CLR types whose names suggest clip-set, motion-task, move-network or locomotion parsers/managers;
- enumerate useful public `Rpf8FileManager` methods related to loading/extracting file data so the following checkpoint can load the exact metadata resource without guessing an API;
- leave RDR-FULL geometry and v0.6.7 target-species selection unchanged;
- keep production RSC7 YCD bake blocked in this diagnostic checkpoint.

Expected new diagnostics:

```text
[RDR-ANIM] Movement metadata introspection: ...
[RDR-ANIM] movement-meta-type ...
[RDR-ANIM] movement-meta-entry ...
[RDR-ANIM] movement-parser-type ...
[RDR-ANIM] movement-manager-method ...
```

Build kit:

`CTB-CreatureBridge-EngineBuild-v0.6.9-alpha.zip`

SHA-256:

`3c6b26037fded4bcf591b2950b4f063ca976261cd5bad6f08874563caaa3fd82`

Do not mark v0.6.9 verified until the owner's real CodeX build and deer preflight complete.
