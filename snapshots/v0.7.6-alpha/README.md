# v0.7.6-alpha — second-order TASK_LOCO graph probe

Status: **SOURCE CHECKPOINT — pending local CodeX build + Golden Deer preflight**

Build kit: `CTB-CreatureBridge-EngineBuild-v0.7.6-alpha.zip`

SHA-256:

`f4b0ecde3c9c8087a2977cb6e3e42cd57d62d6da6f46fa805af2f76415c6d204`

Source patch SHA-256:

`54db67f9092eb92dd479a92a577df9f9acb2dc7fce36321bba5f06058aba4f8c`

## Why this exists

The real v0.7.5 run confirmed six local selector reappearances in the authoritative deer TASK_LOCO record, but all 754 MOTION_SETS entries and 78 target-deer CLIP_SETS entries produced zero exact first-order semantic hits. That disproves the tested direct external-reference interpretation for the first-order hashes.

## v0.7.6 changes

- follow exact local TASK_LOCO selector branches one level deeper;
- harvest descendant `Key` hashes as `task-loco-selector-child-key` diagnostic seeds;
- harvest TASK_LOCO motion-type/gait keys separately as `task-loco-motion-type-key` diagnostics;
- test derived hashes against MOTION_SETS and CLIP_SETS top-level keys;
- search all MOTION_SETS semantic values for derived hashes;
- search target-deer CLIP_SETS semantic values for derived hashes;
- rank MOTION_SETS entries by deer/mammal/creature/gait signals and exact CLIP_SETS key intersections;
- persist derived seeds and motion profiles in the animation JSON report;
- emit new diagnostics:
  - `movement-xref-derived`
  - `movement-xref-derived-top`
  - `movement-xref-derived-semantic-hit`
  - `movement-xref-motion-profile`
- extend the xref result with `derivedSeeds`, `derivedTopMotion`, `derivedTopClip`, `derivedMotionHits`, `derivedClipHits`, and `motionProfiles`.

## Safety rule

All second-order results in v0.7.6 are **diagnostic-only**. They do not open `ReadyForRsc7Bake`, even if they produce a YCD-looking relation. A later checkpoint must first prove what the derived keys mean and establish a deterministic authoritative chain.

## Next test

Build locally against the owner's CodeX tree and run the same Golden Deer preflight. Capture especially:

```text
[RDR-ANIM] movement-xref-derived ...
[RDR-ANIM] movement-xref-derived-top ...
[RDR-ANIM] movement-xref-derived-semantic-hit ...
[RDR-ANIM] movement-xref-motion-profile ...
[RDR-ANIM] Movement reference xref result: ...
[RDR-ANIM] Summary: ...
```

Decision rule:

- if derived exact intersections appear, inspect the exact field/entry semantics before promoting any edge;
- if all derived intersections remain zero, stop hash matching and decode the collection/selector relationship itself.