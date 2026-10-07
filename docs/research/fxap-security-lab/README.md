# CTB FXAP / FiveM Asset Protection Security Lab

Status: **SIDE RESEARCH / V1 CLOSED PASS / RUNTIME MUTATION GATE PENDING**

Created: 2026-10-07

## Purpose

This lab evaluates CTB-owned FiveM asset-protection packages using authorized black-box, known-plaintext, mutation, and format-validation tests.
The lab remains separate from the Creature Bridge production checkpoint flow.

Primary goals:

1. characterize protected framing and metadata leakage;
2. distinguish packaging from real confidentiality;
3. test integrity and fail-closed behavior;
4. test nonce/IV hygiene and cross-file binding;
5. validate any recovered candidate as a real GTA V RSC7 resource;
6. use CodeX and CodeWalker as independent RSC7/YDR validation oracles;
7. convert findings into hardening work.

## Current baseline

- outer 7z is packaging, not a security boundary;
- protected files begin with FXAP;
- tested packages expose filenames/resource metadata outside protected payloads;
- inferred framing includes a 64-byte signature-like field and 12-byte nonce/IV-like field;
- tested nonce candidates were unique;
- the 64-byte field has strong Ed25519-compatible shape evidence;
- one exact open/protected pair did not reveal simple XOR, reusable keystream, or direct in-place plaintext;
- the open YDR is valid RSC7 and its decompressed size matches virtual + physical page sizes.

Current static classification: **STATIC_RESISTANT**.

## Executable V1

Source: tools/CTB-FXAP-Lab/

V1 implements FXAP inspection, known-plaintext analysis, RSC7 structural validation, CodeX semantic validation, nonce scanning, deterministic 18-case mutations, JSON/Markdown reports, and a self-test.

Owner build verification on 2026-10-07:

```text
Main net10.0 build            PASS
Self-test                     PASS
RSC7 structural oracle        PASS
FXAP parser                   PASS
Mutation generator            18/18 PASS
CodeX semantic oracle build   PASS
Overall V1 gate               PASS
```

The existing CodeX target produced only the expected `NETSDK1138` .NET 7 EOL warning.

Next: run the real open/protected/peer sample through the verified gate.

See V1_IMPLEMENTATION.md for the exact command.

## Lab documents

- SCOPE.md
- ARCHITECTURE.md
- TEST_MATRIX.md
- RSC7_ORACLE.md
- RESULTS.md
- LAB_LOG.md
- REFERENCES.md
- V1_IMPLEMENTATION.md

Evidence belongs under evidence/fxap-security-lab/.

## Separation from the main scientific program

This lab does not alter v0.7.55 results, v0.7.56A gates, the 104 alternate BoneId blocker, Rsc7TrackMapAuthoritative, ReadyForRsc7Bake, or production RSC7 bake status.

## One-command owner sample run

After pulling the repository, the preferred owner workflow is:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\run-fxap-owner-sample.ps1
```

It automatically imports the owner's local sample files into the ignored repo-local `evidence/fxap-security-lab/samples/` folder and then executes the real-sample V1 + CodeX gate.


## V1 closure - 2026-10-07

Canonical owner-sample run is now closed PASS:

```text
STATIC_RESISTANT
RSC7 structural: PASS
CodeX semantic: CODEX_SEMANTIC_PASS / pass=True
Known-plaintext: NO_SIMPLE_STATIC_RELATION_FOUND
Mutations generated: 18/18
Overall V1 verification gate: PASS
```

V1 proves static resistance for the tested open/protected pair and validates the open baseline with both the built-in RSC7 structural oracle and CodeX semantic drawable parsing.

V1 does **not** prove runtime dump resistance or runtime mutation rejection. Those remain the next gate.


## One-click CodeWalker staging

Use the repository-root launcher:

```text
RUN_CODEWALKER_FXAP_TEST.cmd
```

It self-elevates, validates/imports owner samples, ensures the 18-case mutation corpus exists, stages everything under the dedicated `GTA V\mods\CTB_FXAP_TEST` folder, generates a local magic/hash report, and launches CodeWalker RPF Explorer.

This avoids drag/drop imports into the protected GTA `mods` directory and therefore avoids the previously observed Windows `Access denied` import path.


## V1.1 one-click runtime mutation gate

After the CodeWalker OPEN baseline is visually confirmed, run:

```text
RUN_FXAP_RUNTIME_TEST.cmd
```

The launcher self-elevates, locates the canonical protected `prop_cto_bonna.ydr` under `F:\fivem(standalone)\urban_prop_cto`, SHA-guards the target, creates a verified backup, stages BASELINE plus all 18 mutations one at a time, records the observed result, and restores the original protected YDR in a `finally` block.

Evidence is written under `artifacts/fxap-lab/runtime-gate/<timestamp>/`.


## V2 black-box reverse engineering

The active FXAP direction now supports source-free black-box research. Run RUN_FXAP_BLACKBOX_RE.cmd to analyze the full OPEN/FXAP corpus without receiving the protector project.
