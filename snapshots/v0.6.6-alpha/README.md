# v0.6.6-alpha source checkpoint

This folder records the current working checkpoint that follows the verified `v0.6.5-alpha` runtime build.

Status: **pending local CodeX compile + deer preflight validation**.

## What changed in v0.6.6

The working source changes are concentrated in:

- `CTB-CreatureBridge.EngineHost/Program.cs`
- `CodeX.Games.CreatureBridge/Geometry/Rdr2AnimationDiscoveryProbe.cs`
- `CodeX.Games.CreatureBridge/Geometry/Rdr2MetaPedAssemblyResolver.cs`
- build/version notes

Main behavior changes:

- `ClipDictionaryName` is treated as one animation reference source, not proof of general locomotion;
- bounded multi-YCD deer/mammal locomotion discovery;
- deer/buck/doe aliases;
- locomotion path/content scoring;
- strong rejection of pickup/carry/skinning/carcass/cougar-prey/eat interactions;
- skeleton-coverage scoring against the 311-bone deer rig;
- root-only helper penalty;
- extra CPedModelInfo animation/motion/loco metadata capture;
- separate decoder, locomotion-candidate and RSC7-bake readiness gates.

The complete local build kit is named:

`CTB-CreatureBridge-EngineBuild-v0.6.6-alpha.zip`

Local package SHA-256 recorded at creation time:

`a9d22d891a3e67c9fdaf9989ab16c63b67939aa0f642b53b77c5f7d32dbd6def`

The repository documentation and tracking reflect v0.6.6, but the branch source should not be treated as verified until the current local checkpoint passes the owner's real CodeX compile and deer preflight. After validation, the tested source becomes the next synchronized repository checkpoint.

See:

- `docs/CURRENT_STATUS.md`
- `docs/ROADMAP.md`
- `docs/DEVELOPMENT_WORKFLOW.md`
- Issue #4

Do not mark v0.6.6 as verified until it builds against the owner's local CodeX tree and the deer weight-preflight is rerun successfully.
