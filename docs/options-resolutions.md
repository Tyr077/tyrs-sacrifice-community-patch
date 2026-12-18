# Widescreen resolutions in the game's options

## What you'll notice

The game's options list widescreen resolutions as well, including your
monitor's own. Without this, the list only has 4:3 and 5:4 sizes.

## What changes

The patcher's `dinput.dll` removes the game's aspect-ratio limit on that list
while the game runs. The game files on disk are not changed. The DLL only does
this when the game's code matches the version it was made for.

## Status

Tested in game on the Steam version: 3440x1440 was listed, picking it worked,
and it was kept after a restart.
