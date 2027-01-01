# Emberwake guide

**Atmospheric entry visuals for Kerbal Space Program 1.12.5** · 0.16.0 · MIT code · separate badge terms

A thin luminous bow hugs the leading edge. A flared envelope can form around a pitched wing or open from the rim of a blunt face, then narrow into a long streak. Moving control surfaces can reshape the flow. The effect follows the active vessel in external flight view.

Emberwake uses stock Unity particle materials and generates its own soft texture. It stores preferences locally and leaves your vessels and game saves untouched. The effect is visual only. Heating, ablation, forces and flight controls stay unchanged. No other mods are required.

## Realism

Choose **F7 → Realism** to enable the research-informed preset. The shield and exposed skin respond to the temperatures reported per part. Hot skin can remain visible during atmospheric deceleration after the gas dims. The wake follows the flow around a shield-first capsule or winged vehicle. A short arc, less diffuse fill and narrow fading strands make it easier to see the craft. A dark pod can be normal if its shield is the only hot part.

The display uses a bounded temperature response, approximations of flow geometry, and a small set of precomputed trends. It never runs a fluid or chemistry solver in flight. Game colour depends on the material, camera angle, particle overlap and other graphics mods. The preset does not predict real-world radiance or survival.

In preview, **Gas** changes the atmospheric effect. **Layers → Test skin** changes the simulated skin temperature independently. Use **Tail first** for a shield at the base. Use **Nose first → Fine tune → Flow** to adjust pitch and test sideslip up to 5° either way. Ending preview restores live flight inputs. The controls never turn the craft.

Stock reentry effects stay on. Try one additional visual mod at a time to diagnose duplicate trails, sparks or glow. Keep your preferred heat shield and physics mods.

## Trail coordination

Emberwake signals a live plasma trail on the active vessel to compatible versions of EmberLaunch and EmberBoom. A preview, sparks or bow glow alone do not send the signal. When the trail ends, emission can resume. This optional link works in memory and requires no extra installation. Other mods and stock effects are unchanged.

## When the wake starts

In live flight, use **F7 → Wake starts**. The default is **680 m/s**. The slider ranges from **400 to 2,000 m/s** in steps of **10 m/s**. It applies throughout the flight. The visual target rises smoothly above the threshold and reaches the full ramp at 1.24 times that speed. Density and Mach affect the result. With no air there is no live glow. Preview uses simulated heat.

The threshold is shared across looks. When loading preferences without a WakeStart value, Emberwake uses the previous ascent speed if present. A disabled early ascent setting maps to 1,050 m/s.

## Install or update

1. Quit KSP. For an upgrade, back up your existing Emberwake folder outside GameData.
2. For an upgrade, replace only the installed DLL inside `GameData/Emberwake/Plugins` and update the documentation separately. Keep `PluginData` in place. For a new install copy the included Emberwake folder directly into GameData.
3. Check for exactly one copy of `GameData/Emberwake/Plugins/Emberwake.dll`. Launch KSP, enter flight and press **F7**. The panel should read **0.16.0**.

To uninstall, quit KSP and remove only GameData/Emberwake. Restore your backup to roll back. This preview targets Windows KSP 1.12.5. Other platform and graphics combinations need testing.

## Panel layout

**F7** opens the flight panel. In **Quick view**, adjust intensity, plasma, trail length, wake start speed and particle budget. **Wing geometry** jumps to Skin and **Bow optics** jumps to Bow. **Layers** opens the separate brightness controls. **Fine tune** opens the detailed pages used throughout this guide. **My presets** holds five named looks.

### B9 Procedural Wings

Start a nose-first preview and select **Wing geometry**. Keep **Glow** on and set **Wings / Auto**. Check the wing roots and tips from above and below. On supported B9 wings, Emberwake uses the visible wing mesh to place the glow more closely along the leading edge. Unsupported geometry can still use the regular outline estimate. If a panel looks wrong, compare Auto with Wings off at the same angle. Please include the wing type and a cropped comparison in any report.

