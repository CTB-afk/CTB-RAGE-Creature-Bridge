param(
    [switch]$WithCodeX,
    [string]$OpenYdr = '',
    [string]$ProtectedYdr = '',
    [string]$PeerProtectedYdr = ''
)

$ErrorActionPreference = 'Stop'
$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$buildScript = Join-Path $repoRoot 'tools\CTB-FXAP-Lab\BUILD.ps1'
$runScript = Join-Path $repoRoot 'tools\CTB-FXAP-Lab\RUN.ps1'

$repoSamples = Join-Path $repoRoot 'evidence\fxap-security-lab\samples'
$repoOpen = Join-Path $repoSamples 'prop_cto_bonna_OPEN.ydr'
$repoProtected = Join-Path $repoSamples 'prop_cto_bonna_FXAP.ydr'
$repoPeer = Join-Path $repoSamples 'prop_cto_edgymint_FXAP.ydr'

function Get-Magic([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return '' }

    $buffer = New-Object byte[] 4
    $stream = [System.IO.File]::Open(
        $Path,
        [System.IO.FileMode]::Open,
        [System.IO.FileAccess]::Read,
        [System.IO.FileShare]::ReadWrite
    )
    try {
        $read = $stream.Read($buffer, 0, 4)
    }
    finally {
        $stream.Dispose()
    }

    if ($read -lt 4) { return '' }
    return [System.Text.Encoding]::ASCII.GetString($buffer, 0, 4)
}

$sampleArgs = @($OpenYdr, $ProtectedYdr, $PeerProtectedYdr)
$providedCount = @($sampleArgs | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }).Count

if (($providedCount -gt 0) -and ($providedCount -lt 3)) {
    throw 'Real-sample mode requires all three paths: -OpenYdr, -ProtectedYdr, and -PeerProtectedYdr.'
}

if ($providedCount -eq 0) {
    if (
        (Get-Magic $repoOpen) -eq 'RSC7' -and
        (Get-Magic $repoProtected) -eq 'FXAP' -and
        (Get-Magic $repoPeer) -eq 'FXAP'
    ) {
        $OpenYdr = $repoOpen
        $ProtectedYdr = $repoProtected
        $PeerProtectedYdr = $repoPeer
        $providedCount = 3
        Write-Host '[GATE] Using repo-local owner samples automatically.' -ForegroundColor Cyan
    }
}

$runRealSample = ($providedCount -eq 3)

if ($runRealSample) {
    $samples = [ordered]@{
        OpenYdr = $OpenYdr
        ProtectedYdr = $ProtectedYdr
        PeerProtectedYdr = $PeerProtectedYdr
    }

    $resolvedSamples = [ordered]@{}
    foreach ($entry in $samples.GetEnumerator()) {
        # Validate each source entry without mutating the collection being
        # enumerated. PowerShell OrderedDictionary invalidates its enumerator
        # when an item is assigned during foreach.
        $resolved = [System.IO.Path]::GetFullPath([string]$entry.Value)
        if (-not (Test-Path -LiteralPath $resolved -PathType Leaf)) {
            throw "$($entry.Key) file not found: $resolved"
        }
        $resolvedSamples.Add([string]$entry.Key, $resolved)
    }
    $samples = $resolvedSamples

    if ((Get-Magic $samples.OpenYdr) -ne 'RSC7') {
        throw "OpenYdr must begin with RSC7: $($samples.OpenYdr)"
    }
    if ((Get-Magic $samples.ProtectedYdr) -ne 'FXAP') {
        throw "ProtectedYdr must begin with FXAP: $($samples.ProtectedYdr)"
    }
    if ((Get-Magic $samples.PeerProtectedYdr) -ne 'FXAP') {
        throw "PeerProtectedYdr must begin with FXAP: $($samples.PeerProtectedYdr)"
    }

    $OpenYdr = $samples.OpenYdr
    $ProtectedYdr = $samples.ProtectedYdr
    $PeerProtectedYdr = $samples.PeerProtectedYdr

    Write-Host '[GATE] Real-sample preflight PASS' -ForegroundColor Green
    Write-Host "  OpenYdr          : $OpenYdr" -ForegroundColor DarkGray
    Write-Host "  ProtectedYdr     : $ProtectedYdr" -ForegroundColor DarkGray
    Write-Host "  PeerProtectedYdr : $PeerProtectedYdr" -ForegroundColor DarkGray
}
else {
    Write-Host '[INFO] No repo-local owner samples found. Running build/self-test only.' -ForegroundColor Yellow
    Write-Host '[INFO] To install them automatically: .\scripts\import-fxap-owner-samples.ps1' -ForegroundColor Yellow
}

Write-Host '[GATE] CTB-FXAP-Lab V1 source/build/self-test' -ForegroundColor Cyan
if ($WithCodeX) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithCodeX
}
else {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript
}
if ($LASTEXITCODE -ne 0) { throw "BUILD/selftest gate failed: $LASTEXITCODE" }

if ($runRealSample) {
    $out = Join-Path $repoRoot 'artifacts\fxap-lab\verification-run'
    $args = @(
        'all',
        '--open', $OpenYdr,
        '--protected', $ProtectedYdr,
        '--peer', $PeerProtectedYdr,
        '--output', $out
    )

    if ($WithCodeX) {
        $oracle = Join-Path $repoRoot 'artifacts\fxap-lab\codex-oracle\CTB-FXAP-CodeXOracle.exe'
        $args += @('--codex-oracle', $oracle)
    }

    & $runScript @args
    if ($LASTEXITCODE -ne 0) { throw "Real-sample verification failed: $LASTEXITCODE" }
    Write-Host "[GATE] Real-sample output: $out" -ForegroundColor Green
}

Write-Host '[PASS] CTB-FXAP-Lab V1 verification gate passed.' -ForegroundColor Green
