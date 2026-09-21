# Current Status

Last updated: 2026-09-21

For the full plan see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For exact pass/fail history see [`EXECUTION_LOG.md`](EXECUTION_LOG.md). Detailed real-run evidence is under `docs/checkpoints/`.

## Source-of-truth rule

A feature is **verified** only after it is tested against the owner's real local CodeX tree / RDR2 / GTA V environment.

## Current checkpoint summary

- Latest real CodeX preflight run: **v0.7.45-alpha VERIFIED**
- v0.7.23 result: **VERIFIED PREFLIGHT / CLIP-ENTRY HYPOTHESIS REJECTED — 1,314/1,314 creature-mammal YCDs and 4,895 clips produced zero authoritative gait DictHash matches**
- Current runtime research checkpoint: **RedM Creature Lab capture phase frozen — existing v0.3.9 runtime dataset accepted for temporal diagnostics**
- Active area: **CodeX v0.7.46-alpha explicit RSC8 animation-namespace retarget/remap resource census — SOURCE READY / OWNER BUILD+PREFLIGHT PENDING**
- Production RSC7 YCD bake: **still blocked intentionally**

## Reproducibility baseline — 2026-09-21

The repository can now reconstruct the verified v0.7.45 EngineBuild source without relying on chat history:

- active branch README reflects v0.7.45 verified / v0.7.46 pending;
- main README explicitly marks `main` as historical Milestone 01;
- CodeX source dependency pinned by `CodeX-main.7z` SHA-256 in `upstream/CODEX_REVISION`;
- .NET SDK pinned to **10.0.401** in `global.json`;
- complete v0.7.45 source overlay stored as two hashed patch parts under `patches/v0.7.45/`;
- v0.7.46 stored as a hashed incremental patch under `patches/v0.7.46/`;
- `scripts/reconstruct-enginebuild.ps1` reconstructs v0.7.45 or v0.7.46;
- `scripts/verify-repro.ps1` checks SDK / patch / optional CodeX archive hashes;
- `repro/BUILD_MANIFEST.json` is the machine-readable build-state manifest.

The exact upstream CodeX Git commit is **not recorded in the supplied snapshot**. The project therefore pins the exact archive bytes and explicitly does not invent an upstream commit.

## Golden Deer — stable proven state

- logical ped: `A_C_Deer_01`
- MetaPed type: `MPT_ANIMAL`
- runtime composite skeleton: **311 bones**
- visible assembly: **4 LODs / 7 models / 9 meshes / 9,052 vertices**
- source index -> exported index: **1:1**
- semantic skeleton collapse: **0**
- RDR-FULL YDR succeeds

## Current animation state

v0.7.27 verified the authoritative source mapping and deterministic bake-input manifest:

```text
canonicalMappings=5/5
animationRefs=10/10
uniqueAnimations=7
decode=10/10
finite=447/447
gaitMegaAuthoritative=YES
bakeManifest=YES
```

The v0.7.27 implementation reported `ReadyForRsc7Bake=YES`, but manifest inspection also shows incomplete direct BoneId -> 311-bone tag coverage in several canonical body streams (for example 47 matched / 104 missing). v0.7.28 therefore tightens the production gate and requires a complete authoritative track map before any production RSC7 encoder is allowed to run.

## Verified authoritative locomotion chain

```text
DEER TASK_LOCO
-> selector=normal
-> CollectionIdentifier=0xC780FE33
-> motions.ymt entry 1277
-> MotionSet=0x97F5DD77
-> per-motion exact ClipSets
```

High-signal gait metadata remains:

```text
trot:
  primary ClipSet 0x1244E7BC
  primary DictionaryId 0x78B09332 = creatures_mammal@deer@normal@trot_slow
  fallback ClipSet 0x0978B445
  fallback DictionaryId 0x24F29F3A = creatures_mammal@deer@normal@trot

canter:
  primary ClipSet 0x2257611B
  primary DictionaryId 0x1829EA97 = creatures_mammal@deer@normal@canter_slow
  fallback ClipSet 0xCBC5944A
  fallback DictionaryId 0xF36640B6 = creatures_mammal@deer@normal@canter
```

## v0.7.22 — verified real result

The Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.

Authoritative gait dictionary resource scan:

```text
targets=5
YCD family scan=1,314/1,314
YCD matches=0
YAD scan=12,996/12,996
YAD matches=0
uniqueTargets=0
loaded=0
animationsAdded=0
truncated=NO
errors=0
```

All five targets reported `matches=0 authoritative=NO`.

Therefore these two interpretations are rejected:

```text
fwClipSet DictionaryId == top-level/internal YCD Clips identity
fwClipSet DictionaryId == streamed YAD Anims identity
```

Detailed evidence: [`checkpoints/V0.7.22_PREFLIGHT_RESULT.md`](checkpoints/V0.7.22_PREFLIGHT_RESULT.md).

## Why v0.7.23 moves to clip entries

The already-resolved deer idle-variation YCDs expose a more precise semantic layer: an individual RSC8 clip carries a logical `DictHash` plus a logical clip `NameHash`.

That suggests the authoritative gait DictionaryIds may identify **clip-level dictionaries**, even though they do not identify the YCD container or YAD dictionary itself.

## v0.7.23 — verified real result

The owner's local build and Golden Deer preflight completed successfully with `WEIGHT PREFLIGHT SUCCESS`.

```text
targets=5
ycdScan=1,314/1,314
clipsScanned=4,895
dictMatches=0
motionMatches=0
loadedYcds=0
animationsAdded=0
truncated=NO
errors=0
```

Conclusion: the five unresolved gait DictionaryIds do not appear as individual `Rsc8Clip.DictHash` values inside the complete `clip_creatures_mammal` YCD family.

