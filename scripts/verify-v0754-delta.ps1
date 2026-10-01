[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"

$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$Baseline = "3cf856cd4d7a05546824dd577705bdd77504aa24"
$V54BaseHead = "10444d7ea685a0936426b636e4e913088f091794"
$ExpectedPatchSha = "5c5892d2386a7dcd93ce6dfa6509045a079d6c0b71cec4b2985f90b195b33813"

$ExpectedDelta = [ordered]@{
    "BUILD_ENGINE.bat" = "Modified"
    "CTB-CreatureBridge.EngineHost/Program.cs" = "Modified"
    "CodeX.Games.CreatureBridge/Geometry/Rdr2AnimationDiscoveryProbe.cs" = "Modified"
    "CodeX.Games.CreatureBridge/README.md" = "Modified"
    "HOTFIX_v0.7.54_ALTERNATE_QUATERNION_RAW_STATE.txt" = "Added"
    "README.txt" = "Modified"
    "VERSION.txt" = "Modified"
}

$ExpectedTargets = @(
    "0x4A20","0x5D7A","0x5D7C","0x5DA0","0x5DAC","0x5DD1","0x5DD9",
    "0x5DDE","0x5DEE","0x5DEF","0x5DF2","0x5DFF","0x5E00"
)

function Invoke-GitText([string[]]$Arguments) {
    $output = & git -C $RepoRoot @Arguments 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "git $($Arguments -join ' ') failed:`n$($output -join [Environment]::NewLine)"
    }
    return @($output)
}

function Get-GitBlobBytes([string]$GitPath) {
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = "git"
    $psi.Arguments = "-C `"$RepoRoot`" cat-file blob HEAD:$GitPath"
    $psi.UseShellExecute = $false
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.CreateNoWindow = $true
    $p = New-Object System.Diagnostics.Process
    $p.StartInfo = $psi
    [void]$p.Start()
    $m = New-Object System.IO.MemoryStream
    $p.StandardOutput.BaseStream.CopyTo($m)
    $e = $p.StandardError.ReadToEnd()
    $p.WaitForExit()
    if ($p.ExitCode -ne 0) { throw "git cat-file failed for $GitPath : $e" }
    return $m.ToArray()
}

function Ensure-TrailingLf([byte[]]$Bytes) {
    if ($Bytes.Length -gt 0 -and $Bytes[$Bytes.Length - 1] -eq 10) { return $Bytes }
    $r = New-Object byte[] ($Bytes.Length + 1)
    if ($Bytes.Length -gt 0) { [Array]::Copy($Bytes, 0, $r, 0, $Bytes.Length) }
    $r[$r.Length - 1] = 10
    return $r
}

function Get-BytesSha256([byte[]]$Bytes) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { return ([System.BitConverter]::ToString($sha.ComputeHash($Bytes))).Replace("-", "").ToLowerInvariant() }
    finally { $sha.Dispose() }
}

function Get-TreeMap([string]$Root) {
    $map = @{}
    Get-ChildItem -LiteralPath $Root -File -Recurse -Force | ForEach-Object {
        $rel = $_.FullName.Substring($Root.Length).TrimStart("\") -replace "\\","/"
        if ($rel -notlike ".git/*" -and $rel -notlike "Engine/*") {
            $map[$rel] = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        }
    }
    return $map
}

function Get-ReadyAssignment([string]$Path) {
    $text = [System.IO.File]::ReadAllText($Path).Replace("`r`n","`n")
    $m = [regex]::Match($text, 'report\.ReadyForRsc7Bake\s*=\s*.*?;', [System.Text.RegularExpressions.RegexOptions]::Singleline)
    if (-not $m.Success) { throw "ReadyForRsc7Bake assignment not found: $Path" }
    return $m.Value.Trim()
}

