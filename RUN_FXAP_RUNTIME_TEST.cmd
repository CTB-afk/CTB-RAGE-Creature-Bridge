@echo off
setlocal EnableExtensions
title CTB FXAP - Runtime Mutation Gate
cd /d "%~dp0"

net session >nul 2>&1
if not "%errorlevel%"=="0" (
    echo [ADMIN] Requesting Administrator permission...
    powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath '%~f0' -Verb RunAs -WorkingDirectory '%~dp0'"
    exit /b
)

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run-fxap-runtime-mutation-gate.ps1"
set "RC=%errorlevel%"

echo.
if "%RC%"=="0" (
    echo ============================================================
    echo  CTB FXAP RUNTIME MUTATION GATE COMPLETE
    echo ============================================================
) else (
    echo ============================================================
    echo  CTB FXAP RUNTIME MUTATION GATE STOPPED - EXIT %RC%
    echo ============================================================
)

echo.
echo Press any key to close.
pause >nul
exit /b %RC%
