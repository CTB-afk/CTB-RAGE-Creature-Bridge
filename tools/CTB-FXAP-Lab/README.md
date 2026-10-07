# CTB-FXAP-Lab

Version: **0.1.0**

Status: **V1 IMPLEMENTED / SIDE RESEARCH**

Authorized CTB-owned FiveM asset-protection analysis CLI. This tool is isolated from the Creature Bridge scientific checkpoints.

Documentation: docs/research/fxap-security-lab/

## V1 capabilities

- FXAP framing inspection
- SHA-256 and Shannon entropy
- 8/16/32/64-byte aligned duplicate-block scan
- 12-byte nonce inventory and duplicate detection
- Ed25519 canonical-scalar shape heuristic for the 64-byte signature-like field
- exact open/protected known-plaintext comparison
- embedded RSC7 / open-prefix leakage scan
- bounded XOR offset scan
- built-in RSC7 header / DEFLATE / page-size oracle
- pointer-range diagnostics
- optional CodeX semantic YDR oracle
- deterministic 18-file mutation suite
- JSON and Markdown reports
- self-test

## Build

From repository root:

    powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\CTB-FXAP-Lab\BUILD.ps1

Build main CLI plus CodeX oracle:

    powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\CTB-FXAP-Lab\BUILD.ps1 -WithCodeX

The repository pins .NET SDK 10.0.401.

## Self-test

    dotnet run --project .\tools\CTB-FXAP-Lab\CTB-FXAP-Lab.csproj -c Release -- selftest

Expected output includes SELFTEST PASS and Mutation count 18/18 PASS.

## Analyze an exact open/protected pair

    .\tools\CTB-FXAP-Lab\RUN.ps1 analyze --open C:\lab\prop_cto_bonna_OPEN.ydr --protected C:\lab\prop_cto_bonna_FXAP.ydr --output C:\lab\out

With CodeX semantic validation:

    .\tools\CTB-FXAP-Lab\RUN.ps1 analyze --open C:\lab\prop_cto_bonna_OPEN.ydr --protected C:\lab\prop_cto_bonna_FXAP.ydr --codex-oracle .\artifacts\fxap-lab\codex-oracle\CTB-FXAP-CodeXOracle.exe --output C:\lab\out

## Generate the full mutation suite

    .\tools\CTB-FXAP-Lab\RUN.ps1 mutate --protected C:\lab\prop_cto_bonna_FXAP.ydr --peer C:\lab\prop_cto_edgymint_FXAP.ydr --output C:\lab\mutations

V1 produces 18 deterministic mutation files plus manifest.json.

## Run everything

    .\tools\CTB-FXAP-Lab\RUN.ps1 all --open C:\lab\prop_cto_bonna_OPEN.ydr --protected C:\lab\prop_cto_bonna_FXAP.ydr --peer C:\lab\prop_cto_edgymint_FXAP.ydr --codex-oracle .\artifacts\fxap-lab\codex-oracle\CTB-FXAP-CodeXOracle.exe --output C:\lab\ctb-fxap-run

## Validate any candidate YDR

    .\tools\CTB-FXAP-Lab\RUN.ps1 oracle --ydr C:\lab\candidate.ydr --codex-oracle .\artifacts\fxap-lab\codex-oracle\CTB-FXAP-CodeXOracle.exe

Classification policy:

- INVALID_RSC7: structural oracle failed.
- STRUCTURAL_RSC7_PASS: RSC7/DEFLATE/page-size consistency only.
- CODEX_SEMANTIC_PASS: CodeX successfully parsed the drawable.
- BREAK_CONFIRMED: reserved for a later CodeX + CodeWalker dual-oracle proof.

V1 intentionally does not call a four-byte RSC7 coincidence a complete decryption break.
