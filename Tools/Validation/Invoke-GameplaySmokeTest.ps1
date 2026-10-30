[CmdletBinding()]
param(
    [string]$WindowsBuild = 'C:\Users\USER\Desktop\Unity\02. Unity_Build_Profiles\2d_multitask_scratch_windows',
    [string]$WebBuild = 'C:\Users\USER\Desktop\Unity\02. Unity_Build_Profiles\2d_multitask_scratch_web_development',
    [switch]$SkipUnityTests,
    [switch]$SkipWindows,
    [switch]$SkipWeb,
    [switch]$BuildTemporaryPlayers,
    [ValidateRange(15, 300)]
    [int]$TimeoutSeconds = 180
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Resolve-Python.ps1')
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$artifactRoot = Join-Path $projectRoot "ValidationArtifacts\GameplaySmoke\$timestamp"
New-Item -ItemType Directory -Path $artifactRoot -Force | Out-Null
$results = [System.Collections.Generic.List[object]]::new()

function Add-Result {
    param([string]$Name, [string]$Status, [string]$Evidence)
    $results.Add([PSCustomObject]@{ Name = $Name; Status = $Status; Evidence = $Evidence })
}

function Invoke-ProcessWithTimeout {
    param(
        [string]$FilePath,
        [string[]]$ArgumentList,
        [string]$WorkingDirectory,
        [int]$Timeout,
        [switch]$Visible,
        [string]$StandardOutput,
        [string]$StandardError
    )

    $quotedArguments = $ArgumentList | ForEach-Object {
        $argument = [string]$_
        if ($argument -match '[\s"]') { '"' + ($argument -replace '"', '\"') + '"' } else { $argument }
    }
    $startArguments = @{
        FilePath = $FilePath
        ArgumentList = $quotedArguments
        WorkingDirectory = $WorkingDirectory
        PassThru = $true
    }
    if (-not $Visible) { $startArguments.WindowStyle = 'Hidden' }
    if ($StandardOutput) { $startArguments.RedirectStandardOutput = $StandardOutput }
    if ($StandardError) { $startArguments.RedirectStandardError = $StandardError }
    $process = Start-Process @startArguments
    if (-not $process.WaitForExit($Timeout * 1000)) {
        Stop-Process -Id $process.Id -Force
        throw "Timed out after $Timeout seconds: $FilePath"
    }
    return $process.ExitCode
}

function Get-TestCounts {
    param([string]$XmlPath)
    [xml]$xml = Get-Content -LiteralPath $XmlPath
    $run = $xml.'test-run'
    return "$($run.passed)/$($run.total) passed, $($run.failed) failed"
}

$projectVersionLine = Get-Content (Join-Path $projectRoot 'ProjectSettings\ProjectVersion.txt') | Select-Object -First 1
$unityVersion = ($projectVersionLine -split ':', 2)[1].Trim()
$unityExe = "C:\Program Files\Unity\Hub\Editor\$unityVersion\Editor\Unity.exe"

if (-not $SkipUnityTests) {
    if (-not (Test-Path -LiteralPath $unityExe)) {
        throw "Unity $unityVersion was not found at $unityExe"
    }

    $compileLog = Join-Path $artifactRoot 'unity-compile.log'
    $compileExit = Invoke-ProcessWithTimeout $unityExe @('-batchmode', '-nographics', '-quit', '-projectPath', $projectRoot, '-logFile', $compileLog) $projectRoot $TimeoutSeconds
    if ($compileExit -ne 0 -or (Select-String -LiteralPath $compileLog -Pattern 'error CS\d+|Scripts have compiler errors' -Quiet)) {
        Add-Result 'Unity compilation' 'FAIL' $compileLog
        throw "Unity compilation failed. See $compileLog"
    }
    Add-Result 'Unity compilation' 'PASS' $compileLog

    foreach ($platform in @('EditMode', 'PlayMode')) {
        $xmlPath = Join-Path $artifactRoot "$($platform.ToLowerInvariant()).xml"
        $logPath = Join-Path $artifactRoot "$($platform.ToLowerInvariant()).log"
        $testExit = Invoke-ProcessWithTimeout $unityExe @('-batchmode', '-nographics', '-projectPath', $projectRoot, '-runTests', '-testPlatform', $platform, '-testResults', $xmlPath, '-logFile', $logPath) $projectRoot $TimeoutSeconds
        if (-not (Test-Path -LiteralPath $xmlPath)) {
            Add-Result "$platform tests" 'FAIL' "No XML result; log: $logPath"
            throw "$platform tests did not produce XML."
        }
        $counts = Get-TestCounts $xmlPath
        [xml]$testXml = Get-Content -LiteralPath $xmlPath
        $failed = [int]$testXml.'test-run'.failed
        if ($testExit -ne 0 -or $failed -ne 0) {
            Add-Result "$platform tests" 'FAIL' "$counts; $xmlPath"
            throw "$platform tests failed: $counts"
        }
        Add-Result "$platform tests" 'PASS' "$counts; $xmlPath"
    }
}

if ($BuildTemporaryPlayers) {
    if ($SkipWindows -and $SkipWeb) {
        throw 'BuildTemporaryPlayers requires at least one player platform.'
    }

    if (-not $SkipWindows) {
        $temporaryWindows = Join-Path $artifactRoot 'builds\windows\2d_multitask_scratch.exe'
        $windowsBuildLog = Join-Path $artifactRoot 'windows-build.log'
        $windowsBuildExit = Invoke-ProcessWithTimeout $unityExe @('-batchmode', '-nographics', '-projectPath', $projectRoot, '-executeMethod', 'Multitask.Editor.SmokeTestBuild.BuildWindows', "--validation-build-output=$temporaryWindows", '-logFile', $windowsBuildLog) $projectRoot ($TimeoutSeconds * 3)
        if ($windowsBuildExit -ne 0 -or -not (Test-Path -LiteralPath $temporaryWindows)) {
            Add-Result 'Temporary Windows build' 'FAIL' $windowsBuildLog
            throw "Temporary Windows build failed."
        }
        $WindowsBuild = $temporaryWindows
        Add-Result 'Temporary Windows build' 'PASS' $temporaryWindows
    }

    if (-not $SkipWeb) {
        $temporaryWeb = Join-Path $artifactRoot 'builds\web'
        $webBuildLog = Join-Path $artifactRoot 'web-build.log'
        $webBuildExit = Invoke-ProcessWithTimeout $unityExe @('-batchmode', '-nographics', '-projectPath', $projectRoot, '-executeMethod', 'Multitask.Editor.SmokeTestBuild.BuildWebGl', "--validation-build-output=$temporaryWeb", '-logFile', $webBuildLog) $projectRoot ($TimeoutSeconds * 6)
        if ($webBuildExit -ne 0 -or -not (Test-Path -LiteralPath (Join-Path $temporaryWeb 'index.html'))) {
            Add-Result 'Temporary WebGL build' 'FAIL' $webBuildLog
            throw "Temporary WebGL build failed."
        }
        $WebBuild = $temporaryWeb
        Add-Result 'Temporary WebGL build' 'PASS' $temporaryWeb
    }
}

if (-not $SkipWindows) {
    $windowsPath = (Resolve-Path -LiteralPath $WindowsBuild).Path
    $windowsExe = if ($windowsPath.EndsWith('.exe', [StringComparison]::OrdinalIgnoreCase)) {
        $windowsPath
    } else {
        (Get-ChildItem -LiteralPath $windowsPath -Filter '*.exe' -File -Recurse | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName
    }
    if (-not $windowsExe) { throw "No Windows player EXE was found under $WindowsBuild" }

    $windowsArtifacts = Join-Path $artifactRoot 'windows'
    New-Item -ItemType Directory -Path $windowsArtifacts -Force | Out-Null
    $playerLog = Join-Path $windowsArtifacts 'player.log'
    $windowsExit = Invoke-ProcessWithTimeout $windowsExe @('--gameplay-smoke', "--validation-output=$windowsArtifacts", '-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720', '-logFile', $playerLog) (Split-Path $windowsExe) $TimeoutSeconds -Visible
    $windowsReport = Join-Path $windowsArtifacts 'gameplay-smoke.json'
    if ($windowsExit -ne 0 -or -not (Test-Path -LiteralPath $windowsReport)) {
        Add-Result 'Windows self-validation' 'FAIL' $playerLog
        throw "Windows self-validation failed or the build does not include the gameplay smoke runner."
    }
    $report = Get-Content -LiteralPath $windowsReport -Raw | ConvertFrom-Json
    if (-not $report.passed) {
        Add-Result 'Windows self-validation' 'FAIL' ($report.errors -join '; ')
        throw "Windows self-validation reported failure."
    }
    Add-Result 'Windows self-validation' 'PASS' $windowsReport
}

if (-not $SkipWeb) {
    $webPath = (Resolve-Path -LiteralPath $WebBuild).Path
    if (-not (Test-Path -LiteralPath (Join-Path $webPath 'index.html'))) {
        throw "Web build index.html was not found under $webPath"
    }

    $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
    $listener.Start()
    $port = ([System.Net.IPEndPoint]$listener.LocalEndpoint).Port
    $listener.Stop()
    $webArtifacts = Join-Path $artifactRoot 'web'
    New-Item -ItemType Directory -Path $webArtifacts -Force | Out-Null
    $serverStdout = Join-Path $webArtifacts 'server.stdout.log'
    $serverStderr = Join-Path $webArtifacts 'server.stderr.log'
    $quotedWebPath = '"' + $webPath + '"'
    $server = Start-Process -FilePath (Resolve-Python) -ArgumentList @('-m', 'http.server', $port, '--bind', '127.0.0.1', '--directory', $quotedWebPath) -PassThru -WindowStyle Hidden -RedirectStandardOutput $serverStdout -RedirectStandardError $serverStderr
    try {
        $ready = $false
        for ($attempt = 0; $attempt -lt 20; $attempt++) {
            try {
                Invoke-WebRequest -Uri "http://127.0.0.1:$port/" -UseBasicParsing | Out-Null
                $ready = $true
                break
            } catch {
                Start-Sleep -Milliseconds 250
            }
        }
        if (-not $ready) { throw "Web build server did not become ready." }

        $session = "gameplay-smoke-web-$port-$PID"
        $url = "http://127.0.0.1:$port/"
        $runFile = Join-Path $PSScriptRoot 'gameplay-smoke-web-run.js'
        $playwrightStdout = Join-Path $webArtifacts 'playwright.stdout.log'
        $playwrightStderr = Join-Path $webArtifacts 'playwright.stderr.log'
        $openExit = Invoke-ProcessWithTimeout 'npx.cmd' @('--yes', '--package', '@playwright/cli', 'playwright-cli', "-s=$session", 'open', $url) $webArtifacts $TimeoutSeconds -StandardOutput $playwrightStdout -StandardError $playwrightStderr
        if ($openExit -ne 0) { throw 'Playwright browser session failed to open.' }
        try {
            $webExit = Invoke-ProcessWithTimeout 'npx.cmd' @('--yes', '--package', '@playwright/cli', 'playwright-cli', "-s=$session", '--raw', 'run-code', '--filename', $runFile) $webArtifacts $TimeoutSeconds -StandardOutput (Join-Path $webArtifacts 'run-code.stdout.log') -StandardError (Join-Path $webArtifacts 'run-code.stderr.log')
            if ($webExit -eq 0) {
                $webExit = Invoke-ProcessWithTimeout 'npx.cmd' @('--yes', '--package', '@playwright/cli', 'playwright-cli', "-s=$session", 'eval', '() => window.__gameplaySmokeReport', '--filename', 'web-gameplay-smoke.json') $webArtifacts $TimeoutSeconds -StandardOutput (Join-Path $webArtifacts 'eval.stdout.log') -StandardError (Join-Path $webArtifacts 'eval.stderr.log')
            }
        } finally {
            try { Invoke-ProcessWithTimeout 'npx.cmd' @('--yes', '--package', '@playwright/cli', 'playwright-cli', "-s=$session", 'close') $webArtifacts 30 | Out-Null } catch { }
        }
        $webReportPath = Join-Path $webArtifacts 'web-gameplay-smoke.json'
        if ($webExit -ne 0 -or -not (Test-Path -LiteralPath $webReportPath)) {
            Add-Result 'WebGL self-validation' 'FAIL' $webArtifacts
            throw "WebGL Playwright validation failed."
        }
        $webReport = Get-Content -LiteralPath $webReportPath -Raw | ConvertFrom-Json
        if (-not $webReport.passed) { throw 'WebGL self-validation report did not pass.' }
        Add-Result 'WebGL self-validation' 'PASS' $webReportPath
    } finally {
        if ($server -and -not $server.HasExited) { Stop-Process -Id $server.Id -Force }
    }
}

$manual = @(
    'MANUAL: Release candidate에서 실제 RIGHT SHIFT 및 동시 키 롤오버를 한 번 확인',
    'MANUAL: 최종 플레이 감각과 원본 대비를 사용자 승인'
)
$reportPath = Join-Path $artifactRoot 'report.md'
$lines = @('# Gameplay smoke test report', '', "- Generated: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss KST')", "- Unity: $unityVersion", '', '| Check | Status | Evidence |', '|---|---|---|')
foreach ($result in $results) {
    $evidence = [string]$result.Evidence -replace '\|', '\|'
    $lines += "| $($result.Name) | $($result.Status) | $evidence |"
}
$lines += @('', '## Manual release checks', '') + ($manual | ForEach-Object { "- $_" })
Set-Content -LiteralPath $reportPath -Value $lines -Encoding UTF8
Write-Host "Gameplay smoke test completed: $reportPath"