### Experimental bow refraction

From the side, look at the edge of the luminous bow against a detailed background. The effect may be faint or missing on some graphics setups. If terrain appears through clouds near the horizon or the effect impacts frame rate, open **Bow optics** in Quick view and set **Refraction** to **Off**. This keeps plasma, sparks and glow available.

## First flight

1. In external flight view press **F7 → Start preview → Nose first**. Try this on the runway or in vacuum. Preview runs until you end it, disable the effect, leave external view or change or unload the active craft. F7 hides the panel and leaves an End preview button.
2. View the craft from the side. Try **Fine tune → Flow → 35°**, then **75°** and **Level**. The test rotates simulated wind and leaves the controls alone. Compare the presets while holding the same pose.
3. In **Bow**, try **Stand-off** at 0.6× and 1.7×. Change **Curvature** to see the cap round over. Raise **Drift** for moving patches of light. Switch off Bow glow to see the underlying skin.
4. Choose **End preview** to return to live entry.

## Automatic geometry

**F7 → Fine tune → Flow → Geometry** is on by default. The adjacent numbers show the projected area in square metres and the strength of the wake correction. A reading of 0% uses the original incidence response. Extra tip suppression is measured separately so a long round body can turn sideways without regaining a spike. Switch Geometry off for the 0.12.1 calculation at the same settings. Allow the normal geometry and pressure transitions to settle. The switch saves with your settings and named looks. Built-in presets leave it alone. In preview, use Test correction on Move, Fill, Skin or Tail.

The existing windward grid measures each occupied ray once. The front depth distribution estimates how quickly the face widens. The rear depth distribution estimates where the surface recedes. Projected area gives an equivalent diameter. The correction fades on swept or very thin silhouettes and when very few cells are available. Realism also checks for a crewed pod with an ablator and a compatible shape before it applies the capsule treatment.

- Broad faces can sustain a curved, detached bow at zero incidence. As the surface narrows behind the exposed rim, the plasma can lift away before reaching the back of the vessel.
- Long cylindrical shapes receive less side glow and less artificial Extra tip extension. Visible model overhangs still contribute. An inaccurate collider or an estimated box can still give the wrong outline.
- Trail remains a multiplier. With geometry correction it uses a blend of the previous hull scale and a scale based on diameter, bluntness and shoulder separation. Live flight also uses a bounded response to surface speed and density for brightness and streak persistence. Preview uses neutral atmospheric factors, even in vacuum. These are visual approximations.
- Use **Log snapshot** to compare area, weight, tip suppression, bluntness, separation, estimated bounds, query limit and trail target. A value of 1 for weight represents the full correction. Use the same heat, camera and orientation when comparing.

Upgrading from 0.12.1 preserves existing preferences. Earlier settings files have no Geometry key and start with the switch on. Older named looks keep the current switch until you save the slot again.

## Settings and custom looks

F7 saves changes automatically after 0.8 seconds without an edit. Closing the panel, leaving flight or quitting also flushes pending changes. Look for **Saved** at the bottom of the panel. The visual controls, layer toggles, quality, shader, wing mode, simulated heat, enabled state, tab and window position are shared across flights and game saves in this installation. Each new flight starts with preview off and direction on Auto. Test pitch and steering pulses are temporary. Version 0.12.0 kept settings in memory only, so the first start uses Vivid.

Open **My presets** to save a copy in one of five slots. Choose **Save**, enter a short name and confirm. The name editor temporarily locks ship controls. Save, cancel or press F7 to exit the editor. **Load** recalls the look and keeps your current preview direction, enabled state and window layout. Loading a preset also makes that look the current autosaved configuration. Reset layers leaves named slots intact.

Preferences live in `GameData/Emberwake/PluginData`. The current public file is `settings.ini`. A previous copy rotates to `settings.ini.bak` on save. **Save failed** means a write did not finish. Check that the directory is writable and retry **My presets → Save now**. If neither available public file can be read, controls remain usable for that session in **Read only** mode. For a full reset quit KSP first and move the entire PluginData directory outside the game. Keep preset files private when sharing reports.

