# CTB RAGE Creature Bridge — Execution Log

Chronological engineering record for meaningful project actions.

**Rule:** never delete a failed entry after it is fixed. Record the later fix as a new entry so the project retains the reason, evidence and next stage.

## 2026-09-17 — Project logging policy

**Result:** **SUCCESS**  
GitHub execution logging is mandatory for successful, failed, partial and pending-validation attempts. Failure history remains after later fixes.

---

## Historical — v0.6.4-alpha

**Area:** animation source/hash resolution  
**Result:** **FAILED**  
**Evidence:** compiler `CS1628`; an `out` parameter was captured inside LINQ.  
**Next:** copy the hash to a local before the lambda.

---

## Historical — v0.6.5-alpha

**Area:** compile fix + animation discovery  
**Result:** **SUCCESS / PREFLIGHT VERIFIED**  
**Evidence:** compile fixed; RDR-FULL 311 bones / 9,052 vertices preserved; RSC8 decoder finite.

---

## 2026-09-17 — v0.6.6-alpha

**Area:** broader locomotion discovery  
**Result:** **PARTIAL SUCCESS**  
**Evidence:** genuine deer YCDs discovered.  
**Failure:** ranking selected a dog animation.  
**Next:** target-species lock.

---

## 2026-09-17 — v0.6.7-alpha

**Area:** target-species locomotion ranking  
**Result:** **SUCCESS FOR SPECIES/DECODER GATE; BAKE BLOCKED**  
**Evidence:** selected `pack:/mammal_q5@deer@0_1.anim`; target=YES; decoder 48/48 finite.

---

## 2026-09-17 — v0.6.8-alpha

**Area:** direct MovementClipSet resolution  
**Result:** **PARTIAL SUCCESS / HYPOTHESIS REJECTED**  
**Evidence:** `MovementClipSet=0xBB22CDED`; no direct physical-file/YCD/DataFile hint relation.

---

## 2026-09-17 — v0.6.9-alpha

**Area:** movement metadata container discovery  
**Result:** **SUCCESS FOR RESOURCE DISCOVERY; BAKE BLOCKED**  
**Evidence:** exposed `CLIP_SETS_FILE`, `MOTION_SETS_FILE`, `MOTION_TASK_DATA_FILE`, `TASK_LOCO_FILE` and CodeX load APIs.

---

## 2026-09-17 — v0.7.0-alpha

**Area:** decoded movement metadata content graph  
**Result:** **PARTIAL SUCCESS — EXACT MOTION TASK DATASET FOUND**  
**Evidence:** exact `DEER / DEER_ON_FOOT / DeerIdles` task record.  
**Failure:** binary YMTs cannot be treated as XML.

---

## 2026-09-17 — v0.7.1-alpha

**Area:** binary metadata object graph  
**Result:** **SUCCESS FOR DATABAG DECODING / TASK CHAIN; BAKE BLOCKED**  
**Evidence:** `GetFileDataBag()` opened real CLIP_SETS/TASK_LOCO metadata.

---

## 2026-09-17 — v0.7.2-alpha

**Area:** DataBag entry-context reconstruction  
**Result:** **PARTIAL SUCCESS**  
**Evidence:** recovered real deer `fwClipSet`; TASK_LOCO entries 40/68, `deer=0x31E50E10`, `FilterSetId=creature_mammal`, `Loco__MotionReference[]`, fallback 68 -> 40.

---

## 2026-09-17 — v0.7.3-alpha

**Area:** semantic DataBag child decode  
**Result:** **SUCCESS FOR SEMANTIC DECODER / MOTION REFERENCES; BAKE BLOCKED**  
**Evidence:** real DictIds, motion-reference hashes and gait keys exposed.

---

## 2026-09-17 — v0.7.4-alpha

**Area:** first-order TASK_LOCO top-level xref  
**Result:** **PARTIAL SUCCESS / HYPOTHESIS REJECTED**  
**Evidence:** `seeds=24, motionKeys=754, clipKeys=11,991, links=0`.  
**Rejected:** first-order TASK_LOCO hashes are not direct top-level MOTION_SETS/CLIP_SETS keys.

---

## 2026-09-17 — v0.7.5-alpha

**Area:** nested semantic movement-reference resolution  
**Result:** **PARTIAL SUCCESS**  
**Evidence:** six local selector hits; zero first-order external semantic hits.  
**Conclusion:** several selector hashes are internal TASK_LOCO edges.

---

## 2026-09-17 — v0.7.6-alpha

**Area:** second-order TASK_LOCO graph  
**Result:** **PARTIAL SUCCESS / HYPOTHESIS REJECTED**  
**Evidence:** 30 second-order keys extracted; only two CLIP_SETS hits and both were generic `walk` inside unrelated human wander clip sets.  
**Conclusion:** readable gait/state hashes are not authoritative resource IDs.

---

## 2026-09-18 — v0.7.7-alpha

**Area:** named motion-network probe  
**Result:** **PARTIAL SUCCESS / SELECTION MODEL REJECTED**  
**Evidence:** `tokens=4, files=15, entries=5,429, directHits=0, exactHits=0, errors=0`.  
**Additional:** two earlier `creature` MOTION_SETS profiles decoded as snake, not deer.

---

## 2026-09-18 — v0.7.8-alpha real deer preflight

**Area:** exact task expansion + global raw enabled-DataFile scan  
**Result:** **PARTIAL SUCCESS — FIRST DETERMINISTIC MOTION-TASK -> CLIP_SETS EDGES**  
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; raw result `candidates=483, files=482, bytes=134,298,561, rawHits=12, downstreamHits=7, semanticFiles=3, semanticHits=53, errors=0`.  
**Proved:** seven exact DEER task ClipSet hashes occur as exact `CLIP_SETS_FILE` keys (fall, eyes, swim surface/base, tail, left ear, right ear).  
**Omission found:** raw token set did not include Ped `MovementClipSet=0xBB22CDED`.  
**Next:** add MovementClipSet to the proven global raw path and follow exact fwClipSet -> DictionaryId -> YCD chains.

Detailed evidence: `docs/checkpoints/V0.7.8_PREFLIGHT_RESULT.md`.

---

## 2026-09-18 — v0.7.9-alpha local build

**Area:** authoritative ClipSet chain  
**Result:** **FAILED TO COMPILE — NO PREFLIGHT**  
**Evidence:** `Rdr2AnimationDiscoveryProbe.cs(2684,95): error CS1628` because `out uint dictHash` was captured in a LINQ lambda inside `ResolveExactYcd`.  
**Unaffected:** all v0.7.8 verified evidence and RDR-FULL geometry/skeleton state.  
**Next:** copy `dictHash` to a normal local before the lambda.

---

## 2026-09-18 — v0.7.10-alpha real deer preflight

**Area:** compile hotfix + authoritative ClipSet/raw MovementClipSet analysis  
**Result:** **VERIFIED PREFLIGHT / PARTIAL SUCCESS**  
**Evidence:** local build succeeded and Golden Deer finished `WEIGHT PREFLIGHT SUCCESS`; 311-bone RDR-FULL state and 48/48 finite decoder preserved.  
**Raw result:** `candidates=483, files=482, bytes=134,298,561, rawHits=17, downstreamHits=12, semanticFiles=5, semanticHits=70, truncated=NO, errors=0`.  
**Control chain:** `anchors=8, exactEntries=7, dictionaries=7, exactYcdLinks=7, movementEntry=NO, movementYcd=NO, errors=0`.  
**Critical correction:** `MovementClipSet=0xBB22CDED` is found downstream but not as a top-level CLIP_SETS key. In `clip_sets.ymt` it appears as `FallbackId` of entry `0x0AC25092`; in `motions.ymt` it appears in child Base/Variant ClipSet fields.  
**Strongest new edge:** exact DEER TASK_LOCO contains `CollectionIdentifier=0xC780FE33` with selector `normal`; `data/loco/collections/motions.ymt` contains exact top-level collection `0xC780FE33`.  
**Interpretation:** authoritative path should follow TASK_LOCO collection -> motions collection -> MotionSet/ClipSet/MoveNetwork, not force MovementClipSet into a top-level CLIP_SETS relation.  
**Gate:** `ReadyForRsc7Bake=NO` remains correct.

Detailed evidence: `docs/checkpoints/V0.7.10_PREFLIGHT_RESULT.md`.

---

## 2026-09-18 — v0.7.11-alpha source checkpoint

