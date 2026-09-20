# CTB Creature Bridge v0.7.3-alpha

Status: **source checkpoint — pending local CodeX build + Golden Deer preflight**

Build kit:

`CTB-CreatureBridge-EngineBuild-v0.7.3-alpha.zip`

SHA-256:

`2bf03e3ab13cba46171f5c1bf81551531f31354edabf4b6f87a0a21d91105d1d`

Source patch SHA-256:

`d51d10dfc5b287f465fba288daa752a8bd19af891bbec21c465d628289d7336b`

## Why this checkpoint exists

v0.7.2 successfully reconstructed exact binary `CLIP_SETS_FILE` and `TASK_LOCO_FILE` entries, but the generic reflection flattener used most of its bounded output on DataBag class/schema bookkeeping.

The important values were visible structurally but not decoded deeply enough:

- high-signal `CLIP_SETS_FILE` entries resolve to `fwClipSet` objects;
- TASK_LOCO deer entries resolve `MotionTaskDataSetName=deer` (`0x31E50E10`);
- `FilterSetId=creature_mammal`;
- `MotionTypes` arrays are present;
- `Loco__MotionReference[]` arrays are present;
- one deer loco record has `FallbackName` pointing at the other;
- `MovementClipSet=0xBB22CDED` remains unresolved.

## v0.7.3 changes

`Rdr2AnimationDiscoveryProbe` now adds a focused semantic DataBag/DataBag2 walker:

- detects `AllValues` and uses the actual schema field name for each child;
- walks the real child `Value` rather than spending the budget on `Class`, `Schema`, `FieldsLookup`, `Objects`, `IndexInfo`, offsets and unknown bookkeeping;
- recursively follows arrays/objects with bounded depth/node/value limits;
- preserves CodeX hash wrappers as resolved string plus hash/hex/decimal evidence;
- stores `SemanticScalars` per movement entry context;
- adds `SemanticHighSignal` and `ExactMovementClipSetSemanticHit` flags;
- emits `[RDR-ANIM] movement-entry-semantic ...` lines;
- summary adds `semanticHighSignal` and `movementSemanticExact`;
- stale diagnostic label is updated from v0.7.0 to v0.7.3.

## Validation target

The next real run should show the actual children of the `fwClipSet`, `MotionTypes`, and `Loco__MotionReference` objects rather than mostly schema metadata.

Capture especially:

```text
[RDR-ANIM] movement-entry-semantic ...
[RDR-ANIM] Movement entry context result: ...
[RDR-ANIM] Summary: ...
```

Useful evidence would include a deterministic chain such as:

```text
DEER / DEER_ON_FOOT
-> animal TASK_LOCO record
-> motion reference / motion type
-> fwClipSet or dictionary reference
-> genuine deer locomotion YCD
```

The production RSC7 YCD bake remains intentionally blocked until that chain is proven.