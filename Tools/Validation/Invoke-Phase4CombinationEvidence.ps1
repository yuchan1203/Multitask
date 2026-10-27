# Phase 4.3 combination evidence (mirrors CombinationGenerator.cs)
param(
    [int]$ConflictSeeds = 1000,
    [int]$CoverageSeeds = 5000,
    [string]$EvidenceDir = ''
)

$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $EvidenceDir) {
    $EvidenceDir = Join-Path $projectRoot 'ValidationArtifacts\combinations'
}
New-Item -ItemType Directory -Force -Path $EvidenceDir | Out-Null

function Get-InputChannels([int]$scheme) {
    switch ($scheme) {
        1 { return 1 }      # ArrowHorizontal
        2 { return 2 }      # ArrowVertical
        3 { return 3 }      # ArrowTwoAxis
        4 { return 4 }      # WasdHorizontal
        5 { return 8 }      # WasdVertical
        6 { return 12 }     # WasdTwoAxis
        10 { return 16 }    # RightShift
        11 { return 32 }    # Space
        default { return 0 }
    }
}

function Get-UsesVertical([int]$scheme) {
    return ($scheme -eq 2 -or $scheme -eq 5)
}

$variants = @()
Get-ChildItem (Join-Path $projectRoot 'Assets\07.Datas\Variants\*.asset') | ForEach-Object {
    $map = @{}
    foreach ($line in Get-Content $_.FullName) {
        if ($line -match '^\s*(legacyId|familyId|moduleKind|controlScheme):\s*(.+)\s*$') {
            $map[$Matches[1]] = $Matches[2].Trim().Trim('"')
        }
    }
    $scheme = [int]$map.controlScheme
    $variants += [pscustomobject]@{
        LegacyId = [int]$map.legacyId
        FamilyId = [string]$map.familyId
        ModuleKind = [int]$map.moduleKind
        ControlScheme = $scheme
        Channels = Get-InputChannels $scheme
        Vertical = Get-UsesVertical $scheme
        File = $_.BaseName
    }
}
$variants = $variants | Sort-Object LegacyId
if ($variants.Count -ne 30) { throw "Expected 30 variants, found $($variants.Count)" }

function Invoke-Shuffle($list, [System.Random]$random) {
    $items = [System.Collections.Generic.List[object]]::new()
    foreach ($item in $list) { [void]$items.Add($item) }
    for ($i = $items.Count - 1; $i -gt 0; $i--) {
        $j = $random.Next($i + 1)
        $tmp = $items[$i]
        $items[$i] = $items[$j]
        $items[$j] = $tmp
    }
    return $items
}

function Test-Valid($combo) {
    if ($null -eq $combo -or $combo.Count -ne 4) { return $false }
    $families = @{}
    $used = 0
    foreach ($item in $combo) {
        if ($families.ContainsKey($item.FamilyId)) { return $false }
        $families[$item.FamilyId] = $true
        if (($used -band $item.Channels) -ne 0) { return $false }
        $used = $used -bor $item.Channels
    }
    return $true
}

function Find-Fill([int]$slot, $candidates, $result, $families, [int]$used) {
    if ($slot -ge 4) { return $true }
    foreach ($candidate in $candidates) {
        if ($families.ContainsKey($candidate.FamilyId)) { continue }
        if (($used -band $candidate.Channels) -ne 0) { continue }
        $result[$slot] = $candidate
        $families[$candidate.FamilyId] = $true
        if (Find-Fill ($slot + 1) $candidates $result $families ($used -bor $candidate.Channels)) {
            return $true
        }
        $families.Remove($candidate.FamilyId) | Out-Null
    }
    return $false
}

function Invoke-Generate($allVariants, [int]$seed) {
    $random = [System.Random]::new($seed)
    $candidates = Invoke-Shuffle $allVariants $random
    $result = New-Object object[] 4
    $families = @{}
    if (-not (Find-Fill 0 $candidates $result $families 0)) {
        throw "No valid combination for seed $seed"
    }
    # Mirrors CombinationGenerator.ShuffleSlots: slot order is shuffled after the four are chosen.
    for ($i = 3; $i -gt 0; $i--) {
        $j = $random.Next($i + 1)
        $tmp = $result[$i]
        $result[$i] = $result[$j]
        $result[$j] = $tmp
    }
    return $result
}

$conflictFailures = 0
for ($seed = 0; $seed -lt $ConflictSeeds; $seed++) {
    $first = Invoke-Generate $variants $seed
    $second = Invoke-Generate $variants $seed
    if (-not (Test-Valid $first)) { $conflictFailures++ }
    $a = ($first | ForEach-Object { $_.LegacyId }) -join ','
    $b = ($second | ForEach-Object { $_.LegacyId }) -join ','
    if ($a -ne $b) { $conflictFailures++ }
}

$observed = [System.Collections.Generic.HashSet[int]]::new()
$familyCounts = @{}
$legacyCounts = @{}
$handCounts = @{ left = 0; right = 0; shift = 0; space = 0 }
$slotFamily = @{}
for ($seed = 0; $seed -lt $CoverageSeeds; $seed++) {
    $combo = Invoke-Generate $variants $seed
    for ($slot = 0; $slot -lt 4; $slot++) {
        $def = $combo[$slot]
        [void]$observed.Add($def.LegacyId)
        if (-not $familyCounts.ContainsKey($def.FamilyId)) { $familyCounts[$def.FamilyId] = 0 }
        $familyCounts[$def.FamilyId]++
        if (-not $legacyCounts.ContainsKey($def.LegacyId)) { $legacyCounts[$def.LegacyId] = 0 }
        $legacyCounts[$def.LegacyId]++
        $sf = "$slot|$($def.FamilyId)"
        if (-not $slotFamily.ContainsKey($sf)) { $slotFamily[$sf] = 0 }
        $slotFamily[$sf]++
        if (($def.Channels -band 12) -ne 0) { $handCounts.left++ }
        if (($def.Channels -band 3) -ne 0) { $handCounts.right++ }
        if (($def.Channels -band 16) -ne 0) { $handCounts.shift++ }
        if (($def.Channels -band 32) -ne 0) { $handCounts.space++ }
    }
}