**Area:** authoritative DEER TASK_LOCO -> `motions.ymt` collection graph  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** re-open only proven DEER TASK_LOCO entries at deeper semantic budget; extract CollectionIdentifier/selector pairs; resolve exact `motions.ymt` collection keys; deep-decode per-motion/base/variant Name/Motion/MotionSet/ClipSet/MoveNetwork/gaits; count MovementClipSet uses; cross-link referenced ClipSet and MotionSet hashes to their exact metadata key indices.  
**Safety:** diagnostic-only; cannot open `ReadyForRsc7Bake`.  
**Build kit SHA-256:** `d59338483d9ed472cfa71a22b38d687e1103c7b0ad8b24149b20c9b906870394`.  
**Source patch SHA-256:** `f617b73ae009c3558ace6128611abe590c94a6f79f80fb84222b28080c2562c2`.  
**Snapshot:** `snapshots/v0.7.11-alpha/README.md`.  
**Next:** local CodeX build + Golden Deer preflight; inspect `loco-task-collection`, `loco-motion`, `loco-clipset-key`, `loco-motionset-key`, `loco-collection-link`, and `Authoritative loco collection result`.

---

## 2026-09-18 — v0.7.11-alpha real deer preflight

**Area:** authoritative DEER TASK_LOCO -> `motions.ymt` collection graph  
**Result:** **VERIFIED PREFLIGHT / MAJOR PARTIAL SUCCESS**  
**Evidence:** local build succeeded and Golden Deer finished `WEIGHT PREFLIGHT SUCCESS`; 311-bone RDR-FULL state and 48/48 finite decoder preserved.  
**Graph result:** `taskEntries=2, seeds=14, motionsIndex=1,600, exactMatches=9, motionDefs=47, movementUses=12, clipRefs=29, clipKeyLinks=15, motionSetRefs=8, motionSetKeyLinks=4, errors=0`.  
**Normal chain:** DEER TASK_LOCO `CollectionIdentifier=0xC780FE33` / selector `normal` -> exact `motions.ymt` entry 1277 -> 16 motion definitions -> 11/11 referenced ClipSets resolve to exact CLIP_SETS keys -> MotionSet `0x97F5DD77` resolves to exact MOTION_SETS entry 440.  
**Critical correction:** Ped `MovementClipSet=0xBB22CDED` is an exact top-level CLIP_SETS key at entry **28,062**. The v0.7.10 negative result was caused by the previous authoritative resolver's 28,000-entry scan ceiling.  
**Additional evidence:** the same `0xBB22CDED` is used in exact deer normal Base/Variant branches with `taskmotioncreature_locoidle` and `taskmotioncreature_locoidle_slope`.  
**Gate:** `ReadyForRsc7Bake=NO` remains correct because the exact movement fwClipSet has not yet been followed to its authoritative streamed YCD.  

Detailed evidence: `docs/checkpoints/V0.7.11_PREFLIGHT_RESULT.md`.

---

## 2026-09-18 — v0.7.12-alpha source checkpoint

**Area:** exact MovementClipSet fwClipSet -> DictionaryId / YCD resolution  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** raise the authoritative CLIP_SETS scan budget from 28,000 to 40,000; deep-expand exact entry 28,062; persist movement entry identity/scalar count; reuse the existing `fwClipSet -> DictionaryId / Groups.DictId -> exact YCD` resolver.  
**Safety:** the final production bake rule is unchanged; an authoritative movement YCD must match the selected candidate source path before the bake gate can open.  
**Build kit SHA-256:** `4801addcc2e087315a02113278a5a8617588519e4cbf67eeeae4b3ee3a5c0b3e`.  
**Source patch SHA-256:** `285e8aebb207a40dc3d20641353fb9c82cb65116d9316816ab41d6d5da314ca8`.  
**Snapshot:** `snapshots/v0.7.12-alpha/README.md`.  
**Next:** local CodeX build + Golden Deer preflight; inspect `authoritative-movement-clipset-entry`, exact movement `authoritative-clipset-link`, final chain result and summary.


---

## 2026-09-18 — v0.7.12-alpha real deer preflight

**Area:** exact Ped MovementClipSet fwClipSet -> DictionaryId resolution  
**Result:** **VERIFIED PREFLIGHT / MAJOR PARTIAL SUCCESS**  
**Evidence:** local build succeeded and Golden Deer finished `WEIGHT PREFLIGHT SUCCESS`; 311-bone RDR-FULL state and 48/48 finite decoder preserved.  
**Exact movement entry:** `MovementClipSet=0xBB22CDED -> CLIP_SETS entry 28062 -> key 0xBB22CDED exact=YES`.  
**Expanded fwClipSet:** `DictionaryIds[0]=0x322DBB3B`, `StreamingPolicy=1`, `GetupSet=nmbs_deer_getups`.  
**Control result:** `anchors=8, exactEntries=8, dictionaries=8, exactYcdLinks=7, movementEntry=YES, movementYcd=NO, errors=0`.  
**Interpretation:** the remaining unresolved edge is `DictionaryId=0x322DBB3B -> physical streamed YCD`. That hash is also the Ped `ClipDictionaryName`, but it is not a physical YCD stream/file hash or literal filename.  
**Gate:** `ReadyForRsc7Bake=NO` remains correct.  

Detailed evidence: `docs/checkpoints/V0.7.12_PREFLIGHT_RESULT.md`.

---

## 2026-09-18 — v0.7.13-alpha source checkpoint

**Area:** logical clip-dictionary identity -> physical streamed YCD  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** enumerate up to 12,000 physical YCD entries / 2 GiB raw data; raw-prefilter for `0x322DBB3B`; load only raw hits; compare internal `Clips.Name / NameHash / DictionaryHash / Hash`; record exact matches and ambiguity/truncation; hydrate a unique authoritative movement YCD into animation ranking.  
**Safety:** multiple matches, truncated scans or no internal match cannot promote the movement YCD; the existing exact selected-source-path bake gate remains unchanged.  
**Build kit SHA-256:** `3e522fe47b5e0d5e8a9fb0f55875d39145a95f2dcc81dc67af4b180b0214e534`.  
**Source patch SHA-256:** `0eec9b66d16df4a7fbaf95144d42ecf675a6ecc21478fe3c1dc9391ea201c265`.  
**Snapshot:** `snapshots/v0.7.13-alpha/README.md`.  
**Next:** local CodeX build + Golden Deer preflight; inspect logical-YCD dictionary scan, exact internal matches, hydration and final summary.


---

## 2026-09-18 — v0.7.13-alpha local build

**Area:** logical clip-dictionary -> physical YCD resolver  
**Result:** **FAILED TO COMPILE — NO PREFLIGHT**  
**Errors:** `CS0103 ReadUInt32LE` and `CS0103 ReadUInt32BE` at `Rdr2AnimationDiscoveryProbe.cs:2626`.  
**Cause:** those helpers exist only as local functions inside the older global raw metadata probe method; the new `ResolveYcdByLogicalClipDictionaryHash` method cannot see them.  
**Unaffected:** all verified v0.7.12 evidence and the 311-bone/9,052-vertex RDR-FULL state.  
**Next:** compile-only hotfix with inline LE/BE uint decode.

---

## 2026-09-18 — v0.7.14-alpha source checkpoint

**Area:** v0.7.13 CS0103 compile hotfix  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** replace the two out-of-scope helper calls inside logical-YCD `ContainsHash` with equivalent inline little-endian / big-endian uint decoding.  
**Semantics:** no resolver budgets, logical dictionary matching, authoritative promotion, hydration, skeleton behavior or bake gate changed.  
**Build kit SHA-256:** `232b582e2a705fe5320d87d8e33916a88d8cb649256d497e327db07b60b8160e`.  
**Source patch SHA-256:** `58c90bedd99d628fbe4814586cfed98223b32087b6c0cfea527de08c3b216796`.  
**Snapshot:** `snapshots/v0.7.14-alpha/README.md`.


---

## 2026-09-18 — v0.7.14-alpha real deer preflight

**Area:** logical clip-dictionary -> physical streamed YCD probe  
**Result:** **VERIFIED PREFLIGHT / PARTIAL SUCCESS — SCAN INCOMPLETE**  
**Evidence:** local build succeeded and Golden Deer finished `WEIGHT PREFLIGHT SUCCESS`; 311-bone RDR-FULL state and 48/48 finite decoder preserved.  
**Logical YCD result:** `totalYcd=36,296, entryBudget=12,000, scanned=12,000, bytes=1,234,638,784, rawHits=0, loaded=0, exactMatches=0, ambiguous=NO, truncated=YES, errors=0`.  
**Interpretation:** zero raw hits cannot reject the logical-dictionary hypothesis because the scan omitted 24,296 YCDs and an internal dictionary name may be string-backed rather than exposing its Jenkins hash as four raw bytes.  
**Movement state:** `movementEntry=YES, movementYcd=NO, ReadyForRsc7Bake=NO`.  
**Next:** semantic scan of the verified `clip_creatures_mammal` family, then complete the raw scan if needed.

Detailed evidence: `docs/checkpoints/V0.7.14_PREFLIGHT_RESULT.md`.

---

## 2026-09-18 — v0.7.15-alpha source checkpoint

