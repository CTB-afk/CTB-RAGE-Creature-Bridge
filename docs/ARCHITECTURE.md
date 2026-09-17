# Architecture

## Design principle

CTB RAGE Creature Bridge is **RDR2-first**. The objective is to preserve RDR2 creature semantics and deformation data as far as the GTA V/FiveM runtime permits instead of forcing every animal onto an existing GTA skeleton.

```text
RDR2 RSC8 / MetaPed / RPF8
    -> discovery graph
    -> assembled creature source
    -> CreatureIR
       |- SkeletonIR
       |- SkinWeightsIR
       |- AnimationIR (planned/partial)
       |- Material/Fur IR (planned)
       |- Physics IR (planned)
       |- BehaviorIR (planned)
       `- InteractionSceneGraph (planned)
    -> target translators
    -> GTA V RSC7 resources
    -> FiveM runtime bridge
```

## 1. Discovery layer

Responsibilities:

- scan live RDR2/GTA V archives;
- find candidate RAGE resources;
- walk metadata relationships rather than trusting filenames only;
- preserve evidence/confidence for each dependency;
- distinguish live animal assets from carcass/pelt/gore/interaction assets.

Primary code:

- `ArchiveScanning/CodeXGameInstallCreatureScanner.cs`
- `Scanning/CreatureDependencyScanner.cs`
- `Scanning/MetadataGraphWalker.cs`
- `Scanning/CreatureAssetClassifier.cs`

## 2. RDR2 MetaPed assembly

RDR2 animals are not always represented by one visible base YFT. The deer breakthrough resolved the logical chain:

```text
PED_METADATA_FILE
 -> A_C_Deer_01
 -> FragName = META_Base_Deer_01
 -> MetaPed YMT
 -> outfits / explicitAssets
 -> AssetOwnerMap
 -> YDD / YTD / YLD
 -> assembled visible Piece
```

The small `meta_base_deer_01.yft` seed is only a base/helper fragment. The assembled deer is the real visual source.

Primary code:

- `Geometry/Rdr2MetaPedAssemblyResolver.cs`
- `Geometry/Rdr2MetaPedVisualCandidateResolver.cs`
- `Geometry/Rdr2AssembledPiecePreflight.cs`

## 3. Skeleton architecture

Three paths have been researched:

### GTA75

RDR composite skeleton -> GTA deer 75-bone host skeleton.

Useful to prove the transfer pipeline, but it collapses substantial RDR deformation semantics.

### Hybrid

GTA75 base + weighted RDR extras + required parent closure.

Removes semantic collapse but still loses influences because GTAV1 has a four-influence-per-vertex limit.

### RDR-FULL — preferred

Export the full assembled RDR skeleton into the GTA drawable candidate while preserving source bone ordering as directly as possible.

Current deer result:

- source bones: 311
- exported bones: 311
- semantic collapse: 0
- one duplicate tag retagged for GTA-safe lookup
- skeleton mapping JSON preserves original/exported name/tag relationship

Primary code:

- `Skeleton/CompositeSkeletonResolver.cs`
- `Geometry/FullRdrSkeletonCandidateBuilder.cs`
- `Geometry/HybridSkeletonExperimentBuilder.cs`

## 4. Vertex and skin translation

RDR2 can expose indexed semantics such as:

- `BLENDWEIGHTS0..3`
- `BLENDINDICES0..3`
- `TANGENT0`, `TANGENT1`, ...

Current GTA GTAV1 path exposes one blend-weight/index pair. The translator aggregates RDR influences, remaps them and emits the strongest four target influences.

`TANGENT1` on fur meshes is preserved as auxiliary data instead of being silently reinterpreted.

Primary code:

- `Geometry/VertexSkinAccessor.cs`
- `Geometry/Rdr2SkinWeightExtractor.cs`
- `Geometry/Gta5SkinWeightWriter.cs`
- `Geometry/GtaVertexLayoutAdapter.cs`
- `Geometry/Rdr2AssembledSkinTransferPreflight.cs`

## 5. GTA RSC7 geometry serialization

The first real candidate proved that assembled RDR2 geometry can be serialized into a GTA YDR that opens in CodeWalker.

RDR-FULL is now the preferred skeleton path.

Materials are still temporary/default because RDR material/fur translation is not implemented yet.

## 6. Animation pipeline

The animation pipeline is deliberately split into stages:

1. discover authoritative source references;
2. resolve YCD/YAD dictionaries;
3. inspect clips and animation maps;
4. decode track/channel data;
5. match animation bone IDs to the full creature skeleton;
6. classify the motion (locomotion / attack / death / interaction);
7. bake a canonical AnimationIR;
8. emit GTA RSC7 YCD;
9. validate deformation on the RDR-FULL skeleton.

Observed RSC8 channel types include:

- QuantizeFloat
- StaticVector3
- CachedQuaternion2
- StaticQuaternion
- CachedQuaternion1
- IncrementalFloat
- StaticFloat
- IndirectQuantizeFloat

### Current animation rule

`CPedModelInfo.ClipDictionaryName` is a reference source, not proof that the referenced dictionary contains general locomotion. Interaction choreography such as pickup/skinning/cougar-prey must not be selected as deer locomotion simply because it has good decode coverage.

Primary code:

- `Geometry/Rdr2AnimationDiscoveryProbe.cs`

## 7. Planned material/fur layer

Responsibilities:

- map RDR shader/material semantics to GTA-compatible shaders;
- resolve YTD dependencies;
- preserve fur-specific auxiliary data;
- generate deterministic texture/material diagnostics;
- visually compare against RDR source appearance.

## 8. Planned physics / YFT layer

Responsibilities:

- collision and fragment hierarchy;
- ragdoll constraints;
- death/deformation behavior;
- GTA-compatible top-level fragment output.

Current CodeX finding: GTA top-level YFT writing is not complete enough to rely on as the final path yet, so this milestone follows geometry/animation/material validation.

## 9. Planned behavior and interaction layer

`BehaviorIR` and `InteractionSceneGraph` are intended to represent:

- idle/flee/attack/death state transitions;
- carcass state;
- pickup/carry;
- skinning;
- pelt/meat outputs;
- player + animal synchronized animation scenes;
- horse stow/unstow;
- multiplayer ownership and synchronization.

## 10. FiveM runtime bridge

The final runtime layer will own:

- resource streaming;
- spawn/despawn lifecycle;
- behavior state replication;
- synchronized interaction scenes;
- authoritative server state where required;
- graceful fallback when a translated native behavior is not available.

## Quality gates

Each layer must expose measurable loss instead of hiding it. Examples:

- unresolved dependencies;
- unmatched skeleton tags;
- collapsed/dropped skin influences;
- omitted normalized skin weight;
- unsupported vertex semantics;
- missing animation bone IDs;
- decoder failures/non-finite samples;
- non-exact animation dictionary resolution.
