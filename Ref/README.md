# Ref

Reference sources used by **CTB RAGE Creature Bridge**.

## References

| Reference | Source | Tracking | Current pin |
|---|---|---|---|
| `CodeX-main` | research/reference mirror at `Ref/CodeX-main` copied from the owner-local CodeX tree | pinned / manual only | archive provenance SHA-256 `33a5d1428423e31ed24e6b07c301a0d5ffc0ce1dafda7967ec2165409527f34b` |
| `Sollumz_GTA5` | https://github.com/Sollumz/Sollumz | latest `main` for research | `419718a299df69ff2da9b427c2d2b6c783d2b711` |
| `Sollumz_RDR` | https://github.com/Sollumz/Sollumz_RDR | latest `main` for research | `4f9d10d14467f4e88dda577f997f3c16a8d0a14b` |
| `CodeWalker` | https://github.com/dexyfex/CodeWalker | latest `master` for GTA V / RSC7 research | `485d56bec00262ed7fa472261cce7bbc6202b96e` |

## CodeX-main

A CodeX **research/reference mirror** is stored directly in this repository under:

`Ref/CodeX-main/`

Its presence does not make it the canonical active EngineBuild source or the verified dependency authority.

It was copied from the owner-local tree:

`F:\Project_and_myfile\app\CodeX-main`

The exact archive pin in `upstream/CODEX_REVISION` remains the dependency provenance authority. The reference mirror must be verified byte-for-byte before it could replace that authority in a future explicit migration checkpoint.

## Git reference local sync

From the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File .\Ref\sync-ref.ps1
```

Sollumz and CodeWalker source trees are cloned/updated under `Ref/_sources/` and are ignored by Git.

## Reproducibility rule

- **Research reference:** may track the latest upstream `main`.
- **Verified build dependency:** must remain pinned to exact source bytes / commit / archive hash.
- Updating a reference does **not** automatically promote it into the verified build baseline.


## CodeWalker research role

CodeWalker is a GTA V / RSC7-focused reference. CTB uses it as an independent source for:
- YCD / clip dictionary and animation structures;
- RSC7 resource reader/writer behavior;
- drawable, skeleton, fragment, expression, and resource serialization;
- cross-checking CTB's GTA-side conversion assumptions independently from CodeX and Sollumz.

Important starting points in upstream CodeWalker:
- `CodeWalker.Core/GameFiles/FileTypes/YcdFile.cs`
- `CodeWalker.Core/GameFiles/Resources/Clip.cs`
- `CodeWalker.Core/GameFiles/Resources/Expression.cs`
- `CodeWalker.Core/GameFiles/Resources/Drawable.cs`
- `CodeWalker.Core/GameFiles/Resources/ResourceBuilder.cs`

CodeWalker remains a research reference. Updating it does not change any verified scientific checkpoint or reproducibility baseline.
