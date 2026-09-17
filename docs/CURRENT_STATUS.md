# Current Status

Last updated: 2026-09-17

## Source-of-truth rule

A feature is marked **verified** only when it has built/tested against the owner's real local CodeX tree. Source-only changes are marked **pending validation**.

## Verified checkpoint — v0.6.5-alpha

### Archive scanning

RDR2:

- 89 physical RPF archives
- 493,592 indexed files
- 4,960 archive nodes

GTA V:

- 179 physical RPF archives
- 394,508 indexed files
- 5,378 archive nodes

### Golden deer source

RDR2 base seed:

`packs_0.rpf\packs\base\models\metaped_fragments.rpf\meta_base_deer_01.yft`

Important: this is not the complete visible body. It is a small base/helper fragment.

Resolved logical chain reaches `A_C_Deer_01` and the MetaPed explicit assets.

### Assembled deer

- logical ped: `A_C_Deer_01`
- type: `MPT_ANIMAL`
- outfits: 6
- composite skeleton: 311 bones
- source LODs: 4
- models: 7
- meshes: 9
- vertices: 9,052
- explicit drawable assets: 83
- resolved YDD owners: 83
- texture references: 249
- cloth references: 0

### GTA75 proof path

- 9/9 mesh transfer success
- 27,042 input influences
- 15,013 output influences
- 11,906 collapsed influences
- 123 dropped influences
- unresolved influences: 0

Conclusion: proves the transfer path, but loses too much RDR deformation detail.

### Hybrid experiment

- 195 target bones
- semantic collapse reduced to zero
- 3,963 influences dropped because of the top-4 constraint

Conclusion: useful research path, not the preferred architecture.

### RDR-FULL preferred path

- source bones: 311
- exported bones: 311
- semantic collapse: 0
- one duplicate tag retagged for GTA-safe lookup
- source index -> exported index preserved 1:1
- 9,052 vertices
- 2,127 vertices originally have >4 influences
- total omitted normalized source weight: 146.215691
- average omitted weight per vertex: ~0.016153
- max local per-vertex loss: ~0.325490
- max local palette: 77
- output candidate opens in CodeWalker

### Animation decoder

The RDR2 decoder probe has successfully evaluated finite samples from real RSC8 animation data. The remaining problem is **source classification/resolution**, not basic ability to evaluate animation channels.

## v0.6.5 animation issue

`ClipDictionaryName` hash resolution no longer blindly hashes the collision-label text, and ranked fallback is not accepted as an exact source.

The tested fallback selected:

`amb_creature_mammal@world_cougar_eat_deer_l@idle_a.ycd`

This is an interaction context (cougar/deer), not proof of general deer locomotion. Therefore final RSC7 bake readiness must remain blocked until a suitable creature locomotion candidate is selected/verified.

## Current source checkpoint — v0.6.6-alpha

Status: **pending local compile + preflight validation**

Changes:

- bounded multi-YCD creature/mammal locomotion discovery;
- deer aliases: deer/buck/doe;
- locomotion keyword weighting;
- strong penalties for pickup/carry/skinning/carcass/cougar-prey/eat choreography;
- dictionary/source context added to animation ranking;
- 311-bone skeleton coverage included in ranking;
- root-only helpers penalized;
- additional CPedModelInfo motion/loco metadata captured for the next exact-reference pass;
- separate `decoderReady`, `locomotionCandidateReady` and `readyForRsc7Bake` gates;
- no change to the proven RDR-FULL geometry path.

## Immediate next test

1. Build v0.6.6 against the local CodeX source tree.
2. Run the same deer weight-preflight test.
3. Inspect:
   - MetaPed animation/motion metadata
   - locomotion YCD ranking
   - selected animation skeleton coverage
   - decode probe
   - readiness gates
4. If true locomotion is identified: implement first RSC8 -> RSC7 YCD bake.
5. If discovery remains heuristic: resolve `MovementClipSet` / loco metadata relationships before baking.
