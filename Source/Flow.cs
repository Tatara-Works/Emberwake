// Emberwake 0.16.0 | MIT. All units in the flow frame are metres.
// +Z points downwind. This file has no Unity dependencies.
using System;
namespace Emberwake
{
internal struct V
{
    public float x, y, z;
    public V(float x, float y, float z)
    {
        this.x = x;
        this.y = y;
        this.z = z;
    }
    public static V operator +(V a, V b) { return new V(a.x + b.x, a.y + b.y, a.z + b.z); }
    public static V operator -(V a, V b) { return new V(a.x - b.x, a.y - b.y, a.z - b.z); }
    public static V operator *(V a, float b) { return new V(a.x * b, a.y * b, a.z * b); }
    public float Dot(V b) { return x * b.x + y * b.y + z * b.z; }
    public bool Within(float max) { return Math.Abs(x) <= max && Math.Abs(y) <= max && Math.Abs(z) <= max; }
}

internal enum PreviewMode
{
    Auto,
    Nose,
    Tail
}
internal enum AirSource
{
    Flight,
    Nose,
    Tail
}

internal sealed class Airflow
{
    public PreviewMode Mode;
    public AirSource Source { get; private set; }
    bool tracking;
    // Auto uses opposite surface velocity once rolling. Hysteresis keeps
    // low-speed velocity noise out of a stationary preview.
    public V Resolve(bool preview, double speed, V velocityUnit, V nose)
    {
        bool reliable = velocityUnit.Within(1.01f) && Math.Abs(velocityUnit.Dot(velocityUnit) - 1) < .01f;
        tracking = reliable && speed >= (tracking ? 12 : 25);
        if (!preview || (Mode == PreviewMode.Auto && tracking))
        {
            Source = AirSource.Flight;
            return velocityUnit * (-1);
        }
        Source = Mode == PreviewMode.Tail ? AirSource.Tail : AirSource.Nose;
        return Source == AirSource.Tail ? nose : nose * (-1);
    }
    public void Reset()
    {
        Mode = PreviewMode.Auto;
        tracking = false;
    }
}

internal static class Heat
{
    public static float Sat(float f) { return Math.Max(0, Math.Min(1, f)); }
    static float Ease(float f)
    {
        f = Sat(f);
        return f * f * (3 - 2 * f);
    }
    // One threshold for all directions of flight. Move the rise and onset
    // together while keeping density attenuation and the high-speed response.
    public static float Global(double speed, double density, double mach, float start)
    {
        if (!(start >= 400 && start <= 2000 && speed > start && speed < 100000 && density > 0 &&
              density < 200 && mach > 0 && mach < 1000))
            return 0;
        float ramp = Ease((float)((speed - start) / (.24 * start)));
        float onset = .41f * Ease((float)Math.Sqrt(density / .055)) *
                      (1 - Ease((float)((speed - Math.Max(1250, 1.25 * start)) / 450)));
        return ramp * Math.Max(onset, Level(speed, density, mach));
    }
    // Artistic response to a convective heating proxy. No forces, temperatures or resources changed.
    public static float Level(double speed, double density, double mach)
    {
        if (!(speed > 550 && speed < 100000 && density > 0 && density < 200 && mach > 2 && mach < 1000))
            return 0;
        double v = speed / 2200;
        double q = Math.Sqrt(density / .01) * v * v * v;
        return Ease((float)((Math.Sqrt(q) - .20) / 1.0)) * Ease((float)((mach - 2) / 2.0)) *
               Ease((float)((speed - 550) / 650));
    }
}

// A part is approximated by its oriented aerodynamic bounds. For approximately
// circular stacks use capped cylinders to avoid square corners on heat shields.
internal struct Solid
{
    public V c, x, y, z, r;
    public bool round;
    public Solid(V centre, V right, V up, V forward, V half)
    {
        c = centre;
        x = right;
        y = up;
        z = forward;
        r = half;
        round = Math.Min(r.x, r.z) > .78f * Math.Max(r.x, r.z);
    }
    public bool Valid
    {
        get {
            return c.Within(150) && r.Within(60) && r.x > .0005f && r.y > .0005f && r.z > .0005f &&
                   x.Within(1.01f) && y.Within(1.01f) && z.Within(1.01f) && Math.Abs(x.Dot(x) - 1) < .01f &&
                   Math.Abs(y.Dot(y) - 1) < .01f && Math.Abs(z.Dot(z) - 1) < .01f;
        }
    }
    float Ext(float a, float b, float d)
    {
        a *= r.x;
        b *= r.y;
        d *= r.z;
        return Math.Abs(b) + (round ? (float)Math.Sqrt(a * a + d * d) : Math.Abs(a) + Math.Abs(d));
    }
    public float Project(V axis) { return Ext(x.Dot(axis), y.Dot(axis), z.Dot(axis)); }
    public float Width
    {
        get {
            return Ext(x.x, y.x, z.x);
        }
    }
    public float Height
    {
        get {
            return Ext(x.y, y.y, z.y);
        }
    }
    public float HalfLength
    {
        get {
            return Ext(x.z, y.z, z.z);
        }
    }
    static bool Slab(float p, float d, float limit, ref float lo, ref float hi)
    {
        if (Math.Abs(d) < 1e-6f)
            return Math.Abs(p) <= limit;
        float a = (-limit - p) / d, b = (limit - p) / d;
        lo = Math.Max(lo, Math.Min(a, b));
        hi = Math.Min(hi, Math.Max(a, b));
        return lo <= hi;
    }
    public float Front(float u, float v)
    {
        // Starting plane at the part centre helps precision on tall stacks.
        V p = new V(u - c.x, v - c.y, 0);
        float a = p.Dot(x), b = p.Dot(y), d = p.Dot(z), lo = -120, hi = 120;
        if (!Slab(b, y.z, r.y, ref lo, ref hi))
            return Flow.Miss;
        if (!round)
        {
            if (!Slab(a, x.z, r.x, ref lo, ref hi) || !Slab(d, z.z, r.z, ref lo, ref hi))
                return Flow.Miss;
        }
        else
        {
            a /= r.x;
            d /= r.z;
            float dx = x.z / r.x, dz = z.z / r.z;
            float A = dx * dx + dz * dz, B = a * dx + d * dz, C = a * a + d * d - 1;
            if (A < 1e-12f)
            {
                if (C > 0)
                    return Flow.Miss;
            }
            else
            {
                float disc = B * B - A * C;
                if (disc < 0)
                    return Flow.Miss;
                float s = (float)Math.Sqrt(disc);
                lo = Math.Max(lo, (-B - s) / A);
                hi = Math.Min(hi, (-B + s) / A);
                if (lo > hi)
                    return Flow.Miss;
            }
        }
        return c.z + lo;
    }
}

internal struct Site
{
    public V p, normal;
    public int seed, path, lastPath, owner;
    public float light, pathMix, width;
    public Site(V p, V n, int seed, int source = -1)
    {
        owner = source;
        this.p = p;
        normal = n;
        this.seed = seed;
        width = 0;
        light = 1;
        pathMix = 1;
        lastPath = path = -1;
    }
}
internal struct Dot
{
    public V p, rgb;
    public float size, alpha;
}
// A callback lets the plug-in supply collider intersections, while tests
// supply analytic profiles independent of Unity or KSP.
internal interface ISurface
{
    bool Select(int index, Solid bounds, int cells);
    float Front(float x, float y);
    float Rear { get; }
}

internal interface IVisualTip
{
    bool TryTip(Solid[] shapes, int count, V front, float spacing, float length, out V tip);
}
internal sealed partial class Flow
{
    const int Fine = 37, SideMax = Fine + 2;
    public bool HasSurface { get; private set; }
    public int TracedParts { get; private set; }
    public int EstimatedParts { get; private set; }
    public const float Miss = 1000;
    public const int MaxParts = 512, MaxDots = 18000;
    public int Limit { get; private set; }
    public int PlasmaCount { get; private set; }
    public float Aft { get; private set; }
    public float HullLength { get; private set; }
    public float PeakReach { get; private set; }
    V centre;
    readonly Sections sections = new Sections();
    public readonly Response motion = new Response();
    // The direction-change pulse is short-lived. This separate, sustained
    // response follows the control axis relative to the air, including slip.
    const int Sectors = 32;
    readonly Site[] shoulders = new Site[Sectors];
    readonly SiteTrack shoulderTrack = new SiteTrack(Sectors, Sectors, true);
    public float SkirtGain = 1;
    public float Incidence { get; private set; }
    public float Loading { get; private set; }
    public int SkirtCount { get; private set; }
    public float Opening { get; private set; }
    V bias;
    float unit, retained;
    public void ResetLoad()
    {
        incidenceBlend = Loading = retained = Incidence = Opening = 0;
        bias = new V();
        guideForward = new V();
    }
    public void AdvanceLoad(float dt, V forward, float q, bool preview, float heat)
    {
        if (!(dt > 0 && dt <= .1f))
            return;
        if (!(heat >= 0 && heat <= 1) || !forward.Within(1.01f) ||
            Math.Abs(forward.Dot(forward) - 1) > .025f || SkinCount == 0)
        {
            ResetLoad();
            return;
        }
        guideForward = forward;
        float sine = Heat.Sat((float)Math.Sqrt(forward.x * forward.x + forward.y * forward.y));
        Incidence = (float)Math.Asin(sine) * 57.29578f;
        // Delay the opening and recovery across inputs, without changing
        // the low-incidence solution or the measured angle in the panel.
        float targetBlend = Smooth((Incidence - 23) / 39f);
        incidenceBlend += (targetBlend - incidenceBlend) *
                          (1 - (float)Math.Exp(-dt * (targetBlend > incidenceBlend ? 8 : 5)));
        if (targetBlend == 0 && incidenceBlend < .001f)
            incidenceBlend = 0;
        float angle = Smooth((sine - .05234f) / .635f);
        float pressure = preview ? Heat.Sat(heat) : q > 0 && q < 1e7f ? q / (q + 3.5f) : 0;
        // Circle-equivalent projected area divided by the projected box.
        // Radius is already filtered across scans, so fading cells cannot
        // cause a sudden spike when an elevon changes its sampled footprint.
        float coverage = Heat.Sat(.785398f * Radius * Radius / Math.Max(.0001f, WidthRadius * WidthRadius));
        float target = angle * (.66f + .34f * Smooth(coverage / .6f)) * (.53f + .47f * pressure);
        float steering = target;
        float baseLoad = Detachment * (.40f + .21f * pressure);
        target += baseLoad * (1 - target);
        float rise = 1 - (float)Math.Exp(-(target > Loading ? 11f : 6.5f) * dt);
        Loading += (target - Loading) * rise;
        bias = bias + (new V(-forward.x, -forward.y, 0) * (steering / Math.Max(.12f, sine)) - bias) * rise;
        retained += (Loading - retained) * (1 - (float)Math.Exp(-5 * dt));
        if (Loading < .0001f && retained < .0001f && angle == 0)
        {
            Loading = retained = 0;
            bias = new V();
        }
    }
    // Only the windward cap of the existing samples contributes to the
    // apex. Averaging the front face keeps broad heat shields centred.
    public enum Look
    {
        Flight,
        Vivid,
        Extreme,
        Ultra,
        Max,
        Realism
    }
    // Private 08J visual model. No field in this class is a calibrated radiance.
    public bool Realism;

    // 08K. A display pass is applied once, after the companion scan and fit.
    // Every pass uses the same sites and the same particle budget. Never use
    // a geometry/wing switch to hide a highlight in a comparison.
    public enum Pass { Reference, Soft, NoSurface, NoLines, FillOnly, SurfaceOnly, GasOnly }
    public Pass LightPass = Pass.Soft;

    void Attenuate(int begin, int end, float multiplier)
    {
        for (int i = begin; i < end; ++i) dots[i].alpha *= multiplier;
    }

    void FinishLight(int skinEnd, int bowStart, int plasmaStart, float heat)
    {
        int endFill = Count - FarCount, startFill = endFill - FillCount;
        int startLines = plasmaStart + SkirtCount;
        switch (LightPass)
        {
            case Pass.Reference: return;
            case Pass.NoSurface:
                Attenuate(0, skinEnd, 0);
                Attenuate(bowStart, plasmaStart, 0);
                return;
            case Pass.NoLines:
                Attenuate(startLines, startFill, 0);
                return;
            case Pass.FillOnly:
                Attenuate(0, startFill, 0);
                Attenuate(endFill, Count, 0);
                return;
            case Pass.SurfaceOnly:
            case Pass.GasOnly:
            case Pass.Soft: break;
            default: return;
        }
        // Artistic exposure controls. Fade partial heating smoothly. Do not
        // move, recolor or brighten the clouds behind the vehicle.
        float mix = Smooth((heat - .24f) / .48f);
        float surfaceMix = thermal ? 1 : mix;
        if (surfaceMix <= 0) return;
        Attenuate(0, skinEnd, 1 - .55f * surfaceMix);
        Attenuate(bowStart, bowStart + BowCount, 1 - .56f * mix);
        Attenuate(bowStart + BowCount, plasmaStart - HullCount, 1 - .48f * surfaceMix);
        Attenuate(plasmaStart - HullCount, plasmaStart, 1 - .74f * surfaceMix);
        int strandStart = startLines + SheetCount;
        float inv = 1 / Math.Max(.05f, .22f * bodyLength);
        for (int i = startLines; i < startFill; ++i)
        {
            float x = (dots[i].p.z - Aft) * inv;
            if (x >= 1) continue;
            float cut = i < strandStart ? .57f : .76f;
            dots[i].alpha *= 1 - cut * mix * (1 - Smooth(x));
        }
    }
    public float NearLight = 1, SkirtLight = 1, InteriorLight = 1;

    public float EntryHeat(double speed, double density, double mach, float start)
    {
        if (!Realism)
            return Heat.Global(speed, density, mach, start);
        // Keep the configured onset and the existing sqrt(rho)*V^3 proxy.
        // Omit the purely artistic early-ascent glow floor. Preview bypasses both.
        if (!(start >= 400 && start <= 2000 && speed > start))
            return 0;
        return Smooth((float)((speed - start) / (.24 * start))) * Heat.Level(speed, density, mach);
    }

