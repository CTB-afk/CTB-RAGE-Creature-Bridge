# CTB RAGE Creature Bridge — Execution Log

Chronological engineering record for meaningful project actions.

**Rule:** never delete a failed entry after it is fixed. Record the later fix as a new entry so the project retains the reason, evidence and next stage.

## 2026-09-17 — Project logging policy

**Result:** **SUCCESS**  
GitHub execution logging is mandatory for both successful and failed attempts. Failed checkpoints remain in history after later fixes.

---

## Historical — v0.6.4-alpha

**Area:** animation source/hash resolution  
**Result:** **FAILED**  
**Evidence:** compiler `CS1628` because `requestedHash` (`out` parameter) was captured inside LINQ.  
**Cause:** C# language rule.  
**Unaffected:** MetaPed / 311-bone RDR-FULL geometry work.  
**Next:** copy the hash to a local variable before the lambda.

---

## Historical — v0.6.5-alpha

**Area:** compile fix + animation discovery  
**Result:** **SUCCESS / PREFLIGHT VERIFIED**  
**Evidence:** compiler blocker fixed; RDR-FULL remained 311 bones / 9,052 vertices; RSC8 decoder samples finite.  
**Remaining uncertainty:** fallback could still select synchronized interaction choreography rather than true locomotion.  
**Next:** separate decode health from locomotion classification.

---

## 2026-09-17 — v0.6.6-alpha

**Area:** broader locomotion discovery  
**Result:** **PARTIAL SUCCESS**  
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; 160 YCDs ranked / 62 loaded / 60 detailed / 0 scan errors; genuine deer YCDs discovered.  
**Failure:** final ranking selected `mammal_q3@dog@0_1.anim`; decoder was 48/48 finite but wrong species.  
**Additional evidence:** `MovementClipSet=NbzbDDA_0xBB22CDED`, `MotionTaskDataSetName=deer`.  
**Next:** hard target-species lock.

Detailed evidence: `docs/checkpoints/V0.6.6_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.6.7-alpha

**Area:** target-species locomotion ranking  
**Result:** **SUCCESS FOR SPECIES/DECODER GATE; BAKE BLOCKED**  
**Evidence:** selected `pack:/mammal_q5@deer@0_1.anim`; target=YES; 43 unique bones / 41 matched / 2 missing; coverage ~0.95349; decode 48/48 finite.  
**What this proves:** wrong-animal selection bug fixed.  
**Remaining uncertainty:** selected source still heuristic; authoritative movement metadata edge unresolved.  
**Next:** resolve MovementClipSet relationship.

Detailed evidence: `docs/checkpoints/V0.6.7_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.6.8-alpha

**Area:** direct MovementClipSet resolution  
**Result:** **PARTIAL SUCCESS / HYPOTHESIS REJECTED**  
**Evidence:** parsed `0xBB22CDED`; `direct=0, ycd=0, dataFileHints=0, authoritativeYcd=NO, errors=0`; deer selection and decoder remained healthy.  
**What this proves:** the tested direct physical-file/YCD/hash relation is wrong.  
**Next:** inspect movement metadata containers instead of guessing hashes.

Detailed evidence: `docs/checkpoints/V0.6.8_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.6.9-alpha real preflight

**Area:** CodeX movement metadata container discovery  
**Result:** **SUCCESS FOR RESOURCE DISCOVERY; BAKE BLOCKED**  
**Evidence:** real preflight exposed `CLIP_SETS_FILE`, `MOTION_SETS_FILE`, `MOTION_TASK_DATA_FILE`, `TASK_LOCO_FILE`; `MotionTaskDataSetName=deer` hashes to `0x31E50E10`; CodeX exposes `GetFileData`, `GetFileUTF8Text`, `GetFileXml`, `GetFileDataBag`, `AnalyzeFile`, and generic meta loading paths.  
**What this proves:** correct metadata families and access paths are known.  
**Unaffected:** 311 bones / 9,052 vertices, target species and 48/48 decode.  
**Next:** inspect decoded metadata contents.

Detailed evidence: `docs/checkpoints/V0.6.9_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.0-alpha real deer preflight

**Area:** decoded movement metadata content graph  
**Result:** **PARTIAL SUCCESS — EXACT MOTION TASK DATASET FOUND**  
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; `MOTION_TASK_DATA_FILE` decoded as `CMotionTaskDataManager`; exact `Name=DEER` record found with `onFoot.Type=DEER_ON_FOOT`, `QuadIdleNetworkName=DeerIdles`, deer fall/idle/eye/swim clip-set identifiers. Content result: `probed=19, loaded=4, hits=35, movementExact=NO, motionTaskExact=YES, errors=15`. Selected deer animation remains target=YES and decode 48/48 finite.  
**What this proves:** `MotionTaskDataSetName=deer` is an authoritative metadata edge and exposes the next locomotion identifiers.  
**Failure reason / uncertainty:** binary `.ymt` resources such as `clip_sets.ymt`, `motion_sets.ymt` and `TASK_LOCO_FILE` fail direct `GetFileXml()` materialization; exact `MovementClipSet=0xBB22CDED` relationship is still unresolved.  
**Unaffected:** RDR-FULL 311->311, 9,052 vertices, species lock, decoder.  
**Gate:** `ReadyForRsc7Bake=NO`.  
**Next:** decode/walk binary metadata objects through `GetFileDataBag()` and `AnalyzeFile()`.