function Get-Block([string]$Text, [string]$StartMarker, [string]$EndMarker) {
    $s = $Text.IndexOf($StartMarker, [StringComparison]::Ordinal)
    if ($s -lt 0) { throw "Start marker missing: $StartMarker" }
    $e = $Text.IndexOf($EndMarker, $s, [StringComparison]::Ordinal)
    if ($e -le $s) { throw "End marker missing after: $StartMarker" }
    return $Text.Substring($s, $e - $s).Trim()
}

if (-not (Get-Command git -ErrorAction SilentlyContinue)) { throw "git is required." }

& git -C $RepoRoot merge-base --is-ancestor $Baseline HEAD
if ($LASTEXITCODE -ne 0) { throw "HEAD is not descended from immutable baseline." }

& git -C $RepoRoot merge-base --is-ancestor $V54BaseHead HEAD
if ($LASTEXITCODE -ne 0) { throw "HEAD is not descended from v0.7.54 research base." }

$protected = Invoke-GitText @(
    "diff","--name-only","$V54BaseHead..HEAD","--",
    "patches/v0.7.53",
    "scripts/verify-v0753-delta.ps1",
    "docs/checkpoints/V0.7.53_GOLDEN_DEER_RESULT.md",
    "docs/checkpoints/V0.7.53_EXACT_SAMPLE_ALTERNATE_MOTION_SOURCE.md",
    "docs/checkpoints/V0.7.53_EXECUTION_CONTRACT.md"
) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }

if ($protected.Count -gt 0) {
    throw "Protected verified v0.7.53 content changed: $($protected -join ', ')"
}

