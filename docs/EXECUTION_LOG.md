# CTB RAGE Creature Bridge — Execution Log

This is the chronological engineering record for meaningful project actions, including both successful and failed attempts.

**Rule:** never delete a failed entry after it is fixed. Add the later resolution as a new entry so future work can see what failed, why, what changed, and what the next stage became.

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
**Action:** Added mandatory GitHub execution logging and created this chronological log.  
**Result:** **SUCCESS**  
**Evidence:** repository documentation on `feature/milestone-02-geometry`.  
**What this proves:** every meaningful success, failure, uncertainty and next action must be written to GitHub.  
**Failure reason / uncertainty:** none.  
**Unaffected proven work:** all prior technical checkpoints.  
**Next action:** continue version-by-version with real local validation.

---

## Historical checkpoint — v0.6.4-alpha compile attempt

**Checkpoint / version:** `v0.6.4-alpha`  
**Area:** animation source/hash resolution  
**Action:** Build after adding authoritative hash/fallback handling.  
**Result:** **FAILED**  
**Evidence:** compiler error `CS1628` in `Geometry/Rdr2AnimationDiscoveryProbe.cs`: `requestedHash` (`out` parameter) was captured inside a LINQ/lambda expression.  
**What this proves:** the new animation resolver did not compile; proven geometry/RDR-FULL work was not invalidated.  
**Failure reason / uncertainty:** C# language rule preventing capture of an `out` parameter inside the lambda.  
**Unaffected proven work:** MetaPed assembly, 311-bone RDR-FULL skeleton, 9,052-vertex drawable path.  
**Next action:** copy the requested hash to a local variable before the lambda and rebuild.

---

## Historical checkpoint — v0.6.5-alpha

**Checkpoint / version:** `v0.6.5-alpha`  
**Area:** compile fix + animation discovery  
**Action:** Fix the v0.6.4 `CS1628` issue and rerun the real deer preflight.  
**Result:** **SUCCESS / PREFLIGHT VERIFIED**  
**Evidence:** local build passed the compiler blocker; RDR-FULL remained 311 bones / 9,052 vertices; real RSC8 decoder samples remained finite.  
**What this proves:** the compiler fix worked and the decoder operates on real animation data.  
**Failure reason / uncertainty:** fallback ranking could still choose synchronized cougar/deer interaction choreography rather than general locomotion.  
**Unaffected proven work:** complete RDR-FULL geometry/skeleton path.  
**Next action:** separate motion classification from decode/source resolution.

---

## 2026-09-17 — v0.6.6-alpha real deer preflight

**Checkpoint / version:** `v0.6.6-alpha`  
**Area:** locomotion discovery / target motion classification  
**Action:** Run broader multi-YCD creature/mammal locomotion discovery against the real local installs.  
**Result:** **PARTIAL SUCCESS**  
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; 311-bone RDR-FULL path remained healthy; 160 YCDs ranked, 62 loaded, 60 detailed graphs, 0 scan errors; genuine deer YCDs reached top YCD score 830.  
**What this proves:** broader discovery works and true deer movement content is reachable.  
**Failure reason / uncertainty:** final animation ranking incorrectly selected `pack:/mammal_q3@dog@0_1.anim`; generic locomotion + high skeleton coverage outweighed species identity. Decoder was 48/48 finite but on the wrong animal.  
**Unaffected proven work:** 311->311 RDR-FULL skeleton, 9,052 vertices, measured top-4 loss, YDR serialization, RSC8 decode path.  
**Additional evidence:** `MovementClipSet=NbzbDDA_0xBB22CDED`; `MotionTaskDataSetName=deer`.  
**Gate status:** `DecoderReady=YES`; locomotion candidate was a false-positive; `ReadyForRsc7Bake=NO`.  
**Next action:** add a hard target-species lock.

