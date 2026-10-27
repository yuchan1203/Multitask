[CmdletBinding()]
param(
    [string]$WebBuild = '',
    [string]$ZipPath = ''
)

$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $WebBuild) {
    $WebBuild = Join-Path $projectRoot 'ValidationArtifacts\WebRelease\web'
}
if (-not $ZipPath) {
    $settings = Get-Content -LiteralPath (Join-Path $projectRoot 'ProjectSettings\ProjectSettings.asset')
    $version = ($settings | Select-String -Pattern '^\s*bundleVersion:\s*(\S+)' | Select-Object -First 1).Matches[0].Groups[1].Value
    $ZipPath = Join-Path $projectRoot "ValidationArtifacts\WebRelease\multitask-$version-webgl.zip"
}

$webPath = (Resolve-Path -LiteralPath $WebBuild).Path
if (-not (Test-Path -LiteralPath (Join-Path $webPath 'index.html'))) {
    throw "Web build index.html was not found under $webPath"
}

$zipDirectory = Split-Path -Parent $ZipPath
New-Item -ItemType Directory -Path $zipDirectory -Force | Out-Null
if (Test-Path -LiteralPath $ZipPath) {
    Remove-Item -LiteralPath $ZipPath -Force
}

Compress-Archive -Path (Join-Path $webPath '*') -DestinationPath $ZipPath -CompressionLevel Optimal

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::OpenRead($ZipPath)
try {
    $names = @($archive.Entries | ForEach-Object { $_.FullName.Replace('\', '/') })
} finally {
    $archive.Dispose()
}

if ($names -notcontains 'index.html') {
    throw "Zip root is missing index.html. Entries: $($names -join ', ')"
}
if ($names -notcontains 'Build/web.wasm') {
    throw "Zip is missing Build/web.wasm."
}

$info = Get-Item -LiteralPath $ZipPath
Write-Host "itch zip: $($info.FullName)"
Write-Host ("size: {0:N1} MB" -f ($info.Length / 1MB))
Write-Host "entries: $($names.Count)"
$names | ForEach-Object { Write-Host "  $_" }
