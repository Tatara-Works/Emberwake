# Emberwake changelog

## 0.16.0 — Realism

- Choose Realism in F7 for temperature-responsive surface glow, a softer luminous arc and a shorter, fading atmospheric wake. The effect is visual only.
- Realism uses the projected wing axis to balance the wake while keeping the response to sideslip. Procedural wings get a second sampling pass when a thin section is missed.
- Use Layers to tune skirt, interior and near wake brightness. Preview skin temperature independently of the gas. Nose-first preview adds a sideslip control.
- Existing public settings and five named looks carry over. The first save of a 0.15.3 profile preserves a separate snapshot. Older looks retain their numbers and display as Custom. Clean installs start on Vivid.
- The optional Tatara Flight Recorder can request diagnostic data. No recorder is included or required.

**Still under test** · Tail-on camera transitions, procedural wing coverage and performance on different graphics setups. Bow refraction can show terrain through clouds at the horizon. Try setting Refraction to Off. Brightness and colour are visual approximations.

## Emberwake 0.15.3 — Leading Edge

- Improved how the reentry glow follows B9 Procedural Wings. On supported wings, the glow now tracks the visible leading edge more closely as the wing geometry changes.
- Redesigned the F7 panel with the Emberwake mission badge. Quick view puts intensity, plasma, trail length, wake start speed and particle budget together. Fine tune and My presets are still available.
- Added experimental bow refraction. From a side view, look for the background bending along the glowing bow.

**Known limitation** — Refraction may be faint or missing on some graphics setups. A strip of terrain can also appear through clouds near the horizon. Set F7 → Bow optics → Refraction to Off to keep the plasma, glow and sparks without distortion.

**Upgrading** — Quit KSP, replace the DLL and bundled documentation, and keep your PluginData folder. No other mods are required.

## 0.15.0

**Light → Wake starts** now applies at every flight angle. The default is 680 m/s. The range is 400 to 2,000 m/s in 10 m/s steps. Preview heat stays independent. Existing early ascent preferences migrate on load.

## 0.14.3

Share live plasma visibility with EmberLaunch and EmberBoom. No changes to drawing or heat settings.

## 0.14.2

Adds an optional early ascent glow with a speed slider on the Light page. The original entry curve still controls descent.

## 0.14.1

Use the game runtime for string parsing, including the icon paths in the F7 panel. No visual model or preset changes.

## 0.14.0

Shared Ember controls for the F7 window and the preset manager. Seven tuning pages use an icon menu. Preview controls and layer toggles stay visible while tuning. Existing settings and the atmospheric rendering model are preserved.


## 0.13.0

Preview for Kerbal Space Program 1.12.5

- The existing windward scan now measures projected area, front depth and rear surface recession. The same calculation applies to every vessel.
- Broad faces can produce an axial bow and shoulder flare. Narrowing surfaces release plasma earlier. Smooth round noses suppress the artificial Extra tip spike and side glow.
- Effective diameter and atmospheric conditions influence the streak. The previous trail caps, particle budgets and scan budgets remain in place.
- Flow shows area and correction strength. The saved Geometry switch allows comparisons with the previous response. Existing 0.12.1 settings and slots load directly.

## 0.12.1

- Saved settings carry across flights and restarts. The panel shows save status. My presets holds five named looks. The game starts each flight with preview off.
- Flow adds a 1× to 6× bulb length slider and an estimated reach in metres. The outer shell and interior extend together, with a gradual shift toward the streak colour. Particle limits and bow calculations are unchanged.

## 0.12.0

- Vivid starts at Max and 180×. Flight is a more restrained Ultra preset. Extreme opens the skirt and extends the trail target to 360×, up to 7.2 km at full heat.
- The Bow tab adds independent stand-off, curvature, thickness, flare and drift controls alongside bow brightness.
- Preview has no countdown. End it manually or leave the active external flight view.
- The contour grid handles all craft. The smaller legacy grid and mode switch have been removed. Estimated part bounds remain available if the surface queries fail.
- Offset sampling reduces rings in long, steep wakes. Particle ceilings stay unchanged.
- Higher limits are available for near length, spark speed, tail speed, bloom, fill density, wrap, transition time, skirt strength, streak width and distant glow.

## Flight checks before a stable release

- Back up PluginData and check the upgrade from 0.12.1. Compare Geometry on and off in preview using the same Vivid settings. Check a long round nose, a shield facing the airflow and a swept wing. Check sight lines from the front as well as the side.
- Check at zero incidence and again while banking. Stage during a flight and watch the area readout change. Compare a closed and open cargo bay and check the snapshot for capped collider queries. Verify live trail onset and fade across a range of speeds and densities.
- Change several sliders, move the window, save two named looks and close F7. Leave flight, restart KSP, then check the settings and recall both looks. Check that preview stayed off and that saving and cancelling a name both return control to the pilot.
- At 75° with Vivid, compare bulb lengths of 1×, 2×, 4× and 6×. Watch the fill meet the streak and verify the bow keeps its shape. Try a short trail as well.
- Verify F7, preview beyond 60 seconds, manual stop and live entry on a clean installation. Check the bow and hull on a capsule and a swept wing.
- Compare side and rear views at 35° and 75°. Move control surfaces and look for sudden changes. Level out again.
- Compare 36×, 180× and 360× at the same heat. Zoom out and look for gaps, clipping, changes in brightness or sudden disappearance. Check Light and Max.
- Check Bow and Tail sliders and Reset layers. Switch vessels, enter map view and return to flight. Confirm the effects clear below entry speed.
- Report the shader, quality and reproduction steps for any performance issues. Review screenshots and log excerpts before sharing.
