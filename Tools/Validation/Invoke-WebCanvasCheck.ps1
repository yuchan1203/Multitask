[CmdletBinding()]
param(
    [string]$WebBuild = '',
    [ValidateRange(30, 600)]
    [int]$TimeoutSeconds = 420
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Resolve-Python.ps1')
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $WebBuild) {
    $WebBuild = Join-Path $projectRoot 'ValidationArtifacts\WebRelease\web'
}
$webPath = (Resolve-Path -LiteralPath $WebBuild).Path
if (-not (Test-Path -LiteralPath (Join-Path $webPath 'index.html'))) {
    throw "Web build index.html was not found under $webPath"
}

$timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$webArtifacts = Join-Path $projectRoot "ValidationArtifacts\WebRelease\$timestamp-web-run"
New-Item -ItemType Directory -Path $webArtifacts -Force | Out-Null

$listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
$listener.Start()
$port = ([System.Net.IPEndPoint]$listener.LocalEndpoint).Port
$listener.Stop()

$serverStdout = Join-Path $webArtifacts 'server.stdout.log'
$serverStderr = Join-Path $webArtifacts 'server.stderr.log'
$quotedWebPath = '"' + $webPath + '"'
$server = Start-Process -FilePath (Resolve-Python) -ArgumentList @('-m', 'http.server', "$port", '--bind', '127.0.0.1', '--directory', $quotedWebPath) -PassThru -WindowStyle Hidden -RedirectStandardOutput $serverStdout -RedirectStandardError $serverStderr
try {
    $ready = $false
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        try {
            Invoke-WebRequest -Uri "http://127.0.0.1:$port/" -UseBasicParsing | Out-Null
            $ready = $true
            break
        } catch {
            Start-Sleep -Milliseconds 250
        }
    }
    if (-not $ready) { throw "Web build server did not become ready." }

    $session = "web-canvas-check-$port-$PID"
    $url = "http://127.0.0.1:$port/"
    $runFileName = 'web-canvas-check-run.js'
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $runFileName) -Destination (Join-Path $webArtifacts $runFileName) -Force

    function Invoke-Npx {
        param([string[]]$ArgumentList, [int]$Timeout, [string]$LogName)
        $stdout = Join-Path $webArtifacts "$LogName.stdout.log"
        $stderr = Join-Path $webArtifacts "$LogName.stderr.log"
        $quotedArguments = $ArgumentList | ForEach-Object {
            $argument = [string]$_
            if ($argument -match '[\s"]') { '"' + ($argument -replace '"', '\"') + '"' } else { $argument }
        }
        $process = Start-Process -FilePath 'npx.cmd' -ArgumentList $quotedArguments -WorkingDirectory $webArtifacts -PassThru -WindowStyle Hidden -RedirectStandardOutput $stdout -RedirectStandardError $stderr
        if (-not $process.WaitForExit($Timeout * 1000)) {
            Stop-Process -Id $process.Id -Force
            throw "Timed out: npx $($ArgumentList -join ' ')"
        }
        return $process.ExitCode
    }

    $openExit = Invoke-Npx @('--yes', '--package', '@playwright/cli', 'playwright-cli', "-s=$session", 'open', $url) $TimeoutSeconds 'npx-open'
    $openStdout = Join-Path $webArtifacts 'npx-open.stdout.log'
    $opened = (Test-Path -LiteralPath $openStdout) -and ((Get-Content -LiteralPath $openStdout -Raw) -match 'opened with pid')
    if (-not $opened) { throw 'Playwright browser session failed to open.' }
    try {
        $webExit = Invoke-Npx @('--yes', '--package', '@playwright/cli', 'playwright-cli', "-s=$session", '--raw', 'run-code', '--filename', $runFileName) $TimeoutSeconds 'npx-run'
        if ($webExit -eq 0) {
            Invoke-Npx @('--yes', '--package', '@playwright/cli', 'playwright-cli', "-s=$session", 'eval', '() => window.__webCanvasCheckReport', '--filename', 'web-web-canvas-check.json') $TimeoutSeconds 'npx-eval' | Out-Null
        }
    } finally {
        try { Invoke-Npx @('--yes', '--package', '@playwright/cli', 'playwright-cli', "-s=$session", 'close') 30 'npx-close' | Out-Null } catch { }
    }

    $runStdout = Join-Path $webArtifacts 'npx-run.stdout.log'
    $reportPath = Join-Path $webArtifacts 'web-web-canvas-check.json'
    if (-not (Test-Path -LiteralPath $runStdout)) {
        throw "WebGL Playwright run-code produced no stdout. See $webArtifacts"
    }
    $runRaw = Get-Content -LiteralPath $runStdout -Raw
    if ($runRaw -notmatch '"passed"\s*:') {
        throw "WebGL Playwright validation failed. See $webArtifacts"
    }
    Copy-Item -LiteralPath $runStdout -Destination $reportPath -Force
    $parsed = $runRaw | ConvertFrom-Json
    if (-not $parsed.report.passed) {
        $errorText = @($parsed.report.errors) -join ' | '
        throw "WebGL canvas check report did not pass: $errorText"
    }
    Write-Host "Web canvas check completed: $webArtifacts"
} finally {
    if ($server -and -not $server.HasExited) { Stop-Process -Id $server.Id -Force }
}
