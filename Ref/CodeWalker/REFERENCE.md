# CodeWalker reference

Upstream:

`https://github.com/dexyfex/CodeWalker`

Tracked branch:

`master`

Pinned research commit:

`485d56bec00262ed7fa472261cce7bbc6202b96e`

Commit date: 2025-04-11  
Commit message: `ModManager progress`

## CTB purpose

CodeWalker is kept as an independent GTA V / RSC7 reference alongside CodeX and Sollumz.

For CTB RAGE Creature Bridge, the most relevant upstream areas currently include:

```text
CodeWalker.Core/GameFiles/FileTypes/YcdFile.cs
CodeWalker.Core/GameFiles/Resources/Clip.cs
CodeWalker.Core/GameFiles/Resources/Expression.cs
CodeWalker.Core/GameFiles/Resources/Drawable.cs
CodeWalker.Core/GameFiles/Resources/Frag.cs
CodeWalker.Core/GameFiles/Resources/ResourceBaseTypes.cs
CodeWalker.Core/GameFiles/Resources/ResourceBuilder.cs
CodeWalker.Core/GameFiles/Resources/ResourceData.cs
CodeWalker.Core/GameFiles/Resources/ResourceFile.cs
```

Research use:
- validate GTA V YCD / clip dictionary layouts;
- inspect animation and track serialization independently from CTB's CodeX path;
- validate GTA-side skeleton/drawable/resource assumptions;
- compare RSC7 writer behavior before production bake work;
- use as an independent implementation reference when CodeX and Sollumz disagree.

## Local sync

Run from the CTB repository root:

```powershell
powershell -ExecutionPolicy Bypass -File .\Ref\sync-ref.ps1
```

The full CodeWalker repository will be cloned/updated at:

`Ref/_sources/CodeWalker`

That directory is intentionally ignored by Git.

## Reproducibility policy

CodeWalker is currently **research-only**. Its presence or update does not alter:
- the immutable v0.7.45 baseline;
- v0.7.46 result B;
- mapping promotion policy;
- `ReadyForRsc7Bake=NO`.

If CodeWalker is later used as a build dependency or as authoritative conversion output, that use must be pinned and verified separately.


## Owner local sync verification

Owner ran:

```powershell
powershell -ExecutionPolicy Bypass -File .\Ref\sync-ref.ps1
```

from CTB repository head:

`cc8fb2d1b19b42532f610012f26df713a464a244`

Result:

```text
Sollumz_GTA5 -> 419718a299df69ff2da9b427c2d2b6c783d2b711
Sollumz_RDR  -> 4f9d10d14467f4e88dda577f997f3c16a8d0a14b
CodeWalker   -> 485d56bec00262ed7fa472261cce7bbc6202b96e
Reference sync complete.
```

Status: **PASS**.

This verifies that the owner-local research clone for CodeWalker resolved to the pinned commit. It does not promote CodeWalker into the reproducibility-authoritative build baseline.
