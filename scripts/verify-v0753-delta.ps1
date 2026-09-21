[CmdletBinding()]
param()
$ErrorActionPreference = "Stop"
$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$Baseline = "3cf856cd4d7a05546824dd577705bdd77504aa24"
$V53BaseHead = "70045094e3d64efa024056516ed611967e915302"
$ExpectedPatchSha = "55412ef7f1c566011e12cc1fc758b718115873797bcf78582af4686f6087ceb2"
$ExpectedDelta = [ordered]@{
    "BUILD_ENGINE.bat" = "Modified"
    "CTB-CreatureBridge.EngineHost/Program.cs" = "Modified"
    "CodeX.Games.CreatureBridge/Geometry/Rdr2AnimationDiscoveryProbe.cs" = "Modified"
    "CodeX.Games.CreatureBridge/README.md" = "Modified"
    "HOTFIX_v0.7.53_EXACT_SAMPLE_ALTERNATE_MOTION_CENSUS.txt" = "Added"
    "README.txt" = "Modified"
    "VERSION.txt" = "Modified"
}
function Invoke-GitText([string[]]$Arguments) { $output = & git -C $RepoRoot @Arguments 2>&1; if ($LASTEXITCODE -ne 0) { throw "git $($Arguments -join ' ') failed:`n$($output -join [Environment]::NewLine)" }; return @($output) }
function Get-GitBlobBytes([string]$GitPath) { $psi=New-Object System.Diagnostics.ProcessStartInfo; $psi.FileName="git"; $psi.Arguments="-C `"$RepoRoot`" cat-file blob HEAD:$GitPath"; $psi.UseShellExecute=$false; $psi.RedirectStandardOutput=$true; $psi.RedirectStandardError=$true; $psi.CreateNoWindow=$true; $p=New-Object System.Diagnostics.Process; $p.StartInfo=$psi; [void]$p.Start(); $m=New-Object System.IO.MemoryStream; $p.StandardOutput.BaseStream.CopyTo($m); $e=$p.StandardError.ReadToEnd(); $p.WaitForExit(); if($p.ExitCode -ne 0){throw "git cat-file failed for $GitPath : $e"}; return $m.ToArray() }
function Ensure-TrailingLf([byte[]]$Bytes) { if($Bytes.Length -gt 0 -and $Bytes[$Bytes.Length-1] -eq 10){return $Bytes}; $r=New-Object byte[] ($Bytes.Length+1); if($Bytes.Length -gt 0){[Array]::Copy($Bytes,0,$r,0,$Bytes.Length)}; $r[$r.Length-1]=10; return $r }
function Get-BytesSha256([byte[]]$Bytes) { $sha=[System.Security.Cryptography.SHA256]::Create(); try{return ([System.BitConverter]::ToString($sha.ComputeHash($Bytes))).Replace("-","").ToLowerInvariant()} finally{$sha.Dispose()} }
function Get-TreeMap([string]$Root) { $map=@{}; Get-ChildItem -LiteralPath $Root -File -Recurse -Force | ForEach-Object { $rel=$_.FullName.Substring($Root.Length).TrimStart("\") -replace "\\","/"; if($rel -notlike ".git/*" -and $rel -notlike "Engine/*"){$map[$rel]=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()} }; return $map }
function Get-ReadyAssignment([string]$Path) { $text=[System.IO.File]::ReadAllText($Path).Replace("`r`n","`n"); $m=[regex]::Match($text,'report\.ReadyForRsc7Bake\s*=\s*.*?;',[System.Text.RegularExpressions.RegexOptions]::Singleline); if(-not $m.Success){throw "ReadyForRsc7Bake assignment not found: $Path"}; return $m.Value.Trim() }
if(-not (Get-Command git -ErrorAction SilentlyContinue)){throw "git is required."}
& git -C $RepoRoot merge-base --is-ancestor $Baseline HEAD; if($LASTEXITCODE -ne 0){throw "HEAD is not descended from immutable baseline."}
& git -C $RepoRoot merge-base --is-ancestor $V53BaseHead HEAD; if($LASTEXITCODE -ne 0){throw "HEAD is not descended from v0.7.53 research base."}
$protected=Invoke-GitText @("diff","--name-only","$V53BaseHead..HEAD","--","patches/v0.7.52","scripts/verify-v0752-delta.ps1","docs/checkpoints/V0.7.52_GOLDEN_DEER_CLIPTIME_RESULT.md","docs/checkpoints/V0.7.52_BUILD_RESULT.md","docs/checkpoints/V0.7.52_CLIPTIME_CACHEDQUATERNION_SOURCE.md","docs/checkpoints/V0.7.52_EXECUTION_CONTRACT.md") | Where-Object {-not [string]::IsNullOrWhiteSpace($_)}
if($protected.Count -gt 0){throw "Protected v0.7.52 content changed: $($protected -join ', ')"}
$actual=Get-BytesSha256 (Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.53/creaturebridge.incremental.patch")); if($actual -ne $ExpectedPatchSha){throw "Patch SHA mismatch: $actual"}
$manifest=Get-Content -LiteralPath (Join-Path $RepoRoot "patches\v0.7.53\manifest.json") -Raw | ConvertFrom-Json
if($manifest.patchSha256 -ne $ExpectedPatchSha -or $manifest.promotesMappings -ne $false -or $manifest.readyForRsc7Bake -ne $false -or $manifest.productionRsc7Bake -ne "BLOCKED"){throw "Manifest safety contract failed."}
$temp=Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0753-gate-"+[Guid]::NewGuid().ToString("N")); $v52=Join-Path $temp "v52"; $v53=Join-Path $temp "v53"
try {
  & powershell -ExecutionPolicy Bypass -File (Join-Path $RepoRoot "scripts\reconstruct-enginebuild.ps1") -Checkpoint v0.7.52 -OutputRoot $v52; if($LASTEXITCODE -ne 0){throw "v0.7.52 reconstruction failed."}
  & powershell -ExecutionPolicy Bypass -File (Join-Path $RepoRoot "scripts\reconstruct-enginebuild.ps1") -Checkpoint v0.7.53 -OutputRoot $v53; if($LASTEXITCODE -ne 0){throw "v0.7.53 reconstruction failed."}
  $a=Get-TreeMap $v52; $b=Get-TreeMap $v53; $all=@($a.Keys+$b.Keys|Sort-Object -Unique); $delta=[ordered]@{}
  foreach($path in $all){if(-not $a.ContainsKey($path)){$delta[$path]="Added"}elseif(-not $b.ContainsKey($path)){$delta[$path]="Deleted"}elseif($a[$path]-ne$b[$path]){$delta[$path]="Modified"}}
  if($delta.Count -ne $ExpectedDelta.Count){throw "Delta count mismatch: $($delta.Keys -join ', ')"}
  foreach($path in $ExpectedDelta.Keys){if(-not $delta.Contains($path)-or$delta[$path]-ne$ExpectedDelta[$path]){throw "Unexpected delta $path"}}
  $p52=Join-Path $v52 "CodeX.Games.CreatureBridge\Geometry\Rdr2AnimationDiscoveryProbe.cs"; $p53=Join-Path $v53 "CodeX.Games.CreatureBridge\Geometry\Rdr2AnimationDiscoveryProbe.cs"
  if((Get-ReadyAssignment $p52)-ne(Get-ReadyAssignment $p53)){throw "ReadyForRsc7Bake assignment changed."}
  $t52=[System.IO.File]::ReadAllText($p52); $t53=[System.IO.File]::ReadAllText($p53)
  $c52s=$t52.IndexOf("private static object BuildRsc8PoseMatcherPointCloudCalibrationSample"); $c52e=$t52.IndexOf("private static bool TryBuildRsc8NativePoseAtClipStart",$c52s)
  $c53s=$t53.IndexOf("private static object BuildRsc8PoseMatcherPointCloudCalibrationSample"); $c53e=$t53.IndexOf("private static bool TryBuildRsc8NativePoseAtClipStart",$c53s)
  if($t52.Substring($c52s,$c52e-$c52s) -ne $t53.Substring($c53s,$c53e-$c53s)){throw "Verified v0.7.52 direct calibration helper changed."}
  foreach($required in @("v0.7.53-exact-pose-matcher-alternate-motion-census","BuildRsc8PoseMatcherAlternateMotionCensusSample","AlternateMappingAllowed = false","MappingPromotionAllowed = false","HungarianAssignmentAllowed = false","NumericNearestAllowed = false","ScoreDrivenFrameSelectionAllowed = false","9 deterministic equally-spaced times","no alternate BoneId is assigned to a seed bone","ReadyForRsc7Bake remains NO regardless of motion census results.")){if(-not $t53.Contains($required)){throw "Missing marker: $required"}}
  $ms=$t53.IndexOf("private static object BuildRsc8PoseMatcherAlternateMotionCensusSample"); $me=$t53.IndexOf("private static object BuildRsc8PoseMatcherPointCloudCalibrationSample",$ms); if($ms-lt0-or$me-le$ms){throw "Motion census block not isolated."}; $mb=$t53.Substring($ms,$me-$ms)
  if($mb.Contains("SolveRectangularAssignment")-or$mb.Contains("Hungarian")){throw "Assignment solver detected in motion census helper."}
  $hostText=[System.IO.File]::ReadAllText((Join-Path $v53 "CTB-CreatureBridge.EngineHost\Program.cs")); if(-not $hostText.Contains(".rsc8-pose-matcher-alternate-motion-census.json")){throw "Motion census artifact not bundled."}
} finally { if(Test-Path -LiteralPath $temp){Remove-Item -LiteralPath $temp -Recurse -Force} }
Write-Host "[PASS] v0.7.53 PRE-BUILD DELTA GATE PASSED."
