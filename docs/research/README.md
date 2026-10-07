# CTB Research Sections

This directory contains **side research tracks** that support CTB RAGE Creature Bridge without changing the active scientific checkpoint unless explicitly promoted.

## Active side research

- [FXAP / FiveM Asset Protection Security Lab](fxap-security-lab/README.md)

## Rules

- Side research is isolated from the active checkpoint state.
- A side-research result does not change `CURRENT_STATUS.md`, `CURRENT_HANDOFF.md`, checkpoint gates, or production readiness by itself.
- Reference implementations under `Ref/` are cross-checking sources only unless explicitly promoted through the normal reproducibility process.
- Large private samples, customer assets, secrets, keys, and arbitrary generated binaries are not committed by default.
- Reproducible evidence should prefer hashes, structured reports, minimal fixtures, and deterministic test descriptions.
