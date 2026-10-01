[CmdletBinding()]
param(
    [ValidateSet("v0.7.45", "v0.7.46", "v0.7.47", "v0.7.48", "v0.7.49", "v0.7.50", "v0.7.51", "v0.7.52", "v0.7.53", "v0.7.54", "v0.7.55", "v0.7.56A")]
    [string]$Checkpoint = "v0.7.45",
    [string]$OutputRoot
)

$ErrorActionPreference = "Stop"

$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $OutputRoot = Join-Path $RepoRoot (".repro\" + $Checkpoint)
}
$OutputRoot = [System.IO.Path]::GetFullPath($OutputRoot)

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
}

if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    throw "git is required to reconstruct the EngineBuild source."
}

$part0 = Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.45/creaturebridge.full-source.patch.part00")
$part1 = Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.45/creaturebridge.full-source.patch.part01")

Assert-BytesSha256 $part0 "746dc6847ea24b7b7b950a215b75a4339a1876e48215fe756bcfa5a4c7da52e7" "v0.7.45 canonical part00"
Assert-BytesSha256 $part1 "5b2fdd96166e1334007a852b3efe5524c60d3964929ffb9671cd85e9a5fbdaad" "v0.7.45 canonical part01"

$fullPatchBytes = Join-ByteArrays $part0 $part1
Assert-BytesSha256 $fullPatchBytes "254ba75936f7b170f03561e474c644aab43f084fb1ef78debfd774c5d71dd810" "v0.7.45 canonical full-source patch"

$FullPatch = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0745-" + [Guid]::NewGuid().ToString("N") + ".patch")
$IncrementalPatch = $null
$IncrementalPatch47 = $null
$IncrementalPatch48 = $null
$IncrementalPatch49 = $null
$IncrementalPatch50 = $null
$IncrementalPatch51 = $null
$IncrementalPatch52 = $null
$IncrementalPatch53 = $null
$IncrementalPatch54 = $null
$IncrementalPatch55 = $null
$IncrementalPatch56A = $null

