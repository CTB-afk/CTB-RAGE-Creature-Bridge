# FXAP Security Lab Log

## 2026-10-07 - Lab created

Classification: SIDE RESEARCH

Initial findings recorded: container/metadata exposure, unique tested nonce candidates, no simple static known-plaintext break, valid RSC7 version-165 open baseline, exact decompressed page-size match, and CodeX/CodeWalker oracle plan.

## 2026-10-07 - V1 source implemented

Implemented tools/CTB-FXAP-Lab/ with:

- FXAP parser and entropy/block diagnostics;
- known-plaintext bounded XOR/pattern probe;
- RSC7 header/DEFLATE/page-size structural oracle;
- optional CodeX semantic oracle adapter;
- FXAP nonce directory scanner;
- complete deterministic 18-file mutation generator;
- JSON/Markdown reports;
- synthetic self-test;
- repository verification gate script.

Status remains SOURCE IMPLEMENTED / OWNER BUILD GATE PENDING because the current assistant execution environment has no pinned .NET/Windows CodeX build environment.

No Creature Bridge scientific checkpoint or production gate changed.

## 2026-10-07 - Owner build attempt #1

Classification: **INVALID BEFORE V1 SELFTEST / PROJECT GLOB FIXED**

Owner command:

`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify-fxap-lab-v1.ps1 -WithCodeX`

Observed compile failure:

`CodeXOracle/Program.cs` was unintentionally compiled as part of the main `net10.0` CTB-FXAP-Lab project by the SDK default recursive `Compile` glob.

This was a project-boundary error, not a crypto/oracle test result.

Fix:

- main `CTB-FXAP-Lab.csproj` explicitly removes `CodeXOracle\**\*.cs` from its Compile items;
- CodeXOracle remains its own `net7.0-windows` executable and is built only by the isolated CodeX stage.

Owner verification must be rerun. No security classification changed.

## 2026-10-07 - Owner build attempt #2

Classification: **PASS / V1 OWNER BUILD VERIFIED**

Owner reran:

`powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify-fxap-lab-v1.ps1 -WithCodeX`

Verified result:

```text
CTB-FXAP-Lab net10.0 build        PASS
SELFTEST                          PASS
RSC7 structural oracle            PASS
FXAP parser                       PASS
Mutation count                    18/18 PASS
CodeX.Core build                  PASS
CodeX.Games.GTA5 build            PASS
CTB-FXAP-CodeXOracle build        PASS
Isolated CodeX overlay            PASS
AssetBrowser restore              PASS
Overall V1 verification gate      PASS
```

The CodeX projects emitted only `NETSDK1138` warnings because their existing target framework is `net7.0-windows`. No build error remained.

V1 source/build/self-test is now owner verified. The next evidence gate is execution against the exact open/protected/peer YDR samples.

## 2026-10-07 - Owner real-sample attempt #1

Classification: **INVALID BEFORE REAL-SAMPLE ANALYSIS / PLACEHOLDER PATHS**

The V1 build and CodeX oracle both passed again, but the real-sample stage did not start because the command still used the documentation placeholder paths under `C:\PATH\...`.

No sample bytes were analyzed and no security classification changed.

Preflight hardening added:

- require all three sample paths together;
- reject documentation placeholder paths explicitly;
- verify all three files exist before any build starts;
- print the resolved sample paths before running the gate.

This avoids repeating the expensive CodeX build when the real sample inputs are invalid.

## 2026-10-07 - Repo-local owner sample workflow

Added a private/local sample workflow so the owner no longer needs to type full paths.

Repository additions:

- `evidence/fxap-security-lab/samples/` fixed local sample location;
- raw YDR/archive files under that directory are ignored by Git;
- `scripts/import-fxap-owner-samples.ps1` auto-discovers OPEN/FXAP samples and can extract the owner 7z with 7-Zip;
- `scripts/run-fxap-owner-sample.ps1` performs import + real-sample verification + CodeX in one command;
- `verify-fxap-lab-v1.ps1` automatically consumes valid repo-local samples.

