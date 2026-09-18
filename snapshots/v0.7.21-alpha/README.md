# v0.7.21-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input from v0.7.20

The authoritative normal-deer per-motion ClipSet probe produced:

```text
refs=32
uniqueClipSets=11
exactEntries=11
dictionaries=11
exactYcdLinks=8
loadedYcds=8
animationsAdded=16
errors=0
```

The two high-signal locomotion gaits are exact at the metadata level but their primary dictionary names do not resolve directly to physical YCDs:

```text
trot:
  ClipSet=0x1244E7BC
  entry=2805
  DictionaryId=creatures_mammal@deer@normal@trot_slow
  FallbackId=0x0978B445
  primaryYcd=NO

canter:
  ClipSet=0x2257611B
  entry=5229
  DictionaryId=creatures_mammal@deer@normal@canter_slow
  FallbackId=0xCBC5944A
  primaryYcd=NO
```

## v0.7.21 route

Follow the explicit `fwClipSet.FallbackId` chain.

The new diagnostic:

1. activates only when a primary gait DictionaryId does not resolve and the fwClipSet has `FallbackId`;
2. resolves the fallback hash as an exact `CLIP_SETS_FILE` key;
3. deep-expands the fallback fwClipSet;
4. extracts `DictionaryIds[]`, `Groups[].DictId`, and another `FallbackId`;
5. recursively follows up to 4 fallback hops with cycle protection;
6. resolves exact fallback YCDs by stream hash, file hash, or physical name;
7. hydrates exact fallback YCD animation graphs;
8. persists structured fallback links and counters;
9. never promotes a fallback YCD as proof of the primary gait source;
10. does not change `ReadyForRsc7Bake`.

Expected diagnostics:

```text
[RDR-ANIM] authoritative-gait-fallback
[RDR-ANIM] authoritative-gait-fallback-link
[RDR-ANIM] authoritative-gait-fallback-ycd
[RDR-ANIM] Authoritative gait clip-set result:
[RDR-ANIM] Summary:
```

Build kit SHA-256:

`68acc1fe660bb728caff01e13c5f6da546e2aa43e7e0f8bc6659968fa27df296`

Source patch SHA-256:

`26a17599cd20cc861caed97d745bbe9a7b9ae55a45dc6f619d224474adc65b49`

Source validation in the assistant environment:

- C# Pygments lexer errors: 0
- delimiter stack balanced
- patch dry-run against pristine v0.7.20 source passed
- ZIP integrity passed
- local .NET/CodeX compiler unavailable, so build verification remains pending.
