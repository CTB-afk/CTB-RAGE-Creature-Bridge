param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$openRoot = 'F:\Project_and_myfile\Keymaster Upload\urban_prop_cto'
$protectedRoot = 'F:\fivem(standalone)\urban_prop_cto'
$buildScript = Join-Path $repoRoot 'tools\CTB-FXAP-Lab\BUILD.ps1'
$runScript = Join-Path $repoRoot 'tools\CTB-FXAP-Lab\RUN.ps1'
$out = Join-Path $repoRoot 'artifacts\fxap-lab\v2b-pre-encryption-transform'

Write-Host '============================================================' -ForegroundColor DarkCyan
Write-Host ' CTB FXAP - V2B PRE-ENCRYPTION TRANSFORM' -ForegroundColor Cyan
Write-Host '============================================================' -ForegroundColor DarkCyan

Write-Host '[1/2] Building main CTB-FXAP-Lab...' -ForegroundColor Cyan
& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript
if ($LASTEXITCODE -ne 0) { throw "Build gate failed: $LASTEXITCODE" }

Write-Host '[2/2] Comparing recompression/transform size models...' -ForegroundColor Cyan
& $runScript transform --open-root $openRoot --protected-root $protectedRoot --output $out
if ($LASTEXITCODE -ne 0) { throw "Transform analysis failed: $LASTEXITCODE" }

Write-Host '[PASS] V2B transform report generated.' -ForegroundColor Green
Write-Host "JSON: $out\fxap-pre-encryption-transform.json" -ForegroundColor Green
Write-Host "MD  : $out\fxap-pre-encryption-transform.md" -ForegroundColor Green
Start-Process explorer.exe -ArgumentList ('"{0}"' -f $out)
