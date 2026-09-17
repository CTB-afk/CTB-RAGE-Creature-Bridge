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
**Evidence:** compiler `CS1628`; `requestedHash` (`out` parameter) was captured inside LINQ.  
**Cause:** C# language rule.  
**Unaffected:** MetaPed / 311-bone RDR-FULL geometry.  
**Next:** copy hash to a local before the lambda.

---

## Historical — v0.6.5-alpha

**Area:** compile fix + animation discovery  
**Result:** **SUCCESS / PREFLIGHT VERIFIED**  
**Evidence:** compile blocker fixed; RDR-FULL 311 bones / 9,052 vertices preserved; RSC8 decoder finite.  
**Remaining uncertainty:** fallback source was synchronized interaction choreography rather than proven locomotion.  
**Next:** separate decode health from locomotion classification.

---

## 2026-09-17 — v0.6.6-alpha

**Area:** broader locomotion discovery  
**Result:** **PARTIAL SUCCESS**  
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; 160 YCDs ranked / 62 loaded / 60 detailed / 0 scan errors; genuine deer YCDs discovered.  
**Failure:** final rank selected `mammal_q3@dog@0_1.anim`; decoder 48/48 finite but wrong species.  
**Additional evidence:** `MovementClipSet=NbzbDDA_0xBB22CDED`, `MotionTaskDataSetName=deer`.  
**Next:** target-species lock.

Detailed evidence: `docs/checkpoints/V0.6.6_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.6.7-alpha

**Area:** target-species locomotion ranking  
**Result:** **SUCCESS FOR SPECIES/DECODER GATE; BAKE BLOCKED**  
**Evidence:** selected `pack:/mammal_q5@deer@0_1.anim`; target=YES; 43 unique bones / 41 matched / 2 missing; decode 48/48 finite.  
**What this proves:** wrong-animal selection fixed.  
**Remaining:** source association still heuristic.  
**Next:** resolve authoritative movement relationship.

Detailed evidence: `docs/checkpoints/V0.6.7_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.6.8-alpha

**Area:** direct MovementClipSet resolution  
**Result:** **PARTIAL SUCCESS / HYPOTHESIS REJECTED**  
**Evidence:** parsed `0xBB22CDED`; `direct=0, ycd=0, dataFileHints=0, authoritativeYcd=NO, errors=0`.  
**What this proves:** `MovementClipSet` is not a direct physical-file/YCD hash under the tested relation.  
**Next:** inspect movement metadata containers.

Detailed evidence: `docs/checkpoints/V0.6.8_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.6.9-alpha

**Area:** movement metadata container discovery  
**Result:** **SUCCESS FOR RESOURCE DISCOVERY; BAKE BLOCKED**  
**Evidence:** exposed `CLIP_SETS_FILE`, `MOTION_SETS_FILE`, `MOTION_TASK_DATA_FILE`, `TASK_LOCO_FILE`; `MotionTaskDataSetName=deer -> 0x31E50E10`; useful CodeX DataBag/meta APIs identified.  
**Next:** inspect decoded metadata contents.

Detailed evidence: `docs/checkpoints/V0.6.9_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.0-alpha

**Area:** decoded movement metadata content graph  
**Result:** **PARTIAL SUCCESS — EXACT MOTION TASK DATASET FOUND**  
**Evidence:** exact `DEER` task record found with `DEER_ON_FOOT`, `DeerIdles`, deer fall/idle/eye/swim clip-set identifiers. Content result: `probed=19, loaded=4, hits=35, movementExact=NO, motionTaskExact=YES, errors=15`.  
**Failure reason:** binary YMTs such as `clip_sets.ymt`, `motion_sets.ymt`, `animal.ymt` do not materialize as XML.  
**Next:** decode binary metadata with DataBag.

Detailed evidence: `docs/checkpoints/V0.7.0_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.1-alpha

**Area:** structured DEER task + binary metadata graph  
**Result:** **SUCCESS FOR BINARY OBJECT DECODING / TASK CHAIN; BAKE BLOCKED**  
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; `motion-task-exact name=DEER type=DEER_ON_FOOT idleNetwork=DeerIdles`; binary result `sources=15, roots=30, hits=15, movementExact=NO, taskChain=YES, errors=0`.  
**What this proves:** `GetFileDataBag()` opens the real binary movement resources.  
**Remaining:** leaf matches lacked complete parent/sibling context.  
**Next:** reconstruct exact DataBag entries.

Detailed evidence: `docs/checkpoints/V0.7.1_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.2-alpha