$actual = Get-BytesSha256 (Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.54/creaturebridge.incremental.patch"))
if ($actual -ne $ExpectedPatchSha) { throw "Patch SHA mismatch: $actual" }

$manifest = Get-Content -LiteralPath (Join-Path $RepoRoot "patches\v0.7.54\manifest.json") -Raw | ConvertFrom-Json
if ($manifest.patchSha256 -ne $ExpectedPatchSha) { throw "Manifest patch SHA mismatch." }
if ($manifest.promotesMappings -ne $false -or $manifest.readyForRsc7Bake -ne $false -or $manifest.productionRsc7Bake -ne "BLOCKED") {
    throw "Manifest safety contract failed."
}
if ($manifest.scientificRestrictions.decoderSemanticsChange -ne $false -or $manifest.scientificRestrictions.samplingPolicyChange -ne $false) {
    throw "v0.7.54 must not change verified decoder semantics or sample timing."
}
$manifestTargets = @($manifest.frozenTargets | ForEach-Object { [string]$_ })
if ($manifestTargets.Count -ne $ExpectedTargets.Count -or (Compare-Object $ExpectedTargets $manifestTargets).Count -ne 0) {
    throw "Frozen v0.7.53 target-ID set drifted."
}

$temp = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0754-gate-" + [Guid]::NewGuid().ToString("N"))
$v53 = Join-Path $temp "v53"
$v54 = Join-Path $temp "v54"

try {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $RepoRoot "scripts\reconstruct-enginebuild.ps1") -Checkpoint v0.7.53 -OutputRoot $v53
    if ($LASTEXITCODE -ne 0) { throw "v0.7.53 reconstruction failed." }

    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $RepoRoot "scripts\reconstruct-enginebuild.ps1") -Checkpoint v0.7.54 -OutputRoot $v54
    if ($LASTEXITCODE -ne 0) { throw "v0.7.54 reconstruction failed." }

    $a = Get-TreeMap $v53
    $b = Get-TreeMap $v54
    $all = @($a.Keys + $b.Keys | Sort-Object -Unique)
    $delta = [ordered]@{}
    foreach ($path in $all) {
        if (-not $a.ContainsKey($path)) { $delta[$path] = "Added" }
        elseif (-not $b.ContainsKey($path)) { $delta[$path] = "Deleted" }
        elseif ($a[$path] -ne $b[$path]) { $delta[$path] = "Modified" }
    }

    if ($delta.Count -ne $ExpectedDelta.Count) { throw "Delta count mismatch: $($delta.Keys -join ', ')" }
    foreach ($path in $ExpectedDelta.Keys) {
        if (-not $delta.Contains($path) -or $delta[$path] -ne $ExpectedDelta[$path]) { throw "Unexpected delta $path" }
    }

    $probe53 = Join-Path $v53 "CodeX.Games.CreatureBridge\Geometry\Rdr2AnimationDiscoveryProbe.cs"
    $probe54 = Join-Path $v54 "CodeX.Games.CreatureBridge\Geometry\Rdr2AnimationDiscoveryProbe.cs"

    if ((Get-ReadyAssignment $probe53) -ne (Get-ReadyAssignment $probe54)) {
        throw "ReadyForRsc7Bake assignment changed."
    }

    $t53 = [System.IO.File]::ReadAllText($probe53)
    $t54 = [System.IO.File]::ReadAllText($probe54)

    $v53Motion = Get-Block $t53 "private static object BuildRsc8PoseMatcherAlternateMotionCensusSample" "private static object BuildRsc8PoseMatcherPointCloudCalibrationSample"
    $v54Motion = Get-Block $t54 "private static object BuildRsc8PoseMatcherAlternateMotionCensusSample" "private static readonly ushort[] V0753MovingAlternateIds"
    if ($v53Motion -ne $v54Motion) { throw "Verified v0.7.53 alternate-motion helper changed." }

    $v53Calibration = Get-Block $t53 "private static object BuildRsc8PoseMatcherPointCloudCalibrationSample" "private static bool TryBuildRsc8NativePoseAtClipStart"
    $v54Calibration = Get-Block $t54 "private static object BuildRsc8PoseMatcherPointCloudCalibrationSample" "private static bool TryBuildRsc8NativePoseAtClipStart"
    if ($v53Calibration -ne $v54Calibration) { throw "Verified direct PointCloud calibration helper changed." }

    foreach ($required in @(
        "v0.7.54-alternate-quaternion-raw-state-discriminator",
        "BuildRsc8PoseMatcherQuaternionRawStateSample",
        "V0753MovingAlternateIds",
        "RawStatePolicy",
        "DecodedMotionWithoutRawStateChange",
        "IndirectQuantizeFloat",
        "FrameSelector",
        "MinNonZeroQuantum",
        "AlternateMappingAllowed = false",
        "MappingPromotionAllowed = false",
        "ScoreDrivenFrameSelectionAllowed = false",
        "ReadyForRsc7Bake remains NO regardless of raw-state results."
    )) {
        if (-not $t54.Contains($required)) { throw "Missing marker: $required" }
    }

    foreach ($target in $ExpectedTargets) {
        if (-not $t54.Contains($target.Replace("0x","0x"))) { throw "Frozen target missing from source: $target" }
    }

    $rawStart = $t54.IndexOf("private static object BuildRsc8PoseMatcherQuaternionRawStateSample")
    $rawEnd = $t54.IndexOf("private static object BuildRsc8PoseMatcherPointCloudCalibrationSample", $rawStart)
    if ($rawStart -lt 0 -or $rawEnd -le $rawStart) { throw "Raw-state helper not isolated." }
    $rawBlock = $t54.Substring($rawStart, $rawEnd - $rawStart)
    if ($rawBlock.Contains("SolveRectangularAssignment") -or $rawBlock.Contains("Hungarian") -or $rawBlock.Contains("GET_PED_BONE_INDEX")) {
        throw "Mapping/assignment logic detected in raw-state helper."
    }

    $hostText = [System.IO.File]::ReadAllText((Join-Path $v54 "CTB-CreatureBridge.EngineHost\Program.cs"))
    if (-not $hostText.Contains(".rsc8-pose-matcher-quaternion-raw-state.json")) {
        throw "Raw-state artifact is not bundled."
    }
}
finally {
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp -Recurse -Force }
}

Write-Host "[PASS] v0.7.54 PRE-BUILD DELTA GATE PASSED."
