# v0.7.25-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

Verified v0.7.24 input: full 36,296-YCD scan, dictMatches=94, motionMatches=2, loadedYcds=2, animationsAdded=24, truncated=NO, errors=0.

All five unresolved normal-deer gait DictionaryIds are real clip DictHash values in `mega_gen@creatures_mammal@deer@normal@2` / file hash `0x3824D005`.

v0.7.25 action:
- deduplicate equivalent base/DLC mega-YCD copies by file hash + internal dictionary identity;
- require one unique resource containing all five gait DictionaryIds;
- select canonical `idle.clip` / `move.clip` entries;
- resolve every canonical clip AnimationHash to hydrated animations from that same resource;
- finite-decode every canonical animation reference;
- set `AuthoritativeGaitMegaAuthoritative=YES` only when the complete proof passes;
- keep `ReadyForRsc7Bake` unchanged.

Expected diagnostics:
```text
[RDR-ANIM] Authoritative gait mega-container probe:
[RDR-ANIM] gait-mega-canonical
[RDR-ANIM] gait-mega-animation
[RDR-ANIM] Authoritative gait mega-container result:
```

Build kit SHA-256:
`2c83dfab76e8b11b158717517ccb6495b857bdb49e2273441200071c55756b27`

Source patch SHA-256:
`ee4f341e72ac9a27d69ed6ecd6deb1ffb15c4723e5179488a38db0c8ec240387`

Static validation: patch generated from full v0.7.24, `git apply --check` passed on a fresh v0.7.24 copy, patched files matched staged v0.7.25 byte-for-byte, delimiter checks passed, ZIP integrity passed. Local CodeX/.NET compile remains pending.