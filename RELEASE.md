# [KSP 1.12.5] Emberwake 0.13.0 • Reentry shaped by your craft

The moment that sold me on this was watching a spaceplane pitch into the airflow. Three bright patches moved along the bow, merged into two, then became one. I kept running the preview just to watch that happen.

**Emberwake** adds a moving bow, a glowing skin, sparks and a long plasma wake to the active vessel. A shield-first capsule can shed plasma at its rim. A spaceplane can open a wide envelope as it pitches up. Even a satellite with panels sticking out gets to have its own spectacular last few seconds.

This preview adds **Geometry**. It measures how much of the craft faces the wind and where the hull falls away behind it. The same calculation works across craft without a list of supported parts. You can switch it off in **F7 → Flow** and compare the two responses in place.

**Try it without leaving the runway**

1. Quit KSP and copy the GameData folder from **Emberwake-0.13.0-KSP1125.zip** into the game folder. If updating from 0.12.1, keep PluginData and replace the DLL.
2. Launch a spaceplane, look from the side and press **F7 → Start preview → Nose first**.
3. Select **Flow → 35°**, then **75°**. Turn **Bulb length** up to **4×** and watch where the envelope narrows. Choose **End preview** when you're ready to fly.

There are three main looks, four particle budgets and five slots for your own presets. Settings carry across restarts. The effect is visual only and has no dependencies or telemetry. Stock effects stay active.

**What I'd love help testing** is unusual geometry. I've seen a square glow around a modded cargo bay and an uneven wake on very long rockets. If you see it, try the same camera angle with the doors open and closed, then toggle Geometry. Tell me the part, angle, quality and whether you used preview or live flight. A cropped comparison helps. Please keep full logs, private settings and identifying details out of public reports.

- **Target** · Windows KSP 1.12.5
- **Source** · Emberwake-0.13.0-GitHub.zip, including build scripts and tests
- **License** · MIT
- **Credit** · Inspired by [Firefly](https://github.com/M1rageDev/Firefly) by M1rageDev.
