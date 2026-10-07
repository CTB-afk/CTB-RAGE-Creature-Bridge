@echo off
setlocal EnableExtensions
title CTB FXAP - V2B Pre-encryption Transform
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run-fxap-v2b-transform.ps1"
set "RC=%errorlevel%"
echo.
if "%RC%"=="0" (
  echo ============================================================
  echo  CTB FXAP V2B TRANSFORM ANALYSIS COMPLETE
  echo ============================================================
) else (
  echo ============================================================
  echo  CTB FXAP V2B FAILED - EXIT %RC%
  echo ============================================================
)
echo.
echo Press any key to close.
pause >nul
exit /b %RC%
