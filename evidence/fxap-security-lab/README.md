# FXAP Security Lab Evidence

This directory is reserved for small, reproducible, sanitized evidence from the FXAP security lab.

## Preferred evidence

- JSON summaries;
- CSV mutation results;
- hashes;
- minimal sanitized logs;
- deterministic test manifests;
- oracle-validation reports.

## Owner-only local samples

The fixed local sample directory is:

`evidence/fxap-security-lab/samples/`

Its raw YDR/ZIP/7z files are ignored by Git. Use:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\import-fxap-owner-samples.ps1
```

to discover/import the owner's exact open/protected samples locally.

This keeps the files inside the working project while preventing private map bytes from becoming permanent Git history.

## Do not commit by default

- original customer/private map packages;
- decrypted private assets;
- encryption keys;
- entitlement tokens;
- credentials;
- large arbitrary binaries.

If a binary must later be preserved in Git for reproducibility, document why, record its SHA-256, and make that an explicit owner decision.
