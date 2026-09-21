# CTB RAGE Creature Bridge

Private R&D project for a high-fidelity **Red Dead Redemption 2 -> GTA V / FiveM creature conversion pipeline**.

The goal is not to export one deer model. The goal is to build a reusable bridge that can preserve as much of an RDR2 creature as GTA V/FiveM can host: geometry, LODs, original skeleton structure, skinning, materials/fur, animation, physics, behavior and gameplay interactions.

> **Repository status:** private R&D. Active development is on `feature/milestone-02-geometry`. Latest owner-verified Golden Deer CodeX checkpoint is **v0.7.45-alpha**. **v0.7.46-alpha** is the current source checkpoint and is **pending local build/preflight**. RedM capture iteration is frozen; the accepted v0.3.9 runtime dataset remains research evidence. Production RSC7 bake remains intentionally blocked while 104 animation BoneIds are unresolved. Reproducibility files live under `upstream/`, `patches/`, `scripts/`, and `repro/`.

v0.7.45 source reconstruction and fresh-clone functional reproduction are now **VERIFIED**, with diagnostic warnings retained in [Windows verification evidence](docs/checkpoints/V0.7.45_WINDOWS_REPRO_VERIFIED.md). v0.7.46 remains **FROZEN / NOT PROMOTED**.

For the complete project direction, decisions, milestones, quality gates and long-term plan, see [`docs/PROJECT_MASTER_PLAN.md`](docs/PROJECT_MASTER_PLAN.md). For the chronological technical history and lessons from failed assumptions, see [`docs/RESEARCH_LOG.md`](docs/RESEARCH_LOG.md).

## Project vision

```text
RDR2 / RSC8 assets
        |
        v
Creature discovery + MetaPed assembly
        |
        v
CreatureIR / canonical intermediate data
        |
        +--> Skeleton / skin translation
        +--> AnimationIR
        +--> Material / fur translation
        +--> Physics / ragdoll translation
        +--> BehaviorIR / interactions
        |
        v
GTA V / RSC7 resources
        |
        v
FiveM runtime + synchronization
```

### Target feature set

- RDR2 creature mesh and LOD conversion
- Full original RDR2 composite skeleton where practical
- Skin weights and vertex-layout translation
- Materials, textures and fur translation
- RDR2 animation discovery, decoding and RSC7 YCD bake
- Physics, collision and ragdoll
- Creature behavior: idle, flee, attack, death
- Hunting lifecycle: carcass, pickup, skinning, pelt/meat
- Carry and horse-stow interactions
- Multi-actor interaction scenes
- FiveM entity/runtime synchronization

## Current golden test: Deer

The deer is the first end-to-end regression creature.

### Verified geometry/skeleton result

- Logical RDR2 ped: `A_C_Deer_01`
- Runtime composite skeleton: **311 bones**
- LODs: **4 source / 3 serialized in the current GTA drawable candidate**
- Models: **7**
- Meshes: **9**
- Vertices: **9,052**
- Indices: **46,461** in the first serialized GTA candidate
- Explicit drawable assets resolved: **83**
- Texture references discovered: **249**
- RDR-FULL candidate: **311 exported bones, semanticCollapse = 0**
- RDR-FULL candidate opens in CodeWalker

The standard GTAV1 drawable layout exposes one blend-weight/index set, so the current path keeps the strongest four influences per vertex. The full 311-bone skeleton remains present; only per-vertex influences beyond four are reduced.

### Verified animation-decoder result

The bridge can enumerate and evaluate real RSC8 animation data. The first successful decoder probe came from deer pickup/skinning interaction content, which proved the decoder but also exposed a key rule: **decoder success is not proof that the selected dictionary is general deer locomotion**.

Current animation work therefore separates:

- source/hash resolution;
- motion classification;
- skeleton coverage;
- decoder readiness;
- locomotion readiness;
- final RSC7-bake readiness.

## Current development focus

### v0.7.45-alpha — verified reproducible checkpoint

The v0.7.45 Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.

Verified state:
- canonical gait source: 7 unique deer animations;
- body rotation namespace: 150 IDs = 46 direct anchors + 104 alternate IDs;
- quaternion decoder: 120,138 / 120,138 valid unit-like samples;
- compact output: 17 research diagnostics -> one 1.93 MiB research bundle;
- combined static transform probe: 4/6 direct anchors top-1, 6/6 top-3;
- 104/104 alternates assigned diagnostically, but 68 remain ambiguous and strict high-confidence count is 0;
- production RSC7 bake remains blocked.

### v0.7.46-alpha — pending local validation

The next experiment stops tuning transform weights and searches real RDR2 resources for an explicit animation-rig namespace / retarget-remap relation between the 104 alternate animation IDs and the deer seed/native skeleton.

New diagnostic:
`*.rsc8-animation-namespace-resource-census.json`

No mapping is promoted by v0.7.46. It remains evidence-only until the owner's real CodeX build/preflight is reviewed.

### Reproducibility checkpoint

The exact CodeX Git commit is not present in the supplied source snapshot, so the dependency is pinned by the byte hash of `CodeX-main.7z` in `upstream/CODEX_REVISION`.

