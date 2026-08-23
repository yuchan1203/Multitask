# Fail if runtime gameplay code or Input Actions bind digit 0 / numpad 0.
# Tests may mention Digit0 in assertions; those files are excluded.
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$pattern = 'Digit0|KeyCode\.Alpha0|KeyCode\.Keypad0|<Keyboard>/digit0|<Keyboard>/numpad0'

$targets = @(
    (Join-Path $projectRoot 'Assets\Multitask\Runtime'),
    (Join-Path $projectRoot 'Assets\InputSystem_Actions.inputactions')
)

$hits = @()
foreach ($target in $targets) {
    if (Test-Path -LiteralPath $target -PathType Container) {
        $hits += Get-ChildItem -LiteralPath $target -Recurse -File -Include *.cs, *.inputactions |
            Select-String -Pattern $pattern
    } elseif (Test-Path -LiteralPath $target -PathType Leaf) {
        $hits += Select-String -LiteralPath $target -Pattern $pattern
    } else {
        throw "Missing search target: $target"
    }
}

if ($hits.Count -gt 0) {
    $hits | ForEach-Object { Write-Output "$($_.Path):$($_.LineNumber):$($_.Line.Trim())" }
    throw "Digit0/numpad0 must not appear in runtime gameplay code or Input Actions."
}

Write-Output "Digit0 static search passed (Runtime + InputSystem_Actions)."
