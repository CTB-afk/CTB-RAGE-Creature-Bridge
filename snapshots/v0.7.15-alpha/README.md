# v0.7.15-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input

v0.7.14 proved the logical-YCD scan compiles and runs, but the result was bounded:

```text
totalYcd=36,296
scanned=12,000
bytes=1,234,638,784
rawHits=0
exactMatches=0
truncated=YES
```

The exact movement chain remains:

```text
MovementClipSet 0xBB22CDED
  -> CLIP_SETS entry 28062
  -> DictionaryId 0x322DBB3B
  -> physical YCD unresolved
```

## v0.7.15 change

v0.7.15 first performs a semantic scan of the exact YCD stream family used by all seven verified DEER control dictionaries:

```text
clip_creatures_mammal
```

For each family YCD it loads only the clip dictionary and computes/reads its internal identity from:

- `Clips.Name`
- `NameHash`
- `DictionaryHash`
- `Hash`

A unique, complete family match to `0x322DBB3B` can resolve the authoritative physical movement YCD.

If the family scan finds no exact match, the raw YCD scan is expanded to:

```text
entryBudget = 40,000
byteBudget  = 8 GiB
```

which covers the currently observed 36,296 YCD entries. The raw byte matcher now uses `Span.IndexOf` for the LE/BE 4-byte patterns.

Expected diagnostics:

```text
[RDR-ANIM] Logical YCD family scan:
[RDR-ANIM] logical-ycd-family-match
[RDR-ANIM] Logical YCD family result:
[RDR-ANIM] Logical YCD dictionary result:
[RDR-ANIM] authoritative-movement-ycd-hydrate
[RDR-ANIM] Authoritative movement YCD hydration result:
[RDR-ANIM] Summary:
```

Build kit SHA-256:

`5e5e8279e4ac7ee1a549471a3441b92a6e32ba12c51879b6113e5a86a8bf5f97`

Source patch SHA-256:

`84cf24e8d33a3600f179909bd04cc97ffb8716d696de3281bbdf6e969933d160`

No .NET/CodeX compiler is available in the assistant environment, so this remains a source checkpoint until the owner's local build/preflight runs.
