# v0.7.31-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input from v0.7.30

The original seed `Rsc8Skeleton.BonesMap` has 150 entries, every key equals its native bone tag, and it resolves 0/104 previously unresolved animation IDs.

## v0.7.31 action

- isolates the complete body rotation namespace using `TypeId=1 / TrackId=1`;
- records all 150 unique rotation IDs;
- compares that namespace as a set against all 150 native seed BonesMap keys;
- reports intersection / rotation-only / seed-only cardinalities;
- deep-inspects seed + composite `MappingBlock` and `BoneTags` roots;
- reflection includes public and non-public fields/properties;
- scans integral scalar values and raw byte arrays for all 104 unresolved IDs;
- writes `.rsc8-mapping-namespace-probe.json`;
- does not promote positional/value heuristics;
- does not change `ReadyForRsc7Bake`;
- writes no production RSC7 YCD.

Expected decisive diagnostics:
```text
[RDR-ANIM] RSC8 mapping namespace probe:
[RDR-ANIM] ROTATION NAMESPACE BIJECTION CANDIDATE:
[RDR-ANIM] RSC8 MAPPING NAMESPACE REPORT:
```

Expected set result from the current evidence is approximately:
```text
rotationIds=150
seedMap=150
intersect=46
rotationOnly=104
seedOnly=104
```

Build ZIP SHA-256: `07dd6742fe6a3dfe8224ca449e888f80e608d70fe4c09b252d52fa32cb580376`
Patch SHA-256: `019d1d40a2da6b0c5e9789d1684ee1fb41609cacce7c54d831e0e5bd1d0c9ef1`

Validation:
- 6 changed/added files only;
- generated directly from full v0.7.30 baseline;
- `git diff --check` passed;
- `git apply --check` passed;
- applied source matched staged v0.7.31 byte-for-byte;
- C# delimiter/lexer validation passed;
- ZIP integrity passed;
- local CodeX/.NET compile remains pending.