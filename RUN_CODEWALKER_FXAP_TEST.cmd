@echo off
setlocal EnableExtensions
title CTB FXAP - CodeWalker Test Launcher
cd /d "%~dp0"

net session >nul 2>&1
if not "%errorlevel%"=="0" (
    echo [ADMIN] Requesting Administrator permission...
    powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath '%~f0' -Verb RunAs -WorkingDirectory '%~dp0'"
    exit /b
)

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run-codewalker-fxap-test.ps1" -RepoRoot "%~dp0"
set "RC=%errorlevel%"

echo.
if "%RC%"=="0" (
    echo ============================================================
    echo  CTB FXAP CODEWALKER TEST READY
    echo ============================================================
) else (
    echo ============================================================
    echo  CTB FXAP CODEWALKER TEST FAILED - EXIT %RC%
    echo ============================================================
)

echo.
echo Press any key to close this launcher.
pause >nul
exit /b %RC%
