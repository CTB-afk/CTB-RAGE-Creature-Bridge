# Milestone 01 — Creature Discovery & Skeleton Foundation

## Goal
Build a deterministic creature manifest and normalize RDR2/GTA V skeletons before any animation conversion work begins.

## Implemented
- `CreatureBundle` game-neutral manifest.
- RDR2/GTA5 scanner adapters.
- Reuse of CodeX `FileManager.GetDependencyList()` for direct PiecePack dependencies.
- Archive-wide candidate discovery for YFT/YDD/YDR/YTD/YCD/YED/YLD/YBN/YPT/YMT/XML/meta/AWC resources.
- Interaction hints for skinning, carcasses, pelts, pickup/carry/stow/horse assets.
- Confidence and evidence tracking for discovered candidates.
- `SkeletonIR` shared representation.
- RDR2 RSC8 and GTA5 RSC7 skeleton adapters.
- Conservative compatibility analysis: exact bone tags first, then exact/normalized names.
- Basic validation and diagnostic text reports.

## Next tasks
1. Metadata reference graph walker (YMT/XML/meta references).
2. RDR2 composite skeleton resolver using `ParentBoneTag` and extra skeleton references.
3. Topology/rest-pose scoring for unresolved bones.
4. Weight remapping.
5. Golden Deer manifest + skeleton regression fixture.
6. First static RDR2 Deer -> GTA V Deer host test.

## Definition of Done
Given an RDR2 deer seed and GTA V deer host, the tooling should produce a reviewed creature manifest and skeleton compatibility report with no critical missing dependencies and no unsafe automatic bone guesses.
