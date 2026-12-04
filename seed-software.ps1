$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$dotnetRoot = if ($env:DOTNET_ROOT) { $env:DOTNET_ROOT } else { Join-Path $root ".dotnet" }
$dotnet = Join-Path $dotnetRoot "dotnet.exe"
if (-not (Test-Path $dotnet)) { $dotnet = "dotnet" }

Write-Host "Adding sample data to the software database (existing companies are kept)."

if (Get-Process ReTally -ErrorAction SilentlyContinue) {
    throw "ReTally is running. Close the app first, then run this script again."
}

& $dotnet run --project (Join-Path $root "tools\ReTally.Seed\ReTally.Seed.csproj")
exit $LASTEXITCODE
