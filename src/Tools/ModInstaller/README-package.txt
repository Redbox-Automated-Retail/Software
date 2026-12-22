Redbox games mod {VERSION}
=========================

Brings games back to the kiosk: a RENT GAMES button on the start screen, the games browse page with its genre
row, and a PLATFORM > button that picks a brand (PlayStation, Xbox, Nintendo, PC) and then a console.

Consoles: PS1, PS2, PS3, PS4, PS5, PSP, PS Vita, Xbox, Xbox 360, Xbox One, Xbox Series X|S, GameCube, Wii, Wii U,
Switch, Switch 2, DS, DSi, 3DS, New 3DS and PC.

The installer switches all of them on: GameEnable<name> = true in the Games category of data\system.config, and
GameHasContent<name> = true in the registry (HKLM\SOFTWARE\WOW6432Node\Redbox\REDS\Kiosk Engine\Store). A console
shows only when both are true. To hide one, set either to false, for example GameEnablePS5 in system.config.
Updates don't set them again, so your changes stay; uninstall puts back the values from before the mod.

It also sets EndGameRentals and EndGames to false in the MarketingGeneral category of data\marketing.config.
Redbox switched both on for every kiosk when it stopped renting games, and while either is true the start screen
has no RENT GAMES button and no games show anywhere, whatever the switches above say. Setting EndGames back to true
hides games again without uninstalling.

The field maintenance and control panel logins accept any user name and password, since there is no Redbox
backend to check them against. (The mod replaces Redbox.Rental.Services.dll, which is where logins are checked,
so this also replaces any older login patch.)

The consoles Redbox never had use these product type IDs in the catalog (TitleManager):
  PS1 101, PS5 102, PS Vita 103, Xbox 104, Xbox Series X|S 105, GameCube 106, DSi 107, 3DS 108, New 3DS 109,
  Switch 2 110.
Redbox's own: Xbox 360 3, PS2 4, PS3 5, PSP 6, Wii 7, DS 8, PC 9, Wii U 10, PS4 11, Xbox One 12, Switch 18.

Requires Kiosk Engine {ENGINE}. The installer checks this and stops if the kiosk has another version.


Installing
----------
1. Copy this folder to the kiosk (anywhere, for example the desktop or a USB stick).
2. Double-click install.cmd and allow it to run as administrator.

It will:
  - check the package files and the engine version;
  - export the Redbox registry keys (both 32- and 64-bit views) to .reg files;
  - back up the three engine files it replaces;
  - stop the Redbox services and the Kiosk Engine;
  - copy the new files in (if KioskShell relaunches the engine meanwhile, it stops it again);
  - set GameEnable<name> in system.config and GameHasContent<name> in the registry for every console, and
    EndGameRentals / EndGames = false in marketing.config (each file is also copied to <file>.before-mod in the
    backup folder);
  - start the services that were running and launch the engine.
If a file or setting can't be changed, it puts the old files and settings back before starting everything again.


Undoing it
----------
Double-click uninstall.cmd. It puts back the original files (from before the first install, even after updates)
and the old system.config, marketing.config and registry values (settings the mod added are removed), then restarts everything the same way. status.cmd shows what is installed.

Backups, registry exports and a log are in %ProgramData%\Redbox\mods\games. After an uninstall that folder is
renamed games.uninstalled-<date>, and kept.


Updating
--------
Run install.cmd from the newer package. The original files stay backed up, so uninstall still restores them.


Command line
------------
  rb-modinstall install   [--force] [--no-restart] [--reds DIR]
  rb-modinstall uninstall [--no-restart] [--reds DIR]
  rb-modinstall status

  --force        install on a different engine version (it may not start)
  --no-restart   leave the services and the engine stopped (reboot afterwards)
  --reds DIR     the REDS folder, if it is not Program Files (x86)\Redbox\REDS or Program Files\Redbox\REDS

Run from a remote session (not the kiosk's own desktop), it starts the services but not the engine: reboot the
kiosk or press Ctrl+Alt+Enter on it.
