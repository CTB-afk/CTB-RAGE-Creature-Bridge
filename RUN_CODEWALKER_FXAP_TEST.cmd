@echo off
setlocal EnableExtensions EnableDelayedExpansion
title CTB FXAP - CodeWalker Test Launcher
cd /d "%~dp0"

set "PROJECT=%~dp0"
if "%PROJECT:~-1%"=="\" set "PROJECT=%PROJECT:~0,-1%"

set "GTAV=F:\games\Grand Theft Auto V"
set "MODS=%GTAV%\mods"
set "TESTDIR=%MODS%\CTB_FXAP_TEST"
set "SAMPLES=%PROJECT%\evidence\fxap-security-lab\samples"
set "MUTATIONS=%PROJECT%\artifacts\fxap-lab\verification-run\mutations"
set "IMPORTER=%PROJECT%\scripts\import-fxap-owner-samples.ps1"
set "VERIFY=%PROJECT%\scripts\verify-fxap-lab-v1.ps1"

echo ============================================================
echo  CTB FXAP - CODEWALKER TEST LAUNCHER
echo ============================================================
echo.

:: -----------------------------------------------------------------
:: 0) Elevate once. This avoids CodeWalker/import access denied errors.
:: -----------------------------------------------------------------
net session >nul 2>&1
if not "%errorlevel%"=="0" (
    echo [ADMIN] Administrator permission is required.
    echo [ADMIN] Requesting elevation...
    powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath '%~f0' -Verb RunAs -WorkingDirectory '%~dp0'"
    exit /b
)

echo [PASS] Running as Administrator.
echo.

:: -----------------------------------------------------------------
:: 1) Validate repository and owner samples.
:: -----------------------------------------------------------------
if not exist "%IMPORTER%" (
    echo [FAIL] Project script not found:
    echo        %IMPORTER%
    goto :fail
)

echo [1/5] Validating/importing owner samples...
powershell -NoProfile -ExecutionPolicy Bypass -File "%IMPORTER%"
if errorlevel 1 goto :fail

if not exist "%SAMPLES%\prop_cto_bonna_OPEN.ydr" goto :missing_samples
if not exist "%SAMPLES%\prop_cto_bonna_FXAP.ydr" goto :missing_samples
if not exist "%SAMPLES%\prop_cto_edgymint_FXAP.ydr" goto :missing_samples

:: -----------------------------------------------------------------
:: 2) Make sure the mutation corpus exists.
:: -----------------------------------------------------------------
echo.
echo [2/5] Checking mutation corpus...
if not exist "%MUTATIONS%\manifest.json" (
    echo [INFO] Mutation corpus missing. Generating it now...
    powershell -NoProfile -ExecutionPolicy Bypass -File "%VERIFY%"
    if errorlevel 1 goto :fail
)

set "MCOUNT=0"
for %%F in ("%MUTATIONS%\*.ydr") do (
    if exist "%%~fF" set /a MCOUNT+=1
)

if not "!MCOUNT!"=="18" (
    echo [INFO] Found !MCOUNT!/18 mutation YDR files. Regenerating...
    powershell -NoProfile -ExecutionPolicy Bypass -File "%VERIFY%"
    if errorlevel 1 goto :fail

    set "MCOUNT=0"
    for %%F in ("%MUTATIONS%\*.ydr") do (
        if exist "%%~fF" set /a MCOUNT+=1
    )
)

if not "!MCOUNT!"=="18" (
    echo [FAIL] Expected 18 mutation YDR files, found !MCOUNT!.
    goto :fail
)

echo [PASS] Mutation corpus: !MCOUNT!/18

:: -----------------------------------------------------------------
:: 3) Stage directly into a dedicated GTA V mods subfolder.
::    No drag/drop import is required.
:: -----------------------------------------------------------------
echo.
echo [3/5] Preparing CodeWalker staging folder...
if not exist "%MODS%" (
    echo [INFO] Creating GTA V mods directory:
    echo        %MODS%
    mkdir "%MODS%" >nul 2>&1
    if errorlevel 1 goto :mods_denied
)