Detailed evidence: `docs/checkpoints/V0.6.6_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.6.7-alpha real deer preflight

**Checkpoint / version:** `v0.6.7-alpha`  
**Area:** target-species locomotion ranking  
**Action:** Validate the target-species lock.  
**Result:** **SUCCESS FOR SPECIES/DECODER GATE; RSC7 BAKE STILL BLOCKED**  
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; selected `pack:/mammal_q5@deer@0_1.anim` from `amb_creature_mammal@world_deer_tree_rub@walk_exit.ycd`; `TargetAnimalMatch=YES`; 43 unique bone IDs, 41 matched, 2 missing; coverage ~0.95349; decode 48/48 finite.  
**What this proves:** the v0.6.6 wrong-animal bug is fixed and deer-specific animation selection works.  
**Failure reason / uncertainty:** selected deer source is still heuristic; `MovementClipSet=0xBB22CDED` has not been resolved authoritatively.  
**Unaffected proven work:** all RDR-FULL geometry/skeleton and decoder evidence.  
**Gate status:** `DecoderReady=YES`; `LocomotionCandidateReady=YES`; `TargetAnimalMatch=YES`; `ReadyForRsc7Bake=NO`.  
**Next action:** resolve the MovementClipSet relationship.

Detailed evidence: `docs/checkpoints/V0.6.7_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.6.8-alpha real deer preflight

**Checkpoint / version:** `v0.6.8-alpha`  
**Area:** authoritative MovementClipSet resolution  
**Action:** Parse and probe `MovementClipSet=NbzbDDA_0xBB22CDED` against exact archive hashes, stream entries, deer YCD internals and bounded `EnabledDataFiles` object-graph hints.  
**Result:** **PARTIAL SUCCESS / HYPOTHESIS REJECTED**  
**Evidence:** preflight completed with `WEIGHT PREFLIGHT SUCCESS`; hash parsed as `0xBB22CDED`; probe result was `direct=0, ycd=0, dataFileHints=0, authoritativeYcd=NO, errors=0`; selected deer animation remained `pack:/mammal_q5@deer@0_1.anim`; decode remained 48/48 finite; `ReadyForRsc7Bake=NO`.  
**What this proves:** the MovementClipSet value is valid and parseable, but it is not directly exposed as a physical RPF file hash, generic stream entry, already-ranked deer YCD internal hash, or bounded hash member in the current `EnabledDataFiles` registration graph.  
**Failure reason / uncertainty:** the simple direct-hash model was wrong. Strong current hypothesis: `MovementClipSet` is an ID/name inside a clip-set/motion metadata table rather than a physical YCD/file identifier.  
**Unaffected proven work:** 311->311 RDR-FULL skeleton, 9,052 vertices, target-species lock, real RSC8 decoder.  
**Gate status:** `MovementClipSetHashParsed=YES`; `MovementClipSetAuthoritativeYcd=NO`; `ReadyForRsc7Bake=NO`.  
**Next action:** inspect actual CodeX/RDR2 movement metadata families and parser types rather than guessing another hash relation.

