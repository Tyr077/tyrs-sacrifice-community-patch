Test build. Everything in 1.1.0 test build 1, plus three new fixes. Download the new `TyrsSacrificePatch.exe`, run it, click **Apply selection**. A game patched with an older version is brought up to date.

## New in 1.2.0

- **UI scale.** Next to the resolution in the patcher: 150% or 200% makes the menus, HUD and text bigger, while the 3D world is still drawn at your screen's full resolution. Uses DDrawCompat, which comes with the Steam version.
- **Menus at the game's resolution.** The main menu opens at the resolution you play at instead of 640x480, so loading a game no longer switches the screen.
- **32-bit colour.** 32-bit screen modes work instead of falling back to 16-bit.

## Also included

- **Startup crash fix.** On some PCs the game closed a few seconds after starting, depending on the input devices attached.
- **Widescreen resolutions in the game's options.** The options list widescreen sizes too.
- **Widescreen culling fix.** Units, effects and scenery no longer disappear while still on screen at widescreen resolutions.
- **Skip the driver prompt.** The game starts without the "Choose Direct3D Driver" window.
- **Resolution.** Sets the game's resolution from the patcher, your desktop size by default.

## Tested in game for this build

- Windows 11, Steam version, 3440x1440 screen: the main menu opens at the game's resolution; the game runs in 32-bit; with a 200% UI scale (game at 1720x720) the menus, HUD and text are twice the size and the 3D stays sharp.

## Please test

- 150% UI scale.
- Other monitor sizes (16:9, 16:10, 32:9).
- Game controllers with the startup crash fix.
- The GOG version: the patcher should either patch it or say it does not recognise `3d_d3d.dll`.

## Install

1. Start Sacrifice once and quit.
2. Run `TyrsSacrificePatch.exe`, pick a UI scale if you want one, and click **Apply selection**. SmartScreen warns once because the file is not code-signed: **More info**, then **Run anyway**.

If Steam verifies game files, run the patcher again. **Revert to original** undoes everything at any time.

## Checksums (SHA-256)

- `TyrsSacrificePatch.exe`: `02c38dadd19317b2fc0ccdbef47c4a32b7fa65b6c37230612b2351531c112376`
- `dinput.dll` installed by the patcher: `fa49a966e6e015ed23fd5d15bd8b09ecee762a0dde4b5fef20bda33e07554c73`
- Original `3d_d3d.dll` this patch targets: `223e7d79126c7ec6d7dc11ecad7c3357aefbd151b8e7a34b898e37a848b5dc7e`
- `3d_d3d.dll` with all three renderer fixes (the default): `660407d76ca0da50b9e6e19da8caff908d68602c654642666fb44d3d3cc3dd86`
