# v0.7.33-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input from v0.7.32

```text
rotationRows=150
seedBones=150
anchors=46
vectors=4
permutations=4
bestAnchors=1/46
ReadyForRsc7Bake=NO
```

The simple MappingBlock permutation hypothesis is rejected.

## v0.7.33 action

- enumerates RDR2 YFT resources;
- applies a raw 16-bit prefilter using distinctive alternate animation IDs;
- always includes deer/buck/doe/mammal/animal/meta-base priority paths;
- loads candidate PiecePack skeletons without dependency expansion;
- compares every candidate RSC8 BonesMap to the complete 150-entry canonical body rotation namespace;
- separately counts coverage of the 104 alternate IDs;
- ranks the best 100 real skeleton candidates;
- writes `.rsc8-animation-rig-skeleton-census.json`;
- does not alter `ReadyForRsc7Bake`;
- writes no production RSC7 YCD.

Decisive diagnostics:
```text
[RDR-ANIM] RSC8 animation-rig skeleton census:
[RDR-ANIM] RSC8 animation-rig census result:
[RDR-ANIM] rig-candidate ...
[RDR-ANIM] RSC8 ANIMATION RIG CENSUS REPORT:
```

High-value result:
```text
best=150/150
alt=104
perfect>=1
```

Build ZIP SHA-256: `2ec96cc533132845de401ce68a95f046ae2569296975c31246151380030bc65f`
Patch SHA-256: `d5f190253f73a2e63c179a41cf3bfead2b6b74bfbdb4d96fb928ad3ad3aaccca`

Validation:
- generated directly from full v0.7.32 baseline;
- exactly 6 changed/added files;
- `git diff --check` passed;
- `git apply --check` passed on pristine v0.7.32;
- applied files matched staged v0.7.33 byte-for-byte;
- C# lexical/delimiter validation passed;
- ZIP integrity passed;
- local CodeX/.NET compile remains pending.