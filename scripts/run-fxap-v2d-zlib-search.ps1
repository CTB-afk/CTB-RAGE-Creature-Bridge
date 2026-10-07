param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$openRoot = 'F:\Project_and_myfile\Keymaster Upload\urban_prop_cto'
$protectedRoot = 'F:\fivem(standalone)\urban_prop_cto'
$pyScript = Join-Path $repoRoot 'scripts\fxap_v2d_zlib_profile_search.py'
$out = Join-Path $repoRoot 'artifacts\fxap-lab\v2d-zlib-profile-search'

Write-Host '============================================================' -ForegroundColor DarkCyan
Write-Host ' CTB FXAP - V2D ZLIB PARAMETER SEARCH' -ForegroundColor Cyan
Write-Host '============================================================' -ForegroundColor DarkCyan

if (-not (Test-Path -LiteralPath $openRoot -PathType Container)) { throw "OPEN root not found: $openRoot" }
if (-not (Test-Path -LiteralPath $protectedRoot -PathType Container)) { throw "Protected root not found: $protectedRoot" }
if (-not (Test-Path -LiteralPath $pyScript -PathType Leaf)) { throw "V2D Python analyzer not found: $pyScript" }

$python = $null
$pythonArgs = @()

$py = Get-Command py.exe -ErrorAction SilentlyContinue
if ($py) {
    $python = $py.Source
    $pythonArgs = @('-3')
}
else {
    $pythonCmd = Get-Command python.exe -ErrorAction SilentlyContinue
    if ($pythonCmd) {
        $python = $pythonCmd.Source
    }
}

if (-not $python) {
    throw 'Python 3 was not found. Expected py.exe or python.exe.'
}

New-Item -ItemType Directory -Force -Path $out | Out-Null

Write-Host "[PASS] Python: $python" -ForegroundColor Green
Write-Host '[INFO] This search is CPU-heavy and may take a few minutes.' -ForegroundColor Yellow

$argsList = @()
$argsList += $pythonArgs
$argsList += @(
    $pyScript,
    '--open-root', $openRoot,
    '--protected-root', $protectedRoot,
    '--output', $out
)

& $python @argsList
if ($LASTEXITCODE -ne 0) {
    throw "V2D zlib search failed with exit code $LASTEXITCODE"
}

Write-Host ''
Write-Host '[PASS] V2D zlib parameter report generated.' -ForegroundColor Green
Write-Host "JSON: $out\fxap-v2d-zlib-search.json" -ForegroundColor Green
Write-Host "MD  : $out\fxap-v2d-zlib-search.md" -ForegroundColor Green
Start-Process explorer.exe -ArgumentList ('"{0}"' -f $out)