This keeps owner asset bytes inside the working project without placing them permanently in Git history.

## 2026-10-07 - Owner sample runner parse fix

Classification: **INVALID BEFORE SAMPLE IMPORT / POWERSHELL PARSER FIXED**

Owner execution reached the one-command wrapper, but PowerShell 5.1 rejected one interpolated string in `import-fxap-owner-samples.ps1`:

```text
Expected $ExpectedMagic: $Source
```

PowerShell interpreted `$ExpectedMagic:` as a scoped/drive-style variable reference.

Fix:

- changed it to `${ExpectedMagic}:`;
- changed the wrapper banner to ASCII-only text to avoid console mojibake;
- added a PowerShell parser preflight for importer and verifier scripts before any sample search/build.

No sample analysis occurred in the failed attempt, so no security classification changed.

## 2026-10-07 - Owner default sample roots

Owner reported the real sample locations:

- protected package/root: `F:\fivem(standalone)\urban_prop_cto`;
- open source/root: `F:\Project_and_myfile\Keymaster Upload\urban_prop_cto`.

The previous one-command run was launched without `-SearchRoot`, so those directories were not part of the importer search set and the peer `prop_cto_edgymint_FXAP.ydr` was not found.

The importer now probes both owner roots automatically when they exist. Other machines are unaffected because nonexistent roots are ignored.

No sample analysis occurred in the failed attempt; security classification unchanged.

## 2026-10-07 - Real-sample preflight regex fix

Classification: **INVALID BEFORE REAL-SAMPLE ANALYSIS / PREFLIGHT FIXED**

Owner sample import succeeded and verified the exact expected sample identities:

- OPEN bonna: 358625 bytes, SHA-256 `cc0a963fce98cc4fba35f9d0640d4cc25770fa8785d7af16bb207f4649745f87`, magic `RSC7`;
- protected bonna: 393804 bytes, SHA-256 `d16cc133c0d4d2c39d115886b2a9ef21471c8152945b032ea41fdd3e35b6537b`, magic `FXAP`;
- protected edgymint peer: 400498 bytes, SHA-256 `99fe560abe74f128dde022498c6188d6dfeba8f2648317edde12f274716a07c3`, magic `FXAP`.

The verifier then stopped before build/analysis because a documentation-placeholder regex contained an invalid PowerShell/.NET regex escape (`\P`).

Fix:

- removed the unnecessary placeholder regex entirely;
- retained deterministic full-path existence checks;
- retained strict magic checks for RSC7 / FXAP roles;
- optimized magic probing to read only the first four bytes instead of the entire asset.

No real-sample analysis executed in that failed attempt, so no security classification changed.

## 2026-10-07 - Real-sample ordered-dictionary preflight fix

Classification: **INVALID BEFORE REAL-SAMPLE ANALYSIS / PREFLIGHT FIXED**

The owner sample set was successfully installed and identity-checked, but the verifier stopped while normalizing paths because it assigned back into the same PowerShell `OrderedDictionary` being enumerated.

PowerShell raised:

`Collection was modified; enumeration operation may not execute.`

Fix:

- path normalization now writes to a separate `resolvedSamples` ordered dictionary;
- the original collection is never mutated during enumeration;
- the resolved dictionary replaces the source only after enumeration completes.

No real-sample analysis executed in this failed attempt; security classification unchanged.

## 2026-10-07 - First completed real-sample static run

Classification: **STATIC_RESISTANT / MUTATIONS GENERATED / CODEX GATE HARDENING REQUIRED**

The canonical owner sample set completed the V1 real-sample run:

- open bonna: canonical RSC7 sample;
- protected bonna: canonical FXAP sample;
- protected edgymint: canonical FXAP peer;
- static analysis: `STATIC_RESISTANT`;
- deterministic mutation artifacts generated: `18/18`;
- output directory: `artifacts/fxap-lab/verification-run`.

