# Changelog

## CTB MLO Studio v0.7.0 — Geometry Nodes Core Foundation

- Added a hybrid Geometry Nodes route backend without removing the Python
  connector builder.
- Added **Build GN Live Preview** and a clear engine indicator in the Route UI.
- Added one preview object per route instead of object-per-piece live output.
- Added exact Straight sampling from calibrated connector span.
- Added path-distance sampling with tangent/normal based orientation.
- Added support for Curve and Mesh-edge path sources.
- Added private normalized Straight proxy meshes; kit source objects remain
  untouched.
- Geometry Nodes routes bypass the Python depsgraph rebuild loop and update
  natively when the route path changes.
- Added GN-aware Select Output, Clear Live, route removal and Bake to Mesh.
- Added route engine state so Legacy and GN outputs remain isolated.
- Added the v0.7 architecture/roadmap document.

## CTB MLO Studio v0.6.2 — Automatic Test Route

- Added **Generate Auto Test Route** after Kit Ready.
- Generates and builds a diagnostic Mesh skeleton automatically at the 3D Cursor.
- Test geometry adapts to detected 45°, 90°, 3-Way and 4-Way modules.
- Reuses detected End Caps and Supports when available.
- Re-running replaces only the previous CTB-generated test route.
- Keeps user-created routes untouched.

## CTB MLO Studio v0.6.1 — Automatic Route Kit Detection

- Replaced manual default role assignment with **Auto Setup Selected Pieces**.
- Added geometry-based module classification from open mesh boundaries for
  opaque Rockstar/FiveM asset names.
- Automatically distinguishes Straight, gentle/45° turns, 90° corners, 3-Way,
  4-Way and End pieces from connector count and direction.
- Automatically chooses practical Forward/Up axes from the primary Straight.
- Automatically creates connector sockets from open ends, with a Straight
  bounds fallback for closed source meshes.
- Generic words such as `vent` and `pipe` no longer force a false Straight
  classification.
- Unsolved optional fittings are ignored instead of blocking kit calibration;
  they remain available under Advanced for manual repair.
- Moved manual role pointer fields to Advanced and added a compact detected-role
  summary to the main Route Builder UI.

## CTB MLO Studio v0.6.0 — Easy Route Workflow

- Reworked **CTB Route Builder** around a four-step Kit → Route → Style → Output flow.
- Added one-click **Analyze Kit** for selected modules and direct Simple UI assignments.
- Expanded automatic role detection for `turn_small`, `joint_t`, `joint_x`,
  `joint_y`, `sucker`, `mount`, tray and conduit naming.
- Added non-destructive socket detection from real open mesh boundary loops.
- Straight IN/OUT sockets continue to be generated automatically.
- Moved manual socket editing, solver settings and detailed module controls under
  a collapsed **Advanced** section.
- Preserved connector-based exact modular placement, live path rebuild, route QA
  and bake-to-mesh output.

All versions are research/alpha checkpoints. **Verified** means a real local build/test result was observed. Source packages can exist before verification.

For exact pass/fail history see `docs/EXECUTION_LOG.md`.

## v0.7.24-alpha — global raw-assisted gait clip-entry resolver — pending validation

- Built from the verified v0.7.23 real Golden Deer preflight.
- Globally raw-scans all streamed YCDs for the five unresolved authoritative gait DictionaryIds.
- Loads only raw-hit YCDs and inspects individual `Rsc8Clip.DictHash` / `NameHash`.
- Persists raw-hit paths plus observed clip dictionary/name hashes even when the exact semantic match is absent.
- Hydrates only exact clip-dictionary matches for diagnostic animation inspection.
- Production `ReadyForRsc7Bake` gate remains unchanged.

Build kit SHA-256: `0c56421337700c43d26a61ee6855cf2c11b26792f17833b4b7f656d04df38aa1`  
Source patch SHA-256: `7baeba4c8fb09d2e4c569992180d411716e5a76eb89d9b6b77005e81958316f9`

Snapshot: `snapshots/v0.7.24-alpha/README.md`.

## v0.7.23-alpha — authoritative gait clip-entry resolver — verified preflight / hypothesis rejected

- Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Preserved the 311-bone RDR-FULL path and 48/48 finite decoder smoke probe.
- Complete `clip_creatures_mammal` scan: `1,314/1,314` YCDs and `4,895` individual clips.
- `dictMatches=0, motionMatches=0, loadedYcds=0, animationsAdded=0, truncated=NO, errors=0`.
- Rejects `fwClipSet DictionaryId == individual Rsc8Clip.DictHash` inside that complete family.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.23_PREFLIGHT_RESULT.md`.



## v0.7.23-alpha — authoritative gait clip-entry resolver — pending validation

- Built from the verified v0.7.22 complete resource-identity scans.
- Retires the interpretation that gait DictionaryIds identify top-level/internal YCD Clips or streamed YAD Anims dictionaries.
- Scans every individual RSC8 clip in the complete `clip_creatures_mammal` YCD family.
- Exact-compares `clip.DictHash` to unresolved authoritative gait DictionaryIds.
- Derives exact normal-deer motion hashes from `motions.ymt` and compares them to `clip.NameHash`.
- Records clip type, physical YCD path and referenced animation hashes.
- Hydrates YCDs containing exact clip-dictionary matches.
- Production bake gate remains unchanged.

Build kit SHA-256: `6a551eac1aecfe8504590dcca5632875533ad45e5c6b7a689d36c4539d41a4c5`  
Source patch SHA-256: `ea11e0dcf4eeea0c0a0996c05b365de1be981c3e53f31c6efb6c4b3f89ca11cd`

Snapshot: `snapshots/v0.7.23-alpha/README.md`.

## v0.7.22-alpha — complete gait dictionary resource identity scans — verified preflight / hypothesis rejected

- Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Preserved 311-bone RDR-FULL mapping and 48/48 finite decoder.
- Tested five exact gait dictionary targets.
- Complete creature-mammal YCD family scan: `1,314/1,314`, zero internal/top-level Clips identity matches.
- Complete streamed-YAD scan: `12,996/12,996`, zero internal Anims identity matches.
- `uniqueTargets=0, loaded=0, animationsAdded=0, truncated=NO, errors=0`.
- Rejects both resource-level identity interpretations.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.22_PREFLIGHT_RESULT.md`.


