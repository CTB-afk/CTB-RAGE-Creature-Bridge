# Reproducibility Baseline — v0.7.45 verified / v0.7.46 pending

Date: 2026-09-21

## Current verification

Reconstruction, isolated build, Golden Deer and fresh-clone functional reproduction are **VERIFIED** on Windows, with handled diagnostic warnings documented in [V0.7.45_WINDOWS_REPRO_VERIFIED.md](V0.7.45_WINDOWS_REPRO_VERIFIED.md). v0.7.46 remains **FROZEN / NOT PROMOTED**. The remaining-gate section below describes the earlier baseline.

## Goal

Make the private GitHub repository sufficient to reconstruct the current CTB EngineBuild source state without relying on chat history or transient generated ZIPs.

## Completed

- `main` README now explicitly identifies itself as the historical Milestone 01 baseline and points to `feature/milestone-02-geometry`.
- Active-branch README now states:
  - v0.7.45-alpha = latest owner-verified Golden Deer checkpoint;
  - v0.7.46-alpha = pending local build/preflight;
  - production RSC7 bake remains blocked.
- `global.json` pins .NET SDK `10.0.401`.
- `upstream/CODEX_REVISION` pins the exact supplied CodeX source archive:
  - filename: `CodeX-main.7z`;
  - SHA-256: `33a5d1428423e31ed24e6b07c301a0d5ffc0ce1dafda7967ec2165409527f34b`;
  - size: `32,556,246` bytes.
- No upstream CodeX Git revision is claimed because none is recorded in the supplied snapshot.
- Verified v0.7.45 EngineBuild source is stored as a complete source-overlay patch split into two hashed parts:
  - part00 SHA-256: `746dc6847ea24b7b7b950a215b75a4339a1876e48215fe756bcfa5a4c7da52e7`;
  - part01 SHA-256: `5b2fdd96166e1334007a852b3efe5524c60d3964929ffb9671cd85e9a5fbdaad`;
  - rejoined full patch SHA-256: `254ba75936f7b170f03561e474c644aab43f084fb1ef78debfd774c5d71dd810`.
- Pending v0.7.46 is stored as an incremental patch on v0.7.45:
  - SHA-256: `07d454c5eb2cdc8334f7038ccda97d7ac4b4277aab732d3edb536ed1513dd244`.
- `scripts/reconstruct-enginebuild.ps1` reconstructs either v0.7.45 or v0.7.46.
- `scripts/verify-repro.ps1` verifies SDK and source hashes.
- `repro/BUILD_MANIFEST.json` records the machine-readable current build state.

## Offline reconstruction validation

The source patch chain was independently reconstructed in the working environment:

```text
v0.7.45 full-source patch -> PASS
v0.7.46 incremental patch apply --check -> PASS
v0.7.46 incremental patch apply -> PASS
reconstructed VERSION.txt -> v0.7.46-alpha
Rdr2AnimationDiscoveryProbe.cs present -> PASS
```

This proves the Git-stored patch strategy is structurally reconstructable.

## Remaining real-environment gate

Owner Windows/CodeX validation is still required:

```powershell
./scripts/verify-repro.ps1 -CodeXArchive "C:\path\to\CodeX-main.7z"
./scripts/reconstruct-enginebuild.ps1 -Checkpoint v0.7.45
```

Then run the reconstructed `BUILD_ENGINE.bat` against the pinned CodeX tree.

Only after that succeeds should the project call the repository reconstruction path owner-verified.

v0.7.46 remains pending until its reconstructed source is built and the Golden Deer preflight is run.
