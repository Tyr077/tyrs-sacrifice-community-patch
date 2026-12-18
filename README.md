# Tyr's Sacrifice Community Patch

Fixes for Sacrifice (2000) on modern PCs, delivered as a
small patcher that edits your own copy of the game.

This project does not contain or distribute the game. The patcher only changes
the copy you already own, keeps a backup, and can put everything back.

Made for the Steam version. The patcher checks the game files first and refuses
to change a version it does not recognise.

## Download

`TyrsSacrificePatch.exe` on the
[Releases page](https://github.com/Tyr077/tyrs-sacrifice-community-patch/releases).
There is nothing to build. Test builds are pre-releases tagged `-testN`; the
stable release is marked *Latest*.

## Install

1. Start Sacrifice once and quit, so the game saves its settings.
2. Download `TyrsSacrificePatch.exe` and run it. It finds the game in your Steam
   library, shows what is installed, and has an **Apply selection** button.

Windows SmartScreen warns the first time because the file is not code-signed.
Click **More info**, then **Run anyway**. Each release lists the SHA256 of the
download so you can check it.

**Revert to original** puts the game back the way it was at any time. If Steam
ever runs "Verify integrity of game files", run the patcher again and click
**Apply selection**.

## Fixes

- **Startup crash fix.** On some PCs the game crashed a few seconds after
  starting, depending on the input devices attached. Uses a `dinput.dll` in
  the game folder. [Details](docs/startup-crash.md)
- **Widescreen culling fix.** At widescreen resolutions, units, effects and
  scenery disappeared while still on screen. They now stay visible.
  [Details](docs/widescreen-culling.md)
- **Widescreen resolutions in the game's options.** The options list
  widescreen sizes too, including your monitor's own.
  [Details](docs/options-resolutions.md)
- **Menus at the game's resolution.** The main menu opens at the resolution
  you play at, so loading a game no longer switches the screen.
  [Details](docs/menu-resolution.md)
- **32-bit colour.** 32-bit screen modes work instead of falling back to
  16-bit. [Details](docs/32bit-colour.md)
- **Skip the driver prompt.** The game starts without asking for a Direct3D
  driver each time. [Details](docs/skip-driver-prompt.md)
- **Resolution and UI scale.** Sets the game's resolution from the patcher,
  your desktop size by default, with an optional 150% or 200% UI scale for
  bigger menus, HUD and text. [Details](docs/resolution.md)

## Build from source

Needs Visual Studio 2022 Build Tools (C++ workload) and the .NET SDK.

1. `dinput-proxy\build.bat`
2. `dotnet build -c Release` in `patcher\`

## Licence

MIT. See [LICENSE](LICENSE).
