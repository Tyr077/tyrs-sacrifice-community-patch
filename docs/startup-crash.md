# Startup crash fix

## What you'll notice

The game starts and plays instead of closing a few seconds after launch.

## What changes

The patcher puts a `dinput.dll` in the game folder. Sacrifice uses DirectInput 7
to read the mouse and keyboard. This DLL passes everything on to Windows' own
DirectInput, except the list of input devices, which it gets from DirectInput 8
and limits to mice, keyboards and game controllers.

The source is in [`dinput-proxy/`](../dinput-proxy).

If the game folder already has a `dinput.dll` from somewhere else, the patcher
leaves it alone and skips this fix.

## Status

Tested in game on Windows 11 with the Steam version, on a PC where the game
crashed at every start with a SteelSeries Apex 5 keyboard attached. With the
fix, the game starts and plays. Game controllers have not been tested.
