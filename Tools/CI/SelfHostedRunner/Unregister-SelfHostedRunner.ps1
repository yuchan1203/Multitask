<#
.SYNOPSIS
    Stops and removes this PC's runner for one repository (or organization) and deletes its folder.
    The logon task stays while other runners remain under -Root; pass -RemoveTask to drop it too.

.EXAMPLE
    .\Unregister-SelfHostedRunner.ps1 -Repo yuchan1203/2d_multitask_scratch
#>
[CmdletBinding(DefaultParameterSetName = 'Repo')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Repo')][string]$Repo,
    [Parameter(Mandatory, ParameterSetName = 'Org')][string]$Org,
    [string]$Root = 'C:\gha',
    [switch]$RemoveTask
)

$ErrorActionPreference = 'Stop'
$target = if ($Org) { $Org } else { $Repo }
$apiBase = if ($Org) { "orgs/$Org" } else { "repos/$Repo" }
$runnerDir = Join-Path $Root (($target -replace '[\\/]', '-').ToLowerInvariant())
if (-not (Test-Path (Join-Path $runnerDir '.runner'))) { throw "No runner registered in $runnerDir." }

$listener = Join-Path $runnerDir 'bin\Runner.Listener.exe'
Get-CimInstance Win32_Process -Filter "Name = 'Runner.Listener.exe' OR Name = 'Runner.Worker.exe'" |
    Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith($runnerDir, [StringComparison]::OrdinalIgnoreCase) } |
    ForEach-Object { Stop-Process -Id $_.ProcessId -Force }

$token = gh api -X POST "$apiBase/actions/runners/remove-token" --jq .token
Push-Location $runnerDir
try {
    & .\config.cmd remove --token $token
    if ($LASTEXITCODE -ne 0) { throw "config.cmd remove failed ($LASTEXITCODE)." }
}
finally {
    Pop-Location
    $token = $null
}

Remove-Item $runnerDir -Recurse -Force
Write-Host "Removed the runner for $target and $runnerDir"
if ($RemoveTask) {
    Unregister-ScheduledTask -TaskName 'GitHub Actions Runners' -Confirm:$false
    Write-Host "Removed the logon task"
}
