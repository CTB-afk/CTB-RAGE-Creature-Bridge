# CTB Creature Bridge v0.7.2-alpha

Status: **source checkpoint / pending local validation**

Build kit:

`CTB-CreatureBridge-EngineBuild-v0.7.2-alpha.zip`

SHA-256:

`b20af9ed3aa057e40cefaa2c3b856a437c7a7468e1b48027b4b4cc4d9ac2e297`

## Why this checkpoint exists

The real v0.7.1 Golden Deer run proved that CodeX `GetFileDataBag()` can decode the binary movement metadata and surface deer entries in `CLIP_SETS_FILE` and `TASK_LOCO_FILE`, but it only reported matching leaf values. `MovementClipSet=0xBB22CDED` still did not appear as an exact object value.

v0.7.2 follows those exact DataBag hits one level deeper.

## Changes

- Parse the top-level DataBag entry index from each v0.7.1 binary hit path.
- Reopen the exact indexed entry in the decoded DataBag.
- Flatten bounded public scalar sibling values from that entry without the previous hash/name member filter.
- Persist structured `MovementMetadataEntryContexts` in the animation report.
- Mark high-signal contexts containing:
  - `DEER_ON_FOOT`
  - `DeerIdles`
  - `CLIPSET@CREATURES_MAMMAL@DEER...`
  - known target-deer locomotion YCD names.
- Emit `movement-entry-context` and `Movement entry context result` diagnostics.
- Fix versioned build/readme labels for v0.7.2.
- Keep RDR-FULL 311-bone geometry, target-species selection and the RSC8 decoder unchanged.
- Keep production RSC7 YCD bake blocked until the metadata relationship is deterministic.

## Expected validation

Run the standard Golden Deer preflight and capture:

```text
[RDR-ANIM] motion-task-exact ...
[RDR-ANIM] movement-object-hit ...
[RDR-ANIM] movement-entry-context ...
[RDR-ANIM] Movement entry context result: ...
[RDR-ANIM] Summary: ...
```

The useful exit condition for this checkpoint is not merely `highSignal=YES`; the captured sibling context must expose names/hashes/references that can be followed deterministically into the true deer locomotion resource graph.
