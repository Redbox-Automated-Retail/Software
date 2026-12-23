# rb-modinstall: install a kiosk mod package, and take it off again

`rb-modinstall.exe` runs on the kiosk (as administrator) and installs the files of a mod package into the kiosk's
`REDS` folder. A package is a folder with:

- `mod.json`: the mod's id, name, version, the engine versions it is built for, and each file's path (relative to
  `REDS`) and SHA-256;
- `SystemConfig` (optional): `{ "<CategoryName>": { "<SettingName>": "<value>" } }` for `Kiosk Engine\data\system.config`;
- `MarketingConfig` (optional): the same shape, for `Kiosk Engine\data\marketing.config` (recorded in `state.json` as
  `MarketingConfigChanges`);
- `MachineSettings` (optional): `{ "<path>": { "<key>": "<value>" } }` for the engine's registry settings under
  `HKLM\SOFTWARE\Redbox\REDS\Kiosk Engine` (`WOW6432Node`: the engine and the tool are 32-bit);
- `payload\`: the files, laid out like `REDS` (for example `payload\Kiosk Engine\bin\Redbox.Rental.UI.exe`);
  paths starting `halservice\` go into the HAL service's install instead (the folder above the `bin` folder of
  the `HalSvc$Default` service's exe, else `Redbox\halservice`), for example
  `payload\halservice\bin\Redbox.HAL.Controller.Framework.dll`;
- `rb-modinstall.exe` and the launchers `install.cmd`, `uninstall.cmd` and `status.cmd`, which ask for
  administrator rights and keep the window open;
- `README.txt` for the people installing it.

```bat
rb-modinstall install   [--force] [--no-restart] [--reds DIR]
rb-modinstall uninstall [--no-restart] [--reds DIR]
rb-modinstall status
```

`install`, in order:

1. checks every payload file against `mod.json`, and `kioskengine.exe`'s file version against `EngineVersions`
   (`--force` installs anyway), and, when the package has `halservice\` files, `halsvc-win32.exe`'s against
   `HalVersions`;
2. exports `HKLM\SOFTWARE\Redbox` (32- and 64-bit views) to `.reg` files, a safety net for putting a kiosk
   back by hand;
3. backs up every file it will replace. Only the first install backs a file up, so after updates `uninstall`
   still returns the stock file. A file that didn't exist is recorded as such and deleted on `uninstall`;
4. stops the running Redbox services: `updatemgrd$default` and `updateclient$service` first (they start and stop
   the engine), then `kioskclient$service`, `device$service`, any other service installed under a `\Redbox\`
   folder, and `HalSvc$Default` last;
5. kills `kioskengine`;
6. copies the payload and checks each copy's hash. KioskShell relaunches the engine on its own after a while; if a
   file is locked, the tool kills the engine again and retries;
7. applies `SystemConfig`, `MarketingConfig` and `MachineSettings`. Each setting is set the first time a package
   brings it and its old value (or that it didn't exist) goes in `state.json`; updates skip settings already
   recorded, so the operator's later changes stay. The first change to each config file also copies it to
   `backup\<file>.before-mod`;
8. if a copy or a setting fails, puts the previous files and settings back;
9. starts the services it stopped, in reverse order, then launches `kioskengine.exe` from `Kiosk Engine\bin` if
   it was running before. From a remote session (session 0) it doesn't launch the engine, and says to reboot or
   press Ctrl+Alt+Enter on the kiosk.

`uninstall` stops everything the same way, restores the backups and the recorded settings
(removing the ones the mod added), restarts, and renames the state folder to
`<id>.uninstalled-<time>`.

State, backups, registry exports and `log.txt` are in `%ProgramData%\Redbox\mods\<id>\`.

## Building

`.\build.ps1` builds `out\rb-modinstall.exe` with the C# compiler in Windows' .NET Framework folder (x86, .NET 4.x,
no dependencies; JSON is parsed by `..\Reprovision\Json.cs`).

`.\New-GamesModPackage.ps1 -Version 1.0.0` builds the games mod package, `out\rb-games-mod-1.0.0.zip`:

- checks out the branch (`-Branch`, default the one checked out here) as committed into a throwaway worktree
  (`-WorkDir`, default `out\src`, removed afterwards); uncommitted changes are not included;
- merges the community patches (`-Patches`, default `community/patches`; `-Patches ""` for none) into it without
  committing, and stops if they conflict. That branch holds the changes community kiosks need (field maintenance
  login, ...) and is never merged into feature branches, so they stay free of them;
- builds `Redbox.Rental.Model`, `Redbox.Rental.UI` and `Redbox.Rental.Services` (Release, with MSBuild found by
  `vswhere`, or in the Visual Studio folders when `vswhere` doesn't list it);
- builds the tool;
- writes `mod.json` with the hashes, the source (`<branch>@<commit> + <patches>@<commit>`),
  `GameEnable<name>` / `GameHasContent<name>` = `true` for all 21 consoles, and `MarketingGeneral` `EndGameRentals` /
  `EndGames` = `false`. Kiosks from after Redbox stopped renting games have both set to `true` (Redbox's switch for the
  end of games), and the Rental UI hides the RENT GAMES button and all games while either is on;
- adds the launchers and `README.txt` (from `README-package.txt`, plus the patches' `community-patches.txt`).

`-EngineVersions` sets the engine builds it accepts (default `1.88.0.80`, the build the Rental assemblies were
decompiled from).
