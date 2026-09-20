# Milestone 01 — Creature Discovery Foundation

## Goal
Build a deterministic manifest for one creature before any conversion work begins.

## Implemented in this slice
- `CreatureBundle` game-neutral manifest.
- RDR2/GTA5 scanner adapters.
- Direct texture dependency reuse through CodeX `FileManager.GetDependencyList()`.
- Archive-wide candidate discovery for core RAGE resource formats.
- Interaction-hint discovery (`skin`, `carcass`, `pelt`, `pickup`, `carry`, `stow`, `horse`, etc.).
- Confidence/evidence tracking.
- Basic coverage validation and text report.

## Next implementation tasks
1. Metadata reference graph walker (YMT/XML/meta references).
2. Exact RDR2 creature seed resolver (hash + archetype + drawable dictionaries).
3. Animation dictionary classifier (locomotion/combat/death/interaction).
4. Composite skeleton extractor.
5. Golden Deer manifest regression fixture.

## Definition of Done
Given an RDR2 deer seed, the scanner produces a reviewed manifest containing its visual assets, textures, animation dictionaries, and candidate interaction resources with no critical false negatives in the golden fixture.
