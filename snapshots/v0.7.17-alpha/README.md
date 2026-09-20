# v0.7.17-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input from v0.7.16

Normal deer now reaches an exact motion dictionary ID:

```text
TASK_LOCO normal collection 0xC780FE33
-> MotionSet 0x97F5DD77
-> MOTION_SETS entry 440
-> DictionaryIds[0] = 0x30F6D52C
```

But direct streamed-resource lookup returned:

```text
0x30F6D52C -> YAD exact=NO
0x30F6D52C -> YCD exact=NO
```

Other exact MotionSet DictionaryIds behaved the same way:

- injured `0xD838F35A`
- alternate collection `0x72C1DF54`

## v0.7.17 route

Treat MotionSet DictionaryIds as **logical/internal RSC8 animation-dictionary identities**, not stream-file hashes.

The new resolver:

1. collects unresolved authoritative MotionSet DictionaryIds;
2. enumerates streamed YAD files (budget 50,000);
3. loads each YAD and reads `YadFile.Anims.NameHash`;
4. exact-compares internal dictionary identity to the MotionSet DictionaryIds;
5. records every match and scan coverage;
6. promotes a target only when the scan is complete and exactly one YAD matches;
7. hydrates the unique YAD into animation ranking as `authoritative-motion-set-yad-internal`;
8. logs up to 24 animations from the authoritative YAD;
9. does not change `ReadyForRsc7Bake` yet.

Expected diagnostics:

```text
[RDR-ANIM] Logical motion YAD scan:
[RDR-ANIM] logical-motion-yad-match
[RDR-ANIM] logical-motion-yad-target
[RDR-ANIM] authoritative-motion-yad ... resolution=exact-internal-dictionary-hash
[RDR-ANIM] authoritative-motion-yad-animation
[RDR-ANIM] Logical motion YAD result:
[RDR-ANIM] Authoritative motion-set result:
[RDR-ANIM] Summary:
```

Build kit SHA-256:

`c60748bb94d7c4ac02c9976999febd5e7b6bb5bdf50ab0a8aa69bb151a5846e3`

Source patch SHA-256:

`2aad33d8c751c85e1b8784446aab035627898c7c91a0cb278c0389d6c17bc011`

Source validation in the assistant environment:

- C# lexer errors: 0
- delimiter balance: passed
- patch dry-run against v0.7.16 source: passed
- ZIP integrity: passed
- local .NET/CodeX compiler unavailable, so build verification remains pending.
