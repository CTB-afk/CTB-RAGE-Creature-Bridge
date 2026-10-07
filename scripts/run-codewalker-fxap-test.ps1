param(
    [Parameter(Mandatory = $true)]
    [string]$RepoRoot
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

function Write-Step([string]$Text) {
    Write-Host ""
    Write-Host $Text -ForegroundColor Cyan
}

function Get-Magic([string]$Path) {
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

    if ($read -lt 4) { return 'SHORT' }
    return [System.Text.Encoding]::ASCII.GetString($buffer, 0, 4)
}

function Assert-File([string]$Path, [string]$Label) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "$Label not found: $Path"
    }
}

function Find-CodeWalker {
    $running = Get-Process -ErrorAction SilentlyContinue |
        Where-Object { $_.ProcessName -like 'CodeWalker*' } |
        ForEach-Object {
            try { $_.Path } catch { $null }
        } |
        Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) } |
        Select-Object -First 1

    if ($running) { return $running }

    $explicit = @(
        (Join-Path $RepoRoot 'CodeWalker.exe'),
        'F:\Project_and_myfile\app\CodeWalker\CodeWalker.exe',
        'F:\Project_and_myfile\app\CodeWalker\CodeWalker RPF Explorer.exe',
        (Join-Path $env:USERPROFILE 'Downloads\CodeWalker\CodeWalker.exe'),
        (Join-Path $env:USERPROFILE 'Desktop\CodeWalker\CodeWalker.exe')
    )

    foreach ($candidate in $explicit) {
        if (Test-Path -LiteralPath $candidate -PathType Leaf) {
            return [System.IO.Path]::GetFullPath($candidate)
        }
    }

    $roots = @(
        'F:\Project_and_myfile\app',
        'F:\games',
        (Join-Path $env:USERPROFILE 'Downloads'),
        (Join-Path $env:USERPROFILE 'Desktop')
    ) | Where-Object { Test-Path -LiteralPath $_ -PathType Container }

    foreach ($root in $roots) {
        $found = Get-ChildItem -LiteralPath $root -Filter 'CodeWalker.exe' -File -Recurse -ErrorAction SilentlyContinue |
            Select-Object -First 1 -ExpandProperty FullName
        if ($found) { return $found }
    }

    return $null
}