if exist "%TESTDIR%" rmdir /s /q "%TESTDIR%"
mkdir "%TESTDIR%"
if errorlevel 1 goto :mods_denied

copy /y "%SAMPLES%\prop_cto_bonna_OPEN.ydr" "%TESTDIR%\00_OPEN_RSC7_prop_cto_bonna.ydr" >nul
if errorlevel 1 goto :mods_denied

copy /y "%SAMPLES%\prop_cto_bonna_FXAP.ydr" "%TESTDIR%\00_PROTECTED_FXAP_prop_cto_bonna.ydr" >nul
if errorlevel 1 goto :mods_denied

copy /y "%SAMPLES%\prop_cto_edgymint_FXAP.ydr" "%TESTDIR%\00_PEER_FXAP_prop_cto_edgymint.ydr" >nul
if errorlevel 1 goto :mods_denied

copy /y "%MUTATIONS%\*.ydr" "%TESTDIR%\" >nul
if errorlevel 1 goto :mods_denied

(
    echo CTB FXAP CODEWALKER TEST
    echo ========================
    echo.
    echo EXPECTED VIEW BEHAVIOR
    echo.
    echo 00_OPEN_RSC7_prop_cto_bonna.ydr
    echo   - Must be a normal RSC7 YDR.
    echo   - CodeWalker should be able to parse/view it.
    echo.
    echo 00_PROTECTED_FXAP_prop_cto_bonna.ydr
    echo 00_PEER_FXAP_prop_cto_edgymint.ydr
    echo mutation files 01..18
    echo   - These are FXAP/protected test inputs, not plain RSC7 YDR files.
    echo   - CodeWalker may show encrypted/invalid/blank. That is expected.
    echo   - CodeWalker alone does NOT prove runtime rejection.
    echo.
    echo IMPORTANT
    echo   The real V1.1 ACCEPT/REJECT test must run through the authorized
    echo   FXAP loader/FiveM runtime. CodeWalker is only a viewer/oracle.
) > "%TESTDIR%\00_README_TEST.txt"

:: -----------------------------------------------------------------
:: 4) Generate local evidence report.
:: -----------------------------------------------------------------
echo.
echo [4/5] Generating test report...
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ErrorActionPreference='Stop';" ^
  "$dir='%TESTDIR%';" ^
  "$out=Join-Path $dir 'CTB_CODEWALKER_TEST_REPORT.txt';" ^
  "$lines=New-Object System.Collections.Generic.List[string];" ^
  "$lines.Add('CTB FXAP CODEWALKER TEST REPORT');" ^
  "$lines.Add('Generated: '+(Get-Date -Format o));" ^
  "$lines.Add('Folder: '+$dir);" ^
  "$lines.Add('');" ^
  "Get-ChildItem -LiteralPath $dir -Filter '*.ydr' -File ^| Sort-Object Name ^| ForEach-Object {" ^
  "  $fs=[IO.File]::Open($_.FullName,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::ReadWrite);" ^
  "  try { $buf=New-Object byte[] 4; $n=$fs.Read($buf,0,4) } finally { $fs.Dispose() };" ^
  "  $magic=if($n -eq 4){[Text.Encoding]::ASCII.GetString($buf)}else{'SHORT'};" ^
  "  $sha=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant();" ^
  "  $lines.Add(('{0} | magic={1} | size={2} | sha256={3}' -f $_.Name,$magic,$_.Length,$sha));" ^
  "};" ^
  "$lines ^| Set-Content -LiteralPath $out -Encoding UTF8;" ^
  "Write-Host '[PASS] Report:' $out"
if errorlevel 1 goto :fail

echo.
echo [PASS] Files staged at:
echo        %TESTDIR%

:: -----------------------------------------------------------------
:: 5) Find and launch CodeWalker RPF Explorer elevated.
:: -----------------------------------------------------------------
echo.
echo [5/5] Locating CodeWalker...

