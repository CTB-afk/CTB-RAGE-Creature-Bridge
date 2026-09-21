[CmdletBinding()]
param()
$ErrorActionPreference = "Stop"
$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$Baseline = "3cf856cd4d7a05546824dd577705bdd77504aa24"
$V52BaseHead = "ce6cf57f702231bcde5f515de86f245e875704e7"
$ExpectedPatchSha = "69ea0979abf44a000a7fea62e183a16fc1c93130faa7d010ddda7939a7c0ee11"
$ExpectedDelta = [ordered]@{
    "BUILD_ENGINE.bat" = "Modified"
    "CTB-CreatureBridge.EngineHost/Program.cs" = "Modified"
    "CodeX.Games.CreatureBridge/Geometry/Rdr2AnimationDiscoveryProbe.cs" = "Modified"
    "CodeX.Games.CreatureBridge/README.md" = "Modified"
    "HOTFIX_v0.7.51_POSE_MATCHER_POINTCLOUD_CALIBRATION.txt" = "Deleted"
    "HOTFIX_v0.7.52_CLIPTIME_CACHEDQUATERNION_CALIBRATION.txt" = "Added"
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
& git -C $RepoRoot merge-base --is-ancestor $V52BaseHead HEAD; if($LASTEXITCODE -ne 0){throw "HEAD is not descended from v0.7.52 source base."}
$protected=Invoke-GitText @("diff","--name-only","$V52BaseHead..HEAD","--","patches/v0.7.51","scripts/verify-v0751-delta.ps1","docs/checkpoints/V0.7.51_GOLDEN_DEER_POINTCLOUD_RESULT.md","docs/checkpoints/V0.7.51_BUILD_RESULT.md","docs/checkpoints/V0.7.51_POSE_MATCHER_POINTCLOUD_SOURCE.md","docs/checkpoints/V0.7.51_EXECUTION_CONTRACT.md") | Where-Object {-not [string]::IsNullOrWhiteSpace($_)}
if($protected.Count -gt 0){throw "Protected v0.7.51 content changed: $($protected -join ', ')"}
$actual=Get-BytesSha256 (Ensure-TrailingLf (Get-GitBlobBytes "patches/v0.7.52/creaturebridge.incremental.patch")); if($actual -ne $ExpectedPatchSha){throw "Patch SHA mismatch: $actual"}
$manifest=Get-Content -LiteralPath (Join-Path $RepoRoot "patches\v0.7.52\manifest.json") -Raw | ConvertFrom-Json
if($manifest.patchSha256 -ne $ExpectedPatchSha -or $manifest.promotesMappings -ne $false -or $manifest.readyForRsc7Bake -ne $false -or $manifest.productionRsc7Bake -ne "BLOCKED"){throw "Manifest safety contract failed."}
$temp=Join-Path ([System.IO.Path]::GetTempPath()) ("ctb-v0752-gate-"+[Guid]::NewGuid().ToString("N")); $v51=Join-Path $temp "v51"; $v52=Join-Path $temp "v52"
try {
  & powershell -ExecutionPolicy Bypass -File (Join-Path $RepoRoot "scripts\reconstruct-enginebuild.ps1") -Checkpoint v0.7.51 -OutputRoot $v51; if($LASTEXITCODE -ne 0){throw "v0.7.51 reconstruction failed."}
  & powershell -ExecutionPolicy Bypass -File (Join-Path $RepoRoot "scripts\reconstruct-enginebuild.ps1") -Checkpoint v0.7.52 -OutputRoot $v52; if($LASTEXITCODE -ne 0){throw "v0.7.52 reconstruction failed."}
  $a=Get-TreeMap $v51; $b=Get-TreeMap $v52; $all=@($a.Keys+$b.Keys|Sort-Object -Unique); $delta=[ordered]@{}
  foreach($path in $all){if(-not $a.ContainsKey($path)){$delta[$path]="Added"}elseif(-not $b.ContainsKey($path)){$delta[$path]="Deleted"}elseif($a[$path]-ne$b[$path]){$delta[$path]="Modified"}}
  if($delta.Count -ne $ExpectedDelta.Count){throw "Delta count mismatch: $($delta.Keys -join ', ')"}
  foreach($path in $ExpectedDelta.Keys){if(-not $delta.Contains($path)-or$delta[$path]-ne$ExpectedDelta[$path]){throw "Unexpected delta $path"}}
  $p51=Join-Path $v51 "CodeX.Games.CreatureBridge\Geometry\Rdr2AnimationDiscoveryProbe.cs"; $p52=Join-Path $v52 "CodeX.Games.CreatureBridge\Geometry\Rdr2AnimationDiscoveryProbe.cs"
  if((Get-ReadyAssignment $p51)-ne(Get-ReadyAssignment $p52)){throw "ReadyForRsc7Bake assignment changed."}
  $text=[System.IO.File]::ReadAllText($p52)
  foreach($required in @("v0.7.52-pose-matcher-cliptime-direct-tag-calibration","TryBuildRsc8NativePoseAtClipStart","marker.QuatIndex","Animation.GetFramePosition","ArbitraryFrameSearchAllowed = false","CachedQuaternion1/2","No alternate BoneId is assigned to a seed bone in v0.7.52","ReadyForRsc7Bake remains NO regardless of the calibration result.")){if(-not $text.Contains($required)){throw "Missing marker: $required"}}
  $start=$text.IndexOf("private static object BuildRsc8PoseMatcherPointCloudCalibrationSample"); $end=$text.IndexOf("private static void WriteRsc8AnimationTemporalRotationFingerprintProbe",$start); if($start-lt0-or$end-le$start){throw "Calibration block not isolated."}; $block=$text.Substring($start,$end-$start); if($block.Contains("SolveRectangularAssignment")-or$block.Contains("Hungarian")){throw "Assignment solver detected in calibration block."}
  if($block.Contains("for (var frame")-or$block.Contains("for(var frame")){throw "Potential arbitrary frame loop detected in calibration block."}
  $hostText=[System.IO.File]::ReadAllText((Join-Path $v52 "CTB-CreatureBridge.EngineHost\Program.cs")); if(-not $hostText.Contains(".rsc8-pose-matcher-cliptime-calibration.json")){throw "Clip-time calibration artifact not bundled."}
} finally { if(Test-Path -LiteralPath $temp){Remove-Item -LiteralPath $temp -Recurse -Force} }
Write-Host "[PASS] v0.7.52 PRE-BUILD DELTA GATE PASSED."
