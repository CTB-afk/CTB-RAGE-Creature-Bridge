[CmdletBinding()]
param(
    [string]$CodeXArchive
)

$ErrorActionPreference = "Stop"
$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))

function Get-GitBlobBytes([string]$GitPath) {
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = "git"
    $psi.Arguments = "-C `"$RepoRoot`" cat-file blob HEAD:$GitPath"
    $psi.UseShellExecute = $false
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.CreateNoWindow = $true

    $process = New-Object System.Diagnostics.Process
    $process.StartInfo = $psi
    [void]$process.Start()

    $memory = New-Object System.IO.MemoryStream
    $process.StandardOutput.BaseStream.CopyTo($memory)
    $stderr = $process.StandardError.ReadToEnd()
    $process.WaitForExit()

    if ($process.ExitCode -ne 0) {
        throw "git cat-file failed for $GitPath : $stderr"
    }

    return $memory.ToArray()
}

function Ensure-TrailingLf([byte[]]$Bytes) {
    if ($Bytes.Length -gt 0 -and $Bytes[$Bytes.Length - 1] -eq 10) {
        return $Bytes
    }

    $result = New-Object byte[] ($Bytes.Length + 1)
    if ($Bytes.Length -gt 0) {
        [Array]::Copy($Bytes, 0, $result, 0, $Bytes.Length)
    }
    $result[$result.Length - 1] = 10
    return $result
}

function Join-ByteArrays([byte[]]$A, [byte[]]$B) {
    $result = New-Object byte[] ($A.Length + $B.Length)
    [Array]::Copy($A, 0, $result, 0, $A.Length)
    [Array]::Copy($B, 0, $result, $A.Length, $B.Length)
    return $result
}

function Get-BytesSha256([byte[]]$Bytes) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        return ([System.BitConverter]::ToString($sha.ComputeHash($Bytes))).Replace("-", "").ToLowerInvariant()
    }
    finally {
        $sha.Dispose()
    }
}

function Assert-BytesSha256([byte[]]$Bytes, [string]$Expected, [string]$Label) {
    $actual = Get-BytesSha256 $Bytes
    if ($actual -ne $Expected.ToLowerInvariant()) {
        throw "SHA-256 mismatch for $Label; Expected: $Expected; Actual: $actual"
    }
    Write-Host "[PASS] SHA-256 $Label = $actual"
}

function Assert-FileSha256([string]$Path, [string]$Expected) {
    if (-not (Test-Path -LiteralPath $Path)) {
        throw "Missing file: $Path"
    }

    $actual = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actual -ne $Expected.ToLowerInvariant()) {
        throw "SHA-256 mismatch for $Path; Expected: $Expected; Actual: $actual"
    }
    Write-Host "[PASS] SHA-256 $Path"
}

if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    throw "git is required."
}

$dotnet = (& dotnet --version 2>$null)
if ($LASTEXITCODE -ne 0) {
    throw "dotnet SDK was not found."
}
if ($dotnet.Trim() -ne "10.0.401") {
    throw "Wrong dotnet SDK. Expected 10.0.401, got $dotnet"
}
Write-Host "[PASS] dotnet SDK 10.0.401"

$part0Raw = Get-GitBlobBytes "patches/v0.7.45/creaturebridge.full-source.patch.part00"
$part1Raw = Get-GitBlobBytes "patches/v0.7.45/creaturebridge.full-source.patch.part01"
$part0Canonical = Ensure-TrailingLf $part0Raw
$part1Canonical = Ensure-TrailingLf $part1Raw

Assert-BytesSha256 $part0Canonical "746dc6847ea24b7b7b950a215b75a4339a1876e48215fe756bcfa5a4c7da52e7" "v0.7.45 canonical part00"
Assert-BytesSha256 $part1Canonical "5b2fdd96166e1334007a852b3efe5524c60d3964929ffb9671cd85e9a5fbdaad" "v0.7.45 canonical part01"

$fullPatch = Join-ByteArrays $part0Canonical $part1Canonical
Assert-BytesSha256 $fullPatch "254ba75936f7b170f03561e474c644aab43f084fb1ef78debfd774c5d71dd810" "v0.7.45 canonical full-source patch"

$incrementalRaw = Get-GitBlobBytes "patches/v0.7.46/creaturebridge.incremental.patch"
$incrementalCanonical = Ensure-TrailingLf $incrementalRaw
Assert-BytesSha256 $incrementalCanonical "07d454c5eb2cdc8334f7038ccda97d7ac4b4277aab732d3edb536ed1513dd244" "v0.7.46 canonical incremental patch"

if (-not [string]::IsNullOrWhiteSpace($CodeXArchive)) {
    Assert-FileSha256 $CodeXArchive "33a5d1428423e31ed24e6b07c301a0d5ffc0ce1dafda7967ec2165409527f34b"
}
else {
    Write-Host "[INFO] CodeX archive hash not checked. Pass -CodeXArchive <path> to verify it."
}

Write-Host "[PASS] CTB reproducibility prerequisites verified from raw committed Git blobs."
