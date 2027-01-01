// Emberwake | MIT. Flight controls share the Ember panel with EmberLaunch.
using System;
using UnityEngine;
namespace Emberwake
{
public sealed partial class EntryDisplay
{
    float wakeStart = 680;
    static readonly string[] tuneModes = { "Light", "Move", "Fill", "Skin", "Flow", "Tail", "Bow", "Layers" };
    static readonly int[] glyphs = { 15, 16, 19, 7, 22, 10, 21, 2 };
    static readonly string[] looks = { "Flight", "Vivid", "Realism", "Extreme", "Ultra 12×", "Max 90×" };
    static readonly Flow.Look[] styles = { Flow.Look.Flight, Flow.Look.Vivid, Flow.Look.Realism,
                                           Flow.Look.Extreme, Flow.Look.Ultra, Flow.Look.Max };
    // Realism defaults to the balanced scan. Restore the original scan on
    // switching to an artist look. Pose controls stay fixed during comparison.
    void RestoreFlightControls()
    {
        flow.ResetPreviewLab();
        nextScan = 0;
    }
    // Stored indices 0..5 deliberately follow the 09H menu order, not the enum.
    // 0.15.3 saved numeric controls without a label. Never infer Realism from them.
    const int Custom = 6;
    int baseLook = 1;
    static readonly string[] modeNames = Array.ConvertAll(styles, look => look.ToString());
    string ActiveLook { get { return baseLook == Custom ? "Custom" : modeNames[baseLook]; } }
    string LookName { get { return baseLook == Custom ? "Custom" : looks[baseLook]; } }
    void SelectLook(Flow.Look look)
    {
        baseLook = Array.IndexOf(styles, look);
        flow.Apply(look, out gain, out stretch, out plasma, out trail, out quality, out previewLevel);
        RestoreFlightControls();
    }
    void BindLayers(Profile p, bool restore)
    {
        if (restore)
        {
            // An empty profile is a new install. A populated legacy slot is an artist look.
            baseLook = p.Values.ContainsKey("Intensity") ? Custom : 1;
            flow.SkirtLight = flow.InteriorLight = flow.NearLight = 1;
        }
        p.Bind("BaseLook", ref baseLook, Custom, restore);
        if (restore)
        {
            flow.Realism = baseLook != Custom && styles[baseLook] == Flow.Look.Realism;
            RestoreFlightControls();
        }
        p.Bind("SkirtLight", ref flow.SkirtLight, 0, 2, restore);
        p.Bind("InteriorLight", ref flow.InteriorLight, 0, 2, restore);
        p.Bind("NearLight", ref flow.NearLight, 0, 2, restore);
    }
    void Info(int y, string value) { Txt(200, y, 398, 26, value, muted, tiny); }
    void Dial(int row, string name, ref float value, float lo, float hi, string unit = "")
    {
        int y = 237 + 35 * row;
        Txt(200, y, 114, 26, name, muted);
        value = Rail(317, y + 1, 150, value, lo, hi);
        Txt(477, y, 120, 26, value.ToString("0.##") + unit, text, bold);
    }
    void Switch(int x, int y, int w, string label, ref bool v)
    {
        if (Btn(x, y, w, 28, label, v, v ? 12 : -1))
            v = !v;
    }
    void Presets()
    {
        Txt(20, 74, 360, 32, "My presets", text, title);
        if (editing >= 0)
        {
            Profile old = settings.Looks[editing];
            Txt(20, 128, 578, 28, old == null ? "Name this look" : "Replace " + old.Name + "?", text, bold);
            draft = GUI.TextField(new Rect(20, 172, 578, 37), draft, 20, field);
            Txt(20, 219, 578, 30, "Use letters, numbers, spaces and . _ - +", muted);
            if (Btn(20, 273, 280, 36, old == null ? "Save preset" : "Replace preset", false, 20, true))
            {
                var slot = new Profile { Name = Settings.Clean(draft) };
                if (slot.Name.Length == 0)
                    slot.Name = "Look " + (editing + 1);
                Bind(slot, false, false);
                settings.Looks[editing] = slot;
                CloseEditor();
                Flush(true);
            }

            if (Btn(318, 273, 280, 36, "Cancel"))
                CloseEditor();
            Txt(20, 326, 578, 30, "Save or cancel to release flight controls.", warm);
            return;
        }
        Txt(20, 114, 578, 30, "Save the current look or load one into your active settings.", muted);
        for (int i = 0; i < Settings.Slots; i++)
        {
            int y = 164 + 62 * i;
            Profile slot = settings.Looks[i];
            Fill(20, y, 580, 54, rail);
            Txt(34, y, 290, 54, slot == null ? "Empty slot " + (i + 1) : slot.Name,
                slot == null ? muted : text, bold);
            if (Btn(335, y + 11, 119, 32, "Save", false, 20, false, !settings.Protected))
            {
                editing = i;
                draft = slot == null ? "" : slot.Name;
                InputLockManager.SetControlLock(ControlTypes.ALL_SHIP_CONTROLS, EditorLock);
            }
            if (Btn(463, y + 11, 124, 32, "Load", false, 13, false, slot != null))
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

        Txt(20, 493, 580, 32, settings.Protected
            ? "Check settings.ini and its backup before restarting KSP."
            : "Settings save locally. Preview direction and angles are temporary.", muted);
        WriteStatus(20,528,580);
        if (Btn(20, 564, 278, 40, "Save now", false, 20, false, !settings.Protected))
            Flush(true);
        if (Btn(310, 564, 290, 40, "Back to controls", false, 14, true))
            manage = false;
    }
    bool fineTune;
    float demoSlip;
    void WriteStatus(int x, int y, int w)
    {
        bool warn = settings.Protected || saveStatus == "Save failed" || saveStatus == "Study unreadable";
        Txt(x, y, w, 28, settings.Protected ? "Read only" : saveStatus, warn ? warm : accent, tiny);
    }
    void Quick()
    {
        Fill(20,245,580,1,line);
        Txt(20,256,205,26,"Reentry effects",text,bold);
        string source = flow.Realism ? (preview
            ? "   /   Simulated skin " + Mathf.RoundToInt(flow.PreviewKelvin) + " K"
            : "   /   Live KSP skin") : "";
        Txt(227,256,373,26,LookName + source,muted,tiny);
        gain=Slider(20,297,575,"Intensity",gain,.1f,4,"0.##'×'");
        plasma=Slider(20,337,575,"Plasma",plasma,.1f,6,"0.##'×'");
        float dial = Mathf.Sqrt((trail-.5f)/(Flow.MaxTrail-.5f));
        Txt(20,377,112,24,"Trail length",muted);
        float request=Rail(132,377,333,dial,0,1);
        if(request!=dial) trail=.5f+request*request*(Flow.MaxTrail-.5f);
        Txt(475,377,125,24,trail.ToString("0.#")+(flow.ResponseWeight>0?" × scale":" × hull"),text,bold);
        Txt(20,417,112,24,"Wake starts",muted);
        float trigger=Rail(132,417,333,wakeStart,400,2000);
        if(trigger!=wakeStart) wakeStart=Mathf.RoundToInt(trigger/10)*10;
        Txt(475,417,125,24,wakeStart.ToString("0")+" m/s",text,bold);
        Txt(20,462,165,30,"Particle budget",muted);
        for(int i=0;i<4;i++)
            if(Btn(186+i*105,462,99,31,densities[i],quality==i)) quality=i;
        Txt(20,503,578,23,submitted+" / "+Flow.Capacity(quality)+" particles in use",muted,tiny);
        Fill(20,545,580,1,line);
        Txt(20,552,580,28,"Fine tuning",text,bold);
        if(Btn(20,589,144,38,"Wing geometry")) { tunePage=3; fineTune=true; }
        if(Btn(172,589,133,38,"Bow optics")) { tunePage=6; fineTune=true; }
        WriteStatus(435,552,165);
        if(Btn(315,589,112,38,"Layers")) { tunePage=7; fineTune=true; }
        if(Btn(435,589,165,38,"Save now",false,20,true,!settings.Protected)) Flush(true);
    }
    void Panel(int id)
    {
        Header(620, 650, "Emberwake", "0.16.0");
        if (!manage && Btn(299,11,105,33,fineTune?"Quick view":"Fine tune",fineTune)) fineTune=!fineTune;
        if (Btn(415, 11, 147, 33, manage ? "Controls" : "My presets", manage, 20))
        {
            CloseEditor();
            manage = !manage;
        }
        if (Btn(573, 11, 33, 33, "X"))
        {
            panel = false;
            return;
        }
        if (manage)
        {
            Presets();
            return;
        }
        Txt(20, 68, 284, 33, status, off ? warm : text, bold);
        if (Btn(309, 68, 110, 33, off ? "Enable" : "Disable"))
        {
            off = !off;
            if (off)
                SetPreview(false);
        }
        if (Btn(427, 68, 173, 33, preview ? "End preview" : "Start preview", false, preview ? 4 : 3, true))
            SetPreview(!preview);
        if (preview)
        {
            for (int i = 0; i < 3; i++)
                if (Btn(20 + 96 * i, 110, 92, 30, previewModes[i], i == (int)airFlow.Mode))
                {
                    airFlow.Mode = (PreviewMode)i;
                    nextScan = 0;
                }
            Txt(319, 110, 115, 30, (flow.StudyA ? "Gas   " : "Heat   ") + Mathf.RoundToInt(previewLevel * 100) + "%", muted);
            previewLevel = Rail(434, 113, 166, previewLevel, .05f, 1);
        }
        else
        {
            Txt(20, 110, 580, 30,
                (flow.StudyA ? "Live gas   " : "Live heat   ") + Mathf.RoundToInt(level * 100) +
                    "%    /    " + (flow.Realism ? "Realism    /    " : "") + "Surface velocity",
                muted);
        }
        for (int i = 0; i < styles.Length; i++)
            if (Btn(20 + 97 * i, 154, 95, 32, looks[i], baseLook == i))
                ApplyLook(styles[i]);
        Switch(20, 197, 137, "Glow", ref glow);
        Switch(166, 197, 137, "Wake", ref wake);
        Switch(312, 197, 137, "Sparks", ref sparks);
        Switch(458, 197, 142, "Plasma", ref streaks);
        if (!fineTune) { Quick(); return; }
        for (int i = 0; i < tuneModes.Length; i++)
            if (Tab(20, 238 + 38 * i, 158, 38, tuneModes[i], glyphs[i], i == tunePage))
                tunePage = i;
        if (tunePage == 0)
        {
            Dial(0, "Intensity", ref gain, .10f, 4);
            Dial(1, "Near length", ref stretch, .35f, 3);
            Dial(2, "Plasma", ref plasma, .10f, 6);
            float dial = Mathf.Sqrt((trail - .5f) / (Flow.MaxTrail - .5f));
            Txt(200, 342, 105, 26, "Trail", muted);
            float request = Rail(317, 343, 150, dial, 0, 1);
            Txt(477, 342, 120, 26,
                trail.ToString("0.##") + (flow.ResponseWeight > 0 ? " x scale" : " x hull"), text, bold);
            if (dial != request)
                trail = .5f + request * request * (Flow.MaxTrail - .5f);
        }
        else if (tunePage == 1)
        {
            Dial(0, "Spark speed", ref flow.SparkSpeed, 1, 12, "×");
            Dial(1, "Tail speed", ref flow.TailSpeed, .4f, 2.5f, "×");
            Dial(2, "Bloom", ref flow.Spread, 0, 2.8f);
            Dial(3, "Breakup", ref flow.Breakup, 0, 2);
        }
        else if (tunePage == 2)
        {
            Switch(200, 236, 88, "Fill", ref flow.FillEnabled);
            if (Btn(296, 236, 94, 28, "Warm"))
                flow.BlueMix = 0;
            if (Btn(398, 236, 94, 28, "Rose"))
                flow.BlueMix = .38f;
            if (Btn(500, 236, 94, 28, "Blue"))
                flow.BlueMix = 1;
            Dial(1, "Density", ref flow.FillDensity, 0, 3);
            Dial(2, "Width", ref flow.FillWidth, .55f, 1.6f);
            Dial(3, "Blue mix", ref flow.BlueMix, 0, 1);
        }
        else if (tunePage == 7)
        {
            Txt(200, 238, 398, 26, "Layer brightness", text, bold);
            Dial(1, "Skirt", ref flow.SkirtLight, 0, 2, "×");
            Dial(2, "Interior", ref flow.InteriorLight, 0, 2, "×");
            Dial(3, "Near wake", ref flow.NearLight, 0, 2, "×");
        }
        else if (tunePage == 6)
        {
            Dial(0, "Stand-off", ref flow.BowStandOff, .15f, 3, "×");
            Dial(1, "Curvature", ref flow.BowCurve, 0, 2.5f);
            Dial(2, "Thickness", ref flow.BowWidth, .45f, 2.5f, "×");
            Dial(3, "Bow glow", ref flow.BowGain, 0, 3);
        }
        else if (tunePage == 5)
        {
            Dial(0, "Taper", ref flow.Taper, 0, 2);
            Dial(1, "Volume", ref flow.Volume, .5f, 1.65f);
            Dial(2, "Streak width", ref flow.StreakWidth, .5f, 3);
            Dial(3, "Far glow", ref flow.FarGlow, 0, 4);
        }
        else if (tunePage == 4)
        {
            Dial(0, "Skirt", ref flow.SkirtGain, 0, 2.6f);
            Dial(1, "Bulb length", ref flow.BulbLength, 1, 6, "×");
            if (preview && airFlow.Mode == PreviewMode.Nose)
            {
                Dial(2, "Test pitch", ref demoPitch, -85, 85, "°");
                if (Btn(200, 342, 126, 28, "Level"))
                    demoPitch = 0;
                if (Btn(334, 342, 126, 28, "35°"))
                    demoPitch = 35;
                if (Btn(468, 342, 126, 28, "75°"))
                    demoPitch = 75;
            }
            else
            {
                Info(306, preview ? "Select Nose first for a pitch test." : "Following surface velocity");
                Info(342, preview ? "Preview uses simulated heat."
                                  : (active == null ? ""
                                                    : ("Dynamic pressure   " +
                                                       active.dynamicPressurekPa.ToString("F2") + " kPa")));
            }
        }
        else
        {
            Dial(0, "Hull wrap", ref flow.HullGain, 0, 3);
            Dial(1, "Nose wrap", ref flow.WrapGain, 0, 3);
            Dial(2, "Transition", ref flow.SmoothSeconds, 0, .60f, " s");
            Dial(3, "Extra tip", ref flow.ExtraReach, 0, .50f, " × hull");
        }

        if (tunePage == 7)
        {
            Fill(200, 383, 398, 1, line);
            Txt(200, 388, 398, 26, "Skirt and interior use Plasma.", streaks ? muted : warm, tiny);
            Txt(200, 412, 398, 26, "Interior also adjusts the diffuse fill.", muted, tiny);
            Txt(200, 436, 398, 26, "Near wake controls the original Wake.", wake ? muted : warm, tiny);
            if (flow.Realism && preview)
            {
                Txt(200, 460, 114, 26, "Test skin", muted);
                flow.PreviewKelvin = Rail(317, 461, 150, flow.PreviewKelvin, 600, 2800);
                Txt(477, 460, 120, 26, Mathf.RoundToInt(flow.PreviewKelvin) + " K", text, bold);
            }
            else if (flow.Realism)
                Info(460, "Glow follows each part’s skin temperature.");
        }
        else if (tunePage == 6)
        {
            Dial(4, "Flare", ref flow.BowFlare, .25f, 2.5f, "x");
            Dial(5, "Drift", ref flow.BowDrift, 0, 1);
            if(Btn(200,449,168,30,bowAfterAlpha?"After transparency":"Final frame",bowAfterAlpha))
                bowAfterAlpha=!bowAfterAlpha;
            Txt(378,449,220,30,!glow ? "Enable Glow for the bow"
                      : submitted == 0 || flow.BowCount == 0
                          ? "Bow inactive"
                          : "Offset " + flow.BowDistance.ToString("F2") + " m   /   " +
                                flow.BowCount + " particles",muted,tiny);
        }
        else if (tunePage == 4)
        {
            Dial(4, "Stretch", ref flow.SkirtLength, 0, 1.65f);
            Dial(5, "Bow glow", ref flow.BowGain, 0, 3);
            if (preview && airFlow.Mode == PreviewMode.Nose)
            {
                float previous = demoSlip;
                Dial(6, "Test sideslip", ref demoSlip, -5, 5, "°");
                if (demoSlip != previous) nextScan = 0;
            }
            else
                Info(451, flow.Incidence.ToString("F1") + "°   /   Flare " +
                          Mathf.RoundToInt(flow.Opening * 100) + "%   /   Bulb " +
                          (submitted == 0 ? 0 : Mathf.RoundToInt(flow.SkirtReach)) + " m");
        }
        else if (tunePage == 5)
        {
            Dial(4, "Spark count", ref flow.SparkAmount, 0, 2, "x");
            Dial(5, "Spark reach", ref flow.SparkReach, .25f, 2.5f, "x");
            Info(451, (submitted == 0 ? 0 : flow.ActiveSparks) + " sparks   /   " +
                          (submitted == 0 ? 0 : Mathf.RoundToInt(flow.PeakReach)) + " m trail target");
        }
        else
        {
            Dial(4, "Skin gap", ref skinGap, .02f, .60f, " m");
            if (tunePage == 3)
            {
                Dial(5, "Wing rim", ref flow.WingGain, 0, 2);
                if (Btn(200, 449, 160, 30,
                        "Wings  /  " + (surface.WingMode == 1   ? "Auto"
                                        : surface.WingMode == 2 ? "Wide"
                                                                : "Off")))
                {
                    surface.WingMode = (surface.WingMode + 1) % 3;
                    nextScan = 0;
                }
                Txt(370, 449, 228, 30,
                    estimating ? "Estimating"
                    : !glow    ? "Enable Glow"
                               : flow.WingPanels + "/" + surface.WingCandidates + " panels   /   " +
                                     (flow.ModelTip ? "Model" : "Scan"),
                    muted, tiny);
            }
            else
            {
                Dial(5, "Hot spots", ref hotspots, 0, 2);
                if (tunePage == 0)
                {
                    if (Btn(200, 449, 70, 30, "-1"))
                        trail = Mathf.Max(.5f, trail - 1);
                    if (Btn(280, 449, 70, 30, "+1"))
                        trail = Mathf.Min(Flow.MaxTrail, trail + 1);
                    if (Btn(360, 449, 70, 30, "36x"))
                        trail = 36;
                    if (Btn(440, 449, 70, 30, "180x"))
                        trail = 180;
                    if (Btn(520, 449, 74, 30, "360x"))
                        trail = 360;
                }
                else
                    Info(451, tunePage == 2
                                  ? (submitted == 0 ? 0 : flow.FillCount) + " fill particles   /   " +
                                        (streaks ? "Plasma on" : "Enable Plasma")
                              : submitted > 0
                                  ? flow.TracedParts + " traced   /   " + flow.EstimatedParts + " estimated"
                                  : used + " parts");
            }
        }
        if (tunePage == 0)
        {
            Txt(200, 495, 116, 28, "Wake starts", muted);
            float trigger = Rail(317, 497, 150, wakeStart, 400, 2000);
            if (trigger != wakeStart) wakeStart = Mathf.RoundToInt(trigger / 10) * 10;
            Txt(478, 495, 120, 28, wakeStart.ToString("0") + " m/s", text, bold);
        }
        else if (tunePage == 4)
        {
            if (Btn(200, 495, 177, 32, "Geometry  /  " + (flow.Adaptive ? "On" : "Off"), flow.Adaptive))
            {
                flow.Adaptive = !flow.Adaptive;
                nextScan = 0;
            }
            Txt(385, 495, 211, 32,
                submitted == 0 ? "Area unavailable"
                               : flow.Area.ToString("F1") + " m²   /   " +
                                     Mathf.RoundToInt(flow.ResponseWeight * 100) + "%",
                muted);
        }
        else if (tunePage == 7)
        {
            Info(495, "Base preset   /   " + LookName);
        }
        else if (!BowControl())
        {
            if (Btn(200, 495, 177, 32, "Test correction", false, 16, false, preview))
                flow.motion.TestTurn();
            Txt(385, 495, 210, 32, "Surge   " + Mathf.RoundToInt(100 * flow.motion.Strength) + "%", muted);
        }
        Fill(20, 550, 580, 1, line);
        for (int i = 0; i < 4; i++)
            if (Btn(20 + 75 * i, 561, 71, 30, densities[i], quality == i))
                quality = i;
        Txt(328, 561, 272, 30,
            submitted + " / " + Flow.Capacity(quality) + " particles   ·   " +
                (submitted == 0 ? 0 : flow.PlasmaCount) + " plasma",
            muted, tiny);
        string shortName = shaderName.Replace("Legacy Shaders/Particles/", "").Replace("Particles/", "");
        if (Btn(20, 603, 211, 30, "Shader  /  " + shortName))
        {
            DisposeFx();
            shaderIndex = (shaderIndex + 1) % shaders.Length;
            shaderName = "pending";
            failed = false;
        }
        if (Btn(239, 603, 120, 30, "Reset layers"))
        {
            ApplyLook(Flow.Look.Vivid);
            demoPitch = 0;
            airFlow.Reset();
            flow.motion.Reset();
            trackingTurn = false;
            surface.Clear();
            nextScan = 0;
        }
        if (Btn(367, 603, 131, 30, "Log snapshot"))
            Snapshot();
        WriteStatus(506,604,107);
    }
}
}
