# Emberwake 0.16.0 · Verification

The 0.16.0 public preview keeps the rendering, settings and physics behavior tested in RC1. The visible panel, log, assembly information and recorder identifiers now say 0.16.0. The public Realism model remains 09H.

Two RC1 capsule flights supplied 774 synchronized samples. The first changed from Vivid to Realism mid-flight and the second ran entirely on Realism. The recorder produced 15 complete atmospheric, surface and dark capture sets. Eight had no image quality flags. Three touched frame edges and four contained a blank layer at low signal. The two flights differed in speed, camera and settings. They cannot serve as a controlled brightness comparison. These checks do not establish live B9 coverage, exact tail-on behavior or performance on other machines.

## Repeat with the included files

Run `sh check.sh` in the source root with Mono and mcs. This covers preference files, upgrade paths, panel input, geometry, the thermal and capsule models, the camera substitute, and the optional recorder interface with a simulated graphics context. A camera unavailability message during the forced-failure test is expected. The test checks recovery on the next frame. Set `MANAGED` to a local KSP 1.12.5 reference directory and install monodis to also build and inspect the plugin. The only runtime output of `sh build.sh` is the Emberwake DLL with its embedded badge.

The text fixtures under Tests/Fixtures were generated with synthetic values through the 0.15.3 and 09H plugins. They are test inputs only. This project includes no personal flight recordings, game DLLs or original spacecraft meshes. Historical study names in internal tests refer to reference models under comparison. The public panel offers one Realism model.

## Earlier RC1 checks

- Used the original 0.15.3 and 09H plugins and the release candidate in separate Mono processes with local substitutes for the required KSP and Unity host services. Verified the 51 active numeric controls, five custom names and 46 numbers in each custom slot through save, restart and rollback. The old active look and slots stay in the artist rendering path. Loading a stored Realism look after restart re-enables thermal rendering. The user’s own installation remains untested.
- Verified fallback to the public backup, blocked writes when both public copies were invalid, import from either study copy only when public files were absent, snapshot preservation, empty slots, Unicode labels, BOM and CRLF, decimal separator differences and the older EarlyAscent conversion. The original public format starts with `; Emberwake 1`. RC1 keeps that format and adds numeric keys. A rollback to the same appearance requires the original settings because the older DLL has no Realism model.
- Compared fixed views and 5° camera steps from end-on to broadside and back. The model inputs were four saved poses from the private 09H study, two for N2 and two for a capsule. The headless replay used the exact flow initializer and kernel sources from each build and the same surface adapter. All 320 Light and 320 Ultra frames matched, with 3,584,722 ordered particle pairs. The comparison included positions, RGB, size, alpha and layer. All N2 replay cases retained eight sampled wing panels. The rendered game may still differ due to live colliders, blending, occlusion, or other mods.
- An extra fixed-phase probe of the existing 09H model found a small step in the generated atmospheric signal at the transverse projection cutoff, about 0.057° off-axis. One N2 Light case fell by 3.6%. This is an unoccluded source estimate. It does not establish visible flicker. The render model was intentionally held constant for this flight comparison. Sweep slowly through tail-on as well as around it.
- Verified a single KSP entry, F7, the embedded badge, and separation from Tatara Flight Recorder 0.1.4 on F8. The optional recorder interface retains the 09D1 schema. It identifies the build as `0.16.0-rc.1` and the Realism wake variant as `09H`. This distinguishes the plugin release from the optical model.

## Scope

These checks do not benchmark GPU performance, test a live KSP scene or establish a calibrated physical brightness. The replay fixtures and host integration checks are separate private engineering inputs. The included tests need no personal game data. See [GUIDE.md](GUIDE.md) for build requirements and model limitations.
