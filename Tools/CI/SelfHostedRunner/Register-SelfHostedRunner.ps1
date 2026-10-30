<#
.SYNOPSIS
    Registers this Windows PC as a GitHub Actions self-hosted runner for one repository (or organization)
    and makes every runner on this PC start when you sign in.

.DESCRIPTION
    Reusable for any repository: run it once per repo. Each repo gets its own runner folder under -Root
    (personal-account repos cannot share one runner; organizations can, with -Org).

    What it does
      1. Downloads the latest official runner (github.com/actions/runner) once into <Root>\_downloads and
         checks its SHA-256 against the release notes.
      2. Unpacks it into <Root>\<folder> and registers it with a short-lived registration token fetched
         through the GitHub CLI (`gh`, already signed in). The token is never printed or stored.
      3. Copies Start-Runners.ps1 to <Root> and registers the "GitHub Actions Runners" logon task
         (current user, no password, hidden window). The runners therefore run as you: they see your
         Unity Hub license, git credentials and LFS, which a Windows service account would not.

    Remove a runner with Unregister-SelfHostedRunner.ps1.

.EXAMPLE
    .\Register-SelfHostedRunner.ps1 -Repo yuchan1203/2d_multitask_scratch -Labels unity
.EXAMPLE
    .\Register-SelfHostedRunner.ps1 -Repo yuchan1203/other-game -Labels unity -StartNow
#>
[CmdletBinding(DefaultParameterSetName = 'Repo')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Repo')][string]$Repo,
    [Parameter(Mandatory, ParameterSetName = 'Org')][string]$Org,
    # Extra labels besides the automatic self-hosted, Windows, X64.
    [string[]]$Labels = @(),
    # Short root keeps Unity's Library paths under the Windows 260-character limit.
    [string]$Root = 'C:\gha',
    [string]$Name,
    [switch]$StartNow,
    [switch]$AllowPublic
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

if (-not (Get-Command gh -ErrorAction SilentlyContinue)) { throw 'GitHub CLI (gh) is required: https://cli.github.com' }
gh auth status *> $null
if ($LASTEXITCODE -ne 0) { throw 'Sign in first: gh auth login' }

if ($Repo -and -not $AllowPublic) {
    # Anyone can open a pull request on a public repo, and its workflow would run on this PC.
    $isPrivate = gh repo view $Repo --json isPrivate --jq .isPrivate
    if ($isPrivate -ne 'true') { throw "$Repo is public. Self-hosted runners would run strangers' pull requests here; pass -AllowPublic only if you accept that." }
}

$target = if ($Org) { $Org } else { $Repo }
$folder = ($target -replace '[\\/]', '-').ToLowerInvariant()
if (-not $Name) { $Name = "$env:COMPUTERNAME-$folder".ToLowerInvariant() }
if ($Name.Length -gt 64) { $Name = $Name.Substring(0, 64) }
$runnerDir = Join-Path $Root $folder
$url = "https://github.com/$target"
$apiBase = if ($Org) { "orgs/$Org" } else { "repos/$Repo" }

# 1. Latest runner package, verified.
$downloads = Join-Path $Root '_downloads'
New-Item -ItemType Directory -Force -Path $downloads | Out-Null
$release = gh api repos/actions/runner/releases/latest | ConvertFrom-Json
$asset = $release.assets | Where-Object { $_.name -match '^actions-runner-win-x64-[\d.]+\.zip$' } | Select-Object -First 1
if (-not $asset) { throw "No win-x64 package in runner release $($release.tag_name)." }
$zip = Join-Path $downloads $asset.name
if (-not (Test-Path $zip)) {
    Write-Host "Downloading $($asset.name) ($([math]::Round($asset.size / 1MB)) MB)"
    Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zip -UseBasicParsing
}
$expected = [regex]::Match($release.body, '<!-- BEGIN SHA win-x64 -->([0-9a-fA-F]{64})<!-- END SHA win-x64 -->').Groups[1].Value
$actual = (Get-FileHash $zip -Algorithm SHA256).Hash
if (-not $expected -or $actual -ne $expected.ToUpperInvariant()) {
    Remove-Item $zip -Force
    throw "SHA-256 mismatch for $($asset.name); the download was removed."
}

# 2. Unpack and register.
if (Test-Path (Join-Path $runnerDir '.runner')) {
    Write-Host "$runnerDir is already registered. Run Unregister-SelfHostedRunner.ps1 first to re-register."
}
else {
    New-Item -ItemType Directory -Force -Path $runnerDir | Out-Null
    Expand-Archive -Path $zip -DestinationPath $runnerDir -Force
    $token = gh api -X POST "$apiBase/actions/runners/registration-token" --jq .token
    if (-not $token) { throw "Could not get a registration token for $target (admin rights needed)." }
    $labelArg = ($Labels | Where-Object { $_ } | Select-Object -Unique) -join ','
    $configArgs = @('--unattended', '--url', $url, '--token', $token, '--name', $Name, '--work', '_w', '--replace')
    if ($labelArg) { $configArgs += @('--labels', $labelArg) }
    Push-Location $runnerDir
    try {
        & .\config.cmd @configArgs
        if ($LASTEXITCODE -ne 0) { throw "config.cmd failed ($LASTEXITCODE)." }
    }
    finally {
        Pop-Location
        $token = $null
        $configArgs = $null
    }
    Write-Host "Registered runner '$Name' for $url (labels: self-hosted, Windows, X64 $labelArg)"
}

# 3. One logon task starts every runner folder under Root.
Copy-Item (Join-Path $PSScriptRoot 'Start-Runners.ps1') (Join-Path $Root 'Start-Runners.ps1') -Force
$taskName = 'GitHub Actions Runners'
$pwsh = Get-Command pwsh -ErrorAction SilentlyContinue
$shell = if ($pwsh) { $pwsh.Source } else { (Get-Command powershell).Source }
$action = New-ScheduledTaskAction -Execute $shell `
    -Argument "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$(Join-Path $Root 'Start-Runners.ps1')`" -Root `"$Root`""
$trigger = New-ScheduledTaskTrigger -AtLogOn -User "$env:USERDOMAIN\$env:USERNAME"
$principal = New-ScheduledTaskPrincipal -UserId "$env:USERDOMAIN\$env:USERNAME" -LogonType Interactive -RunLevel Limited
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances IgnoreNew
Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Principal $principal -Settings $settings -Force | Out-Null
Write-Host "Logon task '$taskName' starts every runner in $Root when you sign in."

if ($StartNow) {
    & $shell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $Root 'Start-Runners.ps1') -Root $Root
}
