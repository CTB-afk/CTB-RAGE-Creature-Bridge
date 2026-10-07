# V2 Black-box Reverse Engineering

Status: **SOURCE READY / OWNER CORPUS RUN PENDING**

Goal: reverse engineer CTB-owned FXAP using only black-box evidence from the owner's OPEN and protected corpora.

No protector or loader project is required for this checkpoint.

## V2A question

Does the full corpus expose any reusable static relation, nonce/signature derivation, deterministic block behavior, or cross-file weakness that one known pair could not reveal?

## Inputs

OPEN: F:\Project_and_myfile\Keymaster Upload\urban_prop_cto

Protected: F:\fivem(standalone)\urban_prop_cto

## Tests

- recursive OPEN RSC7 census
- recursive FXAP census
- exact filename pair matching
- CodeX semantic validation of matched OPEN files
- nonce uniqueness and reuse
- signature collision and Ed25519 scalar-shape census
- version/flag grouping
- payload entropy and size relationships
- cross-file 16/32-byte payload block reuse
- OPEN-vs-payload aligned block collisions
- common prefix/suffix
- bounded known-plaintext XOR scan
- repeating-XOR periods 1..64
- candidate nonce derivation from SHA-256
- direct SHA-512 masquerading-as-signature checks

## Run

RUN_FXAP_BLACKBOX_RE.cmd

Outputs are written under artifacts/fxap-lab/v2-blackbox-corpus/.
