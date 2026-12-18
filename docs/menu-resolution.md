# Menus at the game's resolution

## What you'll notice

The main menu opens at the resolution you play at, instead of 640x480 with
black bars at the sides. Loading a game no longer has to switch the screen to a
different resolution.

## What changes

The patcher's `dinput.dll` has the front end ask for your saved resolution
instead of 640x480, while the game runs. The game files on disk are not
changed. If the game has no saved resolution yet, the menu uses 640x480 as
before.

The menu's buttons and text keep their pixel size, so at a high resolution they
are small in the middle of the screen. The UI scale in the patcher makes them
bigger ([Resolution and UI scale](resolution.md)).

## Status

Tested in game on the Steam version at 3440x1440 and at 1720x720 with a 200% UI
scale.
