[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"

$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$Baseline = "3cf856cd4d7a05546824dd577705bdd77504aa24"
$V46CheckpointHead = "b28fe0d21eea7b15f9a03abe6353e01ff94761b0"
$V47CheckpointHead = "26739cc021ce018bc71dc3b9d7e6a13e4e5d0872"
$ExpectedPatchSha = "fa9a4c8de2bf499f13907e4a6cbc3cbbe66c437d84794875beae7bae5a71fc46"

$ExpectedDelta = [ordered]@{
    "BUILD_ENGINE.bat" = "Modified"
    "CTB-CreatureBridge.EngineHost/Program.cs" = "Modified"
    "CodeX.Games.CreatureBridge/Geometry/Rdr2AnimationDiscoveryProbe.cs" = "Modified"
    "CodeX.Games.CreatureBridge/README.md" = "Modified"
    "HOTFIX_v0.7.47_TYPED_EXPRESSION_TRACK_BRIDGE.txt" = "Deleted"
    "HOTFIX_v0.7.48_TYPED_FRAME_FILTER_BINDING.txt" = "Added"
    "README.txt" = "Modified"
    "VERSION.txt" = "Modified"
}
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
    throw "HEAD is not descended from official baseline $Baseline."
}
Write-Host "[PASS] HEAD descends from immutable baseline $Baseline"

$protectedV45 = Invoke-GitText @(
    "diff", "--name-only", "$Baseline..HEAD", "--",
    "patches/v0.7.45",
    "Ref/CodeX-main/CodeX.Games.CreatureBridge",
    "Ref/CodeX-main/CTB-CreatureBridge.EngineHost"
) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }
if ($protectedV45.Count -gt 0) {
    throw "Protected v0.7.45 source/reference content changed: $($protectedV45 -join [Environment]::NewLine)"
}
Write-Host "[PASS] Protected v0.7.45 source/reference paths remain untouched."

$protectedV46 = Invoke-GitText @(
    "diff", "--name-only", "$V46CheckpointHead..HEAD", "--",
    "patches/v0.7.46",
    "scripts/verify-v0746-delta.ps1",
    "docs/checkpoints/V0.7.46_BUILD_AND_NAMESPACE_RESULT.md",
    "docs/checkpoints/V0.7.46_EXECUTION_CONTRACT.md"
) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }
if ($protectedV46.Count -gt 0) {
    throw "Protected v0.7.46 checkpoint content changed: $($protectedV46 -join [Environment]::NewLine)"
}
Write-Host "[PASS] Protected v0.7.46 patch/gate/result checkpoint remains untouched."

$protectedV47 = Invoke-GitText @(
    "diff", "--name-only", "$V47CheckpointHead..HEAD", "--",
    "patches/v0.7.47",
    "scripts/verify-v0747-delta.ps1",
    "docs/checkpoints/V0.7.47_BUILD_AND_TYPED_EXPRESSION_RESULT.md",
    "docs/checkpoints/V0.7.47_TYPED_EXPRESSION_TRACK_BRIDGE_SOURCE.md"
) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }
if ($protectedV47.Count -gt 0) {
    throw "Protected v0.7.47 checkpoint content changed: $($protectedV47 -join [Environment]::NewLine)"
}
Write-Host "[PASS] Protected v0.7.47 patch/gate/result checkpoint remains untouched."

$patchPath = "patches/v0.7.48/creaturebridge.incremental.patch"
$rawPatch = Get-GitBlobBytes "HEAD" $patchPath
$canonicalPatch = Ensure-TrailingLf $rawPatch
$actualPatchSha = Get-BytesSha256 $canonicalPatch
if ($actualPatchSha -ne $ExpectedPatchSha) {
    throw "v0.7.48 patch SHA mismatch. actual=$actualPatchSha expected=$ExpectedPatchSha"
}
Write-Host "[PASS] v0.7.48 canonical patch SHA-256 = $actualPatchSha"

$patchText = [System.Text.Encoding]::UTF8.GetString($canonicalPatch)
$patchPaths = [regex]::Matches($patchText, '(?m)^diff --git a/(.+?) b/(.+?)$') |
    ForEach-Object { $_.Groups[1].Value } |
    Sort-Object -Unique
$expectedPatchPaths = @($ExpectedDelta.Keys) | Sort-Object
if (($patchPaths -join [Environment]::NewLine) -ne ($expectedPatchPaths -join [Environment]::NewLine)) {
    throw "v0.7.48 patch scope mismatch."
}
Write-Host "[PASS] Patch scope is exactly the approved 8-file delta."

$manifestPath = Join-Path $RepoRoot "patches\v0.7.48\manifest.json"
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if ($manifest.baseCheckpoint -ne "v0.7.47-alpha") { throw "v0.7.48 manifest baseCheckpoint drifted." }
if ($manifest.patchSha256 -ne $ExpectedPatchSha) { throw "v0.7.48 manifest patch SHA drifted." }
if ($manifest.promotesMappings -ne $false) { throw "v0.7.48 must keep promotesMappings=false." }
if ($manifest.readyForRsc7Bake -ne $false) { throw "v0.7.48 must keep readyForRsc7Bake=false." }
if ($manifest.fuzzyNameMatching -ne $false) { throw "v0.7.48 must keep fuzzyNameMatching=false." }
if ($manifest.ordinalPairing -ne $false) { throw "v0.7.48 must keep ordinalPairing=false." }
if ($manifest.productionRsc7Bake -ne "BLOCKED") { throw "Production RSC7 bake must stay BLOCKED." }
Write-Host "[PASS] Manifest safety contract holds."

$TempRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0748-delta-gate-" + [Guid]::NewGuid().ToString("N"))
$BaseOut = Join-Path $TempRoot "v0.7.47"
$DeltaOut = Join-Path $TempRoot "v0.7.48"

try {
    New-Item -ItemType Directory -Path $TempRoot -Force | Out-Null
    $reconstruct = Join-Path $RepoRoot "scripts\reconstruct-enginebuild.ps1"

    & powershell -NoProfile -ExecutionPolicy Bypass -File $reconstruct -Checkpoint v0.7.47 -OutputRoot $BaseOut
    if ($LASTEXITCODE -ne 0) { throw "v0.7.47 reconstruction failed." }

    & powershell -NoProfile -ExecutionPolicy Bypass -File $reconstruct -Checkpoint v0.7.48 -OutputRoot $DeltaOut
    if ($LASTEXITCODE -ne 0) { throw "v0.7.48 reconstruction failed." }

    $baseMap = Get-TreeMap $BaseOut
    $deltaMap = Get-TreeMap $DeltaOut
    $allPaths = @($baseMap.Keys + $deltaMap.Keys) | Sort-Object -Unique
    $actualDelta = @{}

    foreach ($path in $allPaths) {
        $hasBase = $baseMap.ContainsKey($path)
        $hasDelta = $deltaMap.ContainsKey($path)
        if ($hasBase -and -not $hasDelta) { $actualDelta[$path] = "Deleted" }
        elseif (-not $hasBase -and $hasDelta) { $actualDelta[$path] = "Added" }
        elseif ($baseMap[$path] -ne $deltaMap[$path]) { $actualDelta[$path] = "Modified" }
    }

    $actualKeys = @($actualDelta.Keys) | Sort-Object
    $expectedKeys = @($ExpectedDelta.Keys) | Sort-Object
    if (($actualKeys -join [Environment]::NewLine) -ne ($expectedKeys -join [Environment]::NewLine)) {
        throw "Reconstructed-tree delta scope mismatch."
    }
    foreach ($path in $ExpectedDelta.Keys) {
        if ($actualDelta[$path] -ne $ExpectedDelta[$path]) {
            throw "Delta type mismatch for $path. expected=$($ExpectedDelta[$path]) actual=$($actualDelta[$path])"
        }
    }
    Write-Host "[PASS] Reconstructed v0.7.48 differs from v0.7.47 in exactly 8 approved paths."

    $baseProbe = Join-Path $BaseOut "CodeX.Games.CreatureBridge\Geometry\Rdr2AnimationDiscoveryProbe.cs"
    $deltaProbe = Join-Path $DeltaOut "CodeX.Games.CreatureBridge\Geometry\Rdr2AnimationDiscoveryProbe.cs"
    $baseReady = Get-ReadyForRsc7BakeAssignment $baseProbe
    $deltaReady = Get-ReadyForRsc7BakeAssignment $deltaProbe
    if ($baseReady -ne $deltaReady) {
        throw "ReadyForRsc7Bake assignment changed in v0.7.48."
    }
    Write-Host "[PASS] ReadyForRsc7Bake assignment is byte-equivalent after newline normalization."

    $deltaProbeText = [System.IO.File]::ReadAllText($deltaProbe)
    $deltaProgramText = [System.IO.File]::ReadAllText((Join-Path $DeltaOut "CTB-CreatureBridge.EngineHost\Program.cs"))
    $outputToken = ".rsc8-typed-frame-filter-binding.json"
    if (-not $deltaProbeText.Contains($outputToken) -or -not $deltaProgramText.Contains($outputToken)) {
        throw "Typed frame-filter report is not wired into producer + research bundle."
    }

    $requiredTokens = @(
        "new YfdFile(resourceEntry)",
        "Rsc8FrameFilterTrackIdIndex",
        "Full46CalibrationGate",
        "FuzzyNameMatchingAllowed = false",
        "OrdinalPairingAllowed = false",
        "YFD exact-label -> seed-name",
        "PromotionAllowed = false"
    )
    foreach ($token in $requiredTokens) {
        if (-not $deltaProbeText.Contains($token)) { throw "Missing typed frame-filter probe token: $token" }
    }

    $methodStartToken = "private static void WriteRsc8TypedFrameFilterBindingProbe("
    $methodEndToken = "private static void WriteRsc8AnimationTemporalRotationFingerprintProbe("
    $start = $deltaProbeText.IndexOf($methodStartToken, [System.StringComparison]::Ordinal)
    $end = $deltaProbeText.IndexOf($methodEndToken, $start + $methodStartToken.Length, [System.StringComparison]::Ordinal)
    if ($start -lt 0 -or $end -le $start) { throw "Typed frame-filter method boundary was not found." }
    $typedMethod = $deltaProbeText.Substring($start, $end - $start)
    if ($typedMethod.Contains("report.ReadyForRsc7Bake")) { throw "Typed frame-filter probe must not touch ReadyForRsc7Bake." }

    Write-Host "[PASS] Typed YFD parser, exact-label binding path, and strict 46-anchor gate are present."
    Write-Host "[PASS] New report is included in the compact research bundle."
    Write-Host ""
    Write-Host "[PASS] v0.7.48 PRE-BUILD DELTA GATE PASSED."
    Write-Host "[CTB] Mapping promotion remains disabled."
    Write-Host "[CTB] ReadyForRsc7Bake remains NO."
    Write-Host "[CTB] Production RSC7 bake remains BLOCKED."
}
finally {
    if (Test-Path -LiteralPath $TempRoot) {
        Remove-Item -LiteralPath $TempRoot -Recurse -Force
    }
}
