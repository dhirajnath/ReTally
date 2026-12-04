param(
    [string]$Version = "0.1.0-alpha",
    [switch]$SkipPublish
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$publishFolder = Join-Path $root "dist\ReTally-$Version-win-x64"

if (-not $SkipPublish -or -not (Test-Path (Join-Path $publishFolder "ReTally.exe"))) {
    & (Join-Path $root "publish.ps1") -Version $Version
    if ($LASTEXITCODE -ne 0) {
        throw "publish.ps1 failed with exit code $LASTEXITCODE"
    }
}

$iscc = Join-Path $root ".tools\InnoSetup\ISCC.exe"
if (-not (Test-Path $iscc)) {
    $iscc = "ISCC.exe"
}

Write-Host "Compiling installer with $iscc"
& $iscc "/DAppVersion=$Version" (Join-Path $root "installer\ReTally.iss")
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup compilation failed with exit code $LASTEXITCODE"
}

$setup = Join-Path $root "dist\ReTally-$Version-win-x64-setup.exe"
if (-not (Test-Path $setup)) {
    throw "Expected installer was not produced: $setup"
}

$hash = Get-FileHash $setup -Algorithm SHA256
"$($hash.Hash)  $(Split-Path $setup -Leaf)" | Set-Content "$setup.sha256"

Write-Host ""
Write-Host "Installer: $setup"
Write-Host "Checksum : $setup.sha256"
Write-Host "Size     : $([math]::Round((Get-Item $setup).Length / 1MB, 1)) MB"
