# Emberwake 0.16.0 — Realism

**Tatara Works · KSP 1.12.5 · F7 in external flight view**

Realism gives a hot shield a light of its own. As a capsule slows, the shield can stay luminous while the gas behind it fades. On a spaceplane, the wake responds to wing shape and angle to the airflow. KSP still controls all heat, ablation, damage and flight physics. The preset is an artistic interpretation informed by research and game telemetry. Its brightness and colours have no absolute calibration.

[SpaceDock](https://spacedock.info/mod/5027/Emberwake) · [GitHub releases](https://github.com/Tatara-Works/Emberwake/releases) · [Flight guide](GUIDE.md) · [Changelog](CHANGELOG.md)

## Try Realism

In external flight view, open **F7 → Realism**. Watch the rim of a shield-first capsule as it slows. The glow follows part skin temperature while the atmospheric wake has its own response. The strongest patch of light can sit behind the shield when several strands overlap in the camera view. Flight, Vivid and Extreme are still available.

On the runway, try **Start preview → Nose first** on a spaceplane. Change pitch under **Fine tune → Flow** and use **Layers → Test skin** to vary surface temperature independently from the gas. Select **End preview** to resume live flight.

## Install or update

1. Quit KSP. Back up your existing `GameData/Emberwake` folder outside the game.
2. On an upgrade, copy just `GameData/Emberwake/Plugins/Emberwake.dll` over the installed DLL. Keep the existing `PluginData` directory. On macOS, replacing the entire folder in Finder can remove it. Copy the new documents separately if wanted. For a clean install, put the included Emberwake folder inside GameData.
3. Check that there is only one Emberwake DLL anywhere in GameData. No recorder or other plugin is required. Enter flight, switch to external view and press **F7**. Look for **0.16.0**.
4. Check your current look and **My presets** before selecting another preset. Stored 0.15.3 settings appear as **Custom**. New installs start on **Vivid**. Selecting any built-in look replaces the active tuning and autosaves it. Save it in an empty slot if you want to switch back quickly.

## Feedback on this preview

A short side view followed by a slow camera sweep through tail-on helps us check for abrupt brightness changes. For B9 Procedural Wings, check the leading edge, tips and control surfaces from above and below. If a wing becomes rectangular, include its part name, preset and **Particle budget**. Under **Wing geometry**, try **Wings / Auto** with Glow enabled. The **Ultra 12×** button selects a different look. To stay on Realism, use the separate **Particle budget** control.

Performance and graphics compatibility vary by installation. If you see terrain through clouds near the horizon, try **F7 → Bow optics → Refraction → Off**. The other effects stay active. Windows and Linux reports are especially welcome. Remove personal paths from any shared logs.

## Your settings

The mod reads the public `PluginData/settings.ini` and tries `settings.ini.bak` if necessary. If neither exists, it can import the private test settings from `study09d.ini` or its backup. Public slots always take priority. The study files are never written. **Read only** means the public file and its available backup could not be loaded. Repair or move those files outside the game with KSP closed.

On the first save of a legacy public profile, Emberwake preserves the valid original as `PluginData/settings.pre-0.16.ini` if that file is absent. This snapshot stays in place after subsequent saves. Keep the separate folder backup too. For a full rollback, quit KSP and restore the old folder from outside the game. Never keep a second DLL inside GameData.

See [the flight guide](GUIDE.md) and [changes](CHANGELOG.md). [MIT code and separate badge terms](LICENSE.txt). Developed with AI assistance by [Tatara Works](https://tataraworks.com/) on Apple Silicon using KSP for Windows through CrossOver. Inspiration from M1rageDev’s [Firefly](https://github.com/M1rageDev/Firefly).
