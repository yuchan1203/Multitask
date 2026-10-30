<#
.SYNOPSIS
    Starts every registered GitHub Actions runner under -Root that is not already running (hidden windows).
    Run at sign-in by the "GitHub Actions Runners" scheduled task; safe to run again by hand.
#>
param([string]$Root = 'C:\gha')

$ErrorActionPreference = 'Stop'
$running = Get-CimInstance Win32_Process -Filter "Name = 'Runner.Listener.exe'" | ForEach-Object { $_.ExecutablePath }
foreach ($dir in Get-ChildItem -Path $Root -Directory | Where-Object { Test-Path (Join-Path $_.FullName '.runner') }) {
    $listener = Join-Path $dir.FullName 'bin\Runner.Listener.exe'
    if ($running -contains $listener) {
        Write-Host "$($dir.Name): already running"
        continue
    }

    # The runner keeps its own logs in _diag.
    Start-Process -FilePath (Join-Path $dir.FullName 'run.cmd') -WorkingDirectory $dir.FullName -WindowStyle Hidden
    Write-Host "$($dir.Name): started"
}
