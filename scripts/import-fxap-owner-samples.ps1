param(
    [string[]]$SearchRoot = @(),
    [string]$SamplePack = '',
    [switch]$Force
)

$ErrorActionPreference = 'Stop'

$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$samplesDir = Join-Path $repoRoot 'evidence\fxap-security-lab\samples'
New-Item -ItemType Directory -Force -Path $samplesDir | Out-Null

$openTarget = Join-Path $samplesDir 'prop_cto_bonna_OPEN.ydr'
$protectedTarget = Join-Path $samplesDir 'prop_cto_bonna_FXAP.ydr'
$peerTarget = Join-Path $samplesDir 'prop_cto_edgymint_FXAP.ydr'
$manifestTarget = Join-Path $samplesDir '.local-manifest.json'

function Get-Magic([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return '' }
    $bytes = [System.IO.File]::ReadAllBytes($Path)
    if ($bytes.Length -lt 4) { return '' }
    return [System.Text.Encoding]::ASCII.GetString($bytes, 0, 4)
}

function Test-Sample([string]$Path, [string]$ExpectedMagic) {
    return (Test-Path -LiteralPath $Path -PathType Leaf) -and ((Get-Magic $Path) -eq $ExpectedMagic)
}

function Copy-Sample([string]$Source, [string]$Target, [string]$ExpectedMagic) {
    if (-not (Test-Sample $Source $ExpectedMagic)) {
        throw "Refusing sample with wrong magic. Expected ${ExpectedMagic}: $Source"
    }
    Copy-Item -LiteralPath $Source -Destination $Target -Force
    Write-Host "[IMPORT] $ExpectedMagic -> $Target" -ForegroundColor Green
}

function Get-7Zip {
    $commands = @('7z.exe','7zz.exe','7z','7zz')
    foreach ($name in $commands) {
        $cmd = Get-Command $name -ErrorAction SilentlyContinue
        if ($cmd) { return $cmd.Source }
    }
    $known = @(
        'C:\Program Files\7-Zip\7z.exe',
        'C:\Program Files (x86)\7-Zip\7z.exe'
    )
    foreach ($path in $known) {
        if (Test-Path -LiteralPath $path -PathType Leaf) { return $path }
    }
    return $null
}

function Add-SearchRoot([System.Collections.Generic.List[string]]$List, [string]$Path) {
    if ([string]::IsNullOrWhiteSpace($Path)) { return }
    try { $full = [System.IO.Path]::GetFullPath($Path) } catch { return }
    if ((Test-Path -LiteralPath $full -PathType Container) -and -not $List.Contains($full)) {
        $List.Add($full)
    }
}

function Find-NamedFiles([string[]]$Roots, [string]$Name) {
    $items = New-Object System.Collections.Generic.List[string]
    foreach ($root in $Roots) {
        Write-Host "[SEARCH] $Name under $root" -ForegroundColor DarkGray
        try {
            Get-ChildItem -LiteralPath $root -Filter $Name -File -Recurse -ErrorAction SilentlyContinue |
                ForEach-Object {
                    if (-not $items.Contains($_.FullName)) { $items.Add($_.FullName) }
                }
        } catch { }
    }
    return $items.ToArray()
}

function Import-FromDirectory([string]$Root) {
    $open = Get-ChildItem -LiteralPath $Root -Filter 'prop_cto_bonna*.ydr' -File -Recurse -ErrorAction SilentlyContinue |
        Where-Object { (Get-Magic $_.FullName) -eq 'RSC7' } |
        Select-Object -First 1

    $protected = Get-ChildItem -LiteralPath $Root -Filter 'prop_cto_bonna*.ydr' -File -Recurse -ErrorAction SilentlyContinue |
        Where-Object { (Get-Magic $_.FullName) -eq 'FXAP' } |
        Select-Object -First 1

    $peer = Get-ChildItem -LiteralPath $Root -Filter 'prop_cto_edgymint*.ydr' -File -Recurse -ErrorAction SilentlyContinue |
        Where-Object { (Get-Magic $_.FullName) -eq 'FXAP' } |
        Select-Object -First 1

    if ($open -and -not (Test-Sample $openTarget 'RSC7')) { Copy-Sample $open.FullName $openTarget 'RSC7' }
    if ($protected -and -not (Test-Sample $protectedTarget 'FXAP')) { Copy-Sample $protected.FullName $protectedTarget 'FXAP' }
    if ($peer -and -not (Test-Sample $peerTarget 'FXAP')) { Copy-Sample $peer.FullName $peerTarget 'FXAP' }
}