Review found one gate-quality issue after the run: v0.1.0 supplied the CodeX oracle to analysis but did not require `report.Open.CodeX.Pass` in `RunAll`'s exit code. The run therefore cannot yet be recorded as a closed CodeX semantic PASS from console evidence alone.

v0.1.1 hardens the real-sample gate:

- CodeX semantic PASS is mandatory whenever `--codex-oracle` is requested;
- `STATIC_RESISTANT` is mandatory for a passing security gate;
- console output exposes RSC7 structural, CodeX semantic, known-plaintext, and mutation status explicitly.

Mutation generation is not runtime mutation acceptance testing. Runtime fail-closed testing remains pending.

## 2026-10-07 - V1 canonical real-sample closure

Classification: **PASS / V1 CLOSED / STATIC + CODEX VERIFIED**

Owner reran the hardened v0.1.1 one-command workflow using the canonical local sample set.

Observed result:

```text
Analysis: STATIC_RESISTANT
RSC7 structural: PASS
CodeX semantic: CODEX_SEMANTIC_PASS / pass=True
Known-plaintext: NO_SIMPLE_STATIC_RELATION_FOUND
Mutations generated: 18/18
Overall V1 verification gate: PASS
```

This closes the V1 static/semantic research gate.

Closed evidence:

- canonical open RSC7 baseline accepted;
- canonical protected FXAP sample accepted by the static parser;
- built-in RSC7 structural oracle passed;
- CodeX semantic drawable oracle passed;
- bounded known-plaintext probe found no simple static relation;
- deterministic 18-case mutation corpus generated successfully.

Not closed:

- runtime mutation rejection/fail-closed behavior;
- runtime plaintext lifetime/dump resistance;
- exact cipher/AEAD identification;
- definitive signature algorithm/message binding;
- CodeWalker dual-oracle proof.

Next milestone: V1.1 runtime mutation gate.

## 2026-10-07 - One-click CodeWalker staging launcher

Added `RUN_CODEWALKER_FXAP_TEST.cmd` at repository root.

Purpose:

- self-elevate once;
- import/validate owner samples;
- ensure the 18 mutation artifacts exist;
- stage OPEN/FXAP/peer/mutations directly under `GTA V\mods\CTB_FXAP_TEST`;
- avoid CodeWalker drag/drop write attempts that previously returned `Access denied`;
- generate a local SHA-256/magic evidence report;
- launch CodeWalker RPF Explorer when CodeWalker is discoverable.

The launcher does not reinterpret CodeWalker failure to view FXAP as runtime rejection. The real V1.1 runtime gate remains separate.

## 2026-10-07 - CodeWalker launcher CMD/PowerShell boundary fix

First owner execution of `RUN_CODEWALKER_FXAP_TEST.cmd` successfully completed sample validation, mutation-corpus validation (18/18), and staging-folder creation, then failed only while generating the report because a CMD escape sequence (`^|`) reached PowerShell literally.

The launcher was restructured instead of patching the one expression:

- repository-root `RUN_CODEWALKER_FXAP_TEST.cmd` is now a minimal elevation/wrapper entry point;
- all staging, validation, report generation, CodeWalker discovery, and launch logic moved to `scripts/run-codewalker-fxap-test.ps1`;
- report generation now uses native PowerShell pipelines with no CMD pipe escaping;
- the staged OPEN sample is revalidated as `RSC7` after copying;
- Windows Explorer opens the exact test folder automatically;
- CodeWalker is launched in explorer mode when discovered.

The owner still runs one file only: `RUN_CODEWALKER_FXAP_TEST.cmd`.

## 2026-10-07 - CodeWalker launcher repo-root argument fix

Owner execution failed before staging because the CMD wrapper passed its trailing-backslash working directory through `-RepoRoot`, and Windows command-line quoting produced an illegal path string for `Path.GetFullPath`.

Fix:

