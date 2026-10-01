[CmdletBinding()]
param(
    [string]$TaskName = "CTB-RAGE-Creature-Bridge-Autopilot"
)

$ErrorActionPreference = "Stop"

$task = Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue
if ($null -eq $task) {
    Write-Host "[CTB] Scheduled task is not installed: $TaskName"
    exit 0
}

Unregister-ScheduledTask -TaskName $TaskName -Confirm:$false
Write-Host "[PASS] Scheduled task removed: $TaskName"
