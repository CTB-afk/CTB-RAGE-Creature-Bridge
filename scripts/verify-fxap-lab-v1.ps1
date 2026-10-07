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

$sampleArgs = @($OpenYdr, $ProtectedYdr, $PeerProtectedYdr)
$providedCount = @($sampleArgs | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }).Count

if (($providedCount -gt 0) -and ($providedCount -lt 3)) {
    throw 'Real-sample mode requires all three paths: -OpenYdr, -ProtectedYdr, and -PeerProtectedYdr.'
}

$runRealSample = ($providedCount -eq 3)

if ($runRealSample) {
    $samples = [ordered]@{
        OpenYdr = $OpenYdr
        ProtectedYdr = $ProtectedYdr
        PeerProtectedYdr = $PeerProtectedYdr
    }

    foreach ($entry in $samples.GetEnumerator()) {
        if ($entry.Value -match '^[A-Za-z]:\PATH(\|$)') {
            throw "$($entry.Key) still uses the example placeholder path: $($entry.Value). Replace C:\PATH\... with the real file path on your PC."
        }

        $resolved = [System.IO.Path]::GetFullPath($entry.Value)
        if (-not (Test-Path -LiteralPath $resolved -PathType Leaf)) {
            throw "$($entry.Key) file not found: $resolved"
        }

        $samples[$entry.Key] = $resolved
    }

    $OpenYdr = $samples.OpenYdr
    $ProtectedYdr = $samples.ProtectedYdr
    $PeerProtectedYdr = $samples.PeerProtectedYdr

    Write-Host '[GATE] Real-sample preflight PASS' -ForegroundColor Green
    Write-Host "  OpenYdr          : $OpenYdr" -ForegroundColor DarkGray
    Write-Host "  ProtectedYdr     : $ProtectedYdr" -ForegroundColor DarkGray
    Write-Host "  PeerProtectedYdr : $PeerProtectedYdr" -ForegroundColor DarkGray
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