The 0.15.3 format recorded your controls and five slots without a base preset name. Those profiles appear as **Custom** and run with the original artistic controls. The three new layer multipliers start at 1× for those profiles. The first save of an upgraded legacy profile keeps `settings.pre-0.16.ini` as a separate snapshot if absent. With KSP closed, you can copy that snapshot over `settings.ini` to recover the previous tuning. Preserve a separate backup of your current files first. If you have only private test settings, see [the import order and rollback steps](README.md#your-settings).

## Bulb length

In **F7 → Fine tune → Flow**, turn **Bulb length** from 1× to 6× to extend the broad luminous envelope and its fill before it narrows into the distant streak. The leading shoulder stays put. A metre readout shows the target before fading. The total trail bounds the extension, so increase **Light → Trail** if the bulb stops growing. The effect is clearest in side view at high incidence with Plasma on.

Compare **1×** (the original shape) and **4×** at 75° using Vivid. Flight and Vivid start at 1.35×, Extreme at 2× and the two legacy presets at 1×. **Flow → Stretch** controls the pitch response, while **Tail → Taper** shapes the narrowing section.

## Presets

| Preset | Quality | Trail | Appearance |
| --- | --- | --- | --- |
| Flight | Ultra | 90× | Softer light, fewer sparks and a tighter bow |
| Vivid · default | Max | 180× | Warm rim, violet wake and a long taper |
| Realism | Ultra | 9× | Separate thermal glow, restrained arc and shorter atmospheric wake |
| Extreme | Max | 360× | Larger cap, brighter moving highlights and a broader skirt |

These four presets start at 84% simulated heat or gas in preview. Live flight uses vessel telemetry. Selecting a built-in preset changes the active visual controls and the particle budget. **Reset layers** restores Vivid and Auto. **Ultra 12×** and **Max 90×** are additional artist looks in the top row. Use the separate **Particle budget** buttons to adjust quality while keeping Realism active.

## Bow

The cap follows the estimated leading edge. Its size responds to craft dimensions and flow. These controls change the visual effect only. The front offset readout shows the simulated distance from the sampled tip in metres.

| Control | What changes |
| --- | --- |
| Stand-off | Multiplies the estimated gap from 0.15× to 3×. |
| Curvature | Shapes the arc between the tip and shoulders. At zero it approaches a straight interpolation. |
| Thickness | Changes the size of individual glow particles while preserving overlap. |
| Bow glow | Adjusts brightness. Set to zero to disable the cap. The Flow panel shares this setting. |
| Flare | Spreads the cap outward at the shoulders. |
| Drift | Adds smooth local brightness changes across the cap. Zero retains the underlying light changes caused by steering and geometry. |

## Tuning

| Panel | Controls |
| --- | --- |
| Light | Intensity sets the brightness of the nearby glow, wake and sparks. Near length adjusts wake and spark travel. Plasma adjusts the streaks and skirt. Trail spans 0.5–360 times the current scale. The buttons below the quality row step by one or jump to 36×, 180× and 360×. |
| Move | Spark speed and Tail speed adjust animation. Bloom changes the expansion behind the craft. Breakup adds moving gaps. |
| Fill | Fill toggles translucent emission between strands. Density controls brightness, Width adjusts lateral spread and Blue mix shifts the tint from warm through rose to blue. |
| Skin | Hull wrap, Nose wrap and Extra tip adjust coverage. Transition blends changes in sampled geometry. Wings Auto looks for procedural wing names. Wide includes more lifting surfaces. Wing rim needs Glow, Hull wrap and a readable wing outline. |
| Flow | Skirt controls flow deflection. Bulb length stretches the envelope from 1× to 6×. Stretch elongates the flare at steep angles. Bow glow controls the leading cap. Test pitch works in Nose first preview from −85° to 85°. |
| Bow | Adjusts the luminous front and experimental refraction. Set Refraction to Off to diagnose terrain showing through clouds. |
| Layers | Adjusts skirt, interior and near wake. In Realism preview, Test skin sets simulated skin temperature from 600 to 2,800 K. |
| Tail | Controls the final taper, interior volume, distant streak and spark population. The readout shows active spark seeds and the current trail target. |

| Tail control | Range | Effect at fixed heat |
| --- | --- | --- |
| Taper | 0–2 | Extends the narrowing part after the widest point at steep angles. Zero restores the previous closing distance. |
| Volume | 0.5–1.65 | Changes the size and spread of the translucent fill. Requires Fill and Plasma. |
| Streak width | 0.5–3 | Widens or narrows the distant core and halo. |
| Far glow | 0–4 | Changes distant emission. Zero switches off the distant core and halo. |
| Spark count | 0–2× | Multiplies the tier's spark seeds. At full heat, Max ranges from zero to 296 sparks. Each spark uses up to six particles. |
| Spark reach | 0.25–2.5× | Changes fragment travel distance independently of the short wake. |

Glow controls the skin and bow. Plasma controls the skirt, streaks and fill. Wake and Sparks switch independently. Skin gap sets the requested clearance from the sampled hull. Hot spots adjust the moving bright flecks. Test correction sends a brief steering pulse through the preview.

## Limits and performance

- **Light, High, Ultra and Max** cap particles at 3,200, 6,400, 12,000 and 18,000. All layers share that budget. Lower tiers use broader samples to keep long streaks connected. Reduce the tier, trail length or spark count if frames slow down.
- The distant layer starts above 12×. Peak targets are capped at 210 m at 12×, 720 m at 36×, 1.8 km at 90×, 3.6 km at 180× and 7.2 km at 360×. Short vessels and lower heat yield shorter trails. Emission fades before the target. Camera distance, clipping, shader and background affect what you see. The tail follows the current flow with delayed steering. It leaves no persistent world trail.
- Contour samples up to 512 eligible parts and 8,192 collider queries per scan. All modes use the same 37 × 37 contour grid. When collider samples are unavailable, the grid uses estimated part bounds. Optional procedural wing sampling covers up to 24 candidates and can miss unreadable geometry. Switching Wings off skips this pass. Complex craft can have gaps or overlapping glow.
- Live entry uses surface velocity, density and Mach. The skirt responds to apparent incidence, exposure, projected geometry and dynamic pressure. Preview substitutes simulated heat for pressure. Auto preview follows velocity above 25 m/s and returns to the nose axis below 12 m/s. Tail first helps preview a heat shield. Tints and flow are artistic approximations. No fluid or emission spectrum simulation runs in flight.
- Stock effects remain active. Other entry mods may overlap. Try one at a time. For missing or unexpected colours, cycle the Shader button. Shader availability depends on the installation.

## Reporting problems

Include the game and mod versions, quality tier, preview or live mode, angle and a short reproduction. **Log snapshot** writes local diagnostics to KSP.log. Review any excerpt before sharing. Remove personal paths, account names and unrelated lines. A full log, save or GameData upload is unnecessary.

## Building from source

Install Mono with mcs. Set MANAGED to the absolute path of the game's KSP_x64_Data/Managed directory or a compatible KSP 1.12.5 reference set. Run these commands in the source root.

```sh
sh test.sh
sh build.sh
```

The core numerical and file checks require only Mono. Use `sh check.sh` to include camera, upgrade, thermal, capsule and observer checks. When MANAGED is set the full check also builds the plugin and uses monodis to inspect it. The test script saves and reloads temporary preferences in separate processes. The build writes GameData/Emberwake/Plugins/Emberwake.dll. Keep reference libraries outside the repository. To review a visual change, compare the same pitch, heat and shader at the same camera distance. The build embeds the included Mission.png badge.

## Credits

Inspired by [Firefly](https://github.com/M1rageDev/Firefly) by M1rageDev. Emberwake ships its own implementation. No Firefly assets, plugins or game libraries are bundled. See LICENSE.txt for the MIT code license and separate mission badge terms.
