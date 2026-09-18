# v0.7.30-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input from v0.7.29

```text
unresolvedIds=104
ranges=17
signatures=5
byteSwap/high-bit matches=0
runtimeGraphHits=0
runtimeNodes=5,964
ReadyForRsc7Bake=NO
```

## v0.7.30 action

- passes the original seed deer `Rsc8Skeleton` (150-bone source skeleton) into animation discovery;
- reads the seed skeleton's native `BonesMap` directly;
- compares all canonical non-zero RSC8 animation BoneIds to exact native BonesMap keys;
- links any native BonesMap hit back to the preserved 311-bone composite through the native bone's exact tag/name;
- records map cardinality, `key == nativeTag` count, hits among the 104 prior unresolved IDs, ambiguous/unlinked links, and remaining IDs;
- writes `.rsc8-seed-bonesmap-probe.json`;
- does **not** consume the result into `ReadyForRsc7Bake` yet;
- writes no production RSC7 YCD.

Expected decisive line:
```text
[RDR-ANIM] RSC8 seed BonesMap probe:
```

Build ZIP SHA-256:
`eaf042e9900f6c1342e4637967508717bc1eb77ad2aa8c6930cbd28fef50a188`

Patch SHA-256:
`90cea2a5375ccffb7864dc465d185039b0bbf75817ca1b1222b6c53063a5c63e`

Validation:
- generated directly from full v0.7.29 baseline;
- 6 changed/added files only;
- `git diff --check` passed;
- `git apply --check` passed on pristine v0.7.29;
- applied files matched staged v0.7.30 byte-for-byte;
- C# lexical delimiter validation passed;
- ZIP integrity passed;
- local CodeX/.NET compile remains pending.