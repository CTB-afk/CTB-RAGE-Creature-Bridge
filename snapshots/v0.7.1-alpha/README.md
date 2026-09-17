# v0.7.1-alpha — MotionTask + binary movement metadata graph

Status: **source checkpoint / pending local validation**

Built directly from the tested v0.7.0 source checkpoint.

## Why this checkpoint exists

v0.7.0 proved that `MotionTaskDataSetName=deer` resolves to an exact record in `motiontaskdata.meta`, including:

- `Name=DEER`
- `onFoot.Type=DEER_ON_FOOT`
- `QuadIdleNetworkName=DeerIdles`
- deer fall / eye / swim clip-set identifiers

At the same time, `CLIP_SETS_FILE`, `MOTION_SETS_FILE`, and `TASK_LOCO_FILE` are binary `.ymt` resources that `GetFileXml()` cannot decode directly.

## v0.7.1 changes

- Extract the exact `DEER` motion-task record into a structured report object.
- Capture `DEER_ON_FOOT`, `DeerIdles`, deer fall/swim/idle clip-set identifiers and turn-rate values.
- Probe binary movement resources using CodeX `GetFileDataBag()`.
- Probe the same resources through `Rpf8FileManager.AnalyzeFile()` via reflection.
- Walk returned object graphs for:
  - `MovementClipSet = 0xBB22CDED`
  - `DEER_ON_FOOT`
  - `DeerIdles`
  - exact deer clip-set names from the authoritative motion-task record
- Record object source, CLR type, object path and matched value.
- Preserve all existing 311-bone RDR-FULL / species-lock / decoder logic.
- Keep `ReadyForRsc7Bake=NO` until a deterministic metadata-to-locomotion edge is proven.

## Expected new diagnostics

```text
[RDR-ANIM] motion-task-exact ...
[RDR-ANIM] movement-object-hit ...
[RDR-ANIM] movement-object-error ...
[RDR-ANIM] Movement metadata object result: ...
[RDR-ANIM] Summary: ...
```

## Build artifact

`CTB-CreatureBridge-EngineBuild-v0.7.1-alpha.zip`

SHA-256:

`c1ad5daad891d18a77202acb11eb95401f31f1f7c751eeebaa0fc8d4c5aac805`

This build has not yet been compiled or run in the owner's local CodeX/RDR2 environment.