Detailed evidence: `docs/checkpoints/V0.7.0_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.1-alpha real deer preflight

**Area:** structured DEER motion-task + binary metadata object graph  
**Result:** **SUCCESS FOR BINARY OBJECT DECODING / TASK CHAIN; BAKE BLOCKED**  
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; `motion-task-exact name=DEER type=DEER_ON_FOOT idleNetwork=DeerIdles`; binary object result `sources=15, roots=30, hits=15, movementExact=NO, taskChain=YES, errors=0`. `CLIP_SETS_FILE` exposed real deer entries including `world_deer_grazing_wanders...walk_enter/walk_exit`; `TASK_LOCO_FILE` exposed deer entries. Selected animation stayed `pack:/mammal_q5@deer@0_1.anim`, target=YES, decode=48/48 finite.  
**What this proves:** CodeX `GetFileDataBag()` successfully decodes the binary YMT movement resources and the DEER task chain reaches real deer clip/loco metadata with zero binary-object probe errors.  
**Failure reason / uncertainty:** current walker records matching leaf values but not full parent-entry sibling fields. `MovementClipSet=0xBB22CDED` still does not appear as an exact object value, so the exact locomotion resource edge is not proven.  
**Cosmetic issue:** one diagnostic string still labels itself `v0.7.0`; stale text only, no functional effect.  
**Unaffected:** 311-bone RDR-FULL, 9,052 vertices, species lock, decoder.  
**Gate:** `ReadyForRsc7Bake=NO`.  
**Next:** reopen the exact DataBag entries behind the hits and capture complete bounded scalar sibling context.

Detailed evidence: `docs/checkpoints/V0.7.1_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.2-alpha real deer preflight

**Area:** binary DataBag entry-context reconstruction  
**Result:** **PARTIAL SUCCESS — REAL FWCLIPSET + TASK_LOCO STRUCTURE RECOVERED; BAKE BLOCKED**  
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; entry-context result `probed=15, contexts=15, highSignal=3, errors=0`; selected deer animation remained target=YES and decoder remained 48/48 finite.  
**High-signal CLIP_SETS entries:** indices `1831`, `1921`, and `2476` correlate exactly with known deer grazing-wander walk-enter/walk-exit YCD names. Each decoded entry contains an `Item` of class `fwClipSet` with nine schema entries.  
**TASK_LOCO evidence:** decoded animal-loco entries `40` and `68` contain `MotionTaskDataSetName=deer` (`0x31E50E10`), `FilterSetId=creature_mammal`, `MotionTypes` arrays, and a struct-array field typed `Loco__MotionReference`. Entry `68` has a `FallbackName` pointing to the name/hash used by entry `40`, proving a fallback/inheritance relationship between two deer loco records.  
**What this proves:** the authoritative DEER motion-task chain now reaches real binary animal-locomotion structures and real `fwClipSet` objects. The remaining problem is semantic child-field extraction, not file access or YMT decoding.  
**Failure reason / uncertainty:** the generic reflection flattener spends its bounded output budget on DataBag `Class/Schema/FieldsLookup/Objects` bookkeeping; it reaches the `Loco__MotionReference[]` declaration and `fwClipSet` class but not the meaningful nested children. `MovementClipSet=0xBB22CDED` still has no exact semantic edge.  
**Unaffected:** 311-bone RDR-FULL, 9,052 vertices, species lock, decoder.  
**Gate:** `ReadyForRsc7Bake=NO`.  
**Next:** semantic DataBag walker that traverses `AllValues` by field name and skips schema bookkeeping.

Detailed evidence: `docs/checkpoints/V0.7.2_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.3-alpha source checkpoint

**Area:** semantic `fwClipSet` / `TASK_LOCO` DataBag field decoding  
**Action:** add a focused semantic walker that follows `AllValues` using resolved field names, descends into real `Value` objects, skips Class/Schema/FieldsLookup/Objects bookkeeping, preserves hash wrappers as string/hash/hex/decimal evidence, and records `SemanticScalars`.  
**Result:** **PENDING VALIDATION**  
**Evidence:** build kit created; SHA-256 `2bf03e3ab13cba46171f5c1bf81551531f31354edabf4b6f87a0a21d91105d1d`; source patch SHA-256 `d51d10dfc5b287f465fba288daa752a8bd19af891bbec21c465d628289d7336b`; snapshot `snapshots/v0.7.3-alpha/README.md`.  
**Intended proof:** expose actual `fwClipSet`, `MotionTypes`, and `Loco__MotionReference` child values and determine whether `0xBB22CDED` or another deterministic deer locomotion reference exists in the semantic graph.  
**Unaffected:** all v0.7.2 and earlier proven work. Production RSC7 bake remains intentionally blocked.  
**Next:** local build + Golden Deer preflight; inspect `movement-entry-semantic`, `semanticHighSignal`, `movementSemanticExact`, and final summary.