**Area:** semantic-first logical YCD resolution + full raw fallback  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** semantically load every YCD in `clip_creatures_mammal` (up to 5,000, expected to be complete) and compare loaded internal clip-dictionary identity directly to `0x322DBB3B`. If no unique family match exists, expand raw scan to `40,000 entries / 8 GiB`, covering the current 36,296 YCD set. Raw 4-byte matching uses `Span.IndexOf`.  
**Safety:** family ambiguity/truncation cannot promote a YCD; production bake gate remains exact-source-path only.  
**Build kit SHA-256:** `5e5e8279e4ac7ee1a549471a3441b92a6e32ba12c51879b6113e5a86a8bf5f97`.  
**Source patch SHA-256:** `84cf24e8d33a3600f179909bd04cc97ffb8716d696de3281bbdf6e969933d160`.  
**Snapshot:** `snapshots/v0.7.15-alpha/README.md`.


---

## 2026-09-18 — v0.7.15-alpha real deer preflight

**Area:** complete logical clip-dictionary -> physical YCD test  
**Result:** **VERIFIED PREFLIGHT / HYPOTHESIS REJECTED**  
**Evidence:** Golden Deer completed `WEIGHT PREFLIGHT SUCCESS`; 311-bone RDR-FULL mapping and 48/48 finite decoder remain intact.  
**Family semantic scan:** `clip_creatures_mammal: 1,314/1,314 loaded, exactMatches=0, truncated=NO, errors=0`.  
**Global YCD raw scan:** `36,296/36,296 scanned, 6,750,367,808 bytes, rawHits=3, loaded=3, internalExactMatches=0, truncated=NO, errors=0`.  
**Conclusion:** the current interpretation `0x322DBB3B = physical/top-level YCD clip-dictionary identity` is rejected by the complete scan.  
**Additional clue:** the same Ped ClipDictionaryName hash is shared by multiple cervid peds while their MovementClipSets can differ, which is more consistent with a shared/base logical grouping.  
**Gate:** `ReadyForRsc7Bake=NO` remains correct.  
**Next:** pivot to exact normal-deer MotionSet `0x97F5DD77 -> MOTION_SETS entry 440 -> DictionaryIds -> streamed YAD`.

Detailed evidence: `docs/checkpoints/V0.7.15_PREFLIGHT_RESULT.md`.

---

## 2026-09-18 — v0.7.16-alpha source checkpoint

**Area:** authoritative MotionSet -> streamed YAD  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** deep-expand exact MOTION_SETS links from the verified TASK_LOCO/motions graph; prioritize normal deer collection `0xC780FE33`; extract `DictionaryIds[]` and `FallbackId`; resolve dictionary hashes to YAD/YCD; load exact YAD animation dictionaries and add their animations to ranking as `authoritative-motion-set-yad`.  
**Safety:** this checkpoint is diagnostic/hydration only and does not alter `ReadyForRsc7Bake`.  
**Source validation:** C# lexer errors=0; delimiter balance passed; patch dry-run passed; ZIP integrity passed; local .NET compiler unavailable.  
**Build kit SHA-256:** `27947888640da2d84cca32fb8882a6d86b8c415d9175de3e050ee40104bea25a`.  
**Source patch SHA-256:** `5d3b9d16721ff41fa5a0518fbb990f732b59b2f81e22f274fe8959174a051ca1`.  
**Snapshot:** `snapshots/v0.7.16-alpha/README.md`.


---

## 2026-09-18 — v0.7.16-alpha real deer preflight

**Area:** authoritative MotionSet -> DictionaryId -> streamed animation resource  
**Result:** **VERIFIED PREFLIGHT / MAJOR PARTIAL SUCCESS**  
**Evidence:** Golden Deer completed `WEIGHT PREFLIGHT SUCCESS`; 311-bone RDR-FULL state and 48/48 finite decoder preserved.  
**Normal deer:** collection `0xC780FE33` / selector `normal` -> MotionSet `0x97F5DD77` -> MOTION_SETS entry 440 exact=YES -> `DictionaryIds[0]=0x30F6D52C`.  
**Direct stream lookup:** `0x30F6D52C -> YAD=NO, YCD=NO`.  
**Other exact examples:** injured `0x664E766C -> DictionaryId 0xD838F35A`; alternate `0xB4E7F076 -> DictionaryId 0x72C1DF54`; neither maps directly to a YAD/YCD file hash.  
**Probe result:** `links=4, entries=3, dictionaries=3, exactYads=0, loadedYads=0, animationsAdded=0, errors=0`.  
**Conclusion:** exact MotionSet graph is valid, but MotionSet DictionaryIds are not physical YAD/YCD stream hashes.  
**Gate:** `ReadyForRsc7Bake=NO`.  
**Next:** scan loaded YAD internal `Anims.NameHash` for exact logical dictionary identity.

Detailed evidence: `docs/checkpoints/V0.7.16_PREFLIGHT_RESULT.md`.

---

## 2026-09-18 — v0.7.17-alpha source checkpoint

**Area:** logical MotionSet dictionary identity -> physical streamed YAD  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** enumerate streamed YADs (budget 50,000), load each `YadFile`, compare `Anims.NameHash` to unresolved authoritative MotionSet DictionaryIds, record all physical matches, and promote/hydrate only a unique match from a complete scan.  
**Safety:** production `ReadyForRsc7Bake` is unchanged.  
**Source validation:** C# lexer errors=0; delimiter balance passed; patch dry-run against v0.7.16 passed; ZIP integrity passed; local .NET compiler unavailable.  
**Build kit SHA-256:** `c60748bb94d7c4ac02c9976999febd5e7b6bb5bdf50ab0a8aa69bb151a5846e3`.  
**Source patch SHA-256:** `2aad33d8c751c85e1b8784446aab035627898c7c91a0cb278c0389d6c17bc011`.  
**Snapshot:** `snapshots/v0.7.17-alpha/README.md`.


---

## 2026-09-18 — v0.7.17-alpha local build

**Area:** logical MotionSet DictionaryId -> internal streamed YAD dictionary resolver  
**Result:** **FAILED TO COMPILE — NO PREFLIGHT**  
**Error:** `Rdr2AnimationDiscoveryProbe.cs(4054,21): CS7036` — no argument supplied for required parameter `text` of `TryGetHashLikeUInt(object, out uint, out string)`.  
**Cause:** v0.7.17 called `TryGetHashLikeUInt(dict.NameHash, out internalHash)` with two arguments even though the existing helper requires the third `out string`.  
**Unaffected:** all verified v0.7.16 evidence, 311-bone RDR-FULL mapping, 50,000-entry YAD resolver design and bake gating.  
**Next:** compile-only hotfix passing `out _`.

---

## 2026-09-18 — v0.7.18-alpha source checkpoint

**Area:** v0.7.17 CS7036 compile hotfix  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** change the logical-YAD resolver call to `TryGetHashLikeUInt(dict.NameHash, out internalHash, out _)`.  
**Semantics:** no changes to YAD scan budget, internal dictionary matching, authoritative promotion, ranking hydration, skeleton behavior or `ReadyForRsc7Bake`.  
**Build kit SHA-256:** `2f8005ed181423305ea1371a1c8f738c68660ff74f2de6d318d4eaef4eec430f`.  
**Source patch SHA-256:** `5c214e8d6b4eb81b5c402f717bad7a117acd71c58d679fdf10ab7b78662fe56c`.  
**Snapshot:** `snapshots/v0.7.18-alpha/README.md`.


---

## 2026-09-18 — v0.7.18-alpha real deer preflight

**Area:** MotionSet DictionaryId -> streamed YAD internal dictionary identity  
**Result:** **VERIFIED PREFLIGHT / HYPOTHESIS REJECTED**  
**Evidence:** Golden Deer completed `WEIGHT PREFLIGHT SUCCESS`; 311-bone RDR-FULL mapping and 48/48 finite decoder preserved.  
**Complete scan:** `targets=3, totalYad=12,996, scanned=12,996/12,996, budget=50,000, matches=0, truncated=NO, errors=0`.  
**Per target:** `0x30F6D52C=0 matches`, `0xD838F35A=0`, `0x72C1DF54=0`.  
**Conclusion:** authoritative MotionSet DictionaryIds are not equal to streamed `YadFile.Anims.NameHash`.  
**Gate:** `ReadyForRsc7Bake=NO`.  
**Next:** metadata cross-reference of the exact DictionaryIds across all enabled DataFiles.

Detailed evidence: `docs/checkpoints/V0.7.18_PREFLIGHT_RESULT.md`.

---

## 2026-09-18 — v0.7.19-alpha source checkpoint

