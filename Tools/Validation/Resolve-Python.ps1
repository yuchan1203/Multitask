# Returns a python executable that Start-Process can launch.
# Windows "App execution aliases" in ...\Microsoft\WindowsApps can be stale (for example after a Python install
# manager update) and then fail with "path not found", so prefer a real python.exe and fall back to the py launcher.
function Resolve-Python {
    $candidates = @(Get-Command python, python3 -CommandType Application -All -ErrorAction SilentlyContinue)
    foreach ($candidate in $candidates) {
        if ($candidate.Source -notmatch '\\WindowsApps\\' -and (Test-Path -LiteralPath $candidate.Source)) {
            return $candidate.Source
        }
    }

    $launcher = Get-Command py -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($launcher) {
        $resolved = & $launcher.Source -c 'import sys; print(sys.executable)' 2>$null
        if ($LASTEXITCODE -eq 0 -and $resolved -and (Test-Path -LiteralPath $resolved.Trim())) {
            return $resolved.Trim()
        }
    }

    throw 'Python was not found. Install Python, or put a real python.exe ahead of ...\Microsoft\WindowsApps in PATH.'
}
