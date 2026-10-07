@echo off
setlocal EnableExtensions
title CTB FXAP - V2 Black-box Reverse Engineering
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run-fxap-blackbox-re.ps1"
set "RC=%errorlevel%"
echo.
if "%RC%"=="0" (
  echo ============================================================
  echo  CTB FXAP V2 BLACK-BOX PASS - REPORT GENERATED
  echo ============================================================
) else (
  echo ============================================================
  echo  CTB FXAP V2 BLACK-BOX FAILED - EXIT %RC%
  echo ============================================================
)
echo.
echo Press any key to close.
pause >nul
exit /b %RC%
