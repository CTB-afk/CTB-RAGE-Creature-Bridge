@echo off
setlocal
cd /d "%~dp0"
title CTB RAGE Creature Bridge Tester

rem v0.2.1 hotfix: repair the PowerShell 5.1 parser issue from "$game:" before launch.
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -Command "$p=Join-Path '%~dp0' 'CTB-CreatureBridge-Tester.ps1'; $s=[IO.File]::ReadAllText($p); $s=$s.Replace('Add-Log \"Scanning $game: $folder\"','Add-Log \"Scanning ${game}: $folder\"'); [IO.File]::WriteAllText($p,$s,(New-Object System.Text.UTF8Encoding($false)))"

powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0CTB-CreatureBridge-Tester.ps1"
if errorlevel 1 (
  echo.
  echo The tester exited with an error. Press any key to close.
  pause >nul
)
endlocal
