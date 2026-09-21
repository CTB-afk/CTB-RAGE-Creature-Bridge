[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"

$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$Baseline = "3cf856cd4d7a05546824dd577705bdd77504aa24"
$ExpectedPatchSha = "57287261999c8db0be5eccf3d94e496e955ffb01bae0af54db44006becd2bc95"
$ExpectedRawPatchSha = "57287261999c8db0be5eccf3d94e496e955ffb01bae0af54db44006becd2bc95"
$HistoricalPatchSha = "07d454c5eb2cdc8334f7038ccda97d7ac4b4277aab732d3edb536ed1513dd244"
$HistoricalRawPatchSha = "338324fe3dc0b6c46580d6c9effccf11c7c695af0caa5dd830736cff8164288a"

$ExpectedDelta = [ordered]@{
    "BUILD_ENGINE.bat" = "Modified"
    "CTB-CreatureBridge.EngineHost/Program.cs" = "Modified"
    "CodeX.Games.CreatureBridge/Geometry/Rdr2AnimationDiscoveryProbe.cs" = "Modified"
    "CodeX.Games.CreatureBridge/README.md" = "Modified"
    "HOTFIX_v0.7.45_COMPACT_RESEARCH_BUNDLE.txt" = "Deleted"
    "HOTFIX_v0.7.46_ANIMATION_NAMESPACE_RESOURCE_CENSUS.txt" = "Added"
    "README.txt" = "Modified"
    "VERSION.txt" = "Modified"
}

$ExpectedFunctionalDelta = @(
    "BUILD_ENGINE.bat",
    "CTB-CreatureBridge.EngineHost/Program.cs",
    "CodeX.Games.CreatureBridge/Geometry/Rdr2AnimationDiscoveryProbe.cs"
)

function Invoke-GitText([string[]]$Arguments) {
    $output = & git -C $RepoRoot @Arguments 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "git $($Arguments -join ' ') failed:`n$($output -join [Environment]::NewLine)"
    }
    return @($output)
}

function Get-GitBlobBytes([string]$Ref, [string]$GitPath) {
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = "git"
    $psi.Arguments = "-C `"$RepoRoot`" cat-file blob $($Ref):$GitPath"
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
        throw "git cat-file failed for $Ref : $GitPath : $stderr"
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

function Get-BytesSha256([byte[]]$Bytes) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        return ([System.BitConverter]::ToString($sha.ComputeHash($Bytes))).Replace("-", "").ToLowerInvariant()
    }
    finally {
        $sha.Dispose()
    }
}

function Get-TreeMap([string]$Root) {
    $map = @{}
    Get-ChildItem -LiteralPath $Root -File -Recurse -Force | ForEach-Object {
        $rel = $_.FullName.Substring($Root.Length).TrimStart("\") -replace "\\", "/"
        if ($rel -notlike ".git/*" -and $rel -notlike "Engine/*") {
            $map[$rel] = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        }
    }
    return $map
}

function Get-ReadyForRsc7BakeAssignment([string]$Path) {
    $text = [System.IO.File]::ReadAllText($Path).Replace("`r`n", "`n")
    $match = [regex]::Match(
        $text,
        'report\.ReadyForRsc7Bake\s*=\s*.*?;',
        [System.Text.RegularExpressions.RegexOptions]::Singleline)
    if (-not $match.Success) {
        throw "ReadyForRsc7Bake assignment not found in $Path"
    }
    return $match.Value.Trim()
}

if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    throw "git is required."
}

& git -C $RepoRoot merge-base --is-ancestor $Baseline HEAD
if ($LASTEXITCODE -ne 0) {
    throw "HEAD is not descended from official v0.7.45 baseline $Baseline."
}
Write-Host "[PASS] HEAD descends from official v0.7.45 baseline $Baseline"

$protectedChanges = Invoke-GitText @(
    "diff", "--name-only", "$Baseline..HEAD", "--",
    "patches/v0.7.45",
    "Ref/CodeX-main/CodeX.Games.CreatureBridge",
    "Ref/CodeX-main/CTB-CreatureBridge.EngineHost"
) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }

if ($protectedChanges.Count -gt 0) {
    throw "Official v0.7.45 baseline content changed after ${Baseline}:`n$($protectedChanges -join [Environment]::NewLine)"
}
Write-Host "[PASS] Protected v0.7.45 source/reference paths are unchanged after baseline."

$patchPath = "patches/v0.7.46/creaturebridge.incremental.patch"
$rawHead = Get-GitBlobBytes "HEAD" $patchPath
$rawBaseline = Get-GitBlobBytes $Baseline $patchPath

