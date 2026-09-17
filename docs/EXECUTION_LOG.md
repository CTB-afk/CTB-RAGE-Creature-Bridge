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
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; genuine deer YCDs discovered.  
**Failure:** final rank selected dog animation despite finite decoder output.  
**Next:** target-species lock.

Detailed evidence: `docs/checkpoints/V0.6.6_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.6.7-alpha

**Area:** target-species locomotion ranking  
**Result:** **SUCCESS FOR SPECIES/DECODER GATE; BAKE BLOCKED**  
**Evidence:** selected `pack:/mammal_q5@deer@0_1.anim`; target=YES; decoder 48/48 finite.  
**Next:** resolve authoritative movement relationship.

Detailed evidence: `docs/checkpoints/V0.6.7_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.6.8-alpha

**Area:** direct MovementClipSet resolution  
**Result:** **PARTIAL SUCCESS / HYPOTHESIS REJECTED**  
**Evidence:** `MovementClipSet=0xBB22CDED`; `direct=0, ycd=0, dataFileHints=0, authoritativeYcd=NO, errors=0`.  
**Conclusion:** it is not a direct physical-file/YCD hash under the tested relation.  
**Next:** inspect movement metadata containers.

Detailed evidence: `docs/checkpoints/V0.6.8_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.6.9-alpha

**Area:** movement metadata container discovery  
**Result:** **SUCCESS FOR RESOURCE DISCOVERY; BAKE BLOCKED**  
**Evidence:** exposed `CLIP_SETS_FILE`, `MOTION_SETS_FILE`, `MOTION_TASK_DATA_FILE`, `TASK_LOCO_FILE`; `MotionTaskDataSetName=deer -> 0x31E50E10`.  
**Next:** inspect decoded metadata contents.

Detailed evidence: `docs/checkpoints/V0.6.9_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.0-alpha

**Area:** decoded movement metadata content graph  
**Result:** **PARTIAL SUCCESS — EXACT MOTION TASK DATASET FOUND**  
**Evidence:** exact `DEER` task record with `DEER_ON_FOOT`, `DeerIdles`, and deer clip-set identifiers.  
**Failure:** binary YMT resources cannot be treated as XML.  
**Next:** DataBag decode.

Detailed evidence: `docs/checkpoints/V0.7.0_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.1-alpha

**Area:** binary metadata object graph  
**Result:** **SUCCESS FOR BINARY OBJECT DECODING / TASK CHAIN; BAKE BLOCKED**  
**Evidence:** `GetFileDataBag()` opened real binary movement resources; `DEER / DEER_ON_FOOT / DeerIdles` preserved.  
**Remaining:** leaf matches lacked full parent/sibling context.  
**Next:** reconstruct exact entries.

Detailed evidence: `docs/checkpoints/V0.7.1_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.2-alpha

**Area:** DataBag entry-context reconstruction  
**Result:** **PARTIAL SUCCESS — REAL FWCLIPSET + TASK_LOCO STRUCTURE RECOVERED; BAKE BLOCKED**  
**Evidence:** real deer `fwClipSet`; TASK_LOCO entries 40/68 contain `deer=0x31E50E10`, `FilterSetId=creature_mammal`, `MotionTypes`, `Loco__MotionReference[]`; entry 68 falls back to entry 40.  
**Next:** semantic DataBag walker.

Detailed evidence: `docs/checkpoints/V0.7.2_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.3-alpha

**Area:** semantic `fwClipSet` / TASK_LOCO child decoding  
**Result:** **SUCCESS FOR SEMANTIC DECODER / MOTION-REFERENCE DISCOVERY; BAKE BLOCKED**  
**Evidence:** real DictIds and `Loco__MotionReference` hashes exposed; gait keys include `idle`, `walk`, `trot`, `canter`, `gallop`.  
**Next:** exact reference-hash xref.

Detailed evidence: `docs/checkpoints/V0.7.3_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.4-alpha

**Area:** first-order TASK_LOCO -> MOTION_SETS / CLIP_SETS top-level xref  
**Result:** **PARTIAL SUCCESS / HYPOTHESIS REJECTED**  
**Evidence:** `seeds=24, motionKeys=754, clipKeys=11,991, links=0, authoritativeYcd=NO, ycdMatches=0, errors=0`.  
**Rejected relation:** first-order TASK_LOCO hash is not a direct top-level MOTION_SETS/CLIP_SETS key.  
**Next:** semantic-value and local-selector graph.

Detailed evidence: `docs/checkpoints/V0.7.4_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.5-alpha

**Area:** nested semantic movement-reference resolution  
**Result:** **PARTIAL SUCCESS — LOCAL SELECTOR GRAPH CONFIRMED; FIRST-ORDER EXTERNAL SEMANTIC-HASH HYPOTHESIS REJECTED**  
**Evidence:** `localSelectorHits=6`, but all 754 MOTION_SETS and 78 target-deer CLIP_SETS entries produced zero first-order semantic hits; errors=0.  
**What succeeded:** selector hashes such as `0x1EC01CE0`, `0x2187B493`, `0x4F485502`, `0x86E63FC0` reappear inside the same authoritative TASK_LOCO graph.  
**Next:** follow local selectors to second-order keys.

Detailed evidence: `docs/checkpoints/V0.7.5_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.6-alpha real deer preflight