set "CWEXE="

:: Prefer an already-running CodeWalker process; this is the most reliable path.
for /f "usebackq delims=" %%P in (`powershell -NoProfile -Command "$p=Get-Process -ErrorAction SilentlyContinue ^| Where-Object { $_.ProcessName -like 'CodeWalker*' } ^| Where-Object { $_.Path } ^| Select-Object -First 1 -ExpandProperty Path; if($p){$p}"`) do (
    if not defined CWEXE set "CWEXE=%%P"
)

:: Common explicit locations.
if not defined CWEXE if exist "%PROJECT%\CodeWalker.exe" set "CWEXE=%PROJECT%\CodeWalker.exe"
if not defined CWEXE if exist "F:\Project_and_myfile\app\CodeWalker\CodeWalker.exe" set "CWEXE=F:\Project_and_myfile\app\CodeWalker\CodeWalker.exe"
if not defined CWEXE if exist "F:\Project_and_myfile\app\CodeWalker\CodeWalker RPF Explorer.exe" set "CWEXE=F:\Project_and_myfile\app\CodeWalker\CodeWalker RPF Explorer.exe"
if not defined CWEXE if exist "%USERPROFILE%\Downloads\CodeWalker\CodeWalker.exe" set "CWEXE=%USERPROFILE%\Downloads\CodeWalker\CodeWalker.exe"
if not defined CWEXE if exist "%USERPROFILE%\Desktop\CodeWalker\CodeWalker.exe" set "CWEXE=%USERPROFILE%\Desktop\CodeWalker\CodeWalker.exe"

:: Focused recursive discovery only if needed.
if not defined CWEXE (
    for /f "usebackq delims=" %%P in (`powershell -NoProfile -Command "$roots=@('F:\Project_and_myfile\app','F:\games','%USERPROFILE%\Downloads','%USERPROFILE%\Desktop') ^| Where-Object { Test-Path -LiteralPath $_ -PathType Container }; foreach($r in $roots){$x=Get-ChildItem -LiteralPath $r -Filter 'CodeWalker.exe' -File -Recurse -ErrorAction SilentlyContinue ^| Select-Object -First 1 -ExpandProperty FullName; if($x){$x; break}}"`) do (
        if not defined CWEXE set "CWEXE=%%P"
    )
)

if defined CWEXE (
    echo [PASS] CodeWalker:
    echo        !CWEXE!
    echo.
    echo [LAUNCH] Opening RPF Explorer...
    start "" /d "%TESTDIR%" "!CWEXE!" explorer
) else (
    echo [WARN] CodeWalker.exe was not found automatically.
    echo [INFO] The test files are ready. Opening their folder instead.
    start "" explorer.exe "%TESTDIR%"
)

echo.
echo ============================================================
echo  READY
echo ============================================================
echo.
echo In CodeWalker RPF Explorer navigate to:
echo.
echo   GTA V ^> mods ^> CTB_FXAP_TEST
echo.
echo Start with:
echo   00_OPEN_RSC7_prop_cto_bonna.ydr
echo.
echo OPEN should parse/view as RSC7.
echo FXAP and mutation files may show encrypted/invalid/blank.
echo.
echo Report:
echo   %TESTDIR%\CTB_CODEWALKER_TEST_REPORT.txt
echo.
echo Press any key to close this launcher.
pause >nul
exit /b 0

:missing_samples
echo.
echo [FAIL] Owner samples are missing after import.
goto :fail

:mods_denied
echo.
echo [FAIL] Could not write to:
echo        %TESTDIR%
echo.
echo The launcher is already elevated, so check whether antivirus,
echo Controlled Folder Access, or a custom ACL is blocking this path.
goto :fail

:fail
echo.
echo ============================================================
echo  CTB FXAP CODEWALKER TEST FAILED
echo ============================================================
echo.
echo Press any key to close.
pause >nul
exit /b 1
