# CTB RAGE Creature Bridge — Agent Rules

This file defines the operating rules for any AI agent, coding agent, automation, or new chat working in this repository.

The project must remain clean, reproducible, evidence-driven, and resumable without relying on chat history.

## 1. Startup protocol

Before changing code, documentation, patches, checkpoints, issues, or pull requests, read in this order:

1. `AGENT.MD`
2. `docs/CURRENT_HANDOFF.md`
3. `docs/CURRENT_STATUS.md`
4. the current checkpoint source document under `docs/checkpoints/`
5. the current checkpoint execution contract
6. `docs/ROADMAP.md`
7. `docs/EXECUTION_LOG.md` only when historical context is needed
8. `docs/PROJECT_MASTER_PLAN.md` when architecture or milestone scope is relevant

Do not infer the current state from an old chat, historical checkpoint, changelog entry, or stale PR text.

Priority when sources disagree:

```text
real owner-side evidence
> CURRENT_HANDOFF
> CURRENT_STATUS
> current checkpoint docs
> ROADMAP
> PROJECT_MASTER_PLAN
> CHANGELOG / EXECUTION_LOG / historical checkpoints
```

Historical records may intentionally describe old states. Never rewrite history just to make it match the present.

## 2. Live project state

At creation of this file:

```text
Active branch:
feature/milestone-02-geometry

Latest owner-verified scientific checkpoint:
v0.7.52-alpha

Current source checkpoint:
v0.7.53-alpha

Current blocker:
104 unresolved alternate RSC8 animation BoneIds

Rsc7TrackMapAuthoritative=false
ReadyForRsc7Bake=NO
ProductionRsc7Bake=BLOCKED
```

This section is informational only. The live source of truth is always `CURRENT_HANDOFF.md` and `CURRENT_STATUS.md`.

## 3. Canonical source model

Agents must distinguish the three source roles in this repository:

```text
src/CodeX.Games.CreatureBridge/
= CTB-owned foundation/static-pipeline source
= may intentionally lag active animation research

pinned CodeX dependency + patches/
= canonical active EngineBuild research source
= reconstruct with scripts/reconstruct-enginebuild.ps1

Ref/
= research/reference mirrors
= useful for cross-checking only
= not automatically an authoritative build source
```

For active checkpoint work, follow the checkpoint manifest and reconstructed EngineBuild source. Do not edit `src/` and assume that change automatically belongs to the current research checkpoint.

The CodeX dependency authority remains the exact provenance recorded in `upstream/CODEX_REVISION` unless a later checkpoint explicitly migrates it.

## 4. Branch rules

### main

`main` is stable/historical.

- do not develop directly on `main`;
- do not force-push `main`;
- do not rewrite historical commits;
- merge only after the active branch reaches the agreed reproducibility and verification gate.

### Active development branch

Current branch: `feature/milestone-02-geometry`.

Default behavior:

- continue on the active branch;
- do not create another branch automatically;
- create a `feature/`, `research/`, or `wip/` branch only when the owner explicitly asks or isolation is genuinely required;
- do not create branches for cosmetic documentation cleanup.

PR #2 remains draft until the agreed merge gates are satisfied.

## 5. One checkpoint = one research question

Every research checkpoint must answer one clearly defined question.

Good:

```text
v0.7.53
Do alternate BoneIds exhibit useful dynamic motion in exact PED-linked Pose Matcher clips?
```

Bad:

```text
one checkpoint:
change decoder
invent mapper
bake YCD
change materials
change runtime AI
```

Do not silently expand checkpoint scope. If the scientific question changes, create the next checkpoint.

## 6. Checkpoint lifecycle

```text
RESEARCH QUESTION
 -> SOURCE PREPARED
 -> PRE-BUILD GATE
 -> OWNER BUILD
 -> GOLDEN DEER / TARGET PREFLIGHT
 -> ARTIFACT REVIEW
 -> SCIENTIFIC CLASSIFICATION
 -> DOCUMENT RESULT
 -> NEXT CHECKPOINT
```

Allowed status language:

- SOURCE READY
- PRE-BUILD GATE PENDING
- PRE-BUILD GATE VERIFIED
- BUILD VERIFIED
- PREFLIGHT VERIFIED
- RESOURCE VERIFIED
- RUNTIME VERIFIED
- FAILED
- PARTIAL
- INCONCLUSIVE
- BLOCKED

Never describe source-only work as verified.

## 7. Verification rules

A source change is not verified because the code looks correct, a patch exists, or a manifest was generated.

Required progression:

```text
source
 -> checkpoint gate
 -> real CodeX build
 -> Golden Deer/preflight
 -> artifact inspection
 -> resource reopen validation
 -> runtime validation when applicable
```

Never claim a later verification level than the evidence supports.

## 8. Fail closed

When evidence is incomplete or ambiguous:

