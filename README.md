# Emberwake 0.15.3 — Leading Edge

Reentry plasma, sparks and a glowing wake follow the shape of your craft. Pitch a spaceplane into the airflow or turn a capsule shield first to see the wake change. The mod is visual only. KSP handles heating, ablation and flight physics.

**Kerbal Space Program 1.12.5** · **F7** in external flight view · No other mods required

[SpaceDock](https://spacedock.info/mod/5027/Emberwake) · [GitHub releases](https://github.com/Tatara-Works/Emberwake/releases) · [Flight guide](GUIDE.md) · [Changelog](CHANGELOG.md)

## What's new

- B9 Procedural Wings get a closer match between the glow and the visible leading edge when Emberwake can read the wing geometry. Unsupported panels keep the existing fallback.
- The new Quick view brings intensity, plasma, trail length, wake start speed and particle budget together. Fine tune and My presets remain available.
- Experimental bow refraction bends the background along the luminous front. Visibility depends on the camera and graphics setup. If it is missing or you see terrain through clouds, set **F7 → Bow optics → Refraction** to **Off**. Glow, sparks and plasma remain available.

## Install and update

1. Quit KSP. Back up any existing Emberwake folder outside the game.
2. Use the **KSP1125** player ZIP. Copy its `GameData/Emberwake` folder inside your game's `GameData`. If upgrading, replace the DLL and bundled documentation inside the existing folder. Keep your `PluginData` folder for settings and presets.
3. Check for a single copy of `GameData/Emberwake/Plugins/Emberwake.dll`. In flight, press **F7** and look for **0.15.3**.

Stock effects stay active. If another mod adds reentry visuals, try one at a time to avoid duplicate layers.

## First flight

1. View a spaceplane from the side and press **F7 → Start preview → Nose first**. For a capsule with the heat shield at the base, select **Tail first**.
2. Choose **Wing geometry** in Quick view. Try **Wings / Auto** with **Glow** enabled. Inspect the roots and tips as you move the control surfaces.
3. Choose **Flow** in Fine tune, compare **35°** with **75°**, then select **Level**. Choose **End preview** to return to live flight.

Settings save locally. Use **Save now** to write them immediately. Preview uses simulated heat. Closing the panel alone leaves preview active.

## Flight reports

Developed on Apple Silicon using the Windows version of KSP through CrossOver. Reports from Windows, Linux and lower-spec systems are welcome. Include your operating system, GPU, graphics mods, craft, view and whether you used preview or live flight. Please remove personal paths from any shared log excerpts.

## Build

The source archive includes the build scripts and offline tests. See [Building from source](GUIDE.md#building-from-source). The game assemblies are required locally and are not redistributed.

Inspired by [Firefly](https://github.com/M1rageDev/Firefly) by M1rageDev. [MIT code and separate mission artwork terms](LICENSE.txt). Developed by [Tatara Works](https://tataraworks.com/).
