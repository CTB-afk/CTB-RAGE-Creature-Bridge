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

$ExpectedCompatFxManifestSha = '4f242288d01a4d2e26a0bfb1c4b48d03afd49f36907f239bb6f564559dfb2a15'
$ExpectedCompatRuntimeFingerprint = '304faf4e2d4c2da5c19bd87c3928eecfc496d4a328410f68c02400ec0c926aab'

function Apply-RedMManifestCompatibility {
    param([string]$ResourceRoot)

    $fxPath = Join-Path $ResourceRoot 'fxmanifest.lua'
    if (-not (Test-Path -LiteralPath $fxPath -PathType Leaf)) { throw "fxmanifest.lua missing: $fxPath" }

    $warning = "rdr3_warning 'I acknowledge that this is a prerelease build of RedM, and I am aware my resources *will* become incompatible once RedM ships.'"
    $fx = [System.IO.File]::ReadAllText($fxPath)

    if (-not $fx.Contains($warning)) {
        $gameLine = "game 'rdr3'`n"
        if (-not $fx.Contains($gameLine)) { throw "Cannot apply RedM manifest compatibility: game 'rdr3' LF line not found." }
        $fx = $fx.Replace($gameLine, $gameLine + "`n" + $warning + "`n")
    }

    $fx = $fx.Replace("version '0.7.56A-runtime-r1'", "version '0.7.56A-runtime-r2'")
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($fxPath, $fx, $utf8NoBom)

    $actual = (Get-FileHash -Algorithm SHA256 -LiteralPath $fxPath).Hash.ToLowerInvariant()
    if ($actual -ne $ExpectedCompatFxManifestSha) {
        throw "RedM compatibility fxmanifest SHA mismatch: $actual"
    }

    Write-Host "[PASS] RedM manifest compatibility applied: rdr3_warning present."
    Write-Host "[CTB] Compatibility fxmanifest SHA256: $actual"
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

Apply-RedMManifestCompatibility -ResourceRoot $resourceRoot

$verifyOutput = @(& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $verify -RepoRoot $RepoRoot -ResourceRoot $resourceRoot 2>&1)
$verifyExit = $LASTEXITCODE
$verifyOutput | ForEach-Object { Write-Host $_ }
if ($verifyExit -ne 0) { throw "v0.7.56A runtime source gate failed with exit code $verifyExit" }
$verifyText = ($verifyOutput | Out-String)
if (-not $verifyText.Contains($ExpectedCompatRuntimeFingerprint)) {
    throw "Runtime source fingerprint did not match compatibility-r2 expectation."
}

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