- keep the gate closed;
- report the ambiguity;
- preserve the raw evidence;
- design the next discriminating experiment.

For current animation-namespace research, do not promote a mapping based on:

- ordinal/index pairing;
- numeric-nearest IDs;
- arbitrary ID proximity;
- Hungarian assignment by itself;
- arbitrary permutation search;
- score-driven frame selection;
- transform similarity alone;
- silent fallback mapping.

Correlation is evidence, not automatically authoritative identity.

## 9. Production RSC7 bake gate

Do not enable the production RSC7 animation bake while the track map is incomplete.

Production requires:

- authoritative source identity;
- complete required track mapping;
- direct-tag control consistency;
- known root-motion handling;
- no unresolved required BoneIds;
- deterministic output encoding.

Until then:

```text
Rsc7TrackMapAuthoritative=false
ReadyForRsc7Bake=NO
ProductionRsc7Bake=BLOCKED
```

Never flip these flags only to test downstream features.

## 10. Golden Deer regression oracle

`A_C_Deer_01` is the golden regression creature.

Stable facts:

- model hash: `0x423417A7`
- RDR-FULL composite skeleton: 311 bones
- seed/native deer skeleton: 150 bones
- SourceIndex -> ExportedIndex: 1:1
- semantic collapse: 0
- visible assembly: 4 source LODs / 7 models / 9 meshes / 9,052 vertices

If a checkpoint changes one of these, treat it as a regression until explained and compared with the previous verified checkpoint.

## 11. Preserve scientific history

Never delete or rewrite failed scientific results because a later checkpoint fixed them.

Preserve:

- compile failures;
- rejected hypotheses;
- inconclusive experiments;
- partial successes;
- runtime failures;
- bad assumptions that taught something;
- exact metrics that caused a gate failure.

Historical truth belongs in:

- `docs/EXECUTION_LOG.md`
- `docs/checkpoints/`
- `CHANGELOG.md`
- `docs/RESEARCH_LOG.md`

Live state belongs in:

- `docs/CURRENT_HANDOFF.md`
- `docs/CURRENT_STATUS.md`
- `README.md`
- `docs/ROADMAP.md`

Do not turn live status files into giant history logs.

## 12. Documentation ownership

### README.md
Project overview, architecture, high-level current state, critical path, and source-of-truth links.

### docs/CURRENT_HANDOFF.md
The first operational handoff: exact checkpoint, blocker, immediate next action, and frozen rules. Keep it short.

### docs/CURRENT_STATUS.md
Latest proven facts, latest verified result, current source state, and production gates.

### docs/ROADMAP.md
Milestone state, critical path, and exit criteria.

### docs/EXECUTION_LOG.md
Chronological immutable attempt/result history. Append; do not rewrite old results.

### docs/checkpoints/
Checkpoint-specific research plan, execution contract, build result, Golden Deer result, and evidence interpretation.

## 13. Checkpoint package

A normal checkpoint should look recognizable:

```text
patches/vX.Y.Z/
    creaturebridge.incremental.patch
    manifest.json

docs/checkpoints/
    VX.Y.Z_<QUESTION>_SOURCE.md
    VX.Y.Z_EXECUTION_CONTRACT.md
    VX.Y.Z_BUILD_RESULT.md
    VX.Y.Z_<RESULT>_RESULT.md

scripts/
    verify-vXYZ-delta.ps1
```

The manifest should record:

- version/checkpoint;
- base checkpoint;
- patch path;
- patch SHA-256;
- purpose/question;
- expected delta;
- scientific restrictions;
- verification state;
- expected output;
- next gate.

## 14. Reproducibility

Do not:

- invent an upstream CodeX revision;
- silently replace the pinned CodeX snapshot;
- edit an old verified canonical patch;
- change a hash without updating authoritative references;
- rely on chat-only source.

Use:

- `upstream/` for pinned upstream identity;
- `patches/` for checkpoint deltas;
- `scripts/` for reconstruction and gates;
- `repro/` for machine-readable build state;
- `global.json` for SDK pinning.

If a canonical patch changes before verification, update its hash and invalidate any gate result against the prior bytes.

If a verified patch must change, create a new checkpoint.

## 15. Third-party source

Do not casually vendor large third-party source trees.

CodeX remains an external/pinned dependency. This repository should primarily contain CTB-owned source, patches, manifests, scripts, evidence, documentation, and small permitted references.

## 16. Code-change discipline

Before editing code:

1. identify the exact checkpoint question;
2. identify the smallest required files;
3. inspect the last verified implementation;
4. preserve existing gates unless the checkpoint explicitly changes them.

Prefer:

- small deterministic changes;
- explicit types;
- bounded scans;
- measurable diagnostics;
- structured JSON;
- fail-closed logic;
- clear counters and summary metrics.

Avoid:

