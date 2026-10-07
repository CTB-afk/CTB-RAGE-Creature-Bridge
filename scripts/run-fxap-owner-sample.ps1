param(
    [string[]]$SearchRoot = @(),
    [string]$SamplePack = '',
    [switch]$SkipCodeX,
    [switch]$ForceImport
)

$ErrorActionPreference = 'Stop'
$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$importScript = Join-Path $PSScriptRoot 'import-fxap-owner-samples.ps1'
$verifyScript = Join-Path $PSScriptRoot 'verify-fxap-lab-v1.ps1'

function Assert-PowerShellSyntax([string]$Path) {
    $tokens = $null
    $errors = $null
    [void][System.Management.Automation.Language.Parser]::ParseFile(
        $Path,
        [ref]$tokens,
        [ref]$errors
    )

    if ($errors.Count -gt 0) {
        Write-Host "[SYNTAX FAIL] $Path" -ForegroundColor Red
        foreach ($err in $errors) {
            Write-Host ("  Line {0}, Col {1}: {2}" -f $err.Extent.StartLineNumber, $err.Extent.StartColumnNumber, $err.Message) -ForegroundColor Red
        }
        throw "PowerShell syntax validation failed: $Path"
    }

    Write-Host "[SYNTAX PASS] $Path" -ForegroundColor DarkGray
}

Write-Host '============================================================' -ForegroundColor DarkCyan
Write-Host ' CTB FXAP OWNER SAMPLE - IMPORT + VERIFY' -ForegroundColor Cyan
Write-Host '============================================================' -ForegroundColor DarkCyan

Write-Host '[0/2] PowerShell syntax preflight...' -ForegroundColor Cyan
Assert-PowerShellSyntax $importScript
Assert-PowerShellSyntax $verifyScript

$importArgs = @()
if ($SearchRoot.Count -gt 0) {
    foreach ($root in $SearchRoot) {
        $importArgs += @('-SearchRoot', $root)
    }
}
if (-not [string]::IsNullOrWhiteSpace($SamplePack)) {
    $importArgs += @('-SamplePack', $SamplePack)
}
if ($ForceImport) {
    $importArgs += '-Force'
}

Write-Host '[1/2] Importing/validating owner samples...' -ForegroundColor Cyan
& powershell -NoProfile -ExecutionPolicy Bypass -File $importScript @importArgs
if ($LASTEXITCODE -ne 0) {
    throw "Owner sample import failed: $LASTEXITCODE"
}

Write-Host ''
Write-Host '[2/2] Running real-sample FXAP verification...' -ForegroundColor Cyan
if ($SkipCodeX) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $verifyScript
}
else {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $verifyScript -WithCodeX
}
if ($LASTEXITCODE -ne 0) {
    throw "FXAP real-sample verification failed: $LASTEXITCODE"
}

Write-Host ''
Write-Host '[PASS] CTB FXAP owner-sample workflow completed.' -ForegroundColor Green
Write-Host "Results: $repoRoot\artifacts\fxap-lab\verification-run" -ForegroundColor Green
