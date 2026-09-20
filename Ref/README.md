# Ref

Reference sources used by **CTB RAGE Creature Bridge**.

This directory intentionally stores **source references and pins**, not vendored third-party source trees. The actual upstream repositories can be synced locally with `sync-ref.ps1`.

## References

| Reference | Upstream / source | Tracking | Current pin |
|---|---|---|---|
| `CodeX-main` | owner-local CodeX source snapshot | pinned archive, no auto-update | SHA-256 `33a5d1428423e31ed24e6b07c301a0d5ffc0ce1dafda7967ec2165409527f34b` |
| `Sollumz_GTA5` | https://github.com/Sollumz/Sollumz | `main` | `419718a299df69ff2da9b427c2d2b6c783d2b711` |
| `Sollumz_RDR` | https://github.com/Sollumz/Sollumz_RDR | `main` | `4f9d10d14467f4e88dda577f997f3c16a8d0a14b` |

## Local sync

From the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File .\Ref\sync-ref.ps1
```

Public refs are cloned/updated under `Ref/_sources/` and are ignored by Git.

For CodeX, the project continues to use the owner-local source snapshot and the pinned archive metadata in `upstream/CODEX_REVISION`. Do not replace that pin with an unverified public source.

## Reproducibility rule

- **Research reference:** may track the latest upstream `main`.
- **Verified build dependency:** must remain pinned to an exact commit/archive hash.
- Updating a reference does **not** automatically promote it into the verified build baseline.