## v0.7.22-alpha — gait dictionary resource identity probe — pending validation

- Built from the verified v0.7.21 fallback-chain result.
- Treats unresolved authoritative gait DictionaryIds as possible internal YCD/YAD identities instead of physical resource names/hashes.
- Scans the complete `clip_creatures_mammal` YCD family for exact loaded `Clips` identity.
- Scans the complete streamed YAD set for exact loaded `Anims` identity.
- Tracks primary and fallback gait source context.
- Records every exact resource match and promotes/hydrates only a unique match from complete scans.
- Logs authoritative gait animation names for a uniquely matched YAD.
- Production bake gate remains unchanged.

Build kit SHA-256: `090883bf2fb29204ecc77a075498d36820db5e308c0e5f4c248b0dd6200c8e86`  
Source patch SHA-256: `cd29f4efdcd40418219fbf223b1feb657f0dbd07da8e878333a832063347cdf8`

Snapshot: `snapshots/v0.7.22-alpha/README.md`.

## v0.7.21-alpha — explicit gait fallback ClipSets — verified preflight / major partial success

- Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Trot fallback resolved exactly: `0x0978B445 -> CLIP_SETS entry 1472 -> creatures_mammal@deer@normal@trot (0x24F29F3A)`.
- Canter fallback resolved exactly: `0xCBC5944A -> CLIP_SETS entry 30541 -> creatures_mammal@deer@normal@canter (0xF36640B6)`.
- Both fallback entries terminate with no further fallback.
- Neither fallback dictionary maps directly to a physical YCD.
- `fallbackEntries=2, fallbackDicts=2, fallbackYcdLinks=0, errors=0`.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.21_PREFLIGHT_RESULT.md`.


## v0.7.21-alpha — gait FallbackId resolver — pending validation

- Built from the verified v0.7.20 per-motion gait ClipSet result.
- Follows explicit `fwClipSet.FallbackId` only when a primary gait dictionary does not resolve.
- Resolves fallback hashes as exact CLIP_SETS keys.
- Deep-expands fallback fwClipSets and extracts dictionary IDs plus subsequent fallback IDs.
- Supports up to four hops with cycle protection.
- Resolves and hydrates exact fallback YCD animation graphs.
- Persists structured fallback evidence and counters.
- Does not promote fallback YCDs as primary gait proof.
- Production bake gate remains unchanged.

Build kit SHA-256: `68acc1fe660bb728caff01e13c5f6da546e2aa43e7e0f8bc6659968fa27df296`  
Source patch SHA-256: `26a17599cd20cc861caed97d745bbe9a7b9ae55a45dc6f619d224474adc65b49`

Snapshot: `snapshots/v0.7.21-alpha/README.md`.

## v0.7.20-alpha — authoritative per-motion gait ClipSets — verified preflight / major partial success

- Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Preserved 311-bone RDR-FULL mapping and 48/48 finite decoder.
- Normal collection probe: `refs=32, unique=11, exactEntries=11, dictionaries=11, exactYcdLinks=8, loadedYcds=8, animationsAdded=16, errors=0`.
- Eight exact deer idle/variation fwClipSets resolved to physical YCDs and hydrated.
- Trot is exact at metadata level: `0x1244E7BC -> entry 2805 -> creatures_mammal@deer@normal@trot_slow -> FallbackId 0x0978B445`, but primary YCD is unresolved.
- Canter is exact at metadata level: `0x2257611B -> entry 5229 -> creatures_mammal@deer@normal@canter_slow -> FallbackId 0xCBC5944A`, but primary YCD is unresolved.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.20_PREFLIGHT_RESULT.md`.


## v0.7.20-alpha — authoritative gait ClipSet -> YCD probe — pending validation

- Built from the verified v0.7.19 result.
- Stops treating MotionSet `DictionaryIds[]` as cross-DataFile resource IDs.
- Follows per-motion ClipSet references from the exact normal-deer collection `0xC780FE33`.
- High-signal anchors: `trot -> 0x1244E7BC -> CLIP_SETS entry 2805`; `canter -> 0x2257611B -> CLIP_SETS entry 5229`.
- Deep-expands exact fwClipSet entries and extracts `DictionaryIds[]`, `Groups[].DictId`, and `FallbackId`.
- Resolves exact streamed YCDs and hydrates gait-linked clip/animation graphs.
- Persists source motion/gait context and exact metadata evidence.
- Production bake gate remains unchanged.

Build kit SHA-256: `00c5f290253094c6a2c20c956f6b9eeb953c3cbbd7c169359c8ca3436c26a310`  
Source patch SHA-256: `8c0004977082dfe0b3b0429f3aa5f12b994c17eb70fda05cf8934281d1bb1039`

Snapshot: `snapshots/v0.7.20-alpha/README.md`.

## v0.7.19-alpha — MotionSet DictionaryId metadata xref — verified preflight / hypothesis rejected

- Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Preserved 311-bone RDR-FULL mapping and 48/48 finite decoder.
- Scanned 482 enabled DataFiles / 134,298,561 bytes for three authoritative MotionSet DictionaryIds.
- Found exactly three raw hits and three semantic hits, all in their originating `MOTION_SETS_FILE DictionaryIds[0]` fields.
- `downstreamRaw=0`, `downstreamSemantic=0`, `truncated=NO`, `errors=0`.
- Rejects treating these DictionaryIds as cross-DataFile resource identifiers.
- Stronger next path is exact per-motion gait ClipSet metadata.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.19_PREFLIGHT_RESULT.md`.


## v0.7.19-alpha — MotionSet DictionaryId metadata cross-reference — pending validation

- Built from the verified v0.7.18 result.
- Retires the complete `MotionSet DictionaryId == YadFile.Anims.NameHash` hypothesis.
- Collects exact authoritative MotionSet DictionaryIds.
- Raw-scans every enabled RDR2 DataFile for those uint hashes.
- Separates MOTION_SETS source/self hits from downstream references.
- DataBag-decodes only exact-hit files.
- Records semantic entry index, entry key and matching field paths.
- Summarizes downstream DataFile types.
- Production bake gate remains unchanged.

Build kit SHA-256: `5722da5a4f6ee62cabab246b803564265411d33c302f3e883e6fc1a75b6694bd`  
Source patch SHA-256: `709a39c81a88f2d8008092820df15592f0b879cc7034d76ad84bb176c54308e2`

Snapshot: `snapshots/v0.7.19-alpha/README.md`.

## v0.7.18-alpha — complete internal YAD identity scan — verified preflight / hypothesis rejected

- Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Preserved 311-bone RDR-FULL mapping and 48/48 finite decoder.
- Complete streamed-YAD scan: `12,996/12,996`, budget `50,000`, `truncated=NO`, `errors=0`.
- MotionSet DictionaryId `0x30F6D52C`: zero internal `Anims.NameHash` matches.
- Injured `0xD838F35A`: zero matches.
- Alternate `0x72C1DF54`: zero matches.
- Rejects the interpretation that authoritative MotionSet DictionaryIds are streamed YAD internal dictionary identities.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.18_PREFLIGHT_RESULT.md`.


## v0.7.18-alpha — logical YAD resolver compile hotfix — pending validation

- Fixes v0.7.17 `CS7036` caused by calling `TryGetHashLikeUInt` without its required third `out string` argument.
- The call is now `TryGetHashLikeUInt(dict.NameHash, out internalHash, out _)`.
- No MotionSet DictionaryId semantics, YAD scan behavior, authoritative promotion, hydration or bake-gate logic changed.

Build kit SHA-256: `2f8005ed181423305ea1371a1c8f738c68660ff74f2de6d318d4eaef4eec430f`  
Source patch SHA-256: `5c214e8d6b4eb81b5c402f717bad7a117acd71c58d679fdf10ab7b78662fe56c`

Snapshot: `snapshots/v0.7.18-alpha/README.md`.

## v0.7.17-alpha — internal YAD dictionary resolver — compile failed

- Local CodeX build failed before preflight with `CS7036` at `Rdr2AnimationDiscoveryProbe.cs:4054`.
- Root cause: missing required third `out string` argument to `TryGetHashLikeUInt`.
- Resolver logic was not executed.
- Fixed in v0.7.18.


## v0.7.17-alpha — internal YAD dictionary resolver — pending validation

- Built from the verified v0.7.16 MotionSet result.
- Treats authoritative MotionSet `DictionaryIds[]` as logical/internal RSC8 animation-dictionary identities rather than stream-file hashes.
- Enumerates streamed YADs with a 50,000-entry budget.
- Loads `YadFile.Anims` and exact-compares `Anims.NameHash` to unresolved MotionSet DictionaryIds.
- Records every exact physical YAD match and scan coverage.
- Promotes only a unique match from a complete, non-truncated scan.
- Hydrates a unique authoritative YAD into animation ranking as `authoritative-motion-set-yad-internal`.
- Logs up to 24 animations from a promoted YAD.
- Production bake gate remains unchanged.

Build kit SHA-256: `c60748bb94d7c4ac02c9976999febd5e7b6bb5bdf50ab0a8aa69bb151a5846e3`  
Source patch SHA-256: `2aad33d8c751c85e1b8784446aab035627898c7c91a0cb278c0389d6c17bc011`

Snapshot: `snapshots/v0.7.17-alpha/README.md`.

## v0.7.16-alpha — exact MotionSet DictionaryId — verified preflight / major partial success

- Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Preserved 311-bone RDR-FULL skeleton and 48/48 finite decoder.
- Exact normal-deer chain reached `MotionSet=0x97F5DD77 -> MOTION_SETS entry 440`.
- Deep expansion exposed `DictionaryIds[0]=0x30F6D52C`.
- Direct `0x30F6D52C` YAD/YCD stream-hash lookup returned no resource.
- Injured `0x664E766C -> 0xD838F35A` and alternate `0xB4E7F076 -> 0x72C1DF54` behaved the same way.
- Probe result: `links=4, entries=3, dictionaries=3, exactYads=0, loadedYads=0, animationsAdded=0, errors=0`.
- Conclusion: MotionSet DictionaryIds are not physical YAD/YCD stream hashes.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.16_PREFLIGHT_RESULT.md`.


## v0.7.16-alpha — authoritative MotionSet -> YAD probe — pending validation

- Built from the verified v0.7.15 result.
- Retires the completed `0x322DBB3B -> top-level/physical YCD dictionary` hypothesis.
- Follows exact `DEER TASK_LOCO -> motions collection -> MotionSet -> MOTION_SETS` edges.
- Prioritizes normal deer collection `0xC780FE33` / MotionSet `0x97F5DD77` / MOTION_SETS entry 440.
- Deep-expands exact motion-set entries and extracts `DictionaryIds[]` plus `FallbackId`.
- Resolves dictionary hashes to streamed YAD and diagnostic YCD resources.
- Loads exact YAD dictionaries and injects their animations into ranking as `authoritative-motion-set-yad`.
- Logs up to 16 animation names from each newly loaded authoritative YAD.
- Does not alter the production bake gate.

Build kit SHA-256: `27947888640da2d84cca32fb8882a6d86b8c415d9175de3e050ee40104bea25a`  
Source patch SHA-256: `5d3b9d16721ff41fa5a0518fbb990f732b59b2f81e22f274fe8959174a051ca1`

Snapshot: `snapshots/v0.7.16-alpha/README.md`.

## v0.7.15-alpha — completed logical YCD identity test — verified preflight / hypothesis rejected

- Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Preserved 311-bone RDR-FULL mapping and 48/48 finite decoder.
- Complete `clip_creatures_mammal` semantic scan: 1,314/1,314 loaded, zero exact internal identity matches.
- Complete streamed-YCD raw scan: 36,296/36,296 files, 6,750,367,808 bytes, 3 raw hits loaded, zero exact internal dictionary matches.
- Both scans completed with `truncated=NO`, `errors=0`.
- Rejects the current interpretation that `0x322DBB3B` is itself a physical/top-level YCD clip-dictionary identity.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.15_PREFLIGHT_RESULT.md`.


## v0.7.15-alpha — semantic family logical-YCD resolver — pending validation

- Built from the verified v0.7.14 preflight.
- Adds a semantic scan of every YCD in the verified `clip_creatures_mammal` family.
- Compares loaded internal `Clips.Name / NameHash / DictionaryHash / Hash` identity directly to movement DictionaryId `0x322DBB3B`.
- A unique non-truncated family match can resolve the authoritative physical movement YCD.
- If no family match exists, expands the raw scan to 40,000 YCDs / 8 GiB, covering the current 36,296-entry set.
- Replaces the byte-by-byte raw hash loop with `Span.IndexOf` LE/BE pattern search.
- Production bake gate remains exact-source-path only.

Build kit SHA-256: `5e5e8279e4ac7ee1a549471a3441b92a6e32ba12c51879b6113e5a86a8bf5f97`  
Source patch SHA-256: `84cf24e8d33a3600f179909bd04cc97ffb8716d696de3281bbdf6e969933d160`

Snapshot: `snapshots/v0.7.15-alpha/README.md`.

## v0.7.14-alpha — logical YCD resolver — verified preflight / partial success

- v0.7.13 compile blocker fixed successfully.
- Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Preserved 311-bone RDR-FULL skeleton and 48/48 finite decoder.
- Logical YCD raw scan result: `36,296 total / 12,000 scanned / 1,234,638,784 bytes / rawHits=0 / exactMatches=0 / truncated=YES / errors=0`.
- Result is inconclusive because the scan omitted 24,296 YCDs and raw hash presence is not guaranteed when logical dictionary identity is string-backed.
- Movement remains `movementEntry=YES, movementYcd=NO`.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.14_PREFLIGHT_RESULT.md`.


## v0.7.14-alpha — logical YCD resolver compile hotfix — pending validation

- Fixes v0.7.13 `CS0103` errors caused by calling local-only `ReadUInt32LE` / `ReadUInt32BE` helpers from a separate class method.
- The v0.7.13 YCD raw hash prefilter now decodes LE/BE uint values inline.
- No logical dictionary resolver behavior or bake-gate semantics changed.

Build kit SHA-256: `232b582e2a705fe5320d87d8e33916a88d8cb649256d497e327db07b60b8160e`  
Source patch SHA-256: `58c90bedd99d628fbe4814586cfed98223b32087b6c0cfea527de08c3b216796`

Snapshot: `snapshots/v0.7.14-alpha/README.md`.

## v0.7.13-alpha — logical YCD clip-dictionary resolver — compile failed

- Local CodeX build failed before preflight with `CS0103` for `ReadUInt32LE` and `ReadUInt32BE`.
- Root cause: helper scope, not resolver logic.
- Fixed in v0.7.14.


## v0.7.13-alpha — logical YCD clip-dictionary resolver — pending validation

- Built from the verified v0.7.12 result.
- Treats movement `DictionaryId=0x322DBB3B` as a possible internal logical clip-dictionary identity rather than a physical YCD filename/hash.
- Raw-prefilters streamed YCD bytes for the dictionary hash before deserializing.
- Compares loaded YCD internal `Clips.Name`, reflected `NameHash`, `DictionaryHash`, and `Hash`.
- Persists exact logical-dictionary matches, scan coverage, ambiguity and truncation.
- Promotes only a complete unique match to authoritative movement YCD.
- Hydrates that YCD's clip/animation graph before ranking.
- Keeps the existing exact selected-source-path production bake gate.

Build kit SHA-256: `3e522fe47b5e0d5e8a9fb0f55875d39145a95f2dcc81dc67af4b180b0214e534`  
Source patch SHA-256: `0eec9b66d16df4a7fbaf95144d42ecf675a6ecc21478fe3c1dc9391ea201c265`

Snapshot: `snapshots/v0.7.13-alpha/README.md`.

## v0.7.12-alpha — exact MovementClipSet fwClipSet expansion — verified preflight / major partial success

- Real local build and Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Preserved 311-bone RDR-FULL skeleton and 48/48 finite decoder.
- Exact Ped `MovementClipSet=0xBB22CDED` resolved to CLIP_SETS entry 28,062.
- Deep expansion exposed `DictionaryIds[0]=0x322DBB3B`, `StreamingPolicy=1`, and `GetupSet=nmbs_deer_getups`.
- Control result: `anchors=8, exactEntries=8, dictionaries=8, exactYcdLinks=7, movementEntry=YES, movementYcd=NO, errors=0`.
- Seven fall/eyes/swim/tail/ear control chains remain exact.
- Remaining blocker is logical movement DictionaryId `0x322DBB3B` -> physical streamed YCD.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.12_PREFLIGHT_RESULT.md`.


