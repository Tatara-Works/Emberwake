# Emberwake

**Reentry visuals for Kerbal Space Program 1.12.5** · v0.13.0 preview · MIT

Watch a thin line of light move along the nose of a spaceplane. Pitch up and the brightest patches slide across the bow, the wake opens around the wings, and the whole envelope draws down into a violet streak. Turn a capsule shield-first and the plasma peels away at the rim.

![A synthetic delta wing pitches up and back, widening the glowing envelope behind it](media/entry.gif)

*Offline render of the 0.13.0 particle model on a synthetic wing. In-game brightness and clipping depend on your camera and shader.*

Emberwake follows the active vessel in external flight view. It samples the shape facing the airflow, so a new craft needs no profile or part configuration. It changes visuals only. Stock heating, ablation and flight physics stay intact. **No dependencies.**

## Install

1. Quit KSP. Download **Emberwake-0.13.0-KSP1125.zip** from Releases. The source archive requires a build.
2. Copy the enclosed `GameData/Emberwake` into your game's `GameData`. Upgrading from 0.12.1? Back up the folder outside the game and replace just the DLL to keep your presets.
3. Check that you have one copy of `GameData/Emberwake/Plugins/Emberwake.dll`. Start a flight and press **F7**. Look for **0.13.0**.

Targets the Windows build of KSP 1.12.5. Other builds and graphics backends need testing. To uninstall, quit the game and remove only `GameData/Emberwake`. Back up your looks first.

## See it on the runway

1. Place a spaceplane on the runway. In external view, turn the camera side-on and choose **F7 → Start preview → Nose first**.
2. Open **Flow**. Switch from **35°** to **75°**, then **Level**. The simulated wind moves while your craft stays put. Try **Tail first** on a capsule with the shield at the bottom.
3. At 75°, compare **Bulb length** at **1×** and **4×**. For a quieter look, try **Flight**. For the longest streak, try **Extreme**.
4. Choose **End preview** for live flight. F7 hides the panel. Preview has no countdown.

## Why shape matters in 0.13.0

A long rocket and a short capsule can present the same area to the wind. The first stays wide behind the nose. The second narrows almost immediately behind the rim. Emberwake now measures both the area and how quickly the sampled surfaces widen and recede. That changes the gap ahead of the craft, where the plasma lifts away, and the length of the streak. The correction fades on thin or swept shapes.

![Two synthetic hulls at zero incidence with Geometry off on the left and on on the right](media/geometry.png)

*Offline comparison at 84% preview heat. Each row keeps its own hull and camera fixed.*

Use **F7 → Flow → Geometry** to compare the previous response with the new one. The percentage shows how strongly the correction applies. A reading of **0%** can be exactly right for a swept wing.

## Make it yours

| Start with | Look | Particle ceiling | Trail setting |
| --- | --- | ---: | ---: |
| Flight | Tight bow, soft light, fewer sparks | 12,000 | 90× |
| Vivid · default | Bright rim and a long violet taper | 18,000 | 180× |
| Extreme | Broad skirt and extended streak | 18,000 | 360× |

**Bow → Drift** controls the moving highlights. **Flow → Bulb length** extends the broad envelope up to 6×. Increase **Light → Trail** if the taper runs out of room. For slower machines, try **High** or **Light** before shortening the streak.

Changes save automatically. **My presets** holds five named looks. Check for **Saved** before leaving. All saves in this installation share those preferences. Preview starts off on each flight.

## Troubleshooting and feedback

- **No glow?** Test in external preview first. Check that Emberwake is enabled and cycle **Shader**. Live entry needs sufficient speed and atmospheric density.
- **A squared-off nose or a long, uneven wake?** Open bay doors, unusual colliders and estimated bounds can produce a boxy silhouette. Compare the same view with Geometry off and on. Open and close the bay without moving the camera.
- **Too bright or too slow?** Stock effects stay active. Try one entry mod at a time, then lower the quality tier. A long trail can disappear at the camera clipping distance.

Include versions, quality, live or preview, orientation and a short reproduction when filing an issue. **Log snapshot** writes to the local game log. Share only reviewed Emberwake lines. Remove paths, account names and unrelated data. Preset names can appear in `PluginData/settings.ini` and its backup. Keep both private. Emberwake sends no telemetry and makes no update requests.

See the [full guide](GUIDE.md) for layer controls, limits, settings recovery and source builds. The [changelog](CHANGELOG.md) includes a flight checklist.

## Build and credits

With Mono and mcs installed, run `./test.sh`. Set `MANAGED` to the absolute path of your local KSP 1.12.5 `KSP_x64_Data/Managed` folder, then run `./build.sh`. Keep game libraries outside the repository.

Inspired by [Firefly](https://github.com/M1rageDev/Firefly) by M1rageDev. Emberwake supplies its own implementation and procedural texture. No game libraries or third-party plugins are included. [MIT license](LICENSE.txt).
