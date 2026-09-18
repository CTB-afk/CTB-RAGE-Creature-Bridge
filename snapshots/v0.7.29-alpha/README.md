# v0.7.29-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

v0.7.28 verified that 104 canonical non-zero RSC8 BoneIds remain unresolved after exact source-tag and SourceIndex tests.

v0.7.29:
- groups unresolved IDs into contiguous ranges and per-signature usage;
- records TypeId / TrackId distributions;
- tests byte-swap/high-bit transforms only as diagnostics;
- passes the actual MetaPed runtime `Rsc8Skeleton` and Piece into animation discovery;
- inventories public members of Rsc8AnimBoneId / Rsc8Anim / Rsc8AnimDictionary / runtime skeleton / runtime piece;
- searches relevant runtime object graphs for the unresolved IDs outside known `anim.BoneIds` arrays;
- writes `.rsc8-boneid-semantic-probe.json`;
- does not promote guessed mappings and does not write a production RSC7 YCD.

Expected diagnostics:
```text
[RDR-ANIM] RSC8 BoneId semantic probe:
[RDR-ANIM] rsc8-boneid-range
[RDR-ANIM] rsc8-boneid-signature
[RDR-ANIM] RSC8 BONEID SEMANTIC REPORT:
```

Build ZIP SHA-256: `7632f8331ef98a1118d37413a5882a3d5e8e6a054ae91f5a6620c7757a4218f4`
Patch SHA-256: `2627c86d293ae8d765d8e759f96a7420c84c7c5393889d7dd0876165cb1accc9`

Static validation:
- clean 6-file patch generated from v0.7.28 baseline;
- `git apply --check` passed;
- applied files matched staged v0.7.29 byte-for-byte;
- C# lexer/delimiter checks passed;
- ZIP integrity passed.