$missingLegacy = @()
foreach ($v in $variants) {
    if (-not $observed.Contains($v.LegacyId)) { $missingLegacy += $v.LegacyId }
}

$seed = 17
$firstIds = (Invoke-Generate $variants $seed | ForEach-Object { $_.LegacyId }) -join ','
$retryIds = (Invoke-Generate $variants $seed | ForEach-Object { $_.LegacyId }) -join ','
$changed = 0
for ($offset = 1; $offset -le 40; $offset++) {
    $next = (Invoke-Generate $variants ($seed + $offset) | ForEach-Object { $_.LegacyId }) -join ','
    if ($next -ne $firstIds) { $changed++ }
}

$axisFamilies = $variants | Where-Object { $_.ModuleKind -in 1, 3, 7, 8 }
$axisOk = ($axisFamilies | Where-Object {
    $expect = ($_.ControlScheme -eq 2 -or $_.ControlScheme -eq 5)
    $_.Vertical -eq $expect
}).Count -eq $axisFamilies.Count

$summary = [ordered]@{
    generatedAt = (Get-Date).ToString('yyyy-MM-dd HH:mm:ss')
    variantCount = $variants.Count
    conflictSeeds = $ConflictSeeds
    conflictFailures = $conflictFailures
    coverageSeeds = $CoverageSeeds
    observedLegacyCount = $observed.Count
    missingLegacy = $missingLegacy
    retrySameSeed = ($firstIds -eq $retryIds)
    newCombinationChangedWithin40 = $changed
    axisPolicyVariantsChecked = $axisFamilies.Count
    axisPolicyOk = $axisOk
}
$summaryPath = Join-Path $EvidenceDir 'combination-summary.json'
$summary | ConvertTo-Json | Set-Content -LiteralPath $summaryPath -Encoding UTF8

$reportPath = Join-Path $EvidenceDir 'slot-bias-report.md'
$sb = New-Object System.Text.StringBuilder
[void]$sb.AppendLine('# Phase 4.3 slot / hand bias report')
[void]$sb.AppendLine()
[void]$sb.AppendLine("- Source: Tools/Validation/Invoke-Phase4CombinationEvidence.ps1 (mirrors CombinationGenerator)")
[void]$sb.AppendLine("- Seeds: $CoverageSeeds")
[void]$sb.AppendLine("- Slots per seed: 4")
[void]$sb.AppendLine("- Generated: $($summary.generatedAt)")
[void]$sb.AppendLine()
[void]$sb.AppendLine('## Family frequency')
[void]$sb.AppendLine()
[void]$sb.AppendLine('| familyId | count |')
[void]$sb.AppendLine('|---|---:|')
foreach ($key in ($familyCounts.Keys | Sort-Object)) {
    [void]$sb.AppendLine("| $key | $($familyCounts[$key]) |")
}
[void]$sb.AppendLine()
[void]$sb.AppendLine('## Legacy ID frequency')
[void]$sb.AppendLine()
[void]$sb.AppendLine('| legacyId | count |')
[void]$sb.AppendLine('|---|---:|')
foreach ($key in ($legacyCounts.Keys | Sort-Object)) {
    [void]$sb.AppendLine("| $key | $($legacyCounts[$key]) |")
}
[void]$sb.AppendLine()
[void]$sb.AppendLine('## Hand / channel occupancy')
[void]$sb.AppendLine()
[void]$sb.AppendLine('| band | count |')
[void]$sb.AppendLine('|---|---:|')
foreach ($key in @('left', 'right', 'shift', 'space')) {
    [void]$sb.AppendLine("| $key | $($handCounts[$key]) |")
}
[void]$sb.AppendLine()
[void]$sb.AppendLine('## Slot x family coverage')
[void]$sb.AppendLine()
$slotGaps = @()
foreach ($family in ($familyCounts.Keys | Sort-Object)) {
    for ($slot = 0; $slot -lt 4; $slot++) {
        $sf = "$slot|$family"
        if (-not $slotFamily.ContainsKey($sf)) { $slotGaps += $sf }
    }
}
if ($slotGaps.Count -eq 0) {
    [void]$sb.AppendLine('Each family appears in every slot index at least once.')
} else {
    [void]$sb.AppendLine('Gaps:')
    foreach ($gap in $slotGaps) { [void]$sb.AppendLine("- $gap") }
}
Set-Content -LiteralPath $reportPath -Value $sb.ToString() -Encoding UTF8

Write-Output "conflictFailures=$conflictFailures observed=$($observed.Count) missing=$($missingLegacy -join ',') retryOk=$($firstIds -eq $retryIds) changed=$changed axisOk=$axisOk"
Write-Output "summary=$summaryPath"
Write-Output "report=$reportPath"

if ($conflictFailures -ne 0 -or $observed.Count -ne 30 -or $missingLegacy.Count -ne 0 -or $firstIds -ne $retryIds -or $changed -le 0 -or -not $axisOk -or $slotGaps.Count -ne 0) {
    exit 1
}
exit 0
