# v0.7.12-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Why this checkpoint exists

The verified v0.7.11 run found the exact Ped MovementClipSet hash `0xBB22CDED` as a top-level `CLIP_SETS_FILE` key at entry **28062**.

The older authoritative ClipSet resolver was bounded to **28,000** entries. That ceiling caused the v0.7.10/v0.7.11 control probe to report `movementEntry=NO` even though the key actually exists.

## Changes

- raise the authoritative CLIP_SETS entry budget from 28,000 to 40,000;
- record the entry budget in the JSON report;
- deep-expand only the exact Ped MovementClipSet entry with a larger semantic budget;
- persist the movement entry index/key/scalar count;
- preserve the existing exact `fwClipSet -> DictionaryId / Groups.DictId -> YCD` resolver;
- keep the TASK_LOCO -> motions collection graph unchanged;
- keep the final production bake gate unchanged.

Expected key diagnostics:

```text
[RDR-ANIM] Authoritative clip-set chain probe: anchors=..., entryBudget=40,000
[RDR-ANIM] authoritative-movement-clipset-entry entry=28062 ...
[RDR-ANIM] authoritative-clipset-link kind=ped-movement-clipset ... dict=... ycd=... exactYcd=...
[RDR-ANIM] Authoritative clip-set chain result: ... movementEntry=YES, movementYcd=...
[RDR-ANIM] Authoritative loco collection result: ...
[RDR-ANIM] Summary: ...
```

Build kit SHA-256:

`4801addcc2e087315a02113278a5a8617588519e4cbf67eeeae4b3ee3a5c0b3e`

Source patch SHA-256:

`285e8aebb207a40dc3d20641353fb9c82cb65116d9316816ab41d6d5da314ca8`

This source checkpoint is not build-verified in the assistant environment because no local CodeX/.NET compiler is available here.
