# Development Workflow

This repository is the project tracking/source hub for CTB RAGE Creature Bridge.

## Branch policy

- `main` = reviewed/stable project checkpoints only.
- `feature/milestone-02-geometry` = current long-running Golden Deer development branch.
- Use additional `wip/...` or `feature/...` branches when a change is large or experimental.
- Keep PRs draft while the current source checkpoint is unverified.

## Mandatory execution logging

Every meaningful project action must be recorded in GitHub so the project history remains reconstructable without relying on chat history.

For every attempt, record:

- date/checkpoint;
- what was changed or tested;
- exact command/build/test when relevant;
- result: **SUCCESS**, **FAILED**, **PARTIAL**, or **PENDING VALIDATION**;
- evidence: compiler output, preflight metrics, generated resource, CodeWalker/runtime result, or attached log reference;
- if successful: what was proven and what the next stage becomes;
- if failed: exact error, likely/root cause when known, what was not affected, and the next corrective action;
- if the cause is not yet proven, state that explicitly instead of guessing.

The chronological execution record lives in `docs/EXECUTION_LOG.md`.

A failed attempt must not be erased just because a later version fixes it. Keep the failure in the log and add the later successful resolution as a new entry. This preserves why architecture or implementation decisions changed.

## Every source checkpoint must update

When a new alpha checkpoint is created (for example `v0.6.6-alpha`):

1. Update the source on the development branch.
2. Add an entry to `docs/EXECUTION_LOG.md` describing what was attempted and its current result.
3. Update `CHANGELOG.md` with what changed.
4. Update `docs/CURRENT_STATUS.md` with verified vs pending state.
5. Update the active GitHub issue/checklist.
6. Update `docs/ROADMAP.md` if the architecture or milestone sequence changes.
7. Preserve measurable quality-loss metrics.
8. If validation fails, record the failure reason before starting the next fix/version.
9. If validation succeeds, record exactly what became verified and identify the next stage.

## Verification states

### Source checkpoint
Code has been written/reviewed but has not yet passed the owner's real local CodeX build/test.

Label in docs: **pending validation**.

### Build verified
The source compiled against the owner's actual CodeX tree and produced the EngineHost.

### Preflight verified
The same build completed the real deer preflight and produced expected diagnostics/candidates.

### Resource verified
Generated RSC7 resources reopen successfully in CodeX/CodeWalker and structural checks pass.

### Runtime verified
The resource/behavior is visually or functionally tested in GTA V/FiveM as appropriate.

Do not skip these states or describe a source-only change as runtime success.

## Golden Deer regression data

Important metrics that should remain visible in status reports:

- logical ped / resolved MetaPed chain
- composite skeleton bone count
- models / meshes / vertices / indices
- explicit asset/YDD resolution counts
- skin influence counts
- collapsed/dropped/unresolved influences
- omitted normalized weight
- max local palette
- animation source resolution kind
- animation skeleton coverage / missing tags
- decoder probe result
- generated resource size and reopen result

## Commit guidance

Prefer commits that describe the engineering result, for example:

- `anim: add locomotion YCD discovery`
- `anim: resolve MovementClipSet metadata`
- `rsc7: bake first deer locomotion YCD`
- `materials: add RDR fur shader translation`
- `physics: add deer fragment/ragdoll prototype`

For failed validation attempts, documentation commits may use messages such as:

- `log: record v0.6.7 build failure`
- `log: record YCD reopen failure and cause`
- `docs: mark locomotion source unresolved`

## Pull request policy

PR #2 remains a draft tracking the Golden Deer vertical slice.

Do not merge it solely because a source package was produced. Merge only when the branch is in a reproducible state and the current checkpoint has passed the agreed verification gate.

## Current tracking

Live checkpoint state is **not duplicated here**.

Always read:

1. `AGENT.MD`
2. `docs/CURRENT_HANDOFF.md`
3. `docs/CURRENT_STATUS.md`

Current project tracking:

- Master roadmap: Issue #3
- Golden Deer research PR: PR #2
- Execution history: `docs/EXECUTION_LOG.md`
- Detailed checkpoint evidence: `docs/checkpoints/`

Do not add version-specific “current checkpoint” values to this workflow file. Those belong in `CURRENT_HANDOFF.md` and `CURRENT_STATUS.md`.
