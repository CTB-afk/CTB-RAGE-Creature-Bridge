[CmdletBinding()]
param(
    [ValidateSet("v0.7.45", "v0.7.46")]
    [string]$Checkpoint = "v0.7.45",
    [string]$OutputRoot
)

$ErrorActionPreference = "Stop"

$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $OutputRoot = Join-Path $RepoRoot (".repro\" + $Checkpoint)
}
$OutputRoot = [System.IO.Path]::GetFullPath($OutputRoot)

function Assert-Sha256([string]$Path, [string]$Expected) {
    if (-not (Test-Path -LiteralPath $Path)) {
        throw "Missing file: $Path"
    }
    $actual = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actual -ne $Expected.ToLowerInvariant()) {
        throw "SHA-256 mismatch for $Path; Expected: $Expected; Actual: $actual"
    }
}

if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    throw "git is required to reconstruct the EngineBuild source."
}

$Part0 = Join-Path $RepoRoot "patches\v0.7.45\creaturebridge.full-source.patch.part00"
$Part1 = Join-Path $RepoRoot "patches\v0.7.45\creaturebridge.full-source.patch.part01"

Assert-Sha256 $Part0 "746dc6847ea24b7b7b950a215b75a4339a1876e48215fe756bcfa5a4c7da52e7"
Assert-Sha256 $Part1 "5b2fdd96166e1334007a852b3efe5524c60d3964929ffb9671cd85e9a5fbdaad"

$FullPatch = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0745-" + [Guid]::NewGuid().ToString("N") + ".patch")
try {
    $stream = New-Object System.IO.MemoryStream
    try {
        foreach ($part in @($Part0, $Part1)) {
            $bytes = [System.IO.File]::ReadAllBytes($part)
            $stream.Write($bytes, 0, $bytes.Length)
        }
        [System.IO.File]::WriteAllBytes($FullPatch, $stream.ToArray())
    }
    finally {
        $stream.Dispose()
    }

    Assert-Sha256 $FullPatch "254ba75936f7b170f03561e474c644aab43f084fb1ef78debfd774c5d71dd810"

    if (Test-Path -LiteralPath $OutputRoot) {
        Remove-Item -LiteralPath $OutputRoot -Recurse -Force
    }
    New-Item -ItemType Directory -Path $OutputRoot -Force | Out-Null

    Push-Location $OutputRoot
    try {
        git init -q
        git apply --check $FullPatch
        git apply $FullPatch

        if ($Checkpoint -eq "v0.7.46") {
            $Incremental = Join-Path $RepoRoot "patches\v0.7.46\creaturebridge.incremental.patch"
            Assert-Sha256 $Incremental "07d454c5eb2cdc8334f7038ccda97d7ac4b4277aab732d3edb536ed1513dd244"
            git apply --check $Incremental
            git apply $Incremental
        }
    }
    finally {
        Pop-Location
    }

    $gitDir = Join-Path $OutputRoot ".git"
    if (Test-Path -LiteralPath $gitDir) {
        Remove-Item -LiteralPath $gitDir -Recurse -Force
    }

    Write-Host "[CTB] Reconstructed $Checkpoint EngineBuild source."
    Write-Host "[CTB] Output: $OutputRoot"
    Write-Host "[CTB] Next: run BUILD_ENGINE.bat and point it at the pinned CodeX source snapshot."
}
finally {
    if (Test-Path -LiteralPath $FullPatch) {
        Remove-Item -LiteralPath $FullPatch -Force
    }
}
