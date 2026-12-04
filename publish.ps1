param(
    [string]$Version = "0.1.0-alpha",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$dotnetRoot = if ($env:DOTNET_ROOT) { $env:DOTNET_ROOT } else { Join-Path $root ".dotnet" }
$dotnet = Join-Path $dotnetRoot "dotnet.exe"
if (-not (Test-Path $dotnet)) { $dotnet = "dotnet" }

$name = "ReTally-$Version-$Runtime"
$output = Join-Path $root "dist\$name"
$zip = Join-Path $root "dist\$name.zip"

Write-Host "Publishing $name"
& $dotnet publish (Join-Path $root "src\ReTally.Desktop\ReTally.Desktop.csproj") `
    -c Release `
    -r $Runtime `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=none `
    -p:Version=$Version `
    -o $output

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $output "*") -DestinationPath $zip -CompressionLevel Optimal

$hash = Get-FileHash $zip -Algorithm SHA256
"$($hash.Hash)  $(Split-Path $zip -Leaf)" | Set-Content "$zip.sha256"

Write-Host ""
Write-Host "Published: $zip"
Write-Host "Checksum : $zip.sha256"
Write-Host "Size     : $([math]::Round((Get-Item $zip).Length / 1MB, 1)) MB"
