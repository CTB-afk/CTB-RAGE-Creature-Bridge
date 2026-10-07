# FXAP Security Lab Evidence

This directory is reserved for **small, reproducible, sanitized evidence** from the FXAP security lab.

## Preferred evidence

- JSON summaries;
- CSV mutation results;
- hashes;
- minimal sanitized logs;
- deterministic test manifests;
- oracle-validation reports.

## Do not commit by default

- original customer/private map packages;
- decrypted private assets;
- encryption keys;
- entitlement tokens;
- credentials;
- large arbitrary binaries.

If a binary must be preserved for reproducibility, document why it is necessary, record its SHA-256, and follow the repository's generated-artifact hygiene rules.
