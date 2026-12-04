param(
    [string]$DatabasePath = ""
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($DatabasePath)) {
    $DatabasePath = Join-Path $root "testdata\retally-sample.db"
}

if (-not (Test-Path $DatabasePath)) {
    throw "Sample database not found: $DatabasePath. Run .\seed-sample.ps1 first."
}

$exe = Join-Path $root "src\ReTally.Desktop\bin\Debug\net10.0-windows\ReTally.exe"
if (-not (Test-Path $exe)) {
    throw "ReTally.exe not found: $exe. Build the solution first (dotnet build ReTally.slnx)."
}

$env:DOTNET_ROOT = if ($env:DOTNET_ROOT) { $env:DOTNET_ROOT } else { Join-Path $root ".dotnet" }
$env:RETALLY_DB_PATH = (Resolve-Path $DatabasePath).Path

$process = Start-Process -FilePath $exe -PassThru
Start-Sleep -Seconds 6
$process.Refresh()
Write-Host ("ReTally started (PID " + $process.Id + ") using " + $env:RETALLY_DB_PATH)
