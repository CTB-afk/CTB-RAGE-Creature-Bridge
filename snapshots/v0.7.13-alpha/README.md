# v0.7.13-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input

v0.7.12 proved:

```text
MovementClipSet=0xBB22CDED
  -> CLIP_SETS entry 28062 exact=YES
  -> DictionaryId=0x322DBB3B
  -> physical YCD lookup by stream/file hash/name = no match
```

and:

```text
movementEntry=YES
movementYcd=NO
readyForRsc7Bake=NO
```

## v0.7.13 change

The new resolver tests whether `0x322DBB3B` is the logical clip-dictionary identity stored **inside** a streamed YCD rather than the physical YCD filename/hash.

It:

- enumerates up to 12,000 YCD entries with a 2 GiB raw-byte budget;
- raw-scans YCD bytes for the dictionary hash before deserializing;
- loads only raw-hit YCDs;
- compares internal `Clips.Name`, reflected `NameHash`, `DictionaryHash`, and `Hash` identities;
- records every exact logical-dictionary match;
- refuses authoritative promotion when the scan is truncated or more than one exact match exists;
- hydrates a unique authoritative movement YCD's clips, embedded animation dictionaries and YAD imports into ranking;
- keeps the existing `SelectedCandidate.SourcePath == authoritative movement YCD` bake rule.

Expected diagnostics:

```text
[RDR-ANIM] Logical YCD dictionary scan:
[RDR-ANIM] logical-ycd-dictionary-match ...
[RDR-ANIM] Logical YCD dictionary result:
[RDR-ANIM] authoritative-movement-ycd-hydrate ...
[RDR-ANIM] Authoritative movement YCD hydration result:
[RDR-ANIM] authoritative-clipset-link kind=ped-movement-clipset ...
[RDR-ANIM] Summary:
```

Build kit SHA-256:

`3e522fe47b5e0d5e8a9fb0f55875d39145a95f2dcc81dc67af4b180b0214e534`

Source patch SHA-256:

`0eec9b66d16df4a7fbaf95144d42ecf675a6ecc21478fe3c1dc9391ea201c265`

No local .NET/CodeX compiler is available in the assistant environment, so this is a source checkpoint only until the owner's local build/preflight runs.