**Area:** authoritative MotionSet DictionaryId metadata cross-reference  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** scan all enabled RDR2 DataFiles for exact MotionSet DictionaryId uint hashes; mark MOTION_SETS self/source hits; classify downstream raw hits; DataBag-decode only hit files; report exact entry keys and field paths plus downstream DataFile types.  
**Safety:** diagnostic only; `ReadyForRsc7Bake` unchanged.  
**Source validation:** C# lexer errors=0; delimiter stack balanced; patch dry-run passed; ZIP integrity passed; local .NET compiler unavailable.  
**Build kit SHA-256:** `5722da5a4f6ee62cabab246b803564265411d33c302f3e883e6fc1a75b6694bd`.  
**Source patch SHA-256:** `709a39c81a88f2d8008092820df15592f0b879cc7034d76ad84bb176c54308e2`.  
**Snapshot:** `snapshots/v0.7.19-alpha/README.md`.


---

## 2026-09-18 — v0.7.19-alpha real deer preflight

**Area:** MotionSet DictionaryId metadata cross-reference  
**Result:** **VERIFIED PREFLIGHT / HYPOTHESIS REJECTED**  
**Evidence:** Golden Deer completed `WEIGHT PREFLIGHT SUCCESS`; 311-bone RDR-FULL mapping and 48/48 finite decoder preserved.  
**Probe result:** `targets=3, candidates=483, files=482, bytes=134,298,561, rawHits=3, downstreamRaw=0, semanticFiles=1, semanticHits=3, downstreamSemantic=0, truncated=NO, errors=0, downstreamTypes=-`.  
**Semantic hits:** entry 289 `DictionaryIds[0]=0xD838F35A`; entry 440 `DictionaryIds[0]=0x30F6D52C`; entry 532 `DictionaryIds[0]=0x72C1DF54`. All three are source/self hits in `MOTION_SETS_FILE`.  
**Conclusion:** MotionSet DictionaryIds have no downstream enabled-DataFile references and should not be treated as cross-DataFile resource IDs.  
**Gate:** `ReadyForRsc7Bake=NO`.  
**Next:** follow per-motion ClipSets present on the exact normal-deer motion records.

High-signal exact gait anchors:
- `trot -> ClipSet 0x1244E7BC -> CLIP_SETS entry 2805`
- `canter -> ClipSet 0x2257611B -> CLIP_SETS entry 5229`

Detailed evidence: `docs/checkpoints/V0.7.19_PREFLIGHT_RESULT.md`.

---

## 2026-09-18 — v0.7.20-alpha source checkpoint

**Area:** authoritative normal-deer per-motion ClipSet -> fwClipSet -> DictionaryId -> YCD  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** collect Item/Base/Variant ClipSets from exact `0xC780FE33 / normal` collection; require exact CLIP_SETS key links; deep-expand target fwClipSets; extract `DictionaryIds[] / Groups[].DictId / FallbackId`; resolve exact streamed YCDs; hydrate exact gait-linked clip/animation graphs.  
**Safety:** diagnostic/hydration only; `ReadyForRsc7Bake` remains unchanged.  
**Source validation:** C# lexer errors=0; delimiter stack balanced; patch dry-run passed; ZIP integrity passed; local .NET compiler unavailable.  
**Build kit SHA-256:** `00c5f290253094c6a2c20c956f6b9eeb953c3cbbd7c169359c8ca3436c26a310`.  
**Source patch SHA-256:** `8c0004977082dfe0b3b0429f3aa5f12b994c17eb70fda05cf8934281d1bb1039`.  
**Snapshot:** `snapshots/v0.7.20-alpha/README.md`.


---

## 2026-09-18 — v0.7.20-alpha real deer preflight

**Area:** authoritative normal-deer per-motion ClipSet -> fwClipSet -> YCD  
**Result:** **VERIFIED PREFLIGHT / MAJOR PARTIAL SUCCESS**  
**Evidence:** Golden Deer completed `WEIGHT PREFLIGHT SUCCESS`; 311-bone RDR-FULL mapping and 48/48 finite decoder preserved.  
**Probe:** `refs=32, unique=11, exactEntries=11, dictionaries=11, exactYcdLinks=8, loadedYcds=8, animationsAdded=16, errors=0`.  
**Direct YCD proof:** eight exact deer idle/variation ClipSets resolved to physical YCDs and hydrated successfully.  
**Trot:** `ClipSet=0x1244E7BC -> entry 2805 -> DictionaryId=creatures_mammal@deer@normal@trot_slow (0x78B09332) -> primaryYcd=NO -> FallbackId=0x0978B445`.  
**Canter:** `ClipSet=0x2257611B -> entry 5229 -> DictionaryId=creatures_mammal@deer@normal@canter_slow (0x1829EA97) -> primaryYcd=NO -> FallbackId=0xCBC5944A`.  
**Idle base:** `0xBB22CDED -> creatures_mammal@deer@normal@idle (0x322DBB3B) -> primaryYcd=NO`.  
**Gate:** `ReadyForRsc7Bake=NO`.  
**Next:** follow explicit fwClipSet FallbackId chains for unresolved locomotion gaits.

Detailed evidence: `docs/checkpoints/V0.7.20_PREFLIGHT_RESULT.md`.

---

## 2026-09-18 — v0.7.21-alpha source checkpoint

**Area:** authoritative gait fwClipSet FallbackId chains  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** for unresolved primary gait dictionaries, resolve `FallbackId` as exact CLIP_SETS keys; deep-expand fallback entries; recursively follow up to four hops; resolve/hydrate fallback YCDs; persist fallback evidence.  
**Safety:** fallback evidence never promotes the primary gait source and does not change `ReadyForRsc7Bake`.  
**Source validation:** C# lexer errors=0; delimiter stack balanced; patch dry-run passed; ZIP integrity passed; local .NET compiler unavailable.  
**Build kit SHA-256:** `68acc1fe660bb728caff01e13c5f6da546e2aa43e7e0f8bc6659968fa27df296`.  
**Source patch SHA-256:** `26a17599cd20cc861caed97d745bbe9a7b9ae55a45dc6f619d224474adc65b49`.  
**Snapshot:** `snapshots/v0.7.21-alpha/README.md`.


---

## 2026-09-18 — v0.7.21-alpha real deer preflight

**Area:** authoritative gait fwClipSet FallbackId chains  
**Result:** **VERIFIED PREFLIGHT / MAJOR PARTIAL SUCCESS**  
**Evidence:** Golden Deer completed `WEIGHT PREFLIGHT SUCCESS`; 311-bone RDR-FULL mapping and 48/48 finite decoder preserved.  
**Trot fallback:** `0x1244E7BC -> FallbackId 0x0978B445 -> CLIP_SETS entry 1472 -> creatures_mammal@deer@normal@trot (0x24F29F3A) -> next fallback none -> YCD none`.  
**Canter fallback:** `0x2257611B -> FallbackId 0xCBC5944A -> CLIP_SETS entry 30541 -> creatures_mammal@deer@normal@canter (0xF36640B6) -> next fallback none -> YCD none`.  
**Probe:** `fallbackEntries=2, fallbackDicts=2, fallbackYcdLinks=0, fallbackLoaded=0, fallbackAnimations=0, errors=0`.  
**Conclusion:** fallback graph is authoritative and complete for these gaits, but the remaining dictionary identities are not physical YCD names/file hashes.  
**Gate:** `ReadyForRsc7Bake=NO`.

Detailed evidence: `docs/checkpoints/V0.7.21_PREFLIGHT_RESULT.md`.

---

## 2026-09-18 — v0.7.22-alpha source checkpoint

**Area:** authoritative gait DictionaryId -> internal YCD/YAD resource identity  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** gather unresolved primary/fallback gait dictionary hashes; semantic-scan the complete `clip_creatures_mammal` YCD family for loaded internal `Clips` identity; scan the complete streamed YAD set for loaded internal `Anims` identity; record all matches and hydrate only complete unique targets.  
**Safety:** diagnostic/hydration only; `ReadyForRsc7Bake` unchanged.  
**Source validation:** C# lexer errors=0; delimiter stack balanced; patch dry-run passed; ZIP integrity passed; local .NET compiler unavailable.  
**Build kit SHA-256:** `090883bf2fb29204ecc77a075498d36820db5e308c0e5f4c248b0dd6200c8e86`.  
**Source patch SHA-256:** `cd29f4efdcd40418219fbf223b1feb657f0dbd07da8e878333a832063347cdf8`.  
**Snapshot:** `snapshots/v0.7.22-alpha/README.md`.


---

## 2026-09-18 — v0.7.22-alpha real deer preflight

