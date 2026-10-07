# Current Results

Last updated: 2026-10-07

## Initial static assessment

| Area | Result |
|---|---|
| Outer archive confidentiality | FAIL — packaging only |
| Filename confidentiality | weak |
| Manifest confidentiality | weak |
| YTYP confidentiality in tested package | not protected |
| Protected YDR static plaintext recovery | NOT ACHIEVED |
| Fixed/repeating XOR break | NOT FOUND |
| Repeated-block/ECB-style signal | NOT FOUND |
| Nonce reuse in tested samples | NOT OBSERVED |
| Exact known-plaintext direct relation | NOT FOUND |
| Signature-like field | strong Ed25519-compatible evidence |
| Runtime dump resistance | NOT YET PROVEN |
| Cross-file integrity binding | RUNTIME TEST PENDING |

## Open/protected pair finding

The supplied open YDR:

- begins with `RSC7`;
- is structurally compatible with the repository's CodeX GTA V YDR path;
- uses version `165`;
- decompresses to the exact virtual+physical page-size sum.

This makes it suitable as a strong known plaintext and as an oracle calibration sample.

## Current verdict

`STATIC_RESISTANT`

Meaning:

The package/metadata can be inspected, but the tested protected YDR payload was not recovered from static files plus one exact known plaintext.

This is **not** a claim that runtime extraction is impossible.

## Highest-priority unanswered questions

1. What exact cipher/AEAD construction is used?
2. What exact bytes are authenticated/signed?
3. Is the 64-byte field definitively Ed25519, and what message is signed?
4. Are trailing bytes rejected?
5. Are header, nonce, filename/path, resource identity, and payload cryptographically bound?
6. Where does the decryption key exist during authorized runtime use?
7. How long does plaintext remain resident in memory?
8. Can the same plaintext be protected twice without nonce/keystream reuse?

## Hardening priorities

- never ship a long-term master decryption key in the resource;
- use unique nonces by construction;
- bind security-relevant metadata through AEAD AAD and/or signed manifest data;
- use per-resource/per-build data keys;
- reject all malformed/mutated content before parsing plaintext;
- add per-customer/per-build watermarking for runtime-dump attribution;
- minimize exposed editor metadata and meaningful filenames where practical;
- treat archive compression as packaging, never as a security boundary.

## 2026-10-07 real-sample V1 execution

Owner real-sample execution completed against the canonical local sample set.

Observed console result:

```text
Analysis: STATIC_RESISTANT
Mutations: 18
Overall V1 verification gate: PASS
```

This proves the real open/protected pair completed the implemented structural/static known-plaintext analysis and that all 18 deterministic mutation artifacts were generated.

Important qualification: in v0.1.0, `RunAll` did not make the process exit code depend on `CodeX.Pass`. Therefore this run does **not yet close** the CodeX semantic gate even though the CodeX oracle was built and supplied to the analysis. v0.1.1 corrects that: when `--codex-oracle` is supplied, semantic PASS is mandatory.

The 18 mutations are generated test inputs; generation alone does not prove runtime rejection/fail-closed behavior.

## V1 CLOSED PASS - canonical owner run

The hardened v0.1.1 gate was rerun against the canonical owner samples and passed all required checks:

| Gate | Result |
|---|---|
| Open sample identity | PASS |
| Protected sample identity | PASS |
| Peer protected sample identity | PASS |
| Main CLI build | PASS |
| Synthetic self-test | PASS |
| RSC7 structural oracle | PASS |
| CodeX semantic oracle | PASS |
| Static known-plaintext assessment | STATIC_RESISTANT |
| Known-plaintext simple relation | NOT FOUND |
| Deterministic mutations | 18/18 GENERATED |
| Overall V1 gate | PASS |

Observed semantic line:

`CodeX semantic: CODEX_SEMANTIC_PASS / pass=True`

### V1 conclusion

The tested FXAP-protected YDR is **STATIC_RESISTANT** under the current V1 black-box/static/known-plaintext test set.

This is evidence against trivial/static recovery routes; it is not proof against authorized runtime extraction.

### Next gate

The next phase must execute the 18 generated mutations through the real authorized loader/runtime and record whether each one is rejected fail-closed.

A secure target result is:

```text
baseline protected sample -> LOAD
all 18 mutations         -> REJECT
crash                    -> NO
plaintext written to disk-> NO
geometry usable          -> NO for rejected cases
integrity/auth error      -> YES or equivalent controlled rejection
```


## V2A full-corpus black-box pass — provisional

First full-corpus owner run observed 11/11 exact OPEN/FXAP pairs, 11/11 unique nonces, zero duplicate 16/32-byte cross-file payload blocks, zero bounded static weakness signals, and CodeX semantic PASS for all matched OPEN resources.

Provisional classification: `BLACKBOX_NO_STATIC_BREAK`.

The run's Ed25519 canonical-scalar count is superseded before closure because the analyzer used an incorrect subgroup-order constant. Rerun after the correction is required before using the signature-shape metric.


## V2A full-corpus black-box closure

Corrected V2A owner rerun closes the corpus checkpoint as `BLACKBOX_NO_STATIC_BREAK` for the bounded tests.

Evidence:

- 11/11 exact OPEN/FXAP filename pairs;
- 11/11 unique nonces;
- 11/11 signature-like fields have canonical Ed25519 scalar shape;
- 0 duplicate 16-byte cross-file payload blocks;
- 0 duplicate 32-byte cross-file payload blocks;
- 0 weakness-signal pairs;
- all 11 OPEN files pass CodeX semantic validation.

No simple static recovery route was found. This is not proof that decryption is impossible and does not identify the key source or exact cipher.

The 11-pair payload/open size relationship is strongly linear (R^2 about 0.9993), so V2B tests whether a deterministic recompression/pre-encryption transform explains the protected payload sizes.


## V2B closure

V2B is classified `NO_BUILTIN_PRE_ENCRYPTION_SIZE_MODEL`.

The strong payload/open linear relationship remains real, but none of the tested single-stream compression transforms explains the 11 protected payload sizes. The best candidate, Brotli Optimal plus a 64-byte tail, still has 0/11 exact matches and mean absolute error 8380.091 bytes.

This moves the next discriminator to chunk/page-wise recompression rather than another whole-stream codec-level guess.


## V2C closure

V2C is `NO_BUILTIN_CHUNKED_MODEL` under the bounded built-in search.

The best aggregate family is 8 KiB chunked Deflate at SmallestSize, which reduces mean absolute size error to 1037.455 bytes. This is a substantial improvement over V2B, but it is not an exact structural model and must not be treated as recovered framing.

Because multiple individual files land within only tens or hundreds of bytes while two files remain larger outliers, V2D tests fine-grained zlib parameters before abandoning the Deflate-family hypothesis.


## V2D closure / corrected interpretation

V2D numerically produced `ZLIB_PROFILE_SIGNAL`, but QA model discrimination shows it is not unique support for a zlib pre-encryption transform.

The best zlib candidate has 393.182-byte in-sample MAD with one exact match. However, leave-one-out validation is worse than a simple linear model based only on OPEN RSC7 size. The zlib profile is therefore classified as **non-discriminative correlation**, not recovered compression/framing.

The next checkpoint is V2E cryptographic-envelope structure, including full Ed25519 signature-shape validation and nonce analysis.
