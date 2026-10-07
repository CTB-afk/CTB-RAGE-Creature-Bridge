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