$rawHeadSha = Get-BytesSha256 $rawHead
$rawBaselineSha = Get-BytesSha256 $rawBaseline
if ($rawBaselineSha -ne $HistoricalRawPatchSha) {
    throw "Historical baseline v0.7.46 raw patch drifted. baseline=$rawBaselineSha expected=$HistoricalRawPatchSha"
}
if ($rawHeadSha -ne $ExpectedRawPatchSha) {
    throw "Current v0.7.46 raw patch blob drifted. HEAD=$rawHeadSha expected=$ExpectedRawPatchSha"
}

$canonicalHead = Ensure-TrailingLf $rawHead
$canonicalBaseline = Ensure-TrailingLf $rawBaseline
$canonicalHeadSha = Get-BytesSha256 $canonicalHead
$canonicalBaselineSha = Get-BytesSha256 $canonicalBaseline
if ($canonicalBaselineSha -ne $HistoricalPatchSha) {
    throw "Historical baseline v0.7.46 canonical patch drifted. baseline=$canonicalBaselineSha expected=$HistoricalPatchSha"
}
if ($canonicalHeadSha -ne $ExpectedPatchSha) {
    throw "Current corrected v0.7.46 canonical patch drifted. HEAD=$canonicalHeadSha expected=$ExpectedPatchSha"
}
Write-Host "[PASS] Historical pre-hotfix v0.7.46 patch remains preserved at the immutable baseline."
Write-Host "[PASS] Current corrected v0.7.46 patch matches the reviewed CS0103 hotfix revision."
Write-Host "[PASS] Corrected canonical patch SHA-256 = $canonicalHeadSha"

$patchText = [System.Text.Encoding]::UTF8.GetString($canonicalHead)
$patchPaths = [regex]::Matches($patchText, '(?m)^diff --git a/(.+?) b/(.+?)$') |
    ForEach-Object { $_.Groups[1].Value } |
    Sort-Object -Unique

$expectedPatchPaths = @($ExpectedDelta.Keys) | Sort-Object
if (($patchPaths -join "`n") -ne ($expectedPatchPaths -join "`n")) {
    throw "Patch file scope mismatch.`nExpected:`n$($expectedPatchPaths -join "`n")`nActual:`n$($patchPaths -join "`n")"
}
Write-Host "[PASS] Patch scope is exactly the approved 8-file delta."

$manifestPath = Join-Path $RepoRoot "patches\v0.7.46\manifest.json"
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if ($manifest.baseCheckpoint -ne "v0.7.45-alpha") { throw "v0.7.46 manifest baseCheckpoint drifted." }
if ($manifest.promotesMappings -ne $false) { throw "v0.7.46 manifest must keep promotesMappings=false." }
if ($manifest.readyForRsc7Bake -ne $false) { throw "v0.7.46 manifest must keep readyForRsc7Bake=false." }
Write-Host "[PASS] Manifest safety contract: no mapping promotion; ReadyForRsc7Bake=false."

$TempRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0746-delta-gate-" + [Guid]::NewGuid().ToString("N"))
$BaseOut = Join-Path $TempRoot "v0.7.45"
$DeltaOut = Join-Path $TempRoot "v0.7.46"

