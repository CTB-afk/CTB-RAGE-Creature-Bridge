[CmdletBinding()]
param(
    [string]$LocalCodeX = "F:\Project_and_myfile\app\CodeX-main"
)

$ErrorActionPreference = "Stop"
$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$RepoCodeX = Join-Path $RepoRoot "Ref\CodeX-main"
$ExcludedDirectoryNames = @(".git", ".vs", "bin", "obj", "TestResults")

function Get-SourceManifest([string]$Root) {
    $Root = [System.IO.Path]::GetFullPath($Root).TrimEnd("\")
    if (-not (Test-Path -LiteralPath $Root)) {
        throw "Missing source root: $Root"
    }

    $rows = New-Object System.Collections.Generic.List[object]
    Get-ChildItem -LiteralPath $Root -File -Recurse -Force | ForEach-Object {
        $relative = $_.FullName.Substring($Root.Length).TrimStart("\")
        $segments = $relative -split "[\\/]"
        $skip = $false
        foreach ($segment in $segments) {
            if ($ExcludedDirectoryNames -contains $segment) {
                $skip = $true
                break
            }
        }
        if (-not $skip) {
            $rows.Add([PSCustomObject]@{
                Path = ($relative -replace "\\", "/")
                Size = $_.Length
                SHA256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            })
        }
    }
    return $rows | Sort-Object Path
}

$local = @(Get-SourceManifest $LocalCodeX)
$repo = @(Get-SourceManifest $RepoCodeX)

$localMap = New-Object "System.Collections.Generic.Dictionary[string,object]" ([System.StringComparer]::OrdinalIgnoreCase)
$repoMap = New-Object "System.Collections.Generic.Dictionary[string,object]" ([System.StringComparer]::OrdinalIgnoreCase)

foreach ($row in $local) { $localMap[$row.Path] = $row }
foreach ($row in $repo) { $repoMap[$row.Path] = $row }

$missingInRepo = New-Object System.Collections.Generic.List[string]
$extraInRepo = New-Object System.Collections.Generic.List[string]
$mismatched = New-Object System.Collections.Generic.List[object]

foreach ($path in $localMap.Keys) {
    if (-not $repoMap.ContainsKey($path)) {
        $missingInRepo.Add($path)
        continue
    }
    $a = $localMap[$path]
    $b = $repoMap[$path]
    if ($a.Size -ne $b.Size -or $a.SHA256 -ne $b.SHA256) {
        $mismatched.Add([PSCustomObject]@{
            Path = $path
            LocalSize = $a.Size
            RepoSize = $b.Size
            LocalSHA256 = $a.SHA256
            RepoSHA256 = $b.SHA256
        })
    }
}

foreach ($path in $repoMap.Keys) {
    if (-not $localMap.ContainsKey($path)) {
        $extraInRepo.Add($path)
    }
}

Write-Host "[CTB] Local source files: $($local.Count)"
Write-Host "[CTB] Repo source files : $($repo.Count)"

if ($missingInRepo.Count -gt 0) {
    Write-Host "[FAIL] Missing in Ref/CodeX-main: $($missingInRepo.Count)"
    $missingInRepo | Sort-Object | ForEach-Object { Write-Host "  MISSING  $_" }
}
if ($extraInRepo.Count -gt 0) {
    Write-Host "[FAIL] Extra in Ref/CodeX-main: $($extraInRepo.Count)"
    $extraInRepo | Sort-Object | ForEach-Object { Write-Host "  EXTRA    $_" }
}
if ($mismatched.Count -gt 0) {
    Write-Host "[FAIL] Hash/size mismatches: $($mismatched.Count)"
    $mismatched | Sort-Object Path | Format-Table -AutoSize
}

if ($missingInRepo.Count -eq 0 -and $extraInRepo.Count -eq 0 -and $mismatched.Count -eq 0) {
    Write-Host "[PASS] Ref/CodeX-main matches the owner-local CodeX source byte-for-byte for all non-generated source files."
    exit 0
}

throw "CodeX reference comparison failed."
