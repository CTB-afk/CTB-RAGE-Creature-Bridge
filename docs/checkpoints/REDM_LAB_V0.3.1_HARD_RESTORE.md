# RedM Lab v0.3.1 — Hard Restore Player hotfix

Date: 2026-09-19

## Trigger

Real runtime regression observed after `Player -> Deer` then `Restore Player`:
- UI reported restore;
- player remained effectively in a Deer-derived runtime state;
- visible character could disappear / remain invisible;
- restore was therefore not complete.

## Cause

The previous restore path only reapplied the original player model and basic visibility/invincibility. That is not sufficient to rebuild a normal human local-player state after an Animal -> Human model transition in RedM.

## v0.3.1 change

`Restore Player` is replaced by **Hard Restore Player**.

The hotfix:
- captures original human model + health/max-health snapshot before Deer conversion;
- reapplies original model and waits for it to stabilize;
- attempts local-player resurrection;
- refreshes ped variation state without intentionally selecting a random outfit;
- resets alpha, visibility, collision, freeze and invincibility;
- reenables damage/ragdoll/non-temporary events;
- restores position / heading and saved health;
- performs a second model pass if RedM overwrites the first;
- reports success only after final model verification.

Ambient Native Observer and the verified v0.2.4 capture/finalize pipeline are preserved.

Status: **source ready / real runtime restore retest pending**.

ZIP SHA-256:
`7022138be5c157cdeabeaa4860b83a4e1f730d82a4aab9750f2cbd8dd9983a51`
