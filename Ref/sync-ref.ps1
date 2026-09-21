[CmdletBinding()]
param(
    [string]$CodeXRoot = "F:\Project_and_myfile\app\CodeX-main"
)

$ErrorActionPreference = "Stop"
$RefRoot = $PSScriptRoot
$SourcesRoot = Join-Path $RefRoot "_sources"

if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    throw "git is required."
}

New-Item -ItemType Directory -Path $SourcesRoot -Force | Out-Null

function Sync-GitReference {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][string]$Repository,
        [Parameter(Mandatory = $true)][string]$Branch
    )

    $Destination = Join-Path $SourcesRoot $Name

    if (-not (Test-Path -LiteralPath (Join-Path $Destination ".git"))) {
        Write-Host "[CTB] Cloning $Name..."
        git clone --branch $Branch --single-branch $Repository $Destination
        if ($LASTEXITCODE -ne 0) { throw "git clone failed for $Name" }
    }
    else {
        Write-Host "[CTB] Updating $Name..."
        git -C $Destination fetch origin $Branch --prune
        if ($LASTEXITCODE -ne 0) { throw "git fetch failed for $Name" }
        git -C $Destination checkout $Branch
        if ($LASTEXITCODE -ne 0) { throw "git checkout failed for $Name" }
        git -C $Destination reset --hard "origin/$Branch"
        if ($LASTEXITCODE -ne 0) { throw "git reset failed for $Name" }
    }

    $Sha = (git -C $Destination rev-parse HEAD).Trim()
    Write-Host "[PASS] $Name -> $Sha"
}

if (Test-Path -LiteralPath $CodeXRoot) {
    Write-Host "[PASS] CodeX-main local source -> $CodeXRoot"
}
else {
    Write-Warning "CodeX-main local source was not found at: $CodeXRoot"
}

Sync-GitReference -Name "Sollumz_GTA5" -Repository "https://github.com/Sollumz/Sollumz.git" -Branch "main"
Sync-GitReference -Name "Sollumz_RDR" -Repository "https://github.com/Sollumz/Sollumz_RDR.git" -Branch "main"
Sync-GitReference -Name "CodeWalker" -Repository "https://github.com/dexyfex/CodeWalker.git" -Branch "master"

Write-Host "[CTB] Reference sync complete."
Write-Host "[CTB] Local reference sources: $SourcesRoot"
