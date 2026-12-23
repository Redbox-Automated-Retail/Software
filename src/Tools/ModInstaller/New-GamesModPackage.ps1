<#
.SYNOPSIS
  Build the games mod package: rb-games-mod-<version>.zip with the installer, its launchers and the three engine files.
.DESCRIPTION
  The package is built from committed code only: a throwaway checkout of -Branch with -Patches (the community
  patches, which feature branches never contain) merged in without a commit. Uncommitted changes are not included.
  If the patches conflict with the branch, nothing is built.
.EXAMPLE
  .\New-GamesModPackage.ps1 -Version 1.0.0            # -> out\rb-games-mod-1.0.0.zip (current branch + community/patches)
.EXAMPLE
  .\New-GamesModPackage.ps1 -Version 1.0.0-test -Branch feat/games -Patches ""   # without the patches
#>
param(
    [Parameter(Mandatory)] [string] $Version,
    [string] $Out = (Join-Path $PSScriptRoot "out"),
    # the branch (or any commit) to build; default: the branch checked out here
    [string] $Branch,
    # merged in for the build; "" builds the branch alone
    [string] $Patches = "community/patches",
    # where the throwaway checkout goes (it is removed afterwards)
    [string] $WorkDir = (Join-Path $PSScriptRoot "out\src"),
    # the engine build the Rental assemblies were decompiled from; the installer refuses other versions without --force
    [string[]] $EngineVersions = @("1.88.0.80")
)
$ErrorActionPreference = "Stop"
# git writes progress to stderr, which Windows PowerShell turns into errors under "Stop"; run it with stderr kept as text
function Invoke-Git { $ErrorActionPreference = "Continue"; $o = & git @args 2>&1 | ForEach-Object { "$_" }; $global:LASTEXITCODE = $LASTEXITCODE; $o }
$here =(Resolve-Path (Join-Path $PSScriptRoot "..\..\..")).Path
if (-not $Branch) { $Branch = (git -C $here rev-parse --abbrev-ref HEAD).Trim() }
$commit = (git -C $here rev-parse --short "$Branch^{commit}").Trim()
if ($LASTEXITCODE -or -not $commit) { throw "no such branch or commit: $Branch" }
if (git -C $here status --porcelain -- src) { Write-Warning "uncommitted changes under src are not in the package (it is built from $Branch as committed)" }

# the throwaway checkout, with the patches merged in
if (Test-Path $WorkDir) { Invoke-Git -C $here worktree remove --force $WorkDir | Out-Null; Remove-Item $WorkDir -Recurse -Force -ErrorAction SilentlyContinue }
Invoke-Git -C $here worktree prune | Out-Null
Invoke-Git -C $here worktree add --detach -q $WorkDir $commit
if ($LASTEXITCODE) { throw "could not check out $Branch in $WorkDir" }
try {
$repo = $WorkDir
$patchCommit = $null
if ($Patches) {
    $patchCommit = (git -C $here rev-parse --short "$Patches^{commit}").Trim()
    if ($LASTEXITCODE -or -not $patchCommit) { throw "no such patches branch: $Patches (pass -Patches `"`" to build without)" }
    Invoke-Git -C $repo merge --no-commit --no-ff -q $patchCommit | Out-Null
    if ($LASTEXITCODE) {
        $conflicts = git -C $repo diff --name-only --diff-filter=U
        Invoke-Git -C $repo merge --abort | Out-Null
        throw "$Patches does not merge cleanly into $Branch; conflicts in:`n  $($conflicts -join "`n  ")`nfix the patch on $Patches so it applies (merging main into it may be enough) and build again"
    }
}
$source = "$Branch@$commit" + $(if ($patchCommit) { " + $Patches@$patchCommit" } else { "" })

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
& (Join-Path $repo "src\Tools\ModInstaller\build.ps1") -Out (Join-Path $Out "tool") | Out-Null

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
# files the community patches add (their community-patches.json): each Project is built and its Output shipped at Path
$halVersions = @()
$patchManifest = Join-Path $repo "community-patches.json"
if (Test-Path $patchManifest) {
    $pm = Get-Content -Raw $patchManifest | ConvertFrom-Json
    foreach ($x in @($pm.Files)) {
        $proj = Join-Path $repo $x.Project
        & $msbuild $proj -restore -p:Configuration=Release "-p:ArtifactsPath=$artifacts" -m -v:q -nologo
        if ($LASTEXITCODE) { throw "MSBuild failed on $($x.Project)" }
        $files += @{ Src = "$([IO.Path]::GetFileNameWithoutExtension($proj))\release\$($x.Output)"; Path = $x.Path }
        New-Item -ItemType Directory -Force (Split-Path (Join-Path $stage "payload\$($x.Path)")) | Out-Null
    }
    if ($pm.HalVersions) { $halVersions = @($pm.HalVersions) }
}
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
    Commit = $source
    Built = (Get-Date).ToString("s")
    EngineVersions = $EngineVersions
    # the HAL builds the patched HAL files are for (only checked when the package has halservice\ files)
    HalVersions = @($halVersions)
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
$readme = (Get-Content (Join-Path $repo "src\Tools\ModInstaller\README-package.txt") -Raw).Replace("{VERSION}", $Version).Replace("{ENGINE}", ($EngineVersions -join " or "))
# the patches branch describes its own patches; they go at the end of the readme
$patchNotes = Join-Path $repo "community-patches.txt"
if (Test-Path $patchNotes) { $readme = $readme.TrimEnd() + "`r`n`r`n" + (Get-Content $patchNotes -Raw).Trim() + "`r`n" }
$readme | Set-Content (Join-Path $stage "README.txt") -Encoding ASCII

$zip = Join-Path $Out "$name.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip
"built $zip ($source)"
} finally {
    Invoke-Git -C $here worktree remove --force $WorkDir | Out-Null
    Invoke-Git -C $here worktree prune | Out-Null
}
