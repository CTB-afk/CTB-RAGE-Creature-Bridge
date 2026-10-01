[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"

$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$Baseline = "3cf856cd4d7a05546824dd577705bdd77504aa24"
$V56ABaseHead = "c59a89f4273fb51d0815ffcdd39a5fb438251e29"
$ExpectedPatchSha = "04bd789344da78ec32b0c3ea9498f8c7cf160ddd599babdf1894d92ec0d3dd5b"

$ExpectedDelta = [ordered]@{
    "CodeX.Games.CreatureBridge/Geometry/Rdr2AnimationDiscoveryProbe.cs" = "Modified"
    "CodeX.Games.CreatureBridge/Geometry/Rdr2CausalPerturbationOfflineProbe.cs" = "Added"
}

$ExpectedTargets = @(
    "0xDB88","0x384A","0x384D","0x5226","0x93F1",
    "0xB3F1","0x1AE4","0xFFC6","0x7911","0xB18E"
)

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

if (-not (Get-Command git -ErrorAction SilentlyContinue)) { throw "git is required." }

& git -C $RepoRoot merge-base --is-ancestor $Baseline HEAD
if ($LASTEXITCODE -ne 0) { throw "HEAD is not descended from immutable baseline." }

& git -C $RepoRoot merge-base --is-ancestor $V56ABaseHead HEAD
if ($LASTEXITCODE -ne 0) { throw "HEAD is not descended from v0.7.56A design-lock base." }

$protected = Invoke-GitText @(
    "diff","--name-only","$V56ABaseHead..HEAD","--",
    "patches/v0.7.55/creaturebridge.incremental.patch",
    "docs/checkpoints/V0.7.55_GOLDEN_DEER_RESULT.md"
) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }

if ($protected.Count -gt 0) { throw "Protected verified v0.7.55 content changed: $($protected -join ', ')" }

