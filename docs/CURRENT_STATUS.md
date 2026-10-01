# CTB RAGE Creature Bridge — Current Status

Last updated: 2026-10-01

This file contains the **current proven state only**. Detailed historical experiments are retained in `EXECUTION_LOG.md` and `docs/checkpoints/`.

## Status at a glance

| Area | State |
|---|---|
| Creature discovery / MetaPed assembly | **PASS for Golden Deer** |
| Geometry / RDR-FULL skeleton | **PASS** |
| GTA YDR serialization | **PASS / opens in CodeWalker** |
| Authoritative deer locomotion source | **PASS** |
| RSC8 animation decoding | **PASS** |
| Exact Pose Matcher sample -> animation bridge | **PASS** |
| Direct-tag PointCloud calibration | **PASS in v0.7.52** |
| 104 alternate BoneId mapping | **BLOCKED / unresolved** |
| Complete authoritative RSC7 track map | **NO** |
| Production RSC7 YCD bake | **BLOCKED intentionally** |
| Current source experiment | **v0.7.53 pre-build gate pending** |

## Golden Deer proven metrics

```text
Ped=A_C_Deer_01
ModelHash=0x423417A7
CompositeSkeleton=311
SeedNativeSkeleton=150
SourceIndexToExportedIndex=1:1
SemanticCollapse=0
LODs=4 source
Models=7
Meshes=9
Vertices=9052
CanonicalAnimations=7
CanonicalTracks=699
BodyRotationIds=150
DirectKnownIds=46
AlternateIds=104
```

## Authoritative animation source

The project has resolved the normal-deer locomotion chain through RDR2 movement metadata and the deer mega animation container.

Canonical gait proof:

```text
canonicalMappings=5/5
animationRefs=10/10
uniqueAnimations=7
decode=10/10
finite=447/447
gaitMegaAuthoritative=YES
```

Source identity is no longer the blocker.

## Track-map blocker

The production problem is the **animation BoneId namespace**.

Several canonical body streams expose:

- 46 directly known/native IDs;
- 104 alternate non-zero IDs;
- incomplete direct BoneId -> exported-skeleton tag coverage.

The earlier temporary `ReadyForRsc7Bake=YES` state from v0.7.27 was correctly closed by later track-map gates. Current authoritative state is:

```text
Rsc7TrackMapAuthoritative=false
ReadyForRsc7Bake=NO
```

## Exact Pose Matcher bridge — v0.7.50

Verified:

- 22 PED-linked samples;
- 20 exact ClipSet rows;
- 19 exact YCD / typed clip / animation resolutions;
- 0 ambiguous exact clip matches;
- 19/19 successful samples contain direct anchors and alternate IDs;
- 8 exact sample rows contain **104/104** alternate IDs.

Classification: **A — exact sample -> animation structural bridge confirmed**.

This created a typed structural context for comparing Pose Matcher semantics and animation tracks without relying on global hash coincidence.

## Direct-tag calibration — v0.7.52

Latest verified scientific checkpoint.

```text
samples=22
successful=19
distinctSuccessfulClipSets=12
orderedMappingWinsControls=19/19
heldOutSimilarityPasses=16/19
movingAnimationBeatsBind=15/19
DirectCalibrationGatePass=YES
decoderFailures=0
```

The exact clip-time ordered PointCloud interpretation is supported for known direct native tags under the frozen gate.

This is calibration evidence, **not** an alternate BoneId mapping.

## Current source — v0.7.53

Checkpoint: **Exact Sample Alternate Motion Census**

Status:

```text
SOURCE_READY_PREBUILD_GATE_PENDING
buildVerified=false
goldenDeerVerified=false
readyForRsc7Bake=false
productionRsc7Bake=BLOCKED
```

Patch:

`patches/v0.7.53/creaturebridge.incremental.patch`

Patch SHA-256:

`de5d169c48e31e05b71f99e9f887d7f19ce158ecde3496e23eb25861cfcead17`

The initial pre-build gate rejected malformed unified-diff hunk counts. A later owner Autopilot run on 2026-10-01 reconstructed v0.7.52 successfully but exposed three remaining non-scientific v0.7.53 patch-context mismatches: the Program diagnostic-list context omitted the existing PointCloud artifact line, the Probe insertion context was short by one blank line, and README.txt used a stale v0.7.52 header. Those contexts were corrected without changing the intended alternate-motion census logic. The gate must be rerun against the corrected patch.

Next gate:

`scripts/verify-v0753-delta.ps1`

## Frozen restrictions

Until an authoritative relation is proven, do not promote:

- ordinal/index mapping;
- numeric-nearest mapping;
- Hungarian assignment;
- arbitrary permutation search;
- score-selected frame matching;
- transform similarity alone;
- runtime correlation without direct-tag controls.

Unsupported or ambiguous evidence must remain evidence-only.

## Next production gates

1. v0.7.53 pre-build gate PASS.
2. v0.7.53 owner CodeX build PASS.
3. Golden Deer alternate-motion census generated and reviewed.
4. Resolve authoritative alternate BoneId -> exported skeleton mapping.
5. Require complete RSC7 track map.
6. Encode first RSC7 YCD.
7. Reopen and structurally validate it.
8. Visually validate deformation on RDR-FULL deer.
9. Only then expand full locomotion and downstream systems.

## Runtime research

The RedM capture phase is currently frozen. Existing accepted runtime datasets remain available as supporting evidence, but no new RedM capture is required for the current v0.7.53 checkpoint.

## Source-of-truth files

- latest verified result: `docs/checkpoints/V0.7.52_GOLDEN_DEER_CLIPTIME_RESULT.md`
- current experiment: `docs/checkpoints/V0.7.53_EXACT_SAMPLE_ALTERNATE_MOTION_SOURCE.md`
- current execution contract: `docs/checkpoints/V0.7.53_EXECUTION_CONTRACT.md`
- chronological run history: `docs/EXECUTION_LOG.md`
- long-term plan: `docs/PROJECT_MASTER_PLAN.md`
