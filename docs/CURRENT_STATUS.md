# Current Status

Last updated: 2026-09-17

For the full program-level plan and quality gates, see [`PROJECT_MASTER_PLAN.md`](PROJECT_MASTER_PLAN.md). For chronological history, see [`RESEARCH_LOG.md`](RESEARCH_LOG.md). For exact pass/fail attempts, see [`EXECUTION_LOG.md`](EXECUTION_LOG.md).

## Source-of-truth rule

A feature is marked **verified** only when it has been tested against the owner's real local CodeX tree / RDR2 / GTA V environment. Source-only changes stay **pending validation**.

Verification levels:

- **source checkpoint** — code exists, not yet validated locally;
- **build verified** — local CodeX compile succeeds;
- **preflight verified** — real test runs against the installed RDR2/GTA V data;
- **resource verified** — output reopens in CodeX/CodeWalker;
- **runtime verified** — output works in GTA V/FiveM.

## Current checkpoint summary

- Latest real preflight run: **v0.6.6-alpha**
- v0.6.6 overall result: **PARTIAL SUCCESS**
- Current source checkpoint: **v0.6.7-alpha — pending validation**
- Active area: **target-species deer locomotion selection, then authoritative MovementClipSet resolution**

## Golden Deer — proven geometry/skeleton state

- logical ped: `A_C_Deer_01`
- MetaPed type: `MPT_ANIMAL`
- outfits: 6
- runtime composite skeleton: 311 bones
- source LODs: 4
- models: 7
- meshes: 9
- vertices: 9,052
- explicit drawable assets: 83
- resolved YDD owners: 83
- texture references: 249
- cloth references: 0

### RDR-FULL preferred path

- source bones: 311
- exported bones: 311
- source index -> exported index: 1:1
- semantic skeleton collapse: 0
- generated RDR-FULL YDR succeeds
- skeleton manifest preserves original/exported identity

### GTAV1 top-4 influence constraint

- vertices with >4 source influences: 2,127 / 9,052
- total omitted normalized source weight: 146.215691
- average omitted weight per vertex: ~0.016153
- maximum local per-vertex loss: ~0.325490
- max local palette: 77

This remains a measured quality constraint and must be visually validated under animation.

## v0.6.6-alpha real preflight result

The owner ran the v0.6.6 Engine on the real local game installs. The run ended with:

`WEIGHT PREFLIGHT SUCCESS`

### What succeeded

- MetaPed assembly still produced the 311-bone / 9,052-vertex deer.
- RDR-FULL candidate generation remained successful.
- Locomotion discovery scanned 160 YCD candidates.
- 62 YCDs loaded.
- 60 detailed locomotion graphs were inspected.
- scan errors: 0.
- genuine deer movement sources were found.

Top target-species YCDs included:

- `creatures_mammal@deer@agitated@walk@one_step@back.ycd`
- `creatures_mammal@deer@agitated@walk@one_step@forward.ycd`
- tired back/forward variants

These reached a YCD score of 830.

### New authoritative metadata evidence

The MetaPed run exposed:

- `ClipDictionaryName = xkRBgQA_0x322DBB3B`
- `MovementClipSet = NbzbDDA_0xBB22CDED`
- `MotionTaskDataSetName = deer`
- `GestureSettingsName = deer`
- `AdditiveDamageClipSet = creatures@deer@dam_ad`
- `FullBodyDamageClipSet = raElwPA_0x476483DA`

`MovementClipSet` is now the key exact-reference research target after species selection is corrected.

## v0.6.6 classification bug

The final selected animation was incorrectly:

`pack:/mammal_q3@dog@0_1.anim`

from:

`creatures_mammal@dog_pers@searching@transition@trot_to_walk.ycd`

Metrics:

- score: 514
- unique bone IDs: 48
- matched deer skeleton tags: 46
- missing: 2
- skeleton coverage: ~0.9583
- decode samples: 48 / 48 finite

This proves the RSC8 decoder still works, but **does not prove the selected motion belongs to the deer**.

Root cause: v0.6.6 weighted generic locomotion text + skeleton coverage strongly enough that a dog clip could outrank deer content. `mammal/q3/q5` was accepted as an animal signal without requiring target-species identity.

Observed gates:

- `DecoderReady = true`
- v0.6.6 `LocomotionCandidateReady = true` — now classified as a false positive
- `ReadyForRsc7Bake = false` — correctly blocked

Detailed evidence: [`checkpoints/V0.6.6_PREFLIGHT_RESULT.md`](checkpoints/V0.6.6_PREFLIGHT_RESULT.md).

## Current source checkpoint — v0.6.7-alpha

Status: **pending local compile + preflight validation**

Changes:

- explicit `TargetAnimalMatch` for animation candidates;
- strong deer/buck/doe species preference;
- target-species YCDs prioritized before generic mammal/dog/badger sources;
- final locomotion selection hard-gated on target species;
- `LocomotionCandidateReady` hard-gated on target species;
- dog/badger/generic clips remain diagnostic only;
- production RSC7 bake remains blocked until authoritative locomotion metadata is proven.

Build kit:

`CTB-CreatureBridge-EngineBuild-v0.6.7-alpha.zip`

SHA-256:

`fc114be824517bfd588ce744421a428cef32e843340adb83e37626bc0de5cf5e`

## Immediate next test

1. Build `v0.6.7-alpha` against `F:\Project_and_myfile\app\CodeX-main`.
2. Run the same `CTB-Weight-Preflight-v0.4.2` test.
3. Confirm top YCD output shows `target=YES` for deer sources.
4. Confirm selected animation is deer/buck/doe, not dog/badger.
5. Confirm `targetMatch=YES` in the final summary.
6. Confirm the selected deer animation decodes with finite samples.
7. Keep `ReadyForRsc7Bake=NO` until `MovementClipSet=NbzbDDA_0xBB22CDED` is resolved authoritatively.

## Next major gate

After v0.6.7 proves correct target-species selection:

`MovementClipSet exact resolution`
→ true deer locomotion source relationship
→ first RDR2 AnimationIR / RSC7 YCD bake
→ reopen/inspect YCD
→ apply to 311-bone RDR-FULL deer
→ visually validate deformation/root motion

Only after that do we expand to idle/walk/trot/run/sprint, then materials/fur, physics/ragdoll, BehaviorIR, hunting/skinning, horse interactions and FiveM networking.