**Area:** authoritative gait DictionaryId -> internal YCD/YAD resource identity  
**Result:** **VERIFIED PREFLIGHT / HYPOTHESIS REJECTED**  
**Evidence:** Golden Deer completed `WEIGHT PREFLIGHT SUCCESS`; 311-bone RDR-FULL mapping and 48/48 finite decoder preserved.  
**Targets:** `0x1829EA97 canter_slow`, `0x24F29F3A trot`, `0x322DBB3B idle`, `0x78B09332 trot_slow`, `0xF36640B6 canter`.  
**Complete scans:** `YCD 1,314/1,314, matches=0`; `YAD 12,996/12,996, matches=0`; `uniqueTargets=0, loaded=0, animationsAdded=0, truncated=NO, errors=0`.  
**Conclusion:** gait DictionaryIds are not top-level/internal YCD Clips identities and are not streamed YAD Anims identities.  
**Gate:** `ReadyForRsc7Bake=NO`.  
**Next:** inspect individual RSC8 clip `DictHash` / `NameHash` inside the complete creature-mammal YCD family.

Detailed evidence: `docs/checkpoints/V0.7.22_PREFLIGHT_RESULT.md`.

---

## 2026-09-18 — v0.7.23-alpha source checkpoint

**Area:** authoritative gait DictionaryId -> individual RSC8 clip entry  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** scan every clip in the complete `clip_creatures_mammal` YCD family; compare `clip.DictHash` to unresolved authoritative gait DictionaryIds; compare `clip.NameHash` to exact normal-deer motion hashes; record referenced animation hashes and hydrate matching YCD graphs.  
**Rationale:** verified idle-variation YCDs show the individual clip layer carries logical dictionary and clip identities even when higher-level resource identity tests do not.  
**Safety:** diagnostic/hydration only; `ReadyForRsc7Bake` unchanged.  
**Source validation:** C# lexer errors=0; braces/parens balanced; patch dry-run passed; ZIP integrity passed; local .NET compiler unavailable.  
**Build kit SHA-256:** `6a551eac1aecfe8504590dcca5632875533ad45e5c6b7a689d36c4539d41a4c5`.  
**Source patch SHA-256:** `ea11e0dcf4eeea0c0a0996c05b365de1be981c3e53f31c6efb6c4b3f89ca11cd`.  
**Snapshot:** `snapshots/v0.7.23-alpha/README.md`.


---

## 2026-09-18 — v0.7.23-alpha real deer preflight

**Area:** authoritative gait DictionaryId -> individual RSC8 clip entry  
**Result:** **VERIFIED PREFLIGHT / HYPOTHESIS REJECTED**  
**Evidence:** local build succeeded; Golden Deer finished `WEIGHT PREFLIGHT SUCCESS`; 311-bone RDR-FULL state and 48/48 finite decoder preserved. Complete creature-mammal scan covered 1,314/1,314 YCDs and 4,895 individual clips with `dictMatches=0, motionMatches=0, truncated=NO, errors=0`.  
**Conclusion:** the five unresolved authoritative gait DictionaryIds are not individual `Rsc8Clip.DictHash` values inside the complete `clip_creatures_mammal` family.  
**Gate:** `ReadyForRsc7Bake=NO` remains correct.  
**Next:** combine the earlier complete global raw-YCD evidence with clip-level semantic inspection.

Detailed evidence: `docs/checkpoints/V0.7.23_PREFLIGHT_RESULT.md`.

---

## 2026-09-18 — v0.7.24-alpha source checkpoint

**Area:** global raw-assisted authoritative gait clip-entry cross-reference  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** raw-scan all streamed YCDs for all five unresolved gait DictionaryIds; load only raw-hit files; inspect their individual `Rsc8Clip.DictHash` / `NameHash`; persist observed identities and hydrate only exact semantic matches.  
**Safety:** diagnostic-only; `ReadyForRsc7Bake` cannot be opened by this probe.  
**Build kit SHA-256:** `0c56421337700c43d26a61ee6855cf2c11b26792f17833b4b7f656d04df38aa1`.  
**Source patch SHA-256:** `7baeba4c8fb09d2e4c569992180d411716e5a76eb89d9b6b77005e81958316f9`.  
**Snapshot:** `snapshots/v0.7.24-alpha/README.md`.  
**Next:** local CodeX build + Golden Deer preflight.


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


---

## 2026-09-19 — RedM controlled runtime lab

**Area:** live Deer runtime capture / Story Mode bypass  
**Result:** **MAJOR PARTIAL SUCCESS**

**Verified evidence on owner's real RedM server:**
- txAdmin RedM Basic Server running;
- CTB NUI menu renders;
- `Player -> A_C_Deer_01` persists without Story Mode reverting to Arthur/John;
- `Restore Player` restores the original player.

**v0.2.1 failure preserved:** starting the 20 Hz / 150-bone recorder disconnected the client with `Reliable network event size overflow: ctb_lab:saveChunk`.

**v0.2.2 action:** replace ordinary reliable capture events with `TriggerLatentServerEvent`; reduce chunks 20 -> 10 frames; compact each per-frame bone sample to six numbers; retain identity/native-index data in session metadata.

**Status:** v0.2.2 source ready; real recording retest pending.

**Next:** 10-second IDLE capture -> Stop + Save -> verify no disconnect -> inspect meta / NDJSON chunks / summary.

Canonical continuation: `docs/CURRENT_HANDOFF.md`.


---

## 2026-09-19 — RedM Lab v0.2.2 real capture

**Result:** **NETWORK TRANSPORT VERIFIED / TIMING PARTIAL**

Real uploaded evidence:
- 20 valid chunk files;
- 200 contiguous frames;
- no JSON parse failures;
- player target remained `A_C_Deer_01`;
- 150 bones/frame;
- 30,000 finite bone samples;
- previous reliable-event overflow did not recur.

Timing:
- target 20 Hz;
- actual 16.505 Hz;
- mean interval 60.588 ms;
- median 65 ms;
- observed range 50..70 ms.

Cause: capture processing followed by a full `Wait(50)`.

Additional evidence: 150 seed bones produced 136 unique local-position trajectories with 9 exact duplicate trajectory groups, reinforcing that position-only evidence is insufficient for authoritative 104-ID mapping.

**Next:** v0.2.3 absolute-deadline scheduler, then runtime rotation/quaternion evidence.


---

## 2026-09-19 — RedM Creature Lab v0.2.4 source checkpoint

**Area:** capture data integrity / finalization / storage layout  
**Result:** **SOURCE READY — REAL VALIDATION PENDING**

Evidence from prior real session proved finalization loss:
- client reported 543 frames / 55 chunks;
- server persisted 540 frames / 54 chunks.

Changes:
- exactly 3 completed-session files;
- single append-only ordered frames.ndjson;
- expectedFrames/expectedChunks finalize request;
- server FINALIZE ACK only after all expected data is written;
- incomplete timeout is explicit, never silently successful;
- target model validation;
- unresolved bone tags are not queried;
- Restore Player waits for finalize;
- Spawn Wild Deer renamed Spawn Test Deer.

Ambient Native Observer deferred to next feature checkpoint.


---

## 2026-09-19 — RedM Lab v0.2.4 verified baseline

**Result:** **PASS**

Real session `ctb_A_C_Deer_01_free_1635740`:
- 3 output files;
- complete=true;
- 431/431 frames;
- 44/44 chunks;
- 150/150 seed bones;
- 64,650 finite samples;
- effective 20.0047 Hz;
- no parse errors.

v0.2.4 closes both the network-overflow and stop/finalization-loss problems while preserving the target 20 Hz cadence.

Position-only trajectories remain ambiguous (137 unique trajectories / 10 duplicate groups), so rotation/quaternion evidence remains required before authoritative 104-ID mapping.


---

## 2026-09-19 — RedM v0.3.1 restore regression / v0.3.2 response

**Observed real runtime result:** v0.3.1 Hard Restore still left the human player invisible.

Interpretation:
- model/entity-state restoration alone is insufficient;
- human metaped appearance/body/outfit reconstruction is required.

v0.3.2 source adds:
- SetPedOutfitPreset(..., 0, 0);
- ped variation update;
- alpha reset and alpha 255;
- repeated appearance normalization after Animal -> Human model swap.

**Status:** source ready; real runtime verification pending.

v0.2.4 remains the known-good capture baseline.


## 2026-10-01 — v0.7.53 Autopilot pre-build gate failure: patch-context mismatch

Owner Autopilot reached the real v0.7.53 pre-build gate.

```text
git fetch/pull: PASS
checkpoint discovery: v0.7.53-alpha
v0.7.52 canonical reconstruction: PASS
v0.7.53 reconstruction: FAIL
build: NOT RUN
Golden Deer: NOT RUN
```

Git rejected three v0.7.53 hunks against the canonical reconstructed v0.7.52 source:

- `CTB-CreatureBridge.EngineHost/Program.cs`: hunk context omitted the existing PointCloud calibration diagnostic suffix.
- `CodeX.Games.CreatureBridge/Geometry/Rdr2AnimationDiscoveryProbe.cs`: insertion context was short by one canonical blank line.
- `README.txt`: hunk expected a stale prose header instead of the actual v0.7.52 build-kit header.

