# Scope and Safety Rules

## Authorized scope

The lab is for:

- CTB-owned assets;
- CTB-owned encryption/protection implementations;
- private local FiveM development resources;
- samples explicitly supplied by the owner for testing.

## Out of scope

Do not treat this lab as authorization to attack third-party servers, paid assets, other creators' encrypted packages, entitlement systems, or services not owned/controlled by CTB.

## Testing modes

Allowed lab modes:

- static file analysis;
- known-plaintext comparison;
- entropy/block/nonce/signature analysis;
- deterministic mutation tests;
- parser/oracle validation;
- local/private runtime validation of CTB-owned resources;
- memory-lifetime review of CTB-owned decrypt/load code when source or an authorized local harness is available.

## Evidence hygiene

Do not commit by default:

- private customer assets;
- raw decrypted commercial content;
- production secrets;
- decryption keys;
- entitlement tokens;
- local credentials;
- large arbitrary test archives.

Prefer:

- SHA-256 hashes;
- file sizes;
- format metadata;
- deterministic mutation recipes;
- structured JSON/CSV results;
- minimal synthetic fixtures;
- sanitized logs.

## Fail-closed rule

A malformed protected sample must be classified as secure only if it is rejected before usable plaintext/geometry is exposed and without leaking secrets or destabilizing the runtime.

A crash is not a PASS. It is an implementation defect even if confidentiality survives.