Detailed evidence: [`checkpoints/V0.7.23_PREFLIGHT_RESULT.md`](checkpoints/V0.7.23_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.24-alpha

Status: **pending local CodeX compile + Golden Deer preflight validation**

v0.7.24 performs a global raw-assisted clip-entry scan across all streamed RDR2 YCDs. It raw-prefilters all five gait DictionaryIds, loads only hit files, inspects their individual clip DictHash/NameHash values, records observed identities, and hydrates only exact semantic matches.

Build kit SHA-256:

`0c56421337700c43d26a61ee6855cf2c11b26792f17833b4b7f656d04df38aa1`

Source patch SHA-256:

`7baeba4c8fb09d2e4c569992180d411716e5a76eb89d9b6b77005e81958316f9`

Production `ReadyForRsc7Bake` remains unchanged.

## Immediate next test

Build the v0.7.24 full build kit against the owner's local CodeX tree, compile against the owner's local CodeX tree, then run the same Golden Deer preflight.

Inspect:

```text
[RDR-ANIM] Global authoritative gait clip-entry probe:
[RDR-ANIM] global-gait-clip-entry-rawhit
[RDR-ANIM] global-gait-clip-entry-match
[RDR-ANIM] Global authoritative gait clip-entry result:
[RDR-ANIM] Summary:
```


## v0.7.24 verified result — gait mega dictionary located

The full 36,296-YCD scan found all five authoritative normal-deer gait DictionaryIds as real clip DictHash values inside `mega_gen@creatures_mammal@deer@normal@2` (file hash `0x3824D005`).

```text
dictMatches=94
motionMatches=2
loadedYcds=2
animationsAdded=24
truncated=NO
errors=0
```

Detailed evidence: [`checkpoints/V0.7.24_PREFLIGHT_RESULT.md`](checkpoints/V0.7.24_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.25-alpha

Status: **pending local CodeX compile + Golden Deer preflight**

v0.7.25 requires one unique complete mega-container identity, canonicalizes idle/move clips for all five gait dictionaries, resolves every canonical AnimationHash to the same resource, and finite-decodes each canonical animation reference.

Build kit SHA-256: `2c83dfab76e8b11b158717517ccb6495b857bdb49e2273441200071c55756b27`

Source patch SHA-256: `ee4f341e72ac9a27d69ed6ecd6deb1ffb15c4723e5179488a38db0c8ec240387`

`ReadyForRsc7Bake` remains intentionally unchanged.


## v0.7.25 verified result — authoritative gait proof passed

```text
canonicalMappings=5/5
animationRefs=10/10
uniqueAnimations=7
decode=10/10
finite=447/447
authoritative=YES
errors=0
```

All five canonical gait mappings and all ten animation references are now proven inside one complete logical deer-normal mega resource. The RSC7 bake prerequisite is therefore satisfied.

Detailed evidence: [`checkpoints/V0.7.25_PREFLIGHT_RESULT.md`](checkpoints/V0.7.25_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.26-alpha

Status: **pending local CodeX compile + Golden Deer preflight**

v0.7.26 opens `ReadyForRsc7Bake` from the authoritative mega proof and emits a deterministic RSC7 bake manifest. It intentionally does not write the production YCD yet.

Build kit SHA-256: `85b1d94a939238b84446d43c98e9d8f85029dcd2fd1718a0a2a06152211c196e`

Source patch SHA-256: `1c125dd8c5ef4d17a382dca11cfc22089cf87123f82511fc30d260215e8b6d30`


## v0.7.26 local build — compile failure

The owner's local build failed before preflight with two `CS0103` errors because the new manifest writer referenced the local-only `AnimLeaf` helper. No v0.7.26 preflight exists. v0.7.25 remains the latest verified real run.

Detailed evidence: [`checkpoints/V0.7.26_BUILD_RESULT.md`](checkpoints/V0.7.26_BUILD_RESULT.md).

## Current source checkpoint — v0.7.27-alpha

Status: **pending local CodeX compile + Golden Deer preflight**

v0.7.27 is a compile-only hotfix: class-level `NormalizeAnimationLeaf` plus the two manifest-writer call-site replacements. The v0.7.26 bake-gate/manifest design is otherwise unchanged.

Build kit SHA-256: `a468b6bf79a739586fe7c5e34850174a3f4615b36355fabfc0ed2429dd8d104b`

Source patch SHA-256: `543b5fa8e37a0c0bd522276894f99f4bddb1f92350c366c847d25dfb5761ff23`


## v0.7.27 verified result — bake-input manifest passed

The owner's real v0.7.27 run completed with `WEIGHT PREFLIGHT SUCCESS`.

```text
canonicalMappings=5/5
animationRefs=10/10
uniqueAnimations=7
decode=10/10
finite=447/447
gaitMegaAuthoritative=YES
readyForRsc7Bake=YES
bakeManifest=YES
```

The generated manifest is internally complete, but its canonical body animation metadata exposes unresolved direct skeleton-tag coverage: q2/q3 body streams report 151 unique BoneIds with 47 direct matches and 104 missing. This means source identity is proven but production track encoding is not yet proven.

Detailed evidence: [`checkpoints/V0.7.27_PREFLIGHT_RESULT.md`](checkpoints/V0.7.27_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.28-alpha

Status: **pending local CodeX compile + Golden Deer preflight**

v0.7.28 emits a per-track RSC8 BoneId census for all seven unique canonical animations. It records direct source-tag mappings and unresolved IDs, treats numeric index equality as diagnostics only, and keeps the production bake gate closed whenever any non-zero BoneId remains unresolved.

Build kit SHA-256: `789b30877cd3a591df5bd7ca6074ca7655ef1662a7b6e5f102d11e6ae726fa6c`

Source patch SHA-256: `1464440bd5e58786e1657ebd9af66d572f2cee0554b06e0f0e6516af666a1ecc`


## v0.7.28 verified result — track map blocked production bake

```text
animations=7/7
tracks=699
zero=23
directTagTracks=256
unresolvedTracks=420
directTagIds=47
unresolvedIds=104
indexCandidates=0
trackMapAuthoritative=NO
readyForRsc7Bake=NO
errors=0
```

The authoritative gait source and bake-input manifest remain valid. Production encoding is blocked specifically because 104 non-zero RSC8 BoneIds have no proven mapping to the preserved 311-bone skeleton.

Detailed evidence: [`checkpoints/V0.7.28_PREFLIGHT_RESULT.md`](checkpoints/V0.7.28_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.7.29-alpha

Status: **pending local CodeX compile + Golden Deer preflight**

v0.7.29 classifies the 104 unresolved IDs by occurrence, TypeId, TrackId, canonical-animation set membership, identical-set relationships and contiguous numeric clusters. No production mapping is promoted and no RSC7 YCD is written.

Build kit SHA-256: `9090ac7838e0709cc3a6a50077a404fd6fad83bab39e6b5d687a25f0b64eb6c8`

Source patch SHA-256: `f10796945d72869dfcdd1ffbf0791e9091b12947f8cadd5389003673acb40398`


---

## v0.7.28-alpha — track-map preflight — verified

- Real Golden Deer run completed with `WEIGHT PREFLIGHT SUCCESS`.
- 7/7 canonical animations inspected, 699 tracks total.
- 23 zero/special tracks, 256 direct-tag tracks.
- 420 unresolved tracks across 104 unique non-zero BoneIds.
- SourceIndex candidates: 0.
- Production gate correctly closed: `trackMapAuthoritative=NO`, `ReadyForRsc7Bake=NO`.
- Bake-input manifest remained valid.
- Detailed evidence: `docs/checkpoints/V0.7.28_PREFLIGHT_RESULT.md`.

## v0.7.29-alpha — RSC8 BoneId semantic probe — pending local validation

- Diagnostic-only namespace/remap investigation.
- Runtime Rsc8Skeleton/Piece object graph is included.
- No guessed mapping is promoted.
- No production YCD is written.

Build ZIP SHA-256: `7632f8331ef98a1118d37413a5882a3d5e8e6a054ae91f5a6620c7757a4218f4`  
Patch SHA-256: `2627c86d293ae8d765d8e759f96a7420c84c7c5393889d7dd0876165cb1accc9`

Snapshot: `snapshots/v0.7.29-alpha/README.md`.


---

## v0.7.29-alpha — RSC8 BoneId semantic probe — verified

- Real Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- 104 unresolved IDs remained; 17 contiguous ranges / 5 signatures.
- Byte-swap, high-bit and byte-swap+high-bit transforms all produced 0 source-tag matches.
- Targeted composite runtime graph search visited 5,964 nodes and found 0 unresolved-ID hits.
- The large body signature `0xE40287B8` carries 151 unique non-zero BoneIds: 47 direct + 104 unresolved.
- Production bake remains correctly blocked.

Detailed evidence: `docs/checkpoints/V0.7.29_PREFLIGHT_RESULT.md`.

## v0.7.30-alpha — original seed RSC8 BonesMap probe — pending local validation

- Tests the original seed skeleton's native `BonesMap` before MetaPed composite rebuilding.
- Exact native-map hits are linked back to the 311-bone composite by native tag/name.
- Diagnostic/proof-only; does not alter production bake readiness.
- No production YCD is written.

Build ZIP SHA-256: `eaf042e9900f6c1342e4637967508717bc1eb77ad2aa8c6930cbd28fef50a188`  
Patch SHA-256: `90cea2a5375ccffb7864dc465d185039b0bbf75817ca1b1222b6c53063a5c63e`

Snapshot: `snapshots/v0.7.30-alpha/README.md`.


---

## v0.7.30-alpha — seed BonesMap probe — verified

- Real Golden Deer run completed with `WEIGHT PREFLIGHT SUCCESS`.
- Seed IR/runtime skeleton: 150 bones.
- Seed `BonesMap`: 150 entries, 150/150 keys equal native tags.
- Previously unresolved animation IDs resolved by seed BonesMap: **0/104**.
- Remaining unresolved: 104.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.30_PREFLIGHT_RESULT.md`.

## v0.7.31-alpha — RSC8 mapping namespace / MappingBlock probe — pending local validation

- Proves the complete `TypeId=1, TrackId=1` body-rotation namespace cardinality.
- Compares 150 rotation IDs to 150 seed native tags as complete sets.
- Deep-inspects seed/composite `MappingBlock` and `BoneTags`, including non-public members and raw bytes.
- No guessed remap is promoted; no production YCD is written.

Build ZIP SHA-256: `07dd6742fe6a3dfe8224ca449e888f80e608d70fe4c09b252d52fa32cb580376`  
Patch SHA-256: `019d1d40a2da6b0c5e9789d1684ee1fb41609cacce7c54d831e0e5bd1d0c9ef1`

Snapshot: `snapshots/v0.7.31-alpha/README.md`.


---

## v0.7.31-alpha — mapping namespace probe — verified

- Real Golden Deer run completed with `WEIGHT PREFLIGHT SUCCESS`.
- Body rotation namespace: 150 unique IDs.
- Seed native BonesMap: 150 entries.
- Shared identifiers: 46.
- Rotation-only IDs: 104.
- Seed-only IDs: 104.
- MappingBlock/BoneTags direct unresolved-ID hits: 0/104 after 4,895 visited nodes.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.31_PREFLIGHT_RESULT.md`.

## v0.7.32-alpha — mapping structure / permutation probe — pending local validation

- Deep-inventories MappingBlock and all 211 BoneTags entries.
- Captures integral arrays and searches 150-entry permutations/windows.
- Scores direct/inverse mappings against all 46 shared identifiers as anchors.
- No candidate is promoted in this checkpoint.
- No production YCD is written.

Build ZIP SHA-256: `2daedc5a597016f0dcd236ff95fb0e82f70ab324baa725574bfdf8ef6bb693f7`  
Patch SHA-256: `fda7a47bb43303b26201e364679833fc230eff30570e818d71a216520bff10d6`

Snapshot: `snapshots/v0.7.32-alpha/README.md`.


---

## v0.7.32-alpha — mapping structure / permutation probe — verified

- Real Golden Deer run completed with `WEIGHT PREFLIGHT SUCCESS`.
- 150 body rotation rows / 150 seed bones / 46 shared anchors.
- 4 integral vectors and 4 complete permutation interpretations found.
- Best candidate matched only 1/46 anchors.
- The simple MappingBlock permutation hypothesis is rejected.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.32_PREFLIGHT_RESULT.md`.

## v0.7.33-alpha — animation-rig skeleton census — pending local validation

- Searches real RDR2 YFT skeleton namespaces for the 150 canonical body rotation IDs.
- Raw-prefilters distinctive alternate IDs before PiecePack loading.
- Reports exact rotation coverage and 104-alternate-ID coverage.
- No result is promoted in this checkpoint.
- No production YCD is written.

Build ZIP SHA-256: `2ec96cc533132845de401ce68a95f046ae2569296975c31246151380030bc65f`  
Patch SHA-256: `d5f190253f73a2e63c179a41cf3bfead2b6b74bfbdb4d96fb928ad3ad3aaccca`

Snapshot: `snapshots/v0.7.33-alpha/README.md`.


---

## v0.7.33-alpha — global YFT animation-rig skeleton census — verified

- Real Golden Deer run completed with `WEIGHT PREFLIGHT SUCCESS`.
- All 10,024 RDR2 YFT entries scanned; 6.225 GB raw inspected.
- 8,060 candidate skeletons loaded.
- Best real skeleton matched 48/150 canonical rotation IDs and only 4/104 alternate IDs.
- Perfect 150/150 candidates: 0.
- Standalone YFT animation-rig skeleton hypothesis rejected.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.33_PREFLIGHT_RESULT.md`.

## v0.7.34-alpha — animation BoneId name census — pending local validation

- Collects exact BoneId -> BoneName / ParentName evidence across real RDR2 YFT skeletons.
- Calibrates against all 46 known direct-tag anchors.
- Links alternate IDs only through exact names to unique seed-only deer bones.
- Reports ambiguity, target collisions, unique bijection links and remaining IDs.
- No fuzzy/positional mapping is promoted.
- No production YCD is written.

Build ZIP SHA-256: `4860f8d4e8719509822ad3c5e857cb55f4e57e86bad419971ea302efd2180784`  
Patch SHA-256: `bf520a65bd06333131d6815f2352495d543fdbe03e40c04e076e3abb50505569`

Snapshot: `snapshots/v0.7.34-alpha/README.md`.


---

## v0.7.34-alpha — animation BoneId name census — verified

- Real Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- All 10,024 YFT skeletons inspected.
- Known direct-tag anchors: 46/46 exact-name calibration.
- Alternate IDs observed in YFT skeletons: 48/104.
- Exact alternate -> deer seed-only name links: 0/104.
- Ambiguity/collisions: 0, but all 104 alternate IDs remain unresolved.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.34_PREFLIGHT_RESULT.md`.

## v0.7.35-alpha — RDR2 runtime BoneId -> bone-index proof — pending validation

- Golden Deer preflight generates input JSON, a ScriptHookRDR2DotNet-V2 Story Mode probe script, and runtime instructions.
- Live `A_C_Deer_01` is queried with `PED.GET_PED_BONE_INDEX` for all 150 canonical rotation IDs.
- 46 known anchors are checked against expected composite indexes before alternate results can be trusted.
- 104 alternates and sentinel IDs are recorded.
- Runtime result is evidence-only; production bake remains blocked until the returned JSON is reviewed.

Build ZIP SHA-256: `b56f1abba256ba390d3890065ef8247c13cdc8c22d31c56bc88b0f4ead7a6ee7`  
Patch SHA-256: `43a3a39258b895fb2ce3abcc6cb9ce7f40d96dfd9b5fc1af42f43fdd26f24303`

Snapshot: `snapshots/v0.7.35-alpha/README.md`.


---

## v0.7.35-alpha — runtime probe package — verified preflight

- Real Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Generated the Story Mode runtime probe package for all 150 canonical rotation BoneIds.
- Embedded anchors: 46; alternates: 104.
- Runtime execution has not yet been performed.
- Production bake remains blocked until the returned RDR2 bone-index JSON is reviewed.

Detailed evidence: `docs/checkpoints/V0.7.35_PREFLIGHT_RESULT.md`.


---

## v0.7.35-alpha — Story Mode runtime BoneId proof — verified

- Live `A_C_Deer_01` runtime query completed.
- Known anchors: 46/46 exact expected composite indexes.
- Alternate IDs resolved: 0/104.
- All invalid sentinels returned -1.
- All 104 alternate IDs also returned -1.
- Direct CPed bone-tag lookup hypothesis rejected.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.35_RUNTIME_RESULT.md`.

## v0.7.36-alpha — animation position-signature probe — pending local validation

- Evaluates Type0/Track0 position-like channels at 3 frames.
- Calibrates against known seed-bone positions first.
- If calibration passes, reports static unique nearest candidates for alternate IDs.
- No candidate is promoted to production mapping in this checkpoint.
- No production YCD is written.

Build ZIP SHA-256: `83b286bf68a890775834cc0f5845bdb6e3d430fca6aca9c3a619103a855daf55`  
Patch SHA-256: `2d70956e8c41e24665cebe09307ad39cbe5111868d03efe233cbe616e0d0a3f6`

Snapshot: `snapshots/v0.7.36-alpha/README.md`.


---

## v0.7.36-alpha — animation position-signature probe — verified

- Real Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- 113 Type0/Track0 rows.
- Strict 1 mm calibration: 5/8 anchors.
- 103/104 alternate IDs have position rows, and all 103 are static at the sampled frames.
- Independent nearest-neighbour bridge produced no promotable mapping.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.36_PREFLIGHT_RESULT.md`.

## v0.7.37-alpha — global position assignment probe — pending local validation

- Excludes root motion from position calibration.
- Calibrates seven non-root anchors at 2.5 mm.
- Solves the full 103x104 position set as a one-to-one Hungarian assignment.
- Reports residuals, nearest-vs-forced assignments, geometric ambiguity, missing alternate and unmatched seed bones.
- No mapping is promoted; no production YCD is written.

Build ZIP SHA-256: `379fa8954fb290abd1be0ca7396b3f072941fd8c83c2047d36d147e736677767`  
Patch SHA-256: `0bc24d856a8c12f194041a00147acaa7d2a67be5581e526f1d72d5f2ae60f5af`

Snapshot: `snapshots/v0.7.37-alpha/README.md`.


---

## RedM runtime-lab pivot — 2026-09-19

RedM is now the active controlled runtime lab. Story Mode remains useful as original-RDR2 AI ground truth.

Verified on the owner's real RedM server:
- NUI menu works;
- Player -> A_C_Deer_01 persists;
- Restore Player works.

v0.2.1 capture failed with `Reliable network event size overflow: ctb_lab:saveChunk`.

Current v0.2.2 replaces capture chunks with latent events, 10-frame chunks and compact bone arrays. Real recording retest is pending.

Canonical continuation instructions: `docs/CURRENT_HANDOFF.md`.
Detailed checkpoint: `docs/checkpoints/REDM_LAB_V0.2.2_STATUS.md`.


## RedM v0.2.2 real capture verification

- 20/20 latent chunks valid.
- 200 contiguous frames (0..199).
- 150 bones/frame; 30,000 finite bone samples.
- Previous reliable-event overflow is resolved.
- Target cadence 20 Hz measured 16.505 Hz.
- v0.2.3 is the current absolute-deadline scheduler hotfix.

See `docs/checkpoints/REDM_LAB_V0.2.2_CAPTURE_RESULT.md`.


## RedM v0.2.4 verified baseline

- exactly 3 session files;
- complete=true;
- frames 431/431;
- chunks 44/44;
- 150/150 bones;
- zero invalid/non-finite bone samples;
- effective cadence 20.0047 Hz;
- mean delta 49.988 ms; median 50 ms.

v0.2.4 is the known-good RedM capture baseline.

See `docs/checkpoints/REDM_LAB_V0.2.4_CAPTURE_RESULT.md`.


## RedM v0.3.1 restore regression / v0.3.2 hotfix

Real v0.3.1 test:
- Hard Restore did not produce a visible human.
- v0.3.1 is not verified.

Current source:
- v0.3.2 visible-human restore hotfix;
- applies human outfit preset 0 after model swap;
- refreshes ped variation and alpha/visibility state;
- runtime retest pending.

v0.2.4 remains the verified RedM capture baseline.


## v0.3.2 restore verified

Owner confirmed Hard Restore Player now returns a visible normal human after Player -> Deer.

The invisible-human restore regression is closed.

Next: Ambient Native Deer Observer capture.


## v0.3.3 Research Utilities

Source ready; runtime test pending.

- selected-target ESP marker;
- exact target X/Y/Z + distance in NUI;
- research weapon set;
- research horse + auto-mount;
- research horse cleanup.

These are lab utilities only and must not be confused with native AI evidence.


## v0.3.3 runtime result / v0.3.4 hotfix

Real v0.3.3 owner log proved ESP toggling and Ambient Native Deer observer selection, and the weapon callback reported 23/23 attempted without a Lua error.

Research Horse failed repeatedly with:

```text
attempt to call a nil value (global 'createPedRdr')
```

Archive inspection proved this is a Lua declaration-order bug: `createPedRdr` existed, but its local declaration was below `spawnResearchHorseAndMount`.

v0.3.4 moves the unchanged helper above all call sites. Source/order verification passed; real RedM horse retest is pending.

ZIP SHA-256: `f37cc22fbd21348f682ffc5d8e3d179b3ea68e69b47da6deb2d104dd65b5788d`

Patch SHA-256: `09e3aeefda7406c854a7af04eb84bf58a958d9ddf5870fed16ca6bf3ef3083a0`

See `docs/checkpoints/REDM_LAB_V0.3.4_CREATEPED_SCOPE_HOTFIX.md`.


## RedM Lab v0.3.5 — Skeleton + Map ESP / Full Research Arsenal

Source ready; real RedM validation pending.

Changes:
- selected target attached map/radar animal blip;
- 150-bone screen-space NUI skeleton overlay;
- no LOS gating for overlay visibility, so it remains drawn through occluders while the entity is streamed;
- large black ESP information HUD;
- Ambient scan radius 500 m;
- 123 unique weapon/held-item names with runtime validity filtering;
- preferred RedM `GiveWeaponToPed_2` grant path;
- 42 ammo-type refill names;
- detailed grant result counters.

Static validation:
- JS syntax PASS;
- deer profile JSON PASS;
- 123/123 weapon catalog unique;
- 42/42 ammo catalog unique;
- v0.3.4 Horse scope fix preserved.

Runtime caveat: target tracking cannot continue after RedM stops streaming the Ambient Deer entity.

ZIP SHA-256: `cfe0c1d97db4a7acc1de697df0382824b60b25e047de7658c807241cb04d476c`

Local exact patch SHA-256: `a8a327397f8a1ac84c21aad1821a4e055bf12cd59a9f1643746408cc2627de0e`

See `docs/checkpoints/REDM_LAB_V0.3.5_SKELETON_MAP_ESP_ARSENAL.md`.


## RedM v0.3.5 visual test / v0.3.6 hotfix

Real screenshots prove v0.3.5 resolves and renders 150/150 Deer bones, but the all-parent-link visualization is too dense around the torso. Owner also reports the full-map blip is not functioning as desired.

v0.3.6:
- preserves full 150-bone recording;
- renders a clean anatomical subset for ESP only;
- uses a moving coordinate `blip_animal`;
- forces display mode 3 for radar + full map;
- refreshes target coordinates every 100 ms;
- hides NUI ESP/HUD while Pause/full Map is open.

ZIP SHA-256: `a0b33947b5c144f5d19c2367abcc19d40f660a483ff19498ba29c6609d6914ea`

See `docs/checkpoints/REDM_LAB_V0.3.6_MAP_CLEAN_SKELETON_HOTFIX.md`.


## RedM v0.3.6 full-map failure / v0.3.7 hotfix

Owner screenshots:
- gameplay clean anatomical Skeleton: PASS;
- 150/150 bone resolution: PASS;
- full-map NUI isolation: FAIL.

The Skeleton/HUD remained visible on the RedM full map because `IsPauseMenuActive()` alone did not identify that frontend state.

v0.3.7 additionally requires `IS_GAMEPLAY_CAM_RENDERING` before sending any Skeleton/HUD projection frame. Full map should therefore contain only the native Deer blip.

ZIP SHA-256: `be317984d65f5b2bc6e279e59df038a63e9f2c9d596636d7ff88d45d9c311f46`

See `docs/checkpoints/REDM_LAB_V0.3.7_FULLMAP_OVERLAY_GUARD.md`.


## RedM v0.3.7 gameplay ESP regression / v0.3.8

Real screenshot confirms:
- Bone resolution: **150/150 PASS**;
- ESP toggle: ON;
- gameplay Skeleton/HUD: FAIL after v0.3.7 camera guard.

Root cause: `IS_GAMEPLAY_CAM_RENDERING` is not reliable as a mandatory positive gameplay condition in the owner's RedM runtime.

v0.3.8 uses combined state instead:
`pauseOpen OR (!gameplayCam AND radarHidden)` => hide;
otherwise => render ESP.

ZIP SHA-256: `d825444847f02695a17862509c07783a49ca83fba00346b02a1c3666ae5c35db`

See `docs/checkpoints/REDM_LAB_V0.3.8_GAMEPLAY_ESP_GUARD.md`.


## RedM Creature Lab v0.3.9 — project-primary recorder

Owner requested stopping utility expansion and returning to the main Creature Bridge blocker.

Current objective:
- solve the 104 alternate RSC8 Deer BoneIds with temporal runtime evidence.

v0.3.9 source adds:
- automatic Personal Human PED snapshot/restore;
- persistent last-known Human model across resource restarts;
- exact appearance cloning where RedM supports ClonePed APIs;
- single FREE Auto UI capture path;
- automatic IDLE/WALK/TROT/CANTER kinematic classification;
- transition + coverage tracking;
- entity quaternion;
- per-bone world position / rotation evidence;
- world quaternion;
- parent-local position;
- parent-local quaternion;
- explicit native-vs-derived rotation source;
- 5-frame latent chunks for the larger payload.

Important evidence rule:
- derived direction quaternion is swing-only and does not prove axial twist;
- kinematic locomotion labels do not prove Rockstar's internal clip identity.

Static source validation passed; real RedM runtime validation is pending.

ZIP SHA-256: `f4a31c1713423b090e9a212b6de4513bf8887ce6a7001ca47dec1342eb82c7a5`

Local exact patch SHA-256: `1531b583e72caa3fb8091a39efe9e5734c80b1aae80bebaa10cc89a3014e36b2`

See `docs/checkpoints/REDM_LAB_V0.3.9_PROJECT_PRIMARY_AUTO_CAPTURE.md`.


## RedM v0.3.9 real transform capture / v0.3.10 transport hotfix

First real project-primary dataset returned.

Runtime passes:
- Personal PED clone_exact snapshot / restore;
- Ambient Native observer;
- 150/150 Bone map;
- FREE AUTO locomotion;
- transform-rich 150-bone frame schema.

Rotation:
- native bone rotation unavailable;
- DERIVED_DIRECTION_ONLY used;
- derived twist remains non-authoritative.

Transport result:
- client expected 802 frames / 161 chunks;
- server received 775 frames / 155 chunks;
- complete=false / finalizeTimeout=true.

Received prefix:
- frames 0..774 contiguous;
- 116,250 finite bone samples;
- ~18.57 Hz effective cadence;
- IDLE/TROT/CANTER have strong coverage;
- 12 transitions.

Transform uniqueness diagnostic:
- 136 world-position trajectories;
- 137 parent-local-position;
- 139 parent-local-quaternion;
- 140 combined parent-local position+quaternion.

v0.3.10 changes:
- latent BPS 1,500,000;
- hard finalize timeout 120 s;
- drain progress every 5 s.

ZIP SHA-256: `8ed02ff90ba48620a9b4ccd1ba04bbdf98374c26df087cc7c27ff37a35b51916`

See `docs/checkpoints/REDM_LAB_V0.3.9_CAPTURE_RESULT_V0.3.10_TRANSPORT.md`.


## v0.3.10 real runtime result — freeze RedM lab iteration

Real sessions:
- 24 frames / 5 chunks complete;
- 7 / 2 complete;
- 132 / 27 complete;
- 542 / 109 long session stalled at 50 / 10 and timed out.

The long-session upload behavior is consistent with latent-transfer queue saturation. A future lab-only fix should use ACK-gated single-flight chunk transfer.

Project decision: use the prior contiguous v0.3.9 775-frame transform dataset and return to CodeX now.

Next source checkpoint: **v0.7.38-alpha temporal rotation fingerprint export**.
No mappings promoted; production bake remains blocked.

See `docs/checkpoints/REDM_LAB_V0.3.10_RESULT_FREEZE_AND_V0.7.38_PLAN.md`.


## CodeX v0.7.38-alpha — source ready

Built from the full v0.7.37 EngineBuild baseline.

Adds an evidence-only temporal rotation fingerprint exporter for all seven authoritative canonical Deer animations.

Output:
`*.rsc8-animation-temporal-rotation-fingerprints.json`

Calibration plan:
- known direct seed-tag anchors first;
- compare source angular + swing fingerprints against the existing RedM runtime seed-bone data;
- reject temporal mapping if anchor recovery is weak;
- only then score 104 alternate IDs;
- combine temporal evidence with v0.7.37 static-position and hierarchy evidence.

No production mapping is promoted in this checkpoint.
`ReadyForRsc7Bake` remains blocked.

Build ZIP SHA-256: `02867910f6d5ea80c6ff37e172ab55dc3ad572544aace493f2f4ff7f09cfa2cc`

Patch SHA-256: `bbdd7d02eb67764eee156c7fd672d1d09127bc63b3363f3958688eebdd6f7b5b`

See `docs/checkpoints/V0.7.38_SOURCE_CHECKPOINT.md`.


## v0.7.38 real preflight / v0.7.39 correction

v0.7.38 real run:
- WEIGHT PREFLIGHT SUCCESS;
- temporal export cardinality PASS: 7 animations / 396 rotation tracks / 150 IDs / 46 anchors / 104 alternates;
- valid samples: 120,138;
- unit-like raw rotation samples: only 88,462 (73.63%).

Review found the temporal diagnostic sampled orientation rows with `EvaluateVector(frame)` and normalized raw channel values. This invalidates the v0.7.38 temporal fingerprints as BoneId solver evidence.

v0.7.39 source corrects only this decoder:
- uses `EvaluateQuaternion(int)`;
- no vector-normalization fallback;
- fingerprint format v2;
- evaluator path logged;
- no mappings promoted;
- production bake stays blocked.

Build ZIP SHA-256: `925ffd802b0ac1c89968cdbf87e481c080afc7e27ac32376952c881490c87ea4`

Patch SHA-256: `cdcf2931190da249bc50cc8dbb60342ca5432f63f261451780a4af2bb7d8b4dd`

See `docs/checkpoints/V0.7.38_PREFLIGHT_RESULT.md` and `docs/checkpoints/V0.7.39_SOURCE_CHECKPOINT.md`.


## v0.7.39 runtime result / v0.7.40 source

v0.7.39 real run:
- overall WEIGHT PREFLIGHT SUCCESS;
- temporal probe failed closed with MissingMethodException because `Rsc8AnimTrack.EvaluateQuaternion(int)` does not exist;
- temporalRotation=NO;
- no temporal artifact was accepted;
- production bake remained blocked.

v0.7.40:
- channel-aware StaticQuaternion / CachedQuaternion1 decoding;
- CachedQuaternion1 reconstructs omitted W with positive hemisphere sqrt(1-x²-y²-z²);
- fingerprint format v3;
- 46 direct anchors remain mandatory calibration gate;
- no mapping promoted.

ZIP SHA-256: `822b9d58064e9cd0814108f51dc8888683c7548c083571c46a8d56fb3cb0b942`
Patch SHA-256: `73ac67a521f93e6e8576dd7af1cb6db1cf1125b96046261e2bc83085557fa7fc`

See `docs/checkpoints/V0.7.39_PREFLIGHT_RESULT.md` and `docs/checkpoints/V0.7.40_SOURCE_CHECKPOINT.md`.


## v0.7.40 runtime result / v0.7.41 source

v0.7.40 real run:
- overall WEIGHT PREFLIGHT SUCCESS;
- CachedQuaternion1 path reached;
- failed closed on track 54 with XYZ norm^2=1.0002022681576432;
- temporalRotation=NO;
- production bake remained blocked.

v0.7.41:
- finite CachedQuaternion1 required;
- <=1.0 normal +W reconstruction;
- 1.0..1.001 quantization overshoot projected to unit boundary;
- >1.001 fails closed;
- clamp count/max norm diagnostic added;
- fingerprint format v4;
- 46 anchors remain mandatory calibration gate;
- no mapping promoted.

ZIP SHA-256: `a333a399ae1ebb6b481e550199f450fa80fe87cc47e58ea098316ff35645bd03`
Patch SHA-256: `22fb45c97a31a61b938e0f8f36edf6c5ae666bd563933d136f5d4c43a1b4348c`

See `docs/checkpoints/V0.7.40_PREFLIGHT_RESULT.md` and `docs/checkpoints/V0.7.41_SOURCE_CHECKPOINT.md`.


## v0.7.41 real preflight / v0.7.42 source

v0.7.41 real run:
- overall WEIGHT PREFLIGHT SUCCESS;
- temporal quaternion export PASS;
- validQ 120,138/120,138;
- unitLike 120,138/120,138;
- quatDecoder=YES;
- cachedClamps=23;
- 150 IDs = 46 anchors + 104 alternates.

Important result:
all 104 alternate rotation tracks are static in the full-body canter/trot streams. Temporal motion cannot independently identify them.

v0.7.42 source:
- static decoded quaternion vs seed local-rest quaternion probe;
- direct/inverse convention calibration on static known anchors;
- anchor top-1/top-3 rank evidence;
- rotation-only 104x104 Hungarian diagnostic;
- top-5 candidates + ambiguity reporting;
- no mapping promotion;
- production bake remains blocked.

ZIP SHA-256: `881b4c70deb31e45644022cd3df351e4b9a96b8a79e5f824cf6d407d3894c5d8`
Patch SHA-256: `c06eb572c48d0ed8d0cfbdd8681a8c8a0ec0bb084581ca972d95c366e7e40b67`

See:
- `docs/checkpoints/V0.7.41_PREFLIGHT_RESULT.md`
- `docs/checkpoints/V0.7.42_SOURCE_CHECKPOINT.md`


## v0.7.42 real result / v0.7.43 source

v0.7.42:
- static quaternion convention calibrated to seed local rest rotation;
- 9 static direct anchors: 3 top-1 / 9 top-3;
- median angle 0.0112929 deg;
- 104/104 static alternates;
- rotation-only Hungarian: 104 assigned / 10 assigned-nearest / 54 ambiguous.

Position/rotation independence:
- 103 rows overlap;
- position-only vs rotation-only assignment agreement: 2;
- independent-best agreement: 5.

v0.7.43:
- rank-normalized position + rotation fusion;
- fusion weight selected only on direct anchors;
- 104x104 Hungarian diagnostic;
- strict high-confidence diagnostic subset;
- 0xF9A0 rotation-only due missing position;
- no hierarchy hard cost yet;
- no mapping promotion;
- production bake remains blocked.

ZIP SHA-256: `8195cccd358e03ec61830ae5a13c41e25118b918db47ba69befc8361c5dd289d`
Patch SHA-256: `645d52704dc6e85b7e84fd909b5de4da8f187bdbdbcbfc41dfa27b33e88e65fe`

See:
- `docs/checkpoints/V0.7.42_PREFLIGHT_RESULT.md`
- `docs/checkpoints/V0.7.43_SOURCE_CHECKPOINT.md`


## v0.7.43 build failure / v0.7.44 hotfix

v0.7.43 did not compile:
- CS0128 duplicate local `PositionDistance`;
- CS1503 Vector4 -> BoneIR mismatch.

v0.7.44 fixes only the helper collision by renaming the Vector4/Vector4 helper to `VectorPositionDistance`.

No solver semantics changed.
ReadyForRsc7Bake remains NO.

ZIP SHA-256: `ba15f7ced6eca2efa7eb6826f2ed8501999a9b02e6196d79c0a8a734c689ac81`
Patch SHA-256: `90c64ee491b924a870a05333844d3e5d8e98cc936bcd823e1094753b3d1d3ded`


## v0.7.44 runtime result / v0.7.45 artifact management

Combined static result:
- anchor top1 4/6; top3 6/6;
- weights 0.5 / 0.5;
- assigned 104;
- assignedBest 7;
- ambiguous 68;
- highConfidence 0.

No authoritative mapping promoted.

v0.7.45 reduces file clutter by bundling research diagnostics into one ZIP and deleting loose copies by default.

ZIP SHA-256: `45db0d3d83726058fcd656c193ff447dcd085eb6a046872d5f98bf646e602d79`
Patch SHA-256: `76a557d84b6e2d9d4e228bd9f956160c311fdee1f713898e02f10804ee710640`


## v0.7.45 accepted / v0.7.46 source

Compact output: PASS (17 diagnostics -> one 1.93 MiB research bundle).

Combined transform remains diagnostic only:
- 4/6 top-1 anchors;
- 6/6 top-3;
- 104 assigned;
- 68 ambiguous;
- 0 strict high-confidence.

Research direction changed: stop transform-weight tuning and search for the explicit animation-rig namespace remap.

v0.7.46 adds:
`*.rsc8-animation-namespace-resource-census.json`

The new report is included in the compact bundle.

No mappings promoted.
Production bake remains blocked.

ZIP SHA-256: `a482e6294d6074cbf45ea5fc2a57a503444b355857ab549f5f01ebc863b850f4`
Patch SHA-256: `07d454c5eb2cdc8334f7038ccda97d7ac4b4277aab732d3edb536ed1513dd244`

See:
- `docs/checkpoints/V0.7.45_RESULT_V0.7.46_NAMESPACE_SEARCH.md`
- `docs/checkpoints/V0.7.46_SOURCE_CHECKPOINT.md`

## v0.7.46 pre-build gate — VERIFIED

Owner ran the mandatory delta gate on commit `0bfb10608160878b2198507739a78570717316a2` with exit code 0.

Verified:
- immutable baseline `3cf856c` preserved;
- exact reviewed v0.7.46 patch preserved;
- reconstructed delta limited to the approved 8 paths / 3 functional files;
- no mapping promotion;
- `ReadyForRsc7Bake` assignment unchanged and remains NO;
- namespace census output wired into producer + compact bundle.

v0.7.46 is now **CLEARED FOR BUILD**. Build and Golden Deer preflight have not yet been run.


## v0.7.46 first build failure / CS0103 hotfix

Owner reconstructed v0.7.46 successfully from GitHub, then the real CodeX build failed before Golden Deer on commit `e065ad726ac21401bfdcb19ee0e1c3a3a3bc477b`:

```text
Rdr2AnimationDiscoveryProbe.cs(11048,131): CS0103 prefilter does not exist in the current context
```

v0.7.45 protected source remained unchanged and AssetBrowser was restored.

Root cause is confined to the new namespace-census startup log. The corrected patch replaces the invalid out-of-scope `prefilter.Length` reference with in-scope prefilter configuration values. Solver semantics and the bake gate are unchanged.

Corrected patch SHA-256: `57287261999c8db0be5eccf3d94e496e955ffb01bae0af54db44006becd2bc95`

State:
- corrected v0.7.46 source: READY;
- pre-build delta gate: MUST BE RERUN;
- build: NOT CLEARED until gate passes again;
- Golden Deer: NOT RUN;
- ReadyForRsc7Bake: NO.


## v0.7.46 corrected-gate false positive

The first rerun after the CS0103 source hotfix passed reconstruction, exact eight-file delta, patch hash, manifest safety, ReadyForRsc7Bake invariance, and output wiring, then stopped on a gate-only false positive.

Cause: the gate searched the entire probe file for `prefilter={prefilter.Length:N0}`. That token is legitimate in the older verified v0.7.45 animation-rig skeleton census method. The corrected v0.7.46 namespace-resource census method does not contain that invalid reference.

Gate assertion is now method-scoped to `WriteRsc8AnimationNamespaceResourceCensus`.

State:
- v0.7.45 baseline: unchanged / VERIFIED;
- v0.7.46 corrected source patch: unchanged;
- build: still blocked until gate rerun passes;
- Golden Deer: not run;
- ReadyForRsc7Bake: NO.


## v0.7.46 corrected pre-build gate — VERIFIED

Owner reran the mandatory delta gate after the method-scoped false-positive fix.

Result:
- corrected patch SHA-256 `57287261999c8db0be5eccf3d94e496e955ffb01bae0af54db44006becd2bc95`;
- exact approved eight-file delta;
- v0.7.45 protected state unchanged;
- CS0103 regression removed from the namespace census method;
- mapping promotion disabled;
- ReadyForRsc7Bake remains NO.

v0.7.46 is now CLEARED FOR BUILD. Golden Deer has not yet been run.


## v0.7.46 build + namespace result — B

Owner reconstructed from GitHub and completed a real CodeX build successfully at `cfaa71e`.

The Golden Deer namespace census completed with 0 census errors:
- 111,030 candidate entries;
- 11,865 files / 2.1475 GB scanned;
- 5,868 raw-hit files;
- 5,867 dual-namespace files;
- scan truncated at the 2 GiB budget.

Best ranked deer-specific file: `a_c_deer.yed` with 30/46 anchor identity but only 5 paired alternates and 31 conflicts.

Full-namespace YCDs exist, but their pair structures remain conflict-heavy. No authoritative 104-ID remap was found.

Classification: **B — strong but incomplete/ambiguous evidence-only**.

No mapping promoted. `ReadyForRsc7Bake=NO`. Production bake remains blocked.

See `docs/checkpoints/V0.7.46_BUILD_AND_NAMESPACE_RESULT.md`.

---

## v0.7.47 source checkpoint — 2026-09-21

**Stage:** SOURCE COMMITTED / BUILD PENDING / GOLDEN DEER PENDING

- Source/gate ancestry through: `83981a1d3520599ab3e68b59d7f0392162895488`
- Base checkpoint: `v0.7.46-alpha`
- Patch SHA-256: `c3b266fd4def4216bbe50574753ed602c5f3fc6e4fffd3e2bfbfeb4a96641213`
- Probe: typed RSC8 YED expression bridge
- Independent paths: RSC7-style flag adjacency + RSC8 ExpressionOpBone TrackIndex/BoneId
- Calibration: 46 direct anchors
- Alternates: 104, evidence-only
- Mapping promotion: **NO**
- ReadyForRsc7Bake: **NO**
- Production RSC7 bake: **BLOCKED**

The v0.7.46 raw namespace census remains historical evidence and is not widened further. v0.7.47 must first pass the committed pre-build delta gate and real owner CodeX build; only then should the Golden Deer typed report be classified.

## v0.7.47 pre-build gate — VERIFIED

Owner executed the committed v0.7.47 delta gate.

Result: **PASS**

- canonical patch SHA verified;
- exact eight-file EngineBuild delta verified;
- v0.7.45 protected state unchanged;
- v0.7.46 checkpoint state unchanged;
- `ReadyForRsc7Bake` assignment unchanged;
- typed YED parser + independent alias/OpBone paths present;
- strict 46-anchor calibration gate present;
- compact research bundle includes the typed-expression report.

Current stage: **CLEARED FOR BUILD / GOLDEN DEER PENDING**.

Mapping promotion remains disabled. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains blocked.

## v0.7.47 real owner build — VERIFIED

Owner pulled repository head `c42ff796ed750a7512dfef6f91860e498d3b7655`, reconstructed v0.7.47 and ran `BUILD_ENGINE.bat`.

Result: **BUILD SUCCESS**

Verified:

- CodeX.Core built
- CodeX.Games.GTA5 built
- CodeX.Games.RDR2 built
- CodeX.Games.CreatureBridge built
- EngineHost win-x64 published
- `weight-preflight` command present
- temporary AssetBrowser customization restored after build

Warnings are non-blocking:
NETSDK1138 for net7.0-windows EOL and CS8321 for two unused local helper functions.

Current stage: **BUILD VERIFIED / GOLDEN DEER PENDING**.

No scientific result is assigned yet. Mapping promotion remains disabled. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains blocked.

## v0.7.47 Golden Deer typed-expression result — VERIFIED / C

Golden Deer v0.7.47 completed successfully and the compact research bundle was reviewed.

Typed-expression scan:
- YED files loaded: 797/797
- parse errors: 0
- scan truncated: NO
- ExpressionOpBone valid TrackIndex: 1,041,212/1,041,212

High-bit alias path:
- 40/46 comparable direct anchors
- 34 conflicting direct anchors
- Full46 calibration: FAIL
- alternate rows: 1/104

ExpressionOpBone path:
- 44/46 comparable direct anchors
- 44 identity-only / 0 conflicts
- Full46 calibration: FAIL
- alternate rows: 0/104

Cross-path alternate agreement cannot be established because there are 0 comparable unique alternates.

Classification: **C — typed-expression remap hypothesis rejected**.

The OpBone result is a strong internal-consistency result, not a namespace bridge: OpBone and indexed ExpressionTrack preserve the same BoneId/Track/Format.

The authoritative gait source remains proven, but 104 non-zero animation BoneIds remain unresolved. No mapping is promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

See `docs/checkpoints/V0.7.47_BUILD_AND_TYPED_EXPRESSION_RESULT.md`.

## v0.7.48 source checkpoint — GATE PENDING

Checkpoint: **Typed Frame-Filter Binding Probe**

Base: `v0.7.47-alpha`

Patch SHA-256:
`1feb4d369fc6799ebffe08136b0cace0cb6a294335f772417a41e7501e0b7b20`

The probe parses typed YFD `Rsc8FrameFilterDictionary` records and tests only exact case-insensitive `Rsc8FrameFilterTrackIdIndex.Unknown_08h == seed bone Name` candidate identity.

Scientific constraints:
- mandatory 46/46 direct-anchor calibration;
- fuzzy matching disabled;
- ordinal pairing disabled;
- 104 alternates evidence-only;
- no mapping promotion.

Infrastructure committed:
- `patches/v0.7.48/creaturebridge.incremental.patch`
- `patches/v0.7.48/manifest.json`
- `docs/checkpoints/V0.7.48_TYPED_FRAME_FILTER_BINDING_SOURCE.md`
- `docs/checkpoints/V0.7.48_EXECUTION_CONTRACT.md`
- `scripts/verify-v0748-delta.ps1`
- reconstruction script supports v0.7.48.

Current stage: **SOURCE COMMITTED / PRE-BUILD GATE PENDING / BUILD PENDING / GOLDEN DEER PENDING**.

`ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.48 pre-build gate — VERIFIED

Owner executed the committed v0.7.48 delta gate on repository head `c356a004cc3fc28f9ca2d34e542cd96d46d35afa`.

Result: **PASS**

- canonical patch SHA verified;
- exact eight-file delta verified;
- v0.7.45, v0.7.46, and v0.7.47 protected state unchanged;
- manifest safety contract passed;
- reconstructed v0.7.48 vs v0.7.47 delta passed;
- `ReadyForRsc7Bake` assignment unchanged;
- typed YFD parser, exact-label binding path, strict 46-anchor gate, and compact bundle wiring verified.

Current stage: **CLEARED FOR OWNER BUILD / GOLDEN DEER PENDING**.

No mapping is promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.48 real owner build — VERIFIED

Owner reconstructed v0.7.48 from GitHub head `d83de0cc3eda217ab5d042b5f2afb088348196ed` and ran `BUILD_ENGINE.bat`.

Result: **BUILD SUCCESS**

- CodeX.Core: PASS
- CodeX.Games.GTA5: PASS
- CodeX.Games.RDR2: PASS
- CodeX.Games.CreatureBridge: PASS
- EngineHost win-x64: PASS
- `weight-preflight`: verified present
- build duration: 11.7 s
- warnings: 5, non-blocking

Current stage: **BUILD VERIFIED / GOLDEN DEER PENDING**.

No scientific result has been assigned to the typed frame-filter hypothesis yet. Mapping promotion remains disabled. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.48 Golden Deer typed frame-filter result — VERIFIED / C

Golden Deer v0.7.48 completed successfully.

Typed frame-filter scan:
- files: 20/20 loaded
- parse errors: 0
- filters: 360
- entries: 22,377
- target-namespace entries: 7,610
- non-empty labels: 4
- exact seed-name labels: 0

Calibration:
- all-tracks exact-label path: 0/46 comparable anchors, Full46 FAIL, 0/104 alternate rows
- Track==1 control: 0/46 comparable anchors, Full46 FAIL, 0/104 alternate rows

Classification: **C — exact-label typed YFD frame-filter bridge rejected**.

The deer mammal frame filters contain all 46 shared direct IDs but no alternate animation IDs, so they do not expose the missing 104-ID bridge tested here.

Track map remains non-authoritative with 104 unresolved non-zero BoneIds. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

Next research action: run the generated Story Mode `PED.GET_PED_BONE_INDEX` runtime probe and require 46/46 anchor exact calibration before evaluating alternates.

See `docs/checkpoints/V0.7.48_BUILD_AND_FRAME_FILTER_RESULT.md`.

## v0.7.48 post-result correction — legacy runtime probe not a new path

The regenerated v0.7.35 Story Mode helper currently fails to compile under the owner's ScriptHookRDR2DotNet-V2 because it emits `Screen.PrintSubtitle(string, int)` while the installed API exposes `PrintSubtitle(params string[])`.

This does **not** invalidate any v0.7.48 evidence.

The exact runtime lookup experiment was already verified in v0.7.35:
- 46/46 direct anchors matched expected composite indexes;
- 0/104 alternate IDs resolved;
- all 104 alternates returned `-1`;
- direct CPed bone-tag lookup hypothesis rejected.

So the v0.7.48 next-action note to rerun that helper was corrected as redundant.

Current next research direction: inspect a different RSC8 animation-binding/retarget mechanism; do not widen YFD label scans or retry direct CPed BoneId lookup. No mapping promoted. `ReadyForRsc7Bake=NO`. Production bake remains BLOCKED.

## v0.7.49 research checkpoint — multi-ref Pose Matcher candidate

No v0.7.49 source patch yet.

Independent reference evidence now supports a narrow Pose Matcher investigation:

- CodeX RDR2 exposes PED `PoseMatcherName` and typed `.ypmd` resources with `Tag + Weight` feature entries plus `ClipSet + Clip + Offset + PointCloud` samples.
- pinned CodeWalker GTA5 pose-matcher format explicitly contains BoneTags, weights, and corresponding point-cloud samples.
- Sollumz_RDR has no hidden RDR2-specific YCD BoneId resolver; target animation IDs resolve against armature bone tags only.
- v0.7.35 already rejects direct CPed lookup for all 104 alternate IDs.
- v0.7.48 keeps all 104 unresolved.

Next checkpoint is intentionally structural: identify the Deer-linked YPMD, preserve raw 32-bit tags, measure exact namespace overlap and sample cardinality, and compare clip references to the authoritative Deer gait set. No ordinal pairing and no mapping promotion.

See `docs/checkpoints/V0.7.49_MULTI_REF_POSE_MATCHER_RESEARCH.md`.

`ReadyForRsc7Bake=NO`. Production bake remains BLOCKED.

## v0.7.49 source checkpoint — multi-reference typed Pose Matcher calibration

Source checkpoint committed after cross-reference review of CodeX RDR2/RSC8, pinned CodeWalker RSC7, pinned Sollumz_RDR, historical Story Mode runtime evidence, and Golden Deer namespace evidence.

Patch SHA-256:
`703961d9b32023468eb2d7976c1f8dcacf4da6ee7cbc21348a1abbb407dcc0e9`

New output:
`*.rsc8-typed-pose-matcher-namespace.json`

Safety:
- raw RDR2 YPMD tags preserved as 32-bit uint;
- low-16 truncation as evidence: disabled;
- ordinal pairing: disabled;
- numeric-nearest mapping: disabled;
- mapping promotion: disabled;
- `ReadyForRsc7Bake=NO`;
- production bake: BLOCKED.

Static repository checks passed: exact eight-path patch, reconstruction support, v0.7.48 protection, producer+bundle output wiring, direct PED PoseMatcherName access, typed YPMD parser, multi-reference tokens, and no ReadyForRsc7Bake write inside the new method.

Current stage: **SOURCE READY / PRE-BUILD GATE PENDING / BUILD PENDING / GOLDEN DEER PENDING**.

See:
- `docs/checkpoints/V0.7.49_MULTI_REF_POSE_MATCHER_RESEARCH.md`
- `docs/checkpoints/V0.7.49_TYPED_POSE_MATCHER_NAMESPACE_SOURCE.md`
- `docs/checkpoints/V0.7.49_EXECUTION_CONTRACT.md`

## v0.7.49 pre-build gate — VERIFIED / CLEARED FOR BUILD

Owner gate result: **PASS** on pulled repository head `0423876212634b07b9102a542de4d6bcc4e74ee7`.

Confirmed:
- patch SHA `703961d9b32023468eb2d7976c1f8dcacf4da6ee7cbc21348a1abbb407dcc0e9`;
- exact eight-path delta;
- historical checkpoint protection through v0.7.48;
- manifest safety;
- v0.7.48 -> v0.7.49 reconstruction;
- no `ReadyForRsc7Bake` assignment change;
- direct PED PoseMatcherName + typed YPMD parser + raw 32-bit tag preservation;
- multi-reference controls;
- research-bundle output wiring.

Stage: **BUILD PENDING / GOLDEN DEER PENDING**.

No scientific Pose Matcher result exists yet. No mapping promoted. `ReadyForRsc7Bake=NO`. Production bake remains BLOCKED.

## v0.7.49 real owner build — VERIFIED

Owner build on pulled head `6d493995021b205446b538d79f2069f14a2429fd`: **PASS**.

- CodeX.Core: succeeded
- CodeX.Games.RDR2: succeeded
- CodeX.Games.GTA5: succeeded
- CodeX.Games.CreatureBridge: succeeded
- CTB-CreatureBridge.EngineHost win-x64: succeeded
- `weight-preflight`: verified present
- build time: 11.0 s
- warnings: 5, non-blocking
- AssetBrowser customization restored

Current stage: **BUILD VERIFIED / GOLDEN DEER PENDING**.

The Pose Matcher hypothesis is still unclassified until the real Golden Deer artifact is reviewed. No mapping promoted. `ReadyForRsc7Bake=NO`. Production bake remains BLOCKED.

## v0.7.49 Golden Deer typed Pose Matcher result — VERIFIED / B

Golden Deer v0.7.49 produced a valid typed Pose Matcher report.

Key result:
- PED metadata resolves `PoseMatcherName=Deer`;
- exact linked `deer.ypmd` resolves and parses;
- linked file has 14 unique tags and all 14 exactly match real native Deer skeleton OriginalTags;
- 22/22 samples have exact point/tag cardinality;
- 0 alternate IDs and 0 seed-only tags occur in the linked resource;
- across all 155 YPMDs: 0/104 alternate hits and 0/104 seed-only hits.

Classification: **B — positive native-tag structural calibration, no direct 104-ID bridge.**

Bare Clip hashes are reused across ClipSets/species and must not be used alone as authoritative Deer sample evidence.

Current next research direction: exact `ClipSet + Clip` sample resolution for the linked Deer YPMD, followed by animation BoneId namespace inspection. Point-cloud matching is deferred until exact sample animation linkage is proven.

No mapping promoted. `ReadyForRsc7Bake=NO`. Production bake remains BLOCKED.

See `docs/checkpoints/V0.7.49_BUILD_AND_POSE_MATCHER_RESULT.md`.

## v0.7.50 source checkpoint — exact Pose Matcher sample clip resolution

Multi-reference research and source checkpoint are committed.

Scientific input from v0.7.49:
- exact `deer.ypmd` proven;
- 22 unique ClipSet+Clip sample pairs;
- 14/14 linked Pose Matcher tags are native Deer tags;
- 0/104 alternate IDs in YPMD tag lists;
- bare Clip hashes are reused and cannot identify a sample alone.

v0.7.50 therefore resolves only exact sample pairs through:
`CLIP_SETS -> dictionary/fallback -> YCD -> typed clip -> animation`.

New output:
`*.rsc8-pose-matcher-sample-clip-resolver.json`

Patch SHA:
`c08f31c019e2fe3ab7a821935a5f9a8e55981bf39b1003eaef74e8c5acf1e503`

Safety:
- bare-Clip authority=false;
- point-cloud mapping=false;
- ordinal pairing=false;
- numeric-nearest=false;
- mapping promotion=false;
- `ReadyForRsc7Bake=NO`;
- production RSC7 bake BLOCKED.

Current stage: **SOURCE READY / PRE-BUILD GATE PENDING / BUILD PENDING / GOLDEN DEER PENDING**.

See:
- `docs/checkpoints/V0.7.50_MULTI_REF_POSE_MATCHER_SAMPLE_CLIP_RESEARCH.md`
- `docs/checkpoints/V0.7.50_POSE_MATCHER_SAMPLE_CLIP_SOURCE.md`
- `docs/checkpoints/V0.7.50_EXECUTION_CONTRACT.md`

## v0.7.50 pre-build gate — PASS

Owner gate completed successfully on pulled repository head `022ceca8f933ba68993f68efcfe2379e9a40055d`.

The gate verified the canonical patch SHA, exact eight-path delta, historical checkpoint protection through v0.7.49, manifest safety, v0.7.49/v0.7.50 reconstruction, unchanged `ReadyForRsc7Bake`, exact PED-linked Pose Matcher sample-chain resolver, pair-context requirements, deferred point-cloud mapping, and compact-bundle wiring.

Current stage: **PRE-BUILD GATE VERIFIED / OWNER BUILD PENDING / GOLDEN DEER PENDING**.

No v0.7.50 scientific classification yet. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.50 build attempt 1 — infrastructure compile failure

Real owner build failed with six `CS0123` errors caused by `.Select(FormatHash)` on `ushort` sequences while the helper signature is `FormatHash(uint)`.

This is **not** a scientific hypothesis result.

Source hotfix committed:
- six occurrences -> `.Select(x => FormatHash(x))`;
- no resolver semantics changed;
- canonical patch SHA is now `c08f31c019e2fe3ab7a821935a5f9a8e55981bf39b1003eaef74e8c5acf1e503`;
- pre-build gate status reset to pending because patch bytes changed;
- gate now detects the unsafe method-group form.

Current stage: **SOURCE HOTFIX READY / PRE-BUILD GATE REVERIFY PENDING / BUILD RETEST PENDING / GOLDEN DEER PENDING**.

No mapping promoted. `ReadyForRsc7Bake=NO`. Production bake remains BLOCKED.

## v0.7.50 hotfixed gate — PASS / BUILD ATTEMPT 2 CLEARED

Owner gate rerun passed on repository head `087d5f9181e6d60916b98ecfa83637187b1ca3c8` and canonical patch SHA `c08f31c019e2fe3ab7a821935a5f9a8e55981bf39b1003eaef74e8c5acf1e503`.

The post-hotfix gate confirms the compile-regression guard and all prior scientific safety constraints.

Current stage: **PRE-BUILD GATE REVERIFIED / BUILD ATTEMPT 2 PENDING / GOLDEN DEER PENDING**.

No v0.7.50 scientific classification yet. No mapping promoted. `ReadyForRsc7Bake=NO`. Production bake remains BLOCKED.

## v0.7.50 build attempt 2 — VERIFIED

The hotfixed v0.7.50 owner build completed successfully on repository head `10d4d3f79a0e1f78ef523fd70797e386a0428bd2`.

- build: PASS
- errors: 0
- warnings: 5, non-blocking
- `weight-preflight`: verified
- EngineHost: generated
- build duration: 6.3 seconds

The earlier CS0123 compile failure is closed as infrastructure-only.

Current stage: **BUILD VERIFIED / GOLDEN DEER PENDING**.

No scientific result yet for the exact Pose Matcher sample clip resolver. No mapping promoted. `ReadyForRsc7Bake=NO`. Production bake remains BLOCKED.

## v0.7.50 Golden Deer — VERIFIED / A

The exact PED-linked Pose Matcher sample resolver succeeded.

- 22 sample rows;
- 20 exact ClipSet rows;
- 19 exact typed sample->YCD->clip->animation resolutions;
- 19 resolved samples with direct anchors;
- 19 resolved samples with alternate IDs;
- 8 samples with the complete 104/104 alternate namespace;
- 11 samples with a 2-ID alternate subset;
- 0 ambiguous exact clip matches;
- 0 resolver errors.

Classification: **A — exact Pose Matcher sample -> animation structural bridge confirmed.**

This does not yet supply the 104 alternate->native mapping. The next narrow experiment is a direct-tag-calibrated point-cloud / animation-pose bridge on the exact resolved samples.

Track map remains non-authoritative with 104 unresolved non-zero BoneIds. `ReadyForRsc7Bake=NO`. Production bake remains BLOCKED.

See `docs/checkpoints/V0.7.50_BUILD_AND_SAMPLE_CLIP_RESULT.md`.

## v0.7.51 research selected — PointCloud direct-tag calibration

No v0.7.51 source patch yet.

The next checkpoint will first calibrate the ordered Pose Matcher PointCloud against known native Deer tags and exact v0.7.50-resolved animation poses.

The planned calibration is intentionally invariant-first:
- raw ordered tags / feature weights / points / point flags / point weights;
- exact known native-tag animation pose reconstruction through CodeX hierarchy transforms;
- pairwise-distance comparison before guessing PointCloud origin/axes;
- bind-pose and fixed-order controls;
- held-out similarity-fit validation;
- point-flag stability census.

This checkpoint will not attempt a 104x104 assignment. The PointCloud only observes 12/13 native feature tags, so a perfect calibration is useful evidence but not automatically a full solver.

See `docs/checkpoints/V0.7.51_MULTI_REF_POINTCLOUD_CALIBRATION_RESEARCH.md`.

`ReadyForRsc7Bake=NO`. Production bake remains BLOCKED.

## v0.7.51 source checkpoint — READY / PRE-BUILD GATE PENDING

Canonical patch: `patches/v0.7.51/creaturebridge.incremental.patch`
Patch SHA-256: `cc975f120917fa2029083b2bd78044a7c82e5acec8eae99cb760c6bfe5bee437`
New report: `*.rsc8-pose-matcher-pointcloud-calibration.json`

Implementation uses only exact typed v0.7.50 sample contexts, preserves original RSC8 feature order, reconstructs frame-zero poses for known native tags, performs pairwise calibration first, bind/fixed-order controls, held-out Horn similarity validation, and Point.Unknown_0Ch census.

No alternate analysis/mapping, no 104x104 assignment, and no mapping promotion.

Current stage: **SOURCE READY / PRE-BUILD GATE PENDING**.

Next owner action only:
`powershell -ExecutionPolicy Bypass -File .\scripts\verify-v0751-delta.ps1`

Do not build until the gate passes. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.51 pre-build gate — VERIFIED

Owner ran the committed v0.7.51 pre-build delta gate after pulling the latest branch.

Result:

`[PASS] v0.7.51 PRE-BUILD DELTA GATE PASSED.`

Verified by the gate:
- canonical v0.7.50 source reconstructs successfully;
- canonical v0.7.51 source reconstructs successfully;
- exact v0.7.51 EngineBuild delta passes;
- protected v0.7.50 evidence remains intact;
- `ReadyForRsc7Bake` assignment remains unchanged;
- the PointCloud calibration artifact is wired into the research bundle;
- no alternate assignment solver is present in the v0.7.51 calibration block.

Current stage: **PRE-BUILD GATE VERIFIED / OWNER BUILD PENDING**.

No scientific PointCloud result exists yet. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.51 owner build — VERIFIED

Owner reconstructed the canonical v0.7.51 source and completed the real CodeX build.

Result: **BUILD SUCCESS**

- CodeX.Core: PASS
- CodeX.Games.RDR2: PASS
- CodeX.Games.GTA5: PASS
- CodeX.Games.CreatureBridge: PASS
- EngineHost win-x64: PASS
- `weight-preflight` command present
- AssetBrowser customization restored
- build duration: 10.5 s
- warnings: 5, non-blocking

EngineHost:
`F:\Project_and_myfile\Project\Github\CTB-CreatureBridge-EngineBuild-v0.7.51-alpha\Engine\CTB-CreatureBridge.EngineHost.exe`

Current stage: **BUILD VERIFIED / GOLDEN DEER PENDING**.

No PointCloud scientific classification yet. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.51 Golden Deer — EXECUTED / IMPLEMENTATION-LIMITED

Golden Deer v0.7.51 completed and emitted the PointCloud calibration report.

Observed:
- samples: 22
- successful calibration rows: 7
- distinct successful ClipSets: 5
- ordered mapping wins controls: 7/7 successful
- held-out similarity passes: 4/7
- moving samples where animation beats bind: 4/7
- aggregate direct calibration gate: **NO**

Classification: **INCONCLUSIVE / IMPLEMENTATION-LIMITED, WITH STRONG POSITIVE DIRECT-TAG EVIDENCE**.

The gate failure is not treated as a hypothesis rejection. Twelve exact sample-linked rows hit an overly narrow CachedQuaternion decoder that assumed the cached component was always omitted W. Pinned CodeX exposes `QuatIndex` and pinned Sollumz_RDR reconstructs the cached component at that index. v0.7.51 also evaluated global animation frame zero instead of preserving the exact clip's own `StartTime`.

Three successful rows produced near-identity direct-tag PointCloud geometry fits (ordered NRMSE approximately 3.5e-5 to 2.1e-4).

Point-flag census: 273 observed rows, all raw `Unknown_0Ch=0`; 14/14 native tags have stable observed raw flag sets. No semantics assigned.

v0.7.51 is frozen as historical evidence.

Next research checkpoint: **v0.7.52 Exact Clip-Time / CachedQuaternion Calibration Correction**.

Safety unchanged: no alternate mapping promoted; 104 animation BoneIds remain unresolved; `ReadyForRsc7Bake=NO`; production RSC7 bake BLOCKED.

## v0.7.52 source checkpoint — READY / PRE-BUILD GATE PENDING

v0.7.52 source is prepared as an eight-path incremental EngineBuild delta on top of immutable v0.7.51.

Purpose: correct the two implementation limits exposed by Golden Deer v0.7.51 without changing the scientific thresholds:
- exact typed clip StartTime now selects the animation frame deterministically;
- CachedQuaternion decoding now honors CodeX QuatIndex and CachedQuaternion1/2 channel layout.

Pinned Sollumz_RDR is used only as an independent semantics control.

Forbidden paths remain forbidden: no arbitrary frame search, no alternate mapping, no Hungarian assignment, no arbitrary permutation, no numeric-nearest mapping, no threshold tuning on alternates.

Current stage: **SOURCE READY / PRE-BUILD GATE PENDING**.

No v0.7.52 build or Golden Deer result exists yet. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.51 Golden Deer — REVIEWED / decoder coverage limitation

Golden Deer completed and emitted the PointCloud calibration artifact.

Aggregate:
- samples=22
- successful=7
- distinct successful ClipSets=5
- orderWins=7/7 successful
- similarity cross-validation=4/7
- moving animation beats bind=4/7
- DirectCalibrationGatePass=NO

The v0.7.50 sample resolver stayed healthy at 19 exact animation resolutions with zero ambiguity/errors.

Review of the research bundle found 12 calibration failures inside the new frame-zero quaternion helper: it applied the v0.7.41 omitted-W CachedQuaternion assumption to broader exact Pose Matcher animations where EvaluateVector returned non-zero W payloads.

Classification: **INCONCLUSIVE — DECODER COVERAGE LIMITATION**.

This is not treated as a PointCloud-order rejection. The successful subset contains very strong positive ordered-geometry evidence, including multiple samples with ~1e-4 or lower normalized geometric error.

Next: characterize CachedQuaternion channel/payload forms on direct native tags before changing the decoder and rerunning calibration.

No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.52 operator status — SOURCE READY / PRE-BUILD GATE NEXT

The v0.7.52 source checkpoint already exists and was prepared from the independently researched v0.7.51 result.

The broader correction is evidence-backed rather than speculative:
- pinned CodeX exposes CachedQuaternion `QuatIndex` and exact clip `StartTime/EndTime/Speed`;
- pinned Sollumz_RDR independently reconstructs the cached component at `quat_index` and treats CachedQuaternion1/2 separately;
- v0.7.51's frame-zero assumption is replaced by deterministic exact clip StartTime -> `Animation.GetFramePosition`;
- no frame search or score-driven frame selection is permitted;
- decoder path / QuatIndex histograms are retained for verification.

Historical v0.7.51 evidence remains frozen. A later raw-payload census is reserved as a fail-closed follow-up if v0.7.52 encounters an unsupported channel layout; it is not used to justify alternate mapping.

Current stage: **v0.7.52 SOURCE READY / PRE-BUILD GATE PENDING**.

No v0.7.52 build or Golden Deer result yet. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.52 pre-build gate — VERIFIED

Owner pulled the latest branch and ran the committed v0.7.52 delta gate.

Result:

`[PASS] v0.7.52 PRE-BUILD DELTA GATE PASSED.`

Verified:
- v0.7.51 reconstruction PASS;
- v0.7.52 reconstruction PASS;
- canonical v0.7.52 patch SHA and exact delta PASS;
- protected v0.7.51 evidence unchanged;
- `ReadyForRsc7Bake` assignment unchanged;
- no alternate mapping / Hungarian / arbitrary frame search introduced;
- clip-time calibration artifact is bundled.

Current stage: **PRE-BUILD GATE VERIFIED / OWNER BUILD PENDING**.

No v0.7.52 Golden Deer result exists yet. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.52 owner build — VERIFIED

Owner reconstructed canonical v0.7.52 and completed the real CodeX build.

Result: **BUILD SUCCESS**

- CodeX.Core: PASS
- CodeX.Games.RDR2: PASS
- CodeX.Games.GTA5: PASS
- CodeX.Games.CreatureBridge: PASS
- CTB-CreatureBridge.EngineHost win-x64: PASS
- `weight-preflight` command present
- AssetBrowser customization restored
- build duration: 11.9 s
- warnings: 5, non-blocking

Warnings:
- NETSDK1138 for `net7.0-windows` end-of-support;
- CS8321 for unused `ReadQuaternionObject`;
- CS8321 for unused `EscapeCSharp`.

EngineHost:
`F:\Project_and_myfile\Project\Github\CTB-CreatureBridge-EngineBuild-v0.7.52-alpha\Engine\CTB-CreatureBridge.EngineHost.exe`

Current stage: **BUILD VERIFIED / GOLDEN DEER PENDING**.

No v0.7.52 scientific classification yet. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.52 Golden Deer — DIRECT-TAG CALIBRATION PASS

Golden Deer v0.7.52 completed.

Frozen aggregate gate:
- samples=22
- successful=19
- distinct successful ClipSets=12
- ordered mapping wins controls=19/19
- held-out similarity passes=16/19
- moving animation beats bind=15/19
- DirectCalibrationGatePass=YES

The v0.7.51 quaternion coverage limitation is closed for all 19 exact-resolved samples. The only three unsuccessful samples are the same historical exact-clip resolver gaps.

Observed decoder coverage across successful samples:
- StaticQuaternion=178
- CachedQuaternion1/QuatIndex/reconstructed-XYZW=842
- CachedQuaternion2/extended-four-component-XYZW=48
- QuatIndex histogram: 0=50, 1=14, 2=1, 3=825
- decoder failures=0

Classification: **DIRECT-TAG POINTCLOUD CALIBRATION PASS**.

Meaning: exact clip-time PointCloud order/geometry semantics are supported on known native direct tags under the frozen v0.7.51 gate.

This does **not** map alternate animation BoneIds. The 104 alternates remain unresolved. No mapping promoted. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.

## v0.7.53 source checkpoint — READY / PRE-BUILD GATE PENDING

v0.7.52 proved exact clip-time direct-tag PointCloud semantics. Existing temporal reports cover canonical gait, not per-track motion in the 19 exact Pose Matcher animations.

v0.7.53 adds **Exact Sample Alternate Motion Census**:
- 9 deterministic equally-spaced samples across exact StartTime..EndTime;
- Type0/Track0 position and Type1/Track1 rotation motion;
- v0.7.52 sequence/CachedQuaternion semantics;
- direct tags as controls;
- per-alternate raw maxima and recurrence across ClipSets.

No alternate-to-native assignment is performed. Current stage: **SOURCE READY / PRE-BUILD GATE PENDING**.

No v0.7.53 build or Golden Deer result exists yet. `ReadyForRsc7Bake=NO`. Production RSC7 bake remains BLOCKED.
### v0.7.53 patch-integrity correction

The first owner pre-build gate correctly rejected the initial v0.7.53 incremental patch as syntactically corrupt before any build occurred. The cause was incorrect unified-diff hunk line counts only; the intended EngineBuild code content was unchanged. The canonical v0.7.53 patch headers were corrected and its SHA-256 was re-pinned to `55412ef7f1c566011e12cc1fc758b718115873797bcf78582af4686f6087ceb2`. v0.7.53 remains **SOURCE READY / PRE-BUILD GATE PENDING** until the owner reruns the gate.

