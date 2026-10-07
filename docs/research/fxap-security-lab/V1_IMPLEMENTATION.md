# CTB-FXAP-Lab V1 Implementation

Date: 2026-10-07

Status: **SOURCE IMPLEMENTED / OWNER BUILD GATE PENDING**

## Scope

V1 implements the first executable side-research tool under tools/CTB-FXAP-Lab/.
It does not modify Creature Bridge runtime/source checkpoints.

## Implemented modules

- FxapParser
- KnownPlaintextAnalyzer
- MutationEngine
- Rsc7Oracle
- CodeXOracle adapter
- ReportWriter
- FXAP directory scanner
- SelfTest

## RSC7 proof levels

INVALID_RSC7 -> STRUCTURAL_RSC7_PASS -> CODEX_SEMANTIC_PASS -> BREAK_CONFIRMED

BREAK_CONFIRMED remains reserved for future CodeX + CodeWalker dual-oracle proof.
This prevents false claims from an RSC7 magic coincidence.

## Mutation suite

V1 generates the complete 18-file matrix defined in TEST_MATRIX.md: magic, flags, signature, nonce, protected payload, truncation, trailing bytes, peer swaps, and zero-field tests.
Every mutation is hashed and recorded in manifest.json.

## Build gate

Run:

    powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify-fxap-lab-v1.ps1

With CodeX:

    powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify-fxap-lab-v1.ps1 -WithCodeX

Optional real-sample gate:

    powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify-fxap-lab-v1.ps1 -WithCodeX -OpenYdr C:\lab\prop_cto_bonna_OPEN.ydr -ProtectedYdr C:\lab\prop_cto_bonna_FXAP.ydr -PeerProtectedYdr C:\lab\prop_cto_edgymint_FXAP.ydr

## Verification status

The source is committed, but the current assistant execution environment does not contain the pinned .NET SDK or Windows CodeX runtime.
Therefore V1 remains SOURCE IMPLEMENTED / OWNER BUILD GATE PENDING until the repository verification script passes on the owner Windows environment.
