# Ref

Reference sources used by **CTB RAGE Creature Bridge**.

## References

| Reference | Source | Tracking | Current pin |
|---|---|---|---|
| `CodeX-main` | vendored source tree at `Ref/CodeX-main` copied from the owner-local CodeX tree | pinned / manual only | archive provenance SHA-256 `33a5d1428423e31ed24e6b07c301a0d5ffc0ce1dafda7967ec2165409527f34b` |
| `Sollumz_GTA5` | https://github.com/Sollumz/Sollumz | latest `main` for research | `419718a299df69ff2da9b427c2d2b6c783d2b711` |
| `Sollumz_RDR` | https://github.com/Sollumz/Sollumz_RDR | latest `main` for research | `4f9d10d14467f4e88dda577f997f3c16a8d0a14b` |

## CodeX-main

The CodeX source tree is stored directly in this repository under:

`Ref/CodeX-main/`

It was copied from the owner-local tree:

`F:\Project_and_myfile\app\CodeX-main`

The historical archive pin is retained in `upstream/CODEX_REVISION` for provenance. The vendored Git tree must still be verified byte-for-byte before it can replace the archive pin as a reproducibility authority.

## Sollumz local sync

From the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File .\Ref\sync-ref.ps1
```

Sollumz source trees are cloned/updated under `Ref/_sources/` and are ignored by Git.

## Reproducibility rule

- **Research reference:** may track the latest upstream `main`.
- **Verified build dependency:** must remain pinned to exact source bytes / commit / archive hash.
- Updating a reference does **not** automatically promote it into the verified build baseline.
