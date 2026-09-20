# v0.7.24-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input from v0.7.23

The owner's real v0.7.23 run completed with `WEIGHT PREFLIGHT SUCCESS` and preserved the established Golden Deer invariants:

- RDR-FULL 311 -> 311 bones
- SourceIndex -> ExportedIndex 1:1
- semanticCollapse = 0
- assembled deer = 4 source LODs / 7 models / 9 meshes / 9,052 vertices
- decoder smoke = 48/48 finite
- `ReadyForRsc7Bake=false`

The v0.7.23 clip-entry hypothesis was rejected by a complete family scan:

```text
targets=5
YCD family=1,314/1,314
clipsScanned=4,895
dictMatches=0
motionMatches=0
loadedYcds=0
animationsAdded=0
truncated=NO
errors=0
```

## Why v0.7.24 changes scope

A previous complete raw YCD scan covered 36,296 files / 6,750,367,808 bytes and found three raw occurrences of the idle gait hash `0x322DBB3B`, but that older resolver checked only top-level/internal YCD dictionary identity.

v0.7.23 checked individual clip identity, but only inside `clip_creatures_mammal`.

v0.7.24 combines both pieces of evidence.

## v0.7.24 route

The new probe:

1. gathers all five unresolved authoritative gait DictionaryIds;
2. enumerates all streamed RDR2 YCDs (40,000-entry / 8 GiB safety budget);
3. raw-scans each YCD for all target hashes in little- and big-endian byte order;
4. loads only YCDs containing at least one raw target hit;
5. inspects every loaded individual `Rsc8Clip`;
6. exact-compares `clip.DictHash` to the gait DictionaryIds;
7. compares `clip.NameHash` to the exact normal-deer gait motion hashes;
8. records raw-hit YCD paths, observed clip dictionary/name hashes and exact matches;
9. hydrates only YCDs containing an exact clip-dictionary match;
10. leaves `ReadyForRsc7Bake` unchanged.

Expected diagnostics:

```text
[RDR-ANIM] Global authoritative gait clip-entry probe:
[RDR-ANIM] global-gait-clip-entry-target
[RDR-ANIM] global-gait-clip-entry-rawhit
[RDR-ANIM] global-gait-clip-entry-match
[RDR-ANIM] global-gait-clip-entry-ycd
[RDR-ANIM] Global authoritative gait clip-entry result:
[RDR-ANIM] Summary:
```

## Artifacts

Build kit SHA-256:

`0c56421337700c43d26a61ee6855cf2c11b26792f17833b4b7f656d04df38aa1`

Source patch SHA-256:

`7baeba4c8fb09d2e4c569992180d411716e5a76eb89d9b6b77005e81958316f9`

## Source validation in assistant environment

- the canonical v0.7.23 full build kit was materialized directly from the project Library;
- the regenerated v0.7.24 patch passes `git apply --check` directly against that real v0.7.23 source;
- applying the patch produces byte-for-byte identical changed files to the staged v0.7.24 source;
- C# lexer errors: 0;
- braces / parentheses / brackets balanced;
- final ZIP integrity test: successful;
- local CodeX/.NET compiler is unavailable here, so compile/preflight verification remains pending.

Production `ReadyForRsc7Bake` remains blocked.
