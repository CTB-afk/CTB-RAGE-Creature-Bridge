# Development Workflow

This repository is the project tracking/source hub for CTB RAGE Creature Bridge.

## Branch policy

- `main` = reviewed/stable project checkpoints only.
- `feature/milestone-02-geometry` = current long-running Golden Deer development branch.
- Use additional `wip/...` or `feature/...` branches when a change is large or experimental.
- Keep PRs draft while the current source checkpoint is unverified.

## Every source checkpoint must update

When a new alpha checkpoint is created (for example `v0.6.6-alpha`):

1. Update the source on the development branch.
2. Update `CHANGELOG.md` with what changed.
3. Update `docs/CURRENT_STATUS.md` with verified vs pending state.
4. Update the active GitHub issue/checklist.
5. Update `docs/ROADMAP.md` if the architecture or milestone sequence changes.
6. Preserve measurable quality-loss metrics.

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

## Pull request policy

PR #2 remains a draft tracking the Golden Deer vertical slice.

Do not merge it solely because a source package was produced. Merge only when the branch is in a reproducible state and the current checkpoint has passed the agreed verification gate.

## Current tracking

- Master roadmap: Issue #3
- Active animation/YCD task: Issue #4
- Current verified runtime checkpoint: `v0.6.5-alpha`
- Current source checkpoint: `v0.6.6-alpha` pending validation
