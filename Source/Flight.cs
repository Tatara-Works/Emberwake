// Emberwake 0.16.0 | MIT | KSP 1.12.5
using System;
using UnityEngine;
using UnityEngine.Rendering;
using Log = UnityEngine.Debug;
[assembly:System.Reflection.AssemblyVersion("0.16.0.0")]
[assembly:System.Reflection.AssemblyInformationalVersion("0.16.0")]
[assembly:System.Reflection.AssemblyTitle("Emberwake")]

namespace Emberwake
{
[KSPAddon(KSPAddon.Startup.Flight, false)]
public sealed partial class EntryDisplay : EmberPanel
{
    const string Tag = "[Emberwake] ";
    const string Version = "0.16.0";
    readonly Flow flow = new Flow { HullGain = 1, BowGain = 1, TestWake09H = true };
    readonly Airflow airFlow = new Airflow();
    readonly Surface surface = new Surface();
    static readonly string[] previewModes = { "Auto", "Nose first", "Tail first" };
    // Match material temperatures to the exact accepted shapes, including
    // procedural panels. KSP part order can change during staging.
    readonly Part[] thermalParts = new Part[Flow.MaxParts];
    void RegisterShape(Part p, Solid shape)
    {
        if (thermalParts[used] != p) blendScan = false;
        thermalParts[used] = p;
        flow.shapes[used++] = shape;
    }
    void ReleaseShapes()
    {
        Array.Clear(thermalParts, 0, thermalParts.Length);
        used = 0;
    }
    static bool HotPartPresent(Vessel vessel)
    {
        for(int i=0; i<vessel.parts.Count; i++)
        {
            Part p = vessel.parts[i];
            if (p!=null && !p.ShieldedFromAirstream &&
                p.skinTemperature>=900 && p.skinTemperature<=10000) return true;
        }
        return false;
    }
    float retrySurfaceAt;
    bool estimating;
    Vector3 previousLocal, previousAxis;
    AirSource lastSource;
    bool trackingTurn;
    float lastFullScan, activeUntil;
    Vector3 lastControls;
    bool blendScan;
    AirSource scanSource;
    Quaternion scanFrame;
    int tunePage;
    float demoPitch, actualPitch;
    float skinGap = .12f, hotspots = 1;
    static readonly string[] densities = { "Light", "High", "Ultra", "Max" };
    int quality = 1;
    float plasma = 2.2f, trail = 5;
    bool streaks = true;
    readonly ParticleSystem.Particle[] buffer = new ParticleSystem.Particle[Flow.MaxDots];
    ParticleSystem ps;
    ParticleSystemRenderer billboards;
    GameObject anchor;
    Material material;
    Texture2D spot;
    Vessel active;
    Part root;
    Vector3 transverse;
    bool oriented;
    Vector3 lastWind;
    int partCount = -1, used, fallbacks, submitted;
    float nextScan, level, clock, inviteUntil;
    bool panel, preview, off, glow = true, wake = true, sparks = true, failed;
    float gain = 1, stretch = 1, previewLevel = .84f;
    string status = "Waiting for flight", shaderName = "pending";
    Rect rect = new Rect(24, 60, 620, 650);
    GUI.WindowFunction drawWindow;
    static V Convert(Vector3 a) { return new V(a.x, a.y, a.z); }
    static bool External()
    {
        if (MapView.MapIsEnabled)
            return false;
        var cams = CameraManager.Instance;
        if (cams == null)
            return true;
        return cams.currentCameraMode == CameraManager.CameraMode.Flight ||
               cams.currentCameraMode == CameraManager.CameraMode.External;
    }
    void Start()
    {
        // Realism is opt-in. Load the public profile before considering a study copy.
        ApplyLook(Flow.Look.Vivid);
        drawWindow = Panel;
        settings = Settings.ForGame(KSPUtil.ApplicationRootPath);
        saveStatus = settings.Load();
        Bind(settings.Current, true, true);
        Bind(settings.Current, false, true);
        settings.Current.Changed = false;
        Log.Log(Tag + "v" + Version + " flight | preferences " + saveStatus);
    }
    // Retain a runtime alternative for drivers that report support but render incorrectly.
    static readonly string[] shaders = {
        "Legacy Shaders/Particles/Additive",      "Particles/Additive",      "KSP/Particles/Additive",
        "Legacy Shaders/Particles/Alpha Blended", "Particles/Alpha Blended", "Sprites/Default"
    };
    int shaderIndex;
    void Init()
    {
        Shader shader = null;
        for (int i = 0; i < shaders.Length; i++)
        {
            int j = (i + shaderIndex) % shaders.Length;
            Shader s = Shader.Find(shaders[j]);
            if (s == null || !s.isSupported)
                continue;
            Material m = new Material(s);
            if (!m.HasProperty("_MainTex"))
            {
                Destroy(m);
                continue;
            }
            material = m;
            shader = s;
            shaderIndex = j;
            break;
        }
        if (shader == null)
            throw new InvalidOperationException("No supported textured billboard shader");
        shaderName = shader.name;
        material.name = "Emberwake | Soft particles";
        material.DisableKeyword("SOFTPARTICLES_ON");
        if (material.HasProperty("_TintColor"))
            material.SetColor("_TintColor", new Color(.5f, .5f, .5f, .5f));
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", Color.white);
        const int n = 64;
        spot = new Texture2D(n, n, TextureFormat.RGBA32, true);
        spot.name = "Emberwake | Radial falloff";
        spot.wrapMode = TextureWrapMode.Clamp;
        spot.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[n * n];
        for (int i = 0; i < pixels.Length; i++)
        {
            float x = 2 * ((i % n) + .5f) / n - 1, y = 2 * ((i / n) + .5f) / n - 1;
            float q = x * x + y * y;
            float a = Mathf.Max(0, (Mathf.Exp(-5 * q) - .00674f) / .99326f);
            pixels[i] = new Color(1, 1, 1, a);
        }
        spot.SetPixels(pixels);
        spot.Apply(true, true);
        material.mainTexture = spot;
        anchor = new GameObject("Emberwake | Local wake");
        anchor.layer = 0;
        ps = anchor.AddComponent<ParticleSystem>();
        ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.maxParticles = Flow.MaxDots;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.startSpeed = 0;
        main.gravityModifier = 0;
        main.simulationSpeed = 1;
        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;
        billboards = ps.GetComponent<ParticleSystemRenderer>();
        billboards.enabled = false;
        billboards.sharedMaterial = material;
        billboards.renderMode = ParticleSystemRenderMode.Billboard;
        billboards.alignment = ParticleSystemRenderSpace.View;
        billboards.maxParticleSize = .32f;
        billboards.shadowCastingMode = ShadowCastingMode.Off;
        billboards.receiveShadows = false;
        ps.Play(false);
        Log.Log(Tag + "billboards ready | " + shaderName);
    }
    void Hide()
    {
        StopRefraction();
        EmberInterop.TrailLink.Stop();
        flow.ResetLoad();
        actualPitch = 0;
        if (trackingTurn)
        {
            flow.motion.Reset();
            trackingTurn = false;
        }
        if (billboards != null)
            billboards.enabled = false;
        if (submitted > 0 && ps != null)
            ps.Clear(false);
        submitted = 0;
    }
    void DisposeFx()
    {
        StopRefraction();
        EmberInterop.TrailLink.Stop();
        if (billboards != null)
            billboards.enabled = false;
        if (anchor != null)
            Destroy(anchor);
        if (material != null)
            Destroy(material);
        if (spot != null)
            Destroy(spot);
        anchor = null;
        ps = null;
        billboards = null;
        material = null;
        spot = null;
        submitted = 0;
    }
    void OnDisable()
    {
        Unpublish09D();
        CloseEditor();
        Flush();
        Hide();
    }
    void OnDestroy()
    {
        Unpublish09D();
        FreeIcons();
        CloseEditor();
        Flush();
        DisposeFx();
    }
    void OnApplicationQuit() { Flush(); }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F7))
        {
            panel = !panel;
            if (!panel)
            {
                CloseEditor();
                Flush();
            }
            inviteUntil = 0;
        }
        if (editing >= 0 && (!panel || !External()))
            CloseEditor();
        if (pending && Time.realtimeSinceStartup >= due)
            Flush();
    }
    void LateUpdate()
    {
        Unpublish09D();
        if (failed)
            return;
        try
        {
            Tick();
        }
        catch (Exception e)
        {
            failed = true;
            preview = false;
            DisposeFx();
            status = "Stopped. See KSP.log";
            Log.LogError(Tag + "disabled for this flight. " + e.GetType().Name);
        }
    }
    void Tick()
    {
        if (!preview) flow.ResetPreviewLab();
        Vessel v = FlightGlobals.ActiveVessel;
        if (!FlightGlobals.ready || v == null || !v.loaded || v.packed || v.rootPart == null || v.isEVA)
        {
            if (preview) RestoreFlightControls();
            preview = false;
            if (active != null)
                surface.Clear();
            if (used>0) ReleaseShapes();
            active = null;
            level = 0;
            Hide();
            status = "No unpacked vessel";
            return;
        }
        if (v != active || root != v.rootPart)
        {
            demoSlip = 0;
            if (active != null)
            {
                preview = false;
                RestoreFlightControls();
            }
            Hide();
            surface.Clear();
            airFlow.Reset();
            retrySurfaceAt = 0;
            ReleaseShapes();
            active = v;
            root = v.rootPart;
            level = 0;
            partCount = -1;
            transverse = Vector3.zero;
            oriented = false;
            if (inviteUntil == 0 && !panel && clock == 0)
                inviteUntil = Time.realtimeSinceStartup + 15;
        }
        float dt = Mathf.Clamp(Time.deltaTime, 0, .1f);
        clock += dt;
        if (!External())
        {
            if (preview)
                SetPreview(false);
            Hide();
            status = "External view only";
            return;
        }
        if (off)
        {
            Hide();
            status = "Off";
            return;
        }
        CelestialBody body = v.mainBody;
        Vector3 velocity = (Vector3)v.srf_velocity;
        double speed = v.srfSpeed;
        flow.EarthPalette = body != null && (body.bodyName == "Kerbin" || body.bodyName == "Earth");
        bool air =
            body != null && body.atmosphere && v.altitude < body.atmosphereDepth && !v.LandedOrSplashed;
        float target = air ? flow.EntryHeat(speed, v.atmDensity, v.mach, wakeStart) : 0;
        if (!air || !(speed > 400))
            level = 0;
        else
            level = Mathf.Lerp(level, target, 1 - Mathf.Exp(-dt * (target > level ? 4f : 6f)));
        float heat = preview ? previewLevel : level;
        // Retain hot material while the gas falls below its threshold during
        // high-speed atmospheric flight. No parked, vacuum or map overlay.
        if (!(heat > .005f) && !(flow.StudyA && !preview && glow &&
                                  air && speed>400 && HotPartPresent(v)))
        {
            Hide();
            Publish09D(target);
            status = "Live   /   Below entry threshold";
            return;
        }
        Transform frame = root.transform;
        Transform axis = v.ReferenceTransform;
        V resolved = airFlow.Resolve(preview, speed, Convert(velocity.normalized),
                                     Convert(axis == null ? frame.up : axis.up));
        Vector3 wind = new Vector3(resolved.x, resolved.y, resolved.z);
        if (!(wind.sqrMagnitude > .99f && wind.sqrMagnitude < 1.01f))
        {
            Hide();
            status = "No flow direction";
            return;
        }
        if (preview && airFlow.Source == AirSource.Nose && airFlow.Mode == PreviewMode.Nose)
        {
            if (!FlightDriver.Pause)
                actualPitch = Mathf.MoveTowards(actualPitch, demoPitch, dt * 42);
            wind = Quaternion.AngleAxis(actualPitch, axis == null ? frame.right : axis.right) * wind;
            // Geometric sideslip in the preview ONLY. Positive points velocity to craft right.
            if (demoSlip != 0)
            {
                float b = demoSlip * (float)Math.PI / 180f;
                wind = (wind * (float)Math.Cos(b) -
                        (axis == null ? frame.right : axis.right) * (float)Math.Sin(b)).normalized;
            }
        }
        else
            actualPitch = 0;
        Vector3 localWind = Quaternion.Inverse(frame.rotation) * wind;
        // Parallel transport avoids a seam when the vessel rolls through a pole.
        Vector3 u = Vector3.ProjectOnPlane(transverse, localWind);
        if (u.sqrMagnitude < .0001f)
            u = Vector3.ProjectOnPlane(Mathf.Abs(localWind.x) < .85f ? Vector3.right : Vector3.forward,
                                       localWind);
        transverse = u.normalized;
        // Keep the native basis current in case the wing axis turns into the wind.
        Vector3 craftRight = axis == null ? frame.right : axis.right;
        Vector3 aligned = Vector3.ProjectOnPlane(craftRight, wind);
        bool orient = flow.Realism && aligned.sqrMagnitude > (oriented ? .30f : .40f);
        if (orient != oriented)
        {
            oriented = orient; // Do not interpolate from an inactive companion scan.
            trackingTurn = false;
            flow.motion.Reset();
            partCount = -1;
            nextScan = 0;
        }
        Quaternion rotation = Quaternion.LookRotation(wind, orient ? aligned.normalized : frame.rotation * transverse);
        // Express the airflow change in the same transverse plane as the
        // particles. Camera motion never contributes to the steering signal.
        Vector3 nose = axis == null ? frame.up : axis.up;
        if (dt > 0 && !FlightDriver.Pause)
        {
            Vector3 rate = Vector3.zero;
            if (trackingTurn && lastSource == airFlow.Source &&
                Vector3.Dot(previousLocal, localWind) > .90f && Vector3.Dot(previousAxis, nose) > .90f)
            {
                Vector3 relative = frame.rotation * (previousLocal - localWind);
                Vector3 attitude = nose - previousAxis;
                Vector3 turn = relative.sqrMagnitude > attitude.sqrMagnitude ? relative : attitude;
                rate = Quaternion.Inverse(rotation) * turn / Mathf.Max(.008f, dt);
                rate.z = 0;
            }
            lastSource = airFlow.Source;
            previousLocal = localWind;
            previousAxis = nose;
            trackingTurn = true;
            flow.motion.Advance(dt, Convert(rate), (float)v.dynamicPressurekPa, preview);
        }
        flow.Clearance = skinGap;
        flow.Detail = hotspots;
        // Realism balances in the projected wing frame. Actual sideslip stays in the airflow.
        flow.GuideRight = Convert(Quaternion.Inverse(rotation) * craftRight);
        flow.CraftRight = orient ? flow.GuideRight : new V();

        Quaternion localFrame = Quaternion.Inverse(frame.rotation) * rotation;
        bool needsTurnScan =
            Vector3.Dot(localWind, lastWind) < .99991f || Quaternion.Angle(scanFrame, localFrame) > .85f;
        // Watch control commands to catch moving elevons even on a parked vessel.
        var input = v.ctrlState;
        Vector3 controls = input == null ? Vector3.zero : new Vector3(input.pitch, input.roll, input.yaw);
        if ((controls - lastControls).sqrMagnitude > .0001f)
        {
            lastControls = controls;
            activeUntil = clock + .40f;
        }
        bool activeControls = clock < activeUntil;
        bool sameSource = airFlow.Source == scanSource;
        if (clock >= nextScan || v.parts.Count != partCount || !sameSource ||
            (activeControls && clock - lastFullScan >= .075f) ||
            (needsTurnScan && clock - lastFullScan >= .045f))
        {
            blendScan = submitted > 0 && partCount == v.parts.Count && sameSource &&
                        Vector3.Dot(localWind, lastWind) > .97f &&
                        Quaternion.Angle(scanFrame, localFrame) < 12;
            scanSource = airFlow.Source;
            // Keep the same contour solver even if a modded collider fails.
            // Reuse part bounds for one second before retrying ray queries.
            estimating = clock < retrySurfaceAt;
            try
            {
                Scan(v, frame.position, Quaternion.Inverse(rotation));
            }
            catch (Exception ex) when (!estimating)
            {
                estimating = true;
                retrySurfaceAt = clock + 1;
                surface.Clear();
                Log.LogWarning(Tag + "Using estimated bounds for this scan. " + ex.GetType().Name);
                Scan(v, frame.position, Quaternion.Inverse(rotation));
            }
            partCount = v.parts.Count;
            lastWind = localWind;
            scanFrame = localFrame;
            lastFullScan = clock;
            nextScan = clock + .34f;
        }
        if (!FlightDriver.Pause)
        {
            flow.AdvanceVisuals(dt);
            // Atmosphere is sampled below even while inspecting paused preview colours.
            flow.AdvanceLoad(dt, Convert(Quaternion.Inverse(rotation) * nose), (float)v.dynamicPressurekPa,
                             preview, heat);
        }
        flow.Atmosphere(speed, v.atmDensity, preview);
        if (flow.StudyA && !preview && glow)
        {
            for (int k=0; k<used; k++)
            {
                Part p = thermalParts[k];
                bool live = p!=null && p.vessel==v && !p.ShieldedFromAirstream;
                flow.SetSkinKelvin(k,live ? p.skinTemperature : 0);
            }
        }
        if (flow.SkinCount == 0)
        {
            Hide();
            status = "No usable part bounds";
            return;
        }
        if (!Convert(frame.position).Within(1e7f))
        {
            Hide();
            status = "Invalid vessel position";
            return;
        }
        if (ps == null)
            Init();
        anchor.transform.SetPositionAndRotation(frame.position, rotation);
        float side = 1;
        flow.ProjectedAxis = new V();
        if (FlightCamera.fetch != null && FlightCamera.fetch.mainCamera != null)
        {
            Vector3 view = (FlightCamera.fetch.mainCamera.transform.position - frame.position).normalized;
            Vector3 transverseScreen = Vector3.Cross(view, wind);
            side = transverseScreen.magnitude;
            if (side > .001f)
                flow.ProjectedAxis = Convert(Quaternion.Inverse(rotation) * transverseScreen.normalized);
        }
        flow.Draw(clock, heat, gain, stretch, Flow.Tint(body == null ? "" : body.bodyName), glow, wake,
                  sparks, streaks ? plasma : 0, trail, quality, side);
        int count = flow.Count;
        if (count == 0)
        {
            Hide();
            Publish09D(target);
            status = "No visible layers";
            return;
        }
        for (int i = 0; i < count; i++)
        {
            Dot d = flow.dots[i];
            buffer[i].position = new Vector3(d.p.x, d.p.y, d.p.z);
            buffer[i].startLifetime = buffer[i].remainingLifetime = 10;
            buffer[i].startSize = d.size;
            buffer[i].startColor = new Color(d.rgb.x, d.rgb.y, d.rgb.z, d.alpha);
            buffer[i].randomSeed = (uint)(i + 1);
        }
        ps.SetParticles(buffer, count);
        if (flow.Realism && (flow.LightPass == Flow.Pass.NoSurface || flow.LightPass == Flow.Pass.FillOnly ||
                             flow.LightPass == Flow.Pass.SurfaceOnly))
            StopRefraction();
        else
            ShowRefraction();
        billboards.enabled = true;
        if (submitted == 0)
            Log.Log(Tag + (preview ? "preview" : "live") + " drawing | " + used + " proxies | " + fallbacks +
                    " fallback | " + flow.SkinCount + " face | " + flow.RimCount + " rim | " + count +
                    " dots");
        submitted = count;
        Publish09D(target);
        if (!preview && flow.PlasmaCount > 0)
            EmberInterop.TrailLink.Publish(v.id, Time.frameCount);
        else
            EmberInterop.TrailLink.Stop();
        status = preview ? (airFlow.Source == AirSource.Flight ? "Preview   /   Following velocity"
                            : airFlow.Source == AirSource.Nose ? "Preview   /   Nose first"
                                                               : "Preview   /   Tail first")
                         : "Live   /   Atmospheric entry";
    }
    void Scan(Vessel v, Vector3 origin, Quaternion worldToWind)
    {
        flow.CapsuleEvidence = flow.Realism ? CapsuleParts.Evidence(v) : 0;
        if (!estimating)
            surface.Begin(origin, Quaternion.Inverse(worldToWind), clock);
        int before = used;
        used = fallbacks = 0;
        for (int i = 0; i < v.parts.Count && used < Flow.MaxParts; i++)
        {
            Part p = v.parts[i];
            if (p == null || p.ShieldedFromAirstream)
                continue;
            Solid panelBounds;
            if (!estimating && flow.WingGain > 0 && flow.HullGain > 0 &&
                surface.ConsiderWing(p,out panelBounds))
            {
                surface.Register(p);
                RegisterShape(p,panelBounds);
                continue;
            }
            Transform t = p.transform;
            Quaternion basis = worldToWind * t.rotation;
            var cube = p.DragCubes;
            Vector3 size = cube == null ? Vector3.zero : cube.WeightedSize;
            Vector3 centre = cube == null ? Vector3.zero : cube.WeightedCenter;
            if (!Usable(size))
            {
                size = p.prefabSize;
                centre = Vector3.zero;
                fallbacks++;
            }
            Vector3 pos = t.position - origin + t.rotation * centre;
            if (!Usable(size))
            {
                Collider c = p.collider;
                if (c == null || !c.enabled || c.isTrigger)
                    continue;
                Bounds bounds = c.bounds;
                size = bounds.size;
                pos = bounds.center - origin;
                basis = worldToWind;
            }
            Solid s =
                new Solid(Convert(worldToWind * pos), Convert(basis * Vector3.right),
                          Convert(basis * Vector3.up), Convert(basis * Vector3.forward), Convert(size * .5f));
            if (s.Valid)
            {
                if (!estimating)
                    surface.Register(p);
                RegisterShape(p,s);
            }
        }
        if (before>used) Array.Clear(thermalParts,used,before-used);
        if (before!=used) blendScan=false;
        var reference = v.ReferenceTransform;
        Vector3 forward = reference == null ? v.rootPart.transform.up : reference.up;
        flow.Scan(used, estimating ? null : surface, blendScan, Convert(worldToWind * forward));
    }
    static bool Usable(Vector3 size)
    {
        return size.x > .001f && size.y > .001f && size.z > .001f && Convert(size).Within(120);
    }
    Settings settings;
    string saveStatus, draft;
    bool pending, manage;
    float due;
    int editing = -1;
    const string EditorLock = "Emberwake.PresetName";
    void Bind(Profile p, bool restore, bool layout)
    {
        BindBow(p, restore);
        BindLayers(p, restore);
        p.Bind("Intensity", ref gain, .10f, 4, restore);
        p.Bind("NearLength", ref stretch, .35f, 3, restore);
        p.Bind("Plasma", ref plasma, .10f, 6, restore);
        p.Bind("SparkSpeed", ref flow.SparkSpeed, 1, 12, restore);
        p.Bind("TailSpeed", ref flow.TailSpeed, .4f, 2.5f, restore);
        p.Bind("Spread", ref flow.Spread, 0, 2.8f, restore);
        p.Bind("Breakup", ref flow.Breakup, 0, 2, restore);
        p.Bind("FillDensity", ref flow.FillDensity, 0, 3, restore);
        p.Bind("FillWidth", ref flow.FillWidth, .55f, 1.6f, restore);
        p.Bind("BlueMix", ref flow.BlueMix, 0, 1, restore);
        p.Bind("BowStandOff", ref flow.BowStandOff, .15f, 3, restore);
        p.Bind("BowCurve", ref flow.BowCurve, 0, 2.5f, restore);
        p.Bind("BowWidth", ref flow.BowWidth, .45f, 2.5f, restore);
        p.Bind("BowGain", ref flow.BowGain, 0, 3, restore);
        p.Bind("Taper", ref flow.Taper, 0, 2, restore);
        p.Bind("Volume", ref flow.Volume, .5f, 1.65f, restore);
        p.Bind("StreakWidth", ref flow.StreakWidth, .5f, 3, restore);
        p.Bind("FarGlow", ref flow.FarGlow, 0, 4, restore);
        p.Bind("SkirtGain", ref flow.SkirtGain, 0, 2.6f, restore);
        p.Bind("BulbLength", ref flow.BulbLength, 1, 6, restore);
        p.Bind("HullGain", ref flow.HullGain, 0, 3, restore);
        p.Bind("WrapGain", ref flow.WrapGain, 0, 3, restore);
        p.Bind("SmoothSeconds", ref flow.SmoothSeconds, 0, .60f, restore);
        p.Bind("ExtraReach", ref flow.ExtraReach, 0, .50f, restore);
        p.Bind("BowFlare", ref flow.BowFlare, .25f, 2.5f, restore);
        p.Bind("SkirtLength", ref flow.SkirtLength, 0, 1.65f, restore);
        p.Bind("SparkAmount", ref flow.SparkAmount, 0, 2, restore);
        p.Bind("SkinGap", ref skinGap, .02f, .60f, restore);
        p.Bind("BowDrift", ref flow.BowDrift, 0, 1, restore);
        p.Bind("SparkReach", ref flow.SparkReach, .25f, 2.5f, restore);
        p.Bind("WingGain", ref flow.WingGain, 0, 2, restore);
        p.Bind("Hotspots", ref hotspots, 0, 2, restore);
        p.Bind("Trail", ref trail, .5f, Flow.MaxTrail, restore);
        if (layout && restore && !p.Values.ContainsKey("WakeStart"))
        {
            bool enabled = true;
            p.Bind("EarlyAscent", ref enabled, true);
            p.Bind("AscentStart", ref wakeStart, 600, 1050, true);
            if (!enabled)
                wakeStart = 1050;
        }
        if (layout)
            p.Bind("WakeStart", ref wakeStart, 400, 2000, restore);
        p.Bind("PreviewHeat", ref previewLevel, .05f, 1, restore);
        p.Bind("Adaptive", ref flow.Adaptive, restore);
        p.Bind("Glow", ref glow, restore);
        p.Bind("Wake", ref wake, restore);
        p.Bind("PlasmaEnabled", ref streaks, restore);
        p.Bind("Sparks", ref sparks, restore);
        p.Bind("FillEnabled", ref flow.FillEnabled, restore);
        p.Bind("Quality", ref quality, 3, restore);
        p.Bind("WingMode", ref surface.WingMode, 2, restore);
        p.Bind("Shader", ref shaderIndex, shaders.Length - 1, restore);
        if (!layout)
            return;
        p.Bind("Disabled", ref off, restore);
        p.Bind("Tab", ref tunePage, tuneModes.Length - 1, restore);
        float x = rect.x, y = rect.y;
        p.Bind("WindowX", ref x, 0, 65535, restore);
        p.Bind("WindowY", ref y, 0, 65535, restore);
        if (restore)
        {
            rect.x = x;
            rect.y = y;
        }
    }
    void Track()
    {
        if (settings == null || settings.Protected)
            return;
        Bind(settings.Current, false, true);
        if (!settings.Current.Changed)
            return;
        settings.Current.Changed = false;
        pending = true;
        due = Time.realtimeSinceStartup + .8f;
        saveStatus = "Saving…";
    }
    void Flush(bool force = false)
    {
        Track();
        if (settings == null || settings.Protected || (!pending && !force))
            return;
        // A write failure must not interrupt flight or retry every frame.
        saveStatus = settings.Save() ? "Saved" : "Save failed";
        pending = false;
    }
    void CloseEditor()
    {
        if (editing < 0)
            return;
        editing = -1;
        InputLockManager.RemoveControlLock(EditorLock);
    }
    void ApplyLook(Flow.Look look)
    {
        SelectLook(look);
        glow = wake = streaks = sparks = true;
        surface.WingMode = 1;
        skinGap = flow.Clearance;
        hotspots = flow.Detail;
        retrySurfaceAt = nextScan = 0;
    }
    void SetPreview(bool yes)
    {
        demoSlip = 0;
        demoPitch = actualPitch = 0;
        preview = yes;
        RestoreFlightControls();
        flow.motion.Reset();
        trackingTurn = false;
        if (yes)
        {
            off = false;
            inviteUntil = 0;
        }
        nextScan = 0;
        Hide();
        Log.Log(Tag + (yes ? "preview started" : "preview ended"));
    }
    void OnGUI()
    {
        if (!External())
            return;
        if (!panel)
        {
            if (preview && GUI.Button(new Rect(16, 105, 140, 29), "End preview"))
                SetPreview(false);
            else if (Time.realtimeSinceStartup < inviteUntil &&
                     GUI.Button(new Rect(16, 105, 160, 29), "Emberwake    F7"))
            {
                panel = true;
                inviteUntil = 0;
            }
            return;
        }
        Window(ref rect, drawWindow);
        Track();
        if (!panel)
        {
            CloseEditor();
            Flush();
        }
    }
    void Snapshot()
    {
        Log.Log(Tag + status + " | " + shaderName + " | preview mode=" + airFlow.Mode +
                " baseLook=" + ActiveLook + " realism=" + flow.Realism + " lightPass=" + flow.LightPass + " model=" + flow.WakeProfile +
                " skinSource=" + (!flow.StudyA ? "legacy" : preview ? "preview" : "part") +
                " wingRetries=" + (estimating || surface.Grid == null ? 0 : surface.Grid.RetriedPanels) +
                " wingRecovered=" + (estimating || surface.Grid == null ? 0 : surface.Grid.RecoveredPanels) +
                " colorSpeed=" + flow.RealismSpeed + " capsuleWeight=" + flow.CapsuleWeight + " lowAngleWeight=" + flow.LowWeight + " shapeWeight=" + flow.ShapeWeight +
                " skirtLight=" + flow.SkirtLight + " interiorLight=" + flow.InteriorLight +
                " nearLight=" + flow.NearLight + " alignment=" + (flow.Realism ? "Balanced" : "Original") +
                " alignedNow=" + oriented + " demoSlip=" + demoSlip +
                " plasma=" + (streaks ? plasma : 0) + " trail=" + trail + " density=" + densities[quality] +
                " cells=" + flow.ExposedCells + " feeds=" + flow.FeedCount + " sheet=" + flow.SheetCount +
                " taper=" + flow.Taper + " volume=" + flow.Volume + " streakWidth=" + flow.StreakWidth +
                " farGlow=" + flow.FarGlow + " sparkAmount=" + flow.SparkAmount + " activeSparks=" +
                flow.ActiveSparks + " sparkReach=" + flow.SparkReach + " sparkSpeed=" + flow.SparkSpeed +
                " tailSpeed=" + flow.TailSpeed + " bloom=" + flow.Spread + " breakup=" + flow.Breakup +
                " hull=" + flow.HullCount + " angle=" + flow.Incidence + " adaptive=" + flow.Adaptive +
                " area=" + flow.Area + " weight=" + flow.ResponseWeight + " bluntness=" + flow.Bluntness +
                " tipSuppression=" + flow.TipSuppression + " separation=" + flow.Separation +
                " pressureKPa=" + (active == null ? 0 : active.dynamicPressurekPa) +
                " interior=" + flow.InteriorCount + " skirtReach=" + flow.SkirtReach +
                " rangeHull=" + flow.TrailLength + " bulb=" + flow.BulbLength +
                " standoff=" + flow.BowStandOff + " bowDistance=" + flow.BowDistance +
                " bowCurve=" + flow.BowCurve + " bowWidth=" + flow.BowWidth + " bowFlare=" + flow.BowFlare +
                " bowGain=" + flow.BowGain + " drift=" + flow.BowDrift + " bow=" + flow.BowCount +
                " loading=" + flow.Loading + " opening=" + flow.Opening + " skirt=" + flow.SkirtCount +
                " demoPitch=" + actualPitch + " wingMode=" + surface.WingMode +
                " candidates=" + surface.WingCandidates + " panels=" + flow.WingPanels +
                " wingMeshes=" + surface.WingMeshes + " wingColliders=" + surface.WingColliders +
                " wingDots=" + flow.WingCount + " farDots=" + flow.FarCount + " modelTip=" + flow.ModelTip +
                " extension=" + flow.TipExtension + " wrap=" + flow.WrapCount + " smooth=" +
                flow.SmoothSeconds + " fill=" + flow.FillEnabled + " fillCount=" + flow.FillCount +
                " fillDensity=" + flow.FillDensity + " width=" + flow.FillWidth + " blue=" + flow.BlueMix +
                " plasma count=" + flow.PlasmaCount + " response=" + flow.motion.Strength +
                " clearance=" + skinGap + " highlights=" + flow.Highlights + " target=" + flow.PeakReach +
                " source=" + airFlow.Source + " estimating=" + estimating + " traced=" + flow.TracedParts +
                " queries=" + (estimating ? 0 : surface.Queries) +
                " capped=" + (!estimating && surface.Capped) + " | live heat=" + level +
                " preview heat=" + previewLevel + " | intensity=" + gain + " length=" + stretch +
                " glow/wake/sparks=" + glow + "/" + wake + "/" + sparks + " | parts=" + used +
                " fallback=" + fallbacks + " step=" + flow.Step + " radius=" + flow.Radius +
                " | sent=" + submitted + " Unity count=" + (ps == null ? 0 : ps.particleCount) +
                (active == null ? ""
                                : " | speed=" + active.srfSpeed + " Mach=" + active.mach +
                                      " density=" + active.atmDensity));
    }
}
}