$RepoRoot = [System.IO.Path]::GetFullPath($RepoRoot.TrimEnd('\'))
$gtav = 'F:\games\Grand Theft Auto V'
$mods = Join-Path $gtav 'mods'
$testDir = Join-Path $mods 'CTB_FXAP_TEST'
$samples = Join-Path $RepoRoot 'evidence\fxap-security-lab\samples'
$mutations = Join-Path $RepoRoot 'artifacts\fxap-lab\verification-run\mutations'
$importer = Join-Path $RepoRoot 'scripts\import-fxap-owner-samples.ps1'
$verify = Join-Path $RepoRoot 'scripts\verify-fxap-lab-v1.ps1'

$open = Join-Path $samples 'prop_cto_bonna_OPEN.ydr'
$protected = Join-Path $samples 'prop_cto_bonna_FXAP.ydr'
$peer = Join-Path $samples 'prop_cto_edgymint_FXAP.ydr'

Write-Host '============================================================' -ForegroundColor DarkCyan
Write-Host ' CTB FXAP - CODEWALKER TEST LAUNCHER' -ForegroundColor Cyan
Write-Host '============================================================' -ForegroundColor DarkCyan
Write-Host '[PASS] Running as Administrator.' -ForegroundColor Green

Write-Step '[1/5] Validating/importing owner samples...'
Assert-File $importer 'Owner sample importer'
& powershell -NoProfile -ExecutionPolicy Bypass -File $importer
if ($LASTEXITCODE -ne 0) {
    throw "Owner sample importer failed with exit code $LASTEXITCODE."
}

Assert-File $open 'OPEN sample'
Assert-File $protected 'Protected sample'
Assert-File $peer 'Peer sample'

if ((Get-Magic $open) -ne 'RSC7') {
    throw "OPEN sample is not RSC7: $open"
}
if ((Get-Magic $protected) -ne 'FXAP') {
    throw "Protected sample is not FXAP: $protected"
}
if ((Get-Magic $peer) -ne 'FXAP') {
    throw "Peer sample is not FXAP: $peer"
}

Write-Step '[2/5] Checking mutation corpus...'
$mutationFiles = @()
if (Test-Path -LiteralPath $mutations -PathType Container) {
    $mutationFiles = @(Get-ChildItem -LiteralPath $mutations -Filter '*.ydr' -File | Sort-Object Name)
}

if ($mutationFiles.Count -ne 18) {
    Write-Host "[INFO] Mutation corpus is $($mutationFiles.Count)/18. Regenerating..." -ForegroundColor Yellow
    Assert-File $verify 'V1 verifier'
    & powershell -NoProfile -ExecutionPolicy Bypass -File $verify
    if ($LASTEXITCODE -ne 0) {
        throw "Mutation regeneration failed with exit code $LASTEXITCODE."
    }

    $mutationFiles = @(
        Get-ChildItem -LiteralPath $mutations -Filter '*.ydr' -File |
            Sort-Object Name
    )
}

if ($mutationFiles.Count -ne 18) {
    throw "Expected 18 mutation files, found $($mutationFiles.Count)."
}
Write-Host "[PASS] Mutation corpus: $($mutationFiles.Count)/18" -ForegroundColor Green

Write-Step '[3/5] Preparing CodeWalker staging folder...'
if (-not (Test-Path -LiteralPath $gtav -PathType Container)) {
    throw "GTA V folder not found: $gtav"
}

New-Item -ItemType Directory -Force -Path $mods | Out-Null
if (Test-Path -LiteralPath $testDir) {
    Remove-Item -LiteralPath $testDir -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $testDir | Out-Null

Copy-Item -LiteralPath $open -Destination (Join-Path $testDir '00_OPEN_RSC7_prop_cto_bonna.ydr') -Force
Copy-Item -LiteralPath $protected -Destination (Join-Path $testDir '00_PROTECTED_FXAP_prop_cto_bonna.ydr') -Force
Copy-Item -LiteralPath $peer -Destination (Join-Path $testDir '00_PEER_FXAP_prop_cto_edgymint.ydr') -Force

foreach ($item in $mutationFiles) {
    Copy-Item -LiteralPath $item.FullName -Destination (Join-Path $testDir $item.Name) -Force
}

$readme = @'
CTB FXAP CODEWALKER TEST
========================

START WITH:
  00_OPEN_RSC7_prop_cto_bonna.ydr

EXPECTED:
  OPEN RSC7:
    CodeWalker should parse/view it as a normal YDR.

  PROTECTED FXAP / PEER FXAP / mutation 01..18:
    CodeWalker may show encrypted, invalid, or blank.
    They are protected test inputs, not plain RSC7 YDR data.

IMPORTANT:
  CodeWalker is only a viewer/oracle here.
  An encrypted/invalid result in CodeWalker does NOT prove that the
  authorized FXAP runtime rejects the mutation.
  V1.1 runtime ACCEPT/REJECT testing is a separate gate.
'@
Set-Content -LiteralPath (Join-Path $testDir '00_README_TEST.txt') -Value $readme -Encoding ASCII

Write-Host '[PASS] Staged OPEN + protected + peer + 18 mutations.' -ForegroundColor Green
Write-Host "       $testDir" -ForegroundColor DarkGray

Write-Step '[4/5] Generating test report...'
$reportPath = Join-Path $testDir 'CTB_CODEWALKER_TEST_REPORT.txt'
$rows = @(
    Get-ChildItem -LiteralPath $testDir -Filter '*.ydr' -File |
        Sort-Object Name |
        ForEach-Object {
            [pscustomobject]@{
                Name = $_.Name
                Magic = Get-Magic $_.FullName
                Size = $_.Length
                Sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            }
        }
)

$reportLines = New-Object System.Collections.Generic.List[string]
$reportLines.Add('CTB FXAP CODEWALKER TEST REPORT')
$reportLines.Add(('Generated: {0}' -f (Get-Date -Format o)))
$reportLines.Add(('Folder: {0}' -f $testDir))
$reportLines.Add(('YDR files: {0}' -f $rows.Count))
$reportLines.Add('')

foreach ($row in $rows) {
    $reportLines.Add(
        ('{0} | magic={1} | size={2} | sha256={3}' -f
            $row.Name, $row.Magic, $row.Size, $row.Sha256)
    )
}

$reportLines | Set-Content -LiteralPath $reportPath -Encoding UTF8

$openStage = Join-Path $testDir '00_OPEN_RSC7_prop_cto_bonna.ydr'
$openRow = $rows | Where-Object { $_.Name -eq '00_OPEN_RSC7_prop_cto_bonna.ydr' } | Select-Object -First 1
if (-not $openRow -or $openRow.Magic -ne 'RSC7') {
    throw 'Staged OPEN sample validation failed.'
}

$fxapRows = @($rows | Where-Object { $_.Name -ne '00_OPEN_RSC7_prop_cto_bonna.ydr' })
Write-Host "[PASS] Report generated: $reportPath" -ForegroundColor Green
Write-Host "[PASS] OPEN staged magic: $($openRow.Magic)" -ForegroundColor Green
Write-Host "[INFO] Non-OPEN staged files: $($fxapRows.Count)" -ForegroundColor DarkGray

Write-Step '[5/5] Locating and launching CodeWalker...'
$codeWalker = Find-CodeWalker
if ($codeWalker) {
    Write-Host "[PASS] CodeWalker: $codeWalker" -ForegroundColor Green
    $cwDir = Split-Path -Parent $codeWalker
    Start-Process -FilePath $codeWalker -ArgumentList 'explorer' -WorkingDirectory $cwDir
}
else {
    Write-Host '[WARN] CodeWalker.exe was not found automatically.' -ForegroundColor Yellow
}

Start-Process -FilePath 'explorer.exe' -ArgumentList ('"{0}"' -f $testDir)

Write-Host ''
Write-Host '============================================================' -ForegroundColor DarkCyan
Write-Host ' READY' -ForegroundColor Green
Write-Host '============================================================' -ForegroundColor DarkCyan
Write-Host ''
Write-Host 'In CodeWalker RPF Explorer navigate to:' -ForegroundColor White
Write-Host '  GTA V > mods > CTB_FXAP_TEST' -ForegroundColor Cyan
Write-Host ''
Write-Host 'Open this FIRST:' -ForegroundColor White
Write-Host '  00_OPEN_RSC7_prop_cto_bonna.ydr' -ForegroundColor Cyan
Write-Host ''
Write-Host 'Expected: OPEN should parse/view as RSC7.' -ForegroundColor Green
Write-Host 'FXAP/mutations may show encrypted/invalid/blank.' -ForegroundColor Yellow
Write-Host ''
Write-Host "Report: $reportPath" -ForegroundColor DarkGray
