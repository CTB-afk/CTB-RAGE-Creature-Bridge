@echo off
setlocal
cd /d "%~dp0"
title CTB RAGE Creature Bridge Tester
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0CTB-CreatureBridge-Tester.ps1"
if errorlevel 1 (
  echo.
  echo The tester exited with an error. Press any key to close.
  pause >nul
)
endlocal
