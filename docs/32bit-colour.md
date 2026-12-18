# 32-bit colour

## What you'll notice

The game runs in the 32-bit colour mode you pick. Without this fix, picking a
32-bit mode failed and the game fell back to 16-bit; `thaum.err` in the game
folder then shows "Cannot set screen mode ... Moving to 16bpp and retrying".

## What changes

A few bytes in `3d_d3d.dll`: in 32-bit modes the game uses a 24-bit depth
buffer instead of asking for a 32-bit one.

Patch: [`patches/32bit-colour.patch.json`](../patches/32bit-colour.patch.json).

## Status

Tested in game on the Steam version: the game runs at 3440x1440 in 32-bit, and
`thaum.err` reports "Screen mode is 3440x1440x32bpp".
