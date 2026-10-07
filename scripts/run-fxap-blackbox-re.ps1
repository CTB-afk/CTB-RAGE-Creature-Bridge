param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$openRoot = 'F:\Project_and_myfile\Keymaster Upload\urban_prop_cto'
$protectedRoot = 'F:\fivem(standalone)\urban_prop_cto'
$buildScript = Join-Path $repoRoot 'tools\CTB-FXAP-Lab\BUILD.ps1'
$runScript = Join-Path $repoRoot 'tools\CTB-FXAP-Lab\RUN.ps1'
$out = Join-Path $repoRoot 'artifacts\fxap-lab\v2-blackbox-corpus'
$oracle = Join-Path $repoRoot 'artifacts\fxap-lab\codex-oracle\CTB-FXAP-CodeXOracle.exe'

Write-Host '============================================================' -ForegroundColor DarkCyan
Write-Host ' CTB FXAP - V2 BLACK-BOX REVERSE ENGINEERING' -ForegroundColor Cyan
Write-Host '============================================================' -ForegroundColor DarkCyan

if (-not (Test-Path -LiteralPath $openRoot -PathType Container)) { throw "OPEN root not found: $openRoot" }
if (-not (Test-Path -LiteralPath $protectedRoot -PathType Container)) { throw "Protected root not found: $protectedRoot" }

Write-Host '[1/2] Building CTB-FXAP-Lab + CodeX oracle...' -ForegroundColor Cyan
& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithCodeX
if ($LASTEXITCODE -ne 0) { throw "Build gate failed: $LASTEXITCODE" }

Write-Host '[2/2] Running full black-box corpus analysis...' -ForegroundColor Cyan
& $runScript corpus --open-root $openRoot --protected-root $protectedRoot --codex-oracle $oracle --output $out
if ($LASTEXITCODE -ne 0) { throw "Corpus analysis failed: $LASTEXITCODE" }

Write-Host '[PASS] V2 black-box corpus report generated.' -ForegroundColor Green
Write-Host "JSON: $out\fxap-blackbox-corpus.json" -ForegroundColor Green
Write-Host "MD  : $out\fxap-blackbox-corpus.md" -ForegroundColor Green
Start-Process explorer.exe -ArgumentList ('"{0}"' -f $out)
