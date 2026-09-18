# v0.7.23-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input from v0.7.22

Both resource-level gait dictionary identity scans completed with zero matches:

```text
targets=5
YCD=1,314/1,314, matches=0
YAD=12,996/12,996, matches=0
truncated=NO
errors=0
```

The authoritative metadata chain remains exact, including:

```text
trot:
  primary DictionaryId 0x78B09332 = creatures_mammal@deer@normal@trot_slow
  fallback DictionaryId 0x24F29F3A = creatures_mammal@deer@normal@trot

canter:
  primary DictionaryId 0x1829EA97 = creatures_mammal@deer@normal@canter_slow
  fallback DictionaryId 0xF36640B6 = creatures_mammal@deer@normal@canter
```

## v0.7.23 route

Move one semantic level deeper to individual RSC8 clip entries.

The new probe:

1. gathers unresolved authoritative gait DictionaryIds;
2. scans all YCDs in the complete `clip_creatures_mammal` family;
3. inspects every loaded `Rsc8Clip`;
4. exact-compares `clip.DictHash` against the authoritative gait DictionaryIds;
5. derives exact expected motion hashes from the normal-deer `motions.ymt` graph;
6. exact-compares `clip.NameHash` against those motion hashes (notably trot/canter/idle);
7. records clip type, physical YCD path and referenced animation hashes;
8. hydrates matching YCD embedded/imported animation dictionaries;
9. persists structured clip-entry evidence;
10. does not change `ReadyForRsc7Bake`.

Expected diagnostics:

```text
[RDR-ANIM] Authoritative gait clip-entry probe:
[RDR-ANIM] authoritative-gait-clip-entry-target
[RDR-ANIM] authoritative-gait-clip-entry-match
[RDR-ANIM] authoritative-gait-clip-entry-ycd
[RDR-ANIM] Authoritative gait clip-entry result:
[RDR-ANIM] Summary:
```

Build kit SHA-256:

`6a551eac1aecfe8504590dcca5632875533ad45e5c6b7a689d36c4539d41a4c5`

Source patch SHA-256:

`ea11e0dcf4eeea0c0a0996c05b365de1be981c3e53f31c6efb6c4b3f89ca11cd`

Source validation in the assistant environment:

- C# Pygments lexer errors: 0
- braces/parens balanced
- patch dry-run against pristine v0.7.22 source: successful
- ZIP integrity test: successful
- local .NET/CodeX compiler unavailable, so build verification remains pending.
