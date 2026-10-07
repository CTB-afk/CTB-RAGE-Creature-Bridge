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

Write-Host '[GATE] CTB-FXAP-Lab V1 source/build/self-test' -ForegroundColor Cyan
if ($WithCodeX) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithCodeX
}
else {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript
}
if ($LASTEXITCODE -ne 0) { throw "BUILD/selftest gate failed: $LASTEXITCODE" }

if (
    -not [string]::IsNullOrWhiteSpace($OpenYdr) -and
    -not [string]::IsNullOrWhiteSpace($ProtectedYdr) -and
    -not [string]::IsNullOrWhiteSpace($PeerProtectedYdr)
) {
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
