# Current Status

Last updated: 2026-09-17

For the full program-level plan and quality gates, see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For the chronological research history, see [`RESEARCH_LOG.md`](RESEARCH_LOG.md).

## Source-of-truth rule

A feature is marked **verified** only when it has built/tested against the owner's real local CodeX tree. Source-only changes are marked **pending validation**.

Verification levels used by the project:

- **source checkpoint** — code exists, not yet validated locally;
- **build verified** — local CodeX compile succeeds;
- **preflight verified** — test runs against the real RDR2/GTA installs;
- **resource verified** — generated output reopens in CodeX/CodeWalker;
- **runtime verified** — generated resource works in GTA/FiveM.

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

Resolved logical chain:

```text
PED_METADATA_FILE
 -> A_C_Deer_01
 -> META_Base_Deer_01
 -> MetaPed
 -> outfits / explicitAssets
 -> AssetOwnerMap
 -> YDD / YTD / YLD
 -> assembled visible Piece
```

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

## Geometry / skeleton checkpoints

### GTA75 proof path

- 9/9 mesh transfer success
- 27,042 input influences
- 15,013 output influences
- 11,906 collapsed influences
- 123 dropped influences
- unresolved influences: 0
- zero-weight target vertices: 0

Conclusion: proves the transfer path, but loses too much RDR deformation detail.

### Hybrid experiment

- 195 target bones
- GTA base bones: 75
- RDR extras: 120
- semantic collapse reduced to zero
- 3,963 influences dropped because of the top-4 constraint
- candidate opens in CodeWalker

Conclusion: useful research path, not the preferred architecture.

### RDR-FULL preferred path

- source bones: 311
- exported bones: 311
- source index -> exported index preserved 1:1
- semantic collapse: 0
- one duplicate tag retagged for GTA-safe lookup
- skeleton mapping JSON preserves original/exported identity
- 9,052 vertices
- 2,127 vertices originally have >4 influences
- total omitted normalized source weight: 146.215691
- average omitted weight per vertex: ~0.016153
- maximum local per-vertex omitted weight: ~0.325490
- max local palette: 77
- output candidate opens in CodeWalker

Conclusion: **RDR-FULL is the preferred skeleton architecture**. GTA75 and Hybrid remain comparison/fallback experiments.

## Generated deer research artifacts

Current pipeline checkpoints include:

```text
CTB-deer-weight-preflight.json
CTB-deer-weight-preflight.candidate.ydr
CTB-deer-weight-preflight.candidate.hybrid.ydr
CTB-deer-weight-preflight.candidate.rdrfull.ydr
CTB-deer-weight-preflight.candidate.rdrfull.skeleton.json
CTB-deer-weight-preflight.candidate.rdrfull.animations.json
```

## Animation decoder status

The RDR2 decoder probe has successfully evaluated finite samples from real RSC8 animation data. The remaining problem is **source classification/resolution**, not basic ability to evaluate animation channels.

### Verified v0.6.3 discovery result

The first `ClipDictionaryName` discovery resolved:

`anim_0.rpf\anim\ingame\clip_mech_skin.rpf\mech_skin@deer@pickup_body@lt.ycd`

Dictionary:

`mech_skin@deer@pickup_body@lt`

This is pickup/skinning choreography, not general deer locomotion.

Observed dictionary contents included deer `mammal_q5` and human `biped_q5` animation tracks.

A selected decoder candidate had:

- 64 frames
- 4.2 s duration
- 6 tracks
- 6 unique bone IDs
- 6 matched skeleton tags
- 0 missing skeleton tags
- 18 / 18 finite decoder samples

Conclusion: the decoder works, but the selection demonstrated that **perfect decode/coverage can still choose the wrong actor/motion class**.

### v0.6.4 compile blocker

A local v0.6.4 build exposed:

```text
CS1628: Cannot use ref, out, or in parameter 'requestedHash'
inside an anonymous method, lambda expression, query expression,
or local function
```

Location:

`Geometry/Rdr2AnimationDiscoveryProbe.cs`

This was an animation-source resolver compile issue, not a regression in the proven geometry/skeleton path.

### v0.6.5 animation/hash checkpoint

v0.6.5 records the CS1628 fix and progresses past the v0.6.4 compile blocker.

`ClipDictionaryName` hash resolution no longer blindly hashes the collision-label text, and ranked fallback is not accepted as an exact source.

A tested fallback could still select:

`amb_creature_mammal@world_cougar_eat_deer_l@idle_a.ycd`

This is an interaction context (cougar/deer), not proof of general deer locomotion.

Conclusion: **source resolution and motion classification require separate gates**.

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

## Active blocker

The active blocker is no longer geometry or skeleton conversion.

It is:

> deterministically identifying a **true deer locomotion source** (idle/walk/trot/run/sprint) rather than a synchronized pickup/skinning/predator-prey interaction dictionary.

## Immediate next test

1. Build v0.6.6 against the local CodeX source tree.
2. Run the same deer weight-preflight test.
3. Inspect:
   - MetaPed animation/motion metadata
   - locomotion YCD ranking
   - selected animation actor/motion class
   - selected animation skeleton coverage
   - decode probe
   - readiness gates
4. If true locomotion is identified: implement first RSC8 -> RSC7 YCD bake.
5. If discovery remains heuristic: resolve `MovementClipSet` / locomotion metadata relationships before baking.

## Next major gates after locomotion discovery

1. First real RDR2 -> GTA RSC7 YCD bake.
2. Validate the animation on the 311-bone RDR-FULL deer.
3. Expand to idle/walk/trot/run/sprint set.
4. Materials / textures / fur translation.
5. Fragment / collision / ragdoll.
6. BehaviorIR / animal AI.
7. Hunting / carcass / skinning lifecycle.
8. Carry + horse synchronized interactions.
9. FiveM runtime/network synchronization.
10. Generalize to other RDR2 creatures.
