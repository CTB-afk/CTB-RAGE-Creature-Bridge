# CTB-FXAP-Lab V1 Implementation

Date: 2026-10-07

Status: **CLOSED PASS / OWNER REAL-SAMPLE VERIFIED**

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

## Owner verification

Owner command:

    powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify-fxap-lab-v1.ps1 -WithCodeX

Verified on Windows with repository-pinned .NET SDK 10.0.401.

Result:

```text
CTB-FXAP-Lab net10.0                     PASS
Synthetic RSC7 structural oracle         PASS
FXAP parser                              PASS
Mutation suite                           18 / 18 PASS
CodeX.Core net7.0-windows                PASS
CodeX.Games.GTA5 net7.0-windows          PASS
CTB-FXAP-CodeXOracle win-x64             PASS
CodeX overlay cleanup / restore          PASS
Overall V1 verification gate             PASS
```

CodeX emitted `NETSDK1138` because its existing target is `net7.0-windows`, which is out of support. This is a maintenance warning and did not fail the V1 gate.

## Previous invalid attempt

Owner attempt #1 failed before self-test because the SDK default recursive Compile glob pulled `CodeXOracle/Program.cs` into the main net10.0 project.

That project-boundary defect was fixed by excluding `CodeXOracle\**\*.cs` from the main project's Compile items.

The failure was classified INVALID BEFORE V1 SELFTEST and did not affect the security assessment.

## Next gate — real sample

The next evidence level is the exact owner sample:

- open `prop_cto_bonna.ydr`;
- matching protected `prop_cto_bonna.ydr`;
- one peer protected YDR, e.g. `prop_cto_edgymint.ydr`.

Run:

    powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify-fxap-lab-v1.ps1 -WithCodeX -OpenYdr "<OPEN_YDR>" -ProtectedYdr "<PROTECTED_BONNA_YDR>" -PeerProtectedYdr "<PEER_PROTECTED_YDR>"

Expected outputs are written under:

`artifacts/fxap-lab/verification-run/`

V1 build verification is closed PASS. Real-sample analysis remains pending.


## Final V1 owner gate

The hardened v0.1.1 real-sample gate completed successfully on 2026-10-07.

```text
Analysis: STATIC_RESISTANT
RSC7 structural: PASS
CodeX semantic: CODEX_SEMANTIC_PASS / pass=True
Known-plaintext: NO_SIMPLE_STATIC_RELATION_FOUND
Mutations generated: 18/18
V1 verification gate: PASS
```

V1 is closed. Runtime mutation acceptance/rejection is explicitly outside the V1 closure and is the first V1.1 task.
