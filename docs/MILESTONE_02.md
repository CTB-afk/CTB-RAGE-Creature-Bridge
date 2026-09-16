# Milestone 02 — Static Geometry & Skin Transfer

## Goal
Move the first real skinned creature geometry path from RDR2/RSC8 into a GTA V/RSC7 geometry while preserving vertex layout data and remapping skin influences to the GTA host skeleton.

## Implemented
- `VertexBufferTranscoder` to convert CodeX mesh buffers into GTA-friendly interleaved vertex data.
- `VertexSkinAccessor` for canonical BLENDWEIGHTS / BLENDINDICES semantics.
- RDR2 skin extraction through `Rsc8DrawableModel.BoneMapping` tags.
- GTA `BoneIds` palette generation from remapped global target bone indices.
- GTA weight/index writing with four-influence enforcement and normalization.
- GTA skin read-back for validation.
- `SkinRoundTripValidator` to detect quantization or mapping drift.
- `GeometrySkinValidator` for vertex buffer and skin semantic invariants.
- `Rdr2ToGtaGeometryConverter` as the first static geometry bridge.
- `GoldenDeerStaticPipeline` to orchestrate extract -> remap -> GTA geometry -> write -> read-back validation.

## Safety rules
- Missing source bone tags are fatal at extraction time.
- Target palette indices must fit the GTA byte blend-index range.
- Weight remapping must complete without unresolved critical errors.
- Written GTA skin data is decoded again and compared against the intended remapped weights before the result is accepted.
- Shader/material translation is explicitly outside this milestone.

## Current limitation
This environment does not provide the project’s Windows/.NET build toolchain, so the new adapters are source-reviewed against the uploaded CodeX structures but still require a real Visual Studio build and Golden Deer asset fixture before merge.

## Next
1. Build the branch on Windows with the CodeX solution.
2. Fix any API/constructor mismatches surfaced by the compiler.
3. Feed a real RDR2 deer drawable/model/geometry and GTA deer host skeleton into `GoldenDeerStaticPipeline`.
4. Record bone coverage, collapsed-bone count, unresolved weight, palette size, and max round-trip weight error.
5. Add material/texture translation only after the static skinned mesh passes.
6. Start Idle -> Walk -> Run animation retargeting only after the static deer is visually correct.
