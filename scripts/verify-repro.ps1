[CmdletBinding()]
param(
    [string]$CodeXArchive
)

$ErrorActionPreference = "Stop"
$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))

function Assert-Sha256([string]$Path, [string]$Expected) {
    if (-not (Test-Path -LiteralPath $Path)) {
        throw "Missing file: $Path"
    }
    $actual = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actual -ne $Expected.ToLowerInvariant()) {
        throw "SHA-256 mismatch for $Path; Expected: $Expected; Actual: $actual"
    }
    Write-Host "[PASS] SHA-256 $Path"
}

$dotnet = (& dotnet --version 2>$null)
if ($LASTEXITCODE -ne 0) {
    throw "dotnet SDK was not found."
}
if ($dotnet.Trim() -ne "10.0.401") {
    throw "Wrong dotnet SDK. Expected 10.0.401, got $dotnet"
}
Write-Host "[PASS] dotnet SDK 10.0.401"

Assert-Sha256 (Join-Path $RepoRoot "patches\v0.7.45\creaturebridge.full-source.patch.part00") "746dc6847ea24b7b7b950a215b75a4339a1876e48215fe756bcfa5a4c7da52e7"
Assert-Sha256 (Join-Path $RepoRoot "patches\v0.7.45\creaturebridge.full-source.patch.part01") "5b2fdd96166e1334007a852b3efe5524c60d3964929ffb9671cd85e9a5fbdaad"
Assert-Sha256 (Join-Path $RepoRoot "patches\v0.7.46\creaturebridge.incremental.patch") "07d454c5eb2cdc8334f7038ccda97d7ac4b4277aab732d3edb536ed1513dd244"

if (-not [string]::IsNullOrWhiteSpace($CodeXArchive)) {
    Assert-Sha256 $CodeXArchive "33a5d1428423e31ed24e6b07c301a0d5ffc0ce1dafda7967ec2165409527f34b"
}
else {
    Write-Host "[INFO] CodeX archive hash not checked. Pass -CodeXArchive <path> to verify it."
}

Write-Host "[PASS] CTB reproducibility prerequisites verified."
