@echo off
setlocal EnableExtensions
title CTB FXAP - V2C Chunked Transform
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run-fxap-v2c-chunked.ps1"
set "RC=%errorlevel%"
echo.
if "%RC%"=="0" (
  echo ============================================================
  echo  CTB FXAP V2C CHUNKED ANALYSIS COMPLETE
  echo ============================================================
) else (
  echo ============================================================
  echo  CTB FXAP V2C FAILED - EXIT %RC%
  echo ============================================================
)
echo.
echo Press any key to close.
pause >nul
exit /b %RC%
