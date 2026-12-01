# Builds the Release output, packs it into dist\Verjot-<version>.zip, and
# compiles the Inno installer when ISCC.exe is on the machine.
#   powershell -File packaging\release.ps1 [-Installer]
param([switch]$Installer)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

dotnet build "$root\DynamicIsland.csproj" -c Release -v q --nologo
if ($LASTEXITCODE -ne 0) { throw "build failed" }

$bin = "$root\bin\Release\net10.0-windows10.0.19041.0"
$ver = (Get-Item "$bin\Verjot.exe").VersionInfo.FileVersion
New-Item -ItemType Directory -Force "$root\dist" | Out-Null

$zip = "$root\dist\Verjot-$ver.zip"
Compress-Archive -Path "$bin\*" -DestinationPath $zip -Force
Write-Host "packed: $zip"

if ($Installer) {
    $iscc = @("$env:ProgramFiles\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($iscc) { & $iscc "$root\installer\DynamicIsland.iss"; Write-Host "installer built" }
    else { Write-Host "ISCC.exe not found - zip only (install Inno Setup 6 for the installer)" }
}
