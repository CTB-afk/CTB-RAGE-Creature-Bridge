param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$protectedRoot = 'F:\fivem(standalone)\urban_prop_cto'
$v2d = Join-Path $repoRoot 'artifacts\fxap-lab\v2d-zlib-profile-search\fxap-v2d-zlib-search.json'
$pyScript = Join-Path $repoRoot 'scripts\fxap_v2e_crypto_envelope.py'
$out = Join-Path $repoRoot 'artifacts\fxap-lab\v2e-crypto-envelope'

Write-Host '============================================================' -ForegroundColor DarkCyan
Write-Host ' CTB FXAP - V2E CRYPTO ENVELOPE / MODEL DISCRIMINATOR' -ForegroundColor Cyan
Write-Host '============================================================' -ForegroundColor DarkCyan

$py = Get-Command py.exe -ErrorAction SilentlyContinue
$python = $null
$prefix = @()
if ($py) {
    $python = $py.Source
    $prefix = @('-3')
}
else {
    $p = Get-Command python.exe -ErrorAction SilentlyContinue
    if ($p) { $python = $p.Source }
}
if (-not $python) { throw 'Python 3 not found.' }
if (-not (Test-Path -LiteralPath $v2d -PathType Leaf)) { throw "V2D report not found: $v2d" }

New-Item -ItemType Directory -Force -Path $out | Out-Null

$argsList = @()
$argsList += $prefix
$argsList += @(
    $pyScript,
    '--protected-root', $protectedRoot,
    '--v2d-json', $v2d,
    '--output', $out
)

& $python @argsList
if ($LASTEXITCODE -ne 0) { throw "V2E failed with exit code $LASTEXITCODE" }

Write-Host ''
Write-Host '[PASS] V2E report generated.' -ForegroundColor Green
Write-Host "JSON: $out\fxap-v2e-envelope.json" -ForegroundColor Green
Write-Host "MD  : $out\fxap-v2e-envelope.md" -ForegroundColor Green
Start-Process explorer.exe -ArgumentList ('"{0}"' -f $out)
