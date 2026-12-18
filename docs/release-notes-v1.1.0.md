Test build. Everything in 1.0.0 test build 1, plus two new fixes. Download the new `TyrsSacrificePatch.exe`, run it, click **Apply selection**. A game patched with 1.0.0 is brought up to date.

## New in 1.1.0

- **Widescreen resolutions in the game's options.** The options list widescreen sizes too, including your monitor's own, not only 4:3 and 5:4.
- **Skip the driver prompt.** The game starts without the "Choose Direct3D Driver" window, using the driver and device it already has. Untick it in the patcher to get the window back.

## Also included

- **Startup crash fix.** On some PCs the game closed a few seconds after starting, depending on the input devices attached.
- **Widescreen culling fix.** Units, effects and scenery no longer disappear while still on screen at widescreen resolutions.
- **Resolution.** Sets the game's resolution from the patcher, your desktop size by default.

## Tested in game for this build

- Windows 11, Steam version, 3440x1440: no driver prompt at start; 3440x1440 listed in the options, picked there, and kept after a restart; units stay visible to the edges of the screen.
- A game patched with 1.0.0 test build 1 upgrades cleanly.

## Please test

- Other monitor sizes (16:9, 16:10, 32:9).
- Game controllers with the startup crash fix.
- The GOG version: the patcher should either patch it or say it does not recognise `3d_d3d.dll`.

## Install

1. Start Sacrifice once and quit.
2. Run `TyrsSacrificePatch.exe` and click **Apply selection**. SmartScreen warns once because the file is not code-signed: **More info**, then **Run anyway**.

If Steam verifies game files, run the patcher again. **Revert to original** undoes everything at any time.

## Checksums (SHA-256)

- `TyrsSacrificePatch.exe`: `fe9bbf6990f3fe5965890f7b8357625e1c4ea5d6c2c0e74e8b9bef610049b8ba`
- `dinput.dll` installed by the patcher: `4b741a4594b476230d7389c95e65a168e89948ee93f906c35b2138b1b0e89022`
- Original `3d_d3d.dll` this patch targets: `223e7d79126c7ec6d7dc11ecad7c3357aefbd151b8e7a34b898e37a848b5dc7e`
- `3d_d3d.dll` with both renderer fixes (the default): `f010f777ddad755561ee6629ff587b9b3e2f887083df85929e0e502e3080658d`
