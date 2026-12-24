# Emberwake 0.15.0

Emberwake shapes the glow, sparks and plasma trail around your craft as it moves through the atmosphere. It leaves heating, ablation and flight physics alone. No other mods required.

> **Developed on Apple silicon**  
> Test setup · Kerbal Space Program 1.12.5 for Windows running in CrossOver 26.2.0 with D3DMetal and MSync.

## Switching to Emberwake

- **Firefly** · Try Emberwake on its own for reentry. Stock effects stay active. Firefly’s custom planet and part settings won’t carry over.
- **Reentry Particle Effect** or **Reentry Particle Effect Renewed** · Disable the extra trail and sparks when using Emberwake.

## Install

1. Quit KSP. Back up any existing `GameData/Emberwake` folder outside the game.
2. Open [Emberwake-0.15.0-KSP1125.zip](https://github.com/Tatara-Works/Emberwake/releases/download/v0.15.0/Emberwake-0.15.0-KSP1125.zip) and copy its `GameData/Emberwake` folder into your game’s `GameData`. If upgrading, replace only `Plugins/Emberwake.dll` inside Emberwake and keep `PluginData`.
3. Check for one copy of `GameData/Emberwake/Plugins/Emberwake.dll`. Start a flight in external view. The **F7** panel should show **0.15.0**.

## Try it on the runway

1. View a spaceplane from the side. Select **F7 → Start preview → Nose first**.
2. In **Flow**, click **35°**, then **75°**. Watch the wake widen while the aircraft sits still. Click **Level** to reset the angle.
3. Try **Bulb length** at **1×** and **4×**. For a capsule with the shield at the bottom, select **Tail first**.
4. Select **End preview** to return to live flight. **F7** alone hides the panel.

In live flight, choose **Light → Wake starts** to set the speed where the glow begins to build. Start at **680 m/s**. Visibility also depends on the atmosphere. Preview uses simulated heat.

![A synthetic wing pitches into the airflow](media/entry.gif)

*Offline illustration of the 0.13.0 particle model. The live speed control is new in 0.15.0.*

Changes save automatically. Look for **Saved**. Use **My presets** to keep up to five looks. Keep your settings and full game logs private.

## What changed in 0.15.0

**Wake starts** replaces the ascent-only control. The same threshold now applies in a climb, level flight and descent. Set it from **400 to 2,000 m/s** in **10 m/s** steps. Older settings carry over. If you turned off early ascent, the new threshold starts at **1,050 m/s**.

Coming from **0.13.0**? The F7 panel now groups controls into seven pages. Emberwake also signals live plasma to compatible versions of EmberLaunch and EmberBoom. Both integrations are optional.

[Guide](GUIDE.md) · [Changelog](CHANGELOG.md) · [MIT license](LICENSE.txt) · Inspired by [Firefly](https://github.com/M1rageDev/Firefly) by M1rageDev.

## Why the first glow matters

On a long, shallow approach, the first light along the edge of a wing is easy to miss. I wanted to be able to move that moment earlier or later in the flight and keep the shape of the wake I’d already tuned.
