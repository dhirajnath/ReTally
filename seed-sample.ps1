param(
    [string]$DatabasePath = ""
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$dotnetRoot = if ($env:DOTNET_ROOT) { $env:DOTNET_ROOT } else { Join-Path $root ".dotnet" }
$dotnet = Join-Path $dotnetRoot "dotnet.exe"
if (-not (Test-Path $dotnet)) { $dotnet = "dotnet" }

if ([string]::IsNullOrWhiteSpace($DatabasePath)) {
    $DatabasePath = Join-Path $root "testdata\retally-sample.db"
}

Write-Host "Seeding ReTally sample database: $DatabasePath"
Write-Host "(this overwrites the file, so any changes you made to it are discarded)"

& $dotnet run --project (Join-Path $root "tools\ReTally.Seed\ReTally.Seed.csproj") -- --fresh $DatabasePath
exit $LASTEXITCODE
