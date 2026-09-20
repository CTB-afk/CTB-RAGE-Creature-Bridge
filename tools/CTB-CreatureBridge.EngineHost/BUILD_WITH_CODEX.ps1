param(
    [Parameter(Mandatory=$true)]
    [string]$CodeXRoot,

    [string]$Configuration = 'Release',
    [string]$Output = ''
)

$ErrorActionPreference = 'Stop'

$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$CodeXRoot = [System.IO.Path]::GetFullPath($CodeXRoot)

if (-not (Test-Path (Join-Path $CodeXRoot 'CodeX.Core\CodeX.Core.csproj'))) {
    throw "CodeXRoot does not look like the CodeX source tree: $CodeXRoot"
}
if (-not (Test-Path (Join-Path $CodeXRoot 'CodeX.Games.GTA5\CodeX.Games.GTA5.csproj'))) {
    throw "CodeX.Games.GTA5 was not found under: $CodeXRoot"
}
if (-not (Test-Path (Join-Path $CodeXRoot 'CodeX.Games.RDR2\CodeX.Games.RDR2.csproj'))) {
    throw "CodeX.Games.RDR2 was not found under: $CodeXRoot"
}

$dotnet = Get-Command dotnet.exe -ErrorAction SilentlyContinue
if (-not $dotnet) {
    throw 'dotnet.exe was not found. Install a .NET SDK (7 or newer), then run this script again.'
}

$bridgeSource = Join-Path $repoRoot 'src\CodeX.Games.CreatureBridge'
$hostSource = Join-Path $repoRoot 'tools\CTB-CreatureBridge.EngineHost'
$bridgeTarget = Join-Path $CodeXRoot 'CodeX.Games.CreatureBridge'
$hostTarget = Join-Path $CodeXRoot 'CTB-CreatureBridge.EngineHost'

# The uploaded CodeX snapshot can contain a misplaced WinForms customization at
# CodeX.Core\BuildSystem\AssetBrowser.cs. It belongs to the Forms layer and makes
# CodeX.Core fail before CreatureBridge is even compiled. It is not needed by the
# headless RPF scanner, so disable it only for the build and always restore it.
$misplacedAssetBrowser = Join-Path $CodeXRoot 'CodeX.Core\BuildSystem\AssetBrowser.cs'
$disabledAssetBrowser = "$misplacedAssetBrowser.ctb-disabled"
$restoreAssetBrowser = $false

# Recover automatically if a prior interrupted CTB build left the temporary file.
if ((Test-Path $disabledAssetBrowser) -and -not (Test-Path $misplacedAssetBrowser)) {
    Move-Item -LiteralPath $disabledAssetBrowser -Destination $misplacedAssetBrowser -Force
}

try {
    if (Test-Path $misplacedAssetBrowser) {
        $candidateText = Get-Content -LiteralPath $misplacedAssetBrowser -Raw
        $looksMisplaced = $candidateText.Contains('namespace CodeX.Forms.Explorer') -and
                          $candidateText.Contains('System.Windows.Forms')
        if ($looksMisplaced) {
            Write-Host '[CTB] Detected misplaced CodeX.Core WinForms AssetBrowser customization.' -ForegroundColor Yellow
            Write-Host '[CTB] Temporarily disabling it for the headless EngineHost build.' -ForegroundColor Yellow
            Move-Item -LiteralPath $misplacedAssetBrowser -Destination $disabledAssetBrowser -Force
            $restoreAssetBrowser = $true
        }
    }

    Write-Host '[CTB] Creating CodeX overlay...' -ForegroundColor Cyan
    if (Test-Path $bridgeTarget) { Remove-Item $bridgeTarget -Recurse -Force }
    if (Test-Path $hostTarget) { Remove-Item $hostTarget -Recurse -Force }
    Copy-Item $bridgeSource $bridgeTarget -Recurse -Force
    Copy-Item $hostSource $hostTarget -Recurse -Force

    # The host was copied one directory deeper than in the CTB repository, so rewrite
    # its project reference to point at the adjacent CreatureBridge project.
    $hostProj = Join-Path $hostTarget 'CTB-CreatureBridge.EngineHost.csproj'
    $xml = Get-Content $hostProj -Raw
    $xml = $xml.Replace('..\..\src\CodeX.Games.CreatureBridge\CodeX.Games.CreatureBridge.csproj', '..\CodeX.Games.CreatureBridge\CodeX.Games.CreatureBridge.csproj')
    Set-Content $hostProj $xml -Encoding UTF8

    if ([string]::IsNullOrWhiteSpace($Output)) {
        $Output = Join-Path $repoRoot 'artifacts\engine-host\win-x64'
    }
    $Output = [System.IO.Path]::GetFullPath($Output)
    New-Item -ItemType Directory -Force -Path $Output | Out-Null

    Write-Host '[CTB] Publishing Engine Host...' -ForegroundColor Cyan
    # Self-contained avoids requiring the EOL .NET 7 runtime on the test PC even
    # though the current CodeX source projects still target net7.0-windows.
    & dotnet publish $hostProj -c $Configuration -r win-x64 --self-contained true -o $Output
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

    $exe = Join-Path $Output 'CTB-CreatureBridge.EngineHost.exe'
    if (-not (Test-Path $exe)) { throw "Build completed but Engine Host EXE was not found: $exe" }

    Write-Host ''
    Write-Host '[CTB] Engine Host ready:' -ForegroundColor Green
    Write-Host $exe -ForegroundColor Green
    Write-Host ''
    Write-Host 'Example:'
    Write-Host ('  & "{0}" scan --game rdr2 --folder "F:\SteamLibrary\steamapps\common\Red Dead Redemption 2" --creature deer --output rdr-deer.json' -f $exe)
}
finally {
    if ($restoreAssetBrowser -and (Test-Path $disabledAssetBrowser)) {
        Move-Item -LiteralPath $disabledAssetBrowser -Destination $misplacedAssetBrowser -Force
        Write-Host '[CTB] Restored CodeX.Core\BuildSystem\AssetBrowser.cs.' -ForegroundColor DarkGray
    }
}
