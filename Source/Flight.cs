// Emberwake 0.13.0 | MIT | KSP 1.12.5
using System;
using UnityEngine;
using UnityEngine.Rendering;
using Log = UnityEngine.Debug;
[assembly:System.Reflection.AssemblyVersion("0.13.0.0")]
[assembly:System.Reflection.AssemblyTitle("Emberwake")]

namespace Emberwake
{
[KSPAddon(KSPAddon.Startup.Flight, false)]
public sealed class EntryDisplay : MonoBehaviour
{
    const string Tag = "[Emberwake] ";
    const string Version = "0.13.0";
    readonly Flow flow = new Flow { HullGain = 1, BowGain = 1 };
    readonly Airflow airFlow = new Airflow();
    readonly Surface surface = new Surface();
    static readonly string[] previewModes = { "Auto", "Nose first", "Tail first" };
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
    static readonly string[] tuneModes = { "Light", "Move", "Fill", "Skin", "Flow", "Tail", "Bow" };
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
    Vector3 lastWind;
    int partCount = -1, used, fallbacks, submitted;
    float nextScan, level, clock, inviteUntil;
    bool panel, preview, off, glow = true, wake = true, sparks = true, failed;
    float gain = 1, stretch = 1, previewLevel = .84f;
    string status = "Waiting for flight", shaderName = "pending";
    Rect rect = new Rect(24, 110, 325, 631);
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
        ApplyLook(Flow.Look.Vivid);
        drawWindow = Panel;
        settings = new Settings(System.IO.Path.Combine(KSPUtil.ApplicationRootPath,
                                                       "GameData/Emberwake/PluginData/settings.ini"));
        saveStatus = settings.Load();
        Bind(settings.Current, true, true);
        Bind(settings.Current, false, true);
        settings.Current.Changed = false;
        Log.Log(Tag + "v" + Version + " flight");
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
        CloseEditor();
        Flush();
        Hide();
    }
    void OnDestroy()
    {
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
        Vessel v = FlightGlobals.ActiveVessel;
        if (!FlightGlobals.ready || v == null || !v.loaded || v.packed || v.rootPart == null || v.isEVA)
        {
            preview = false;
            if (active != null)
                surface.Clear();
            active = null;
            level = 0;
            Hide();
            status = "No unpacked vessel";
            return;
        }
        if (v != active || root != v.rootPart)
        {
            if (active != null)
                preview = false;
            Hide();
            surface.Clear();
            airFlow.Reset();
            retrySurfaceAt = 0;
            active = v;
            root = v.rootPart;
            level = 0;
            partCount = -1;
            transverse = Vector3.zero;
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
        bool air =
            body != null && body.atmosphere && v.altitude < body.atmosphereDepth && !v.LandedOrSplashed;
        float target = air ? Heat.Level(speed, v.atmDensity, v.mach) : 0;
        if (!air || !(speed > 400))
            level = 0;
        else
            level = Mathf.Lerp(level, target, 1 - Mathf.Exp(-dt * (target > level ? 4f : 6f)));
        float heat = preview ? previewLevel : level;
        if (!(heat > .005f))
        {
            Hide();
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
        Quaternion rotation = Quaternion.LookRotation(wind, frame.rotation * transverse);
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
            flow.Atmosphere(speed, v.atmDensity, preview);
            flow.AdvanceLoad(dt, Convert(Quaternion.Inverse(rotation) * nose), (float)v.dynamicPressurekPa,
                             preview, heat);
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
        billboards.enabled = true;
        if (submitted == 0)
            Log.Log(Tag + (preview ? "preview" : "live") + " drawing | " + used + " proxies | " + fallbacks +
                    " fallback | " + flow.SkinCount + " face | " + flow.RimCount + " rim | " + count +
                    " dots");
        submitted = count;
        status = preview ? (airFlow.Source == AirSource.Flight ? "Preview   /   Following velocity"
                            : airFlow.Source == AirSource.Nose ? "Preview   /   Nose first"
                                                               : "Preview   /   Tail first")
                         : "Live   /   Atmospheric entry";
    }
    void Scan(Vessel v, Vector3 origin, Quaternion worldToWind)
    {
        if (!estimating)
            surface.Begin(origin, Quaternion.Inverse(worldToWind), clock);
        used = fallbacks = 0;
        for (int i = 0; i < v.parts.Count && used < Flow.MaxParts; i++)
        {
            Part p = v.parts[i];
            if (p == null || p.ShieldedFromAirstream)
                continue;
            if (!estimating && flow.WingGain > 0 && flow.HullGain > 0)
                surface.ConsiderWing(p);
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
                flow.shapes[used++] = s;
            }
        }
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
        if (settings == null)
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
        if (settings == null || (!pending && !force))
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
    void Presets()
    {
        GUI.Label(new Rect(14, 32, 295, 25), "My presets    /    " + saveStatus);
        if (editing >= 0)
        {
            Profile old = settings.Looks[editing];
            GUI.Label(new Rect(14, 76, 296, 26),
                      old == null ? "Name this look" : "Replace " + old.Name + "?");
            draft = GUI.TextField(new Rect(14, 113, 296, 30), draft, 20);
            GUI.Label(new Rect(14, 152, 296, 26), "Letters, numbers, spaces and . _ - +");
            if (GUI.Button(new Rect(14, 197, 142, 28), old == null ? "Save" : "Replace"))
            {
                var slot = new Profile { Name = Settings.Clean(draft) };
                if (slot.Name.Length == 0)
                    slot.Name = "Look " + (editing + 1);
                Bind(slot, false, false);
                settings.Looks[editing] = slot;
                CloseEditor();
                Flush(true);
            }
            if (GUI.Button(new Rect(166, 197, 144, 28), "Cancel"))
                CloseEditor();
            GUI.Label(new Rect(14, 252, 296, 48),
                      "Ship controls are locked while naming a preset. Save or cancel to return.");
            return;
        }
        GUI.Label(new Rect(14, 68, 296, 48),
                  "Save a copy of the current look or load one into the active settings.");
        for (int i = 0; i < Settings.Slots; i++)
        {
            int y = 133 + 58 * i;
            Profile slot = settings.Looks[i];
            GUI.Label(new Rect(14, y, 162, 28), slot == null ? "Empty " + (i + 1) : slot.Name);
            if (GUI.Button(new Rect(179, y, 62, 26), "Save"))
            {
                editing = i;
                draft = slot == null ? "" : slot.Name;
                InputLockManager.SetControlLock(ControlTypes.ALL_SHIP_CONTROLS, EditorLock);
            }
            if (slot != null && GUI.Button(new Rect(247, y, 63, 26), "Load"))
            {
                int old = shaderIndex;
                ApplyLook(Flow.Look.Vivid);
                Bind(slot, true, false);
                if (old != shaderIndex)
                {
                    DisposeFx();
                    shaderName = "pending";
                    failed = false;
                }
                surface.Clear();
                manage = false;
                Flush(true);
            }
        }
        GUI.Label(
            new Rect(14, 437, 296, 65),
            "Changes save automatically on this installation. Preview mode and pitch stay in this flight.");
        if (GUI.Button(new Rect(14, 525, 296, 28), "Save now"))
            Flush(true);
        if (GUI.Button(new Rect(14, 573, 296, 30), "Back to controls"))
            manage = false;
    }
    void ApplyLook(Flow.Look look)
    {
        flow.Apply(look, out gain, out stretch, out plasma, out trail, out quality, out previewLevel);
        glow = wake = streaks = sparks = true;
        surface.WingMode = 1;
        skinGap = flow.Clearance;
        hotspots = flow.Detail;
        retrySurfaceAt = nextScan = 0;
    }
    void SetPreview(bool yes)
    {
        demoPitch = actualPitch = 0;
        preview = yes;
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
        rect.x = Mathf.Clamp(rect.x, 0, Mathf.Max(0, Screen.width - rect.width));
        rect.y = Mathf.Clamp(rect.y, 0, Mathf.Max(0, Screen.height - rect.height));
        rect = GUI.Window(GetInstanceID(), rect, drawWindow, "Emberwake    /    " + Version);
        Track();
        if (!panel)
        {
            CloseEditor();
            Flush();
        }
    }
    void Slider(int y, string label, ref float value, float min, float max, string suffix = "")
    {
        GUI.Label(new Rect(14, y, 145, 23), label + "   " + value.ToString("F2") + suffix);
        value = GUI.HorizontalSlider(new Rect(164, y + 7, 143, 20), value, min, max);
    }
    void Panel(int id)
    {
        if (GUI.Button(new Rect(293, 3, 26, 20), "×"))
            panel = false;
        if (manage)
        {
            Presets();
            GUI.DragWindow(new Rect(0, 0, 285, 23));
            return;
        }
        GUI.Label(new Rect(14, 26, 295, 21), status);
        if (GUI.Button(new Rect(14, 52, 143, 28), off ? "Enable" : "Disable"))
        {
            off = !off;
            if (off)
                SetPreview(false);
        }
        if (GUI.Button(new Rect(164, 52, 146, 28), preview ? "End preview" : "Start preview"))
            SetPreview(!preview);
        if (preview)
        {
            PreviewMode picked =
                (PreviewMode)GUI.Toolbar(new Rect(14, 86, 296, 24), (int)airFlow.Mode, previewModes);
            if (picked != airFlow.Mode)
            {
                airFlow.Mode = picked;
                nextScan = 0;
            }
            GUI.Label(new Rect(14, 115, 145, 23),
                      "Simulated heat   " + Mathf.RoundToInt(previewLevel * 100) + "%");
            previewLevel = GUI.HorizontalSlider(new Rect(165, 122, 142, 18), previewLevel, .05f, 1);
        }
        else
        {
            GUI.Label(new Rect(14, 86, 300, 23),
                      "Live heat   " + Mathf.RoundToInt(level * 100) + "%    /    Surface velocity");
            GUI.Label(new Rect(14, 115, 300, 23), "Direction controls available in preview");
        }
        if (GUI.Button(new Rect(14, 145, 94, 24), "Flight"))
            ApplyLook(Flow.Look.Flight);
        if (GUI.Button(new Rect(114, 145, 94, 24), "Vivid"))
            ApplyLook(Flow.Look.Vivid);
        if (GUI.Button(new Rect(214, 145, 96, 24), "Extreme"))
            ApplyLook(Flow.Look.Extreme);
        glow = GUI.Toggle(new Rect(14, 178, 68, 22), glow, " Glow");
        wake = GUI.Toggle(new Rect(84, 178, 68, 22), wake, " Wake");
        sparks = GUI.Toggle(new Rect(156, 178, 72, 22), sparks, " Sparks");
        streaks = GUI.Toggle(new Rect(230, 178, 82, 22), streaks, " Plasma");
        tunePage = GUI.Toolbar(new Rect(14, 204, 296, 22), tunePage, tuneModes);
        if (tunePage == 0)
        {
            Slider(231, "Intensity", ref gain, .10f, 4);
            Slider(258, "Near length", ref stretch, .35f, 3);
            Slider(285, "Plasma", ref plasma, .10f, 6);
            // A square ramp keeps short trails easy to dial in.
            GUI.Label(new Rect(14, 312, 145, 23),
                      "Trail   " + trail.ToString("F2") + (flow.ResponseWeight > 0 ? " × scale" : " × hull"));
            float dial = Mathf.Sqrt((trail - .5f) / (Flow.MaxTrail - .5f));
            float request = GUI.HorizontalSlider(new Rect(164, 319, 143, 20), dial, 0, 1);
            if (dial != request)
                trail = .5f + request * request * (Flow.MaxTrail - .5f);
        }
        else if (tunePage == 1)
        {
            Slider(231, "Spark speed", ref flow.SparkSpeed, 1, 12, "×");
            Slider(258, "Tail speed", ref flow.TailSpeed, .4f, 2.5f, "×");
            Slider(285, "Bloom", ref flow.Spread, 0, 2.8f);
            Slider(312, "Breakup", ref flow.Breakup, 0, 2);
        }
        else if (tunePage == 2)
        {
            flow.FillEnabled = GUI.Toggle(new Rect(14, 231, 62, 23), flow.FillEnabled, " Fill");
            if (GUI.Button(new Rect(79, 231, 72, 23), "Warm"))
                flow.BlueMix = 0;
            if (GUI.Button(new Rect(155, 231, 74, 23), "Rose"))
                flow.BlueMix = .38f;
            if (GUI.Button(new Rect(233, 231, 77, 23), "Blue"))
                flow.BlueMix = 1;
            Slider(258, "Density", ref flow.FillDensity, 0, 3);
            Slider(285, "Width", ref flow.FillWidth, .55f, 1.6f);
            Slider(312, "Blue mix", ref flow.BlueMix, 0, 1);
        }
        else if (tunePage == 6)
        {
            Slider(231, "Stand-off", ref flow.BowStandOff, .15f, 3, "×");
            Slider(258, "Curvature", ref flow.BowCurve, 0, 2.5f);
            Slider(285, "Thickness", ref flow.BowWidth, .45f, 2.5f, "×");
            Slider(312, "Bow glow", ref flow.BowGain, 0, 3);
        }
        else if (tunePage == 5)
        {
            Slider(231, "Taper", ref flow.Taper, 0, 2);
            Slider(258, "Volume", ref flow.Volume, .5f, 1.65f);
            Slider(285, "Streak width", ref flow.StreakWidth, .5f, 3);
            Slider(312, "Far glow", ref flow.FarGlow, 0, 4);
        }
        else if (tunePage == 4)
        {
            Slider(231, "Skirt", ref flow.SkirtGain, 0, 2.6f);
            Slider(258, "Bulb length", ref flow.BulbLength, 1, 6, "×");
            if (preview && airFlow.Mode == PreviewMode.Nose)
            {
                Slider(285, "Test pitch", ref demoPitch, -85, 85, "°");
                if (GUI.Button(new Rect(14, 312, 94, 23), "Level"))
                    demoPitch = 0;
                if (GUI.Button(new Rect(114, 312, 94, 23), "35°"))
                    demoPitch = 35;
                if (GUI.Button(new Rect(214, 312, 96, 23), "75°"))
                    demoPitch = 75;
            }
            else
            {
                GUI.Label(new Rect(14, 285, 300, 23),
                          preview ? "Select Nose first for a pitch test." : "Following surface velocity");
                GUI.Label(new Rect(14, 312, 300, 23),
                          preview ? "Preview uses simulated heat."
                                  : (active == null ? ""
                                                    : ("Dynamic pressure   " +
                                                       active.dynamicPressurekPa.ToString("F2") + " kPa")));
            }
        }
        else
        {
            Slider(231, "Hull wrap", ref flow.HullGain, 0, 3);
            Slider(258, "Nose wrap", ref flow.WrapGain, 0, 3);
            Slider(285, "Transition", ref flow.SmoothSeconds, 0, .60f, " s");
            Slider(312, "Extra tip", ref flow.ExtraReach, 0, .50f, " × hull");
        }
        quality = GUI.Toolbar(new Rect(14, 343, 296, 23), quality, densities);
        GUI.Label(new Rect(14, 371, 298, 22), submitted + " / " + Flow.Capacity(quality) +
                                                  " particles   ·   " +
                                                  (submitted == 0 ? 0 : flow.PlasmaCount) + " plasma");
        if (tunePage == 4)
            GUI.Label(new Rect(14, 392, 300, 22),
                      flow.Incidence.ToString("F1") + "°   /   Flare " +
                          Mathf.RoundToInt(flow.Opening * 100) + "%   /   Bulb " +
                          (submitted == 0 ? 0 : Mathf.RoundToInt(flow.SkirtReach)) + " m");
        else if (tunePage == 6)
            GUI.Label(new Rect(14, 392, 300, 22), !glow ? "Enable Glow for the bow"
                                                  : submitted == 0 || flow.BowCount == 0
                                                      ? "Bow inactive"
                                                      : ("Front offset   " + flow.BowDistance.ToString("F2") +
                                                         " m   /   " + flow.BowCount + " particles"));
        else if (tunePage == 5)
            GUI.Label(new Rect(14, 392, 300, 22),
                      (submitted == 0 ? 0 : flow.ActiveSparks) + " sparks    /    " +
                          (submitted == 0 ? 0 : Mathf.RoundToInt(flow.PeakReach)) + " m trail target");
        else if (tunePage == 0)
        {
            if (GUI.Button(new Rect(14, 392, 44, 22), "−1"))
                trail = Mathf.Max(.5f, trail - 1);
            if (GUI.Button(new Rect(61, 392, 44, 22), "+1"))
                trail = Mathf.Min(Flow.MaxTrail, trail + 1);
            if (GUI.Button(new Rect(108, 392, 63, 22), "36×"))
                trail = 36;
            if (GUI.Button(new Rect(174, 392, 65, 22), "180×"))
                trail = 180;
            if (GUI.Button(new Rect(242, 392, 68, 22), "360×"))
                trail = 360;
        }
        else if (tunePage == 3)
        {
            if (GUI.Button(new Rect(14, 392, 140, 23), surface.WingMode == 1   ? "Wings   /   Auto"
                                                       : surface.WingMode == 2 ? "Wings   /   Wide"
                                                                               : "Wings   /   Off"))
            {
                surface.WingMode = (surface.WingMode + 1) % 3;
                nextScan = 0;
            }
            GUI.Label(new Rect(162, 392, 151, 23),
                      estimating ? "Estimating"
                      : !glow    ? "Enable Glow"
                                 : (flow.WingPanels + "/" + surface.WingCandidates + " panels · " +
                                    (flow.ModelTip ? "Model" : "Scan")));
        }
        else
            GUI.Label(new Rect(14, 392, 300, 22),
                      tunePage == 2 ? ((submitted == 0 ? 0 : flow.FillCount) + " fill particles    /    " +
                                       (streaks ? "Plasma on" : "Enable Plasma"))
                      : submitted > 0
                          ? (flow.TracedParts + " traced   /   " + flow.EstimatedParts + " estimated")
                          : (used + " parts") + "    /    " +
                                (submitted == 0 ? 0 : Mathf.RoundToInt(flow.PeakReach)) + " m trail target");
        if (tunePage == 6)
            Slider(418, "Flare", ref flow.BowFlare, .25f, 2.5f, "×");
        else if (tunePage == 4)
            Slider(418, "Stretch", ref flow.SkirtLength, 0, 1.65f);
        else if (tunePage == 5)
            Slider(418, "Spark count", ref flow.SparkAmount, 0, 2, "×");
        else
            Slider(418, "Skin gap", ref skinGap, .02f, .60f, " m");
        if (tunePage == 6)
            Slider(445, "Drift", ref flow.BowDrift, 0, 1);
        else if (tunePage == 4)
            Slider(445, "Bow glow", ref flow.BowGain, 0, 3);
        else if (tunePage == 5)
            Slider(445, "Spark reach", ref flow.SparkReach, .25f, 2.5f, "×");
        else if (tunePage == 3)
            Slider(445, "Wing rim", ref flow.WingGain, 0, 2);
        else
            Slider(445, "Hot spots", ref hotspots, 0, 2);
        if (tunePage == 4)
        {
            if (GUI.Button(new Rect(14, 475, 141, 23),
                           flow.Adaptive ? "Geometry   /   On" : "Geometry   /   Off"))
            {
                flow.Adaptive = !flow.Adaptive;
                nextScan = 0;
            }
            GUI.Label(new Rect(165, 475, 150, 23),
                      submitted == 0 ? "Area   —"
                                     : flow.Area.ToString("F1") + " m²  /  " +
                                           Mathf.RoundToInt(flow.ResponseWeight * 100) + "%");
        }
        else
        {
            if (preview && GUI.Button(new Rect(14, 475, 141, 23), "Test correction"))
                flow.motion.TestTurn();
            if (!preview)
                GUI.Label(new Rect(14, 475, 141, 23), "Steering response");
            GUI.Label(new Rect(165, 475, 150, 23),
                      "Surge    " + Mathf.RoundToInt(100 * flow.motion.Strength) + "%");
        }
        string shortName = shaderName.Replace("Legacy Shaders/Particles/", "").Replace("Particles/", "");
        if (GUI.Button(new Rect(14, 505, 296, 25), "Shader  ›  " + shortName))
        {
            DisposeFx();
            shaderIndex = (shaderIndex + 1) % shaders.Length;
            shaderName = "pending";
            failed = false;
            Log.Log(Tag + "requesting next supported shader");
        }
        if (GUI.Button(new Rect(14, 536, 142, 26), "Reset layers"))
        {
            ApplyLook(Flow.Look.Vivid);
            demoPitch = 0;
            airFlow.Reset();
            flow.motion.Reset();
            trackingTurn = false;
            surface.Clear();
            nextScan = 0;
        }
        if (GUI.Button(new Rect(164, 536, 146, 26), "Log snapshot"))
        {
            Log.Log(
                Tag + status + " | " + shaderName + " | preview mode=" + airFlow.Mode +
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
        if (GUI.Button(new Rect(14, 567, 145, 24), "Ultra   /   12×"))
            ApplyLook(Flow.Look.Ultra);
        if (GUI.Button(new Rect(165, 567, 145, 24), "Max   /   90×"))
            ApplyLook(Flow.Look.Max);
        if (GUI.Button(new Rect(14, 596, 108, 24), "My presets"))
            manage = true;
        GUI.Label(new Rect(131, 596, 183, 24), "F7    /    " + saveStatus);
        GUI.DragWindow(new Rect(0, 0, 285, 23));
    }
}
}