function Import-ZipPack([string]$ZipPath) {
    if (-not (Test-Path -LiteralPath $ZipPath -PathType Leaf)) { return }
    Write-Host "[IMPORT] Found owner sample pack: $ZipPath" -ForegroundColor Cyan
    $temp = Join-Path $env:TEMP ('ctb-fxap-owner-pack-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force -Path $temp | Out-Null
    try {
        Expand-Archive -LiteralPath $ZipPath -DestinationPath $temp -Force
        Import-FromDirectory $temp
    }
    finally {
        Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue
    }
}

function Import-7zPack([string]$ArchivePath) {
    if (-not (Test-Path -LiteralPath $ArchivePath -PathType Leaf)) { return }
    $sevenZip = Get-7Zip
    if (-not $sevenZip) {
        Write-Warning "Found $ArchivePath but 7-Zip is not installed/found. Install 7-Zip or use CTB_FXAP_OWNER_SAMPLES.zip."
        return
    }

    Write-Host "[IMPORT] Extracting $ArchivePath with $sevenZip" -ForegroundColor Cyan
    $temp = Join-Path $env:TEMP ('ctb-fxap-7z-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force -Path $temp | Out-Null
    try {
        & $sevenZip x '-y' "-o$temp" $ArchivePath | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "7-Zip extraction failed: $LASTEXITCODE" }
        Import-FromDirectory $temp
    }
    finally {
        Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue
    }
}

if (-not $Force) {
    if (
        (Test-Sample $openTarget 'RSC7') -and
        (Test-Sample $protectedTarget 'FXAP') -and
        (Test-Sample $peerTarget 'FXAP')
    ) {
        Write-Host '[PASS] Owner samples are already installed.' -ForegroundColor Green
    }
}

if ($Force -or -not (
    (Test-Sample $openTarget 'RSC7') -and
    (Test-Sample $protectedTarget 'FXAP') -and
    (Test-Sample $peerTarget 'FXAP')
)) {
    $roots = New-Object 'System.Collections.Generic.List[string]'
    Add-SearchRoot $roots (Get-Location).Path
    Add-SearchRoot $roots $repoRoot
    Add-SearchRoot $roots (Split-Path $repoRoot -Parent)
    Add-SearchRoot $roots (Join-Path $env:USERPROFILE 'Downloads')
    Add-SearchRoot $roots (Join-Path $env:USERPROFILE 'Desktop')

    # Owner workstation defaults (authorized CTB-owned samples).
    # These are probed only when they exist, so other machines remain unaffected.
    Add-SearchRoot $roots 'F:\fivem(standalone)\urban_prop_cto'
    Add-SearchRoot $roots 'F:\Project_and_myfile\Keymaster Upload\urban_prop_cto'

    foreach ($root in $SearchRoot) { Add-SearchRoot $roots $root }

    if (-not [string]::IsNullOrWhiteSpace($SamplePack)) {
        $pack = [System.IO.Path]::GetFullPath($SamplePack)
        if ($pack.ToLowerInvariant().EndsWith('.zip')) { Import-ZipPack $pack }
        elseif ($pack.ToLowerInvariant().EndsWith('.7z')) { Import-7zPack $pack }
        else { throw "Unsupported -SamplePack extension: $pack" }
    }

    if (-not (
        (Test-Sample $openTarget 'RSC7') -and
        (Test-Sample $protectedTarget 'FXAP') -and
        (Test-Sample $peerTarget 'FXAP')
    )) {
        foreach ($root in $roots) {
            Import-FromDirectory $root
            if (
                (Test-Sample $openTarget 'RSC7') -and
                (Test-Sample $protectedTarget 'FXAP') -and
                (Test-Sample $peerTarget 'FXAP')
            ) { break }
        }
    }

    if (-not (Test-Sample $openTarget 'RSC7')) {
        $openCandidates = Find-NamedFiles $roots.ToArray() 'prop_cto_bonna.ydr' |
            Where-Object { (Get-Magic $_) -eq 'RSC7' }
        if ($openCandidates.Count -gt 0) { Copy-Sample $openCandidates[0] $openTarget 'RSC7' }
    }

    if (-not ((Test-Sample $protectedTarget 'FXAP') -and (Test-Sample $peerTarget 'FXAP'))) {
        $zipPacks = Find-NamedFiles $roots.ToArray() 'CTB_FXAP_OWNER_SAMPLES.zip'
        foreach ($zip in $zipPacks) {
            Import-ZipPack $zip
            if ((Test-Sample $protectedTarget 'FXAP') -and (Test-Sample $peerTarget 'FXAP')) { break }
        }
    }

    if (-not ((Test-Sample $protectedTarget 'FXAP') -and (Test-Sample $peerTarget 'FXAP'))) {
        $archives = Find-NamedFiles $roots.ToArray() 'urban_prop_cto.7z'
        foreach ($archive in $archives) {
            Import-7zPack $archive
            if ((Test-Sample $protectedTarget 'FXAP') -and (Test-Sample $peerTarget 'FXAP')) { break }
        }
    }
}

$missing = @()
if (-not (Test-Sample $openTarget 'RSC7')) { $missing += 'prop_cto_bonna_OPEN.ydr (RSC7)' }
if (-not (Test-Sample $protectedTarget 'FXAP')) { $missing += 'prop_cto_bonna_FXAP.ydr (FXAP)' }
if (-not (Test-Sample $peerTarget 'FXAP')) { $missing += 'prop_cto_edgymint_FXAP.ydr (FXAP)' }

if ($missing.Count -gt 0) {
    Write-Host ''
    Write-Host '[MISSING] Could not auto-import all owner samples:' -ForegroundColor Red
    $missing | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
    Write-Host ''
    Write-Host 'Supported automatic sources:' -ForegroundColor Yellow
    Write-Host '  - exact YDR files in Downloads/Desktop/repo parent' -ForegroundColor Yellow
    Write-Host '  - CTB_FXAP_OWNER_SAMPLES.zip' -ForegroundColor Yellow
    Write-Host '  - urban_prop_cto.7z when 7-Zip is installed' -ForegroundColor Yellow
    throw 'Owner sample import incomplete.'
}

$records = @(
    [ordered]@{ role='open'; path=$openTarget; magic=Get-Magic $openTarget },
    [ordered]@{ role='protected'; path=$protectedTarget; magic=Get-Magic $protectedTarget },
    [ordered]@{ role='peer'; path=$peerTarget; magic=Get-Magic $peerTarget }
)

foreach ($record in $records) {
    $item = Get-Item -LiteralPath $record.path
    $record['size'] = $item.Length
    $record['sha256'] = (Get-FileHash -LiteralPath $record.path -Algorithm SHA256).Hash.ToLowerInvariant()
}

$manifest = [ordered]@{
    schema = 'ctb.fxap.owner-samples.v1'
    importedAtUtc = [DateTime]::UtcNow.ToString('o')
    gitTracked = $false
    samples = $records
}

$manifest | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $manifestTarget -Encoding UTF8

Write-Host ''
Write-Host '[PASS] Owner FXAP samples installed locally in the project.' -ForegroundColor Green
foreach ($record in $records) {
    Write-Host ("  {0,-10} {1}  {2} bytes  {3}" -f $record.role, $record.magic, $record.size, $record.sha256) -ForegroundColor DarkGray
}
Write-Host "  Folder     $samplesDir" -ForegroundColor Green
Write-Host ''
Write-Host 'Next:' -ForegroundColor Cyan
Write-Host '  powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify-fxap-lab-v1.ps1 -WithCodeX' -ForegroundColor Cyan
