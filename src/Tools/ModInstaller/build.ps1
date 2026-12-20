<#
.SYNOPSIS
  Build rb-modinstall.exe (x86, .NET 4.x) with the C# compiler that ships with Windows' .NET Framework.
  Nothing else is needed, so a kiosk can build it too.
.EXAMPLE
  .\build.ps1                    # -> out\rb-modinstall.exe
#>
param([string] $Out = (Join-Path $PSScriptRoot "out"))
$ErrorActionPreference = "Stop"
# x86 like the kiosk's own programs. The 4.x compiler: the mods are built for engine 1.88, which runs on 4.x.
$csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw "no $csc" }
New-Item -ItemType Directory -Force $Out | Out-Null
$exe = Join-Path $Out "rb-modinstall.exe"
& $csc /nologo /target:exe /platform:x86 /optimize+ "/out:$exe" `
    /r:System.ServiceProcess.dll /r:System.Core.dll /r:System.Management.dll `
    (Join-Path $PSScriptRoot "ModInstaller.cs") (Join-Path $PSScriptRoot "..\Reprovision\Json.cs")
if ($LASTEXITCODE) { throw "csc failed ($LASTEXITCODE)" }
"built $exe"