try {
    New-Item -ItemType Directory -Path $TempRoot -Force | Out-Null

    $reconstruct = Join-Path $RepoRoot "scripts\reconstruct-enginebuild.ps1"
    & powershell -NoProfile -ExecutionPolicy Bypass -File $reconstruct -Checkpoint v0.7.45 -OutputRoot $BaseOut
    if ($LASTEXITCODE -ne 0) { throw "v0.7.45 reconstruction failed inside delta gate." }

    & powershell -NoProfile -ExecutionPolicy Bypass -File $reconstruct -Checkpoint v0.7.46 -OutputRoot $DeltaOut
    if ($LASTEXITCODE -ne 0) { throw "v0.7.46 reconstruction failed inside delta gate." }

    $baseMap = Get-TreeMap $BaseOut
    $deltaMap = Get-TreeMap $DeltaOut
    $allPaths = @($baseMap.Keys + $deltaMap.Keys) | Sort-Object -Unique

    $actualDelta = [ordered]@{}
    foreach ($path in $allPaths) {
        $baseExists = $baseMap.ContainsKey($path)
        $deltaExists = $deltaMap.ContainsKey($path)

        if (-not $baseExists -and $deltaExists) {
            $actualDelta[$path] = "Added"
        }
        elseif ($baseExists -and -not $deltaExists) {
            $actualDelta[$path] = "Deleted"
        }
        elseif ($baseMap[$path] -ne $deltaMap[$path]) {
            $actualDelta[$path] = "Modified"
        }
    }

    $actualKeys = @($actualDelta.Keys) | Sort-Object
    $expectedKeys = @($ExpectedDelta.Keys) | Sort-Object
    if (($actualKeys -join "`n") -ne ($expectedKeys -join "`n")) {
        throw "Reconstructed-tree delta scope mismatch.`nExpected:`n$($expectedKeys -join "`n")`nActual:`n$($actualKeys -join "`n")"
    }

    foreach ($path in $ExpectedDelta.Keys) {
        if ($actualDelta[$path] -ne $ExpectedDelta[$path]) {
            throw "Delta type mismatch for $path. Expected=$($ExpectedDelta[$path]) Actual=$($actualDelta[$path])"
        }
    }

    Write-Host "[PASS] Reconstructed v0.7.46 differs from v0.7.45 in exactly 8 approved paths."
    foreach ($path in $ExpectedDelta.Keys) {
        $kind = $ExpectedDelta[$path]
        $scope = if ($ExpectedFunctionalDelta -contains $path) { "functional" } else { "packaging/docs" }
        Write-Host ("  {0,-8} {1,-14} {2}" -f $kind, $scope, $path)
    }

    $baseProbe = Join-Path $BaseOut "CodeX.Games.CreatureBridge\Geometry\Rdr2AnimationDiscoveryProbe.cs"
    $deltaProbe = Join-Path $DeltaOut "CodeX.Games.CreatureBridge\Geometry\Rdr2AnimationDiscoveryProbe.cs"
    $baseReady = Get-ReadyForRsc7BakeAssignment $baseProbe
    $deltaReady = Get-ReadyForRsc7BakeAssignment $deltaProbe

    if ($baseReady -ne $deltaReady) {
        throw "ReadyForRsc7Bake assignment changed in v0.7.46.`nBASE:`n$baseReady`nDELTA:`n$deltaReady"
    }
    Write-Host "[PASS] ReadyForRsc7Bake assignment is byte-equivalent after newline normalization."

    $requiredOutputToken = ".rsc8-animation-namespace-resource-census.json"
    $deltaProgram = [System.IO.File]::ReadAllText((Join-Path $DeltaOut "CTB-CreatureBridge.EngineHost\Program.cs"))
    $deltaProbeText = [System.IO.File]::ReadAllText($deltaProbe)
    if (-not $deltaProgram.Contains($requiredOutputToken) -or -not $deltaProbeText.Contains($requiredOutputToken)) {
        throw "Required namespace census output token is missing from reconstructed v0.7.46."
    }
    Write-Host "[PASS] Namespace/resource census output is wired into producer + research bundle."

    $namespaceMethodStartToken = "private static void WriteRsc8AnimationNamespaceResourceCensus("
    $namespaceMethodEndToken = "private static void WriteRsc8AnimationTemporalRotationFingerprintProbe("
    $namespaceStart = $deltaProbeText.IndexOf($namespaceMethodStartToken, [System.StringComparison]::Ordinal)
    if ($namespaceStart -lt 0) {
        throw "Namespace resource census method start was not found in reconstructed v0.7.46."
    }
    $namespaceEnd = $deltaProbeText.IndexOf(
        $namespaceMethodEndToken,
        $namespaceStart + $namespaceMethodStartToken.Length,
        [System.StringComparison]::Ordinal)
    if ($namespaceEnd -lt 0) {
        throw "Namespace resource census method boundary was not found in reconstructed v0.7.46."
    }
    $namespaceCensusText = $deltaProbeText.Substring($namespaceStart, $namespaceEnd - $namespaceStart)

    if ($namespaceCensusText.Contains("prefilter={prefilter.Length:N0}")) {
        throw "CS0103 regression token is still present inside WriteRsc8AnimationNamespaceResourceCensus."
    }
    foreach ($token in @("anchorIdentityPrefilter={minAnchorIdentityPrefilter:N0}", "structuredAltRun={structuredAlternateRunLength:N0}", "pairDeltas={pairDeltas.Length:N0}")) {
        if (-not $namespaceCensusText.Contains($token)) {
            throw "Expected CS0103 hotfix token is missing from namespace census method: $token"
        }
    }
    Write-Host "[PASS] CS0103 prefilter-scope regression is removed from the namespace census method."

    Write-Host ""
    Write-Host "[PASS] v0.7.46 PRE-BUILD DELTA GATE PASSED."
    Write-Host "[CTB] Baseline remains $Baseline"
    Write-Host "[CTB] Mapping promotion remains disabled."
    Write-Host "[CTB] ReadyForRsc7Bake remains NO."
}
finally {
    if (Test-Path -LiteralPath $TempRoot) {
        Remove-Item -LiteralPath $TempRoot -Recurse -Force
    }
}
