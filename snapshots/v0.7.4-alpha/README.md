# v0.7.4-alpha source checkpoint

Status: **PENDING local CodeX compile + Golden Deer preflight validation**

Built from the real v0.7.3 result recorded in `docs/checkpoints/V0.7.3_PREFLIGHT_RESULT.md`.

## Purpose

v0.7.3 proved that the authoritative deer `TASK_LOCO_FILE` entry exposes real `Loco__MotionReference[]` records, including exact `CollectionIdentifier` hashes and paired reference/selector hashes. It also proved semantic decoding of real `fwClipSet` entries.

v0.7.4 converts those values into graph edges instead of continuing to guess `MovementClipSet=0xBB22CDED` as a physical YCD/file hash.

## New resolver

The checkpoint adds an exact movement-reference cross-link pass:

1. Extract reference seeds only from verified deer `TASK_LOCO_FILE` semantic contexts.
2. Seeds are restricted to `Loco__MotionReference` fields:
   - `CollectionIdentifier.Hash`
   - paired `OdAJOFA_0xE532732B.Hash` reference/selector values.
3. Build top-level DataBag key indexes for:
   - `MOTION_SETS_FILE`
   - `CLIP_SETS_FILE`
4. Match TASK_LOCO seed hashes exactly against those metadata keys.
5. When a seed resolves to a motion-set entry, semantic-decode that exact entry.
6. Intersect exact hash values in the resolved motion-set semantics with top-level `CLIP_SETS_FILE` keys.
7. Semantic-decode the matching clip-set entry.
8. Correlate its dictionary name to the already discovered real target-deer locomotion YCD set.

## Bake gate change

The existing ClipDictionaryName and MovementClipSet authority paths remain intact.

A third authority path is added for the verified motion-task/loco graph. It can satisfy `ReadyForRsc7Bake` only when:

```text
LocomotionCandidateReady = true
AND
TASK_LOCO reference chain is deterministic
AND
resolved YCD path == SelectedCandidate.SourcePath
```

If any part is missing, `ReadyForRsc7Bake` remains `false`.

## New report fields

- `MovementReferenceSeedCount`
- `MovementReferenceMotionSetIndexKeys`
- `MovementReferenceClipSetIndexKeys`
- `MovementReferenceCrossLinkErrors`
- `MovementReferenceAuthoritativeYcd`
- `MovementReferenceSeeds`
- `MovementReferenceCrossLinks`
- `MovementReferenceAuthoritativeYcdMatches`

## Expected diagnostics

```text
[RDR-ANIM] Movement reference xref: ...
[RDR-ANIM] movement-xref-seed ...
[RDR-ANIM] movement-xref-index ...
[RDR-ANIM] movement-xref-link ...
[RDR-ANIM] Movement reference xref result: ...
[RDR-ANIM] Summary: ...
```

## Build kit

`CTB-CreatureBridge-EngineBuild-v0.7.4-alpha.zip`

SHA-256:

`34c26b3993ad4d207e090f83b1920ccbc9f5fcabbbaf98e5019811ff0fc464ec`

Source patch:

`CTB-CreatureBridge-v0.7.4.patch`

SHA-256:

`40d12b8bd0775a6fd0d8effb30ce74f220de2f137e477dd169e041adfe59f501`

## Verification status

The package has been source-reviewed and its C# delimiter/lexer structure was checked in the working environment, but **it has not been compiled against the owner's local CodeX tree yet**. Do not promote it to build/preflight verified until the real local run succeeds.

## Exit condition

Best case:

```text
Movement reference xref result: ... authoritativeYcd=YES ...
...
readyForRsc7Bake=YES
```

Only accept that result when the logged chain shows exact TASK_LOCO -> motion-set -> clip-set -> selected YCD correspondence. Otherwise record the unresolved hop and keep the bake gate closed.