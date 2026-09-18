# v0.7.29-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

Verified v0.7.28 input:
```text
animations=7/7
tracks=699
zero=23
directTagTracks=256
unresolvedTracks=420
directTagIds=47
unresolvedIds=104
indexCandidates=0
trackMapAuthoritative=NO
readyForRsc7Bake=NO
errors=0
```

## v0.7.29 action

- preserves the v0.7.28 production block;
- aggregates each unresolved BoneId by occurrence count;
- records TypeId frequency per unresolved BoneId;
- records TrackId frequency per unresolved BoneId;
- records which canonical animation references use each unresolved BoneId;
- emits per-animation unresolved-set signatures;
- detects exact identical unresolved-ID sets across q2/q3/q5 streams;
- emits contiguous numeric BoneId clusters/ranges;
- does not treat BoneId values as source indices or tags without independent evidence;
- writes no production RSC7 YCD.

Expected new log lines:
```text
[RDR-ANIM] rsc7-trackmap-unresolved-semantics:
[RDR-ANIM] rsc7-trackmap-unresolved-clusters:
[RDR-ANIM] rsc7-trackmap-identical-unresolved-sets:
```

Build kit SHA-256:
`9090ac7838e0709cc3a6a50077a404fd6fad83bab39e6b5d687a25f0b64eb6c8`

Source patch SHA-256:
`f10796945d72869dfcdd1ffbf0791e9091b12947f8cadd5389003673acb40398`

Static validation:
- patch generated from full v0.7.28 baseline;
- `git apply --check` passed;
- applied source tree matched the staged v0.7.29 tree;
- C# lexer errors: 0;
- ZIP integrity test passed;
- local CodeX compile/preflight remains pending.