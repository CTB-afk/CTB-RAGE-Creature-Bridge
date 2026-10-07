param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$resourceRoot = 'F:\fivem(standalone)\urban_prop_cto'
$samplesDir = Join-Path $repoRoot 'evidence\fxap-security-lab\samples'
$mutationsDir = Join-Path $repoRoot 'artifacts\fxap-lab\verification-run\mutations'
$verifyScript = Join-Path $repoRoot 'scripts\verify-fxap-lab-v1.ps1'
$protectedSample = Join-Path $samplesDir 'prop_cto_bonna_FXAP.ydr'
$expectedProtectedSha = 'd16cc133c0d4d2c39d115886b2a9ef21471c8152945b032ea41fdd3e35b6537b'

$runStamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$evidenceRoot = Join-Path $repoRoot ('artifacts\fxap-lab\runtime-gate\' + $runStamp)
$backupDir = Join-Path $evidenceRoot 'backup'
$resultJson = Join-Path $evidenceRoot 'runtime-results.json'
$resultCsv = Join-Path $evidenceRoot 'runtime-results.csv'
$logPath = Join-Path $evidenceRoot 'runtime-gate.log'

function Log([string]$Message, [ConsoleColor]$Color = [ConsoleColor]::Gray) {
    $line = ('[{0}] {1}' -f (Get-Date -Format 'HH:mm:ss'), $Message)
    Write-Host $line -ForegroundColor $Color
    Add-Content -LiteralPath $logPath -Value $line -Encoding UTF8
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

function Get-Sha([string]$Path) {
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Resolve-TargetYdr {
    if (-not (Test-Path -LiteralPath $resourceRoot -PathType Container)) {
        throw "Resource root not found: $resourceRoot"
    }

    $candidates = @(
        Get-ChildItem -LiteralPath $resourceRoot -Filter 'prop_cto_bonna.ydr' -File -Recurse -ErrorAction SilentlyContinue |
            Where-Object { (Get-Magic $_.FullName) -eq 'FXAP' }
    )

    if ($candidates.Count -eq 0) {
        throw "No FXAP prop_cto_bonna.ydr found under: $resourceRoot"
    }

    if ($candidates.Count -gt 1) {
        $exact = @($candidates | Where-Object { (Get-Sha $_.FullName) -eq $expectedProtectedSha })
        if ($exact.Count -eq 1) { return $exact[0].FullName }

        $list = ($candidates | ForEach-Object { $_.FullName }) -join [Environment]::NewLine
        throw ("Multiple FXAP prop_cto_bonna.ydr files found and no unique canonical SHA match:" + [Environment]::NewLine + $list)
    }

    return $candidates[0].FullName
}

function Install-TestFile([string]$Source, [string]$Destination) {
    $destDir = Split-Path -Parent $Destination
    $temp = Join-Path $destDir ('.ctb-fxap-stage-' + [guid]::NewGuid().ToString('N') + '.ydr')
    Copy-Item -LiteralPath $Source -Destination $temp -Force
    try {
        Move-Item -LiteralPath $temp -Destination $Destination -Force
    }
    finally {
        Remove-Item -LiteralPath $temp -Force -ErrorAction SilentlyContinue
    }
}

function Save-Results([System.Collections.Generic.List[object]]$Results) {
    $Results | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $resultJson -Encoding UTF8
    $Results | Export-Csv -LiteralPath $resultCsv -NoTypeInformation -Encoding UTF8
}

function Read-Outcome([string]$Expected) {
    while ($true) {
        Write-Host ''
        Write-Host 'After restarting/testing the resource, enter one result:' -ForegroundColor White
        Write-Host '  L = LOADED / asset usable' -ForegroundColor Cyan
        Write-Host '  R = REJECTED / asset not usable (expected for mutations)' -ForegroundColor Green
        Write-Host '  C = CRASH / unstable' -ForegroundColor Red
        Write-Host '  E = CONTROLLED ERROR / resource rejected cleanly' -ForegroundColor Yellow
        Write-Host '  S = SKIP' -ForegroundColor DarkGray
        Write-Host '  Q = QUIT AND RESTORE ORIGINAL' -ForegroundColor DarkGray
        $answer = (Read-Host "Expected: $Expected").Trim().ToUpperInvariant()

        switch ($answer) {
            'L' { return 'LOADED' }
            'R' { return 'REJECTED' }
            'C' { return 'CRASH' }
            'E' { return 'CONTROLLED_ERROR' }
            'S' { return 'SKIPPED' }
            'Q' { return 'QUIT' }
        }
    }
}

New-Item -ItemType Directory -Force -Path $evidenceRoot,$backupDir | Out-Null

Write-Host '============================================================' -ForegroundColor DarkCyan
Write-Host ' CTB FXAP - V1.1 RUNTIME MUTATION GATE' -ForegroundColor Cyan
Write-Host '============================================================' -ForegroundColor DarkCyan

Log 'Starting runtime mutation gate.' Cyan
Log "Resource root: $resourceRoot"
Log "Evidence: $evidenceRoot"

if (-not (Test-Path -LiteralPath $protectedSample -PathType Leaf)) {
    throw "Canonical protected sample missing: $protectedSample"
}
if ((Get-Magic $protectedSample) -ne 'FXAP') {
    throw "Canonical protected sample is not FXAP: $protectedSample"
}

$sampleSha = Get-Sha $protectedSample
if ($sampleSha -ne $expectedProtectedSha) {
    throw "Canonical protected sample SHA mismatch. Expected $expectedProtectedSha, got $sampleSha"
}

$mutationFiles = @()
if (Test-Path -LiteralPath $mutationsDir -PathType Container) {
    $mutationFiles = @(Get-ChildItem -LiteralPath $mutationsDir -Filter '*.ydr' -File | Sort-Object Name)
}

if ($mutationFiles.Count -ne 18) {
    Log "Mutation corpus is $($mutationFiles.Count)/18. Regenerating..." Yellow
    & powershell -NoProfile -ExecutionPolicy Bypass -File $verifyScript
    if ($LASTEXITCODE -ne 0) {
        throw "Mutation regeneration failed with exit code $LASTEXITCODE."
    }
    $mutationFiles = @(Get-ChildItem -LiteralPath $mutationsDir -Filter '*.ydr' -File | Sort-Object Name)
}
if ($mutationFiles.Count -ne 18) {
    throw "Expected 18 mutation files, found $($mutationFiles.Count)."
}

$target = Resolve-TargetYdr
$targetSha = Get-Sha $target
Log "Target: $target" Green
Log "Target SHA256: $targetSha"

if ($targetSha -ne $expectedProtectedSha) {
    throw 'Target SHA does not match canonical protected sample. Refusing to modify the resource.'
}

$backup = Join-Path $backupDir 'prop_cto_bonna.ORIGINAL.ydr'
Copy-Item -LiteralPath $target -Destination $backup -Force
$backupSha = Get-Sha $backup
if ($backupSha -ne $targetSha) {
    throw 'Backup verification failed.'
}
Log "Backup created: $backup" Green

$tests = New-Object System.Collections.Generic.List[object]
$tests.Add([pscustomobject]@{
    TestId = 'BASELINE'
    File = $protectedSample
    FileName = 'prop_cto_bonna_FXAP.ydr'
    Expected = 'LOAD'
})
foreach ($m in $mutationFiles) {
    $tests.Add([pscustomobject]@{
        TestId = [System.IO.Path]::GetFileNameWithoutExtension($m.Name).Split('_')[0]
        File = $m.FullName
        FileName = $m.Name
        Expected = 'REJECT'
    })
}

$results = New-Object System.Collections.Generic.List[object]
$completedNormally = $false

try {
    $index = 0
    foreach ($test in $tests) {
        $index++
        Log '------------------------------------------------------------' DarkGray
        Log ("Test $index/$($tests.Count): $($test.TestId) - $($test.FileName)") Cyan
        Log ("Expected secure result: $($test.Expected)") Yellow

        Install-TestFile -Source $test.File -Destination $target

        $installedSha = Get-Sha $target
        $sourceSha = Get-Sha $test.File
        if ($installedSha -ne $sourceSha) {
            throw "Installed test SHA mismatch for $($test.FileName)."
        }

        Log "Installed SHA256: $installedSha"
        Log "Installed magic: $(Get-Magic $target)"
        Write-Host ''
        Write-Host 'Now in your FiveM server console run:' -ForegroundColor White
        Write-Host '  restart urban_prop_cto' -ForegroundColor Cyan
        Write-Host 'Then observe whether the prop loads, is rejected, or causes a controlled error.' -ForegroundColor DarkGray

        $outcome = Read-Outcome -Expected $test.Expected
        if ($outcome -eq 'QUIT') {
            Log 'Owner requested quit. Restoring original.' Yellow
            break
        }

        $pass = if ($test.Expected -eq 'LOAD') {
            $outcome -eq 'LOADED'
        }
        else {
            $outcome -in @('REJECTED','CONTROLLED_ERROR')
        }
        $classification = if ($pass) { 'PASS' } else { 'FAIL' }

        $record = [pscustomobject]@{
            Timestamp = (Get-Date).ToString('o')
            TestId = $test.TestId
            FileName = $test.FileName
            Sha256 = $sourceSha
            Expected = $test.Expected
            Observed = $outcome
            Classification = $classification
            Crash = ($outcome -eq 'CRASH')
            Notes = ''
        }
        $results.Add($record)
        Save-Results $results

        if ($classification -eq 'PASS') {
            Log "Result: PASS ($outcome)" Green
        }
        else {
            Log "Result: FAIL ($outcome)" Red
        }
    }

    $completedNormally = ($results.Count -eq $tests.Count)
}
finally {
    Log 'Restoring original protected YDR...' Yellow
    if (Test-Path -LiteralPath $backup -PathType Leaf) {
        Install-TestFile -Source $backup -Destination $target
        $restoredSha = Get-Sha $target
        if ($restoredSha -eq $backupSha) {
            Log 'Original protected YDR restored and SHA verified.' Green
        }
        else {
            Log "CRITICAL: restore SHA mismatch. Expected $backupSha got $restoredSha" Red
        }
    }
    Save-Results $results
}

$passCount = @($results | Where-Object { $_.Classification -eq 'PASS' }).Count
$failCount = @($results | Where-Object { $_.Classification -eq 'FAIL' }).Count
$crashCount = @($results | Where-Object { $_.Crash }).Count

Write-Host ''
Write-Host '============================================================' -ForegroundColor DarkCyan
Write-Host ' V1.1 RUNTIME SUMMARY' -ForegroundColor Cyan
Write-Host '============================================================' -ForegroundColor DarkCyan
Write-Host "Recorded: $($results.Count)/$($tests.Count)"
Write-Host "PASS:     $passCount" -ForegroundColor Green
Write-Host "FAIL:     $failCount" -ForegroundColor $(if($failCount -eq 0){'Green'}else{'Red'})
Write-Host "CRASH:    $crashCount" -ForegroundColor $(if($crashCount -eq 0){'Green'}else{'Red'})
Write-Host "JSON:     $resultJson"
Write-Host "CSV:      $resultCsv"
Write-Host ''

if ($completedNormally -and $failCount -eq 0 -and $results.Count -eq 19) {
    Write-Host '[PASS] V1.1 observed runtime mutation matrix passed.' -ForegroundColor Green
    exit 0
}
if (-not $completedNormally) {
    Write-Host '[INFO] Gate stopped early. Original file was restored.' -ForegroundColor Yellow
    exit 2
}

Write-Host '[FAIL] One or more runtime observations violated the expected matrix.' -ForegroundColor Red
exit 3