    // Apply gains after layer generation so a dimmer layer doesn't buy extra
    // particles for a different layer. Positions and the common cap survive.
    void ScaleLight(int first, float factor)
    {
        if (factor == 1) return;
        for (int i = first; i < Count; ++i)
            dots[i].alpha = Heat.Sat(dots[i].alpha * factor);
    }
    // Apply only rendering settings. Keep steering, live telemetry, and the
    // selected preview pose intact for comparisons at exactly the same angle.
    public void Apply(Look look, out float intensity, out float nearLength, out float plasma, out float trail,
                      out int quality, out float previewHeat)
    {
        ResetFill();
        ResetTail();
        Realism = look == Look.Realism;
        NearLight = SkirtLight = InteriorLight = 1;
        balanceValid = false;
        BowGain = BowStandOff = BowCurve = BowWidth = BowFlare = 1;
        BowDrift = 0;
        WingGain = 1;
        previewHeat = .84f;
        if (look == Look.Ultra || look == Look.Max)
        {
            bool ultra = look == Look.Ultra;
            HullGain = WrapGain = SkirtGain = SkirtLength = 1;
            ExtraReach = 0;
            SmoothSeconds = .16f;
            SparkSpeed = ultra ? 1.69f : 4.5f;
            TailSpeed = ultra ? 1.65f : 1;
            Spread = 1;
            Breakup = ultra ? .62f : 1;
            quality = ultra ? 2 : 3;
            Clearance = .12f;
            Detail = ultra ? 1.47f : 1;
            plasma = ultra ? 6 : 2.2f;
            trail = ultra ? 12 : 90;
            intensity = ultra ? 1.18f : 1;
            nearLength = ultra ? 2 : 1;
            previewHeat = ultra ? .88f : .84f;
            return;
        }
        intensity = 3.23f;
        nearLength = 1.88f;
        plasma = 3.73f;
        trail = 180;
        quality = 3;
        Clearance = .40f;
        Detail = 1.46f;
        SparkSpeed = 7.17f;
        TailSpeed = 1.48f;
        Spread = 1.80f;
        Breakup = .97f;
        FillDensity = 2;
        FillWidth = 1.04f;
        BlueMix = .81f;
        HullGain = 1.73f;
        WrapGain = 2;
        SmoothSeconds = .35f;
        ExtraReach = .05f;
        SkirtGain = 1.8f;
        SkirtLength = 1;
        BulbLength = 1.35f;
        Taper = 1.45f;
        Volume = .90f;
        StreakWidth = 2;
        FarGlow = 1.43f;
        SparkAmount = 1.03f;
        SparkReach = 1.90f;
        if (look == Look.Flight || Realism)
        {
            quality = 2;
            intensity = 1.62f;
            nearLength = 1.40f;
            plasma = 2.55f;
            trail = 90;
            FillDensity = 1.2f;
            BlueMix = .48f;
            WrapGain = 1.30f;
            HullGain = 1.22f;
            ExtraReach = 0;
            Clearance = .15f;
            Detail = 1;
            SkirtGain = 1.25f;
            Spread = 1.22f;
            StreakWidth = 1.24f;
            FarGlow = 1;
            SparkAmount = .62f;
            SparkReach = 1.20f;
            BowStandOff = .73f;
            BowWidth = .88f;
            BowDrift = .24f;
            if (Realism)
            {
                // Let the exposed leading edges and interior read through the shell.
                intensity = 1.33f;
                nearLength = 1.10f;
                plasma = 2.32f;
                trail = 9;
                SkirtLight = .18f;
                InteriorLight = 1.08f;
                NearLight = .46f;
                SkirtGain = .82f;
                SkirtLength = .65f;
                BulbLength = 1;
                Taper = .90f;
                Spread = .35f;
                Breakup = .72f;
                StreakWidth = 1;
                FillDensity = 1.48f;
                FillWidth = 1.0f;
                BlueMix = .35f;
                SparkAmount = .10f;
                SparkReach = .64f;
                BowGain = .48f;
                BowStandOff = .55f;
                BowWidth = .73f;
                BowDrift = .10f;
                Detail = .55f;
                TailSpeed = 1.08f;
            }
        }
        else if (look == Look.Extreme)
        {
            trail = MaxTrail;
            plasma = 4.25f;
            nearLength = 2.25f;
            SkirtGain = 2.3f;
            SkirtLength = 1.18f;
            BulbLength = 2;
            Taper = 1.65f;
            Spread = 2.25f;
            SparkAmount = 1.6f;
            SparkSpeed = 9;
            StreakWidth = 2.5f;
            FarGlow = 2;
            BowGain = 1.22f;
            BowStandOff = 1.72f;
            BowCurve = 1.55f;
            BowFlare = 1.35f;
            BowDrift = .84f;
        }
    }
    public float BowStandOff = 1, BowCurve = 1, BowWidth = 1, BowFlare = 1, BowDrift;
    public float BowDistance { get; private set; }
    // Smooth waves across the projected face can reinforce or cancel,
    // so bright patches can merge without stepping through a fixed sequence.
    float BowLight(V p, float scale)
    {
        if (BowDrift <= 0)
            return 1;
        V r = (p - apex) * (1f / Math.Max(Step, scale));
        float t = TailClock;
        float a = Sin(4.7f * r.x + 6.1f * r.y - 2.2f * t + .7f * Sin(t * .91f));
        float b = Sin(5.8f * r.x - 4.4f * r.y + 3.05f * t + .55f * r.z);
        float c = Sin(2.6f * r.x + 3.1f * r.y - 1.64f * t + 1.4f * bias.Dot(r));
        return 1 + BowDrift * (.40f * a + .31f * b + .23f * c);
    }
    public float BowGain;
    public int BowCount { get; private set; }
    V apex, fromApex, toApex;
    void MeasureApex()
    {
        float z = Miss;
        V sum = new V();
        int n = 0;
        int total = SkinCount + wings.Count + HullSites + WrapSites;
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < total; i++)
            {
                int k = i - SkinCount;
                V p = k < 0                         ? skin[i].p
                      : k < wings.Count             ? wings.sites[k].p
                      : k < wings.Count + HullSites ? hull[k - wings.Count].p
                                                    : wrap[k - wings.Count - HullSites].p;
                if (pass == 0)
                    z = Math.Min(z, p.z);
                else if (p.z <= z + .12f * Step)
                {
                    sum = sum + p;
                    n++;
                }
            }
        apex = sum * (1f / Math.Max(1, n));
        apex.z = z;
    }
    void DrawBow(int quality, float heat, float gain, V hot, V tint, float view)
    {
        if (BowGain <= 0 || heat <= .25f || RimCount == 0)
            return;
        int available = Limit - Count;
        int budget = Math.Min(quality >= 3   ? 1100
                              : quality == 2 ? 760
                              : quality == 1 ? 360
                                             : 110,
                              available / 5);
        if (budget < 48)
            return;
        int before = Count;
        float scale = Math.Min(unit, Math.Max(Step, Math.Min(HullLength, WidthRadius * 2)));
        float gap = BowStandOff * Math.Min(2.25f, Math.Max(.46f * Step, scale * (.068f + .096f * Loading)));
        if (section.weight > 0)
        {
            float gapByShape =
                BowStandOff *
                Math.Min(2.25f, Math.Max(.46f * Step, section.diameter *
                                                          (.044f + .061f * section.blunt + .048f * Loading)));
            gap += section.weight * (gapByShape - gap);
        }
        if (CapsuleWeight>0) gap=Capsule.Gap(gap,section.diameter,BowStandOff,CapsuleWeight);
        BowDistance = gap;
        float energy = BowGain * Smooth((heat - .25f) / .60f) * Math.Min(1.42f, (float)Math.Sqrt(gain)) *
                       (.34f + .66f * view) * (.44f + .55f * Loading);
        energy *= 1 + section.weight * (.35f + .30f * section.blunt);
        V bright = Mix(hot, new V(1, .92f, .80f), .76f * heat);
        int lanes = budget >= 640 ? 24 : budget >= 240 ? 16 : 8;
        int rows = (budget - 2) / lanes;
        V tip = apex - new V(0, 0, gap);
        float roundness = section.weight * Smooth(section.blunt / .55f) * Heat.Sat(BowCurve);
        float front = energy * BowLight(tip, scale) * (1 - .86f * roundness);
        Add(tip, Math.Max(Step * 1.7f, gap * 1.14f) * BowWidth, bright, front * .43f);
        Add(tip, Math.Max(Step * 3.4f, gap * 2.15f) * BowWidth, hot, front * .18f);
        for (int i = 0; i < lanes; i++)
        {
            Site s = shoulders[(i * Sectors + lanes / 2) / lanes];
            V delta = s.p - apex;
            float arc = (float)Math.Sqrt(delta.Dot(delta));
            if (arc < .44f * Step)
                continue;
            float seed = Noise(450 + i);
            float ds = arc / rows;
            float diameter = Math.Min(7, Math.Max(3.25f * ds, BowWidth * Math.Max(2.3f * Step, 1.32f * gap)));
            V outwards = s.normal;
            for (int j = 0; j < rows; j++)
            {
                float u = (j + .15f + .70f * seed) / rows;
                float bend = (float)Math.Sqrt(u * (2 - u));
                V p = apex + delta * u + outwards * (gap * bend * (.83f + .50f * u) * BowFlare);
                // With curvature at zero the cap is a straight interpolation.
                float profile = Heat.Sat(1 - u + BowCurve * u * (1 - u * u));
                // Ease the forward slope into the measured shoulder. A wide
                // face gets a rounded cap instead of lines meeting in a cusp.
                if (section.weight > 0)
                    p.z -= roundness * delta.z * u * (1 - u);
                p.z -= gap * profile + .06f * arc * (4 * u * (1 - u)) * Loading * BowCurve;

                float widen = 1 + .53f * u;
                float light = energy * (16f / lanes) * (ds / diameter) * (.32f + .68f * Smooth(5 * u)) *
                              (1 - .76f * Smooth(u)) * (1 + .22f * outwards.Dot(bias));
                Add(p, diameter * widen, Mix(bright, tint, .12f + .61f * u),
                    light * .45f * BowLight(p, scale));
            }
        }
        BowCount = Count - before;
    }
    void MeasureShoulders()
    {
        // Use the air-facing perimeter, including visible procedural wing
        // tips that extend beyond the collision shape. The angular slots
        // survive resampling even if the winning edge changes.
        for (int i = 0; i < Sectors; i++)
        {
            float a = i * (6.2831853f / Sectors);
            V axis = new V((float)Math.Cos(a), Sin(a), 0);
            float best = -10000;
            V source = centre;
            for (int k = 0; k < RimCount + wings.Count; k++)
            {
                V p = k < RimCount ? rim[k].p : wings.sites[k - RimCount].p;
                V rel = p - centre;
                float score = rel.Dot(axis) - .80f * Math.Abs(rel.x * axis.y - rel.y * axis.x);
                if (score > best)
                {
                    best = score;
                    source = p;
                }
            }
            shoulders[i] = new Site(source, axis, i);
        }
    }
    // The shoulder is anchored to the craft. Only stretch the downstream
    // side of the flare, using the same coordinate for shell and strands.
    public float BulbLength = 1, Taper = 1, Volume = 1, StreakWidth = 1, FarGlow = 1, SparkAmount = 1,
                 SparkReach = 1;
    public void ResetTail()
    {
        BulbLength = Taper = Volume = StreakWidth = FarGlow = SparkAmount = SparkReach = 1;
    }
    float taperScale = 1;
    // 08G N2 960 updates. Spanwise sigma of the squared positive temperature
    // excess, in metres on the reference hull, at 0.25, 0.50 and 1.00 L.
    // The *relative* growth is a shape guide only. No plasma density or colour
    // is inferred from it. See reference/ for the extraction and sensitivity.
    public V GuideRight = new V();
    V guideForward, pitchNormal;
    float guideWeight, guideHalf, guideEnd, invBody, downwash;
    public float ShapeWeight { get { return guideWeight; } }
    void PrepareGuide(float heat)
    {
        guideWeight = LowWeight = 0;
        if (!Realism || WingPanels < 2 || bodyLength < .5f || guideForward.z >= 0 ||
            !GuideRight.Within(1.01f) || Math.Abs(GuideRight.Dot(GuideRight)-1) > .025f ||
            Math.Abs(GuideRight.z) >= .34f) return;
        // Remain perpendicular to projected right even at nonzero slip. The
        // supplied right is independent of the optional B centering pass.
        float norm = (float)Math.Sqrt(GuideRight.x*GuideRight.x + GuideRight.y*GuideRight.y);
        pitchNormal = new V(GuideRight.y/norm, -GuideRight.x/norm, 0);
        float sine = pitchNormal.Dot(guideForward);
        float angle = (float)Math.Asin(Heat.Sat(Math.Abs(sine))) * 57.29578f;
        // Fade back to ordinary geometry outside the pitched-flight sweep,
        // especially when the vessel is side-on during a tumble.
        guideWeight = Smooth((angle - 5) * .1f) * (1 - Smooth((angle - 35) / 20)) *
                      (1 - Smooth((Math.Abs(GuideRight.z)-.09f)*4)) *
                      Smooth((heat - .30f) / .35f) * (1 - section.weight);
        if (StudyZ && angle < 15) SetLowWing(angle, heat);
        if (guideWeight <= 0) return;
        float lo = Heat.Sat((25 - angle) * .10f);
        float hi = Heat.Sat((angle - 25) * .10f);
        float quarter = 3.963f + (3.605f - 3.963f) * lo + (4.435f - 3.963f) * hi;
        guideHalf = (4.636f + (4.285f - 4.636f) * lo + (5.166f - 4.636f) * hi) / quarter - 1;
        guideEnd = (5.843f + (5.455f - 5.843f) * lo + (6.444f - 5.843f) * hi) / quarter - 1;
        invBody = 1 / bodyLength;
        if (StudyY) SetNearTable(sine,lo,hi);
        downwash = Math.Min(.45f * bodyLength, 1.65f * WidthRadius) * sine;
    }
    // Study 06: the projected nose was pulling detached light upward.
    // Relax only the detached plume toward the aft end, without translating
    // the hull or setting its height equal to any CFD centroid.
    void RelaxDetached(int first)
    {
        if (guideWeight <= 0) return;
        for (int i=first; i<Count; ++i)
        {
            V p = dots[i].p;
            if (p.z <= Aft) continue;
            float u = Smooth((p.z - Aft) * invBody / .92f);
            float h = (p - centre).Dot(pitchNormal);
            float relax = downwash + h * (h * downwash > 0 ? .18f : .07f);
            V q = p - pitchNormal * (relax * guideWeight * u);
            if (StudyY) q = NearPosition(p,q,(p.z-Aft)*invBody);
            if (Math.Abs(q.x) <= 300 && Math.Abs(q.y) <= 300) dots[i].p = q;
        }
    }
    // Retain each strand's local origin, lateral motion and steering. Ramp
    // through the measured region, then smoothly relinquish the extra spread.
    float Growth(float distance)
    {
        float x = distance * invBody;
        if (x <= .25f || x >= 2.25f) return 0;
        float delta = x < .5f ? guideHalf * Smooth(4 * (x - .25f)) :
                      guideHalf + (guideEnd - guideHalf) * Smooth(2 * (x - .5f));
        return delta * (1 - Smooth(.8f * (x - 1)));
    }
    float TaperTime(float t) { return t <= 1.25f ? t : 1.25f + (t - 1.25f) / taperScale; }
    float At(float t) { return Opening * (1 + (retained - Loading) * .68f * Heat.Sat(t)); }
    // The opening distance depends on the vessel, independent of trail
    // length. Nearby particles first turn out, then return toward the axis.
    V Deflect(V p, Site s, float factor)
    {
        if (Opening == 0)
            return p;
        // Lift outgoing filaments from the exposed shoulder on receding
        // surfaces. Keep the aft plane as the origin for attached flow.
        float start = Aft;
        if (section.weight > 0)
            start -= Detachment * Math.Min(section.diameter, Math.Max(0, Aft - s.p.z));
        if (p.z <= start)
            return p;
        float t = TaperTime((p.z - start) / (unit * stretchFactor));
        if (t >= 28)
            return p;
        float response = At(t) * factor;
        V radial = s.p - centre;
        radial.z = 0;
        float expansion = Smooth(t / 1.25f) * (1 - Smooth((t - 1.25f) / 3.5f));
        float relax = Smooth((t - 1.45f) / 2.9f) * (1 - Smooth((t - 13) / 15));
        if (guideWeight > 0)
        {
            float x = (p.z - start) * invBody;
            float w = guideWeight * (1 - Smooth((x - 1) * .8f));
            // Ease the artist flare out of the first hull length. The
            // downstream expansion comes from the N2 width ratios instead.
            expansion += w * (.38f * Smooth(x * 4) + 2.25f * Growth(p.z - start) - expansion);
            relax *= 1 - w;
        }
        V vector = radial * .39f + s.normal * (unit * .37f);
        p = p + vector * (expansion * response);
        V offset = p - centre;
        offset.z = 0;
        return p - offset * (Heat.Sat(.84f * relax * response));
    }
    // The skirt is swept from the individual release locations of the
    // wing and hull. Store its positions so fill follows those same folds,
    // including any part of the skirt forming upstream of the aft plane.
    const int RingRows = 72, MaxInterior = 1800;
    readonly V[] skirtSurface = new V[Sectors * RingRows];
    int ringLanes, ringRows;
    public int InteriorCount { get; private set; }
    public float SkirtReach { get; private set; }
    public float TrailLength { get; private set; }
    float incidenceBlend, stretchFactor = 1, bodyLength, fromBody, toBody;
    public float SkirtLength = 1;
    static float InverseDigits(int index, int radix)
    {
        float value = 0, place = 1f / radix;
        while (index > 0)
        {
            value += place * (index % radix);
            index /= radix;
            place /= radix;
        }
        return value;
    }
    // A fixed low-discrepancy distribution keeps the early samples in
    // place when quality or the remaining particle budget changes.
    static readonly V[] interiorSeeds = Seeds();
    static V[] Seeds()
    {
        var seeds = new V[MaxInterior];
        for (int i = 0; i < seeds.Length; i++)
            seeds[i] = new V(InverseDigits(i + 1, 2), InverseDigits(i + 1, 3), InverseDigits(i + 1, 5));
        return seeds;
    }
    // Offset successive lanes so their axial samples do not line up as
    // bright rings when a steep skirt is stretched across many metres.
    static float RowOffset(int lane)
    {
        float phase = .5f + lane * .618034f;
        return .04f + .92f * (phase - (int)phase);
    }
    V FromLane(int lane, float u)
    {
        float f = Math.Min(ringRows - 1, Math.Max(0, u * ringRows - RowOffset(lane)));
        int row = Math.Min(ringRows - 2, (int)f);
        int at = lane * RingRows + row;
        V a = skirtSurface[at];
        return a + (skirtSurface[at + 1] - a) * (f - row);
    }
    void DrawInterior(int budget, float fast, float power, V tint, float cool, float view)
    {
        if (budget < 24 || ringRows < 2 || ringLanes < 1 || !FillEnabled || FillDensity <= 0)
            return;
        int before = Count;
        float span = Math.Max(1, (SkirtReach - bulbExtra) / unit);
        float energy = power * FillDensity * fillBlend * Heat.Sat(Opening * 1.35f) * (.035f + .965f * view);
        float size = Math.Min(8, Math.Max(.10f, unit * (.77f + .17f * Opening) * Volume));
        float light =
            energy * .012f * (1100f / budget) * Math.Min(2, span / 6f) * Math.Min(1.6f, unit / size);
        V amber = Mix(tint, new V(1, .62f, .38f), .31f);
        V rose = Mix(amber, new V(1, .20f, .45f), Heat.Sat(cool * 1.6f));
        V fog = Mix(rose, new V(.22f, .47f, 1), Smooth((cool - .32f) / .68f));
        for (int i = 0; i < budget; i++)
        {
            V seed = interiorSeeds[i];
            float u = .024f + .905f * seed.y;
            float sector = seed.x * ringLanes;
            int a = (int)sector;
            V p = FromLane(a, u), q = FromLane((a + 1) % ringLanes, u);
            V edge = p + (q - p) * (sector - a);
            float phase = seed.x * 6.2831853f;
            float roll = Sin(fast * 5.4f - 17 * u + 3 * phase);
            float flutter = Sin(fast * 10.8f - 34 * u + 7 * phase);
            float r = (float)Math.Sqrt(.028f + .925f * seed.z);
            r = Math.Min(.985f, r * (1 + .044f * roll + .020f * flutter) * (.36f + .64f * FillWidth) *
                                    (1 + (Volume - 1) * .55f));
            // Interpolate toward the wake centre behind the hull. Where
            // the skirt starts near the nose, this sweeps the inner face
            // downstream with the incline of the craft.
            V axis = centre;
            axis.z = Math.Max(Aft, edge.z);
            if (motion.HasBend && edge.z > Aft)
                axis = axis + motion.Delayed(.092f * (edge.z - Aft) / unit) * (unit * .15f);
            V pos = axis + (edge - axis) * r;
            float fade = Smooth(u / .19f) * (1 - Smooth((u - .50f) / .43f));
            float ripple = 1 + Math.Min(1.5f, Breakup) * (.235f * roll + .118f * flutter);
            float alpha = light * fade * ripple * (.63f + .68f * r);
            float width = size * (.75f + .24f * Smooth(u / .28f) + .06f * roll);
            if (bulbExtra > 0 && pos.z > Aft)
            {
                float stretch = bulbExtra / (SkirtReach - bulbExtra) * Smooth((u - .28f) / .45f);
                width *= 1 + .14f * stretch;
                alpha *= 1 + .23f * stretch;
            }
            Add(pos, width, Mix(amber, fog, .22f + .67f * u + .09f * roll), alpha, bulbExtra > 0);
        }
        InteriorCount = Count - before;
        FillCount += InteriorCount;
    }
    float bulbExtra;
    void DrawSkirt(int budget, float fast, float strength, V core, V tint, float reach, float view,
                   float target)
    {
        if (budget < 48 || Opening <= 0 || RimCount == 0)
            return;
        int before = Count;
        int lanes = budget >= 1024 ? 32 : budget >= 448 ? 24 : budget >= 192 ? 16 : 8;
        int rows = Math.Min(RingRows, budget / lanes);
        float end = Math.Min(reach, unit * (1.25f + 4f * taperScale) * stretchFactor);
        if (end < .05f)
            return;
        // Reserve a narrow streak beyond the taper, even for short trail settings.
        bulbExtra = Math.Min(.75f * Math.Max(0, target - end), end * Math.Max(0, BulbLength - 1));
        SkirtReach = end + bulbExtra;
        ringRows = rows;
        ringLanes = lanes;
        float gain = strength * (.12f + .88f * view);
        for (int i = 0; i < lanes; i++)
        {
            Site s = shoulders[(i * Sectors + lanes / 2) / lanes];
            V radial = s.p - centre;
            radial.z = 0;
            V axis = s.normal;
            V tangent = new V(-axis.y, axis.x, 0);
            // Let the flare originate at a receding edge. If a body stays
            // wide, delay it until the aft end instead of inflating the skin.
            s.p.z += (Aft - s.p.z) * section.weight * (1 - section.turn);
            float near = Math.Max(0, Aft - s.p.z), length = end + near;
            float phase = i * 6.2831853f / lanes;
            float density = 1 + .07f * axis.Dot(bias);
            var ripple = new Oscillator(fast * 8 + phase * 3, -13, rows);
            var wave = new Oscillator(fast * 12 + phase * 5, -21, rows);
            for (int j = 0; j < rows; j++)
            {
                float u = (j + RowOffset(i)) / rows;
                float z = length * (.38f * u + .62f * u * u);
                float t = TaperTime(Math.Max(0, z - near) / (unit * stretchFactor));
                float k = ripple.Next(), m = wave.Next();
                float open = At(t);
                float rise = Heat.Sat(z / (Math.Min(unit * 1.56f * stretchFactor, end * .43f) +
                                           (.66f - .55f * Detachment) * near));
                rise = rise * (2 - rise);
                float along = Heat.Sat((t - 1.19f) / 4f);
                float fall = Smooth(along);
                // Blend toward a straighter taper without introducing a corner
                // at maximum girth or a hard stop at the far end.
                fall += (along - fall) * Math.Min(.80f, taperScale - 1) * Smooth(along * 6) *
                        Smooth((1 - along) * 6);
                float flare = rise * (1 - fall);
                float radius = unit * open * flare * (.81f + .09f * k + .04f * m);
                V p = centre + radial * (1 - .89f * fall) + axis * (radius + .22f * Step) +
                      tangent * (radius * .062f * m) + bias * (.12f * unit * flare);
                p.z = s.p.z + z;
                if (t > 0 && motion.HasBend)
                    p = p + motion.Delayed(.092f * t) * (unit * .19f * Smooth(t));
                float dz = length * (.38f + 1.24f * u) / rows;
                float cap = 8, compensation = 1;
                float blend = 0;
                if (bulbExtra > 0)
                {
                    // Leave the leading shoulder alone. Use the same remapping
                    // for the sampled fill and its shell. Its derivative gives
                    // the local row spacing, keeping sparse rows overlapped.
                    float x = Heat.Sat(((z - near) / end - .14f) / .86f);
                    p.z += bulbExtra * x * x * (2 - x);
                    float dilation = bulbExtra * x * (4 - 3 * x) / (.86f * end);
                    dz *= 1 + dilation;
                    cap += Math.Min(16, 2.2f * dilation);
                    compensation = 1 / (1 + .55f * dilation);
                    blend = Smooth(x) * Math.Min(1, bulbExtra / end);
                }
                skirtSurface[i * RingRows + j] = p;
                float diameter =
                    Math.Min(cap, Math.Max(3.35f * dz,
                                           Math.Max(2.7f * Step, unit * (.30f + .39f * rise + .15f * fall)) *
                                               (1 + .08f * k)));
                float shoulder = .22f + Math.Min(.16f, .16f * (taperScale - 1));
                float fade = 1 - Smooth((z - near - end * shoulder) / ((1 - shoulder) * end));
                float energy = gain * open * density * (dz / diameter) * (20f / lanes) *
                               (.38f + .62f * rise) * fade * (.20f + .044f * k + .036f * m);
                V colour = Mix(core, tint, .36f + .38f * rise + .20f * fall);
                if (blend > 0)
                    colour = Mix(colour, new V(.72f, .22f, .65f), blend * BlueMix);
                Add(p, diameter, colour, energy * compensation, bulbExtra > 0);
            }
        }
        SkirtCount = Count - before;
    }
    public float Clearance = .12f;
    public bool FollowSkin = true;
    public float Detail = 1;
    public float SparkSpeed = 4.5f, TailSpeed = 1, Spread = 1, Breakup = 1;
    public float SparkClock { get; private set; }
    public float TailClock { get; private set; }
    bool clocksRunning;
    public void AdvanceVisuals(float dt)
    {
        if (!(dt > 0 && dt <= .1f))
            return;
        balanceAge += dt;
        if (balanceValid)
        {
            // Move continuously between the lower-rate diagnostic samples.
            float amount = 1 - (float)Math.Exp(-dt * 3);
            for (int j = 0; j < Stations; j++)
                shifts[j] += (targets[j] - shifts[j]) * amount;
        }
        AdvanceGeometry(dt);
        clocksRunning = true;
        SparkClock += dt * SparkSpeed;
        TailClock += dt * TailSpeed * (1 + .48f * motion.Strength);
    }
    // Each unshadowed cell supplies projected area to one or more outer
    // paths. Aggregate contributions once per geometry refresh.
    const int Channels = 4 * Fine;
    readonly Site[] outlets = new Site[Channels], feeds = new Site[Channels];
    readonly float[] flux = new float[Channels], weights = new float[Fine * Fine];
    public int FeedCount { get; private set; }
    public int ExposedCells { get; private set; }
    public int SheetCount { get; private set; }
    public float WidthRadius { get; private set; }
    public int ActiveSparks { get; private set; }
    public int LongStrands { get; private set; }
    public int Highlights { get; private set; }
    readonly float[] rear = new float[SideMax * SideMax];
    readonly Site[] origins = new Site[18];
    public static int Capacity(int quality)
    {
        return quality <= 0 ? 3200 : quality == 1 ? 6400 : quality == 2 ? 12000 : MaxDots;
    }
    public readonly Solid[] shapes = new Solid[MaxParts];
    public readonly Dot[] dots = new Dot[MaxDots];
    readonly float[] depth = new float[SideMax * SideMax];
    readonly float[] patch = new float[SideMax * SideMax];
    readonly Site[] skin = new Site[Fine * Fine], rim = new Site[Fine * Fine];
    public int SkinCount, RimCount, Count;
    public float Step, Radius;
    readonly SiteTrack faceTrack = new SiteTrack(Fine * Fine, SideMax *SideMax);
    readonly SiteTrack rimTrack = new SiteTrack(Fine * Fine, SideMax *SideMax);
    readonly SiteTrack outletTrack = new SiteTrack(Channels, Channels);
    readonly SiteTrack anchorTrack = new SiteTrack(18, 18, true);
    readonly SiteTrack wrapTrack = new SiteTrack(WrapMax, WrapMax);
    float elapsed, duration;
    V fromCentre, toCentre;
    float fromRadius, toRadius, fromLength, toLength, fromAft, toAft, fromStep, toStep, fromWidth, toWidth;
    public float SmoothSeconds = .16f;
    public bool Changing
    {
        get {
            return duration > 0;
        }
    }
    // A windward cell counts once even when many parts share the same ray.
    // Measure before site blending, so fading samples cannot inflate area.
    struct Section
    {
        public float area, diameter, compact, blunt, turn, weight;
        public static Section Blend(Section a, Section b, float t)
        {
            return new Section { area = a.area + (b.area - a.area) * t,
                                 diameter = a.diameter + (b.diameter - a.diameter) * t,
                                 compact = a.compact + (b.compact - a.compact) * t,
                                 blunt = a.blunt + (b.blunt - a.blunt) * t,
                                 turn = a.turn + (b.turn - a.turn) * t,
                                 weight = a.weight + (b.weight - a.weight) * t };
        }
    }
    Section section, beforeSection, afterSection;
    readonly float[] lastHit = new float[SideMax * SideMax];
    public bool Adaptive = true;
    public float Area
    {
        get {
            return section.area;
        }
    }
    public float Bluntness
    {
        get {
            return section.blunt;
        }
    }
    public float Separation
    {
        get {
            return section.turn;
        }
    }
    // This correction fades out continuously on swept or sparse silhouettes.
    // The incidence response and asymmetric steering remain independent.
    float Detachment
    {
        get {
            return section.weight * section.blunt * (.09f + .91f * section.turn);
        }
    }
    float fillBlend;
    float persistence = 1, emission = 1;
    public void Atmosphere(double speed, double density, bool preview)
    {
        if (!preview) Compare(false);
        simulatingSkin = preview;
        RealismSpeed = preview ? PreviewSpeed : speed>=0 && speed<100000 ? (float)speed : 0;
        if (!(RealismSpeed>=0 && RealismSpeed<100000)) RealismSpeed=ReferenceSpeed;
        persistence = emission = 1;
        if (preview || !(speed > 0 && speed < 100000 && density > 0 && density < 200))
            return;
        // Relative kinetic energy flux and an artistic afterglow lifetime.
        // Bounded even across atmospheric transitions or large time steps.
        double v = speed / 2200, rho = density / .01;
        emission = (float)Math.Max(.55, Math.Min(1.4, Math.Pow(rho * v * v * v, .15)));
        persistence = (float)Math.Max(.6, Math.Min(1.5, v * Math.Pow(2 / (1 + rho), .18)));
    }
    public float TipSuppression
    {
        get {
            return section.compact;
        }
    }
    public float ResponseWeight
    {
        get {
            return section.weight;
        }
    }
    void MeasureSection(int n)
    {
        int stride = n + 2, count = 0;
        float min = Miss, sx = 0, sy = 0, xx = 0, yy = 0, xy = 0;
        for (int j = 1; j <= n; j++)
            for (int i = 1; i <= n; i++)
            {
                float z = depth[j * stride + i];
                if (z == Miss)
                    continue;
                count++;
                min = Math.Min(min, z);
                float x = i - (n + 1) * .5f, y = j - (n + 1) * .5f;
                sx += x;
                sy += y;
                xx += x * x;
                yy += y * y;
                xy += x * y;
            }
        if (count == 0)
            return;
        section.area = count * Step * Step;
        float d = section.diameter = 2 * (float)Math.Sqrt(section.area / Math.PI);
        xx = (xx - sx * sx / count) / count + 1f / 12;
        yy = (yy - sy * sy / count) / count + 1f / 12;
        xy = (xy - sx * sy / count) / count;
        // The determinant normalizes for elongation under modest pitch.
        // Include each grid cell's own moment. The polar term then rolls
        // corrections off toward very thin side views. Both ignore roll.
        float polar = Heat.Sat(count / (6.2831853f * (xx + yy)));
        float compact =
            Heat.Sat(count / (12.566371f * (float)Math.Sqrt(Math.Max(.0001f, xx * yy - xy * xy))));
        float front = 0, release = 0;
        for (int j = 1; j <= n; j++)
            for (int i = 1; i <= n; i++)
            {
                int k = j * stride + i;
                if (depth[k] == Miss)
                    continue;
                // Area growth close to the first contact estimates bluntness.
                // Early termination of outer rays estimates shoulder separation.
                float rise = 1 - Smooth(((depth[k] - min) / d - .045f) / .32f);
                front += rise;
                float retreat = Smooth((Aft - lastHit[k]) / (.32f * d));
                release += rise * retreat * (1 - Smooth(((lastHit[k] - min) / d - .25f) / .55f));
            }
        section.blunt = front / count;
        section.turn = Smooth(release / count / .58f);
        section.turn = Math.Max(section.turn, 1 - Smooth((HullLength / d - .20f) / .85f));
        if (Adaptive)
        {
            // Foreshortening can make the same rounded footprint elongated.
            // Fade the wake correction in a side view without reintroducing
            // a hull-length tip just because the projection got longer.
            float samples = Smooth((count - 16) / 56f);
            section.compact = Smooth((compact - .88f) / .065f) * samples;
            section.weight = Smooth((compact - .88f) / .08f) * Smooth((polar - .34f) / .36f) * samples;
        }
    }
    public void Scan(int parts, ISurface surface = null, bool transition = false, V vesselAxis = default(V))
    {
        bool ease = transition && SmoothSeconds > .001f && SkinCount > 0 && RimCount > 0 &&
                    HasSurface == (surface != null);
        float lateral = CraftRight.x * CraftRight.x + CraftRight.y * CraftRight.y;
        bool usable = CraftRight.Within(1.01f) && lateral > .25f &&
                      Math.Abs(CraftRight.Dot(CraftRight) - 1) < .025f;
        V nextAxis = usable ? new V(CraftRight.x, CraftRight.y, 0) * (1 / (float)Math.Sqrt(lateral)) : new V();
        if (!ease || !usable || !canBalance || nextAxis.Dot(balanceAxis) < .96f)
            balanceValid = false;
        canBalance = usable;
        balanceAxis = nextAxis;
        if (ease)
        {
            faceTrack.Save(skin, SkinCount);
            rimTrack.Save(rim, RimCount);
            outletTrack.Save(feeds, FeedCount);
            shoulderTrack.Save(shoulders, Sectors);
            anchorTrack.Save(origins, origins.Length);
            pairedTrack.Save(paired, paired.Length);
            wingTrack.Save(wings.sites, wings.Count);
            hullTrack.Save(hull, HullSites);
            wrapTrack.Save(wrap, WrapSites);
            beforeSection = section;
            fromApex = apex;
            fromCentre = centre;
            fromRadius = Radius;
            fromLength = HullLength;
            fromBody = bodyLength;
            fromStep = Step;
            fromAft = Aft;
            fromWidth = WidthRadius;
            sections.Save();
        }
        elapsed = duration = 0;
        wings.Count = wings.Visible = 0;
        HullSites = 0;
        ModelTip = false;
        TipExtension = 0;
        WrapSites = 0;
        section = new Section();
        Measure(parts, surface, vesselAxis);
        if (RimCount > 0)
        {
            MeasureShoulders();
            MeasureApex();
        }
        else
            ResetLoad();
        for (int i = 0; i < FeedCount; i++)
            feeds[i].light = Load(feeds[i]);
        for (int i = 0; i < SkinCount; i++)
            skin[i].light = .64f + .48f * weights[i];
        if (!ease || SkinCount == 0 || RimCount == 0 || Step > fromStep * 1.35f || Step < fromStep * .74f)
            return;
        afterSection = section;
        toApex = apex;
        toCentre = centre;
        toRadius = Radius;
        toLength = HullLength;
        toBody = bodyLength;
        toStep = Step;
        toAft = Aft;
        toWidth = WidthRadius;
        duration = SmoothSeconds;
        SkinCount = faceTrack.Target(skin, SkinCount);
        RimCount = rimTrack.Target(rim, RimCount);
        FeedCount = outletTrack.Target(feeds, FeedCount);
        shoulderTrack.Target(shoulders, Sectors);
        anchorTrack.Target(origins, origins.Length);
        pairedTrack.Target(paired, paired.Length);
        wings.Count = wingTrack.Target(wings.sites, wings.Count);
        HullSites = hullTrack.Target(hull, HullSites);
        WrapSites = wrapTrack.Target(wrap, WrapSites);
        sections.Target();
        SetBounds(0);
    }
    void SetBounds(float t)
    {
        section = Section.Blend(beforeSection, afterSection, t);
        apex = fromApex + (toApex - fromApex) * t;
        centre = fromCentre + (toCentre - fromCentre) * t;
        Radius = fromRadius + (toRadius - fromRadius) * t;
        Step = fromStep + (toStep - fromStep) * t;
        HullLength = fromLength + (toLength - fromLength) * t;
        bodyLength = fromBody + (toBody - fromBody) * t;
        Aft = fromAft + (toAft - fromAft) * t;
        WidthRadius = fromWidth + (toWidth - fromWidth) * t;
    }
    void AdvanceGeometry(float dt)
    {
        if (!Changing)
            return;
        elapsed += dt;
        float t = Heat.Sat(elapsed / duration);
        // A quick pickup with a soft stop. Repeated scans continue from
        // the displayed position rather than restarting at the last target.
        float u = t * (1 + t * (1 - t));
        if (t >= 1)
        {
            u = 1;
            duration = 0;
        }
        SetBounds(u);
        SkinCount = faceTrack.Show(skin, u);
        RimCount = rimTrack.Show(rim, u);
        FeedCount = outletTrack.Show(feeds, u);
        shoulderTrack.Show(shoulders, u);
        anchorTrack.Show(origins, u);
        pairedTrack.Show(paired, u);
        wings.Count = wingTrack.Show(wings.sites, u);
        HullSites = hullTrack.Show(hull, u);
        WrapSites = wrapTrack.Show(wrap, u);
        sections.Show(u);
    }
    // The full hull uses the unsmoothed section limits. The separate guidance
    // surface intentionally anticipates shoulders, so never use it for the skin.
    const int Bands = 65, Edges = 4, Samples = 7, BaseKeys = Bands * Edges * Samples, BridgeRows = 32,
              HullKeys = BaseKeys + BridgeRows * 8 + 1;
    readonly Site[] hull = new Site[HullKeys];
    readonly SiteTrack hullTrack = new SiteTrack(HullKeys, HullKeys);
    readonly V[] edgeBuffer = new V[Fine];
    readonly int[] edgeSourceIndex = new int[Fine];
    public float HullGain = 0, ExtraReach = 0;
    public int HullSites { get; private set; }
    public int HullCount { get; private set; }
    public bool ModelTip { get; private set; }
    public float TipExtension { get; private set; }
    static V Outward(int d) { return d < 2 ? new V(d == 0 ? 1 : -1, 0, 0) : new V(0, d == 2 ? 1 : -1, 0); }
    void BuildHull(int grid, int parts, ISurface surface)
    {
        float dz = HullLength / (Bands - 1);
        V first = new V();
        int firstBand = -1, frontPart = -1;
        float minX = Miss, minY = Miss, maxX = -Miss, maxY = -Miss;
        for (int band = 0; band < Bands; band++)
        {
            for (int edge = 0; edge < Edges; edge++)
            {
                int n = 0;
                for (int col = 0; col < grid; col++)
                {
                    V point;
                    if (!sections.Edge(band, edge, col, out point))
                        continue;
                    edgeSourceIndex[n] = sections.Owner(band, edge, col);
                    if (firstBand < 0) frontPart = edgeSourceIndex[n];
                    edgeBuffer[n++] = point;
                    if (firstBand < 0)
                        firstBand = band;
                    if (band == firstBand)
                    {
                        minX = Math.Min(minX, point.x);
                        maxX = Math.Max(maxX, point.x);
                        minY = Math.Min(minY, point.y);
                        maxY = Math.Max(maxY, point.y);
                    }
                }
                if (n == 0)
                    continue;
                int count = Math.Min(n, Samples);
                V dir = Outward(edge);
                // Spread samples from edge to edge. Cache identities by section
                // and direction so moving control surfaces keep the 0.6 handoff.
                for (int j = 0; j < count; j++)
                {
                    int q = count == 1 ? 0 : (j * (n - 1) + (count - 1) / 2) / (count - 1);
                    int slot = count == 1 ? Samples / 2 : (j * (Samples - 1) + (count - 1) / 2) / (count - 1);
                    V p = edgeBuffer[q];
                    float spacing = Step * Math.Max(1, (float)n / count);
                    Site s = new Site(p, dir, (band * Edges + edge) * Samples + slot, edgeSourceIndex[q]);
                    s.width = Math.Max(dz, spacing);
                    s.light =
                        (.62f + .38f * Heat.Sat(n / 4f)) * Heat.Sat(dz / Step) * Heat.Sat(spacing / s.width);
                    hull[HullSites++] = s;
                }
            }
        }
        if (firstBand < 0)
            return;
        first = new V(.5f * (minX + maxX), .5f * (minY + maxY), Aft - HullLength + firstBand * dz);
        V pointTip = first;
        var visible = surface as IVisualTip;
        V candidate;
        if (visible != null && visible.TryTip(shapes, parts, first, Step, HullLength, out candidate) &&
            candidate.Within(290) && candidate.z < first.z - .04f * Step &&
            first.z - candidate.z < .55f * HullLength)
        {
            pointTip = candidate;
            ModelTip = true;
        }
        // A thin point can fall between rays. Use a short extrapolation to
        // the aerodynamic bound only when the first measured ring is narrow.
        else if (firstBand > 0 && firstBand <= 10 && maxX - minX <= 4.1f * Step && maxY - minY <= 4.1f * Step)
            pointTip.z = Aft - HullLength;
        // An extra length proportional to the whole stack produces a false
        // spike across a broad face. Keep real model overhangs.
        pointTip.z -= Heat.Sat(ExtraReach) * HullLength * (1 - section.compact);
        TipExtension = first.z - pointTip.z;
        if (TipExtension <= .02f * Step)
            return;
        // Bridge a visual overhang using only the new glow layer. No plasma
        // origins, aerodynamic geometry or control timing depend on this.
        Site cap = new Site(pointTip, new V(0, 0, -1), BaseKeys, frontPart);
        cap.width = Step;
        cap.light = 1;
        hull[HullSites++] = cap;
        int rows = Math.Max(1, Math.Min(BridgeRows, (int)Math.Ceiling(TipExtension / (.66f * Step))));
        float rx = .5f * (maxX - minX) + .42f * Step, ry = .5f * (maxY - minY) + .42f * Step;
        for (int k = 0; k < 8; k++)
        {
            float a = k * .7853981634f;
            V normal = new V((float)Math.Cos(a), Sin(a), 0);
            V end = first + new V(rx * normal.x, ry * normal.y, 0);
            for (int j = 0; j < rows; j++)
            {
                float u = (j + .5f) / rows;
                Site s = new Site(pointTip + (end - pointTip) * u, normal, BaseKeys + 1 + k * BridgeRows + j, frontPart);
                s.width = Math.Max(Step, TipExtension / rows);
                s.light = .65f + .4f * u;
                hull[HullSites++] = s;
            }
        }
    }
    // A fixed priority for each site keeps the retained samples stable
    // when an elevon adds or removes cells. Reserve first place for the cap.
    readonly int[] priority = new int[HullKeys];
    readonly WingEdges wings = new WingEdges();
    readonly SiteTrack wingTrack = new SiteTrack(WingEdges.Capacity, WingEdges.Capacity, false, true);
    public int WingPanels
    {
        get {
            return wings.Visible;
        }
    }
    public int WingCount { get; private set; }
    public float WingGain = 1;
    void DrawWings(float heat, float gain, V hot, V tint, int quality, float plasma)
    {
        if (WingGain <= 0 || HullGain <= 0 || wings.Count == 0 || heat <= .15f)
            return;
        int before = Count;
        int budget = Math.Min(quality >= 3   ? WingEdges.Capacity
                              : quality == 2 ? 1100
                              : quality == 1 ? 520
                                             : 168,
                              Limit - Count - (plasma > 0 ? 480 : 0));
        int panels = wings.Count / WingEdges.Samples;
        if (panels == 0 || budget < panels * 3)
            return;
        int per = Math.Min(WingEdges.Samples, budget / panels);
        float energy =
            WingGain * HullGain * Smooth((heat - .15f) / .74f) * Math.Min(1.35f, (float)Math.Sqrt(gain));
        V colour = Mix(tint, hot, .88f);
        V core = Mix(colour, new V(1, .89f, .71f), heat * .70f);
        for (int panel = 0; panel < panels; panel++)
        {
            for (int i = 0; i < per; i++)
            {
                int j = (i * (WingEdges.Samples - 1) + (per - 1) / 2) / (per - 1);
                Site s = wings.sites[panel * WingEdges.Samples + j];
                float spacing = s.width * (WingEdges.Samples - 1) / (per - 1);
                float width = Math.Max(2.15f * Step, 4.4f * spacing);
                float front = 1 - Smooth((s.p.z - Aft + HullLength) / (.42f * HullLength));
                float lift = Math.Min(Clearance, .26f * Step) + .09f * Step;
                V p = s.p + s.normal * lift;
                float alpha = energy * s.light * (1.24f + .64f * front) * spacing / width;
                AddSurface(s.owner, p, width, Mix(colour, core, .46f + .54f * front), alpha);
            }
        }
        WingCount = Count - before;
    }
    void DrawHull(float heat, float gain, float time, V hot, V tint, int quality, float view, float plasma)
    {
        if (HullGain <= 0 || HullSites == 0 || heat <= .15f)
            return;
        int before = Count;
        int budget = Math.Min(quality >= 3   ? HullKeys
                              : quality == 2 ? 1620
                              : quality == 1 ? 810
                                             : 330,
                              Limit - before - (plasma > 0 ? 530 : 0));
        if (budget < 8)
            return;
        int count = Math.Min(budget, HullSites);
        float ratio = (float)HullSites / count;
        float density = (float)Math.Sqrt(ratio);
        float energy = HullGain * Smooth((heat - .15f) / .74f) * Math.Min(1.35f, (float)Math.Sqrt(gain));
        float dz = HullLength / (Bands - 1);
        float clearance = Math.Min(.40f * Step, .64f * Clearance);
        V warm = Mix(tint, hot, .68f);
        V hotEdge = Mix(hot, new V(1, .89f, .71f), heat * .70f);
        int rank = 0;
        if (count < HullSites)
        {
            Array.Clear(priority, 0, priority.Length);
            for (int j = 0; j < HullSites; j++)
            {
                int key = (hull[j].seed - BaseKeys + HullKeys) % HullKeys;
                priority[key * 877 % HullKeys] = j + 1;
            }
        }
        for (int i = 0; i < count; i++)
        {
            int sample = i;
            if (count < HullSites)
            {
                while (rank < HullKeys && priority[rank] == 0)
                    rank++;
                if (rank >= HullKeys)
                    break;
                sample = priority[rank++] - 1;
            }
            Site s = hull[sample];
            bool extra = s.seed >= BaseKeys, cap = s.seed == BaseKeys;
            float u = Heat.Sat((s.p.z - Aft + HullLength) / HullLength);
            float front = 1 - Smooth(u / .31f);
            float rim = Math.Abs(s.normal.Dot(ProjectedAxis)) * view;
            rim = rim * rim;
            float lift = (extra ? .02f : .49f) * Step + clearance;
            float glow = (.93f + .07f * Sin(4 * time - 14 * u));
            float brightness = (.023f + .129f * rim + .08f * front) * (.92f + .08f * view);
            if (extra)
                brightness = cap ? .64f : .12f + .056f * rim;
            float spacing = Math.Max(.008f, s.width);
            float diameter = spacing * (extra ? 2.55f : 3.65f) * density;
            if (cap)
                diameter = Step * 2.9f;
            V p = s.p + s.normal * lift;
            float alpha = energy * s.light * brightness * glow;
            alpha *= 1 - section.weight * (.82f - .38f * front);
            if (!extra)
                alpha *= Math.Min(1, (Step + dz) / (2 * spacing));
            AddSurface(s.owner, p, diameter, Mix(warm, hotEdge, .22f + .44f * rim + .34f * front), alpha);
        }
        HullCount = Count - before;
    }
    const int WrapMax = 257;
    readonly Site[] wrap = new Site[WrapMax];
    public int WrapSites { get; private set; }
    public int WrapCount { get; private set; }
    public float WrapGain = 1;
    // Resample the steep front depth gradients around the foremost hit.
    // A shallow or flat face already has dense coverage from Glow.
    void TraceTip(int tip, int side, ISurface surface, int owner)
    {
        if (SkinCount < 3 || HullLength < 3 * Step)
            return;
        Site nose = skin[tip];
        int id = nose.seed;
        int steep = 0;
        for (int k = 0; k < 8; k++)
        {
            int dx = k % 4 == 0 ? 0 : (k < 4 ? 1 : -1), dy = k % 4 == 2 ? 0 : (k < 2 || k > 6 ? 1 : -1);
            float z = depth[id + dx + dy * side];
            if (z != Miss && z - nose.p.z > .85f * Step)
                steep++;
        }
        if (steep < 2)
            return;
        V leading = nose.p;
        var provider = surface as IWingGrid;
        bool refine = surface != null && owner >= 0 && owner < MaxParts && traced[owner] &&
                      (provider == null || provider.Grid == null || !provider.Grid.Has(owner)) &&
                      surface.Select(owner, shapes[owner], 24);
        if (refine)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                float r = Step * (.5f / (1 << pass));
                V centreHit = leading;
                for (int a = -1; a <= 1; a++)
                    for (int b = -1; b <= 1; b++)
                    {
                        if (a == 0 && b == 0)
                            continue;
                        float x = centreHit.x + a * r, y = centreHit.y + b * r;
                        float z = surface.Front(x, y);
                        if (z < leading.z && z > leading.z - 6 * Step && z >= Aft - HullLength - Step)
                            leading = new V(x, y, z);
                    }
            }
        }
        wrap[WrapSites++] = new Site(leading, new V(0, 0, -1), 0, owner);
        for (int k = 0; k < 8; k++)
        {
            int dx = k % 4 == 0 ? 0 : (k < 4 ? 1 : -1), dy = k % 4 == 2 ? 0 : (k < 2 || k > 6 ? 1 : -1);
            int offset = dx + dy * side;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            V dir = new V(dx / len, dy / len, 0), prev = leading;
            for (int ring = 1; ring <= 4; ring++)
            {
                int at = id + offset * ring;
                if (depth[at] == Miss)
                    break;
                V p = nose.p + new V(dx, dy, 0) * (Step * ring);
                p.z = depth[at];
                if (p.z - prev.z < Step * .45f || p.z - prev.z > Math.Min(HullLength * .45f, 12 * Step) ||
                    p.z - leading.z > HullLength * .49f)
                    break;
                int n = Math.Min(8, Math.Max(2, (int)Math.Ceiling((p.z - prev.z) / (.62f * Step))));
                for (int j = 0; j < n; j++)
                {
                    V point = prev + (p - prev) * ((j + .5f) / n);
                    float distance = (point.z - leading.z) / Step;
                    var w = new Site(point, dir, 1 + k * 32 + (ring - 1) * 8 + j, owners[at]);
                    w.light = (.26f + .74f * Heat.Sat(distance * .55f)) * (1 - Smooth((distance - 8) / 15)) *
                              (1 - Smooth((point.z - leading.z) / (.56f * HullLength)));
                    if (w.light > .005f)
                        wrap[WrapSites++] = w;
                }
                prev = p;
            }
        }
    }
    readonly bool[] traced = new bool[MaxParts];
    readonly int[] owners = new int[SideMax * SideMax];
    void DrawWrap(float heat, float gain, V hot, V back)
    {
        if (WrapGain <= 0 || heat <= .15f)
            return;
        int before = Count;
        float energy = (1 - .48f * section.weight) * WrapGain * Smooth((heat - .15f) / .70f) *
                       Math.Min(1.4f, (float)Math.Sqrt(gain));
        V color = Mix(hot, new V(1, .91f, .79f), .64f * heat);
        float lift = Math.Min(Clearance, .46f * Step) + Step * .13f;
        for (int i = 0; i < WrapSites; i++)
        {
            Site s = wrap[i];
            if (s.seed == 0)
            {
                AddSurface(s.owner, s.p - back * lift, Step * 2.0f, color, energy * .69f * s.light);
                AddSurface(s.owner, s.p - back * lift, Step * 4.5f, hot, energy * .29f * s.light);
            }
            else
            {
                V p = s.p + s.normal * lift - back * (.20f * Step);
                AddSurface(s.owner, p, Step * 1.95f, color, energy * .17f * s.light);
                if ((s.seed & 1) == 1)
                    AddSurface(s.owner, p, Step * 3.65f, hot, energy * .068f * s.light);
            }
        }
        WrapCount = Count - before;
    }
    void Measure(int parts, ISurface surface, V vesselAxis)
    {
        FeedCount = ExposedCells = 0;
        WidthRadius = 0;
        HasSurface = surface != null;
        TracedParts = EstimatedParts = 0;
        int N = Fine, Side = N + 2;
        SkinCount = RimCount = Count = 0;
        bodyLength = Radius = Step = HullLength = 0;
        bool hasAxis = vesselAxis.Within(1.01f) && Math.Abs(vesselAxis.Dot(vesselAxis) - 1) < .01f;
        float low = Miss, axisHigh = -Miss;
        Aft = -Miss;
        float nose = Miss;
        float x0 = Miss, y0 = Miss, x1 = -Miss, y1 = -Miss;
        parts = Math.Min(MaxParts, parts);
        for (int k = 0; k < parts; k++)
        {
            Solid s = shapes[k];
            if (!s.Valid)
                continue;
            float w = s.Width, h = s.Height;
            Aft = Math.Max(Aft, s.c.z + s.HalfLength);
            nose = Math.Min(nose, s.c.z - s.HalfLength);
            if (hasAxis)
            {
                float mid = s.c.Dot(vesselAxis), half = s.Project(vesselAxis);
                low = Math.Min(low, mid - half);
                axisHigh = Math.Max(axisHigh, mid + half);
            }
            x0 = Math.Min(x0, s.c.x - w);
            x1 = Math.Max(x1, s.c.x + w);
            y0 = Math.Min(y0, s.c.y - h);
            y1 = Math.Max(y1, s.c.y + h);
        }
        if (x1 <= x0 || y1 <= y0)
            return;
        HullLength = Math.Max(.2f, Aft - nose);
        bodyLength = hasAxis ? Math.Max(.2f, axisHigh - low) : HullLength;
        centre = new V((x0 + x1) * .5f, (y0 + y1) * .5f, 0);
        Step = Math.Max(.005f, Math.Max(x1 - x0, y1 - y0) / N);
        float ox = (x1 + x0) * .5f - Step * ((N + 1) / 2), oy = (y1 + y0) * .5f - Step * ((N + 1) / 2);
        sections.Begin(N, ox, oy, Step, nose, Aft);
        var provider=surface as IWingGrid;
        WingGrid wingGrid=provider==null ? null : provider.Grid;
        for (int i = 0; i < depth.Length; i++)
            depth[i] = Miss;
        for (int k = 0; k < parts; k++)
        {
            Solid s = shapes[k];
            if (!s.Valid)
                continue;
            float w = s.Width, h = s.Height;
            int l = Math.Max(1, (int)((s.c.x - w - ox) / Step)),
                r = Math.Min(N, 1 + (int)((s.c.x + w - ox) / Step));
            int t = Math.Max(1, (int)((s.c.y - h - oy) / Step)),
                b = Math.Min(N, 1 + (int)((s.c.y + h - oy) / Step));
            int hits = wingGrid!=null && wingGrid.Has(k)
                ? wingGrid.Raster(k,ox,oy,Step,Side,l,r,t,b,patch,rear) : -1;
            bool trace = hits<0 && HasSurface && surface.Select(k, s, (b - t + 1) * (r - l + 1));
            if(hits<0)hits=0;
            if (trace)
            {
                // Test the full projected rectangle, including swept corners
                // that a cylindrical stack proxy could have missed.
                for (int j = t; j <= b; j++)
                    for (int i = l; i <= r; i++)
                    {
                        float z = surface.Front(ox + i * Step, oy + j * Step);
                        bool usable = Math.Abs(z - s.c.z) <= s.r.x + s.r.y + s.r.z + .5f;
                        patch[j * Side + i] = usable ? z : Miss;
                        rear[j * Side + i] = surface.Rear;
                        if (usable)
                            hits++;
                    }
            }
            // If an entire part has no useful collider, keep the old
            // aerodynamic estimate. A ray missing a real wing remains empty.
            // A mesh-verified thin wing can fall between even the subcell samples.
            // Do not inflate it into an axis-aligned rectangle while it is edge-on.
            if (hits == 0 && wingGrid != null && wingGrid.Has(k))
            {
                traced[k] = false;
                continue;
            }
            traced[k] = hits > 0;
            if (hits > 0)
                TracedParts++;
            else
                EstimatedParts++;
            for (int j = t; j <= b; j++)
                for (int i = l; i <= r; i++)
                {
                    int ix = j * Side + i;
                    float z = hits > 0 ? patch[ix] : s.Front(ox + i * Step, oy + j * Step);
                    if (z == Miss)
                        continue;
                    // An ellipsoid, cylinder or box is centrally symmetric.
                    // Reflect the front hit for the far face of a bounds proxy.
                    float end = hits > 0 ? rear[ix]
                                         : 2 * s.c.z - s.Front(2 * s.c.x - (ox + i * Step),
                                                               2 * s.c.y - (oy + j * Step));
                    if (!(end >= z && end <= s.c.z + s.r.x + s.r.y + s.r.z + .5f))
                        end = s.c.z + s.HalfLength;
                    lastHit[ix] = depth[ix] == Miss ? end : Math.Max(end, lastHit[ix]);
                    sections.Span(i, j, z, end, k);
                    if (z < depth[ix])
                    {
                        depth[ix] = z;
                        owners[ix] = k;
                    }
                }
        }
        MeasureSection(N);
        if (HullGain > 0)
        {
            BuildHull(N, parts, surface);
            var edgeSource = surface as IWingSource;
            if (edgeSource != null && WingGain > 0)
            {
                wings.Step = Step;
                edgeSource.TraceWings(wings);
            }
        }
        sections.Finish();
        int tip = 0;
        for (int j = 1; j <= N; j++)
            for (int i = 1; i <= N; i++)
            {
                int ix = j * Side + i;
                if (depth[ix] == Miss)
                    continue;
                V p = new V(ox + i * Step, oy + j * Step, depth[ix]);
                if (SkinCount > 0 && p.z < skin[tip].p.z)
                    tip = SkinCount;
                skin[SkinCount++] = new Site(p, new V(), ix, owners[ix]);
                if (depth[ix + 1] != Miss && depth[ix - 1] != Miss && depth[ix + Side] != Miss &&
                    depth[ix - Side] != Miss)
                    continue;
                float vx = 0, vy = 0;
                for (int a = -1; a <= 1; a++)
                    for (int b = -1; b <= 1; b++)
                        if (depth[ix + b * Side + a] == Miss)
                        {
                            vx += a;
                            vy += b;
                        }
                if (vx == 0 && vy == 0)
                {
                    vx = i - (N + 1) / 2;
                    vy = j - (N + 1) / 2;
                }
                float len = (float)Math.Sqrt(vx * vx + vy * vy);
                V normal = len > .01f ? new V(vx / len, vy / len, 0) : new V(1, 0, 0);
                Site boundary = new Site(p, normal, ix, owners[ix]);
                boundary.path = sections.Path(boundary);
                boundary.p = boundary.p + normal * (.34f * Step);
                rim[RimCount++] = boundary;
            }
        Radius = Math.Min(6, Step * (float)Math.Sqrt(SkinCount / Math.PI));
        WidthRadius = Math.Max(x1 - x0, y1 - y0) * .5f;
        CollectSurface(Side);
        if (SkinCount > 0)
            TraceTip(tip, Side, surface, owners[skin[tip].seed]);
        bool narrow = x1 - x0 < y1 - y0;
        FindOrigins(origins, tip, narrow, false);
        if (canBalance && WingPanels >= 2)
            FindOrigins(paired, tip, narrow, true);
    }
    void FindOrigins(Site[] dest, int tip, bool narrow, bool reverse)
    {
        // Stable angular anchors prevent jumps from arbitrary rim array indices.
        // Use opposite pairs, then distribute additional pairs by the golden angle.
        for (int i = 0; i < dest.Length && RimCount > 0; i++)
        {
            float a = (i / 2) * 2.399963f + (i % 2) * 3.141593f + .17f;
            V axis = new V((float)Math.Cos(a), Sin(a), 0);
            if (reverse)
                axis = ReflectAxis(axis);
            float high = -100000;
            for (int j = 0; j < RimCount; j++)
            {
                V delta = rim[j].p - centre;
                float lateral = Math.Abs(delta.x * axis.y - delta.y * axis.x);
                float score = delta.Dot(axis) - .75f * lateral + .5f * Step * rim[j].normal.Dot(axis);
                for (int k = 0; k < i; k++)
                {
                    V other = dest[k].p - rim[j].p;
                    float dr2 = other.x * other.x + other.y * other.y;
                    score -= 4 * Step / (.12f + dr2 / (Step * Step));
                }
                if (score > high)
                {
                    high = score;
                    dest[i] = rim[j];
                }
            }
        }
        // A front-only silhouette sees the broadest section, even on a
        // pointed nose. Add two axial paths when a tip precedes that rim.
        if (SkinCount > 0 && RimCount > 3 && HullLength > 3 * Step)
        {
            float lead = Miss;
            for (int i = 0; i < RimCount; i++)
                lead = Math.Min(lead, rim[i].p.z);
            if (lead - skin[tip].p.z > Step * .6f)
            {
                V thin = narrow ? new V(1, 0, 0) : new V(0, 1, 0);
                if (reverse && Math.Abs(thin.Dot(balanceAxis)) > .7071f)
                    thin = thin * (-1);
                for (int i = 0; i < 2; i++)
                {
                    Site noseSite = new Site(skin[tip].p, thin * (i == 0 ? 1 : -1), skin[tip].seed);
                    noseSite.path = sections.Path(noseSite);
                    dest[i + 2] = noseSite;
                }
            }
        }
    }
    // March in the transverse plane to the first open boundary. Count
    // only nearest depth hits, so parts in another part's shadow contribute
    // no duplicate emission. Thin wing sections can shed on both sides.
    void CollectSurface(int side)
    {
        Array.Clear(flux, 0, flux.Length);
        for (int k = 0; k < SkinCount; k++)
        {
            Site cell = skin[k];
            int ix = cell.seed;
            int right = 0, left = 0, above = 0, below = 0;
            while (depth[ix + 1 + right] != Miss)
                right++;
            while (depth[ix - 1 - left] != Miss)
                left++;
            while (depth[ix + side * (1 + above)] != Miss)
                above++;
            while (depth[ix - side * (1 + below)] != Miss)
                below++;
            float dzx = (depth[ix + (right > 0 ? 1 : 0)] - depth[ix - (left > 0 ? 1 : 0)]) /
                        (Step * ((right > 0 && left > 0) ? 2 : 1));
            float dzy = (depth[ix + (above > 0 ? side : 0)] - depth[ix - (below > 0 ? side : 0)]) /
                        (Step * ((above > 0 && below > 0) ? 2 : 1));
            float facing = 1f / (float)Math.Sqrt(1 + dzx * dzx + dzy * dzy);
            float load = .52f + .48f * facing;
            weights[k] = load;
            int nearest = Math.Min(Math.Min(left, right), Math.Min(above, below));
            int sides = (left == nearest ? 1 : 0) + (right == nearest ? 1 : 0) + (above == nearest ? 1 : 0) +
                        (below == nearest ? 1 : 0);
            int row = ix / side - 1, col = ix % side - 1;
            if (right == nearest)
                Feed(cell, ix + right, row, new V(1, 0, 0), nearest, load / sides);
            if (left == nearest)
                Feed(cell, ix - left, Fine + row, new V(-1, 0, 0), nearest, load / sides);
            if (above == nearest)
                Feed(cell, ix + above * side, 2 * Fine + col, new V(0, 1, 0), nearest, load / sides);
            if (below == nearest)
                Feed(cell, ix - below * side, 3 * Fine + col, new V(0, -1, 0), nearest, load / sides);
            ExposedCells++;
        }
        // Interleave opposing sides rather than spending a small budget
        // entirely on one side. Keep wing-tip sources even on swept craft.
        for (int n = 0; n < Fine; n++)
            for (int d = 0; d < 4; d++)
            {
                int q = d * Fine + n;
                if (flux[q] > 0)
                    feeds[FeedCount++] = outlets[q];
            }
    }
    void Feed(Site cell, int edge, int index, V dir, int hops, float contribution)
    {
        V p = cell.p + dir * (Step * hops);
        p.z = depth[edge];
        if (flux[index] == 0 || p.z < outlets[index].p.z)
        {
            Site s = new Site(p, dir, index);
            s.path = sections.Path(s);
            s.p = s.p + dir * (Step * .34f);
            outlets[index] = s;
        }
        flux[index] += contribution;
    }
    float Load(Site source)
    {
        float relative = flux[source.seed] * FeedCount / Math.Max(1, SkinCount);
        return Math.Min(1.40f, .60f + .56f * (float)Math.Sqrt(relative));
    }
    public static float Bell(float t)
    {
        float rise = Heat.Sat(t / .22f), fall = Heat.Sat((t - .17f) / .83f);
        return rise * (2 - rise) * (1 - fall) * (1 - fall);
    }
    static float Smooth(float f)
    {
        f = Heat.Sat(f);
        return f * f * (3 - 2 * f);
    }
    // A short continuous emitting layer bridges the windward surface and
    // the separated wake. It shares the existing particle cap with filaments.
    void DrawSheet(float time, int budget, V hot, V tint, float strength, float reach)
    {
        if (budget < 1 || FeedCount == 0)
            return;
        int before = Count;
        int lanes = Math.Min(FeedCount, Math.Max(1, budget / 4));
        int n = Math.Min(62, budget / lanes);
        float r = Math.Max(.1f, Radius);
        for (int i = 0; i < lanes; i++)
        {
            Site s = feeds[(i * FeedCount + FeedCount / 2) / lanes];
            float seed = Noise(1301 + s.seed);
            float near = Math.Max(0, Aft - s.p.z);
            float length =
                near + Math.Min(reach * .42f, Math.Max(3 * r, HullLength * 1.2f)) * (.53f + .47f * seed);
            float spacing = length / n, power = strength * s.light;
            V side = new V(-s.normal.y, s.normal.x, 0);
            var wave = new Oscillator(time * 17 + seed * 6.283f, -12, n);
            var eddy = new Oscillator(time * 30 + seed * 4, -25, n);
            for (int j = 0; j < n; j++)
            {
                float u = (j + .5f) / n;
                float dist = length * u;
                float t = Heat.Sat((dist - near) / Math.Max(.02f, length - near));
                float k = wave.Next(), m = eddy.Next();
                float bulge = (1 - .56f * section.weight) * Spread * Bell(t * .37f);
                float loft = Step * .25f + bulge * (.44f * r + .13f * WidthRadius) * (.9f + .20f * k);
                V p = s.p + s.normal * loft + side * (t * r * .26f * m);
                p.z += dist;
                float width = Math.Max(2.9f * spacing, Step * 3.6f + r * (.18f + .77f * bulge + .36f * t));
                p = Deflect(Fit(p, s, width, k), s, .84f);
                float attenuation = (.125f + .043f * k + .027f * m) * (1 - .55f * u) * (1 - t * t);
                float energy = (.66f + .34f * t) * power * attenuation * (spacing / width) *
                               Math.Min(1, Step * 3.5f / width);
                Add(p, width, Mix(hot, tint, .45f + .43f * t + .10f * m), energy);
            }
        }
        SheetCount = Count - before;
    }
    V Fit(V free, Site site, float width, float wave)
    {
        if (!FollowSkin || free.z > Aft + 12)
            return free;
        float release = Math.Max(Step * 3, Math.Min(12, .38f * HullLength));
        float margin = Math.Min(Clearance, Step * .92f);
        V p = sections.Guide(free, site.path, margin, width, wave, release);
        if (site.pathMix < 1 && site.lastPath != site.path)
        {
            V old = sections.Guide(free, site.lastPath, margin, width, wave, release);
            p = old + (p - old) * site.pathMix;
        }
        if (section.weight > 0 && section.turn > 0)
        {
            // Ease away from the shrinking back surface, never pull an
            // exterior guided point back through another occupied section.
            float outward = (free - p).Dot(site.normal);
            if (outward > 0)
                p = p + site.normal *
                            (outward * Detachment * Smooth((p.z - site.p.z) / (.38f * section.diameter)));
        }
        return p;
    }
    static float Noise(int i)
    {
        unchecked
        {
            uint v = (uint)i * 2654435761u;
            v = (v ^ (v >> 16)) * 2246822519u;
            return ((v ^ (v >> 13)) & 65535) / 65536f;
        }
    }
    // Adjacent samples on a strand have a constant phase offset.
    // Rotate a unit vector instead of invoking trigonometry per particle.
    // Each strand restarts every frame, bounding roundoff to one pass.
    struct Oscillator
    {
        float x, y, c, s;
        public Oscillator(float start, float offset, int count)
        {
            float step = offset / count;
            float angle = start + step * .5f;
            x = (float)Math.Sin(angle);
            y = (float)Math.Cos(angle);
            s = (float)Math.Sin(step);
            c = (float)Math.Cos(step);
        }
        public float Next()
        {
            float result = x;
            x = x * c + y * s;
            y = y * c - result * s;
            return result;
        }
    }
    static float Sin(float f) { return (float)Math.Sin(f); }
    static V Mix(V a, V b, float t)
    {
        if (t <= 0)
            return a;
        if (t >= 1)
            return b;
        return new V(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
    }
    void Add(V p, float size, V color, float a, bool far = false)
    {
        if (Count >= Limit || !(a > .002f && size > 0) ||
            !(Math.Abs(p.x) <= 300 && Math.Abs(p.y) <= 300 && p.z >= -300 && p.z <= (far ? FarLimit : 300)))
            return;
        dots[Count++] =
            new Dot { p = p, size = Math.Min(far ? 192 : 8, size), rgb = color, alpha = Heat.Sat(a) };
    }
    public static V Tint(string body)
    {
        switch (body)
        {
        case "Tekto":
            return new V(1, .57f, .18f);
        case "Thatmo":
            return new V(.58f, .72f, 1);
        case "Sarnus":
        case "Jool":
            return new V(1, .47f, .34f);
        case "Neidon":
        case "Urlum":
            return new V(.46f, .60f, 1);
        case "Eve":
            return new V(.91f, .37f, .52f);
        case "Duna":
            return new V(1, .48f, .26f);
        default:
            return new V(1, .32f, .105f);
        }
    }
    // The optional observer uses these half-open ranges after the final exposure pass.
    // No tags per dot, extra draws or changes to the particle budget.
    internal int FirstWake, FirstSpark, FirstBow, FirstPlasma;
    public void Draw(float time, float heat, float gain, float length, V tint, bool glow, bool wake,
                     bool sparks, float plasma = 0, float trail = 5, int quality = 0, float sideView = 1)
    {
        FirstWake = FirstSpark = FirstBow = FirstPlasma = 0;
        guideWeight = LowWeight = 0;
        CapsuleWeight = 0;
        BowDistance = 0;
        Count = BowCount = SkirtCount = WingCount = FarCount = HullCount = WrapCount = FillCount =
            PlasmaCount = Highlights = SheetCount = LongStrands = ActiveSparks = 0;
        Limit = Capacity(quality);
        InteriorCount = ringRows = ringLanes = 0;
        bulbExtra = SkirtReach = TrailLength = Opening = PeakReach = 0;
        thermal = StudyA;
        if (thermal && simulatingSkin) simulated = ThermalLight.At(PreviewKelvin);
        if (!((heat > .005f || (thermal && glow && heat >= 0)) && heat <= 1 && gain > 0 && gain <= 4 && length > 0 && length <= 3 && time >= 0 &&
              time < 1e8f) ||
            SkinCount == 0)
            return;
        unit =
            Math.Max(.08f, Math.Min(24, Math.Max(.42f * HullLength, Math.Max(WidthRadius, 1.45f * Radius))));
        if (section.weight > 0)
            unit += section.weight *
                    (Math.Min(24, Math.Max(.08f, section.diameter * (.49f + .12f * section.blunt))) - unit);
        Opening = Math.Min(1.60f + .6f * Heat.Sat((SkirtGain - 1.8f) / .8f), Loading * SkirtGain) *
                  Smooth((heat - .19f) / .51f);
        PrepareGuide(heat);
        if (StudyY) StartStudy(heat);
        if (Opening < .003f)
            Opening = 0;
        fillBlend = Math.Max(incidenceBlend, Detachment);
        float steep = fillBlend * Heat.Sat(Opening * 1.3f);
        stretchFactor = 1 + .70f * steep * SkirtLength;
        taperScale = 1 + .66f * Taper * steep;
        // A long SSTO can present just its thickness to the wind. Use
        // the control-axis dimension to keep the trail from shrinking.
        TrailLength = HullLength + Math.Max(0, bodyLength - HullLength) * incidenceBlend;
        if (section.weight > 0)
        {
            // Scale the trail by effective diameter, bluntness and the
            // lifetime of the glow. Keep the slider and absolute caps.
            float range =
                section.diameter * (1.25f + .85f * section.blunt + .45f * section.turn) * persistence;
            TrailLength += section.weight * (Math.Max(.2f, range) - TrailLength);
        }
        // A stable sampling envelope decouples brightness changes from the
        // downstream particle budget. The exposure is set in AddSurface.
        float skinLevel = thermal ? .80f : heat;
        float litSkin = gain * skinLevel;
        float bright = gain * heat;
        float fast = clocksRunning ? TailClock : time * TailSpeed;
        float sparkTime = clocksRunning ? SparkClock : time * SparkSpeed;
        float waveTime = motion.Phase > 0 ? motion.Phase : time * 1.32f;

        V white = new V(1, .87f, .68f), hot = Mix(tint, white, .55f * heat);
        V back = new V(0, 0, 1);
        float step = Math.Min(1.6f, Step), r = Math.Max(.08f, Radius);
        if (glow)
        {
            for (int i = 0; i < SkinCount; i++)
            {
                Site s = skin[i];
                float ripple = Sin(5 * time + s.p.x / r * 4 + s.p.y / r * 2);
                float lift = step * (.32f + .055f * ripple) + r * .009f;
                AddSurface(s.owner, s.p - back * lift, step * 3.15f, hot, litSkin * (.092f + .01f * ripple) * s.light);
            }
            int limit = Math.Min(256, RimCount);
            for (int i = 0; i < limit; i++)
            {
                Site s = rim[i * RimCount / limit];
                AddSurface(s.owner, s.p + s.normal * (step * .12f) - back * (step * .14f), step * 3.15f, hot,
                    litSkin * .23f * s.light);
            }
        }
        if (glow)
            DrawWrap(skinLevel, gain, hot, back);
        int baseSeeds = quality <= 0 ? 42 : quality == 1 ? 70 : quality >= 3 ? 148 : 112;
        int sparkSeeds = sparks ? (int)(baseSeeds * SparkAmount + .5f) : 0;
        int extraSparkDots = 6 * Math.Max(0, sparkSeeds - baseSeeds);
        float extent = Math.Min(36, (.65f + r * 4.8f) * length * (.55f + .45f * heat));
        int skinEnd = Count;
        if (wake)
        {
            int firstWake = Count;
            int lanes = Math.Min(FeedCount, 108);
            // Leave space for every spark, even when all faces are visible.
            int budget = Math.Min(2100, 3200 - Count - 42 * 6 - extraSparkDots);
            if (quality == 0 && plasma > 0)
                budget = Math.Min(budget, Math.Max(0, Limit - Count - 252 - extraSparkDots - 740));
            int segments = Math.Min(28, budget / Math.Max(1, lanes));
            for (int i = 0; i < lanes; i++)
            {
                Site s = feeds[(i * FeedCount + FeedCount / 2) / lanes];
                float exposure = s.light;
                float seed = Noise(s.seed), phase = 6.28f * seed;
                float reach = extent * (.68f + .32f * seed + .07f * Sin(time * 4 + phase));
                V side = new V(-s.normal.y, s.normal.x, 0);
                for (int j = 0; j < segments; j++)
                {
                    float u = (j + .34f + .26f * seed) / segments;
                    float f = u * (.44f + .56f * u);
                    float wave = Sin(phase + 8 * waveTime - 14 * u);
                    float outflow = r * (.34f * u + .075f * u * wave) + step * .16f;
                    V pos = s.p + back * (reach * f) + s.normal * outflow +
                            side * (u * r * .09f * Sin(phase + 6 * waveTime - 12 * u));
                    pos = Deflect(Fit(pos, s, step * 2, wave), s, 1);
                    if (pos.z > Aft && motion.HasBend)
                        pos = pos + motion.Delayed(.18f * u) *
                                        (r * .58f * Heat.Sat((pos.z - Aft) / Math.Max(.2f, r * 2)));
                    float alpha =
                        bright * exposure * (.074f + .028f * wave + .038f * seed) * (1 - u) * (1 - u);
                    V color = Mix(hot, tint, u * 3);
                    // At longer reach increase diameter just enough to
                    // overlap samples.
                    float gap = reach * (.44f + 1.12f * u) / segments;
                    float width = Math.Max(step * (2.8f + u * 6.1f) + r * u * .32f, 2.65f * gap);
                    Add(pos, width, color, alpha * Math.Min(1, step * 4 / width));
                }
            }
            ScaleLight(firstWake, NearLight);
        }

        int wakeEnd = Count;
        if (sparks && FeedCount > 0 && heat > .27f)
        {
            float amount = Heat.Sat((heat - .27f) / .56f);
            for (int i = 0; i < sparkSeeds; i++)
            {
                float cycle = sparkTime * (1.6f + 1.7f * Noise(940 + i)) + Noise(200 + i);
                int n = (int)cycle;
                float u = cycle - n;
                int id = unchecked(i * 70001 + n * 31);
                if (Noise(id + 47) > amount)
                    continue;
                Site s = feeds[(int)(Noise(id + 53) * FeedCount)];
                ActiveSparks++;
                float spread = .34f + Noise(id + 76) * 1.35f;
                float distance = extent * SparkReach * (.65f + 1.65f * Noise(id + 31));
                // Hot fragments retain a white centre with a colder blue tail.
                V color =
                    Mix(new V(.98f, .995f, 1), new V(.44f, .76f, 1), Noise(id + 22) * .8f + .20f * heat);
                float size = Math.Min(.24f, .052f + .070f * r) * (.78f + .47f * Noise(id + 61));
                for (int j = 0; j < 6; j++)
                {
                    // A short motion smear lets a very fast fragment read at 30 fps.
                    float t = u - j * size * (.24f + .036f * SparkSpeed) /
                                      Math.Max(size, distance * (.43f + 1.14f * u));
                    if (t <= 0)
                        break;
                    V pos = s.p + back * (distance * t * (.43f + .57f * t)) +
                            s.normal * (step * .3f + r * spread * t);
                    float a =
                        (1 - .60f * section.weight) * bright * Heat.Sat(10 * t) * (1 - u) * (1 - j / 6f);
                    pos = Deflect(Fit(pos, s, size, .25f), s, .57f);
                    Add(pos, size * (1.19f - .23f * u), Mix(color, new V(.39f, .66f, 1), j / 8f), a * 1.36f);
                }
            }
        }
        int bowStart = Count;
        if (glow)
            DrawBow(quality, heat, gain, hot, tint, Heat.Sat(sideView));
        if (glow)
            DrawWings(skinLevel, gain, hot, tint, quality, plasma);
        if (glow)
            DrawHull(skinLevel, gain, time, hot, tint, quality, Heat.Sat(sideView), plasma);
        int plasmaStart = Count;
        FirstWake=skinEnd; FirstSpark=wakeEnd; FirstBow=bowStart; FirstPlasma=plasmaStart;
        // A separately controlled, hotter component leaves the original
        // low-heat glow and near wake completely unchanged.
        if (plasma > 0 && plasma <= 6 && trail >= .5f && trail <= MaxTrail && RimCount > 0 && heat > .30f)
        {
            int firstPlasma = Count;
            DrawBalanced(waveTime, fast, heat, plasma, trail, quality, Heat.Sat(sideView), tint);
            RelaxDetached(firstPlasma);
        }
        else
            balanceValid = false;
        if (StudyY) ShadeY(skinEnd,wakeEnd,bowStart,plasmaStart,heat);
        if (thermal) SeparateLight(skinEnd, wakeEnd, bowStart, plasmaStart);
        if (Realism && LightPass != Pass.Reference)
            FinishLight(skinEnd, bowStart, plasmaStart, heat);
    }

    // Measure each detached cross-section in the moving strand frame. No extra
    // collider queries or camera-dependent axes are needed to place the fill.
    struct Slice
    {
        public float weight, x, y, xx, xy, yy;
        public void Sample(V p, float w)
        {
            weight += w;
            x += w * p.x;
            y += w * p.y;
            xx += w * p.x * p.x;
            xy += w * p.x * p.y;
            yy += w * p.y * p.y;
        }
    }
    const int MaxSlices = 160;
    readonly Slice[] slices = new Slice[MaxSlices];
    // Unit transverse screen direction. It changes only the integrated brightness.
    public V ProjectedAxis = new V();
    public bool FillEnabled = true;
    public float FillDensity = 1, FillWidth = 1, BlueMix = .38f;
    public int FillCount { get; private set; }
    public void ResetFill()
    {
        FillEnabled = true;
        FillDensity = FillWidth = 1;
        BlueMix = .38f;
    }
    // The positive square root of a 2x2 covariance matrix maps a disk to a
    // moving ellipse. It stays continuous even when both axes are equal.
    void DrawFill(int rows, int perRow, float dz, float fast, float power, V tint, float cool)
    {
        int before = Count;
        float radius = Math.Max(.08f, Radius);
        float sizeScale = Math.Max(.10f, Math.Min(8, Math.Max(2.6f * radius, .23f * HullLength)));
        V rose = new V(1, .24f, .48f), blue = new V(.16f, .42f, 1);
        float ux = ProjectedAxis.x, uy = ProjectedAxis.y;
        bool hasView = ux * ux + uy * uy > .96f;
        for (int j = 0; j < rows; j++)
        {
            Slice s = slices[j];
            if (s.weight < .001f)
                continue;
            float d = dz * (j + .5f), t = d / PeakReach;
            float x = s.x / s.weight, y = s.y / s.weight;
            float floor = .08f * radius * radius;
            float a = Math.Max(0, s.xx / s.weight - x * x) + floor;
            float b = s.xy / s.weight - x * y;
            float c = Math.Max(0, s.yy / s.weight - y * y) + floor;
            float det = (float)Math.Sqrt(Math.Max(0, a * c - b * b));
            float scale = 1.82f * FillWidth / (float)Math.Sqrt(a + c + 2 * det);
            if (guideWeight > 0)
                scale *= 1 + .45f * guideWeight * Growth(d);
            float trim = LowWeight > 0 ? LowTrim(d) : 0;
            if (trim > 0) scale *= 1 - .20f * trim;
            float xx = (a + det) * scale, xy = b * scale, yy = (c + det) * scale;
            float span = (float)Math.Sqrt(a + c) * FillWidth;
            float diameter = Math.Min(
                8, Math.Max(3.6f * dz, Volume * Math.Max(.65f * sizeScale,
                                                         (.68f * sizeScale + .91f * span) * (1 - .38f * t))));
            // Taper the diffuse footprint about its own moving centre. Keep
            // at least two slice spacings of overlap on the sparse tiers.
            if (trim > 0) diameter -= trim * Math.Min(.25f * diameter, Math.Max(0, diameter-2.25f*dz));
            // Keep integrated light similar as the density tier changes.
            float fade = 1 - Smooth((t - .06f) / .78f);
            float density = power * FillDensity * dz / diameter * (1.20f / perRow) *
                            (.18f + .82f * Smooth(d / (2.40f * radius))) * fade * fade;
            if (trim > 0) density *= 1 - .05f * trim;
            // Side-on, several wing outlets can cover the same pixels. Correct for
            // the projected thickness without moving particles as the camera turns.
            if (hasView)
            {
                float projected = a * ux * ux + 2 * b * ux * uy + c * uy * uy;
                float ratio = Heat.Sat(projected / (a + c));
                density *= .18f + .82f * ratio;
            }
            float envelope = Sin(fast * 7.5f - 21 * t), roll = Sin(fast * 11 - 32 * t);
            float swirl = Sin(fast * 5 - 13 * t);
            float quiet = guideWeight > 0 ? guideWeight * (1 - Smooth(d * invBody - 1.25f)) : 0;
            if (StudyY) quiet = QuietY(d,true);
            float angle = j * 1.137f + .21f * swirl;
            var dx = new Oscillator(angle + 1.5707963f, perRow * 2.399963f, perRow);
            var dy = new Oscillator(angle, perRow * 2.399963f, perRow);
            for (int k = 0; k < perRow; k++)
            {
                float r = (float)Math.Sqrt((k + .35f) / perRow);
                float u = r * dx.Next(), v = r * dy.Next();
                float eddy = .52f * envelope + .34f * roll * u + .55f * swirl * v;
                if (companion)
                {
                    V reflected = ReflectAxis(new V(u, v, 0));
                    u = reflected.x;
                    v = reflected.y;
                }
                float pulse = 1 + Math.Min(1.35f, Breakup) * (.38f * eddy + .16f * roll);
                float offset = (1 + .14f * eddy) * (1 + .45f * (Volume - 1));
                if (quiet > 0)
                {
                    pulse = 1 + (pulse - 1) * (1 - .8f * quiet);
                    offset = (1 + .14f * (1 - .75f * quiet) * eddy) * (1 + .45f * (Volume - 1));
                }
                V pos = new V(x + offset * (xx * u + xy * v), y + offset * (xy * u + yy * v), Aft + d);
                // Stagger long, sparsely sampled slices to avoid visible crossbars.
                pos.z += dz * ((k + .5f) / perRow - .5f) * Smooth((dz - 1.4f) / 1.3f);
                float outer = Heat.Sat(.6f * r + .78f * t + .10f * eddy);
                V amber = Mix(tint, new V(1, .65f, .39f), .47f * (1 - outer));
                V colour = Mix(amber, rose, Heat.Sat(cool * 2));
                colour = Mix(colour, blue, Smooth((cool - .16f) * 1.22f) * (.12f + .88f * outer));
                colour = Mix(colour, new V(.16f, .49f, 1), Smooth((cool - .65f) / .35f) * .85f);
                float alpha = density * pulse * (.85f + .32f * r);
                Add(pos, diameter * (.92f + .08f * r), colour, alpha);
            }
        }
        FillCount = Count - before;
    }

    public int FarCount { get; private set; }
    public const int MaxTrail = 360;
    public const float FarLimit = 7500;
    // Preserve the 12x and 36x ranges. The next segment adds 20 metres
    // per hull multiple, up to 7.2 km on a sufficiently long vessel.
    static float RangeLimit(float length)
    {
        return length <= 36 ? 210 + 510 * Heat.Sat((length - 12) / 24) : 720 + 20 * (length - 36);
    }
    // Retain the old near field. Only the dimmer, detached part of the
    // wake extends beyond the original slider range.
    void DrawFar(int budget, float reach, float fast, float energy, V tint, float cool)
    {
        float start = PeakReach * .32f;
        energy *= FarGlow;
        float length = reach - start;
        if (length < .01f || budget < 4)
            return;
        int before = Count;
        float spread = Math.Max(.4f, Math.Min(3, .12f * WidthRadius + .072f * HullLength));
        if (section.weight > 0)
            spread +=
                section.weight *
                (Math.Max(.4f, Math.Min(3, section.diameter * (.105f + .07f * section.blunt))) - spread);
        int rows =
            Math.Min(budget / 2, Math.Max(16, (int)Math.Ceiling(length / Math.Max(.38f, .38f * spread))));
        float gap = length / rows;
        // As spacing increases, interleave halo and core to keep the
        // distant tail continuous at lower particle settings.
        float alternate = Smooth((gap - 2.8f) / 3.8f);
        float maxSize = 16 + 80 * Smooth((reach - 720) / 900f) + 96 * Smooth((reach - 3600) / 3600);
        // Keep the width slider effective when overlap sets the lower
        // bound. Even the thinnest setting still overlaps adjacent rows.
        float spacingWidth = gap * (1 + .44f * (StreakWidth - 1));
        float power = energy * Smooth((reach - PeakReach) / Math.Max(1, .32f * PeakReach));
        V ember = Mix(tint, new V(1, .18f, .26f), .45f);
        V haze = Mix(ember, new V(.88f, .17f, .48f), Heat.Sat(cool * 2));
        haze = Mix(haze, new V(.19f, .43f, 1), Smooth((cool - .4f) / .60f));
        var a = new Oscillator(fast * .61f, -length * .0097f, rows);
        var b = new Oscillator(fast * .43f, -length * .0073f, rows);
        var c = new Oscillator(fast * 2.41f, -length * .038f, rows);
        var ripple = new Oscillator(fast * 4.73f, -length * .073f, rows);
        var roll = new Oscillator(fast * 6.39f, -length * .0981f, rows);
        haze = Mix(haze, ember, .22f);
        for (int j = 0; j < rows; j++)
        {
            float u = (j + .5f) / rows;
            float d = start + u * length;
            float fade = Smooth((d - start) / Math.Max(1, PeakReach * .30f)) *
                         (1 - Smooth((u - .04f) / .96f)) * (1 - .45f * u);
            float x = a.Next(), y = b.Next(), k = c.Next(), r = ripple.Next(), v = roll.Next();
            float arc = spread * (.30f + u * 1.9f);
            V p = new V(centre.x + arc * x + spread * (.19f * k + .07f * v),
                        centre.y + arc * y + spread * (.24f * k + .074f * r), Aft + d);
            if (motion.HasBend)
                p = p + motion.Delayed(.25f + .43f * u) * (spread * 1.55f);
            float widthScale = StreakWidth * (1 - .24f * Smooth(u / .72f));
            float wide =
                Math.Min(maxSize, Math.Max((4.5f - 2.2f * alternate) * spacingWidth,
                                           spread * widthScale * (6.8f - 2.4f * u + .64f * y + .35f * v)));
            float core = Math.Min(maxSize, Math.Max((3.5f - 1.3f * alternate) * spacingWidth,
                                                    spread * widthScale * (2 - .78f * u + .35f * k)));
            float light = power * fade * (.79f + .15f * y + .15f * k + .12f * v);
            p.z -= .25f * gap * alternate;
            Add(p, wide, haze, (.28f - .07f * alternate) * light * gap / wide, true);
            p.z += .5f * gap * alternate;
            Add(p + new V(y + r, -x + v, 0) * (.20f * spread), core, Mix(haze, ember, .55f * (1 - u)),
                (.14f + .07f * alternate) * light * gap / core, true);
        }
        FarCount = Count - before;
    }
    // Supply the vessel's right vector in the current airflow frame before Scan.
    // A missing or nearly axial vector leaves the original artist path intact.
    public V CraftRight = new V();
    readonly Site[] paired = new Site[18];
    readonly SiteTrack pairedTrack = new SiteTrack(18, 18, true);
    V balanceAxis;
    bool canBalance, balanceValid, companion;
    float balanceAge;
    V ReflectAxis(V v) { return v - balanceAxis * (2 * v.Dot(balanceAxis)); }

    // Compare two orderings of the same exposed shape and incident flow.
    // The signed difference measures the sampling preference. Common offsets,
    // including real asymmetry or slip, are deliberately retained.
    const int Stations = 24;
    readonly float[] shifts = new float[Stations], targets = new float[Stations];
    readonly float[] weightsA = new float[Stations], weightsB = new float[Stations];
    readonly float[] momentsA = new float[Stations], momentsB = new float[Stations];
    void MeasureWake(int start, float scale, float[] weights, float[] moments)
    {
        Array.Clear(weights, 0, Stations);
        Array.Clear(moments, 0, Stations);
        for (int i = start; i < Count; i++)
        {
            Dot d = dots[i];
            float t = (d.p.z - Aft) * scale;
            if (!(t >= 0 && t < Stations - 1))
                continue;
            int j = (int)t;
            float light = Math.Max(d.rgb.x, Math.Max(d.rgb.y, d.rgb.z)) * d.alpha * d.size * d.size;
            float z = (d.p - centre).Dot(balanceAxis);
            float b = (t - j) * light, a = light - b;
            weights[j] += a;
            moments[j] += a * z;
            weights[j + 1] += b;
            moments[j + 1] += b * z;
        }
    }
    void DrawBalanced(float time, float fast, float heat, float power, float length, int quality,
                      float sideView, V tint)
    {
        if (!canBalance || HullLength < .5f || WingPanels < 2 || heat <= .31f)
        {
            balanceValid = false;
            DrawPlasma(time, fast, heat, power, length, quality, sideView, tint);
            return;
        }
        int start = Count;
        float scale = 8 / HullLength;
        bool update = !balanceValid || balanceAge >= .096f;
        if (update)
        {
            // Reuse the outgoing buffer for the companion pass. The normal
            // pass overwrites it before anything reaches the particle system.
            companion = true;
            try
            {
                DrawPlasma(time, fast, heat, power, length, quality, sideView, tint);
                MeasureWake(start, scale, weightsB, momentsB);
            }
            finally
            {
                companion = false;
                Count = start;
                PlasmaCount = SkirtCount = SheetCount = LongStrands = FillCount = 0;
                InteriorCount = FarCount = Highlights = ringRows = ringLanes = 0;
                bulbExtra = SkirtReach = PeakReach = 0;
            }
        }
        DrawPlasma(time, fast, heat, power, length, quality, sideView, tint);
        if (update)
        {
            MeasureWake(start, scale, weightsA, momentsA);
            float cap = Math.Min(.08f * HullLength, .35f * Radius);
            for (int i = 0; i < Stations; i++)
            {
                float correction = 0;
                if (weightsA[i] > .0001f && weightsB[i] > .0001f)
                    correction = .5f * (momentsB[i] / weightsB[i] - momentsA[i] / weightsA[i]);
                correction = Math.Min(cap, Math.Max(-cap, correction));
                correction *= Smooth(i * .5f) * Smooth((Stations - 1 - i) * .25f);
                targets[i] = correction;
                if (!balanceValid)
                    shifts[i] = correction;
            }
            balanceAge = 0;
            balanceValid = true;
        }
        for (int i = start; i < Count; i++)
        {
            float t = (dots[i].p.z - Aft) * scale;
            if (!(t > 0 && t < Stations - 1))
                continue;
            int j = (int)t;
            float shift = shifts[j] + (shifts[j + 1] - shifts[j]) * (t - j);
            V adjusted = dots[i].p + balanceAxis * shift;
            if (Math.Abs(adjusted.x) <= 300 && Math.Abs(adjusted.y) <= 300)
                dots[i].p = adjusted;
        }
    }

    void DrawPlasma(float time, float fast, float heat, float power, float length, int quality,
                    float sideView, V tint)
    {
        int before = Count;
        float ramp = Heat.Sat((heat - .30f) / .70f);
        ramp = ramp * ramp * (3 - 2 * ramp);
        float span = Math.Min(210, TrailLength * Math.Min(12, length));
        PeakReach = Math.Min(295 - Aft, span * (.15f + .85f * ramp));
        if (PeakReach <= 0)
            return;
        // Count is bounded even for large prototypes. Trade lane count for
        // overlap at long range instead of leaving a string of isolated dots.
        int budget = Limit - Count;
        if (budget < 32)
            return;
        float extension = Heat.Sat((length - 12) / (MaxTrail - 12));
        float longSpan = Math.Min(TrailLength * length, RangeLimit(length));
        float goal = extension > 0
                         ? Math.Max(PeakReach, Math.Min(FarLimit - 5 - Aft, longSpan * (.15f + .85f * ramp)))
                         : PeakReach;
        int distant =
            extension > 0 && FarGlow > 0
                ? Math.Min(budget / 4, Math.Min(2200, (int)Math.Ceiling(4 * (goal - .32f * PeakReach))))
                : 0;
        budget -= distant;
        int lanes = Math.Min(RimCount, quality <= 0 ? 5 : quality == 1 ? 10 : quality == 2 ? 15 : 18);
        float r = Math.Max(.1f, Radius);
        if (section.weight > 0)
            power *= 1 + section.weight * ((.52f + .24f * section.blunt) * emission - 1);
        float desired = Math.Max(.06f, Math.Max(.32f * r, .048f * HullLength * (1 - section.weight)));
        // Limit additive saturation looking straight into a streak.
        float strength = power * ramp * (.055f + .945f * sideView) *
                         (quality <= 0   ? 1
                          : quality == 1 ? .82f
                          : quality >= 3 ? .58f
                                         : .67f);
        V core = Mix(tint, new V(1, .91f, .73f), .92f * ramp);
        V cold = Mix(tint, new V(.87f, .08f, .035f), .60f);
        float influence = Smooth(Opening / .64f);
        int skirtBudget = Math.Min(2304, (int)(budget * .34f * influence));
        if (skirtBudget >= 48)
        {
            int firstSkirt = Count;
            DrawSkirt(skirtBudget, fast, power * ramp, core, tint, PeakReach, sideView, goal);
            ScaleLight(firstSkirt, SkirtLight);
            budget -= skirtBudget;
        }
        // Guarantee some room for volume on smaller tiers. On Max the
        // unused portion of the strand budget usually suffices on its own.
        bool volume = FillEnabled && FillDensity > 0 && ringRows >= 2 && fillBlend > .001f;
        if (volume)
            budget -= Math.Min(budget / 5, (int)(fillBlend * (quality == 0   ? 56
                                                              : quality == 1 ? 168
                                                              : quality == 2 ? 350
                                                                             : 420)));
        int reserve = (int)(budget * .30f);
        DrawSheet(fast, reserve, core, tint, strength, PeakReach);
        budget -= reserve;
        lanes = Math.Min(lanes, Math.Max(1, (int)((budget + .70f * HullCount) * desired /
                                                  (2.55f * (PeakReach + HullLength)))));
        int perRow = quality >= 3 ? 16 : quality == 2 ? 13 : quality == 1 ? 8 : 4;
        int rows = 0;
        if (FillEnabled && FillDensity > 0 && budget >= 128)
        {
            float spacingGoal = Math.Max(.16f, Math.Min(1.27f, .45f * r));
            int desiredRows = Math.Max(8, (int)Math.Ceiling(PeakReach * .84f / spacingGoal));
            int targetRows = Math.Min(MaxSlices, (int)Math.Ceiling(PeakReach * .84f / 2.5f));
            if (targetRows * perRow > budget / 4)
                perRow = Math.Max(2, budget / (4 * Math.Max(1, targetRows)));
            rows = Math.Min(Math.Min(quality >= 3   ? MaxSlices
                                     : quality == 2 ? 104
                                     : quality == 1 ? 68
                                                    : 32,
                                     desiredRows),
                            budget / (4 * perRow));
            Array.Clear(slices, 0, rows);
            budget -= rows * perRow;
        }
        float dz = rows == 0 ? 0 : PeakReach * .84f / rows;
        float cool = rows == 0 ? 0 : BlueMix * Smooth(ramp * 1.35f);
        float soften = rows == 0 ? 0 : Heat.Sat(FillDensity);
        LongStrands = lanes;
        int samples = Math.Min(quality >= 3 ? 1300 : 950, budget / lanes);
        float whipScale = Math.Max(.06f, Math.Min(.042f * PeakReach, Math.Max(.88f * r, .23f * WidthRadius)));
        for (int i = 0; i < lanes; i++)
        {
            Site s = companion ? paired[i] : origins[i];
            float seed = Noise(i + 310), phase = 6.283f * seed;
            float reach = PeakReach * (i < 2 ? 1 : .38f + .58f * seed);
            float near = Math.Max(0, Aft - s.p.z);
            float total = near + reach;
            float width = Math.Max(.04f, desired * (.55f + .45f * Noise(i + 95)));
            int n = Math.Min(samples * 3 / 4, Math.Max(24, (int)Math.Ceiling(4.5f * total / width)));
            float gap = total / n;
            V across = new V(-s.normal.y, s.normal.x, 0);
            V radial = s.p - centre;
            radial.z = 0;
            float spacing = Math.Max(.08f, Step);
            var swell = new Oscillator(phase + time * 9, -25, n);
            var noise = new Oscillator(phase * 2 + time * 17, -42, n);
            var large = new Oscillator(phase + time * 3, -10, n);
            var lift = new Oscillator(phase + time * 6, -19, n);
            var lash = new Oscillator(phase * .5f + fast * (21 + 3 * seed), -17 - seed * 6, n);
            var twist = new Oscillator(phase + fast * (30 + 3 * seed), -30 - seed * 5, n);
            var roll = new Oscillator(phase * 2 + fast * 15, -12, n);
            var gust = new Oscillator(phase + fast * 34, -41, n);
            var streak = new Oscillator(phase * 3 + fast * 46, -84, n);
            var patchWave = new Oscillator(phase * 1.6f + fast * 18, -33, n);
            int nextSlice = 0;
            V previous = s.p;
            float responseScale = Math.Min(2.5f * r, .068f * reach);
            for (int j = 0; j < n; j++)
            {
                float u = (j + .5f) / n;
                float d = u * total;
                float tail = Math.Max(0, (d - near) / reach);
                float wave = swell.Next();
                float flicker = noise.Next();
                float fade = (1 - tail) * (1 - .45f * tail);
                float developing = Heat.Sat(d / (r * 5));
                float eddy = large.Next();
                float turbulence = developing * (.13f + 1.2f * tail) * (1 + .65f * motion.Strength);
                float loft = spacing * .25f + r * developing * (.21f + seed * .18f + .04f * wave);
                // Release into a broad shoulder first, then close down
                // gradually. The flow is quiet on skin and fast in free air.
                float wide = Bell(tail) * Spread * (1 - .81f * influence) * (1 - .56f * section.weight);
                // Low incidence in 08Z. Keep steering and the attached sheet.
                // Soften the authored flare at its source before sampling fill.
                float trim = LowWeight > 0 ? LowTrim(d-near) : 0;
                if (trim > 0) wide *= 1 - .84f*trim;
                float collapse = Smooth((tail - .15f) / .83f) * .91f;
                float free = Smooth(tail * 7);
                float tipWhip = free * (.26f + 1.23f * tail) * (1 - .42f * tail * tail);
                float a = lash.Next(), b = twist.Next(), c = roll.Next(), shred = gust.Next();
                float kick = whipScale * tipWhip * (1 + .42f * motion.Strength);
                if (trim > 0) kick *= 1 - .32f*trim;
                float sideways = r * turbulence * (.16f * eddy + .055f * wave) +
                                 kick * (.74f * a + .29f * b + .23f * shred);
                float normal = loft * (1 - .86f * collapse) + r * turbulence * .16f * lift.Next() +
                               wide * (.55f + .18f * seed + .11f * wave) * r + kick * (.72f * c + .34f * b);
                if (StudyY && (guideWeight>0 || CapsuleWeight>0))
                {
                    float quiet = QuietY(d-near,false);
                    sideways *= 1 - quiet;
                    normal += quiet * (loft * (1 - .86f * collapse) - normal);
                }
                else if (guideWeight > 0 && d > near)
                {
                    // Dampen random motion after separation, preserving the
                    // signed response to slip and delayed steering below.
                    float x = (d - near) * invBody;
                    float quiet = .70f * guideWeight * Smooth(x * 6) * (1 - Smooth(x - 1.25f));
                    sideways *= 1 - quiet;
                    normal += quiet * (loft * (1 - .86f * collapse) - normal);
                }
                float scale = .25f * wide - collapse;
                if (companion)
                    sideways = -sideways;
                V p = new V(s.p.x + s.normal.x * normal + radial.x * scale + across.x * sideways,
                            s.p.y + s.normal.y * normal + radial.y * scale + across.y * sideways, s.p.z + d);
                float w = Math.Max(3.65f * gap, width * (.91f + wide * 1.04f + tail * .47f + .14f * wave));
                float pulse = .32f + .12f * seed + .115f * wave + .05f * flicker;
                float mix = Heat.Sat(.52f + .32f * shred + .31f * b + .22f * eddy + .14f * wave);
                float breakup = Heat.Sat(Breakup * free * (.76f + .75f * tail));
                float patch = 1 - breakup * (1 - Smooth((mix - .22f) / .54f));
                if (Realism)
                {
                    // Soften stochastic flashes now that the bright shell no
                    // longer masks variations between individual streaks.
                    pulse = .38f + .42f * (pulse - .38f);
                    patch = .72f + .45f * (patch - .72f);
                }
                float opacity = strength * gap / w * fade * pulse * (.12f + .88f * patch) * (1 - .21f * free);
                V col = Mix(core, tint, .37f * developing + 2.5f * tail);
                col = Mix(col, cold, tail);
                p = Deflect(Fit(p, s, w, wave), s, 1);
                if (trim > 0)
                {
                    // Retract only in the pitch plane. Preserve transverse
                    // displacement in the slip direction and delayed steering.
                    float height = (p - centre).Dot(pitchNormal);
                    p = p - pitchNormal * (.28f * trim * height);
                }
                if (tail > 0 && motion.HasBend)
                {
                    // Delayed steering information moves from the trailing
                    // edge to the distant wake over about half a second.
                    V bend = motion.Delayed(tail * .54f);
                    p = p + bend * (responseScale * Heat.Sat(tail * 5));
                }
                // Interpolate exact cut positions. Fade shorter strands out of
                // the estimate to avoid a sudden shift in the distant wake.
                while (nextSlice < rows && p.z >= Aft + (nextSlice + .5f) * dz)
                {
                    float station = (nextSlice + .5f) * dz;
                    float q = Heat.Sat((Aft + station - previous.z) / Math.Max(.00001f, p.z - previous.z));
                    float weight = 1 - Smooth((station / reach - .68f) / .32f);
                    slices[nextSlice].Sample(previous + (p - previous) * q, weight);
                    nextSlice++;
                }
                previous = p;
                // Localised packets of high emission move downstream.
                // Modulate existing samples to preserve the particle budget.
                float stripe = streak.Next();
                float burst = patchWave.Next();
                float point = Heat.Sat((stripe - .73f) * 3.71f) * Heat.Sat((burst + .08f) * 1.1f);
                point = Heat.Sat(point * Detail * ramp) * (1 - .55f * tail);
                if (point > .4f)
                    Highlights++;
                col = Mix(col, new V(.84f, .95f, 1), point * .95f);
                opacity *= 1 + 2.6f * point;
                if (trim > 0) opacity *= 1 - trim * coreCut;
                // Keep the last faint wisps visible over a range of brightnesses.
                if (i < 2 && tail > .66f)
                    opacity = Math.Max(opacity, strength * .12f * (1 - tail) * Smooth((tail - .66f) / .15f));
                float attached = Heat.Sat(1 - tail * 11);
                float coreWidth = w * (1 - .21f * point - .13f * attached);
                float blend = soften * Smooth(tail * 14) * (1 - Smooth((tail - .44f) / .38f));
                col = Mix(col, new V(.52f, .70f, 1), cool * cool * blend * .84f);
                Add(p, coreWidth, col, opacity * (1 - .21f * blend));
                // A diffuse sheath surrounds each hot strand, sampled at
                // one third of the core frequency with normalized energy.
                if (j % 3 == 1)
                {
                    float halo =
                        w * (4.3f + wide * 1.45f + tail * 1.8f + .53f * eddy) * (1 - .47f * attached);
                    if (trim > 0) halo *= 1 - .22f*trim;
                    float modulation = (.135f + .092f * wide + .038f * wave);
                    if (Realism)
                        modulation = .135f + .4f * (modulation - .135f);
                    Add(p, halo, Mix(Mix(tint, cold, tail), new V(.29f, .48f, 1), cool * cool * blend),
                        strength * (gap * 3 / halo) * fade * modulation *
                            (.21f + .79f * patch));
                }
            }
        }
        int firstFill = Count;
        if (rows > 0)
            DrawFill(rows, perRow, dz, fast, power * ramp * (.015f + .985f * sideView), tint, cool);
        if (volume)
        {
            int cap = quality == 0 ? 164 : quality == 1 ? 490 : quality == 2 ? 1100 : MaxInterior;
            DrawInterior(Math.Min(cap, Limit - Count - distant), fast, power * ramp, tint,
                         BlueMix * Smooth(ramp * 1.35f), sideView);
        }
        ScaleLight(firstFill, InteriorLight);
        if (goal > PeakReach && distant > 0)
        {
            // Reuse spare capacity only after the near wake has been drawn.
            int extra = (int)Math.Ceiling(Math.Max(0, goal - 720) * 1.2f);
            distant = Math.Min(Limit - Count, distant + extra);
            DrawFar(distant, goal, fast, power * ramp * (.015f + .985f * sideView), tint,
                    BlueMix * Smooth(ramp * 1.35f));
            PeakReach = goal;
        }
        PeakReach = Math.Max(PeakReach, SkirtReach);
        PlasmaCount = Count - before;
    }
}
}