The verified v0.7.45 EngineBuild source can be reconstructed from the full-source patch parts stored in `patches/v0.7.45/`. The pending v0.7.46 source is then reproduced by applying `patches/v0.7.46/creaturebridge.incremental.patch`.

Use:

```powershell
./scripts/verify-repro.ps1 -CodeXArchive "C:\path\to\CodeX-main.7z"
./scripts/reconstruct-enginebuild.ps1 -Checkpoint v0.7.45
# or:
./scripts/reconstruct-enginebuild.ps1 -Checkpoint v0.7.46
```

## Repository layout

```text
src/CodeX.Games.CreatureBridge/
    Adapters/           RDR2/GTA adapters
    ArchiveScanning/    live RPF discovery and manifests
    Diagnostics/        reports and diagnostics
    Geometry/           MetaPed assembly, skin transfer, RDR-FULL and animation probes
    IR/                 game-neutral intermediate representations
    Scanning/           dependency and metadata graph discovery
    Skeleton/           composite skeleton and weight-remap logic
    Validation/         invariants and round-trip checks

tools/CTB-CreatureBridge.EngineHost/
    headless test/build host used with a local CodeX source tree

docs/
    architecture, master plan, roadmap, research history, current status and build notes
```

## Dependencies / references

The Creature Bridge source is an **overlay** that builds against a local CodeX source tree. This repository does not vendor the third-party CodeX source snapshot.

Main engineering references:

- **CodeX** — primary RAGE binary/RPF/RSC7/RSC8 engine used by the project
- **CodeWalker** — GTA V resource inspection/runtime validation reference
- **Sollumz** — GTA V/Blender authoring and format reference

See [`docs/BUILDING.md`](docs/BUILDING.md) and [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md).

## Build / test

Current local development environment:

- Windows
- .NET SDK 10.0.401
- CodeX projects currently target `net7.0-windows`
- RDR2 test install and GTA V test install are scanned live through CodeX

Example build from the repository overlay:

```powershell
./tools/CTB-CreatureBridge.EngineHost/BUILD_WITH_CODEX.ps1 \
  -CodeXRoot "F:\Project_and_myfile\app\CodeX-main"
```

The build script temporarily disables a known misplaced `CodeX.Core\BuildSystem\AssetBrowser.cs` WinForms customization when detected and restores it after the headless build.

## Roadmap

The detailed sequence is maintained in [`docs/ROADMAP.md`](docs/ROADMAP.md), while [`docs/PROJECT_MASTER_PLAN.md`](docs/PROJECT_MASTER_PLAN.md) contains the full program-level execution plan and quality gates.

High-level sequence:

1. Creature discovery / dependency graph
2. MetaPed visual assembly
3. Full skeleton + skin transfer
4. RDR-first GTA drawable serialization
5. Animation source discovery and decoder validation **<- current**
6. First RDR2 -> GTA RSC7 YCD bake
7. Materials / textures / fur
8. YFT / physics / ragdoll
9. Behavior / AI
10. Hunting, skinning, carry and horse interactions
11. FiveM synchronization/runtime
12. Generalize from deer to wolf/bear/cougar/boar/horse and other creatures

## Engineering rules

- RDR2-first architecture; GTA is primarily the runtime/container.
- Do not force every RDR2 creature onto a GTA animal skeleton.
- GTA75 and Hybrid skeleton paths are research/fallback paths, not the final architecture.
- Never silently relabel unsupported vertex semantics; preserve them as auxiliary data when possible.
- Report quality loss explicitly: collapsed/dropped influences, omitted normalized weight, missing animation tags, etc.
- Decoder success is separate from animation-source correctness.
- Do not mark a build successful until it compiles on the real CodeX source tree.
- Do not mark runtime behavior successful until the resulting resource is actually inspected/tested.

## Documentation

- [`docs/PROJECT_MASTER_PLAN.md`](docs/PROJECT_MASTER_PLAN.md) — complete project plan, gates, risks and long-term target
- [`docs/RESEARCH_LOG.md`](docs/RESEARCH_LOG.md) — chronological breakthroughs, blockers and lessons
- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) — system design and data flow
- [`docs/ROADMAP.md`](docs/ROADMAP.md) — milestone implementation plan
- [`docs/CURRENT_STATUS.md`](docs/CURRENT_STATUS.md) — verified checkpoints and active blocker
- [`docs/BUILDING.md`](docs/BUILDING.md) — local build/test workflow
- [`CHANGELOG.md`](CHANGELOG.md) — version history

---

Private research repository owned by **CTB-afk**.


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


## Current RedM research track

The controlled RedM capture phase is **frozen** so CodeX mapping research can proceed without repeatedly asking for new runtime captures.

Accepted evidence:
- RedM Creature Lab v0.3.9 dataset;
- 775 valid frames;
- 150 bones per frame;
- world position plus derived orientation diagnostics;
- sufficient IDLE / TROT / CANTER coverage for temporal diagnostics.

v0.3.10 exposed a transport/backpressure problem on longer sessions; no new RedM capture is currently required.

Start a new session by reading `docs/CURRENT_HANDOFF.md`.
