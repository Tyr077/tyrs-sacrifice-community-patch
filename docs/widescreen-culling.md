# Widescreen culling fix

## What you'll notice

At widescreen resolutions, units, effects and scenery stay visible until they
leave the screen. Without the fix they disappeared while still on screen.

## What changes

A few bytes in `3d_d3d.dll`, the game's renderer. The original file is kept as
`3d_d3d.dll.orig`.

Patch: [`patches/widescreen-culling.patch.json`](../patches/widescreen-culling.patch.json).

## Status

Tested in game at 3440x1440 with the Steam version.
