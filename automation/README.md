# CTB Local Autopilot

Local **fail-closed pull / gate / build / Golden Deer runner** for CTB RAGE Creature Bridge.

It is designed for the owner's Windows machine where CodeX, RDR2 and GTA V are installed.

## Automatic pipeline

Each run performs:

```text
single-instance lock
 -> verify clean Git tree
 -> switch to active branch if needed
 -> git fetch
 -> git pull --ff-only
 -> read repro/BUILD_MANIFEST.json
 -> discover current checkpoint / gate / manifest
 -> run checkpoint pre-build gate
 -> reconstruct canonical EngineBuild
 -> non-interactive CodeX + EngineHost build
 -> verify EngineHost commands
 -> run Golden Deer weight-preflight
 -> find the checkpoint's expected JSON artifact
 -> validate frozen safety fields
 -> write machine-readable summary + state + logs
```

If a stage fails, the run stops immediately.

Autopilot never:

- runs `git reset --hard`;
- auto-stashes owner changes;
- force-pushes;
- merges branches;
- changes scientific thresholds;
- promotes alternate BoneId mappings;
- enables production RSC7 bake.

## Current default machine paths

```text
CodeX:
F:\Project_and_myfile\app\CodeX-main

RDR2:
F:\SteamLibrary\steamapps\common\Red Dead Redemption 2

GTA V:
F:\games\Grand Theft Auto V
```

To override these without modifying tracked files, create:

`automation/autopilot.local.json`

This local file is ignored by Git.

Example:

```json
{
  "codeXRoot": "D:\\CodeX-main",
  "rdr2Root": "D:\\Games\\Red Dead Redemption 2",
  "gta5Root": "D:\\Games\\Grand Theft Auto V",
  "runOnlyWhenScientificFingerprintChanges": true,
  "keepLooseDiagnostics": true
}
```

## Run once

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\automation\ctb-autopilot.ps1
```

Force a rerun even when the same HEAD/checkpoint already passed:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\automation\ctb-autopilot.ps1 -ForceRun
```

## Keep it running automatically

Install a Windows Scheduled Task once:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\automation\install-autopilot-task.ps1
```

Default behavior after installation:

- run at Windows logon;
- check every 15 minutes;
- if the current scientific checkpoint fingerprint already passed, exit quickly;
- if scientific inputs changed (patch/gate/reconstruction/dependency pin), run the full pipeline; documentation-only commits do not force a heavy rerun.

Custom interval:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\automation\install-autopilot-task.ps1 -EveryMinutes 30
```

Remove the task:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\automation\uninstall-autopilot-task.ps1
```

## Runtime output

Local runtime data is written under:

`.autopilot/`

Important files:

- `.autopilot/state.json` — last run state;
- `.autopilot/runs/<timestamp>/autopilot.log` — full transcript;
- `.autopilot/runs/<timestamp>/summary.json` — machine-readable result;
- `.autopilot/runs/<timestamp>/golden-deer/` — preflight and research artifacts;
- `.autopilot/work/<checkpoint>/` — reconstructed canonical EngineBuild.

## Meaning of success

Autopilot success means:

```text
checkpoint gate PASS
+
build PASS
+
Golden Deer process PASS
+
expected checkpoint artifact produced
+
frozen safety contract preserved
```

It does not automatically prove the scientific hypothesis and cannot authorize production RSC7 bake by itself.
