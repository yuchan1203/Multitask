<#
.SYNOPSIS
    Runs a Unity project's EditMode and PlayMode tests in batch mode with the editor version pinned in
    ProjectSettings/ProjectVersion.txt. Made for self-hosted runners but works by hand too.

.DESCRIPTION
    Reusable for any Unity project: it only reads ProjectVersion.txt. The editor is looked up in
    UNITY_EDITOR_ROOT (if set), then Unity Hub's install folders. Each platform writes
    <Artifacts>\<platform>-results.xml and <platform>.log, a summary goes to the console and to the GitHub job
    summary, and the exit code is non-zero when a test fails or Unity does not finish.

.EXAMPLE
    .\Tools\CI\Invoke-UnityTests.ps1 -ProjectPath . -Artifacts artifacts\unity
#>
param(
    [string]$ProjectPath = '.',
    [string[]]$Platforms = @('EditMode', 'PlayMode'),
    [string]$Artifacts = 'artifacts\unity',
    [int]$TimeoutMinutes = 30
)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path $ProjectPath).Path
$versionFile = Join-Path $project 'ProjectSettings\ProjectVersion.txt'
$version = (Select-String -Path $versionFile -Pattern '^m_EditorVersion:\s*(\S+)').Matches[0].Groups[1].Value
if (-not $version) { throw "No m_EditorVersion in $versionFile." }

function Find-UnityEditor([string]$version) {
    $roots = @()
    if ($env:UNITY_EDITOR_ROOT) { $roots += $env:UNITY_EDITOR_ROOT }
    $hubSecondary = Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'
    if (Test-Path $hubSecondary) {
        $secondary = (Get-Content $hubSecondary -Raw) -replace '^"|"$', ''
        if ($secondary) { $roots += $secondary }
    }
    $roots += "$env:ProgramFiles\Unity\Hub\Editor"
    foreach ($root in $roots) {
        $candidate = Join-Path $root "$version\Editor\Unity.exe"
        if (Test-Path $candidate) { return $candidate }
    }
    throw "Unity $version is not installed (looked in: $($roots -join ', ')). Install it with Unity Hub."
}

$unity = Find-UnityEditor $version
$artifactsDir = New-Item -ItemType Directory -Force -Path $Artifacts
Write-Host "Unity $version at $unity"
Write-Host "Project $project"

$failed = $false
$summary = @("### Unity tests ($version)", '', '| Platform | Total | Passed | Failed | Skipped | Time |', '|---|---:|---:|---:|---:|---:|')
foreach ($platform in $Platforms) {
    $results = Join-Path $artifactsDir.FullName "$($platform.ToLowerInvariant())-results.xml"
    $log = Join-Path $artifactsDir.FullName "$($platform.ToLowerInvariant()).log"
    Remove-Item $results, $log -ErrorAction SilentlyContinue
    $arguments = @('-batchmode', '-projectPath', "`"$project`"", '-runTests', '-testPlatform', $platform,
        '-testResults', "`"$results`"", '-logFile', "`"$log`"")
    Write-Host "::group::$platform"
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $process = Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -NoNewWindow
    $null = $process.Handle  # keeps ExitCode readable after the process ends
    if (-not $process.WaitForExit($TimeoutMinutes * 60 * 1000)) {
        Stop-Process -Id $process.Id -Force
        Write-Host "::error::$platform did not finish in $TimeoutMinutes minutes"
        $failed = $true
    }
    $watch.Stop()
    $seconds = [math]::Round($watch.Elapsed.TotalSeconds)
    Write-Host "Unity exited with $($process.ExitCode) after $seconds s (log: $log)"
    Write-Host '::endgroup::'

    if (-not (Test-Path $results)) {
        Write-Host "::error::$platform wrote no results. Last log lines:"
        if (Test-Path $log) { Get-Content $log -Tail 40 | ForEach-Object { Write-Host $_ } }
        $summary += "| $platform | - | - | - | - | ${seconds}s |"
        $failed = $true
        continue
    }

    [xml]$xml = Get-Content $results -Raw
    $run = $xml.'test-run'
    $summary += "| $platform | $($run.total) | $($run.passed) | $($run.failed) | $($run.skipped) | ${seconds}s |"
    Write-Host "${platform}: $($run.passed)/$($run.total) passed, $($run.failed) failed"
    foreach ($case in $xml.SelectNodes("//test-case[@result='Failed']")) {
        $message = ($case.failure.message.InnerText -replace '\s+', ' ').Trim()
        Write-Host "::error title=$platform test failed::$($case.fullname): $message"
    }
    if ([int]$run.failed -gt 0 -or $run.result -notlike 'Passed*') { $failed = $true }
}

if ($env:GITHUB_STEP_SUMMARY) { $summary -join "`n" | Add-Content -Path $env:GITHUB_STEP_SUMMARY -Encoding utf8 }
$summary | ForEach-Object { Write-Host $_ }
if ($failed) { exit 1 }
