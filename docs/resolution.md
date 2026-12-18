# Resolution and UI scale

## What you'll notice

The game runs at the resolution you pick in the patcher, your desktop size by
default. With "Widescreen resolutions in the game's options" installed you can
also pick it in the game.

**UI scale** makes the menus, HUD and text bigger: 150% or 200%. The 3D world
is still drawn at your screen's full resolution, so it stays sharp.

## What changes

The patcher writes the width and height into the game's saved settings. The
game has to have been started once, so that those settings exist.

With a UI scale above 100%, the game runs at your screen size divided by the
scale (for example 1720x720 for 3440x1440 at 200%), and the patcher adds a few
marked lines to `DDrawCompat.ini` in the game folder: that resolution, and
`ResolutionScale = display(1)`. DDrawCompat, which comes with the Steam version,
then stretches the picture to your screen and draws the 3D at full resolution.
The original file is kept as `DDrawCompat.ini.orig`. UI scale needs DDrawCompat,
so it is greyed out without it.

**Revert to original** puts back the resolution the game had before the patcher
first changed it, and removes the lines from `DDrawCompat.ini`.

## Good to know

- Changing the resolution in the game's options replaces the one set here.
- At 150%, 2D graphics are stretched by a factor that is not a whole number and
  look a little softer than at 200%.

## Status

Tested in game at 3440x1440, and at 1720x720 with a 200% UI scale, with the
Steam version. 150% has not been tested in game.
