# Skip the driver prompt

## What you'll notice

The game starts without the "Choose Direct3D Driver" window, using the driver
and device it already has (the one picked last time, or its default).

## What changes

A few bytes in `3d_d3d.dll`. To pick a different driver or device, untick this
in the patcher and click **Apply selection**; the window then comes back.

Patch: [`patches/skip-driver-prompt.patch.json`](../patches/skip-driver-prompt.patch.json).

## Status

Tested in game on the Steam version.