try {
    [System.IO.File]::WriteAllBytes($FullPatch, $fullPatchBytes)

    if (Test-Path -LiteralPath $OutputRoot) {
        Remove-Item -LiteralPath $OutputRoot -Recurse -Force
    }
    New-Item -ItemType Directory -Path $OutputRoot -Force | Out-Null

    Push-Location $OutputRoot
    try {
        git init -q
        git config core.autocrlf false
        git config core.eol lf
        git config core.safecrlf false

        git apply --check --whitespace=nowarn $FullPatch
        if ($LASTEXITCODE -ne 0) { throw "v0.7.45 git apply --check failed." }
        git apply --whitespace=nowarn $FullPatch
        if ($LASTEXITCODE -ne 0) { throw "v0.7.45 git apply failed." }

        if ($Checkpoint -in @("v0.7.46", "v0.7.47", "v0.7.48", "v0.7.49", "v0.7.50", "v0.7.51", "v0.7.52", "v0.7.53", "v0.7.54", "v0.7.55", "v0.7.56A")) {
            $incrementalBytes = Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.46/creaturebridge.incremental.patch")
            Assert-BytesSha256 $incrementalBytes "57287261999c8db0be5eccf3d94e496e955ffb01bae0af54db44006becd2bc95" "v0.7.46 canonical incremental patch"

            $IncrementalPatch = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0746-" + [Guid]::NewGuid().ToString("N") + ".patch")
            [System.IO.File]::WriteAllBytes($IncrementalPatch, $incrementalBytes)

            git apply --check --whitespace=nowarn $IncrementalPatch
            if ($LASTEXITCODE -ne 0) { throw "v0.7.46 git apply --check failed." }
            git apply --whitespace=nowarn $IncrementalPatch
            if ($LASTEXITCODE -ne 0) { throw "v0.7.46 git apply failed." }
        }

        if ($Checkpoint -in @("v0.7.47", "v0.7.48", "v0.7.49", "v0.7.50", "v0.7.51", "v0.7.52", "v0.7.53", "v0.7.54", "v0.7.55", "v0.7.56A")) {
            $incremental47Bytes = Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.47/creaturebridge.incremental.patch")
            Assert-BytesSha256 $incremental47Bytes "c3b266fd4def4216bbe50574753ed602c5f3fc6e4fffd3e2bfbfeb4a96641213" "v0.7.47 canonical incremental patch"

            $IncrementalPatch47 = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0747-" + [Guid]::NewGuid().ToString("N") + ".patch")
            [System.IO.File]::WriteAllBytes($IncrementalPatch47, $incremental47Bytes)

            git apply --check --whitespace=nowarn $IncrementalPatch47
            if ($LASTEXITCODE -ne 0) { throw "v0.7.47 git apply --check failed." }
            git apply --whitespace=nowarn $IncrementalPatch47
            if ($LASTEXITCODE -ne 0) { throw "v0.7.47 git apply failed." }
        }

        if ($Checkpoint -in @("v0.7.48", "v0.7.49", "v0.7.50", "v0.7.51", "v0.7.52", "v0.7.53", "v0.7.54", "v0.7.55", "v0.7.56A")) {
            $incremental48Bytes = Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.48/creaturebridge.incremental.patch")
            Assert-BytesSha256 $incremental48Bytes "1feb4d369fc6799ebffe08136b0cace0cb6a294335f772417a41e7501e0b7b20" "v0.7.48 canonical incremental patch"

            $IncrementalPatch48 = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0748-" + [Guid]::NewGuid().ToString("N") + ".patch")
            [System.IO.File]::WriteAllBytes($IncrementalPatch48, $incremental48Bytes)

            git apply --check --whitespace=nowarn $IncrementalPatch48
            if ($LASTEXITCODE -ne 0) { throw "v0.7.48 git apply --check failed." }
            git apply --whitespace=nowarn $IncrementalPatch48
            if ($LASTEXITCODE -ne 0) { throw "v0.7.48 git apply failed." }
        }

        if ($Checkpoint -in @("v0.7.49", "v0.7.50", "v0.7.51", "v0.7.52", "v0.7.53", "v0.7.54", "v0.7.55", "v0.7.56A")) {
            $incremental49Bytes = Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.49/creaturebridge.incremental.patch")
            Assert-BytesSha256 $incremental49Bytes "703961d9b32023468eb2d7976c1f8dcacf4da6ee7cbc21348a1abbb407dcc0e9" "v0.7.49 canonical incremental patch"

            $IncrementalPatch49 = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0749-" + [Guid]::NewGuid().ToString("N") + ".patch")
            [System.IO.File]::WriteAllBytes($IncrementalPatch49, $incremental49Bytes)

            git apply --check --whitespace=nowarn $IncrementalPatch49
            if ($LASTEXITCODE -ne 0) { throw "v0.7.49 git apply --check failed." }
            git apply --whitespace=nowarn $IncrementalPatch49
            if ($LASTEXITCODE -ne 0) { throw "v0.7.49 git apply failed." }
        }

        if ($Checkpoint -in @("v0.7.50", "v0.7.51", "v0.7.52", "v0.7.53", "v0.7.54", "v0.7.55", "v0.7.56A")) {
            $incremental50Bytes = Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.50/creaturebridge.incremental.patch")
            Assert-BytesSha256 $incremental50Bytes "c08f31c019e2fe3ab7a821935a5f9a8e55981bf39b1003eaef74e8c5acf1e503" "v0.7.50 canonical incremental patch"

            $IncrementalPatch50 = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0750-" + [Guid]::NewGuid().ToString("N") + ".patch")
            [System.IO.File]::WriteAllBytes($IncrementalPatch50, $incremental50Bytes)

            git apply --check --whitespace=nowarn $IncrementalPatch50
            if ($LASTEXITCODE -ne 0) { throw "v0.7.50 git apply --check failed." }
            git apply --whitespace=nowarn $IncrementalPatch50
            if ($LASTEXITCODE -ne 0) { throw "v0.7.50 git apply failed." }
        }

        if ($Checkpoint -in @("v0.7.51", "v0.7.52", "v0.7.53", "v0.7.54", "v0.7.55", "v0.7.56A")) {
            $incremental51Bytes = Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.51/creaturebridge.incremental.patch")
            Assert-BytesSha256 $incremental51Bytes "cc975f120917fa2029083b2bd78044a7c82e5acec8eae99cb760c6bfe5bee437" "v0.7.51 canonical incremental patch"
            $IncrementalPatch51 = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0751-" + [Guid]::NewGuid().ToString("N") + ".patch")
            [System.IO.File]::WriteAllBytes($IncrementalPatch51, $incremental51Bytes)
            git apply --check --whitespace=nowarn $IncrementalPatch51
            if ($LASTEXITCODE -ne 0) { throw "v0.7.51 git apply --check failed." }
            git apply --whitespace=nowarn $IncrementalPatch51
            if ($LASTEXITCODE -ne 0) { throw "v0.7.51 git apply failed." }
        }
        if ($Checkpoint -in @("v0.7.52", "v0.7.53", "v0.7.54", "v0.7.55", "v0.7.56A")) {
            $incremental52Bytes = Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.52/creaturebridge.incremental.patch")
            Assert-BytesSha256 $incremental52Bytes "69ea0979abf44a000a7fea62e183a16fc1c93130faa7d010ddda7939a7c0ee11" "v0.7.52 canonical incremental patch"
            $IncrementalPatch52 = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0752-" + [Guid]::NewGuid().ToString("N") + ".patch")
            [System.IO.File]::WriteAllBytes($IncrementalPatch52, $incremental52Bytes)
            git apply --check --whitespace=nowarn $IncrementalPatch52
            if ($LASTEXITCODE -ne 0) { throw "v0.7.52 git apply --check failed." }
            git apply --whitespace=nowarn $IncrementalPatch52
            if ($LASTEXITCODE -ne 0) { throw "v0.7.52 git apply failed." }
        }
        if ($Checkpoint -in @("v0.7.53", "v0.7.54", "v0.7.55", "v0.7.56A")) {
            $incremental53Bytes = Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.53/creaturebridge.incremental.patch")
            Assert-BytesSha256 $incremental53Bytes "84436c627bc0bb9157cca489e669066d1060d0b5b9be297076c457f2021098e5" "v0.7.53 canonical incremental patch"
            $IncrementalPatch53 = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0753-" + [Guid]::NewGuid().ToString("N") + ".patch")
            [System.IO.File]::WriteAllBytes($IncrementalPatch53, $incremental53Bytes)
            git apply --check --whitespace=nowarn $IncrementalPatch53
            if ($LASTEXITCODE -ne 0) { throw "v0.7.53 git apply --check failed." }
            git apply --whitespace=nowarn $IncrementalPatch53
            if ($LASTEXITCODE -ne 0) { throw "v0.7.53 git apply failed." }
        }
        if ($Checkpoint -in @("v0.7.54", "v0.7.55", "v0.7.56A")) {
            $incremental54Bytes = Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.54/creaturebridge.incremental.patch")
            Assert-BytesSha256 $incremental54Bytes "5c5892d2386a7dcd93ce6dfa6509045a079d6c0b71cec4b2985f90b195b33813" "v0.7.54 canonical incremental patch"
            $IncrementalPatch54 = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0754-" + [Guid]::NewGuid().ToString("N") + ".patch")
            [System.IO.File]::WriteAllBytes($IncrementalPatch54, $incremental54Bytes)
            git apply --check --whitespace=nowarn $IncrementalPatch54
            if ($LASTEXITCODE -ne 0) { throw "v0.7.54 git apply --check failed." }
            git apply --whitespace=nowarn $IncrementalPatch54
            if ($LASTEXITCODE -ne 0) { throw "v0.7.54 git apply failed." }
        }
        if ($Checkpoint -in @("v0.7.55", "v0.7.56A")) {
            $incremental55Bytes = Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.55/creaturebridge.incremental.patch")
            Assert-BytesSha256 $incremental55Bytes "0bbfc27ff12e6afbb79d1f04304c6e770f688b886496904ca21203224453c05e" "v0.7.55 canonical incremental patch"
            $IncrementalPatch55 = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0755-" + [Guid]::NewGuid().ToString("N") + ".patch")
            [System.IO.File]::WriteAllBytes($IncrementalPatch55, $incremental55Bytes)
            git apply --check --whitespace=nowarn $IncrementalPatch55
            if ($LASTEXITCODE -ne 0) { throw "v0.7.55 git apply --check failed." }
            git apply --whitespace=nowarn $IncrementalPatch55
            if ($LASTEXITCODE -ne 0) { throw "v0.7.55 git apply failed." }
        }

        if ($Checkpoint -eq "v0.7.56A") {
            $incremental56ABytes = Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.56A/creaturebridge.incremental.patch")
            Assert-BytesSha256 $incremental56ABytes "04bd789344da78ec32b0c3ea9498f8c7cf160ddd599babdf1894d92ec0d3dd5b" "v0.7.56A canonical incremental patch"
            $IncrementalPatch56A = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0756a-" + [Guid]::NewGuid().ToString("N") + ".patch")
            [System.IO.File]::WriteAllBytes($IncrementalPatch56A, $incremental56ABytes)
            git apply --check --whitespace=nowarn $IncrementalPatch56A
            if ($LASTEXITCODE -ne 0) { throw "v0.7.56A git apply --check failed." }
            git apply --whitespace=nowarn $IncrementalPatch56A
            if ($LASTEXITCODE -ne 0) { throw "v0.7.56A git apply failed." }
        }
    }
    finally {
        Pop-Location
    }

    $gitDir = Join-Path $OutputRoot ".git"
    if (Test-Path -LiteralPath $gitDir) {
        Remove-Item -LiteralPath $gitDir -Recurse -Force
    }

    Write-Host "[PASS] Reconstructed $Checkpoint EngineBuild source from raw committed Git blobs."
    Write-Host "[CTB] Output: $OutputRoot"
    Write-Host "[CTB] Next: compare source manifest, run BUILD_ENGINE.bat, then Golden Deer preflight."
}
finally {
    if (Test-Path -LiteralPath $FullPatch) {
        Remove-Item -LiteralPath $FullPatch -Force
    }
    if ($IncrementalPatch -and (Test-Path -LiteralPath $IncrementalPatch)) {
        Remove-Item -LiteralPath $IncrementalPatch -Force
    }
    if ($IncrementalPatch47 -and (Test-Path -LiteralPath $IncrementalPatch47)) {
        Remove-Item -LiteralPath $IncrementalPatch47 -Force
    }
    if ($IncrementalPatch48 -and (Test-Path -LiteralPath $IncrementalPatch48)) {
        Remove-Item -LiteralPath $IncrementalPatch48 -Force
    }
    if ($IncrementalPatch49 -and (Test-Path -LiteralPath $IncrementalPatch49)) {
        Remove-Item -LiteralPath $IncrementalPatch49 -Force
    }
    if ($IncrementalPatch50 -and (Test-Path -LiteralPath $IncrementalPatch50)) {
        Remove-Item -LiteralPath $IncrementalPatch50 -Force
    }
    if ($IncrementalPatch51 -and (Test-Path -LiteralPath $IncrementalPatch51)) {
        Remove-Item -LiteralPath $IncrementalPatch51 -Force
    }
    if ($IncrementalPatch52 -and (Test-Path -LiteralPath $IncrementalPatch52)) {
        Remove-Item -LiteralPath $IncrementalPatch52 -Force
    }
    if ($IncrementalPatch53 -and (Test-Path -LiteralPath $IncrementalPatch53)) {
        Remove-Item -LiteralPath $IncrementalPatch53 -Force
    }
    if ($IncrementalPatch54 -and (Test-Path -LiteralPath $IncrementalPatch54)) {
        Remove-Item -LiteralPath $IncrementalPatch54 -Force
    }
    if ($IncrementalPatch55 -and (Test-Path -LiteralPath $IncrementalPatch55)) {
        Remove-Item -LiteralPath $IncrementalPatch55 -Force
    }
    if ($IncrementalPatch56A -and (Test-Path -LiteralPath $IncrementalPatch56A)) {
        Remove-Item -LiteralPath $IncrementalPatch56A -Force
    }
}