Classification: **PACKAGING / PATCH-CONTEXT FAILURE — NOT A SCIENTIFIC RESULT**.

The alternate-motion census logic and safety restrictions were not changed. The patch was rebased onto the actual canonical v0.7.52 reconstruction and re-pinned from `55412ef7f1c566011e12cc1fc758b718115873797bcf78582af4686f6087ceb2` to `84436c627bc0bb9157cca489e669066d1060d0b5b9be297076c457f2021098e5`. Production RSC7 bake remains blocked.


## 2026-10-01 — v0.7.53 canonical patch SHA pin correction

The owner-side pre-build gate computed the canonical committed-patch SHA using the repository's authoritative `Get-GitBlobBytes + Ensure-TrailingLf + SHA-256` path.

Correct SHA-256:

`84436c627bc0bb9157cca489e669066d1060d0b5b9be297076c457f2021098e5`

A prior documentation/tooling update temporarily recorded an incorrect locally calculated SHA. The patch bytes themselves were not changed by this correction, and no scientific logic or safety gate changed.

Classification: **METADATA / HASH-PIN CORRECTION — NOT A SCIENTIFIC RESULT**.


## 2026-10-01 — v0.7.53 real Golden Deer Autopilot result

**Area:** exact PED-linked Pose Matcher alternate-motion census  
**Result:** **VERIFIED PREFLIGHT / CENSUS PASS — MAPPING REMAINS BLOCKED**

Owner run at HEAD `3b947115a1c757865bdb2c6fb94612e3a822a2df`.

```text
pre-build delta gate=PASS
v0.7.53 reconstruction=PASS
CodeX/EngineHost build=PASS
Golden Deer preflight=PASS
expected alternate-motion artifact=PASS
Autopilot=SUCCESS
```

Direct controls remained healthy: ordered mapping 19/19, held-out similarity 16/19, moving animation beats bind 15/19, direct gate YES.

Alternate census: 1,721 observations, 104/104 alternates observed, 13 with tiny rotational motion, 13 recurring across at least two ClipSets, 0 with position motion above the frozen threshold. The same 13 moved together in 8 successful contexts across 6 ClipSets; 91/104 were rotation-static.

**Interpretation:** weak synchronized motion consistent with quantization/compression or decoder-floor behavior, but not sufficient for identity mapping.

**Safety:** `Rsc7TrackMapAuthoritative=false`, `ReadyForRsc7Bake=NO`, production bake BLOCKED.

**Next:** v0.7.54 raw quaternion / quantization discriminator.

Detailed evidence: `docs/checkpoints/V0.7.53_GOLDEN_DEER_RESULT.md`.


## 2026-10-01 — v0.7.54 source checkpoint prepared

**Area:** raw quaternion-state discrimination for the 13 tiny synchronized v0.7.53 alternate signals  
**Result:** **SOURCE READY / PRE-BUILD GATE PENDING**

Question: determine whether the 13 signals reflect real encoded source changes, quantization/compression state changes, or decoder/interpolation floor behavior.

Frozen controls:

- exact v0.7.53 sample contexts;
- same nine deterministic clip times;
- unchanged v0.7.52/v0.7.53 quaternion decoder semantics;
- exact 13-ID target set from the owner-verified v0.7.53 result;
- direct native tags as controls.

New expected artifact:

`*.rsc8-pose-matcher-quaternion-raw-state.json`

Canonical patch:

`patches/v0.7.54/creaturebridge.incremental.patch`

SHA-256:

`5c5892d2386a7dcd93ce6dfa6509045a079d6c0b71cec4b2985f90b195b33813`

Gate:

`scripts/verify-v0754-delta.ps1`

No owner build or Golden Deer v0.7.54 result has been claimed yet. Production RSC7 bake remains blocked.


## 2026-10-01 — v0.7.54 raw-state discriminator owner result

**Result:** **PREFLIGHT VERIFIED — QUATERNION ANGULAR-DISTANCE NUMERICAL FLOOR**

Uploaded research bundle:

`golden-deer-v0.7.54.candidate.rdrfull.research-bundle.zip`

Bundle creation UTC:

`2026-10-01T03:06:03.9001506Z`

Raw-state summary:

```text
Samples=22
Observations=959
DirectControlObservations=855
DirectControlIdsObserved=45
TargetAlternateIds=13
TargetAlternateIdsObserved=13
TargetAlternateIdsWithDecodedMotion=13
TargetAlternateIdsWithRawStateChange=0
TargetAlternateIdsWithDecodedMotionWithoutRawStateChange=13
ObservationErrors=0
```

All 13 target alternates are StaticQuaternion tracks with one raw state, zero transitions, zero scalar step and zero frame-level angular range.

Nine direct-control observations reproduce the same legacy false-positive plateau with unchanged raw state.

A norm-corrected offline comparison over the supplied sample quaternions yields a maximum target angle of approximately `1.0745380149674385e-7 rad`, below the frozen `1e-5 rad` motion epsilon.

Classification: the v0.7.53 13-ID signal was a numerical angular-distance floor, not encoded alternate-bone motion.

Production mapping/bake gates remain closed.

Detailed evidence: `docs/checkpoints/V0.7.54_GOLDEN_DEER_RESULT.md`.


## 2026-10-01 — v0.7.55 source checkpoint prepared

**Question:** after a norm-safe quaternion angular-distance correction, do any of the 104 alternate IDs retain real motion in the same exact Pose Matcher sample population?

Only the quaternion angular-distance measurement changes.

Patch:

`patches/v0.7.55/creaturebridge.incremental.patch`

SHA-256:

`0bbfc27ff12e6afbb79d1f04304c6e770f688b886496904ca21203224453c05e`

Gate:

`scripts/verify-v0755-delta.ps1`

Expected artifact:

`*.rsc8-pose-matcher-normsafe-motion-recensus.json`

Status: **SOURCE READY / PRE-BUILD GATE PENDING**.

No build/preflight result is claimed yet. Production RSC7 bake remains blocked.


## 2026-10-01 — v0.7.55 owner result — norm-safe recensus

**Result:** **OWNER VERIFIED / PASS — 13 LEGACY ALTERNATE MOVERS CLEARED TO 0**

Uploaded research bundle:

`golden-deer-v0.7.55.candidate.rdrfull.research-bundle.zip`

```text
Samples=22
Observations=1721
DirectIdsObserved=45
LegacyDirectIdsWithMotion=41
NormSafeDirectIdsWithMotion=41
AlternateNamespaceIds=104
AlternateIdsObserved=104
LegacyAlternateIdsWithMotion=13
NormSafeAlternateIdsWithMotion=0
NormSafeAlternateIdsWithRotationMotion=0
NormSafeAlternateIdsWithPositionMotion=0
AlternateIdsClearedByNormSafeMetric=13
```

Maximum norm-safe alternate residual: `1.6858739404357617e-7 rad`, below the frozen `1e-5 rad` threshold.

The direct controls remain 41 -> 41, so the correction preserved legitimate direct motion while removing the 13 numerical false positives.

Scientific conclusion: **13 moving -> 0 moving is formally closed.**

Production track-map/bake gates remain closed.

Next authorized stage: **v0.7.56A Causal Perturbation Calibration**. v0.7.56B remains blocked until 56A passes.


## 2026-10-01 — v0.7.56A offline source prepared

Status:

```text
GATE-1 Normalization Fidelity     IMPLEMENTED / NOT RUN
GATE-2 Target-Only Offline Delta  IMPLEMENTED / NOT RUN
GATE-3 Runtime Cache Identity     NOT RUN
GATE-4 True Local Rotation        NOT RUN
Autopilot                         PAUSED
v0.7.56B                          LOCKED
```

Prepared canonical patch:

`patches/v0.7.56A/creaturebridge.incremental.patch`

SHA-256:

`04bd789344da78ec32b0c3ea9498f8c7cf160ddd599babdf1894d92ec0d3dd5b`

New EngineBuild source:

`CodeX.Games.CreatureBridge/Geometry/Rdr2CausalPerturbationOfflineProbe.cs`

Frozen offline policy:

```text
carrier=zzz_fast_mammal_q5@deer@0_1.anim
FrameCount=50
position epsilon=1e-6
rotation epsilon=1e-6 rad
scalar epsilon=1e-6
pulse=2 degrees
window=[0.40,0.60)
repetitions=3
trial pairs=30
generated YCDs=60
comparison=semantic decode-after-reopen
```

The active BUILD_MANIFEST checkpoint intentionally remains v0.7.55-alpha. A prepared-candidate entry points to v0.7.56A, while repository-level Autopilot pause prevents scheduled heavy execution during source review.

Runtime classification semantics are frozen: measurement/caching/local-transform failures are INVALID, not scientific FAIL.


