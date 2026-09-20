# v0.7.28-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input from v0.7.27

v0.7.27 completed with `WEIGHT PREFLIGHT SUCCESS`, preserved the 311-bone 1:1 RDR-FULL skeleton, proved the authoritative normal-deer mega mapping, and wrote the deterministic 5-mapping / 10-reference / 7-animation bake-input manifest.

However, canonical body streams still report unresolved direct skeleton tags (including 47 matched / 104 missing on q2/q3 body streams).

## v0.7.28 action

- adds a deterministic `rsc7-trackmap-preflight.json`;
- processes the 7 unique canonical animations from the verified gait mega resource;
- records every RSC8 track's BoneId, TypeId and TrackId;
- treats only `BoneId == sourceSkeleton.Tag` as authoritative;
- records `BoneId == SourceIndex` only as a diagnostic candidate, never as an automatic mapping;
- records zero/special BoneId tracks separately;
- any unresolved non-zero BoneId keeps `ReadyForRsc7Bake=false`;
- keeps the authoritative source/bake-input manifest available even when the stricter production gate is closed;
- writes no production RSC7 YCD.

Expected diagnostics:
```text
[RDR-ANIM] RSC7 track-map preflight:
[RDR-ANIM] rsc7-trackmap-unresolved-sample:
[RDR-ANIM] RSC7 TRACK MAP REPORT:
[RDR-ANIM] AUTHORITATIVE GAIT SOURCE PROVEN, BUT TRACK MAP IS INCOMPLETE:
[RDR-ANIM] RSC7 BAKE INPUT MANIFEST READY:
[RDR-ANIM] Summary: ... trackMap=YES, trackMapAuthoritative=..., trackMapUnresolvedIds=..., readyForRsc7Bake=...
```

New output:
`CTB-deer-weight-preflight.candidate.rdrfull.rsc7-trackmap-preflight.json`

Build kit SHA-256:
`789b30877cd3a591df5bd7ca6074ca7655ef1662a7b6e5f102d11e6ae726fa6c`

Source patch SHA-256:
`1464440bd5e58786e1657ebd9af66d572f2cee0554b06e0f0e6516af666a1ecc`

## Static validation

- generated directly from the full v0.7.27 kit;
- `git apply --check` passed on a pristine v0.7.27 copy;
- applied changed files match staged v0.7.28 byte-for-byte;
- C# lexer errors: 0;
- braces / parentheses / brackets balanced;
- ZIP integrity test passed;
- local CodeX/.NET compile remains pending.