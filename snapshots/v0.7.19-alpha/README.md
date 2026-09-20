# v0.7.19-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input from v0.7.18

The internal YAD dictionary hypothesis is now fully tested and rejected:

```text
targets=3
YAD scanned=12,996 / 12,996
0x30F6D52C matches=0
0xD838F35A matches=0
0x72C1DF54 matches=0
truncated=NO
errors=0
```

The authoritative normal-deer MotionSet edge remains exact:

```text
TASK_LOCO normal
-> collection 0xC780FE33
-> MotionSet 0x97F5DD77
-> MOTION_SETS entry 440
-> DictionaryId 0x30F6D52C
```

## v0.7.19 route

Probe the metadata graph itself instead of assigning another resource-file interpretation.

The new diagnostic:

- collects exact MotionSet DictionaryIds;
- enumerates enabled RDR2 DataFiles;
- raw-scans each file for the target hashes;
- marks the originating MOTION_SETS file as source/self evidence;
- counts exact downstream raw hits in other DataFiles;
- DataBag-decodes only hit files;
- reports exact semantic entry index, entry key and field paths containing each DictionaryId;
- summarizes downstream DataFile types;
- does not change `ReadyForRsc7Bake`.

Expected diagnostics:

```text
[RDR-ANIM] Motion dictionary metadata probe:
[RDR-ANIM] motion-dict-meta-target
[RDR-ANIM] motion-dict-meta-hit
[RDR-ANIM] motion-dict-meta-semantic
[RDR-ANIM] Motion dictionary metadata result:
[RDR-ANIM] Summary:
```

Build kit SHA-256:

`5722da5a4f6ee62cabab246b803564265411d33c302f3e883e6fc1a75b6694bd`

Source patch SHA-256:

`709a39c81a88f2d8008092820df15592f0b879cc7034d76ad84bb176c54308e2`

Source validation in the assistant environment:

- C# Pygments lexer errors: 0
- delimiter stack: balanced
- patch dry-run against v0.7.18 source: successful
- ZIP integrity test: successful
- local .NET/CodeX compiler unavailable, so build verification remains pending.
