# v0.7.20-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input from v0.7.19

The MotionSet DictionaryId metadata xref completed with:

```text
targets=3
candidateFiles=483
files=482
bytes=134,298,561
rawHits=3
downstreamRaw=0
semanticHits=3
downstreamSemantic=0
truncated=NO
errors=0
```

The only references are the source `MOTION_SETS_FILE DictionaryIds[0]` fields themselves.

## v0.7.20 route

Follow the exact per-motion ClipSet fields from the verified normal-deer collection instead of assigning another meaning to MotionSet DictionaryIds.

High-signal anchors already present in v0.7.19 evidence:

```text
trot:
  Motion=trot
  MotionSet=0x97F5DD77
  ClipSet=0x1244E7BC
  CLIP_SETS entry=2805 exact=YES

canter:
  Motion=canter
  MotionSet=0x97F5DD77
  ClipSet=0x2257611B
  CLIP_SETS entry=5229 exact=YES
```

v0.7.20:

- processes the exact normal-deer collection `0xC780FE33 / normal`;
- gathers Item/Base/Variant ClipSet references;
- groups them by exact ClipSet hash;
- requires an exact `CLIP_SETS_FILE` key link;
- deep-expands the exact fwClipSet entry;
- extracts `DictionaryIds[]`, `Groups[].DictId`, and `FallbackId`;
- resolves exact YCD by stream hash, file hash, or exact physical name;
- hydrates exact gait-linked YCD clip/animation graphs into ranking;
- persists source motion labels, gait labels, dictionaries, YCDs and semantic context;
- does **not** change `ReadyForRsc7Bake` yet.

Expected diagnostics:

```text
[RDR-ANIM] Authoritative gait clip-set probe:
[RDR-ANIM] authoritative-gait-clipset
[RDR-ANIM] authoritative-gait-clipset-link
[RDR-ANIM] authoritative-gait-ycd
[RDR-ANIM] Authoritative gait clip-set result:
[RDR-ANIM] Summary:
```

Build kit SHA-256:

`00c5f290253094c6a2c20c956f6b9eeb953c3cbbd7c169359c8ca3436c26a310`

Source patch SHA-256:

`8c0004977082dfe0b3b0429f3aa5f12b994c17eb70fda05cf8934281d1bb1039`

Source validation in the assistant environment:

- C# Pygments lexer errors: 0
- delimiter stack: balanced
- patch dry-run against pristine v0.7.19 source: successful
- ZIP integrity test: successful
- local .NET/CodeX compiler unavailable, so build verification remains pending.
