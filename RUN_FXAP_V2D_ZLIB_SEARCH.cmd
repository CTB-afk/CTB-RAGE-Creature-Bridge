@echo off
setlocal EnableExtensions
title CTB FXAP - V2D Zlib Parameter Search
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run-fxap-v2d-zlib-search.ps1"
set "RC=%errorlevel%"
echo.
if "%RC%"=="0" (
  echo ============================================================
  echo  CTB FXAP V2D ZLIB SEARCH COMPLETE
  echo ============================================================
) else (
  echo ============================================================
  echo  CTB FXAP V2D FAILED - EXIT %RC%
  echo ============================================================
)
echo.
echo Press any key to close.
pause >nul
exit /b %RC%