Detailed evidence: `docs/checkpoints/V0.6.8_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.6.9-alpha source checkpoint

**Checkpoint / version:** `v0.6.9-alpha`  
**Area:** CodeX movement metadata / clip-set introspection  
**Action:** Add diagnostics for clip/motion/move/anim/task `EnabledDataFiles` families, their registered entries, CodeX RDR2 parser CLR types, and Rpf8FileManager loading/extraction methods.  
**Result:** **PENDING VALIDATION**  
**Evidence:** build kit created; SHA-256 `3c6b26037fded4bcf591b2950b4f063ca976261cd5bad6f08874563caaa3fd82`; snapshot documented in `snapshots/v0.6.9-alpha/README.md`.  
**What this is intended to prove:** which exact metadata resource/container/parser owns `MovementClipSet` / `MotionTaskDataSetName=deer`, so the next resolver can load the correct table instead of guessing a physical hash.  
**Failure reason / uncertainty:** source checkpoint only at this point.  
**Unaffected proven work:** all v0.6.8/v0.6.7 RDR-FULL, species-selection and decoder evidence.  
**Next action:** build v0.6.9 and run the same real deer preflight.

---

## 2026-09-17 — v0.6.9-alpha real deer preflight

**Checkpoint / version:** `v0.6.9-alpha`  
**Area:** CodeX movement metadata / clip-set container discovery  
**Action:** Run v0.6.9 introspection against the owner's real local CodeX / RDR2 / GTA V environment.  
**Result:** **SUCCESS FOR METADATA-CONTAINER DISCOVERY; RSC7 BAKE STILL BLOCKED**  
**Evidence:** `WEIGHT PREFLIGHT SUCCESS`; `enabledTypes=256`, `interestingTypes=12`; exact registered resources surfaced: `CLIP_SETS_FILE -> update_4.rpf\x64\data\anim\clip_sets\clip_sets.ymt`, `MOTION_SETS_FILE -> update_4.rpf\x64\data\anim\motion_sets\motion_sets.ymt`, `MOTION_TASK_DATA_FILE -> update_1.rpf\common\data\motiontaskdata.meta`, and `TASK_LOCO_FILE -> update_4.rpf\x64\data\loco\collections\archetypes\animal.ymt`. `MotionTaskDataSetName=deer` hashed to `0x31E50E10`.  
**What this proves:** the movement system is represented by concrete registered metadata resources; the next resolver should inspect decoded metadata content instead of guessing another direct hash-to-YCD relation. CodeX exposes `GetFileData`, `GetFileUTF8Text`, `GetFileXml` and generic `LoadMetaNode<T>` for this work.  
**Failure reason / uncertainty:** no dedicated movement/clip-set parser CLR type was discovered by name (`MovementMetadataParserTypes=[]`), and the authoritative `MovementClipSet/MotionTaskDataSet -> selected deer YCD` edge is still not proven.  
**Unaffected proven work:** RDR-FULL remains 311 bones / 9,052 vertices; selected animation remains `pack:/mammal_q5@deer@0_1.anim`; target species remains correct; decoder remains 48/48 finite.  
**Gate status:** `targetMatch=YES`; `decodeProbe=YES`; `LocomotionCandidateReady=YES`; `ReadyForRsc7Bake=NO`.  
**Next action:** load and inspect decoded XML/meta contents of the effective `clip_sets.ymt`, `motion_sets.ymt`, `motiontaskdata.meta` and `animal.ymt` resources and reconstruct the authoritative movement relationship.

Detailed evidence: `docs/checkpoints/V0.6.9_PREFLIGHT_RESULT.md`.

---

## 2026-09-17 — v0.7.0-alpha source checkpoint

**Checkpoint / version:** `v0.7.0-alpha`  
**Area:** decoded movement metadata content graph  
**Action:** Add a bounded CodeX metadata-content probe using `GetFileXml` with `GetFileUTF8Text` fallback. Search the effective movement resources for the exact MovementClipSet forms, `MotionTaskDataSetName=deer` / `0x31E50E10`, deer/animal context and discovered target deer YCD names, while recording XML node/parent context.  
**Result:** **PENDING VALIDATION**  
**Evidence:** build kit created; SHA-256 `90d4119b0ec64afe162a7c88364a7a9b9aa228d65feb0437d22e34208cb8b31b`; snapshot documented in `snapshots/v0.7.0-alpha/README.md`.  
**What this is intended to prove:** whether the registered metadata content exposes a deterministic graph from the ped's movement identifiers to the real deer locomotion dictionaries/YCDs.  
**Failure reason / uncertainty:** not yet compiled or run against the owner's local CodeX tree; XML/meta schemas may require another decoding step if CodeX materialization does not expose the relevant nodes directly.  
**Unaffected proven work:** all v0.6.9 and earlier RDR-FULL, species-selection and decoder evidence remains valid. Production RSC7 bake remains intentionally blocked.  
**Next action:** build v0.7.0, run the same Golden Deer preflight, and inspect `movement-xml`, `movement-xml-hit`, `movement-xml-error`, `Movement metadata content result`, and final summary diagnostics.
