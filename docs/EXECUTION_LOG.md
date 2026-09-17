# CTB RAGE Creature Bridge — Execution Log

This file is the chronological engineering record for meaningful project actions, including both successful and failed attempts.

Do not delete failed entries after they are fixed. Add the later resolution as a new entry so future work can understand what changed and why.

## Entry format

```text
Date:
Checkpoint / version:
Area:
Action:
Result: SUCCESS | FAILED | PARTIAL | PENDING VALIDATION
Evidence:
What this proves:
Failure reason / uncertainty:
Unaffected proven work:
Next action:
```

---

## 2026-09-17 — Project logging policy established

**Checkpoint / version:** repository process update  
**Area:** project tracking / reproducibility  
**Action:** Added mandatory GitHub execution logging to `docs/DEVELOPMENT_WORKFLOW.md` and created this chronological `EXECUTION_LOG.md`.  
**Result:** **SUCCESS**  
**Evidence:** repository documentation commit created on `feature/milestone-02-geometry`.  
**What this proves:** future work now has an explicit requirement to record both successful and failed attempts, their evidence, causes, and next stages.  
**Failure reason / uncertainty:** none.  
**Unaffected proven work:** all existing v0.6.5 and earlier verified results remain unchanged.  
**Next action:** validate `v0.6.6-alpha` against the owner's local CodeX tree and record the result here whether it succeeds or fails.

---

## Historical checkpoint — v0.6.4-alpha compile attempt

**Checkpoint / version:** `v0.6.4-alpha`  
**Area:** animation source/hash resolution  
**Action:** Build CreatureBridge against the owner's local CodeX tree after adding authoritative hash/fallback handling.  
**Result:** **FAILED**  
**Evidence:** compiler error `CS1628` in `Geometry/Rdr2AnimationDiscoveryProbe.cs`: `requestedHash` (`out` parameter) was captured inside a LINQ/lambda expression.  
**What this proves:** the new animation-source resolver did not compile; it did not invalidate the already-proven geometry/RDR-FULL work.  
**Failure reason / uncertainty:** C# language rule preventing capture of an `out` parameter inside the lambda.  
**Unaffected proven work:** MetaPed assembly, 311-bone RDR-FULL skeleton, 9,052-vertex drawable path, and previous geometry validation.  
**Next action:** copy the requested hash to a local variable before the lambda and rebuild.

---

## Historical checkpoint — v0.6.5-alpha

**Checkpoint / version:** `v0.6.5-alpha`  
**Area:** compile fix + animation discovery  
**Action:** Fix the v0.6.4 `CS1628` issue, rebuild, and rerun the real deer preflight.  
**Result:** **SUCCESS / PREFLIGHT VERIFIED FOR THIS CHECKPOINT**  
**Evidence:** local CodeX build progressed beyond the previous compiler blocker; RDR-FULL candidate remained 311 bones / 9,052 vertices; real RSC8 decoder samples remained finite.  
**What this proves:** the compiler fix worked and the decoder path still operates on real animation data.  
**Failure reason / uncertainty:** locomotion source correctness remained unresolved because fallback ranking could select synchronized cougar/deer interaction choreography instead of general deer locomotion.  
**Unaffected proven work:** complete RDR-FULL geometry/skeleton path.  
**Next action:** separate motion classification from decode/source resolution and implement locomotion-focused discovery in `v0.6.6-alpha`.

---

## 2026-09-17 — v0.6.6-alpha real deer preflight

**Checkpoint / version:** `v0.6.6-alpha`  
**Area:** locomotion discovery / target motion classification  
**Action:** Run the new Engine against the owner's real RDR2/GTA V installs using the Golden Deer preflight.  
**Result:** **PARTIAL SUCCESS**  
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; 311-bone RDR-FULL path remained healthy; locomotion scan ranked 160 YCDs, loaded 62, built 60 detailed graphs, and reported 0 scan errors. Genuine deer YCDs such as `creatures_mammal@deer@agitated@walk@one_step@back/forward` reached the top YCD score of 830.  
**What this proves:** v0.6.6 compiles/runs sufficiently for the real preflight, broader locomotion discovery works, and true deer movement content is reachable. The geometry/skeleton path did not regress.  
**Failure reason / uncertainty:** final animation ranking selected `pack:/mammal_q3@dog@0_1.anim` from a dog transition dictionary. Generic locomotion text + 46/48 skeleton-tag coverage outweighed target-species identity. Decoder result was 48/48 finite, but it was the wrong animal.  
**Unaffected proven work:** 311->311 RDR-FULL skeleton, 9,052 vertices, semanticCollapse=0, measured top-4 skin loss, YDR serialization, RSC8 animation decode path.  
**Additional evidence:** MetaPed metadata exposed `MovementClipSet=NbzbDDA_0xBB22CDED` and `MotionTaskDataSetName=deer`.  
**Gate status:** `DecoderReady=YES`; v0.6.6 reported `LocomotionCandidateReady=YES` but this is now classified as a false-positive because target species was dog; `ReadyForRsc7Bake=NO`.  
**Next action:** add a hard target-species lock and re-run before authoritative MovementClipSet resolution.

Detailed evidence: `docs/checkpoints/V0.6.6_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.6.7-alpha source checkpoint

**Checkpoint / version:** `v0.6.7-alpha`  
**Area:** target-species locomotion ranking  
**Action:** Add explicit `TargetAnimalMatch` handling so deer/buck/doe identity outranks generic mammal/dog/badger locomotion candidates.  
**Result:** **PENDING VALIDATION**  
**Evidence:** source/build kit created; SHA-256 `fc114be824517bfd588ce744421a428cef32e843340adb83e37626bc0de5cf5e`; snapshot documented in `snapshots/v0.6.7-alpha/README.md`.  
**What this is intended to prove:** the final locomotion candidate for `A_C_Deer_01` must be deer/buck/doe, while non-target animals remain diagnostic only.  
**Failure reason / uncertainty:** not yet compiled or preflight-tested on the owner's local CodeX tree.  
**Unaffected proven work:** all v0.6.6/v0.6.5 geometry and decoder evidence remains valid.  
**Next action:** build `v0.6.7-alpha`, run the same deer preflight, verify `targetMatch=YES`, confirm the selected source is deer/buck/doe, then resolve `MovementClipSet=NbzbDDA_0xBB22CDED` authoritatively before first production RSC7 YCD bake.
