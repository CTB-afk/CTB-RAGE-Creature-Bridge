# CTB Creature Bridge v0.7.5-alpha — Nested Semantic Movement Reference Resolver

Status: **SOURCE CHECKPOINT / PENDING LOCAL VALIDATION**

Built from the real v0.7.4 result where the Golden Deer preflight succeeded overall but the top-level movement-reference cross-link hypothesis failed cleanly:

```text
seeds=24
motionKeys=754
clipKeys=11,991
links=0
authoritativeYcd=NO
ycdMatches=0
errors=0
```

## Why v0.7.5 exists

v0.7.4 proved that exact deer `Loco__MotionReference` collection / selector hashes are **not** direct top-level keys in `MOTION_SETS_FILE` or `CLIP_SETS_FILE`.

The v0.7.5 resolver therefore moves one layer deeper instead of guessing another hash relationship.

## Changes

- preserve the v0.7.4 top-level-key test as a permanent measured hypothesis;
- resolve verified motion-selector hashes back inside the same TASK_LOCO semantic graph and report `movement-xref-local-selector` hits;
- add the exact Ped `MovementClipSet=0xBB22CDED` as a semantic target without treating it as a physical YCD/file hash;
- scan semantic child values of all 754 MOTION_SETS entries for the exact verified reference hashes;
- record exact semantic field paths through `movement-xref-semantic-hit`;
- when a matched motion entry contains an exact CLIP_SETS top-level hash, follow that edge into the matching `fwClipSet`;
- correlate resolved target-deer clip-set dictionary names against the already discovered real target-deer locomotion YCD paths;
- if the stronger motion-set route still has no authoritative YCD, scan only target-deer CLIP_SETS entries for exact semantic seed/hash hits;
- persist semantic-hit evidence and scan counts in the animation JSON report;
- keep `ReadyForRsc7Bake` closed unless the metadata route resolves to `SelectedCandidate.SourcePath` exactly.

## Expected diagnostics

```text
[RDR-ANIM] movement-xref-local-selector ...
[RDR-ANIM] movement-xref-semantic-hit ...
[RDR-ANIM] movement-xref-link ...
[RDR-ANIM] Movement reference xref result: ...
[RDR-ANIM] Summary: ...
```

The xref result now includes:

```text
semanticTargets=...
localSelectorHits=...
motionScanned=...
motionSemanticHits=...
clipScanned=...
clipSemanticHits=...
authoritativeYcd=YES|NO
```

## Build artifacts

Build kit:

`CTB-CreatureBridge-EngineBuild-v0.7.5-alpha.zip`

SHA-256:

`7cd32478942537f968a3ae1f2a30456a454a302332c5569bc62b42853ed375b6`

Source patch:

`CTB-CreatureBridge-v0.7.5.patch`

SHA-256:

`ff2396a96e935a15b3149c1a731625c8f11bd2763edf854870e86ad653b6c363`

The full binary build kit and source patch are also preserved in the project Library.

## Verification rule

Do not call v0.7.5 build/preflight verified until it is compiled against the owner's real local CodeX tree and the Golden Deer preflight output is captured.