## v0.7.12-alpha — exact MovementClipSet fwClipSet expansion — pending validation

- Built from the verified v0.7.11 result.
- Raised the authoritative CLIP_SETS scan budget from 28,000 to 40,000 so exact entry 28,062 is inside the resolver window.
- Deep-expand only the exact Ped `MovementClipSet=0xBB22CDED` fwClipSet entry.
- Persist exact movement entry index/key and semantic scalar count.
- Reuse existing exact `fwClipSet -> DictionaryId / Groups.DictId -> YCD` resolution.
- Preserve verified TASK_LOCO -> motions collection graph.
- Preserve the final production bake gate.

Build kit SHA-256: `4801addcc2e087315a02113278a5a8617588519e4cbf67eeeae4b3ee3a5c0b3e`  
Source patch SHA-256: `285e8aebb207a40dc3d20641353fb9c82cb65116d9316816ab41d6d5da314ca8`

Snapshot: `snapshots/v0.7.12-alpha/README.md`.

## v0.7.11-alpha — authoritative TASK_LOCO -> motions collection graph — verified preflight / major partial success

- Real local build and Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Preserved 311-bone RDR-FULL skeleton and 48/48 finite decoder.
- Graph result: `taskEntries=2, seeds=14, motionsIndex=1,600, exactMatches=9, motionDefs=47, movementUses=12, clipRefs=29, clipKeyLinks=15, motionSetRefs=8, motionSetKeyLinks=4, errors=0`.
- Exact normal deer chain: TASK_LOCO `0xC780FE33` -> `motions.ymt` entry 1277 -> 16 motions -> 11/11 exact CLIP_SETS key links.
- Exact MotionSet `0x97F5DD77` resolves to MOTION_SETS entry 440.
- Corrected the v0.7.10 bounded-scan conclusion: `MovementClipSet=0xBB22CDED` **is** an exact top-level CLIP_SETS key at entry 28,062.
- The same movement ClipSet is used in exact deer idle/slope-idle Base/Variant branches.
- Production bake remains blocked pending exact movement fwClipSet -> authoritative YCD resolution.

Detailed evidence: `docs/checkpoints/V0.7.11_PREFLIGHT_RESULT.md`.

## v0.7.11-alpha — authoritative TASK_LOCO -> motions collection graph — pending validation

- Built from the verified v0.7.10 result.
- Re-open only proven DEER TASK_LOCO entries with a deeper semantic budget.
- Extract exact `Loco__MotionReference` CollectionIdentifier + selector pairs.
- Locate `data/loco/collections/motions.ymt` independent of its obfuscated DataFile type.
- Resolve exact TASK_LOCO CollectionIdentifier -> motions collection keys.
- Deep-decode per-motion/base/variant `Name`, `Motion`, `MotionSet`, `ClipSet`, `MoveNetwork`, gait values and scores.
- Record exact uses of Ped `MovementClipSet=0xBB22CDED` inside deer-linked motion collections.
- Cross-link referenced ClipSet hashes to `CLIP_SETS_FILE` keys and MotionSet hashes to `MOTION_SETS_FILE` keys.
- Persist structured `LocoCollectionSeeds` and `LocoCollectionGraphEntries`.
- Diagnostic-only: does not open `ReadyForRsc7Bake`.

Build kit SHA-256: `d59338483d9ed472cfa71a22b38d687e1103c7b0ad8b24149b20c9b906870394`  
Source patch SHA-256: `f617b73ae009c3558ace6128611abe590c94a6f79f80fb84222b28080c2562c2`

Snapshot: `snapshots/v0.7.11-alpha/README.md`.

## v0.7.10-alpha — CS1628 fix + MovementClipSet relationship correction — verified preflight / partial success

