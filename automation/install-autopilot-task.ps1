[CmdletBinding()]
param(
    [int]$EveryMinutes = 15,
    [string]$TaskName = "CTB-RAGE-Creature-Bridge-Autopilot"
)

$ErrorActionPreference = "Stop"

$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$Runner = Join-Path $PSScriptRoot "ctb-autopilot.ps1"

if (-not (Test-Path -LiteralPath $Runner)) {
    throw "Autopilot runner not found: $Runner"
}
if ($EveryMinutes -lt 5) {
    throw "EveryMinutes must be at least 5."
}

$arguments = "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$Runner`""
$action = New-ScheduledTaskAction `
    -Execute "powershell.exe" `
    -Argument $arguments `
    -WorkingDirectory $RepoRoot

$logonTrigger = New-ScheduledTaskTrigger -AtLogOn
$repeatTrigger = New-ScheduledTaskTrigger `
    -Once `
    -At ((Get-Date).AddMinutes(1)) `
    -RepetitionInterval (New-TimeSpan -Minutes $EveryMinutes) `
    -RepetitionDuration (New-TimeSpan -Days 3650)

$settings = New-ScheduledTaskSettingsSet `
    -AllowStartIfOnBatteries `
    -DontStopIfGoingOnBatteries `
    -StartWhenAvailable `
    -MultipleInstances IgnoreNew `
    -ExecutionTimeLimit (New-TimeSpan -Hours 6)

Register-ScheduledTask `
    -TaskName $TaskName `
    -Action $action `
    -Trigger @($logonTrigger,$repeatTrigger) `
    -Settings $settings `
    -Description "CTB Creature Bridge local fail-closed pull/gate/build/Golden Deer autopilot." `
    -Force | Out-Null

Write-Host "[PASS] Scheduled task installed: $TaskName"
Write-Host "[CTB] Runs at logon and every $EveryMinutes minute(s)."
Write-Host "[CTB] Runtime state/logs: $RepoRoot\.autopilot"