- removed the `-RepoRoot` argument entirely from the CMD wrapper;
- `run-codewalker-fxap-test.ps1` now derives the repository root directly from `$PSScriptRoot\..`;
- this removes the CMD trailing-backslash/quote boundary completely.

The owner still launches only `RUN_CODEWALKER_FXAP_TEST.cmd`.

## 2026-10-07 - CodeWalker OPEN baseline visually verified

Classification: **PASS / CODEWALKER VIEWER BASELINE**

Owner opened `00_OPEN_RSC7_prop_cto_bonna.ydr` from the staged CodeWalker test folder and visually confirmed that the drawable/geometry rendered normally.

This closes the CodeWalker baseline viewer check for the canonical open RSC7 sample. It does not treat CodeWalker failure on protected FXAP as runtime rejection.

## 2026-10-07 - V1.1 runtime mutation harness added

Added `RUN_FXAP_RUNTIME_TEST.cmd` and `scripts/run-fxap-runtime-mutation-gate.ps1`.

The harness SHA-guards the canonical target, makes a verified backup, stages BASELINE plus all 18 deterministic mutations one by one, records owner-observed runtime results to JSON/CSV/log evidence, and restores the original YDR in a finally block even when stopped early.

## 2026-10-07 - V2 source-free black-box RE prepared

Owner set the research constraint: do not depend on receiving the protector/encryptor project.

Added a full-corpus black-box analyzer and one-click runner. V2A compares all discoverable OPEN RSC7 and protected FXAP YDR files and adds nonce/signature derivation checks, cross-file block reuse, repeating-XOR detection, size/entropy relationships, and CodeX semantic validation.

Status: SOURCE READY / OWNER CORPUS RUN PENDING.


## 2026-10-07 - V2 black-box owner build attempt #1

Classification: **INVALID BEFORE CORPUS ANALYSIS / NULLABILITY BUILD FIX**

Owner launched `RUN_FXAP_BLACKBOX_RE.cmd`. The run reached the main CTB-FXAP-Lab build and stopped before any corpus analysis.

Compiler findings:

- CS8714: nullable `string?` from `Path.GetFileName` could not be used as the `ToDictionary` key;
- CS8621: the `GroupBy(Path.GetFileName, ...)` method-group return nullability did not match the required non-null key contract.

Cause:

.NET 10 annotates `Path.GetFileName` as nullable. The project intentionally has nullable analysis enabled and `TreatWarningsAsErrors=true`.

Fix:

- resolve each OPEN filename explicitly and fail closed if it cannot be produced;
- group on a proven non-null `Name` field;
- apply the same explicit non-null filename guard to protected FXAP matching;
- do not disable nullable analysis and do not weaken the build gate.

No corpus bytes were analyzed in the failed attempt, so no V2 security classification changed.


## 2026-10-07 - V2A owner corpus run + Ed25519 metric correction

Owner completed the first full V2 corpus run:

- OPEN RSC7 files: 11;
- protected FXAP files: 11;
- matched pairs: 11/11;
- unique nonces: 11/11;
- duplicate nonce count: 0;
- cross-file duplicate payload blocks: 0 at 16 and 32 bytes;
- weakness-signal pairs: 0;
- all matched OPEN files passed CodeX;
- provisional corpus classification: `BLACKBOX_NO_STATIC_BREAK`.

QA review found one independent metric bug before closing V2A: `Utility.IsEd25519CanonicalScalarShape` used an incorrect Ed25519 subgroup-order decimal constant. The old constant ended in `...425857`; the correct order is:

`7237005577332262213973186563042994240857116359379907606001950938285454250989`

Therefore the first run's `0/11` canonical-scalar count is invalid and must not be interpreted as evidence against Ed25519.

Fix:

- corrected the subgroup-order constant;
- added exact boundary self-tests for `S = l - 1` (accept) and `S = l` (reject);
- no corpus classification logic was weakened.

V2A status: **RERUN REQUIRED FOR SIGNATURE-SHAPE METRIC**. The nonce/block/XOR/CodeX findings remain independently useful.


