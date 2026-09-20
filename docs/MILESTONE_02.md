# Milestone 02 — MetaPed Assembly, Geometry, Skin & RDR-FULL Skeleton

## Goal

Move from a small RDR2 seed fragment to the **real assembled creature**, translate its visible skinned geometry into GTA/RSC7-compatible resources, preserve measurable deformation quality, and establish the preferred full-RDR skeleton path for later animation conversion.

This milestone expanded beyond the original static-geometry scope because RDR2 animal geometry is tightly coupled to MetaPed assembly and runtime-composed skeletons.

## Status

**Done for the Golden Deer geometry/skeleton vertical slice.**

Animation-source discovery is tracked as the next active milestone.

## Major discoveries

### The seed fragment is not the deer body

`meta_base_deer_01.yft` exposes only a tiny helper/base geometry.

The correct visible source is resolved through:

```text
PED_METADATA_FILE
 -> A_C_Deer_01
 -> META_Base_Deer_01
 -> MetaPed definition
 -> outfits / explicitAssets
 -> AssetOwnerMap
 -> YDD / YTD / YLD
 -> assembled visible Piece
```

### Golden Deer assembled source

Verified:

- logical ped: `A_C_Deer_01`
- MetaPed type: `MPT_ANIMAL`
- outfits: 6
- runtime composite skeleton: 311 bones
- source LODs: 4
- models: 7
- meshes: 9
- vertices: 9,052
- explicit drawable assets: 83
- resolved YDD owners: 83
- texture references: 249

## Implemented

### Discovery / MetaPed

- CodeX live archive scanning.
- Correct CodeX archive/DataFileMgr initialization sequence.
- `PED_METADATA_FILE` logical ped resolution.
- MetaPed outfit/explicit asset traversal.
- YDD/YTD/YLD ownership discovery.
- Runtime visible Piece assembly.

### Vertex translation

- semantic RDR2 -> GTA layout translation;
- indexed semantic occurrence handling;
- repeated `BLENDWEIGHTS` / `BLENDINDICES` aggregation;
- GTAV1 target declaration synthesis;
- preservation of unsupported indexed semantics as auxiliary data.

### Fur-specific discovery

Two deer fur meshes expose an extra `TANGENT1` channel.

Rule: preserve the channel losslessly for later fur/material translation instead of silently converting it to an unrelated GTA semantic.

### Skin extraction / writing

- RDR2 `BoneMapping` palette resolution;
- use of CodeX runtime-composed MetaPed rig data;
- source weight extraction across all assembled meshes;
- target local bone palette generation;
- GTA weight/index writing;
- read-back / round-trip validation;
- explicit reporting of collapsed, dropped and unresolved influences.

## Skeleton paths researched

### GTA75 proof path

RDR assembled deer -> GTA deer 75-bone skeleton.

Verified:

- 9/9 meshes;
- 9,052 vertices;
- unresolved influences: 0;
- target zero-weight vertices: 0;
- 11,906 collapsed influences;
- 123 dropped influences.

Conclusion: valid transfer proof, but too much RDR deformation semantics are collapsed.

### Hybrid experiment

GTA75 base + weighted RDR extra bones + required parent closure.

Verified:

- 195 total bones;
- 120 RDR extras;
- semantic collapse reduced to 0;
- 3,963 dropped influences due to the target top-4 influence constraint;
- serialized candidate opens in CodeWalker.

Conclusion: useful research/fallback path, not preferred architecture.

### RDR-FULL — preferred path

Export the full assembled RDR2 runtime skeleton into the RSC7 drawable.

Verified:

- source bones: 311;
- exported bones: 311;
- source index -> exported index preserved 1:1;
- semantic bone collapse: 0;
- one duplicate tag retagged for GTA-safe lookup;
- original/exported identity preserved in a skeleton manifest;
- generated RDR-FULL YDR opens in CodeWalker.

## Current GTA skin constraint

The normal GTAV1 drawable path exposes one blend-weight/index set, so the current exporter keeps the strongest four source influences per vertex.

Measured RDR-FULL deer loss:

- vertices with >4 source influences: 2,127 / 9,052;
- total omitted normalized source weight: 146.215691;
- average omitted weight per vertex: ~0.016153;
- maximum local per-vertex omitted weight: ~0.325490;
- maximum local palette: 77.

This is accepted as a **measured research constraint**, not hidden loss. Visual animation testing is required before finalizing the skin path.

## First serialized GTA drawable

A real RSC7 YDR was generated from the assembled RDR deer and opened in CodeWalker.

Verified first candidate metrics:

- 7 models;
- 9 meshes;
- 9,052 vertices;
- 46,461 indices;
- temporary/default GTA material path.

Materials/textures/fur are intentionally deferred to a later milestone.

## Important safety / quality rules

- Never treat the 25-vertex seed helper as the visible animal.
- Missing non-zero source bone tags remain hard errors unless CodeX runtime assembly resolves them.
- Do not silently relabel unsupported vertex semantics.
- Preserve original bone identity for future animation conversion.
- Always report collapsed/dropped influences and omitted weight.
- Decode generated GTA skin data and compare it to the intended result before accepting the mesh.
- A serialized resource is not runtime-verified until it is inspected/run.

## Outputs established by this milestone

```text
CTB-deer-weight-preflight.json
CTB-deer-weight-preflight.candidate.ydr
CTB-deer-weight-preflight.candidate.hybrid.ydr
CTB-deer-weight-preflight.candidate.rdrfull.ydr
CTB-deer-weight-preflight.candidate.rdrfull.skeleton.json
```

## Exit criteria — met for deer geometry/skeleton

- real MetaPed body resolved;
- full visible geometry assembled;
- all 9 meshes structurally translated;
- RDR-FULL skeleton serialized 311 -> 311;
- skin loss measured explicitly;
- output opens in CodeWalker;
- skeleton identity map generated for animation work.

## Next milestone

**Animation source discovery and first RDR2 -> GTA RSC7 YCD bake.**

Current rule: decoder success is not enough; the source must be verified as the correct creature motion class rather than pickup/skinning/predator-prey choreography.

See:

- `docs/CURRENT_STATUS.md`
- `docs/PROJECT_MASTER_PLAN.md`
- `docs/RESEARCH_LOG.md`
