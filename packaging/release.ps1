# Builds the Release output, packs it into dist\, and compiles the Inno
# installer when ISCC.exe is on the machine.
#   powershell -File packaging\release.ps1 [-Installer]
# Artifacts: dist\Verjot-<version>.zip, dist\SHA256SUMS.txt, dist\CHANGELOG.md
#            and (with -Installer) dist\Daoji-<version>-setup.exe
param([switch]$Installer, [string]$DotNet = "")
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

# a machine may have a runtime-only dotnet on PATH: prefer a known SDK location
if (-not $DotNet) {
    $sdkCandidate = Join-Path $root "..\tools\dotnet\dotnet.exe"
    if (Test-Path $sdkCandidate) { $DotNet = $sdkCandidate } else { $DotNet = "dotnet" }
}
Write-Host "sdk: $DotNet"

# the publish output is what the installer packs: self-contained, no .NET install needed
& $DotNet publish "$root\DynamicIsland.csproj" -c Release -r win-x64 --self-contained true -o "$root\publish\Verjot"
if ($LASTEXITCODE -ne 0) { throw "publish failed" }

$pub = "$root\publish\Verjot"
$ver = (Get-Item "$pub\Verjot.exe").VersionInfo.FileVersion
New-Item -ItemType Directory -Force "$root\dist" | Out-Null

$zip = "$root\dist\Verjot-$ver.zip"
Compress-Archive -Path "$pub\*" -DestinationPath $zip -Force
Write-Host "packed: $zip"

# checksums for everything currently in dist
$sums = "$root\dist\SHA256SUMS.txt"
Get-ChildItem "$root\dist" -File | Where-Object { $_.Name -ne 'SHA256SUMS.txt' } |
    ForEach-Object { "{0}  {1}" -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash, $_.Name } |
    Set-Content $sums -Encoding ascii
Write-Host "checksums: $sums"

# changelog: the commits since the last v* tag (or the last 20 when no tag exists)
$range = 'HEAD~20..HEAD'
git describe --tags --abbrev=0 2>$null
if ($LASTEXITCODE -eq 0) { $range = "$(git describe --tags --abbrev=0)..HEAD" }
$cl = "$root\dist\CHANGELOG.md"
Set-Content $cl -Encoding utf8 ("# 岛记 $ver`n`n" + ((git log $range --oneline) -join "`n"))
Write-Host "changelog: $cl"

if ($Installer) {
    $iscc = @("$env:ProgramFiles\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($iscc) { & $iscc "/DAppVer=$ver" "$root\installer\DynamicIsland.iss"; Write-Host "installer built" }
    else { Write-Host "ISCC.exe not found - zip only (install Inno Setup 6 for the installer)" }
}