**Area:** DataBag entry-context reconstruction  
**Result:** **PARTIAL SUCCESS — REAL FWCLIPSET + TASK_LOCO STRUCTURE RECOVERED; BAKE BLOCKED**  
**Evidence:** `probed=15, contexts=15, highSignal=3, errors=0`; real deer `fwClipSet` entries recovered; TASK_LOCO entries 40/68 contain `deer=0x31E50E10`, `FilterSetId=creature_mammal`, `MotionTypes`, `Loco__MotionReference[]`; entry 68 falls back to entry 40.  
**Failure reason:** generic reflection output budget was consumed by DataBag bookkeeping before nested semantic children.  
**Next:** semantic DataBag walker.

Detailed evidence: `docs/checkpoints/V0.7.2_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.3-alpha

**Area:** semantic `fwClipSet` / TASK_LOCO child decoding  
**Result:** **SUCCESS FOR SEMANTIC DECODER / MOTION-REFERENCE DISCOVERY; BAKE BLOCKED**  
**Evidence:** `probed=15, contexts=15, highSignal=4, semanticHighSignal=4, movementSemanticExact=NO, errors=0`; real `fwClipSet` DictIds and TASK_LOCO `Loco__MotionReference` hashes exposed; gait keys include `idle`, `walk`, `trot`, `canter`, `gallop`; target deer + decoder remain correct.  
**What this proves:** semantic child decoding is no longer the blocker.  
**Remaining:** reference hashes not yet cross-linked to authoritative YCD.  
**Next:** exact reference-hash xref.

Detailed evidence: `docs/checkpoints/V0.7.3_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.4-alpha real deer preflight

**Area:** first-order TASK_LOCO -> MOTION_SETS / CLIP_SETS top-level xref  
**Result:** **PARTIAL SUCCESS / HYPOTHESIS REJECTED**  
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; `seeds=24, motionKeys=754, clipKeys=11,991, links=0, authoritativeYcd=NO, ycdMatches=0, errors=0`; deer selection and 48/48 decode preserved.  
**Rejected relation:** first-order TASK_LOCO reference hash is not a direct top-level MOTION_SETS or CLIP_SETS key under the tested model.  
**Additional evidence:** selector hashes such as `0x1EC01CE0`, `0x2187B493`, `0x86E63FC0` reappear locally in TASK_LOCO, suggesting an internal graph.  
**Next:** search semantic values and local selector graph.

Detailed evidence: `docs/checkpoints/V0.7.4_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.5-alpha real deer preflight

**Area:** nested semantic movement-reference resolution  
**Result:** **PARTIAL SUCCESS — LOCAL SELECTOR GRAPH CONFIRMED; FIRST-ORDER EXTERNAL SEMANTIC-HASH HYPOTHESIS REJECTED**  
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; selected `pack:/mammal_q5@deer@0_1.anim`; target=YES; decoder 48/48 finite. Xref result: `seeds=24, motionKeys=754, clipKeys=11,991, semanticTargets=25, localSelectorHits=6, motionScanned=754, motionSemanticHits=0, clipScanned=78, clipSemanticHits=0, links=0, authoritativeYcd=NO, ycdMatches=0, errors=0`.  
**What succeeded:** exact selector hashes were proven to reappear inside the same authoritative TASK_LOCO graph: `0x1EC01CE0` in local maps; `0x2187B493` as controller key; `0x4F485502` as local normal-state hash; `0x86E63FC0` as nested map key.  
**Failure / rejected relation:** none of the verified first-order hashes, nor the Ped MovementClipSet semantic target, appeared inside all 754 MOTION_SETS semantic entries or the 78 bounded target-deer CLIP_SETS semantic entries.  
**Interpretation:** first-order `Loco__MotionReference` values are at least partly internal TASK_LOCO selectors/collections, not direct external resource IDs.  
**Gate:** `ReadyForRsc7Bake=NO` remains correct.  
**Next:** follow local selector branches to second-order child keys and profile real MOTION_SETS structure.

Detailed evidence: `docs/checkpoints/V0.7.5_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.6-alpha source checkpoint

**Area:** second-order TASK_LOCO graph probe + MOTION_SETS semantic profiling  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** follow verified local selector branches one level deeper; collect descendant Key hashes and TASK_LOCO motion-type/gait keys; test those derived hashes against MOTION_SETS/CLIP_SETS top-level and semantic values; rank MOTION_SETS entries by deer/mammal/gait signals and exact CLIP_SETS key intersections.  
**Safety:** second-order findings are diagnostic-only in v0.7.6 and cannot open `ReadyForRsc7Bake`.  
**Build kit SHA-256:** `f4b0ecde3c9c8087a2977cb6e3e42cd57d62d6da6f46fa805af2f76415c6d204`.  
**Source patch SHA-256:** `54db67f9092eb92dd479a92a577df9f9acb2dc7fce36321bba5f06058aba4f8c`.  
**Snapshot:** `snapshots/v0.7.6-alpha/README.md`.  
**Next:** local build + Golden Deer preflight; inspect `movement-xref-derived`, `movement-xref-derived-top`, `movement-xref-derived-semantic-hit`, `movement-xref-motion-profile`, xref result and final summary.
