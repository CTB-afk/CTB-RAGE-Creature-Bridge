# CodeX-main reference

The full CodeX source tree is stored under `Ref/CodeX-main/` and was copied from the owner-local tree:

`F:\Project_and_myfile\app\CodeX-main`

Historical archive provenance:

- Archive: `CodeX-main.7z`
- SHA-256: `33a5d1428423e31ed24e6b07c301a0d5ffc0ce1dafda7967ec2165409527f34b`
- Size: `32,556,246` bytes
- Update policy: **pinned / manual only**

The vendored tree must pass a byte-for-byte source-manifest comparison against the owner-local source before it is treated as a reproducibility source of truth.

## Verification

Owner verification completed on 2026-09-21:

- compared source roots: `F:\Project_and_myfile\app\CodeX-main` and `Ref/CodeX-main`
- non-generated source files compared: **936**
- comparison: path + size + SHA-256
- result: **PASS / byte-for-byte match**
- verifier: `scripts/verify-codex-ref.ps1`

Generated/build directories such as `bin`, `obj`, `.vs`, `.git`, and `TestResults` are intentionally excluded.
