# v0.7.16-alpha source checkpoint

Status: **PENDING LOCAL CODEX BUILD + GOLDEN DEER PREFLIGHT**

## Verified input

v0.7.15 completed the YCD identity test for `0x322DBB3B`:

```text
familyLoaded=1,314 / 1,314
familyExactMatches=0
globalScanned=36,296 / 36,296
globalBytes=6,750,367,808
rawHits=3
loadedRawHits=3
internalExactMatches=0
truncated=NO
errors=0
```

The `0x322DBB3B -> top-level/physical YCD dictionary` hypothesis is therefore retired.

## v0.7.16 route

Follow the stronger exact motion-set chain:

```text
DEER TASK_LOCO
-> normal collection 0xC780FE33
-> motions.ymt entry 1277
-> MotionSet 0x97F5DD77
-> MOTION_SETS entry 440
-> DictionaryIds[]
-> streamed YAD
-> RSC8 animation dictionaries
```

v0.7.16:

- runs after the verified TASK_LOCO -> motions collection graph;
- processes exact MOTION_SETS key links, prioritizing normal deer collection `0xC780FE33`;
- deep-expands the exact MOTION_SETS entry;
- extracts `DictionaryIds[]` and `FallbackId`;
- resolves each dictionary hash to streamed YAD and, diagnostically, YCD;
- loads exact YADs and records their internal dictionary name and animation count;
- injects exact YAD animations into the existing ranking graph as `authoritative-motion-set-yad`;
- logs up to 16 animation names per newly loaded YAD;
- does **not** change `ReadyForRsc7Bake` in this checkpoint.

Expected diagnostics:

```text
[RDR-ANIM] Authoritative motion-set probe:
[RDR-ANIM] authoritative-motion-set-entry ... motionSet=0x97F5DD77 entry=440 ...
[RDR-ANIM] authoritative-motion-dictionary ...
[RDR-ANIM] authoritative-motion-yad ...
[RDR-ANIM] authoritative-motion-yad-animation ...
[RDR-ANIM] Authoritative motion-set result:
[RDR-ANIM] Summary:
```

Build kit SHA-256:

`27947888640da2d84cca32fb8882a6d86b8c415d9175de3e050ee40104bea25a`

Source patch SHA-256:

`5d3b9d16721ff41fa5a0518fbb990f732b59b2f81e22f274fe8959174a051ca1`

Source validation in the assistant environment:

- C# Pygments lexer errors: 0
- delimiter stack: balanced
- patch dry-run against v0.7.15 source: successful
- ZIP integrity test: successful
- local .NET compiler: unavailable, so build verification remains pending.
