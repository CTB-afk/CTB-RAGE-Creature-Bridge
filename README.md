# CTB RAGE Creature Bridge

> **Active development notice:** `main` is the historical Milestone 01 baseline and is **not** the current development state. Active R&D is on [`feature/milestone-02-geometry`](https://github.com/CTB-afk/CTB-RAGE-Creature-Bridge/tree/feature/milestone-02-geometry). Latest owner-verified Golden Deer checkpoint: **v0.7.45-alpha**. Current pending source checkpoint: **v0.7.46-alpha**. Production RSC7 animation bake remains intentionally blocked while the 104 alternate animation BoneIds are unresolved.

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
