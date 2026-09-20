[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$Part0GitPath = "patches/v0.7.45/creaturebridge.full-source.patch.part00"
$Part1GitPath = "patches/v0.7.45/creaturebridge.full-source.patch.part01"
$Part0 = Join-Path $RepoRoot ($Part0GitPath -replace "/", "\")
$Part1 = Join-Path $RepoRoot ($Part1GitPath -replace "/", "\")
$RefRoot = Join-Path $RepoRoot "Ref\CodeX-main"
$TempRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0745-patch-audit-" + [Guid]::NewGuid().ToString("N"))
$FullPatch = Join-Path $TempRoot "v0.7.45.patch"
$OutRoot = Join-Path $TempRoot "out"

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

function Get-SourceFiles([string]$Root) {
    Get-ChildItem -LiteralPath $Root -File -Recurse -Force | Where-Object {
        $_.FullName -notmatch "[\\/](bin|obj|\.vs|\.git|TestResults)[\\/]"
    }
}

function Get-ByteDiagnostics([string]$ActualPath, [string]$ExpectedPath) {
    $a = [System.IO.File]::ReadAllBytes($ActualPath)
    $b = [System.IO.File]::ReadAllBytes($ExpectedPath)
    $first = -1
    $limit = [Math]::Min($a.Length, $b.Length)
    for ($i = 0; $i -lt $limit; $i++) {
        if ($a[$i] -ne $b[$i]) { $first = $i; break }
    }
    if ($first -lt 0 -and $a.Length -ne $b.Length) { $first = $limit }

    $aCr = @($a | Where-Object { $_ -eq 13 }).Count
    $aLf = @($a | Where-Object { $_ -eq 10 }).Count
    $bCr = @($b | Where-Object { $_ -eq 13 }).Count
    $bLf = @($b | Where-Object { $_ -eq 10 }).Count

    $start = if ($first -ge 0) { [Math]::Max(0, $first - 8) } else { 0 }
    $aSlice = if ($a.Length -gt 0) { ($a[$start..([Math]::Min($a.Length - 1, $start + 31))] | ForEach-Object { $_.ToString("X2") }) -join " " } else { "" }
    $bSlice = if ($b.Length -gt 0) { ($b[$start..([Math]::Min($b.Length - 1, $start + 31))] | ForEach-Object { $_.ToString("X2") }) -join " " } else { "" }

    [PSCustomObject]@{
        ActualLength = $a.Length
        ExpectedLength = $b.Length
        ActualCR = $aCr
        ActualLF = $aLf
        ExpectedCR = $bCr
        ExpectedLF = $bLf
        FirstByteDiff = $first
        ActualHex = $aSlice
        ExpectedHex = $bSlice
    }
}

try {
    New-Item -ItemType Directory -Path $TempRoot -Force | Out-Null
    New-Item -ItemType Directory -Path $OutRoot -Force | Out-Null

    $worktreeBytes0 = [System.IO.File]::ReadAllBytes($Part0)
    $worktreeBytes1 = [System.IO.File]::ReadAllBytes($Part1)
    $bytes0 = Get-GitBlobBytes $Part0GitPath
    $bytes1 = Get-GitBlobBytes $Part1GitPath

    $part0WorktreeCr = @($worktreeBytes0 | Where-Object { $_ -eq 13 }).Count
    $part1WorktreeCr = @($worktreeBytes1 | Where-Object { $_ -eq 13 }).Count
    $part0BlobCr = @($bytes0 | Where-Object { $_ -eq 13 }).Count
    $part1BlobCr = @($bytes1 | Where-Object { $_ -eq 13 }).Count
    Write-Host "[CTB] part00 CR bytes: worktree=$part0WorktreeCr git-blob=$part0BlobCr"
    Write-Host "[CTB] part01 CR bytes: worktree=$part1WorktreeCr git-blob=$part1BlobCr"

    if ($worktreeBytes0.Length -ne $bytes0.Length -or $worktreeBytes1.Length -ne $bytes1.Length -or $part0WorktreeCr -ne $part0BlobCr -or $part1WorktreeCr -ne $part1BlobCr) {
        Write-Host "[CTB] Working-tree patch bytes differ from committed Git blobs; audit will use raw HEAD blobs."
    }
    $needsBoundaryLf = $bytes0.Length -gt 0 -and $bytes1.Length -gt 0 -and $bytes0[$bytes0.Length - 1] -ne 10 -and $bytes0[$bytes0.Length - 1] -ne 13
    $needsFinalLf = $bytes1.Length -gt 0 -and $bytes1[$bytes1.Length - 1] -ne 10 -and $bytes1[$bytes1.Length - 1] -ne 13
    $boundaryBytes = if ($needsBoundaryLf) { [byte[]](10) } else { [byte[]]@() }
    $finalBytes = if ($needsFinalLf) { [byte[]](10) } else { [byte[]]@() }
    $joined = New-Object byte[] ($bytes0.Length + $boundaryBytes.Length + $bytes1.Length + $finalBytes.Length)
    [Array]::Copy($bytes0, 0, $joined, 0, $bytes0.Length)
    if ($boundaryBytes.Length -gt 0) { [Array]::Copy($boundaryBytes, 0, $joined, $bytes0.Length, $boundaryBytes.Length) }
    [Array]::Copy($bytes1, 0, $joined, $bytes0.Length + $boundaryBytes.Length, $bytes1.Length)
    if ($finalBytes.Length -gt 0) { [Array]::Copy($finalBytes, 0, $joined, $bytes0.Length + $boundaryBytes.Length + $bytes1.Length, $finalBytes.Length) }
    [System.IO.File]::WriteAllBytes($FullPatch, $joined)

    if ($needsBoundaryLf) {
        Write-Host "[CTB] Repaired split boundary by inserting one LF byte between part00 and part01."
    }
    if ($needsFinalLf) {
        Write-Host "[CTB] Repaired patch EOF by appending one LF byte."
    }
    $combinedSha = (Get-FileHash -LiteralPath $FullPatch -Algorithm SHA256).Hash.ToLowerInvariant()
    Write-Host "[CTB] Repaired combined patch SHA256: $combinedSha"

    Push-Location $OutRoot
    try {
        git init -q
        git config core.autocrlf false
        git config core.eol lf
        git config core.safecrlf false
        git apply --check --whitespace=nowarn $FullPatch
        if ($LASTEXITCODE -ne 0) { throw "git apply --check failed" }
        git apply --whitespace=nowarn $FullPatch
        if ($LASTEXITCODE -ne 0) { throw "git apply failed" }
    }
    finally {
        Pop-Location
    }

    $targets = Get-SourceFiles $OutRoot | Where-Object {
        $rel = $_.FullName.Substring($OutRoot.Length).TrimStart("\") -replace "\\", "/"
        $rel -like "CodeX.Games.CreatureBridge/*" -or $rel -like "CTB-CreatureBridge.EngineHost/*"
    }

    $mismatches = New-Object System.Collections.Generic.List[object]
    $missing = New-Object System.Collections.Generic.List[string]
    $matched = 0

    foreach ($file in $targets) {
        $rel = $file.FullName.Substring($OutRoot.Length).TrimStart("\") -replace "\\", "/"
        $refPath = Join-Path $RefRoot ($rel -replace "/", "\")
        if (-not (Test-Path -LiteralPath $refPath)) {
            $missing.Add($rel)
            continue
        }
        $a = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        $b = (Get-FileHash -LiteralPath $refPath -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($a -eq $b) {
            $matched++
        }
        else {
            $mismatches.Add([PSCustomObject]@{ Path=$rel; PatchSHA256=$a; RefSHA256=$b })
        }
    }

    Write-Host "[CTB] Patch-derived CodeX/EngineHost files checked: $($targets.Count)"
    Write-Host "[PASS] Exact matches: $matched"

    if ($missing.Count -gt 0) {
        Write-Host "[FAIL] Missing from Ref/CodeX-main: $($missing.Count)"
        $missing | Sort-Object | ForEach-Object { Write-Host "  MISSING  $_" }
    }

    if ($mismatches.Count -gt 0) {
        Write-Host "[FAIL] Hash mismatches: $($mismatches.Count)"
        $mismatches | Sort-Object Path | Format-Table -AutoSize

        $firstMismatch = $mismatches | Sort-Object Path | Select-Object -First 1
        $actualPath = Join-Path $OutRoot ($firstMismatch.Path -replace "/", "\")
        $expectedPath = Join-Path $RefRoot ($firstMismatch.Path -replace "/", "\")
        $diag = Get-ByteDiagnostics $actualPath $expectedPath
        Write-Host "[CTB] First mismatch byte diagnostics: $($firstMismatch.Path)"
        $diag | Format-List
        Write-Host "[CTB] Temp audit root preserved for investigation: $TempRoot"
        $script:PreserveTemp = $true
    }

    if ($missing.Count -eq 0 -and $mismatches.Count -eq 0) {
        Write-Host "[PASS] The current v0.7.45 patch reconstructs the same CodeX/EngineHost source bytes as Ref/CodeX-main."
        exit 0
    }

    throw "v0.7.45 patch source audit failed."
}
finally {
    if (-not $script:PreserveTemp -and (Test-Path -LiteralPath $TempRoot)) {
        Remove-Item -LiteralPath $TempRoot -Recurse -Force
    }
}
