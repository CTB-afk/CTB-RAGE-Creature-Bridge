param(
    [switch]$WithCodeX,
    [string]$CodeXRoot = '',
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$mainProject = Join-Path $PSScriptRoot 'CTB-FXAP-Lab.csproj'

$dotnet = Get-Command dotnet.exe -ErrorAction SilentlyContinue
if (-not $dotnet) {
    throw 'dotnet.exe was not found. This repository pins .NET SDK 10.0.401.'
}

Write-Host '[CTB-FXAP-Lab] Building main CLI...' -ForegroundColor Cyan
& dotnet build $mainProject -c $Configuration
if ($LASTEXITCODE -ne 0) { throw "Main build failed with exit code $LASTEXITCODE" }

Write-Host '[CTB-FXAP-Lab] Running self-test...' -ForegroundColor Cyan
& dotnet run --project $mainProject -c $Configuration --no-build -- selftest
if ($LASTEXITCODE -ne 0) { throw "Self-test failed with exit code $LASTEXITCODE" }

if (-not $WithCodeX) {
    Write-Host '[CTB-FXAP-Lab] Main CLI PASS. CodeX oracle not requested.' -ForegroundColor Green
    exit 0
}

if ([string]::IsNullOrWhiteSpace($CodeXRoot)) {
    $CodeXRoot = Join-Path $repoRoot 'Ref\CodeX-main'
}
$CodeXRoot = [System.IO.Path]::GetFullPath($CodeXRoot)

$gtaProject = Join-Path $CodeXRoot 'CodeX.Games.GTA5\CodeX.Games.GTA5.csproj'
if (-not (Test-Path $gtaProject)) {
    throw "CodeX.Games.GTA5 project not found under: $CodeXRoot"
}

$oracleProject = Join-Path $PSScriptRoot 'CodeXOracle\CTB-FXAP-CodeXOracle.csproj'
$oracleOut = Join-Path $repoRoot 'artifacts\fxap-lab\codex-oracle'
New-Item -ItemType Directory -Force -Path $oracleOut | Out-Null

$misplacedAssetBrowser = Join-Path $CodeXRoot 'CodeX.Core\BuildSystem\AssetBrowser.cs'
$disabledAssetBrowser = "$misplacedAssetBrowser.ctb-fxap-disabled"
$restoreAssetBrowser = $false

try {
    if ((Test-Path $disabledAssetBrowser) -and -not (Test-Path $misplacedAssetBrowser)) {
        Move-Item -LiteralPath $disabledAssetBrowser -Destination $misplacedAssetBrowser -Force
    }

    if (Test-Path $misplacedAssetBrowser) {
        $candidateText = Get-Content -LiteralPath $misplacedAssetBrowser -Raw
        $looksMisplaced = $candidateText.Contains('namespace CodeX.Forms.Explorer') -and
                          $candidateText.Contains('System.Windows.Forms')
        if ($looksMisplaced) {
            Write-Host '[CTB-FXAP-Lab] Temporarily disabling misplaced CodeX.Core AssetBrowser.cs.' -ForegroundColor Yellow
            Move-Item -LiteralPath $misplacedAssetBrowser -Destination $disabledAssetBrowser -Force
            $restoreAssetBrowser = $true
        }
    }

    Write-Host '[CTB-FXAP-Lab] Publishing CodeX semantic oracle...' -ForegroundColor Cyan
    & dotnet publish $oracleProject -c $Configuration -r win-x64 --self-contained true -o $oracleOut
    if ($LASTEXITCODE -ne 0) { throw "CodeX oracle publish failed with exit code $LASTEXITCODE" }

    $oracleExe = Join-Path $oracleOut 'CTB-FXAP-CodeXOracle.exe'
    if (-not (Test-Path $oracleExe)) { throw "CodeX oracle EXE was not produced: $oracleExe" }

    Write-Host '[CTB-FXAP-Lab] PASS' -ForegroundColor Green
    Write-Host "Main project : $mainProject"
    Write-Host "CodeX oracle : $oracleExe"
}
finally {
    if ($restoreAssetBrowser -and (Test-Path $disabledAssetBrowser)) {
        Move-Item -LiteralPath $disabledAssetBrowser -Destination $misplacedAssetBrowser -Force
        Write-Host '[CTB-FXAP-Lab] Restored CodeX.Core\BuildSystem\AssetBrowser.cs.' -ForegroundColor DarkGray
    }
}