$actual = Get-BytesSha256 (Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.56A/creaturebridge.incremental.patch"))
if ($actual -ne $ExpectedPatchSha) { throw "Patch SHA mismatch: $actual" }

$manifest = Get-Content -LiteralPath (Join-Path $RepoRoot "patches\v0.7.56A\manifest.json") -Raw | ConvertFrom-Json
if ($manifest.patchSha256 -ne $ExpectedPatchSha) { throw "Manifest patch SHA mismatch." }
if ($manifest.promotesMappings -ne $false -or $manifest.readyForRsc7Bake -ne $false -or $manifest.productionRsc7Bake -ne "BLOCKED") {
    throw "Manifest safety contract failed."
}
if ($manifest.v0756B -ne "LOCKED") { throw "v0.7.56B must remain LOCKED." }
if ($manifest.runtimeGates.gate3CacheIdentity -ne "NOT_RUN" -or $manifest.runtimeGates.gate4TrueLocalRotation -ne "NOT_RUN") {
    throw "Runtime gates must remain NOT_RUN in the offline source checkpoint."
}
if ($manifest.expectedTrials -ne 30 -or $manifest.expectedResources -ne 60) {
    throw "Frozen 10x3x2 calibration cardinality drifted."
}
$manifestTargets = @($manifest.frozenCalibrationIds | ForEach-Object { [string]$_ })
if ($manifestTargets.Count -ne $ExpectedTargets.Count -or (Compare-Object $ExpectedTargets $manifestTargets).Count -ne 0) {
    throw "Frozen direct calibration ID set drifted."
}

$temp = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0756a-gate-" + [Guid]::NewGuid().ToString("N"))
$v55 = Join-Path $temp "v55"
$v56 = Join-Path $temp "v56a"

try {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $RepoRoot "scripts\reconstruct-enginebuild.ps1") -Checkpoint v0.7.55 -OutputRoot $v55
    if ($LASTEXITCODE -ne 0) { throw "v0.7.55 reconstruction failed." }

    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $RepoRoot "scripts\reconstruct-enginebuild.ps1") -Checkpoint v0.7.56A -OutputRoot $v56
    if ($LASTEXITCODE -ne 0) { throw "v0.7.56A reconstruction failed." }

    $a = Get-TreeMap $v55
    $b = Get-TreeMap $v56
    $all = @($a.Keys + $b.Keys | Sort-Object -Unique)
    $delta = [ordered]@{}
    foreach ($path in $all) {
        if (-not $a.ContainsKey($path)) { $delta[$path] = "Added" }
        elseif (-not $b.ContainsKey($path)) { $delta[$path] = "Deleted" }
        elseif ($a[$path] -ne $b[$path]) { $delta[$path] = "Modified" }
    }

    if ($delta.Count -ne $ExpectedDelta.Count) { throw "Delta count mismatch: $($delta.Keys -join ', ')" }
    foreach ($path in $ExpectedDelta.Keys) {
        if (-not $delta.Contains($path) -or $delta[$path] -ne $ExpectedDelta[$path]) {
            throw "Unexpected delta $path"
        }
    }

    $probe55 = Join-Path $v55 "CodeX.Games.CreatureBridge\Geometry\Rdr2AnimationDiscoveryProbe.cs"
    $probe56 = Join-Path $v56 "CodeX.Games.CreatureBridge\Geometry\Rdr2AnimationDiscoveryProbe.cs"
    if ((Get-ReadyAssignment $probe55) -ne (Get-ReadyAssignment $probe56)) {
        throw "ReadyForRsc7Bake assignment changed."
    }

    $causal = Join-Path $v56 "CodeX.Games.CreatureBridge\Geometry\Rdr2CausalPerturbationOfflineProbe.cs"
    if (-not (Test-Path -LiteralPath $causal)) { throw "v0.7.56A causal source file missing." }
    $text = [System.IO.File]::ReadAllText($causal)

    foreach ($required in @(
        "CTB-RSC8-CAUSAL-PERTURBATION-OFFLINE-v1",
        "zzz_fast_mammal_q5@deer@0_1",
        "CanonicalFrameCount = 50",
        "RepeatCount = 3",
        "PositionEpsilon = 0.000001",
        "RotationEpsilonRad = 0.000001",
        "ScalarEpsilon = 0.000001",
        "PulseDegrees = 2.0",
        "PulseStartNormalized = 0.40",
        "PulseEndNormalized = 0.60",
        "qPrime = normalize(q * deltaQ)",
        "Rsc8AnimChannelRawFloat",
        "ReopenGeneratedYcd",
        "CompareOriginalToNormalized",
        "CompareBaselineToPulse",
        "NonTargetChangedSamples",
        "OFFLINE_READY_RUNTIME_PENDING",
        "RuntimeCacheIdentityGate = \"NOT_RUN\"",
        "TrueLocalRotationGate = \"NOT_RUN\"",
        "V0756B = \"LOCKED\"",
        "ProductionRsc7Bake = \"BLOCKED\""
    )) {
        if (-not $text.Contains($required)) { throw "Missing v0.7.56A marker: $required" }
    }

    foreach ($target in $ExpectedTargets) {
        if (-not $text.Contains($target)) { throw "Frozen target missing from source: $target" }
    }

    foreach ($forbidden in @(
        "SolveRectangularAssignment",
        "Hungarian",
        "GET_PED_BONE_INDEX",
        "DERIVED_DIRECTION_ONLY",
        "ReadyForRsc7Bake = true"
    )) {
        if ($text.Contains($forbidden)) { throw "Forbidden runtime/mapping logic in offline source: $forbidden" }
    }

    if (-not $text.Contains("targetChangedFrames == expectedTargetPulseFrames")) {
        throw "Target pulse-window completeness gate missing."
    }
    if (-not $text.Contains("nonTargetChangedSamples == 0")) {
        throw "Target-only non-target semantic gate missing."
    }
    if (-not $text.Contains("baselineClip.AnimationHash.Hash == pulseClip.AnimationHash.Hash")) {
        throw "Clip animation-reference invariance gate missing."
    }
}
finally {
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp -Recurse -Force }
}

Write-Host "[PASS] v0.7.56A OFFLINE PRE-BUILD DELTA GATE PASSED."
