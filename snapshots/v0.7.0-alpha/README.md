# v0.7.0-alpha source checkpoint

Status: **pending local CodeX compile + Golden Deer preflight validation**.

Starting point: v0.6.9 successfully identified the effective RDR2 movement metadata containers and the CodeX APIs that can materialize them. Production RSC7 YCD bake remains blocked because the metadata content has not yet been decoded into an authoritative `MovementClipSet / MotionTaskDataSetName -> locomotion YCD` relationship.

## Objective

Read the effective registered RDR2 movement metadata through CodeX and locate the real graph containing:

- `MovementClipSet = NbzbDDA_0xBB22CDED` / `0xBB22CDED`;
- `MotionTaskDataSetName = deer` / `0x31E50E10`;
- deer/buck/doe/animal/mammal metadata nodes;
- references to the target deer locomotion dictionaries/YCDs.

## Primary metadata targets

```text
CLIP_SETS_FILE
update_4.rpf\x64\data\anim\clip_sets\clip_sets.ymt

MOTION_SETS_FILE
update_4.rpf\x64\data\anim\motion_sets\motion_sets.ymt

MOTION_TASK_DATA_FILE
update_1.rpf\common\data\motiontaskdata.meta

TASK_LOCO_FILE
update_4.rpf\x64\data\loco\collections\archetypes\animal.ymt
```

## Source changes

v0.7.0 adds a bounded movement metadata content probe that:

- loads effective registered metadata through CodeX `Rpf8FileManager.GetFileXml(path)`;
- falls back to `GetFileUTF8Text(path)` when XML materialization fails;
- searches for the raw collision label, hex/bare-hex/decimal forms of `0xBB22CDED`;
- searches for `deer` and `0x31E50E10` from `MotionTaskDataSetName`;
- searches deer/buck/doe/animal/mammal context;
- correlates target deer YCD/dictionary names already discovered by locomotion scanning;
- records bounded XML node path and parent context for each meaningful hit;
- keeps the established target-species selection and RDR-FULL geometry path unchanged;
- does **not** enable production RSC7 bake just because text/XML hits exist.

Expected new diagnostics:

```text
[RDR-ANIM] movement-xml ...
[RDR-ANIM] movement-xml-hit ...
[RDR-ANIM] movement-xml-error ...
[RDR-ANIM] Movement metadata content result: ...
```

New report fields include:

- `MovementMetadataXmlFilesProbed`
- `MovementMetadataXmlFilesLoaded`
- `MovementMetadataXmlErrors`
- `MovementClipSetExactMetadataHit`
- `MotionTaskDataSetExactMetadataHit`
- decoded metadata XML file/hit lists

## Build kit

`CTB-CreatureBridge-EngineBuild-v0.7.0-alpha.zip`

SHA-256:

`90d4119b0ec64afe162a7c88364a7a9b9aa228d65feb0437d22e34208cb8b31b`

Do not mark v0.7.0 verified until the owner's real CodeX build and Golden Deer preflight complete.
