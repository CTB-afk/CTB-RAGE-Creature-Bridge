[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"

$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$Baseline = "3cf856cd4d7a05546824dd577705bdd77504aa24"
$V55SourceHead = "79af0a678da917ceb045bed04befe56e7f993c9c"
$ExpectedPatchSha = "0bbfc27ff12e6afbb79d1f04304c6e770f688b886496904ca21203224453c05e"

$ExpectedDelta = [ordered]@{
    "BUILD_ENGINE.bat" = "Modified"
    "CTB-CreatureBridge.EngineHost/Program.cs" = "Modified"
    "CodeX.Games.CreatureBridge/Geometry/Rdr2AnimationDiscoveryProbe.cs" = "Modified"
    "CodeX.Games.CreatureBridge/README.md" = "Modified"
    "HOTFIX_v0.7.55_NORMSAFE_QUATERNION_MOTION_RECENSUS.txt" = "Added"
    "README.txt" = "Modified"
    "VERSION.txt" = "Modified"
}

function Invoke-GitText([string[]]$Arguments) {
    $output = & git -C $RepoRoot @Arguments 2>&1
    if ($LASTEXITCODE -ne 0) { throw "git $($Arguments -join ' ') failed:`n$($output -join [Environment]::NewLine)" }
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

& git -C $RepoRoot merge-base --is-ancestor $V55SourceHead HEAD
if ($LASTEXITCODE -ne 0) { throw "HEAD is not descended from v0.7.55 source-preparation head." }

$protected = Invoke-GitText @(
    "diff","--name-only","$V55SourceHead..HEAD","--",
    "patches/v0.7.54",
    "docs/checkpoints/V0.7.54_GOLDEN_DEER_RESULT.md",
    "docs/checkpoints/V0.7.54_ALTERNATE_QUATERNION_RAW_STATE_SOURCE.md",
    "docs/checkpoints/V0.7.54_EXECUTION_CONTRACT.md"
) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }

if ($protected.Count -gt 0) { throw "Protected verified v0.7.54 content changed: $($protected -join ', ')" }

$actual = Get-BytesSha256 (Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.55/creaturebridge.incremental.patch"))
if ($actual -ne $ExpectedPatchSha) { throw "Patch SHA mismatch: $actual" }

$manifest = Get-Content -LiteralPath (Join-Path $RepoRoot "patches\v0.7.55\manifest.json") -Raw | ConvertFrom-Json
if ($manifest.patchSha256 -ne $ExpectedPatchSha) { throw "Manifest patch SHA mismatch." }
if ($manifest.promotesMappings -ne $false -or $manifest.readyForRsc7Bake -ne $false -or $manifest.productionRsc7Bake -ne "BLOCKED") {
    throw "Manifest safety contract failed."
}
if ($manifest.scientificRestrictions.decoderSemanticsChange -ne $false -or
    $manifest.scientificRestrictions.samplingPolicyChange -ne $false -or
    $manifest.scientificRestrictions.positionMetricChange -ne $false -or
    $manifest.scientificRestrictions.motionEpsilonChange -ne $false) {
    throw "v0.7.55 must change only quaternion angular-distance measurement."
}

$temp = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0755-gate-" + [Guid]::NewGuid().ToString("N"))
$v54 = Join-Path $temp "v54"
$v55 = Join-Path $temp "v55"

try {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $RepoRoot "scripts\reconstruct-enginebuild.ps1") -Checkpoint v0.7.54 -OutputRoot $v54
    if ($LASTEXITCODE -ne 0) { throw "v0.7.54 reconstruction failed." }

    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $RepoRoot "scripts\reconstruct-enginebuild.ps1") -Checkpoint v0.7.55 -OutputRoot $v55
    if ($LASTEXITCODE -ne 0) { throw "v0.7.55 reconstruction failed." }

    $a = Get-TreeMap $v54
    $b = Get-TreeMap $v55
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

    $probe54 = Join-Path $v54 "CodeX.Games.CreatureBridge\Geometry\Rdr2AnimationDiscoveryProbe.cs"
    $probe55 = Join-Path $v55 "CodeX.Games.CreatureBridge\Geometry\Rdr2AnimationDiscoveryProbe.cs"
    if ((Get-ReadyAssignment $probe54) -ne (Get-ReadyAssignment $probe55)) { throw "ReadyForRsc7Bake assignment changed." }

    $t54 = [System.IO.File]::ReadAllText($probe54)
    $t55 = [System.IO.File]::ReadAllText($probe55)

    $raw54 = Get-Block $t54 "private static object BuildRsc8PoseMatcherQuaternionRawStateSample" "private static object BuildRsc8PoseMatcherPointCloudCalibrationSample"
    $raw55 = Get-Block $t55 "private static object BuildRsc8PoseMatcherQuaternionRawStateSample" "private static object BuildRsc8PoseMatcherPointCloudCalibrationSample"
    if ($raw54 -ne $raw55) { throw "Verified v0.7.54 raw-state helper changed." }

    $cal54 = Get-Block $t54 "private static object BuildRsc8PoseMatcherPointCloudCalibrationSample" "private static bool TryBuildRsc8NativePoseAtClipStart"
    $cal55 = Get-Block $t55 "private static object BuildRsc8PoseMatcherPointCloudCalibrationSample" "private static bool TryBuildRsc8NativePoseAtClipStart"
    if ($cal54 -ne $cal55) { throw "Verified direct PointCloud calibration helper changed." }

    foreach ($required in @(
        "v0.7.55-norm-safe-quaternion-motion-recensus",
        "QuaternionAngularDistanceRadNormSafe",
        "bool normSafeRotationMetric = false",
        "out var normSafeObservations, true",
        "LegacyRotationMetric",
        "CorrectedRotationMetric",
        "length(qA)*length(qB)",
        "RotationMotionEpsilonRad = 0.00001",
        "AlternateMappingAllowed = false",
        "MappingPromotionAllowed = false",
        "ScoreDrivenFrameSelectionAllowed = false",
        "ReadyForRsc7Bake remains NO regardless of recensus results."
    )) {
        if (-not $t55.Contains($required)) { throw "Missing marker: $required" }
    }

    $metricStart = $t55.IndexOf("private static double QuaternionAngularDistanceRadNormSafe")
    $metricEnd = $t55.IndexOf("private static readonly ushort[] V0753MovingAlternateIds", $metricStart)
    if ($metricStart -lt 0 -or $metricEnd -le $metricStart) { throw "Norm-safe metric/recensus region not isolated." }
    $metricBlock = $t55.Substring($metricStart, $metricEnd - $metricStart)

    foreach ($forbidden in @("SolveRectangularAssignment","GET_PED_BONE_INDEX","Hungarian","ReadyForRsc7Bake = true")) {
        if ($metricBlock.Contains($forbidden)) { throw "Forbidden mapping/bake logic in v0.7.55 region: $forbidden" }
    }

    if (-not $metricBlock.Contains("dot / denominator")) { throw "Norm-safe metric does not divide dot by quaternion norms." }
    if (-not $metricBlock.Contains("2.0 * Math.Acos(cosine)")) { throw "Norm-safe angular conversion missing." }
    if (-not $metricBlock.Contains("2.0 * Math.Acos(dot)")) { throw "Legacy metric control path was not preserved." }

    $hostText = [System.IO.File]::ReadAllText((Join-Path $v55 "CTB-CreatureBridge.EngineHost\Program.cs"))
    if (-not $hostText.Contains(".rsc8-pose-matcher-normsafe-motion-recensus.json")) {
        throw "Norm-safe recensus artifact is not bundled."
    }
}
finally {
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp -Recurse -Force }
}

Write-Host "[PASS] v0.7.55 PRE-BUILD DELTA GATE PASSED."
