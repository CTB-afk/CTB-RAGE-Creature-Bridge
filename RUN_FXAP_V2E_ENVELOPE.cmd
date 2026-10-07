@echo off
setlocal EnableExtensions
title CTB FXAP - V2E Crypto Envelope
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run-fxap-v2e-envelope.ps1"
set "RC=%errorlevel%"
echo.
if "%RC%"=="0" (
  echo ============================================================
  echo  CTB FXAP V2E COMPLETE
  echo ============================================================
) else (
  echo ============================================================
  echo  CTB FXAP V2E FAILED - EXIT %RC%
  echo ============================================================
)
echo.
echo Press any key to close.
pause >nul
exit /b %RC%
