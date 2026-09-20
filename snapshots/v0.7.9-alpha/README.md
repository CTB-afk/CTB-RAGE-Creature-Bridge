# CTB Creature Bridge v0.7.9-alpha

Status: **SOURCE CHECKPOINT — pending local CodeX compile + Golden Deer preflight validation**

Build kit SHA-256:

`6776f6d4b62280d5c35965dde73042316abf6e4dd205502a90388e7bcb91d6c5`

Source patch SHA-256:

`25040bc709d4c9813e21cb893859a545f62d686f734593c896f0670820494b61`

## Why this checkpoint exists

The real v0.7.8 run proved seven exact downstream edges from the DEER motion-task record into `CLIP_SETS_FILE`. It also exposed an omission: the all-DataFile raw scan did not include the Ped `MovementClipSet=0xBB22CDED` collision hash.

## v0.7.9 changes

- add the parsed Ped MovementClipSet collision hash to the global raw scan;
- add the Ped ClipDictionary collision hash as a secondary raw diagnostic anchor;
- index `CLIP_SETS_FILE` by exact fwClipSet key hash;
- follow exact motion-task/Ped clip-set keys to `DictionaryIds`;
- resolve DictionaryIds to exact streamed/file-hash/name YCDs, including collision-label DictionaryIds;
- persist the complete clip-set -> dictionary -> YCD chains in the animation JSON;
- permit only the exact Ped MovementClipSet branch to set `MovementClipSetAuthoritativeYcd`;
- preserve the existing final bake gate: the authoritative MovementClipSet YCD path must equal `SelectedCandidate.SourcePath`.

## Expected new diagnostics

```text
[RDR-ANIM] raw-reference-token kind=ped-movement-clipset ...
[RDR-ANIM] raw-reference-hit ... token=NbzbDDA_0xBB22CDED ...
[RDR-ANIM] Authoritative clip-set chain probe: ...
[RDR-ANIM] authoritative-clipset-anchor ...
[RDR-ANIM] authoritative-clipset-link ...
[RDR-ANIM] Authoritative clip-set chain result: ...
[RDR-ANIM] Summary: ...
```

No compile/runtime verification is claimed until the owner's local CodeX build and real Golden Deer preflight succeed.