- Fixed v0.7.9 `CS1628` by copying `dictHash` to a normal local before LINQ.
- Real local build and Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Preserved 311-bone RDR-FULL skeleton and 48/48 finite decoder.
- Global raw result: `rawHits=17`, `downstreamHits=12`, `semanticFiles=5`, `semanticHits=70`, `errors=0`.
- Seven DEER task ClipSet controls resolved through exact CLIP_SETS -> DictionaryId -> YCD chains.
- Proved `MovementClipSet=0xBB22CDED` is not a top-level CLIP_SETS key: it appears as `FallbackId` of CLIP_SETS entry `0x0AC25092` and as child Base/Variant ClipSet fields in `motions.ymt`.
- Proved exact DEER TASK_LOCO `CollectionIdentifier=0xC780FE33` / selector `normal` has a matching `motions.ymt` top-level collection `0xC780FE33`.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.10_PREFLIGHT_RESULT.md`.

## v0.7.9-alpha — authoritative ClipSet chain — compile failed

- Added MovementClipSet to global raw scan and exact ClipSet -> DictionaryId -> YCD resolver.
- Local build failed before preflight with `CS1628`: an `out` parameter was captured inside a LINQ lambda.
- Fixed in v0.7.10.

## v0.7.8-alpha — global raw metadata reference scan — verified preflight / partial success

- Exact DEER task and PED task records expanded.
- Scanned 482 enabled DataFile entries / 134,298,561 bytes with zero scan errors.
- Proved seven exact DEER motion-task ClipSet hashes occur downstream as CLIP_SETS keys.
- Established first deterministic `motiontaskdata.meta -> CLIP_SETS_FILE` edges.
- Identified omission: MovementClipSet was not yet included in the new raw token set.

Detailed evidence: `docs/checkpoints/V0.7.8_PREFLIGHT_RESULT.md`.

## v0.7.7-alpha — motion-network resolver probe — verified preflight / partial success

- Named-network probe completed cleanly but found no exact `DeerIdles`/`MotionSwimming_Mammal` edge in the bounded readable type/path set.
- Two previous `creature` MOTION_SETS profiles decoded as snake and were rejected as deer evidence.

Detailed evidence: `docs/checkpoints/V0.7.7_PREFLIGHT_RESULT.md`.

## v0.7.6-alpha — second-order TASK_LOCO graph — verified preflight / partial success

- Extracted 30 second-order keys.
- Rejected gait/state hashes as resource IDs after `walk` matched unrelated human clip sets.

Detailed evidence: `docs/checkpoints/V0.7.6_PREFLIGHT_RESULT.md`.

## v0.7.5-alpha — nested semantic movement-reference resolver — verified preflight / partial success

- Confirmed local TASK_LOCO selector graph.
- Rejected first-order external semantic-hash model.

Detailed evidence: `docs/checkpoints/V0.7.5_PREFLIGHT_RESULT.md`.

## v0.7.4-alpha — first-order TASK_LOCO cross-link — verified preflight / hypothesis rejected

- Indexed 754 MOTION_SETS keys and 11,991 CLIP_SETS keys.
- `links=0`; direct top-level-key relationship rejected.

Detailed evidence: `docs/checkpoints/V0.7.4_PREFLIGHT_RESULT.md`.

## v0.7.3-alpha — semantic DataBag child-field decode — verified preflight / partial success

- Exposed real `fwClipSet` fields, TASK_LOCO motion references and gait keys.

Detailed evidence: `docs/checkpoints/V0.7.3_PREFLIGHT_RESULT.md`.

## v0.7.2-alpha — DataBag entry reconstruction — verified preflight / partial success

- Recovered real deer `fwClipSet` and TASK_LOCO entries 40/68 with fallback relation.

Detailed evidence: `docs/checkpoints/V0.7.2_PREFLIGHT_RESULT.md`.

## v0.7.1-alpha — binary movement metadata — verified preflight

- `GetFileDataBag()` decoded binary CLIP_SETS/TASK_LOCO resources.

Detailed evidence: `docs/checkpoints/V0.7.1_PREFLIGHT_RESULT.md`.

## v0.7.0-alpha — movement metadata content graph — verified preflight / partial success

- Found exact DEER motion-task record and deer clip-set/network identifiers.
- Binary YMTs required DataBag rather than XML.

Detailed evidence: `docs/checkpoints/V0.7.0_PREFLIGHT_RESULT.md`.

## v0.6.9-alpha — metadata container introspection — verified preflight

- Identified CLIP_SETS, MOTION_SETS, MOTION_TASK_DATA and TASK_LOCO resources plus CodeX access APIs.

## v0.6.8-alpha — MovementClipSet direct resolver — partial success / hypothesis rejected

- Parsed `0xBB22CDED`; direct physical-file/YCD/DataFile-hint relation absent.

## v0.6.7-alpha — target-species locomotion lock — verified

- Fixed dog-selection bug; selected deer animation and passed decode probe.

## v0.6.6-alpha — broader locomotion discovery — partial success

- Found real deer YCDs but ranking selected dog animation.

## v0.6.5-alpha — compile fix — verified

- Fixed `CS1628` and preserved geometry/animation discovery.

## v0.6.4-alpha — compile blocker

- Local build failed with `CS1628`; later fixed.

## v0.6.3-alpha — animation decoder proof

- Fixed ambiguous `Math.Max`; real RSC8 animation samples decoded finite.

## v0.6.2-alpha — RDR animation discovery

- Enumerated YCD clips/dictionaries/imports, tracks, bone IDs and channel types.

## v0.6.0–v0.6.1 — RDR-first skeleton

- Preserved full assembled 311-bone deer skeleton and measured top-4 skin influence loss.

## v0.5.8–v0.5.9 — Hybrid research path

- Tested GTA host + required RDR bones; Hybrid remains research-only.

## v0.5.7 — first serialized GTA YDR

- Wrote first RSC7 YDR containing assembled RDR2 deer geometry; opened in CodeWalker.

## v0.5.4–v0.5.6 — assembled skin transfer

- Resolved composite source skeleton and transferred all nine deer meshes.

## v0.5.3 — fur auxiliary vertex data

- Preserved RDR2 `TANGENT1` auxiliary semantics.

## v0.5.2 — assembled GTAV1 layout probe

- Normalized assembled MetaPed geometry to GTA-compatible vertex layout.

## v0.4.7–v0.5.1 — MetaPed resolver

- Replaced heuristic fragment selection with logical ped/MetaPed relationship resolution.

## v0.4.6 — indexed skin semantics

- Added repeated RDR2 blend weight/index semantic sets.

## v0.4.3 — real deer weight preflight

- Proved live RDR2 skin-weight extraction; later identified 25-vertex seed as helper/base fragment.

## v0.2.x–v0.4.2 — foundation

- Archive scanning, seed selection, skeleton comparison and initial geometry/weight preflight workflow.

---

## v0.7.25-alpha — authoritative gait mega-container proof — pending local validation

- Verified v0.7.24 local preflight completed the full 36,296-YCD scan with `dictMatches=94`, `motionMatches=2`, `truncated=NO`, `errors=0`.
- All five unresolved normal-deer gait DictionaryIds are real clip `DictHash` values inside `mega_gen@creatures_mammal@deer@normal@2` (file hash `0x3824D005`).
- Exact idle mapping: `0x322DBB3B -> idle.clip (0x71C21326) -> zzz_fast_mammal_q5@deer@0_0 / 0_1`.
- v0.7.25 requires one unique complete mega resource, canonicalizes idle/move clips, resolves every AnimationHash from the same resource and finite-decodes every canonical animation reference.
- Production `ReadyForRsc7Bake` remains unchanged.

Build kit SHA-256: `2c83dfab76e8b11b158717517ccb6495b857bdb49e2273441200071c55756b27`  
Source patch SHA-256: `ee4f341e72ac9a27d69ed6ecd6deb1ffb15c4723e5179488a38db0c8ec240387`

Detailed v0.7.24 evidence: `docs/checkpoints/V0.7.24_PREFLIGHT_RESULT.md`.  
Snapshot: `snapshots/v0.7.25-alpha/README.md`.


---

## v0.7.25-alpha — authoritative gait mega-container proof — verified

- Real local Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- One complete logical mega resource candidate contains all five required gait DictionaryIds.
- `canonicalMappings=5/5`, `animationRefs=10/10`, `uniqueAnimations=7`.
- Canonical decode proof: `decode=10/10`, `finite=447/447`, `authoritative=YES`, `errors=0`.
- The old `ReadyForRsc7Bake=NO` result is stale gate logic, not a mapping failure; v0.7.25 is the checkpoint that fulfills the authoritative-animation-mapping prerequisite.

Detailed evidence: `docs/checkpoints/V0.7.25_PREFLIGHT_RESULT.md`.

## v0.7.26-alpha — RSC7 bake gate + manifest — pending local validation

- Opens `ReadyForRsc7Bake` when the verified `AuthoritativeGaitMegaAuthoritative` proof passes.
- Writes a deterministic `.rsc7-bake-manifest.json` with the exact mega resource, 5 canonical gait mappings, 10 refs and 7 unique animations.
- Preserves legacy exact-authoritative gate paths.
- Does not encode/write a production RSC7 YCD yet; the manifest is the frozen input contract for the encoder checkpoint.
- Fixes stale v0.7.24 log wording.

Build kit SHA-256: `85b1d94a939238b84446d43c98e9d8f85029dcd2fd1718a0a2a06152211c196e`  
Source patch SHA-256: `1c125dd8c5ef4d17a382dca11cfc22089cf87123f82511fc30d260215e8b6d30`

Snapshot: `snapshots/v0.7.26-alpha/README.md`.


---

## v0.7.26-alpha — compile failed / no preflight

- Local CodeX build failed in `CodeX.Games.CreatureBridge` with two `CS0103` errors at the new manifest writer.
- Cause: `AnimLeaf` was a local function inside `ProbeAuthoritativeGaitMegaContainer` and was referenced from `WriteAuthoritativeGaitRsc7BakeManifest`.
- No preflight executed; v0.7.25 remains the latest verified runtime evidence.
- `net7.0-windows` EOL messages were warnings, not the compile blocker.

Detailed evidence: `docs/checkpoints/V0.7.26_BUILD_RESULT.md`.

## v0.7.27-alpha — compile hotfix — pending local validation

- Adds class-level `NormalizeAnimationLeaf` and uses it only in the manifest writer.
- No mapping, decode, bake-gate, geometry or skeleton logic changes.
- `git apply --check` passed directly against full v0.7.26.

Build kit SHA-256: `a468b6bf79a739586fe7c5e34850174a3f4615b36355fabfc0ed2429dd8d104b`  
Source patch SHA-256: `543b5fa8e37a0c0bd522276894f99f4bddb1f92350c366c847d25dfb5761ff23`

Snapshot: `snapshots/v0.7.27-alpha/README.md`.


---

## v0.7.27-alpha — authoritative bake-input manifest — verified preflight

- Local build/preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- Authoritative gait mega proof remained green: 5/5 canonical mappings, 10/10 refs, 7 unique animations, 10/10 decode, 447/447 finite, zero errors.
- Deterministic `.rsc7-bake-manifest.json` was written successfully.
- RDR-FULL remained 311 -> 311, SourceIndex -> ExportedIndex 1:1.
- Follow-up manifest inspection found incomplete direct BoneId -> source-tag coverage in canonical body streams, including 47 matched / 104 missing on q2/q3 body animations.
- Therefore v0.7.27 proves the source/manifest layer, but its coarse `ReadyForRsc7Bake=YES` is not yet sufficient for production-safe track encoding.

Detailed evidence: `docs/checkpoints/V0.7.27_PREFLIGHT_RESULT.md`.

## v0.7.28-alpha — RSC8 BoneId track-map preflight — pending local validation

- Enumerates every track across the 7 unique authoritative canonical animations.
- Records BoneId, TypeId and TrackId.
- Exact BoneId == preserved source tag is the only authoritative mapping in this checkpoint.
- Numeric BoneId == SourceIndex is recorded only as a diagnostic hypothesis.
- Any unresolved non-zero BoneId closes the production bake gate.
- Emits `.rsc7-trackmap-preflight.json`.
- Bake-input manifest remains available even if production gate is closed.
- No production RSC7 YCD is written.

Build kit SHA-256: `789b30877cd3a591df5bd7ca6074ca7655ef1662a7b6e5f102d11e6ae726fa6c`  
Source patch SHA-256: `1464440bd5e58786e1657ebd9af66d572f2cee0554b06e0f0e6516af666a1ecc`

Snapshot: `snapshots/v0.7.28-alpha/README.md`.


---

## v0.7.28-alpha — RSC8 BoneId track-map preflight — verified

- Local Golden Deer preflight completed with `WEIGHT PREFLIGHT SUCCESS`.
- 7/7 canonical animations resolved.
- 699 tracks total: 23 zero/special, 256 direct source-tag tracks, 420 unresolved tracks.
- 47 unique direct source tags and 104 unique unresolved non-zero BoneIds.
- Numeric source-index candidates: 0.
- `trackMapAuthoritative=NO`, `ReadyForRsc7Bake=NO`, errors=0.
- Authoritative gait source and deterministic bake-input manifest remain valid.

Detailed evidence: `docs/checkpoints/V0.7.28_PREFLIGHT_RESULT.md`.

## v0.7.29-alpha — unresolved RSC8 BoneId semantics — pending local validation

- Aggregates unresolved IDs by occurrence, TypeId and TrackId.
- Records canonical animation membership per unresolved ID.
- Detects identical unresolved sets across canonical streams.
- Emits numeric contiguous clusters/ranges.
- Does not promote guesses to skeleton mappings.
- Production RSC7 writer remains blocked.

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

## v0.7.37-alpha — global position assignment — verified

- 7/7 non-root anchor calibration passed.
- 103/103 static alternate rows assigned against 104 seed-only bones.
- Only 19 assignments are also the row's nearest candidate.
- 86 rows are geometrically ambiguous.
- Only 13 assignments are within 2.5 mm.
- Static position assignment is rejected as an authoritative BoneId resolver.
- Production bake remains blocked.

Detailed evidence: `docs/checkpoints/V0.7.37_PREFLIGHT_RESULT.md`.

## Live Deer Recorder v0.1.1 — runtime test pending

- Story Mode player-model switch to `A_C_Deer_01`.
- Captures the verified 150 seed-bone world/entity-local trajectories at ~20 Hz.
- Records idle/walk/trot/canter/free sessions for temporal track correlation.
- v0.1.1 fixes the `System.Windows.Forms.Screen` / `RDR2.UI.Screen` compile ambiguity by using explicit aliases.
- Runtime compile/execution is still pending user validation.

Source: `tools/rdr2/CTB_RDR2_LiveDeerRecorder_v0.1.1.cs`.


## 2026-09-19 — RedM Creature Lab v0.2.2

- Pivoted controlled creature runtime probing from Story Mode to Vanilla RedM.
- Verified RedM NUI menu, persistent Player -> A_C_Deer_01, and Restore Player.
- Added mandatory RedM `rdr3_warning` in v0.2.1.
- Preserved v0.2.1 recording failure: reliable network event overflow on `ctb_lab:saveChunk`.
- v0.2.2 changes recording transport to latent events, 10-frame chunks and compact six-number bone samples.
- v0.2.2 recording retest pending.
- Added `docs/CURRENT_HANDOFF.md` as the canonical new-chat continuation file.


## 2026-09-19 — RedM Creature Lab v0.2.3

- Verified v0.2.2 latent transport using 20 real chunks / 200 contiguous frames.
- Prior reliable-event overflow no longer reproduced.
- Found cadence bug: 20 Hz target measured 16.505 Hz.
- Added absolute-deadline scheduler.
- Added `sessionMs`, skipped-deadline and max-lateness diagnostics.


## 2026-09-19 — RedM Creature Lab v0.2.4

- Consolidated each completed capture to exactly 3 files: meta, frames.ndjson, summary.
- Added ordered append to one frames file.
- Added verified finalize protocol with expected frame/chunk counts and client ACK.
- Added strict CreatureProfile model validation.
- Stopped querying unresolved bone tags.
- Renamed spawned Wild Deer to Test Deer.
- Separated profile schema version from generating lab version.
- Ambient Native Observer deferred to next feature version.


## 2026-09-19 — RedM Creature Lab v0.2.4 — verified

- Verified 3-file capture output.
- Verified finalization ACK: 431/431 frames and 44/44 chunks.
- Verified 150/150 seed bones with no invalid or non-finite samples.
- Verified absolute-deadline timing at 20.0047 Hz (mean 49.988 ms).
- Promoted v0.2.4 to the known-good RedM capture baseline.
- Next: Ambient Native Deer Observer + environment context.


## 2026-09-19 — RedM Creature Lab v0.3.0

- Added Ambient Native Deer Observer.
- Added observer-only nearest `A_C_Deer_01` selection from RedM CPed pool.
- Added environment context: distance, bearing, LOS, observer movement and weapon state.
- Preserved v0.2.4 verified 3-file/finalize/20 Hz capture baseline.
- Real ambient-runtime test pending.


## 2026-09-19 — RedM Creature Lab v0.3.2

- Real v0.3.1 Hard Restore test still returned an invisible human.
- Reclassified v0.3.1 restore as unverified.
- Added explicit human metaped appearance reconstruction:
  - outfit preset 0;
  - ped variation refresh;
  - alpha reset / alpha 255;
  - repeated post-swap appearance normalization.
- v0.3.2 runtime retest pending.
