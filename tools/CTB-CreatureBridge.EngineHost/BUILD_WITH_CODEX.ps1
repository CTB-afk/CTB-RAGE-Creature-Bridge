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
    throw 'dotnet.exe was not found. Install the .NET 7/8 SDK, then run this script again.'
}

$bridgeSource = Join-Path $repoRoot 'src\CodeX.Games.CreatureBridge'
$hostSource = Join-Path $repoRoot 'tools\CTB-CreatureBridge.EngineHost'
$bridgeTarget = Join-Path $CodeXRoot 'CodeX.Games.CreatureBridge'
$hostTarget = Join-Path $CodeXRoot 'CTB-CreatureBridge.EngineHost'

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
& dotnet publish $hostProj -c $Configuration -r win-x64 --self-contained false -o $Output
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

$exe = Join-Path $Output 'CTB-CreatureBridge.EngineHost.exe'
if (-not (Test-Path $exe)) { throw "Build completed but Engine Host EXE was not found: $exe" }

Write-Host ''
Write-Host '[CTB] Engine Host ready:' -ForegroundColor Green
Write-Host $exe -ForegroundColor Green
Write-Host ''
Write-Host 'Example:'
Write-Host ('  & "{0}" scan --game rdr2 --folder "F:\SteamLibrary\steamapps\common\Red Dead Redemption 2" --creature deer --output rdr-deer.json' -f $exe)