## 2026-10-01 — v0.7.56A offline pre-build gate owner PASS

Owner command:

`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify-v0756a-delta.ps1`

Observed result:

```text
[PASS] Reconstructed v0.7.55 EngineBuild source from raw committed Git blobs.
[PASS] Reconstructed v0.7.56A EngineBuild source from raw committed Git blobs.
[PASS] v0.7.56A OFFLINE PRE-BUILD DELTA GATE PASSED.
```

Classification: **PREBUILD_GATE_PASS_BUILD_PENDING**.

Automatic Autopilot remains paused. A new explicit `-PreparedCandidate` switch allows only manual execution of the recorded v0.7.56A candidate while normal/scheduled invocations continue to stop at the repository pause.

Runtime GATE-3/GATE-4 remain NOT RUN. v0.7.56B remains LOCKED.

## 2026-10-01 — v0.7.56A first owner build attempt — compile-only failure

The owner reconstructed v0.7.56A successfully and launched the real CodeX/EngineHost build. Core, GTA5, and RDR2 projects compiled; `CodeX.Games.CreatureBridge` stopped on one compile error before any GATE-1/GATE-2 scientific execution:

```text
Rdr2CausalPerturbationOfflineProbe.cs(853,62): error CS0019:
Operator '%' cannot be applied to operands of type 'int' and 'Vector3'
```

Root cause: C# switch-expression parsing of `caseIndex % 3 switch`.

Compile-only correction:

```csharp
private static Vector3 AxisForCase(int caseIndex) => (caseIndex % 3) switch
```

Scientific semantics changed: **NO**. The deterministic X/Y/Z axis policy is unchanged. No thresholds, pulse parameters, carrier identity, target IDs, gate logic, runtime rules, or production RSC7 state changed.

Because the canonical patch changed before build verification, the prior pre-build PASS for the old patch is preserved as history but superseded for the amended candidate. New canonical patch SHA-256: `c9f0af38b875dd3b80f7cf0c9fa27196cb6a943e7329872c3045cdc6b3a5e961`.

Current classification: **SOURCE AMENDED / PRE-BUILD GATE PENDING**. Autopilot remains paused; v0.7.56B remains locked.

## 2026-10-01 — v0.7.56A amended pre-build gate owner PASS

Owner reran the checkpoint gate after the compile-only AxisForCase amendment.

```text
[PASS] Reconstructed v0.7.55 EngineBuild source from raw committed Git blobs.
[PASS] Reconstructed v0.7.56A EngineBuild source from raw committed Git blobs.
[PASS] v0.7.56A OFFLINE PRE-BUILD DELTA GATE PASSED.
```

Canonical patch SHA-256 remains:

`c9f0af38b875dd3b80f7cf0c9fa27196cb6a943e7329872c3045cdc6b3a5e961`

Classification: **PREBUILD_GATE_PASS_BUILD_PENDING**. Autopilot remains paused. GATE-1/GATE-2 are implemented but not yet run; GATE-3/GATE-4 are NOT_RUN; v0.7.56B remains locked.

## 2026-10-01 — v0.7.56A amended owner build PASS

The owner reconstructed the amended canonical v0.7.56A source and completed the real CodeX/EngineHost build successfully.

```text
CodeX.Core                  PASS
CodeX.Games.RDR2            PASS
CodeX.Games.GTA5            PASS
CodeX.Games.CreatureBridge  PASS
CTB-CreatureBridge.EngineHost PASS
blocking errors             0
warnings                    5
BUILD SUCCESS
```

The two CreatureBridge CS8321 warnings are unused local functions and the remaining warnings are the existing net7.0-windows EOL warning. They did not block the build.

Classification: **BUILD VERIFIED / OFFLINE GATE-1+GATE-2 PREFLIGHT PENDING**. No RedM/runtime evidence has been run. GATE-3/GATE-4 remain NOT_RUN; v0.7.56B and production RSC7 bake remain locked.


## 2026-10-01 — v0.7.56A offline GATE-1/GATE-2 owner PASS

Owner Golden Deer run completed the frozen offline causal experiment.

```text
Trials                   = 30/30
GeneratedResources       = 60/60
NormalizationGatePass    = PASS
TargetOnlyDeltaGatePass  = PASS
ReopenGatePass           = PASS
OfflineGatePass          = PASS
Classification           = OFFLINE_READY_RUNTIME_PENDING
RuntimeCacheIdentityGate = NOT_RUN
TrueLocalRotationGate    = NOT_RUN
```

This verifies the writable RawFloat normalization + save/reopen path and target-only pulse semantics for all 30 direct calibration trial pairs. It does not claim runtime bone identity or local-rotation measurement.

Packaging note: the compact research bundle contains the legacy diagnostic set but not the new standalone causal-offline JSON or 60 generated YCDs. The owner run retained loose diagnostics, and the standalone JSON was generated and parsed successfully. This is recorded as a non-blocking evidence-packaging gap.

Current classification: **OFFLINE VERIFIED / RUNTIME GATES PENDING**. GATE-3/GATE-4 remain NOT_RUN, v0.7.56B remains LOCKED, and production RSC7 bake remains BLOCKED.

Evidence checkpoint: `docs/checkpoints/V0.7.56A_OFFLINE_RESULT.md`.


## 2026-10-01 — v0.7.56A runtime GATE-3/GATE-4 source prepared

Status: **SOURCE READY / OWNER SOURCE GATE PENDING / RUNTIME NOT RUN**.

Prepared a standalone manual-only RedM causal calibration harness for the already-verified 60-YCD v0.7.56A package.

Canonical runtime kit is preserved as six base64 text parts under `snapshots/redm-lab-v0.7.56A/`. Repository-side reconstruction of the uploaded parts produced:

```text
bytes  = 18125
SHA256 = ac6b2e3156eb2fffeecd9dc08335b07c832d013c0e69290980e3602b676b3d79
files  = 11
```

Added:

- `scripts/verify-v0756a-runtime-source.ps1`;
- `scripts/prepare-v0756a-redm-runtime.ps1`;
- `docs/checkpoints/V0.7.56A_RUNTIME_GATE34_SOURCE.md`;
- `docs/checkpoints/V0.7.56A_RUNTIME_GATE34_EXECUTION_CONTRACT.md`.

GATE-3 runtime identity requirements include exact dictionary load, exact clip playback, current-time progression, paired-identity exclusion, and deterministic phase control.

GATE-4 uses full `GET_PED_BONE_MATRIX` basis data for the 149 non-root seed bones and the entity matrix for root. No derived-direction fallback is permitted. Missing/invalid matrix evidence is INVALID rather than FAIL.

The first 30 baseline captures occur before any pulse interpretation. The runtime noise thresholds and dominance rules are frozen in the source/contract before owner evidence.

Safety remains unchanged:

```text
GATE-3 = NOT_RUN
GATE-4 = NOT_RUN
v0.7.56B = LOCKED
Rsc7TrackMapAuthoritative = false
ReadyForRsc7Bake = NO
ProductionRsc7Bake = BLOCKED
Autopilot = PAUSED
```

Next owner action is the source gate only:

`git pull --ff-only; powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify-v0756a-runtime-source.ps1`


## 2026-10-01 — v0.7.56A runtime source gate first owner attempt — launcher invalid

Owner command reached `scripts/verify-v0756a-runtime-source.ps1` after a successful ff-only pull but stopped immediately during parameter-default evaluation:

```text
Join-Path : Cannot bind argument to parameter 'Path' because it is an empty string.
[string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
```

Classification: **INVALID BEFORE GATE / LAUNCHER-ONLY**.

No kit reconstruction, SHA gate, RedM deployment, GATE-3, or GATE-4 executed.

Fix applied to both runtime wrappers: `RepoRoot` is now optional in the param block and is resolved in the script body from `$MyInvocation.MyCommand.Path`. The frozen runtime kit was not changed and remains SHA-256 `ac6b2e3156eb2fffeecd9dc08335b07c832d013c0e69290980e3602b676b3d79`.

Next action: rerun the same owner source-gate command.


## 2026-10-01 — v0.7.56A runtime source gate owner PASS

Owner reran the source gate after the launcher-only fix.

```text
[PASS] v0.7.56A runtime GATE-3/GATE-4 source gate passed.
[CTB] Runtime source fingerprint: 00ae2222af55fb8c707333a2598f5829fe0a5f74ad7555172f3baab01fb6ee0f
[CTB] Safety: no DERIVED_DIRECTION_ONLY fallback; no GetPedBoneIndex mapping; v0.7.56B locked; production RSC7 blocked.
[PASS] v0.7.56A runtime kit SHA verified: ac6b2e3156eb2fffeecd9dc08335b07c832d013c0e69290980e3602b676b3d79
[PASS] v0.7.56A GATE-3/GATE-4 runtime SOURCE GATE PASSED.
```

