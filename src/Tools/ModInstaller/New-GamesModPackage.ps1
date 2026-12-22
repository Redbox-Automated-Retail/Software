<#
.SYNOPSIS
  Build the games mod package: rb-games-mod-<version>.zip with the installer, its launchers and the three engine files.
.EXAMPLE
  .\New-GamesModPackage.ps1 -Version 1.0.0            # -> out\rb-games-mod-1.0.0.zip
#>
param(
    [Parameter(Mandatory)] [string] $Version,
    [string] $Out = (Join-Path $PSScriptRoot "out"),
    # the engine build the Rental assemblies were decompiled from; the installer refuses other versions without --force
    [string[]] $EngineVersions = @("1.88.0.80")
)
$ErrorActionPreference = "Stop"
$repo = (Resolve-Path (Join-Path $PSScriptRoot "..\..\..")).Path
$commit = (git -C $repo rev-parse --short HEAD).Trim()
$dirty = [bool](git -C $repo status --porcelain -- src/Rental)
if ($dirty) { Write-Warning "src/Rental has uncommitted changes; the package is built from the working tree" }

$msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -prerelease -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
if (-not $msbuild) {
    # vswhere skips installs it thinks are incomplete (for example mid-update); look for MSBuild directly
    $msbuild = Get-ChildItem "$env:ProgramFiles\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles(x86)}\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\MSBuild.exe" -ErrorAction SilentlyContinue |
        Sort-Object { $_.VersionInfo.FileVersionRaw } -Descending | Select-Object -First 1 -ExpandProperty FullName
}
if (-not $msbuild) { throw "MSBuild not found (install Visual Studio or the Build Tools)" }
$artifacts = Join-Path $Out "build"
foreach ($p in "Redbox.Rental.Model", "Redbox.Rental.UI", "Redbox.Rental.Services") {
    & $msbuild (Join-Path $repo "src\Rental\$p\$p.csproj") -restore -p:Configuration=Release "-p:ArtifactsPath=$artifacts" -m -v:q -nologo
    if ($LASTEXITCODE) { throw "MSBuild failed on $p" }
}
& (Join-Path $PSScriptRoot "build.ps1") -Out (Join-Path $Out "tool") | Out-Null

$name = "rb-games-mod-$Version"
$stage = Join-Path $Out $name
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
$bin = Join-Path $stage "payload\Kiosk Engine\bin"
New-Item -ItemType Directory -Force $bin | Out-Null
$files = @(
    @{ Src = "redbox.rental.model\release\Redbox.Rental.Model.dll"; Path = "Kiosk Engine\bin\Redbox.Rental.Model.dll" },
    @{ Src = "redbox.rental.services\release\Redbox.Rental.Services.dll"; Path = "Kiosk Engine\bin\Redbox.Rental.Services.dll" },
    @{ Src = "redbox.rental.ui\release\Redbox.Rental.UI.exe"; Path = "Kiosk Engine\bin\Redbox.Rental.UI.exe" }
)
$entries = foreach ($f in $files) {
    $dst = Join-Path $stage "payload\$($f.Path)"
    Copy-Item (Join-Path $artifacts "bin\$($f.Src)") $dst
    [ordered]@{ Path = $f.Path; Sha256 = (Get-FileHash $dst -Algorithm SHA256).Hash.ToLowerInvariant() }
}
# the setting names of all 21 consoles (TitleProductTypes / Configuration.cs)
$consoles = 'Xbox360', 'XboxOne', 'PS3', 'PS4', 'Wii', 'WiiU', 'NintendoSwitch', 'PS2', 'PSP', 'DS', 'PC',
    'PS1', 'PS5', 'PSVita', 'Xbox', 'XboxSeries', 'GameCube', 'DSi', '3DS', 'New3DS', 'NintendoSwitch2'
$gameEnable = [ordered]@{}; $gameHasContent = [ordered]@{}
foreach ($c in $consoles) { $gameEnable["GameEnable$c"] = "true"; $gameHasContent["GameHasContent$c"] = "true" }
$mod = [ordered]@{
    Format = 1
    Id = "games"
    Name = "Redbox games mod"
    Version = $Version
    Commit = $commit + $(if ($dirty) { "+dirty" } else { "" })
    Built = (Get-Date).ToString("s")
    EngineVersions = $EngineVersions
    Files = @($entries)
    # every console switched on (system.config) and marked as stocked (the engine's registry machine settings);
    # the installer sets each one once and uninstall puts the old values back
    SystemConfig = [ordered]@{ Games = $gameEnable }
    # when Redbox stopped renting games it set EndGameRentals / EndGames = true in the kiosks' marketing.config,
    # and the Rental UI hides the RENT GAMES button and every game while either is true, whatever the switches above say
    MarketingConfig = [ordered]@{ MarketingGeneral = [ordered]@{ EndGameRentals = "false"; EndGames = "false" } }
    MachineSettings = [ordered]@{ Store = $gameHasContent }
}
($mod | ConvertTo-Json -Depth 5) | Set-Content (Join-Path $stage "mod.json") -Encoding ASCII
Copy-Item (Join-Path $Out "tool\rb-modinstall.exe") $stage

# Launchers: double-click; each asks for administrator rights, then leaves the window open to read.
$launcher = @'
@echo off
net session >nul 2>&1
if errorlevel 1 (
  powershell -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
  exit /b
)
cd /d "%~dp0"
rb-modinstall.exe {0}
echo.
pause
'@
foreach ($c in "install", "uninstall", "status") { ($launcher -replace '\{0\}', $c) | Set-Content (Join-Path $stage "$c.cmd") -Encoding ASCII }
(Get-Content (Join-Path $PSScriptRoot "README-package.txt") -Raw).Replace("{VERSION}", $Version).Replace("{ENGINE}", ($EngineVersions -join " or ")) |
    Set-Content (Join-Path $stage "README.txt") -Encoding ASCII

$zip = Join-Path $Out "$name.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip
"built $zip ($commit)"