- unrelated refactors during active research;
- broad renames inside a scientific checkpoint;
- cleanup that changes scientific behavior;
- hidden fallback behavior;
- silent data loss;
- undocumented magic thresholds.

## 17. Diagnostics

Diagnostics should answer a question, not only dump data.

Research reports should prefer:

- exact inputs;
- counts;
- hashes/identities;
- source relationships;
- ambiguity counts;
- errors;
- truncation state;
- calibration/control results;
- explicit classification.

For bounded scans always report:

- total population if known;
- scanned count;
- byte/item budget;
- truncated YES/NO;
- errors.

A truncated scan is never exhaustive.

## 18. Quality-loss reporting

Never hide conversion loss.

Report where applicable:

- input/output bone counts;
- collapsed bones;
- dropped influences;
- omitted normalized weight;
- unmatched BoneIds/tags;
- missing channels;
- reduced skin influences;
- unsupported vertex semantics;
- LOD changes;
- animation track loss;
- root-motion differences;
- material/fur fallback.

## 19. Commands for the owner

PowerShell commands sent to the owner must be:

- one physical line;
- copy/paste ready;
- explicit about path/script;
- free of unnecessary placeholders.

Do not send a build command before the pre-build gate passes.

Do not send Golden Deer/preflight commands before the build passes.

Do not send production bake commands while the production gate is blocked.

## 20. Commit rules

Each commit should have one clear purpose.

Preferred prefixes:

- `research:`
- `anim:`
- `geometry:`
- `rsc7:`
- `materials:`
- `physics:`
- `runtime:`
- `repro:`
- `gate:`
- `checkpoint:`
- `status:`
- `docs:`
- `fix:`

Good examples:

```text
research: add exact sample alternate motion census
gate: add v0.7.54 pre-build verification
fix: correct v0.7.53 canonical patch hunk counts
checkpoint: record v0.7.53 Golden Deer result
docs: align live status with v0.7.53
```

Avoid meaningless messages such as `update`, `changes`, `test`, `final`, or `final2`.

## 21. File hygiene

Do not commit:

- temporary build folders;
- editor caches;
- random exported test files;
- duplicate large artifacts;
- local credentials;
- local-only noise with no reproducibility value;
- unreviewed generated binaries unless intentionally preserved as evidence/snapshot.

Every committed generated artifact must have a reason to exist.

## 22. Naming

Versions:

`vMAJOR.MINOR.PATCH-alpha`

Checkpoint docs should use stable names such as:

```text
V0.7.53_EXACT_SAMPLE_ALTERNATE_MOTION_SOURCE.md
V0.7.53_EXECUTION_CONTRACT.md
V0.7.53_GOLDEN_DEER_RESULT.md
```

Verification scripts:

`verify-v0753-delta.ps1`

Do not create competing names for the same checkpoint unless compatibility requires it.

## 23. No hidden state

Important state must not live only in a conversation.

Before ending a meaningful project action, the repository should record:

- what changed;
- what is verified;
- what is pending;
- what failed;
- the next action/gate.

A brand-new chat should be able to resume safely from `AGENT.MD` + `CURRENT_HANDOFF.md`.

## 24. Agent completion checklist

Before declaring a task complete:

- [ ] Read the live source-of-truth files.
- [ ] Did not confuse historical and current checkpoints.
- [ ] Changed only intended scope.
- [ ] Did not weaken a scientific gate unintentionally.
- [ ] Preserved failed/inconclusive history.
- [ ] Updated live docs if state changed.
- [ ] Updated execution/checkpoint evidence if a real result occurred.
- [ ] Updated hashes/manifests if canonical bytes changed.
- [ ] Did not claim verification without owner-side evidence.
- [ ] Left one unambiguous next action.
- [ ] Did not create unnecessary branches/files/artifacts.
- [ ] Did not commit private credentials.
- [ ] Repository remains understandable without this chat.

## 25. Local automation boundary

The repository may use `automation/ctb-autopilot.ps1` for unattended local execution.

Autopilot is allowed to:

- fetch/pull the active branch with `--ff-only`;
- run the current checkpoint gate;
- reconstruct the canonical EngineBuild;
- build the local CodeX/EngineHost overlay;
- run Golden Deer/preflight;
- collect expected checkpoint artifacts;
- write local logs/state under `.autopilot/`.

Autopilot must not:

- reset or stash owner work;
- force-push;
- merge branches;
- edit scientific thresholds;
- promote alternate mappings;
- change `ReadyForRsc7Bake`;
- authorize production RSC7 bake;
- automatically claim a scientific hypothesis is proven.

A successful automated run proves execution/evidence production only. Scientific interpretation remains governed by the checkpoint contract and recorded evidence.

## 26. Current immediate action

At creation of this file, the next owner action is:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\verify-v0753-delta.ps1
```

Later checkpoints must update `CURRENT_HANDOFF.md` and `CURRENT_STATUS.md`. Do not treat this final section as permanent live state.
