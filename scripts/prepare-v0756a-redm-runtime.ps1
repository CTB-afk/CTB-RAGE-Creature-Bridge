[CmdletBinding()]
param(
    [string]$RepoRoot,
    [string]$OfflineJson,
    [string]$SeedBoneMapJson,
    [string]$YcdDirectory,
    [string]$ServerDataRoot = 'F:\CTB-RedM-Lab\server-data',
    [switch]$NoDeploy
)

$ErrorActionPreference = 'Stop'

$scriptPath = $MyInvocation.MyCommand.Path
if ([string]::IsNullOrWhiteSpace($scriptPath)) { throw 'Cannot resolve this preparation script path.' }
$scriptDir = Split-Path -Parent $scriptPath
if ([string]::IsNullOrWhiteSpace($RepoRoot)) {
    $RepoRoot = (Resolve-Path (Join-Path $scriptDir '..')).Path
}
else {
    $RepoRoot = (Resolve-Path -LiteralPath $RepoRoot).Path
}

$ExpectedKitSha = 'ac6b2e3156eb2fffeecd9dc08335b07c832d013c0e69290980e3602b676b3d79'
$PartNames = @(
    'CTB-RedM-v0.7.56A-GATE34-kit.b64.part00',
    'CTB-RedM-v0.7.56A-GATE34-kit.b64.part01',
    'CTB-RedM-v0.7.56A-GATE34-kit.b64.part02',
    'CTB-RedM-v0.7.56A-GATE34-kit.b64.part03',
    'CTB-RedM-v0.7.56A-GATE34-kit.b64.part04',
    'CTB-RedM-v0.7.56A-GATE34-kit.b64.part05'
)

function Reconstruct-RuntimeKit {
    param([string]$PartsRoot,[string]$KitZip)

    $base64 = New-Object System.Text.StringBuilder
    foreach ($name in $PartNames) {
        $part = Join-Path $PartsRoot $name
        if (-not (Test-Path -LiteralPath $part -PathType Leaf)) { throw "Runtime kit part missing: $part" }
        [void]$base64.Append((Get-Content -LiteralPath $part -Raw).Trim())
    }

    try {
        $bytes = [Convert]::FromBase64String($base64.ToString())
    }
    catch {
        throw "Runtime kit base64 decode failed: $($_.Exception.Message)"
    }

    [System.IO.File]::WriteAllBytes($KitZip, $bytes)
}

$partsRoot = Join-Path $RepoRoot 'snapshots\redm-lab-v0.7.56A'
$workRoot = Join-Path $RepoRoot '.repro\v0.7.56A\redm-runtime-kit'
if (Test-Path -LiteralPath $workRoot) { Remove-Item -LiteralPath $workRoot -Recurse -Force }
New-Item -ItemType Directory -Path $workRoot -Force | Out-Null
$kitZip = Join-Path $workRoot 'CTB-RedM-v0.7.56A-GATE34-kit.zip'

Reconstruct-RuntimeKit -PartsRoot $partsRoot -KitZip $kitZip

$actualKitSha = (Get-FileHash -Algorithm SHA256 -LiteralPath $kitZip).Hash.ToLowerInvariant()
if ($actualKitSha -ne $ExpectedKitSha) { throw "Runtime kit SHA mismatch: $actualKitSha" }

$expanded = Join-Path $workRoot 'expanded'
New-Item -ItemType Directory -Path $expanded -Force | Out-Null
Expand-Archive -LiteralPath $kitZip -DestinationPath $expanded -Force

$verify = Join-Path $expanded 'tooling\verify-runtime-source.ps1'
$inner = Join-Path $expanded 'tooling\prepare-runtime.ps1'
$resourceRoot = Join-Path $expanded 'resource'
if (-not (Test-Path -LiteralPath $verify -PathType Leaf)) { throw "Runtime verifier missing from kit: $verify" }
if (-not (Test-Path -LiteralPath $inner -PathType Leaf)) { throw "Runtime prepare tool missing from kit: $inner" }

& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $verify -RepoRoot $RepoRoot -ResourceRoot $resourceRoot
if ($LASTEXITCODE -ne 0) { throw "v0.7.56A runtime source gate failed with exit code $LASTEXITCODE" }

if (-not $NoDeploy) {
    $serverCfg = Join-Path $ServerDataRoot 'server.cfg'
    if (-not (Test-Path -LiteralPath $serverCfg -PathType Leaf)) {
        throw "Refusing deploy because server.cfg was not found: $serverCfg"
    }
}

$args = @('-NoProfile','-ExecutionPolicy','Bypass','-File',$inner,'-RepoRoot',$RepoRoot,'-ServerDataRoot',$ServerDataRoot)
if (-not [string]::IsNullOrWhiteSpace($OfflineJson)) { $args += @('-OfflineJson',$OfflineJson) }
if (-not [string]::IsNullOrWhiteSpace($SeedBoneMapJson)) { $args += @('-SeedBoneMapJson',$SeedBoneMapJson) }
if (-not [string]::IsNullOrWhiteSpace($YcdDirectory)) { $args += @('-YcdDirectory',$YcdDirectory) }
if ($NoDeploy) { $args += '-NoDeploy' }

& powershell.exe @args
if ($LASTEXITCODE -ne 0) { throw "v0.7.56A runtime preparation failed with exit code $LASTEXITCODE" }
