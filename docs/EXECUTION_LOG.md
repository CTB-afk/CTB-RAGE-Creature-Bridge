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

## 2026-09-17 — v0.7.2-alpha source checkpoint

**Area:** binary DataBag entry-context reconstruction  
**Action:** parse the top-level DataBag index from v0.7.1 hits; reopen each exact entry; flatten bounded public scalar sibling values without the previous hash/name-only filter; correlate `DEER_ON_FOOT`, `DeerIdles`, exact deer clip-set identifiers and known target-deer locomotion YCD names.  
**Result:** **PENDING VALIDATION**  
**Evidence:** build kit created; SHA-256 `b20af9ed3aa057e40cefaa2c3b856a437c7a7468e1b48027b4b4cc4d9ac2e297`; snapshot `snapshots/v0.7.2-alpha/README.md`.  
**Intended proof:** expose sibling fields around the exact `TASK_LOCO_FILE` and `CLIP_SETS_FILE` entries so the authoritative motion/clip-set -> locomotion resource relationship can be followed rather than guessed.  
**Unaffected:** all v0.7.1 and earlier proven work. Production RSC7 bake remains intentionally blocked.  
**Next:** local build + Golden Deer preflight; inspect `movement-entry-context`, `Movement entry context result`, and final summary.
