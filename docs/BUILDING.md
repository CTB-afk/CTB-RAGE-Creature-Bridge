# Building and Testing

## Requirements

- Windows
- .NET SDK capable of building the current CodeX projects
- Local CodeX source tree containing:
  - `CodeX.Core`
  - `CodeX.Games.GTA5`
  - `CodeX.Games.RDR2`
- Installed RDR2 and GTA V for live archive tests

Current owner environment:

```text
CodeX: F:\Project_and_myfile\app\CodeX-main
RDR2: F:\SteamLibrary\steamapps\common\Red Dead Redemption 2
GTA5: F:\games\Grand Theft Auto V
.NET SDK: 10.0.401
CodeX project target: net7.0-windows
```

The .NET 7 EOL warning (`NETSDK1138`) is currently a warning, not the cause of the CreatureBridge build failures seen during development.

## Build from this repository

Use the repository overlay script:

```powershell
./tools/CTB-CreatureBridge.EngineHost/BUILD_WITH_CODEX.ps1 \
  -CodeXRoot "F:\Project_and_myfile\app\CodeX-main"
```

The script:

1. validates the CodeX source tree;
2. copies this repository's `src/CodeX.Games.CreatureBridge` into the CodeX tree;
3. copies the EngineHost tool;
4. rewrites the host project reference for the overlay location;
5. temporarily disables a known misplaced WinForms `AssetBrowser.cs` customization if detected;
6. publishes a self-contained win-x64 EngineHost;
7. restores the temporarily disabled CodeX file.

## Known local CodeX customization

The owner's source snapshot can contain:

`CodeX.Core\BuildSystem\AssetBrowser.cs`

with Forms-layer code (`namespace CodeX.Forms.Explorer`). This breaks the headless `CodeX.Core` build. The CTB build helper temporarily moves it out of the compile path and always attempts to restore it afterward.

## EngineHost commands

Core commands developed through the milestones include:

```text
scan
compare
weight-preflight
```

Typical deer preflight uses both game installs and writes JSON diagnostics/candidates.

## Validation rule

Do not mark a source checkpoint as verified just because the C# looks correct.

Required progression:

```text
source change
 -> local CodeX compile
 -> EngineHost generated
 -> deer preflight
 -> inspect JSON/log quality gates
 -> inspect generated RSC7 candidate in CodeWalker/runtime
 -> only then mark verified
```

## Current checkpoint

Do not maintain live version numbers in this build guide.

Before building, read:

1. `AGENT.MD`
2. `docs/CURRENT_HANDOFF.md`
3. `docs/CURRENT_STATUS.md`
4. the active checkpoint execution contract in `docs/checkpoints/`

The active checkpoint defines the required gate, build order, expected artifacts and verification state.
