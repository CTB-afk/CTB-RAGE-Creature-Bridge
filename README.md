# CTB RAGE Creature Bridge

Private R&D project for high-fidelity RDR2 ↔ GTA V/FiveM creature conversion.

## Milestone 01

Current focus:

- Creature asset discovery and dependency manifests
- Game-neutral `CreatureIR` / `CreatureBundle`
- RDR2 and GTA V scanner adapters
- Skeleton normalization into `SkeletonIR`
- Conservative skeleton compatibility analysis (bone tag first)
- Validation and diagnostic reports

## Architecture direction

`RDR2/RSC8 -> CreatureIR -> conversion/retargeting -> GTA V/RSC7 -> FiveM runtime`

The project intentionally keeps asset translation, Blender authoring, and FiveM runtime concerns separated.

## Next milestone

1. RDR2 composite skeleton resolver (`ParentBoneTag`, extra skeletons)
2. Topology/rest-pose bone matching
3. Weight remapping
4. First static RDR2 Deer -> GTA V Deer host test

> Private research repository. Upstream CodeX/Sollumz/CodeWalker licensing must be reviewed before redistributing third-party source.
