# CodeX.Games.CreatureBridge — Foundation Source

This directory contains CTB-owned **foundation/static-pipeline source** for CTB RAGE Creature Bridge.

> **Important:** `src/CodeX.Games.CreatureBridge/` is not the canonical source for the current v0.7.53 EngineBuild research checkpoint.

## Canonical active EngineBuild

The current research implementation is reconstructed deterministically from:

```text
pinned CodeX dependency
+
patches/v0.7.45 full-source baseline
+
incremental checkpoint patches through the current checkpoint
```

Use:

`scripts/reconstruct-enginebuild.ps1`

and the current manifest under `patches/`.

Do not implement current animation-research changes in this directory unless a checkpoint explicitly migrates the canonical source model back into `src/`.

## Role of this directory

This directory remains useful for:

- CTB-owned architecture and IR foundations;
- static geometry / skeleton / skin pipeline source;
- repository-level code organization;
- future consolidation after the patch-driven research phase.

It may intentionally lag the active EngineBuild research source.

## Architecture

```text
RDR2 RSC8 / MetaPed
 -> assembled creature
 -> CreatureIR
 -> RDR-FULL skeleton + translated skin/geometry
 -> AnimationIR / authoritative track map
 -> GTA RSC7 resources
 -> FiveM runtime
```

For current implementation authority read, in order:

1. `AGENT.MD`
2. `docs/CURRENT_HANDOFF.md`
3. `docs/CURRENT_STATUS.md`
4. the current checkpoint manifest/docs
5. `repro/BUILD_MANIFEST.json`
