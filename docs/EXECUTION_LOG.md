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

## Historical checkpoint — v0.6.5-alpha

**Checkpoint / version:** `v0.6.5-alpha`  
**Area:** compile fix + animation discovery  
**Action:** Fix the v0.6.4 `CS1628` issue, rebuild, and rerun the real deer preflight.  
**Result:** **SUCCESS / PRELIGHT VERIFIED FOR THIS CHECKPOINT**  
**Evidence:** local CodeX build progressed beyond the previous compiler blocker; RDR-FULL candidate remained 311 bones / 9,052 vertices; real RSC8 decoder samples remained finite.  
**What this proves:** the compiler fix worked and the decoder path still operates on real animation data.  
**Failure reason / uncertainty:** locomotion source correctness remained unresolved because fallback ranking could select synchronized cougar/deer interaction choreography instead of general deer locomotion.  
**Unaffected proven work:** complete RDR-FULL geometry/skeleton path.  
**Next action:** separate motion classification from decode/source resolution and implement locomotion-focused discovery in `v0.6.6-alpha`.

## Current checkpoint — v0.6.6-alpha

**Checkpoint / version:** `v0.6.6-alpha`  
**Area:** true deer locomotion discovery  
**Action:** Add bounded multi-YCD creature/mammal discovery, deer/buck/doe aliases, locomotion scoring, interaction rejection, skeleton-coverage scoring, root-only penalties, and separate readiness gates.  
**Result:** **PENDING VALIDATION**  
**Evidence:** source/build kit and documentation checkpoint exist; no owner-side compile/preflight result has been recorded yet.  
**What this proves:** implementation exists as a source checkpoint only.  
**Failure reason / uncertainty:** build/runtime outcome is not yet known.  
**Unaffected proven work:** `v0.6.5-alpha` remains the latest verified runtime/preflight checkpoint.  
**Next action:** build `v0.6.6-alpha` with `F:\Project_and_myfile\app\CodeX-main`, run the deer preflight, and append the exact SUCCESS or FAILED result here.
