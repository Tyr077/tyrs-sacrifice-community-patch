Test build. First release: fixes for running Sacrifice on a modern PC. Download `TyrsSacrificePatch.exe`, start Sacrifice once and quit, then run the patcher and click **Apply selection**.

## Fixes

- **Startup crash fix.** On some PCs the game closed a few seconds after starting, depending on the input devices attached. Adds a `dinput.dll` to the game folder.
- **Widescreen culling fix.** At widescreen resolutions, units, effects and scenery no longer disappear while still on screen.
- **Resolution.** Sets the game to any resolution, your desktop size by default. Changing the resolution in the game's options replaces it; run the patcher again to set it back.

## Tested in game for this build

- Windows 11, Steam version, 3440x1440: the game starts and plays with a SteelSeries Apex 5 keyboard attached, and units and scenery stay visible to the edges of the screen.

## Please test

- Other monitor sizes (16:9, 16:10, 32:9).
- Game controllers with the startup crash fix.
- The GOG version: the patcher should either patch it or say it does not recognise `3d_d3d.dll`.

## Install

1. Start Sacrifice once and quit.
2. Run `TyrsSacrificePatch.exe` and click **Apply selection**. SmartScreen warns once because the file is not code-signed: **More info**, then **Run anyway**.

If Steam verifies game files, run the patcher again. **Revert to original** undoes everything at any time.

## Checksums (SHA-256)

- `TyrsSacrificePatch.exe`: `1c74a529d6f3174ec51ba07ef4388d9c19649c24c4274d061d67166d44ca6597`
- Original `3d_d3d.dll` this patch targets: `223e7d79126c7ec6d7dc11ecad7c3357aefbd151b8e7a34b898e37a848b5dc7e`
- `3d_d3d.dll` with the widescreen culling fix: `fe39a954c4c83940f63c78ecacc26d2f197a49e117ef0ab9d795ae9b8f00846b`
- `dinput.dll` installed by the patcher: `02765cc22455742c369761ee8dbb5c31079479804b2cddecccf5491a36d12e17`
