# v0.7.32-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input from v0.7.31

```text
rotation namespace = 150 unique IDs
seed BonesMap       = 150 entries
intersection        = 46
rotation-only       = 104
seed-only           = 104
direct mapping-structure ID hits = 0/104
```

## v0.7.32 action

- deep-inventories the concrete seed `Rsc8SkeletonMappingBlock` item;
- dumps scalar structure for all 211 seed `Rsc8SkeletonBoneTag` entries;
- captures integral primitive arrays/vectors found under MappingBlock/BoneTags;
- searches all complete 150-entry permutation windows with values in `0..149`;
- tests both interpretations:
  - rotation-slot -> seed-index;
  - seed-index -> rotation-slot;
- scores each candidate against the 46 shared rotation/native-tag anchors;
- writes `.rsc8-mapping-structure-probe.json`;
- does not alter `ReadyForRsc7Bake`;
- writes no production RSC7 YCD.

Decisive diagnostics:
```text
[RDR-ANIM] RSC8 mapping structure probe:
[RDR-ANIM] mapping-permutation-best:
[RDR-ANIM] RSC8 MAPPING STRUCTURE REPORT:
```

A candidate with `bestAnchors=46/46` would be high-value structural evidence but still remains proof-only until independently confirmed.

Build ZIP SHA-256:
`2daedc5a597016f0dcd236ff95fb0e82f70ab324baa725574bfdf8ef6bb693f7`

Patch SHA-256:
`fda7a47bb43303b26201e364679833fc230eff30570e818d71a216520bff10d6`

Validation:
- generated directly from full v0.7.31 baseline;
- 6 changed/added files only;
- `git diff --check` passed;
- `git apply --check` passed on pristine v0.7.31;
- applied files matched staged v0.7.32 byte-for-byte;
- C# lexical delimiter validation passed;
- ZIP integrity passed;
- local CodeX/.NET compile remains pending.