**Area:** second-order TASK_LOCO graph + MOTION_SETS profiling  
**Result:** **PARTIAL SUCCESS — SECOND-ORDER GRAPH EXTRACTED; SECOND-ORDER RESOURCE-ID HYPOTHESIS REJECTED**  
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; selected `pack:/mammal_q5@deer@0_1.anim`; target=YES; decoder 48/48 finite. Xref result: `seeds=24, motionKeys=754, clipKeys=11,991, semanticTargets=25, localSelectorHits=6, derivedSeeds=30, derivedTopMotion=0, derivedTopClip=0, motionScanned=754, motionSemanticHits=0, derivedMotionHits=0, clipScanned=78, clipSemanticHits=0, derivedClipHits=2, motionProfiles=2, links=0, authoritativeYcd=NO, ycdMatches=0, errors=0`.  
**What succeeded:** 30 child/motion-type keys were extracted from real TASK_LOCO branches.  
**Failure / rejected relation:** no derived hash resolved through MOTION_SETS. The only two CLIP_SETS semantic hits were hash `0x83504C9C`, the literal state key `walk`, inside unrelated human wander clip sets. Therefore readable gait hashes are generic state labels, not authoritative resource IDs.  
**Additional evidence:** only two MOTION_SETS profiles scored, both with signal `creature`, but both had zero first-order hits, zero derived hits and zero CLIP_SETS-key intersections.  
**Gate:** `ReadyForRsc7Bake=NO` remains correct.  
**Next:** pivot to exact named motion networks from the DEER motion-task record and capture full semantic structure for the creature MOTION_SETS profiles.

Detailed evidence: `docs/checkpoints/V0.7.6_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.7-alpha source checkpoint

**Area:** authoritative motion-network discovery + MOTION_SETS profile detail  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** use exact motion-task identifiers `DeerIdles`, `MotionSwimming_Mammal`, and `DEER_ON_FOOT`; compute their hashes; scan network/loco/graph/state/blend/move DataFileMgr families and paths; DataBag-scan bounded relevant entries for exact network string/hash hits; persist field paths and semantic context; persist full semantic samples for the two `creature` MOTION_SETS profiles.  
**Safety:** network hits are diagnostic-only and cannot open `ReadyForRsc7Bake` in v0.7.7.  
**Build kit SHA-256:** `dd811ddc61fd7aa654e340b522c2cbf0528b163f699a01e55735c69cf60b60a9`.  
**Source patch SHA-256:** `522ed7b432a2e06f1b765ac285518bb3746e046fc18893d1d51fac37cc580080`.  
**Snapshot:** `snapshots/v0.7.7-alpha/README.md`.  
**Validation note:** source passed static brace/scope review here; this environment has no `dotnet`, so compile success is not claimed before the owner's local CodeX build.  
**Next:** local build + Golden Deer preflight; inspect `movement-network-*`, `Motion network result`, `movement-xref-motion-profile-detail`, and final summary.

---

## 2026-09-18 — v0.7.7-alpha real deer preflight

**Area:** named motion-network resolver  
**Result:** **PARTIAL SUCCESS — NETWORK PROBE CLEAN; READABLE TYPE/PATH SELECTION HYPOTHESIS REJECTED**  
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; selected `pack:/mammal_q5@deer@0_1.anim`; target=YES; decoder 48/48 finite. Network result: `tokens=4, types=4, files=15, entries=5,429, directHits=0, exactHits=0, errors=0`.  
**Additional evidence:** the two previously ranked `creature` MOTION_SETS profiles decode to `@creatures_reptile@snake@normal` and `@creatures_reptile_low_lod@snake@normal`; they are rejected as deer-locomotion evidence.  
**Failure / rejected relation:** exact `DeerIdles`, `MotionSwimming_Mammal`, and `DEER_ON_FOOT` name/hash values were not found in the bounded files selected by readable network/loco/graph/state type/path heuristics.  
**Interpretation:** the relevant resource may sit behind unresolved DataFile type labels or expose the identifiers only in raw binary form.  
**Gate:** `ReadyForRsc7Bake=NO` remains correct.  
**Next:** expand exact task records and perform a global raw-byte scan over all enabled DataFiles.

Detailed evidence: `docs/checkpoints/V0.7.7_PREFLIGHT_RESULT.md`.

---

## 2026-09-18 — v0.7.8-alpha source checkpoint

**Area:** exact DEER task-record expansion + global raw DataFile reference scan  
**Result:** **PENDING LOCAL VALIDATION**  
**Action:** capture all leaf fields from the exact `MOTION_TASK_DATA_FILE` and `PED_TASK_DATA_FILE` DEER records; emit `motion-task-ref` / `ped-task-ref`; print motion-network candidate file paths; scan raw bytes of every enabled DataFile entry for exact authoritative strings/Jenk hashes; classify self vs downstream hits; DataBag-decode only raw-hit files for field-level context.  
**Safety:** raw/hash hits remain diagnostic-only and cannot open `ReadyForRsc7Bake`.  
**Build kit SHA-256:** `8615d1a57e9461cb86ac3727147834110cb424bf1262522687be3c0a69605e2c`.  
**Source patch SHA-256:** `c7d6ef885416811ea6eb0d3de6a0a1e92bb33057dcf56106accb5f4a69b38295`.  
**Snapshot:** `snapshots/v0.7.8-alpha/README.md`.  
**Next:** local CodeX build + Golden Deer preflight; inspect `motion-task-ref`, `ped-task-ref`, `movement-network-file`, `raw-reference-hit`, `raw-reference-semantic`, `Global raw metadata result`, and final summary.