Classification: **SOURCE GATE PASS / RUNTIME NOT RUN**.

No RedM runtime trial executed. GATE-3/GATE-4 remain NOT_RUN. Next authorized step is `prepare-v0756a-redm-runtime.ps1 -NoDeploy` to verify and stage all 60 YCD identities and the proven 150/150 seed-bone profile before deployment.


## 2026-10-01 — v0.7.56A runtime staging owner PASS

Owner ran the preparation wrapper with `-NoDeploy` after the runtime source gate passed.

```text
[PASS] v0.7.56A RedM runtime package prepared.
Offline artifact SHA256: 329a20716dc05a6af8e41f02438118b909cf43cb1c41d202d399a45d8872995a
Runtime source fingerprint: 00ae2222af55fb8c707333a2598f5829fe0a5f74ad7555172f3baab01fb6ee0f
Verified YCD identities: 60 / 60
Seed bone profile: 150 / 150
Package SHA256: 1d550bc2efb8a36898bcb0b623d5bb6622028e1e65a722263e149a3a97af71e2
NoDeploy selected; resource was staged only.
```

Classification: **STAGING PASS / DEPLOY NOT RUN**.

A deploy preflight was subsequently added to the outer wrapper so `server.cfg` must exist before any resource copy is attempted. This is deployment hardening only; the frozen runtime kit bytes and scientific semantics are unchanged.

GATE-3/GATE-4 remain NOT_RUN; v0.7.56B remains LOCKED; production RSC7 remains BLOCKED.


## 2026-10-01 — v0.7.56A RedM deployment owner PASS

Owner reran the preparation wrapper with the actual RedM server-data root.

```text
ServerDataRoot: F:\Redm(standlone)\server-data
[PASS] v0.7.56A RedM runtime package prepared.
Verified YCD identities: 60 / 60
Seed bone profile: 150 / 150
Deployed package SHA256: d255eb0b34c85acf3543b4ff08bec63246ca8702eab231b01acfcad77edb158c
Deployed resource: F:\Redm(standlone)\server-data\resources\[ctb]\ctb_v0756a_gate34
```

Classification: **DEPLOY PASS / RUNTIME NOT RUN**.

The resource is now ready for manual FXServer `refresh; ensure ctb_v0756a_gate34` and RedM F8 `ctb56a_gate34`. GATE-3/GATE-4 remain NOT_RUN until the saved runtime result is reviewed.


## 2026-10-01 — v0.7.56A first RedM runtime start — manifest INVALID

FXServer startup reached the deployed resource but rejected it before resource script startup:

```text
Warning: Resource ctb_v0756a_gate34 does not contain the RedM pre-release warning in fxmanifest.lua.
Please add rdr3_warning 'I acknowledge that this is a prerelease build of RedM, and I am aware my resources *will* become incompatible once RedM ships.' to fxmanifest.lua in this resource.
Couldn't start resource ctb_v0756a_gate34.
```

Classification: **INVALID BEFORE GATE / MANIFEST-ONLY**.

No GATE-3 or GATE-4 runtime evidence executed. The existing deployment evidence remains valid as file deployment evidence only, not as runtime-start evidence.

A deterministic compatibility-r2 transform was added to both outer runtime wrappers. It preserves the canonical runtime kit SHA `ac6b2e3156eb2fffeecd9dc08335b07c832d013c0e69290980e3602b676b3d79`, adds the required `rdr3_warning`, bumps only the resource version label to `0.7.56A-runtime-r2`, writes UTF-8 without BOM, and requires:

```text
compat fxmanifest SHA256 = 4f242288d01a4d2e26a0bfb1c4b48d03afd49f36907f239bb6f564559dfb2a15
expected source fingerprint = 304faf4e2d4c2da5c19bd87c3928eecfc496d4a328410f68c02400ec0c926aab
```

Scientific client/server logic, target IDs, pulse policy, frozen noise thresholds, PASS rules, v0.7.56B lock, and production RSC7 block are unchanged.

Next action: rerun the runtime source gate. Previous source-gate/deploy evidence is preserved historically but superseded for runtime start by compatibility-r2.


## 2026-10-01 — v0.7.56A runtime attempt #1 INVALID + owner crash

Owner invoked `ctb56a_gate34` on the compatibility-r2 resource and reported a RedM client crash shortly afterward. The server-side result was successfully preserved before/around the crash at:

`evidence/runtime/v0.7.56A/v0756a_gate34_20261001T162918Z_1.json`

Owner-uploaded result SHA-256: `1a3c2a4750f7192ddbfa124b8036bf88bdeb4eb6f20d7dcb6a8a70dca4e08f08`.

Recorded result:

```text
SourceManifestSha256    = 304faf4e2d4c2da5c19bd87c3928eecfc496d4a328410f68c02400ec0c926aab
Classification          = INVALID
ValidIdentityProofs     = 0 / 60
ValidTrials             = 0 / 30
First identity          = ctb56a_db88_r01_base
Loaded                  = true
Playing                 = false
TimeProgression         = false
PhaseControl            = false
StartedGameTimer        = 659458
CompletedGameTimer      = 661558
Elapsed                 = 2100 ms
Pulse captures          = 0
GATE-4 pose capture     = not reached
```

This is an apparatus/runtime-compatibility INVALID, not a causal scientific FAIL. Offline normalization and target-only delta gates remain PASS.

Source audit found a relevant unresolved CodeX RDR2 concern: `Rsc8ClipDictionary.BuildClips` and `Rsc8ClipDictionaryEntry.MapKey` carry TODOs noting that RDR2 appears to use a different hash/bucket lookup. The observed loaded-dictionary/non-playing-clip behavior is consistent with clip lookup/serialization incompatibility, but this remains a hypothesis rather than a proven root cause.

Safety response: full `TaskPlayAnim` playback is frozen. Do not retry `ctb56a_gate34`.

runtime-r3 source is prepared as a deterministic transform over the unchanged canonical kit:

```text
Mode                   = RESOLVE_ONLY_NO_TASK_PLAY_ANIM
Full command           = BLOCKED
Safe probe             = ctb56a_gate34_probe
Probe identity         = ctb56a_db88_r01_base
Spawn deer             = false
TaskPlayAnim allowed   = false
GATE-4 capture allowed = false
fxmanifest SHA256      = 1853c136f3d1fc8dae1f17caaa6b3b70a29b1e05366cd977799949ef654b794c
client SHA256          = 152208391e18f9b71384d564eb6885699e92698b8df09f03ae99bfa76a503ada
expected fingerprint   = 8a774033c824e02642d89433bf10c08c300192a2587bb797bcc618840da0bd31
```

The resolve-only probe uses one dictionary and a non-playing clip-duration lookup. It cannot pass GATE-3/GATE-4 and cannot unlock v0.7.56B. Owner must run the runtime-r3 source gate before any redeploy.


## 2026-10-01 — runtime-r3 crash-safe source gate owner PASS

Owner command:

```powershell
git pull --ff-only; powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify-v0756a-runtime-source.ps1
```

Result:

```text
[PASS] RedM manifest compatibility applied
Compatibility fxmanifest SHA256 = 1853c136f3d1fc8dae1f17caaa6b3b70a29b1e05366cd977799949ef654b794c
[PASS] runtime-r3 crash-safe client applied
runtime-r3 client SHA256 = 152208391e18f9b71384d564eb6885699e92698b8df09f03ae99bfa76a503ada
Runtime source fingerprint = 8a774033c824e02642d89433bf10c08c300192a2587bb797bcc618840da0bd31
Runtime kit SHA256 = ac6b2e3156eb2fffeecd9dc08335b07c832d013c0e69290980e3602b676b3d79
GATE-3/GATE-4 runtime SOURCE GATE = PASS
```

Classification: **runtime-r3 SOURCE GATE PASS / DEPLOY PENDING**.

This does not reclassify attempt #1 and does not pass GATE-3 or GATE-4. Full `ctb56a_gate34` remains blocked. Only deployment followed by `ctb56a_gate34_probe` is authorized.


## 2026-10-01 — runtime-r3 crash-safe deployment owner PASS

Owner deployed runtime-r3 to the actual RedM server-data root.

```text
Runtime fingerprint = 8a774033c824e02642d89433bf10c08c300192a2587bb797bcc618840da0bd31
Verified YCDs       = 60 / 60
Seed bones          = 150 / 150
Package SHA256      = fb80f9faa27b4ee2d42d82015629d9cf6c2cae8f61a4733ccfb07856588fa21e
Resource            = F:\Redm(standlone)\server-data\resources\[ctb]\ctb_v0756a_gate34
```

Classification: **DEPLOY PASS / SAFE PROBE NOT RUN**.

Only `ctb56a_gate34_probe` is authorized. Full `ctb56a_gate34` remains blocked and must not be retried.
