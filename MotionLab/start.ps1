# Starts Motion Lab on http://127.0.0.1:8765 and opens the check-in page.
# Usage:  powershell -ExecutionPolicy Bypass -File start.ps1        (add -NoBrowser to skip opening the page)
param([switch]$NoBrowser)
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

# Python 3.10+: $env:MOTIONLAB_PYTHON, then python/py on PATH (skipping the Microsoft Store stub), then Miniconda.
$candidates = @($env:MOTIONLAB_PYTHON, "python", "py", "$env:USERPROFILE\miniconda3\python.exe", "$env:USERPROFILE\anaconda3\python.exe") | Where-Object { $_ }
$python = $null
foreach ($c in $candidates) {
    try {
        $v = & $c -c "import sys; print(sys.version_info >= (3, 10))" 2>$null
        if ($LASTEXITCODE -eq 0 -and $v -eq "True") { $python = $c; break }
    } catch { }
}
if (-not $python) { Write-Error "Python 3.10 or newer was not found. Install it, or set MOTIONLAB_PYTHON to python.exe." }

$serveArgs = @("-m", "motionlab", "serve")
if (-not $NoBrowser) { $serveArgs += "--open" }
& $python @serveArgs
