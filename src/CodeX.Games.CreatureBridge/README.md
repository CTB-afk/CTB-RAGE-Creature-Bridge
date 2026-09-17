# CodeX.Games.CreatureBridge

CodeX overlay module for **CTB RAGE Creature Bridge**.

This project is the game-format/conversion layer used by the repository's headless EngineHost. It is copied into a local CodeX source tree for build/testing; CodeX itself is not vendored here.

## Implemented areas

- live RDR2/GTA V archive scanning;
- dependency/evidence manifests;
- metadata graph walking;
- RDR2 MetaPed deer assembly;
- game-neutral `SkeletonIR` / skin IR foundation;
- composite skeleton resolution;
- GTA75, Hybrid and preferred RDR-FULL research paths;
- indexed RDR skin semantic extraction;
- GTAV1 vertex-layout normalization;
- skin transfer validation/round-trip diagnostics;
- real GTA YDR candidate construction;
- RDR2 YCD/YAD animation discovery;
- RSC8 channel decode probes;
- locomotion-focused candidate ranking in v0.6.6 source.

## Current preferred architecture

```text
RDR2 RSC8 / MetaPed
 -> assembled creature
 -> CreatureIR
 -> RDR-FULL skeleton + translated skin/geometry
 -> GTA RSC7 resources
 -> FiveM runtime
```

GTA75/Hybrid remain useful comparison/fallback paths, but the high-fidelity target is to preserve the source RDR creature rig and animation semantics where the GTA runtime permits it.

See the repository root `README.md` and `docs/` for the full architecture, current status and roadmap.