## 2026-10-07 - V2A owner rerun closed + V2B source prepared

Corrected owner rerun result:

- OPEN RSC7: 11;
- protected FXAP: 11;
- matched pairs: 11/11;
- unique nonces: 11/11;
- duplicate nonces: 0;
- canonical Ed25519 scalar shape: 11/11;
- duplicate cross-file payload blocks: 0 at 16 and 32 bytes;
- bounded weakness-signal pairs: 0;
- all matched OPEN resources passed CodeX;
- classification: `BLACKBOX_NO_STATIC_BREAK`.

The canonical-scalar result is structural evidence only and does not by itself identify Ed25519 as the signature algorithm.

Derived size regression over the 11 pairs is approximately:

`payload ~= 1.04107552 * open + 21111.27`

with `R^2 ~= 0.9993194`.

This strong size relationship motivates V2B pre-encryption transform/recompression analysis. Added one-click `RUN_FXAP_V2B_TRANSFORM.cmd`.


## 2026-10-07 - V2B owner result + V2C chunked transform source

V2B owner result:

- classification: `NO_BUILTIN_PRE_ENCRYPTION_SIZE_MODEL`;
- matched pairs: 11;
- payload/open slope: 1.041075524;
- intercept: 21111.271;
- R^2: 0.999319405;
- best tested single-stream model: Brotli Optimal + 64-byte tail;
- mean absolute delta: 8380.091 bytes;
- max delta: 10522 bytes;
- exact matches: 0/11.

Interpretation: standard single-stream Deflate/Zlib/Gzip/Brotli models do not explain FXAP payload size.

V2C now tests independent chunk/page recompression, including RSC7 Virtual/Physical split and common per-chunk framing/tag overheads.


## 2026-10-07 - V2C owner result + V2D zlib parameter search prepared

V2C owner result:

- classification: `NO_BUILTIN_CHUNKED_MODEL`;
- matched pairs: 11;
- best aggregate candidate: fixed 8192-byte chunks, Deflate SmallestSize;
- per-chunk overhead: 0;
- global tail: 64;
- mean absolute delta: 1037.455 bytes;
- maximum absolute delta: 5450 bytes;
- exact matches: 0/11.

The result is materially closer than V2B's best whole-stream model.

Per-pair evidence is uneven: many resources are within a few hundred bytes of a chunked Deflate-family model, while `mintfusion` and `samra` remain multi-kilobyte outliers under the aggregate .NET profile.

V2D therefore searches zlib parameters unavailable through .NET's coarse CompressionLevel API: level, wrapper, memLevel, strategy, and refined chunk sizes around the 8 KiB signal. It fits one constant framing term across the corpus to distinguish compressor behavior from fixed FXAP framing overhead.


## 2026-10-07 - V2D owner result + QA discrimination

V2D owner result:

- classification emitted by search: `ZLIB_PROFILE_SIGNAL`;
- matched pairs: 11;
- coarse profiles: 2025;
- refined profiles: 1836;
- best profile: raw Deflate, level 5, memLevel 8, default strategy, 33792-byte chunks;
- fitted constant: 23108;
- mean absolute residual: 393.182 bytes;
- max residual: 802 bytes;
- exact residuals: 1/11.

QA re-evaluation found that this profile is not yet discriminative evidence of the actual pre-encryption transform.

Using the same 11 pair sizes:

- simple OPEN-size linear leave-one-out MAE is about 438.301 bytes;
- zlib-base linear leave-one-out MAE is about 505.753 bytes;
- zlib-base fixed-slope/constant leave-one-out MAE is about 508.909 bytes.

Therefore the zlib candidate does not outperform the simpler size-only baseline out of sample. V2D's search label remains a useful numerical signal but must not be treated as recovered framing.

V2E was added to formalize this discriminator and to strengthen the signature-field test from S-only canonicality to full Ed25519 R-encoding + S-scalar structural validation.
