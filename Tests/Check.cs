// Compile with Source/Flow.cs and Source/Guidance.cs. No installed game or Unity runtime needed.
using System;
using Emberwake;
class Check
{
    static int passed;
    static readonly V X = new V(1, 0, 0), Y = new V(0, 1, 0), Z = new V(0, 0, 1);
    static void Require(bool ok, string name)
    {
        if (!ok)
            throw new Exception(name);
    }
    static void Pass(string name)
    {
        Console.WriteLine("PASS   " + name);
        passed++;
    }
    static bool Close(float a, float b) { return Math.Abs(a - b) < 1e-4f; }
    static Solid Stack(float radius, float halfLength, float z)
    {
        return new Solid(Z * z, X, Z, Y * (-1), new V(radius, halfLength, radius));
    }
    static void Valid(Flow f)
    {
        Require(f.Count <= Flow.MaxDots, "over capacity");
        for (int i = 0; i < f.Count; i++)
        {
            Dot d = f.dots[i];
            Require(d.p.Within(300) && d.rgb.Within(1) && d.alpha > 0 && d.alpha <= 1 && d.size > 0 &&
                        d.size <= 8,
                    "bad dot");
        }
    }
    // Synthetic 20 m delta with a sharp nose.
    internal class Delta : ISurface
    {
        public bool missing;
        public float Rear
        {
            get {
                return 10;
            }
        }
        public bool Select(int i, Solid s, int cells) { return true; }
        public float Front(float x, float y)
        {
            if (missing)
                return Flow.Miss;
            float distance = (float)Math.Sqrt(x * x + y * y);
            float shell = distance < 1.35f ? -10 + distance * 5 : Flow.Miss;
            float wing = Math.Abs(y) < .27f && Math.Abs(x) < 6 ? -1 + 1.34f * Math.Abs(x) : Flow.Miss;
            return Math.Min(shell, wing);
        }
    }
    static float MaxZ(Flow f)
    {
        float z = -999;
        for (int i = 0; i < f.Count; i++)
            z = Math.Max(z, f.dots[i].p.z);
        return z;
    }
    static double Light(Flow f)
    {
        double sum = 0;
        for (int i = 0; i < f.Count; i++)
            sum += f.dots[i].alpha;
        return sum;
    }
    static void Upgrade()
    {
        Airflow a = new Airflow();
        Require(a.Resolve(true, 0, new V(), X).x == -1 && a.Source == AirSource.Nose, "static");
        Pass("parked Auto flows from nose to tail");
        Require(a.Resolve(true, 261, Z, X).z == -1 && a.Source == AirSource.Flight, "moving");
        Require(a.Resolve(true, 20, Z, X).z == -1 && a.Resolve(true, 11, Z, X).x == -1 &&
                    a.Resolve(true, 20, Z, X).x == -1,
                "speed state");
        Pass("moving Auto follows velocity with low speed hysteresis");
        a.Mode = PreviewMode.Tail;
        Require(a.Resolve(true, 261, Z, X).x == 1 && a.Resolve(false, 1157, Z, X).z == -1, "tail mode");
        a.Mode = PreviewMode.Nose;
        Require(a.Resolve(true, 261, Z, X).x == -1 && a.Resolve(false, 1157, Z, X).z == -1, "nose mode");
        a.Reset();
        Require(a.Mode == PreviewMode.Auto, "reset");
        Pass("manual preview modes never reverse live flow");
        var f = new Flow();
        f.shapes[0] = new Solid(new V(), X, Y, Z, new V(6, 1.4f, 10));
        var surface = new Delta();
        f.Scan(1, surface);
        Require(f.TracedParts == 1 && f.EstimatedParts == 0 && f.SkinCount > 30 && f.SkinCount < 200,
                "profile");
        V color = Flow.Tint("Kerbin");
        f.Draw(3, 1, 1, 1, color, true, false, false);
        Require(MaxZ(f) > 5 && MaxZ(f) < 8, "sweep");
        Pass("swept leading edge replaces rectangular proxy");
        surface.missing = true;
        f.Scan(1, surface);
        Require(f.EstimatedParts == 1 && f.TracedParts == 0 && f.SkinCount > 0, "fallback");
        surface.missing = false;
        f.Scan(1, surface);
        Pass("missing collider data falls back to aerodynamic bounds");
        f.Draw(3, .3f, 1, 1, color, true, true, true, 6, 12, 2);
        double low = Light(f);
        int total = f.Count;
        Require(f.PlasmaCount == 0, "plasma too early");
        f.Draw(3, .3f, 1, 1, color, true, true, true, 0, 5, 2);
        Require(low == Light(f) && f.Count == total, "onset changed");
        Pass("soft onset unaffected by bright plasma controls");
        int previous = 0;
        for (int q = 0; q < 3; q++)
        {
            f.Draw(3, 1, 1.62f, 2, color, true, true, true, 3.65f, 7, q);
            Valid(f);
            Console.WriteLine("20 m synthetic delta   " + f.Count + " / " + f.Limit + " particles, " +
                              f.PlasmaCount + " plasma, farthest " + (MaxZ(f) - f.Aft).ToString("F1") +
                              " m aft");
            Require(f.Count > previous && f.Count <= f.Limit && f.PlasmaCount > 0 && MaxZ(f) - f.Aft > 125 &&
                        MaxZ(f) - f.Aft <= 140,
                    "streaks");
            previous = f.Count;
        }
        Pass("0.3 DeltaPreset settings at all density levels, seven-length target");
        f.Draw(4, 1, 1, 1, color, false, false, false, 1, 2, 1);
        double dim = Light(f);
        float shortZ = MaxZ(f);
        f.Draw(4, 1, 1, 1, color, false, false, false, 5, 2, 1);
        Require(Light(f) > dim * 3 && MaxZ(f) < shortZ + 2, "brightness");
        f.Draw(4, 1, 1, 1, color, false, false, false, 5, 12, 1);
        Require(MaxZ(f) > shortZ + 120 && MaxZ(f) <= 220 && f.PeakReach == 210, "long trail");
        Pass("independent brightness, length and 210 m ceiling");
        double bright = Light(f);
        f.Draw(4, 1, 1, 1, color, false, false, false, 5, 12, 1, 0);
        Require(Light(f) < bright * .1, "end on");
        Pass("end-on view reduces additive stacking");
        f.Draw(4, 1, 1, 1, color, false, false, false, 0, 12, 1);
        Require(f.Count == 0 && f.PlasmaCount == 0, "all off");
        Pass("all four layers off clears all particles");
        for (int i = 0; i <= 100; i++)
        {
            float h = i * .01f;
            for (int q = 0; q < 3; q++)
            {
                f.Draw(i * .2f, h, 4, 2, color, true, true, true, 6, 12, q);
                Valid(f);
                Require(f.Count <= f.Limit, "quality cap");
            }
        }
        Pass("maximum controls over 303 heat and density combinations");
    }
    static void GuidanceTests(float clearance = .12f)
    {
        var f = new Flow();
        f.shapes[0] = new Solid(new V(), X, Y, Z, new V(6, 1.4f, 10));
        f.Scan(1, new Delta());
        f.Clearance = clearance;
        var color = Flow.Tint("Kerbin");
        for (int style = 0; style < 2; style++)
        {
            int count = 0, breaches = 0, uncorrected = 0;
            float closest = 999, farthest = 0;
            for (int trial = 0; trial < 2; trial++)
            {
                f.FollowSkin = trial == 1;
                for (int frame = 0; frame < 60; frame++)
                {
                    f.Draw(frame / 30f, 1, 1.62f, 2, color, false, style == 1, false, style == 0 ? 3.65f : 0,
                           7, 2);
                    for (int j = 0; j < f.Count; j++)
                    {
                        V p = f.dots[j].p;
                        if (p.z >= 10 || p.z <= -10)
                            continue;
                        float shell =
                            (float)Math.Sqrt(p.x * p.x + p.y * p.y) - Math.Min(1.35f, (p.z + 10) / 5);
                        float wing =
                            Math.Max(Math.Abs(p.y) - .27f, Math.Abs(p.x) - Math.Min(6, (p.z + 1) / 1.34f));
                        float gap = Math.Min(shell, wing);
                        if (trial == 0)
                        {
                            if (gap < 0)
                                uncorrected++;
                            continue;
                        }
                        count++;
                        if (gap < 0)
                            breaches++;
                        closest = Math.Min(closest, gap);
                        farthest = Math.Max(farthest, gap);
                    }
                }
            }
            Console.WriteLine("20 m synthetic delta, 60 frames   " + count + " centres, " + breaches +
                              " inside, " + uncorrected + " inside with guidance bypassed");
            Require(uncorrected > 0 && count > 10000 && breaches == 0 && closest > 0 && farthest < .65f,
                    "skin fit");
            Pass(style == 0 ? "plasma clears the widening synthetic body and wings"
                            : "near wake clears the widening synthetic body and wings");
        }
        if (clearance < .12f)
            return;
        var field = new Sections();
        field.Begin(5, -3, -3, 1, -5, 5);
        field.Span(3, 3, -5, 5);
        field.Span(3, 4, 0, 2);
        field.Finish();
        int path = field.Path(new Site(new V(), Y, 0));
        float low = field.Guide(Z, path, .05f, .1f, 0, 2).y, high = field.Guide(Z, path, .30f, .1f, 0, 2).y;
        Require(low > 1.5f && Close(high - low, .25f) && Close(field.Guide(Z * 8, path, .3f, .2f, 0, 2).y, 0),
                "gap and release");
        Pass("adjustable stand-off follows the shoulder and releases beyond the tail");
        f.Draw(3, 1, 1, 1, color, false, false, true, 0, 7, 2);
        Require(f.Count > 100, "sparks missing");
        for (int i = 0; i < f.Count; i++)
            Require(f.dots[i].rgb.z >= .99f && f.dots[i].rgb.x <= f.dots[i].rgb.z, "blue sparks");
        Pass("white and blue spark spectrum");
        f.Detail = 0;
        f.Draw(3, 1, 1, 1, color, false, false, false, 3.65f, 7, 2);
        Require(f.Highlights == 0, "highlights off");
        f.Detail = 1.2f;
        f.Draw(3, 1, 1, 1, color, false, false, false, 3.65f, 7, 2);
        Require(f.Highlights > 0 && f.Highlights < f.PlasmaCount / 5, "highlight count");
        Pass("localised emission packets with independent off setting");
        var motion = f.motion;
        motion.Reset();
        for (int i = 0; i < 60; i++)
            motion.Advance(1f / 60, X * .005f, 2, false);
        Require(motion.Strength == 0 && Math.Abs(motion.Phase - 1.32f) < .01f, "jitter");
        Pass("steady motion rejects low-rate jitter");
        float initial = motion.Phase;
        for (int i = 0; i < 9; i++)
            motion.Advance(1f / 60, X * .55f, 16, false);
        Require(motion.Strength > .94f && motion.Phase - initial > .58f && motion.Delayed(.32f).x == 0 &&
                    motion.Delayed(0).x > .9f,
                "turn onset");
        Pass("steering acceleration and delayed tail response");
        for (int i = 0; i < 18; i++)
            motion.Advance(1f / 60, new V(), 16, false);
        Require(motion.Delayed(.31f).x > motion.Delayed(0).x, "transport");
        for (int i = 0; i < 100; i++)
            motion.Advance(1f / 60, new V(), 16, false);
        Require(motion.Strength < .003f, "release");
        Pass("steering impulse travels down the wake then settles");
        motion.Reset();
        motion.TestTurn();
        motion.Advance(.05f, new V(), 0, false);
        Require(motion.Strength == 0, "test turn in live flight");
        motion.TestTurn();
        motion.Advance(.05f, new V(), 0, true);
        Require(motion.Strength > .5f, "no test impulse");
        float phase = motion.Phase;
        motion.Advance(0, X, 10, true);
        Require(motion.Phase == phase, "pause");
        motion.Reset();
        Require(motion.Phase == 0 && motion.Delayed(0).x == 0 && motion.Strength == 0, "reset");
        Pass("preview test isolation, pause and reset");
        motion.Advance(.05f, X, 1, false);
        float thin = motion.Strength;
        motion.Reset();
        motion.Advance(.05f, X, 20, false);
        Require(motion.Strength > thin && thin > 0, "loading");
        Pass("dynamic pressure weights live steering response");
    }
    // Alpha-weighted RMS radius in a band behind the craft.
    static double Radius(Flow f, float start, float end)
    {
        double sum = 0, total = 0;
        for (int i = 0; i < f.Count; i++)
        {
            var d = f.dots[i];
            float t = (d.p.z - f.Aft) / f.PeakReach;
            if (t < start || t > end)
                continue;
            sum += (d.p.x * d.p.x + d.p.y * d.p.y) * d.alpha;
            total += d.alpha;
        }
        Require(total > 0, "empty wake");
        return Math.Sqrt(sum / total);
    }
    static void FieldTests()
    {
        var color = Flow.Tint("Kerbin");
        var f = new Flow();
        f.shapes[0] = Stack(2, .5f, 0);
        f.Scan(1);
        int faces = f.ExposedCells, channels = f.FeedCount;
        Require(faces == f.SkinCount && faces > f.RimCount && faces > channels, "front surface");
        f.shapes[1] = Stack(1, .2f, 2);
        f.Scan(2);
        Require(f.ExposedCells == faces && f.FeedCount == channels, "hidden part contributed");
        Pass("windward cells contribute once, hidden stack adds no sources");
        f.Scan(0);
        Require(f.ExposedCells == 0 && f.FeedCount == 0, "stale sources");
        f.shapes[0] = new Solid(new V(), X, Y, Z, new V(6, 1.4f, 10));
        f.Scan(1, new Delta());
        f.Clearance = .23f;
        f.Draw(1, .84f, 3.8f, 2, color, true, true, true, 6, 6.73f, 2);
        Console.WriteLine("0.4 DeltaPreset settings on test delta   " + f.ExposedCells + " cells, " +
                          f.FeedCount + " outlets, " + f.LongStrands + " filaments, " + f.SheetCount +
                          " sheet particles, " + f.Count + " total");
        Require(f.SheetCount > f.FeedCount && f.FeedCount > f.LongStrands && f.ActiveSparks == 112 &&
                    f.Count <= 12000,
                "sheet");
        Pass("continuous surface layer, sparks and long filaments share Ultra budget");
        f.AdvanceVisuals(.1f);
        Require(Close(f.SparkClock, .45f) && Close(f.TailClock, .10f), "speed defaults");
        f.SparkSpeed = 8;
        f.TailSpeed = .4f;
        f.AdvanceVisuals(0);
        Require(Close(f.SparkClock, .45f) && Close(f.TailClock, .10f), "time jump");
        f.AdvanceVisuals(.1f);
        Require(Close(f.SparkClock, 1.25f) && Close(f.TailClock, .14f), "speed adjustment");
        Pass("4.5x spark timing, independent tail rate, continuous speed changes and pause");
        double shoulder = 0, far = 0, flat = 0, unbroken = 0, broken = 0;
        f.SparkSpeed = 4.5f;
        f.TailSpeed = 1;
        for (int frame = 0; frame < 60; frame++)
        {
            f.AdvanceVisuals(1f / 60);
            f.Spread = 1;
            f.Breakup = 1;
            f.Draw(frame / 60f, .84f, 3.8f, 2, color, false, false, false, 6, 6.73f, 2);
            shoulder += Radius(f, .12f, .22f);
            far += Radius(f, .65f, .8f);
            broken += Light(f);
            f.Breakup = 0;
            f.Draw(frame / 60f, .84f, 3.8f, 2, color, false, false, false, 6, 6.73f, 2);
            unbroken += Light(f);
            f.Spread = 0;
            f.Breakup = 1;
            f.Draw(frame / 60f, .84f, 3.8f, 2, color, false, false, false, 6, 6.73f, 2);
            flat += Radius(f, .12f, .22f);
        }
        Console.WriteLine(
            "Plasma RMS radius, 60 frames   shoulder {0:F2} m, bloom off {1:F2} m, far {2:F2} m",
            shoulder / 60, flat / 60, far / 60);
        Require(shoulder > 1.2 * flat && shoulder > 1.2 * far, "bloom then taper");
        Pass("measured wake expands behind the tail and narrows downstream");
        Require(broken < .95 * unbroken && broken > .25 * unbroken, "breakup");
        Pass("breakup reduces integrated opacity without losing the wake");
        f.motion.TestTurn();
        for (int i = 0; i < 90; i++)
        {
            f.Spread = 1.8f;
            f.Breakup = 2;
            f.SparkSpeed = 8;
            f.TailSpeed = 1.75f;
            f.motion.Advance(1f / 60, new V(), 5, true);
            f.AdvanceVisuals(1f / 60);
            f.Draw(i / 60f, 1, 4, 2, color, true, true, true, 6, 12, i % 3);
            Valid(f);
            Require(f.Count <= Flow.Capacity(i % 3) && f.ActiveSparks > 0 && f.SheetCount > 0,
                    "motion limits");
        }
        Pass("maximum motion, correction and spread at all three density limits");
    }
    static void DeltaPreset(Flow f, float clock, int q = 2)
    {
        f.Draw(clock, .84f, 3.80f, 2, Flow.Tint("Kerbin"), true, true, true, 6, 6.73f, q);
    }
    // Approximate an overhead, additive view using the same radial falloff as Flight.
    // Count illuminated points in the gaps between the central and outboard trails.
    static int LitSamples(Flow f)
    {
        int lit = 0;
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 6; i++)
                for (int j = 0; j < 9; j++)
                {
                    float x = side * (2.75f + i * .55f), z = f.Aft + f.PeakReach * (.08f + .02f * j);
                    double sum = 0;
                    for (int k = f.Count - f.PlasmaCount; k < f.Count; k++)
                    {
                        Dot d = f.dots[k];
                        float a = x - d.p.x, b = z - d.p.z;
                        float r2 = 4 * (a * a + b * b) / (d.size * d.size);
                        if (r2 < 1)
                            sum += d.alpha * (Math.Exp(-5 * r2) - .00674) / .99326;
                    }
                    if (sum > .14)
                        lit++;
                }
        return lit;
    }
    static double FillLight(Flow f)
    {
        double total = 0;
        for (int i = f.Count - f.FillCount; i < f.Count; i++)
            total += f.dots[i].alpha;
        return total;
    }
    static void FillTests()
    {
        var f = new Flow();
        f.shapes[0] = new Solid(new V(), X, Y, Z, new V(6, 1.4f, 10));
        f.Scan(1, new Delta());
        f.Clearance = .08f;
        f.Detail = .63f;
        f.SparkSpeed = 1.69f;
        f.TailSpeed = 1.65f;
        f.Breakup = .62f;
        f.ProjectedAxis = X;
        int empty = 0, filled = 0, highest = 0;
        for (int k = 0; k < 30; k++)
        {
            f.AdvanceVisuals(1f / 30);
            f.FillEnabled = false;
            DeltaPreset(f, k / 30f);
            Require(f.FillCount == 0, "toggle");
            empty += LitSamples(f);
            double old = Light(f);
            int count = f.Count;
            f.FillEnabled = true;
            f.FillDensity = 0;
            DeltaPreset(f, k / 30f);
            Require(count == f.Count && old == Light(f) && f.FillCount == 0, "zero fill");
            f.FillDensity = 1;
            DeltaPreset(f, k / 30f);
            filled += LitSamples(f);
            highest = Math.Max(highest, f.Count);
            Require(f.FillCount > 0 && f.Count <= f.Limit && f.FillCount < f.PlasmaCount,
                    "DeltaPreset fill budget");
            for (int i = f.Count - f.FillCount; i < f.Count; i++)
                Require(f.dots[i].p.z > f.Aft && f.dots[i].p.z < f.Aft + .85f * f.PeakReach, "fill extents");
        }
        Console.WriteLine("Synthetic overhead view, 30 frames   {0} of 3240 gap samples lit without fill, " +
                              "{1} with fill. Peak count {2}",
                          empty, filled, highest);
        Require(filled > empty + 300 && filled > 1620, "unfilled interior");
        Pass("projected gap coverage improves between wingtip and centre streams");
        Pass("fill stays downstream and clears on toggle or zero density");
        double broad = FillLight(f);
        f.ProjectedAxis = Y;
        DeltaPreset(f, 29 / 30f);
        Require(FillLight(f) > 0 && FillLight(f) < .88 * broad, "profile stacking");
        Pass("edge-on wing view reduces additive fill stacking");
        f.ProjectedAxis = X;
        for (int palette = 0; palette < 3; palette++)
        {
            f.BlueMix = palette == 0 ? 0 : palette == 1 ? .38f : 1;
            DeltaPreset(f, 1);
            double r = 0, g = 0, b = 0;
            for (int i = f.Count - f.FillCount; i < f.Count; i++)
            {
                Dot d = f.dots[i];
                r += d.rgb.x * d.alpha;
                g += d.rgb.y * d.alpha;
                b += d.rgb.z * d.alpha;
            }
            Require(palette == 0   ? r > g && g > b
                    : palette == 1 ? r > b && b > g
                                   : b > g && g > r,
                    "palette");
        }
        Pass("warm, rose and blue palettes have distinct channel ordering");
        f.ResetFill();
        f.FillWidth = .55f;
        DeltaPreset(f, 1);
        double narrow = Radius(f, .08f, .23f);
        f.FillWidth = 1.6f;
        DeltaPreset(f, 1);
        Require(Radius(f, .08f, .23f) > narrow, "width");
        double full = FillLight(f);
        f.FillDensity = .4f;
        DeltaPreset(f, 1);
        Require(FillLight(f) > 0 && FillLight(f) < .50 * full, "density");
        Pass("independent adjustable fill width and density");
        f.FillDensity = 2;
        f.motion.TestTurn();
        for (int k = 0; k < 90; k++)
        {
            f.motion.Advance(1f / 60, new V(), 1, true);
            f.AdvanceVisuals(1f / 60);
            DeltaPreset(f, k / 60f, k % 3);
            Valid(f);
            Require(f.FillCount > 0 && f.Count <= f.Limit, "correction");
        }
        f.Draw(1, .30f, 4, 2, Flow.Tint("Kerbin"), true, true, true, 6, 7, 2);
        Require(f.FillCount == 0, "cold fill");
        f.Draw(1, 1, 4, 2, Flow.Tint("Kerbin"), true, true, true, 0, 7, 2);
        Require(f.FillCount == 0, "disabled plasma");
        Pass("maximum fill during turns stays bounded and follows plasma heat gate");
    }
    internal class Hinged : ISurface
    {
        public float deflection;
        public float Rear
        {
            get {
                return 10;
            }
        }
        public bool Select(int i, Solid s, int cells) { return true; }
        public float Front(float x, float y)
        {
            float radial = (float)Math.Sqrt(x * x + y * y);
            float fore = radial < 1.35f ? -10 + radial * 5 : Flow.Miss;
            float ax = Math.Abs(x);
            if (ax < 6 && Math.Abs(y) < .27f)
                fore = Math.Min(fore, -1 + ax * 1.34f);
            // Analytic hinge across the outboard wing, positive deflection up.
            if (ax > 3.4f && ax < 5.8f && Math.Abs(deflection) > .001f)
            {
                float u = y / deflection;
                if (u > 0 && u <= 1)
                    fore = Math.Min(fore, 7.5f + u * 2.5f);
            }
            return fore;
        }
    }
    static double Panel(Flow f)
    {
        // Freeze the visual phase to isolate retargeting from oscillation.
        f.Draw(2, .88f, 1.18f, 2, Flow.Tint("Kerbin"), true, false, false);
        double total = 0;
        for (int i = 0; i < f.Count; i++)
        {
            Dot d = f.dots[i];
            if (Math.Abs(d.p.x) > 3 && d.p.y > .6f)
                total += d.alpha;
        }
        return total;
    }
    static void Transitions()
    {
        var f = new Flow();
        f.shapes[0] = new Solid(new V(), X, Y, Z, new V(6, 1.4f, 10));
        var surface = new Hinged();
        f.Scan(1, surface);
        Panel(f);
        int observed = f.WrapCount;
        Require(observed > 8, "tip detection");
        int coverage = 0;
        for (int k = 0; k < 30; k++)
        {
            float z = -10 + k * .1f;
            bool found = false;
            for (int i = f.Count - observed; i < f.Count; i++)
                if (Math.Abs(f.dots[i].p.z - z) < .20f && f.dots[i].alpha > .01f)
                    found = true;
            if (found)
                coverage++;
        }
        Console.WriteLine("Pointed test delta   " + coverage + "/30 nose stations covered by " + observed +
                          " wrap particles");
        Require(coverage >= 27, "tip gap");
        f.WrapGain = 0;
        Panel(f);
        Require(f.WrapCount == 0, "wrap off");
        f.WrapGain = 1;
        f.Draw(1, 1, 1, 2, X, false, false, false);
        Require(f.Count == 0 && f.WrapCount == 0, "glow off");
        Pass("tip wrap bridges the first three metres and obeys both switches");
        f.shapes[0] = Stack(2, .5f, 0);
        f.Scan(1);
        Panel(f);
        Require(f.WrapCount == 0, "flat cap");
        Pass("flat shield retains the original distributed glow");
        f.shapes[0] = new Solid(new V(), X, Y, Z, new V(6, 1.4f, 10));
        surface.deflection = 1.35f;
        f.Scan(1, surface);
        double full = Panel(f);
        surface.deflection = 0;
        f.Scan(1, surface);
        Require(full > 1 && Panel(f) == 0, "flap fixture");
        surface.deflection = 1.35f;
        f.Scan(1, surface, true);
        Require(f.Changing && Panel(f) == 0, "first frame");
        double largest = 0, prior = 0;
        for (int i = 1; i <= 10; i++)
        {
            f.AdvanceVisuals(1f / 60);
            double level = Panel(f) / full;
            Require(level >= prior - .0001 && level <= 1.001, "monotonic response");
            largest = Math.Max(largest, level - prior);
            prior = level;
        }
        Console.WriteLine(
            "Hinge step, frozen phase at 60 fps   peak single-frame increase {0:F1}% of full panel glow",
            largest * 100);
        Require(largest < .16 && !f.Changing && prior > .999, "step response");
        Pass("newly exposed panel lights progressively and settles");
        surface.deflection = 0;
        f.Scan(1, surface, true);
        f.AdvanceVisuals(.08f);
        double midway = Panel(f);
        Require(midway > .25 * full && midway < .65 * full, "retraction");
        surface.deflection = 1.35f;
        f.Scan(1, surface, true);
        Require(Math.Abs(Panel(f) - midway) < .0001, "retarget position");
        f.AdvanceVisuals(0);
        Require(Math.Abs(Panel(f) - midway) < .0001, "pause");
        f.AdvanceVisuals(.02f);
        Require(Panel(f) > midway, "reverse");
        Pass("mid-transition reversal continues from displayed brightness and respects pause");
        for (int hz = 30; hz <= 120; hz *= 2)
        {
            surface.deflection = 1.35f;
            f.Scan(1, surface);
            surface.deflection = 0;
            f.Scan(1, surface, true);
            for (int i = 0; i < hz / 10; i++)
                f.AdvanceVisuals(1f / hz);
            Require(Math.Abs(Panel(f) / full - .228515625) < .001, "elapsed time");
        }
        Pass("matched transition at 30, 60 and 120 fps");
        for (int i = 0; i < 180; i++)
        {
            if (i % 5 == 0)
            {
                surface.deflection = 1.25f * (float)Math.Sin(i * .137);
                f.Scan(1, surface, true);
            }
            f.AdvanceVisuals(1f / 60);
            f.Draw(i / 60f, .88f, 1.18f, 2, Flow.Tint("Kerbin"), true, true, true, 6, 12, i % 3);
            Valid(f);
            Require(f.Count <= f.Limit && f.WrapCount > 0 && f.FillCount > 0, "animated budget");
        }
        Pass("repeated reversing hinge remains bounded with all layers at every particle tier");
        f.Scan(0, null, true);
        Panel(f);
        Require(!f.Changing && f.Count == 0, "empty transfer");
        f.Scan(1, surface, true);
        Require(!f.Changing, "fresh switch");
        f.SmoothSeconds = 0;
        surface.deflection = 1.35f;
        f.Scan(1, surface, true);
        Require(!f.Changing && Math.Abs(Panel(f) - full) < .0001, "instant mode");
        Pass("empty vessel, initial scan and manual instant mode clear the old pose");
    }
    internal class Needle : ISurface, IVisualTip
    {
        public bool model = true;
        public float Rear
        {
            get {
                return 10;
            }
        }
        public bool Select(int i, Solid s, int cells) { return true; }
        public float Front(float x, float y)
        {
            float r = (float)Math.Sqrt(x * x + y * y);
            float shell = r < 1.35f ? Math.Max(-7.75f, -12.2f + 6.5f * r) : Flow.Miss;
            float wing = Math.Abs(y) < .27f && Math.Abs(x) < 6 ? -1 + Math.Abs(x) * 1.34f : Flow.Miss;
            return Math.Min(shell, wing);
        }
        public bool TryTip(Solid[] s, int count, V p, float step, float length, out V tip)
        {
            tip = new V(0, 0, -12.2f);
            return model;
        }
    }
    static float LeadingDot(Flow f)
    {
        float nose = Flow.Miss;
        for (int j = f.Count - f.HullCount; j < f.Count; j++)
            nose = Math.Min(nose, f.dots[j].p.z);
        return nose;
    }
    static void HullTests()
    {
        var f = new Flow { HullGain = 1, ProjectedAxis = X };
        var needle = new Needle();
        f.shapes[0] = new Solid(new V(), X, Y, Z, new V(6, 1.4f, 10));
        f.Scan(1, needle);
        V tint = Flow.Tint("Kerbin");
        Require(f.ModelTip && f.TipExtension > 4 && f.TipExtension < 4.6 && Close(f.HullLength, 20),
                "visual extension");
        for (int q = 0; q < 3; q++)
        {
            f.Draw(1, .88f, 1.18f, 2, tint, true, false, false, 0, 12, q);
            Valid(f);
            Require(f.HullCount > 0 && LeadingDot(f) < -12.19f, "cap priority");
            f.Draw(1, .88f, 1.18f, 2, tint, true, true, true, 6, 12, q);
            Valid(f);
            Console.WriteLine("Tier {0}   {1} hull, {2} fill, {3}/{4} total", q, f.HullCount, f.FillCount,
                              f.Count, f.Limit);
            Require(f.HullCount > 0 && f.FillCount > 0 && f.Count <= f.Limit && f.ActiveSparks > 0,
                    "shared budget");
        }
        Pass("model tip reaches beyond short collider at every quality without extending the wake length");
        f.Draw(1, .88f, 1.18f, 2, tint, true, false, false, 0, 12, 2);
        int flags = 0, covered = 0;
        for (int k = -24; k <= 20; k++)
        {
            bool found = false;
            for (int j = f.Count - f.HullCount; j < f.Count; j++)
            {
                V v = f.dots[j].p;
                if (v.x < -5.75f)
                    flags |= 1;
                if (v.x > 5.75f)
                    flags |= 2;
                if (v.y < -1.25f)
                    flags |= 4;
                if (v.y > 1.25f)
                    flags |= 8;
                if (Math.Abs(v.z - k * .5f) < .26f)
                    found = true;
            }
            if (found)
                covered++;
        }
        Console.WriteLine("Synthetic delta   {0}/45 longitudinal stations with nearby hull particles",
                          covered);
        Require(flags == 15 && covered == 45, "skin coverage");
        Pass("upper and lower hull, both wingtips and continuous longitudinal sampling on test delta");
        f.Draw(1, .88f, 1.18f, 2, tint, false, true, true, 6, 12, 2);
        Require(f.HullCount == 0 && f.FillCount > 0, "glow independence");
        f.Draw(1, .15f, 1.18f, 2, tint, true, false, false);
        Require(f.HullCount == 0, "early heat");
        f.HullGain = 0;
        f.Draw(1, .88f, 1.18f, 2, tint, true, false, false);
        Require(f.HullCount == 0 && f.Count > 0, "hull switch");
        Pass("hull obeys heat ramp and both switches while other layers remain available");
        f.HullGain = 1;
        needle.model = false;
        f.Scan(1, needle);
        Require(!f.ModelTip && f.TipExtension > 1.8 && f.TipExtension < 2.5, "fallback");
        f.ExtraReach = .10f;
        f.Scan(1, needle);
        f.Draw(1, .88f, 1.18f, 2, tint, true, false, false, 0, 12, 2);
        Require(!f.ModelTip && LeadingDot(f) < -11.99f && Close(f.HullLength, 20), "extra reach");
        f.ExtraReach = 0;
        f.Scan(1, null);
        Require(!f.ModelTip && f.TipExtension == 0 && f.HullSites > 0, "estimated hull");
        Pass("narrow scan fallback, manual extension and estimated hull");
        var hinge = new Hinged();
        f.Scan(1, hinge);
        for (int i = 0; i < 120; i++)
        {
            if (i % 5 == 0)
            {
                hinge.deflection = 1.35f * (float)Math.Cos(i * .25);
                f.Scan(1, hinge, true);
            }
            f.AdvanceVisuals(1f / 60);
            f.Draw(i / 60f, .88f, 1.18f, 2, tint, true, true, true, 6, 12, (i / 40) % 3);
            Valid(f);
            Require(f.HullCount > 0 && f.FillCount > 0 && f.Count <= f.Limit, "animated hull");
        }
        f.Scan(0, null, true);
        f.Draw(1, .88f, 1.18f, 2, tint, true, true, true, 6, 12, 2);
        Require(f.Count == 0 && f.HullSites == 0 && f.HullCount == 0 && !f.ModelTip, "empty hull");
        Pass("repeated hinge reversals stay bounded and vessel removal clears the hull");
    }
    internal class TestWings : Needle, IWingSource
    {
        public TestWings() { model = false; }
        public float hinge;
        public int panels = 2;
        public void TraceWings(WingEdges edges)
        {
            for (int i = 0; i < panels; i++)
            {
                float side = i % 2 == 0 ? 1 : -1;
                edges.Begin();
                edges.Point(new V(0, 0, -12.2f));
                edges.Point(new V(side * 6.95f, hinge, 7.25f));
                edges.Point(new V(side * 6.95f, hinge, 10f));
                edges.Point(new V(0, 0, 10f));
                edges.Finish(i);
            }
        }
    }
    static void ExtendedChecks()
    {
        V tint = Flow.Tint("Kerbin");
        var f = new Flow { HullGain = 1, ProjectedAxis = X };
        f.shapes[0] = new Solid(new V(), X, Y, Z, new V(6, 1.4f, 10));
        var wing = new TestWings();
        f.Scan(1, wing);
        Require(f.WingPanels == 2 && !f.ModelTip && Close(f.HullLength, 20), "direct outlines");
        int[] capacities = { 3200, 6400, 12000, 18000 };
        for (int q = 0; q < 4; q++)
        {
            f.Draw(1, .88f, 1.18f, 2, tint, true, false, false, 0, 12, q);
            Valid(f);
            float minX = 0, maxX = 0, minZ = 0;
            for (int j = f.Count - f.HullCount - f.WingCount; j < f.Count - f.HullCount; j++)
            {
                V p = f.dots[j].p;
                minX = Math.Min(minX, p.x);
                maxX = Math.Max(maxX, p.x);
                minZ = Math.Min(minZ, p.z);
            }
            Require(minX < -6.92f && maxX > 6.92f && minZ < -12.19f, "corners and nose");
            Require(f.Limit == capacities[q], "quality cap");
        }
        Pass("both swept tips and nose extend past the 12 m collider span at all four tiers");
        wing.hinge = 1.24f;
        f.Scan(1, wing, true);
        float prior = 0;
        for (int i = 1; i <= 10; i++)
        {
            f.AdvanceVisuals(1f / 60);
            f.Draw(1, .88f, 1.18f, 2, tint, true, false, false, 0, 12, 3);
            float y = 0;
            for (int j = f.Count - f.HullCount - f.WingCount; j < f.Count - f.HullCount; j++)
                y = Math.Max(y, f.dots[j].p.y);
            Require(y >= prior - .001f && y - prior < .25f, "panel eased");
            prior = y;
        }
        Require(prior > 1.2f && !f.Changing, "panel target");
        Pass("procedural panel follows the existing 160 ms transition");
        wing.hinge = 0;
        f.Scan(1, wing);
        for (int q = 0; q < 4; q++)
        {
            f.Draw(1, 1, 1.18f, 2, tint, true, true, true, 6, 12, q);
            Require(f.PeakReach == 210 && f.FarCount == 0, "legacy reach");
            Valid(f);
            float prev = f.PeakReach;
            for (int i = 13; i <= 36; i++)
            {
                f.Draw(1, 1, 1.18f, 2, tint, true, true, true, 6, i, q);
                CheckLong(f);
                Require(f.FarCount > 0 && f.PeakReach > prev && f.PeakReach <= 720, "increasing range");
                prev = f.PeakReach;
            }
            Console.WriteLine("Tier {0}    {1}/{2} particles, {3} distant, last point {4:F1} m aft", q,
                              f.Count, f.Limit, f.FarCount, MaxZ(f) - f.Aft);
            Require(f.WingCount > 0 && f.PeakReach == 720 && MaxZ(f) - f.Aft > 640 && f.FillCount > 0,
                    "long streak");
            if (q == 3)
                Require(f.Count > 12000 && f.ActiveSparks == 148, "max detail");
        }
        Pass("12x preset retained, continuous extension through 36x with a 720 m ceiling");
        f.Draw(1, .88f, 1.18f, 2, tint, true, true, true, 6, 36, 3);
        Console.WriteLine("At 88% heat, Max    target {0:F1} m, last point {1:F1} m, {2}/{3} particles",
                          f.PeakReach, MaxZ(f) - f.Aft, f.Count, f.Limit);
        Require(f.PeakReach < 720 && f.PeakReach > 600, "heat scales target");
        f.Draw(1, .30f, 1.18f, 2, tint, true, true, true, 6, 36, 3);
        Require(f.FarCount == 0 && f.PlasmaCount == 0, "onset");
        f.Draw(1, 1, 1, 1, tint, false, false, false, 6, 36, 3);
        Require(f.WingCount == 0 && f.FarCount > 0, "independence");
        f.WingGain = 0;
        f.Draw(1, 1, 1, 1, tint, true, false, false, 0, 36, 3);
        Require(f.HullCount > 0 && f.WingCount == 0 && f.FarCount == 0, "off");
        Pass("distant trail respects heat and layer settings, wing rim can be disabled separately");
        f.WingGain = 1;
        for (int i = 0; i < 84; i++)
        {
            if (i % 3 == 0)
            {
                wing.panels = i % 2 == 0 ? 24 : 1;
                wing.hinge = (float)Math.Cos(i);
                f.Scan(1, wing, true);
            }
            f.AdvanceVisuals(1f / 60);
            f.Draw(i * .01f, 1, 4, 2, tint, true, true, true, 6, 36, i % 4);
            CheckLong(f);
            Require(f.WingCount > 0 && f.FarCount > 0, "max budget");
        }
        f.Scan(0, null, true);
        f.Draw(1, 1, 1, 1, tint, true, true, true, 6, 36, 3);
        Require(f.WingPanels == 0 && f.FarCount == 0 && f.Count == 0, "stale data");
        Pass("up to 24 procedural panels, reversals, switches and cleanup within cap");
    }
    static void CheckLong(Flow f)
    {
        Require(f.Count <= f.Limit && f.FarCount <= f.PlasmaCount, "tier overflow");
        // The plasma target only bounds plasma particles. A separate near
        // wake and sparks can outlast a short or fully cold plasma layer.
        int near = f.Count - f.FarCount;
        for (int i = 0; i < f.Count; i++)
        {
            Dot d = f.dots[i];
            int start = f.Count - f.PlasmaCount;
            bool bulb = f.BulbLength > 1 && ((i >= start && i < start + f.SkirtCount) ||
                                             (i >= near - f.InteriorCount && i < near));
            Require(d.p.Within(bulb                 ? Flow.FarLimit
                               : i < near           ? 300
                               : f.PeakReach <= 720 ? 800
                                                    : Flow.FarLimit) &&
                        d.p.z >= -300 &&
                        (i < f.Count - f.PlasmaCount || d.p.z <= f.Aft + f.PeakReach + .001f) &&
                        d.rgb.Within(1) && d.size > 0 &&
                        d.size <= (bulb                  ? 24
                                   : i < near            ? 8
                                   : f.PeakReach <= 720  ? 16
                                   : f.PeakReach <= 3600 ? 96
                                                         : 192) &&
                        d.alpha > 0 && d.alpha <= 1,
                    "long output");
        }
    }
    internal class Pitched : ISurface, IWingSource
    {
        float sn, cs;
        public V Nose
        {
            get {
                return new V(0, sn, -cs);
            }
        }
        public float Rear { get; private set; }
        V Map(float x, float y, float z) { return new V(x, cs * y - sn * z, sn * y + cs * z); }
        public void Pose(Flow f, float degrees, bool blend)
        {
            sn = (float)Math.Sin(degrees * Math.PI / 180);
            cs = (float)Math.Cos(degrees * Math.PI / 180);
            f.shapes[0] =
                new Solid(new V(), Map(1, 0, 0), Map(0, 1, 0), Map(0, 0, 1), new V(6.8f, 1.15f, 10));
            f.Scan(1, this, blend, Nose);
        }
        public bool Select(int i, Solid s, int cells) { return true; }
        static bool Clip(float a, float b, float low, float high, ref float t, ref float u)
        {
            if (Math.Abs(b) < .00001f)
                return a >= low && a <= high;
            float l = (low - a) / b, h = (high - a) / b;
            t = Math.Max(t, Math.Min(l, h));
            u = Math.Min(u, Math.Max(l, h));
            return t <= u;
        }
        float Slab(float y, float z0, float h)
        {
            float t = -40, u = 40;
            if (!Clip(-sn * y, cs, z0, 10, ref t, ref u) || !Clip(cs * y, sn, -h, h, ref t, ref u))
                return Flow.Miss;
            Rear = Math.Max(Rear, u);
            return t;
        }
        public float Front(float x, float y)
        {
            Rear = -Flow.Miss;
            float ax = Math.Abs(x);
            float wing = ax <= 6.8f ? Slab(y, ax / .34f - 10, .20f) : Flow.Miss;
            float body = ax <= 1.28f
                             ? Slab(y, 5 * ax - 8.6f, 1.1f * (float)Math.Sqrt(1 - ax * ax / (1.28f * 1.28f)))
                             : Flow.Miss;
            return Math.Min(body, wing);
        }
        public void TraceWings(WingEdges w)
        {
            for (int i = 0; i < 2; i++)
            {
                w.Begin();
                float span = i == 0 ? -6.8f : 6.8f;
                for (int j = -1; j <= 1; j += 2)
                {
                    w.Point(Map(0, .2f * j, -10));
                    w.Point(Map(span, .2f * j, 10));
                    w.Point(Map(0, .2f * j, 10));
                }
                w.Finish(i);
            }
        }
    }
    static void ShowEntry(Flow f, int tier = 1, float heat = .84f, float trail = 36)
    {
        f.Draw(3, heat, 2.88f, 2, Flow.Tint("Kerbin"), true, true, true, 2.2f, trail, tier);
        CheckLong(f);
    }
    static float PeakTransverse(Flow f, float from, float to)
    {
        float lo = Flow.Miss, hi = -Flow.Miss;
        for (int i = f.Count - f.PlasmaCount; i < f.Count; i++)
        {
            Dot d = f.dots[i];
            float dist = d.p.z - f.Aft;
            if (dist < from || dist > to || d.alpha < .02f)
                continue;
            lo = Math.Min(lo, d.p.y);
            hi = Math.Max(hi, d.p.y);
        }
        return Math.Max(0, hi - lo);
    }
    static void EntryTests()
    {
        var f = new Flow { BowGain = 1, HullGain = 1, ProjectedAxis = Y };
        var ship = new Pitched();
        ship.Pose(f, 0, false);
        for (int i = 0; i < 60; i++)
            f.AdvanceLoad(1f / 60, ship.Nose, 30, false, 1);
        ShowEntry(f);
        Require(f.BowCount > 0 && f.SkirtCount == 0 && f.Opening == 0, "level baseline");
        int first = f.Count - f.PlasmaCount - f.HullCount - f.WingCount - f.BowCount;
        Require(f.dots[first].p.z < -10.1f, "forward cap");
        f.BowGain = 0;
        ShowEntry(f);
        Require(f.BowCount == 0 && f.HullCount > 0 && f.WingCount > 0, "bow isolated");
        f.BowGain = 1;
        Pass("bow precedes the tip at level entry and switches independently of wing and hull glow");
        ship.Pose(f, 35, false);
        f.motion.TestTurn();
        for (int i = 0; i < 240; i++)
        {
            f.motion.Advance(1f / 60, new V(), 0, true);
            f.AdvanceLoad(1f / 60, ship.Nose, 0, true, .84f);
        }
        ShowEntry(f);
        Require(f.motion.Strength < .001 && f.Opening > .65f && Close(f.Incidence, 35) && f.SkirtCount > 0 &&
                    f.FarCount > 0,
                "hold independent");
        float high = f.Opening;
        float a = PeakTransverse(f, 4, 17), b = PeakTransverse(f, 45, 62);
        float reach = f.PeakReach;
        Console.WriteLine("35 degree hold on High   opening {0:P1}, {1} skirt, {2} bow, {3}/{4} total. " +
                              "Near span {5:F2} m, downstream {6:F2} m",
                          high, f.SkirtCount, f.BowCount, f.Count, f.Limit, a, b);
        Require(a > 0 && b > 0 && a > 1.35f * b, "taper");
        f.SkirtGain = 0;
        ShowEntry(f);
        float baseWidth = PeakTransverse(f, 4, 17);
        Console.WriteLine("Same pose with skirt at zero   {0:F2} m near span", baseWidth);
        Require(f.SkirtCount == 0 && Close(f.PeakReach, reach) && a > baseWidth * 1.04f, "spread and reach");
        f.SkirtGain = 1;
        Pass("held incidence sustains the skirt after steering settles and narrows downstream");
        for (int i = 0; i < 20; i++)
            f.AdvanceLoad(0, new V(0, 0, -1), 0, false, 0);
        ShowEntry(f);
        Require(Close(high, f.Opening), "paused");
        f.AdvanceLoad(1f / 60, new V(0, 0, -1), 0, false, .84f);
        ShowEntry(f);
        Require(f.Opening < high && f.Opening > high * .85f, "release jump");
        for (int i = 0; i < 120; i++)
            f.AdvanceLoad(1f / 60, new V(0, 0, -1), 0, false, .84f);
        ShowEntry(f);
        Require(f.Opening == 0 && f.SkirtCount == 0, "release");
        Pass("pause holds the response and levelling out releases it progressively");
        float prior = 0;
        foreach (float q in new float[] { .1f, 3.5f, 40 })
        {
            f.ResetLoad();
            for (int i = 0; i < 60; i++)
                f.AdvanceLoad(1f / 60, ship.Nose, q, false, .84f);
            Require(f.Loading > prior + .08f, "pressure progression");
            prior = f.Loading;
        }
        f.ResetLoad();
        for (int i = 0; i < 60; i++)
            f.AdvanceLoad(1f / 60, ship.Nose, 0, true, .84f);
        float sim = f.Loading;
        f.ResetLoad();
        for (int i = 0; i < 30; i++)
            f.AdvanceLoad(1f / 30, ship.Nose, 80, true, .84f);
        Require(Close(sim, f.Loading), "preview pressure independence");
        Pass("live pressure modulation and repeatable preview in vacuum at 30 and 60 fps");
        f.AdvanceLoad(.01f, new V(float.NaN, 0, 0), 2, true, .8f);
        Require(f.Loading == 0, "invalid input");
        for (int i = 0; i < 60; i++)
            f.AdvanceLoad(1f / 60, new V(0, 0, 1), 2, true, .8f);
        ShowEntry(f);
        Require(f.SkirtCount == 0, "axial tail");
        for (int i = 0; i < 60; i++)
            f.AdvanceLoad(1f / 60, new V(.6f, 0, -.8f), 2, false, .8f);
        ShowEntry(f);
        Require(f.SkirtCount > 0, "sideslip");
        f.Draw(1, .84f, 1, 1, X, false, false, false, 2.2f, 36, 1);
        Require(f.BowCount == 0 && f.SkirtCount > 0, "glow control");
        f.Draw(1, .84f, 1, 1, X, true, true, true, 0, 36, 1);
        Require(f.BowCount > 0 && f.SkirtCount == 0, "plasma control");
        ShowEntry(f, 1, .24f);
        Require(f.BowCount == 0 && f.SkirtCount == 0, "onset");
        Pass("tail-first, slip, invalid axis, glow and plasma toggles, and low heat");
        for (int q = 0; q < 4; q++)
        {
            for (int i = 0; i < 85; i++)
            {
                float angle = (float)Math.Sin(i * .077) * 65;
                if (i % 2 == 0)
                    ship.Pose(f, angle, true);
                f.AdvanceVisuals(1f / 60);
                f.AdvanceLoad(1f / 60, ship.Nose, 12, true, .84f);
                f.SkirtGain = 1.8f;
                f.BowGain = 2;
                ShowEntry(f, q, .84f, i % 3 == 0 ? .5f : i % 3 == 1 ? 12 : 36);
                Require(f.Count > 0 && f.PlasmaCount > 0 && f.WingCount > 0, "animated layers");
            }
        }
        f.Scan(0, null, true);
        f.Draw(1, 1, 1, 1, X, true, true, true, 6, 36, 3);
        Require(f.Count == 0 && f.BowCount == 0 && f.SkirtCount == 0 && f.Loading == 0, "no residual");
        Pass("pitch sweep through plus and minus 65 degrees, short and long wakes, all tiers and vessel " +
             "removal");
    }
    static void AdaptiveFrame(Flow f, int quality = 3, float trail = 36)
    {
        f.Draw(3, .84f, 1, 1, Flow.Tint("Kerbin"), true, true, true, 2.2f, trail, quality);
        CheckLong(f);
    }
    static void AdaptiveTests()
    {
        var f = new Flow { BowGain = 1, HullGain = 1, ProjectedAxis = Y };
        var ship = new Pitched();
        ship.Pose(f, 17, false);
        for (int i = 0; i < 120; i++)
            f.AdvanceLoad(1f / 60, ship.Nose, 0, true, .84f);
        AdaptiveFrame(f);
        Require(f.InteriorCount == 0 && Close(f.TrailLength, f.HullLength) && f.BowCount > 0,
                "shallow entry");
        float baseReach = f.SkirtReach;
        f.SkirtLength = 0;
        AdaptiveFrame(f);
        Require(Close(baseReach, f.SkirtReach), "17 degree original reach");
        Pass("17 degree approach preserves the original skirt length and bow without extra volume");
        ship.Pose(f, 75, false);
        for (int i = 0; i < 180; i++)
            f.AdvanceLoad(1f / 60, ship.Nose, 0, true, .84f);
        AdaptiveFrame(f);
        float standard = f.SkirtReach, target = f.PeakReach;
        f.SkirtLength = 1;
        AdaptiveFrame(f);
        Console.WriteLine("75 degrees at 84% heat   skirt {0:F1} m to {1:F1} m, hull projection {2:F1} m, " +
                              "range hull {3:F1} m, trail target {4:F1} m",
                          standard, f.SkirtReach, f.HullLength, f.TrailLength, target);
        Require(f.SkirtReach > standard * 1.55 && f.SkirtReach <= standard * 1.701 &&
                    Close(f.PeakReach, target),
                "independent stretch");
        Require(f.HullLength < 8 && Close(f.TrailLength, 20) && target > 600, "range preservation");
        Pass("steep hold extends near skirt while 36x trail retains body length");
        for (int q = 0; q < 4; q++)
        {
            AdaptiveFrame(f, q);
            int a = 0, b = 0;
            for (int j = f.Count - f.FarCount - f.InteriorCount; j < f.Count - f.FarCount; j++)
            {
                Dot dot = f.dots[j];
                float z = dot.p.z - f.Aft;
                if (z > 3 && z < 45)
                {
                    if (dot.p.y > 6)
                        a++;
                    if (dot.p.y < -6)
                        b++;
                }
            }
            Console.WriteLine("Tier {0}   interior {1}, above/below 6 m {2}/{3}, far {4}, total {5}/{6}", q,
                              f.InteriorCount, a, b, f.FarCount, f.Count, f.Limit);
            Require(a > 0 && b > 0 && f.InteriorCount <= f.FillCount && f.FarCount > 0, "fill on both sides");
        }
        Pass("volume spans both sides of the skirt with far particles on all four tiers");
        f.FillEnabled = false;
        AdaptiveFrame(f);
        Require(f.InteriorCount == 0 && f.SkirtCount > 0 && f.FarCount > 0, "fill toggle");
        f.FillEnabled = true;
        f.FillDensity = 0;
        AdaptiveFrame(f);
        Require(f.InteriorCount == 0 && f.SkirtCount > 0, "density toggle");
        f.FillDensity = 1;
        f.SkirtGain = 0;
        AdaptiveFrame(f);
        Require(f.InteriorCount == 0 && f.SkirtReach == 0 && f.FarCount > 0, "skirt toggle");
        f.SkirtGain = 1;
        AdaptiveFrame(f, 1, 5);
        Require(f.InteriorCount > 0 && f.FarCount == 0 && f.PeakReach > 80, "stock");
        AdaptiveFrame(f, 2, 12);
        Require(f.InteriorCount > 0 && f.FarCount == 0, "ultra");
        Pass("fill, density, skirt and far range work independently at 5x, 12x and 36x");
        f.SkirtLength = 1.65f;
        for (int j = 0; j <= 100; j++)
        {
            ship.Pose(f, 85 - 1.7f * j, true);
            f.AdvanceVisuals(.04f);
            f.AdvanceLoad(.04f, ship.Nose, 20, false, .84f);
            AdaptiveFrame(f, j % 4, j % 5 == 0 ? .5f : 36);
            Require(f.SkirtReach <= f.PeakReach && f.TrailLength >= f.HullLength, "bound");
        }
        f.Scan(0);
        AdaptiveFrame(f);
        Require(f.InteriorCount == 0 && f.SkirtReach == 0 && f.TrailLength == 0, "reset");
        Pass("live pressure sweep from +85 to -85 degrees at maximum stretch and empty vessel cleanup");
    }
    static float FarAverage(Flow f, bool width)
    {
        float sum = 0;
        for (int i = f.Count - f.FarCount; i < f.Count; i++)
            sum += width ? f.dots[i].size : f.dots[i].alpha;
        return sum / Math.Max(f.FarCount, 1);
    }
    static void TailTests()
    {
        var f = new Flow { BowGain = 1, HullGain = 1, ProjectedAxis = Y };
        var ship = new Pitched();
        ship.Pose(f, 75, false);
        for (int i = 0; i < 180; i++)
            f.AdvanceLoad(1f / 60, ship.Nose, 0, true, .84f);
        f.Taper = 0;
        AdaptiveFrame(f, 3, 180);
        float old = f.SkirtReach, target = f.PeakReach;
        int bow = f.BowCount;
        f.Taper = 1;
        AdaptiveFrame(f, 3, 180);
        Require(f.BowCount == bow && f.SkirtReach > old * 1.4 && Close(target, f.PeakReach),
                "taper independence");
        Console.WriteLine("75 degrees at 84%   taper 0 to 1, skirt {0:F1} to {1:F1} m, target {2:F1} m, " +
                              "last sample {3:F1} m",
                          old, f.SkirtReach, target, MaxZ(f) - f.Aft);
        Require(MaxZ(f) - f.Aft > target * .80, "visible samples");
        Pass("longer taper with independent far target and bow");
        for (int tier = 0; tier < 4; tier++)
        {
            float prev = 0;
            foreach (int length in new int[] { 12, 13, 24, 36, 37, 50, 72, 90, 120, 144, 179, 180 })
            {
                f.Draw(3, 1, 1, 1, Flow.Tint("Kerbin"), true, true, true, 2.2f, length, tier);
                CheckLong(f);
                Require(f.PeakReach > prev && f.PeakReach <= 3600.01f && f.FillCount > 0 && f.SkirtCount > 0,
                        "increasing range");
                prev = f.PeakReach;
                if (length < 36)
                    continue;
                float worst = 0;
                int pairs = 0;
                for (int j = f.Count - f.FarCount + 1; j < f.Count; j++)
                {
                    Dot p = f.dots[j - 1], q = f.dots[j];
                    float d = q.p.z - f.Aft;
                    if (d < f.PeakReach * .20f || d > f.PeakReach * .70f)
                        continue;
                    float gap = q.p.z - p.p.z;
                    worst = Math.Max(worst, 2 * gap / (p.size + q.size));
                    pairs++;
                }
                if (length == 180)
                    Console.WriteLine("Tier {0}   last {1:F1} m, far {2}, largest middle gap {3:F2} " +
                                          "diameters, total {4}/{5}",
                                      tier, MaxZ(f) - f.Aft, f.FarCount, worst, f.Count, f.Limit);
                Require(pairs > 10 && worst < .70f && MaxZ(f) - f.Aft > .78f * f.PeakReach,
                        "distant spacing");
            }
            Require(Math.Abs(prev - 3600) < .01, "180x at full heat");
        }
        Pass("monotone 12x to 180x targets, bounded spacing in middle tail and 3.6 km ceiling across all " +
             "tiers");
        f.SparkAmount = 0;
        AdaptiveFrame(f);
        Require(f.ActiveSparks == 0 && f.InteriorCount > 0, "no sparks");
        f.SparkAmount = 2;
        f.SparkReach = .25f;
        f.Draw(3, 1, 1, 1, X, false, false, true, 0, 5, 3);
        float near = MaxZ(f);
        f.SparkReach = 2.5f;
        f.Draw(3, 1, 1, 1, X, false, false, true, 0, 5, 3);
        Require(f.ActiveSparks == 296 && MaxZ(f) > near * 2, "double sparks");
        for (int i = 0; i < 4; i++)
        {
            AdaptiveFrame(f, i, 180);
            Require(f.ActiveSparks > 0 && f.FarCount > 0 && f.InteriorCount > 0, "spark starvation");
        }
        Pass("zero to double sparks and adjustable reach with room left for the skirt and tail");
        f.ResetTail();
        f.FarGlow = 0;
        AdaptiveFrame(f, 3, 180);
        Require(f.FarCount == 0 && f.InteriorCount > 0, "far glow off");
        f.FarGlow = .6f;
        f.StreakWidth = .5f;
        AdaptiveFrame(f, 3, 90);
        float narrow = FarAverage(f, true), dark = FarAverage(f, false);
        f.FarGlow = 2;
        AdaptiveFrame(f, 3, 90);
        Require(FarAverage(f, false) > dark * 1.5f, "far intensity");
        f.StreakWidth = 2;
        AdaptiveFrame(f, 3, 90);
        Require(FarAverage(f, true) > narrow * 1.20f, "far width");
        f.StreakWidth = .5f;
        AdaptiveFrame(f, 1, 180);
        narrow = FarAverage(f, true);
        f.StreakWidth = 2;
        AdaptiveFrame(f, 1, 180);
        Require(FarAverage(f, true) > narrow * 1.25f, "sparse width");
        f.Volume = .5f;
        AdaptiveFrame(f);
        float low = 0, high = 0;
        for (int i = 0; i < f.InteriorCount; i++)
            low += f.dots[f.Count - f.FarCount - 1 - i].size;
        low /= f.InteriorCount;
        f.Volume = 1.65f;
        AdaptiveFrame(f);
        for (int i = 0; i < f.InteriorCount; i++)
            high += f.dots[f.Count - f.FarCount - 1 - i].size;
        Require(high / f.InteriorCount > low, "fill volume");
        f.ResetTail();
        Require(f.Volume == 1 && f.Taper == 1 && f.StreakWidth == 1 && f.FarGlow == 1 && f.SparkAmount == 1 &&
                    f.SparkReach == 1,
                "defaults");
        Pass("width, far glow, volume and reset");
        for (int k = 0; k < 140; k++)
        {
            ship.Pose(f, (float)Math.Sin(k * .13) * 85, true);
            f.AdvanceVisuals(.04f);
            f.AdvanceLoad(.04f, ship.Nose, 15, false, 1);
            f.SparkAmount = f.StreakWidth = f.Taper = 2;
            f.SparkReach = f.FarGlow = 2.5f;
            f.Volume = f.SkirtLength = 1.65f;
            f.SkirtGain = 1.8f;
            f.Draw(k * .04f, 1, 4, 2, X, true, true, true, 6, 180, k % 4);
            CheckLong(f);
            Require(f.FarCount > 0 && f.ActiveSparks > 0 && f.WingCount > 0, "combined controls");
        }
        Pass("maximum settings during 140 moving poses on all tiers");
    }
    static int FirstBow(Flow f) { return f.Count - f.PlasmaCount - f.HullCount - f.WingCount - f.BowCount; }
    static void LensTests()
    {
        var f=new Flow { ProjectedAxis=Y, BowGain=1 };
        var ship=new Pitched();
        var lens=new BowTrace();
        Require(!lens.Trace(f,new V(80,0,0)),"no bow");
        float min=10000, max=-10000;
        for(int a=0;a<=360;a+=5)
        {
            ship.Pose(f,a,false);
            f.AdvanceLoad(1f/60,ship.Nose,0,true,.84f);
            for(int quality=0;quality<4;quality++){
                AdaptiveFrame(f,quality);
                Require(f.BowCount>2,"bow samples "+a+"/"+quality);
                V pivot=f.dots[FirstBow(f)].p;
                Require(!lens.Trace(f,pivot+new V(0,0,80)) && !lens.Trace(f,pivot-new V(0,0,80)),"end on fade");
                int count=f.Count;
                Require(lens.Trace(f,pivot+new V(80,0,0)) && lens.strength>0,"side trace "+a+"/"+quality);
                float side=lens.strength;
                float front=float.MaxValue;
                foreach(V v in lens.center)
                {
                    Require(Math.Abs(v.x-pivot.x)<.001f && Math.Abs(v.z)<100 && Math.Abs(v.y)<100,"finite and in plane");
                    front=Math.Min(front,v.z);
                }
                Require(front+lens.half < pivot.z,"upstream band");
                min=Math.Min(min,front); max=Math.Max(max,front);
                Require(lens.Trace(f,pivot+new V(40,0,70)) && lens.strength<side && count==f.Count,"angle falloff and read-only");
            }
        }
        Require(max-min>1,"pitch response");
        f.BowGain=0;
        AdaptiveFrame(f);
        Require(!lens.Trace(f,new V(80,0,0)) && lens.strength==0,"clear old band");
        Pass("bow lens tracks 73 pitch angles at four quality tiers, sits upstream, fades end-on and clears with bow");
    }
    static void BowTests()
    {
        var f = new Flow { ProjectedAxis = Y };
        var ship = new Pitched();
        float gain, near, plasma, trail, heat;
        int tier;
        f.Apply(Flow.Look.Extreme, out gain, out near, out plasma, out trail, out tier, out heat);
        f.FillEnabled = false;
        f.Apply(Flow.Look.Vivid, out gain, out near, out plasma, out trail, out tier, out heat);
        Require(gain == 3.23f && near == 1.88f && plasma == 3.73f && trail == 180 && tier == 3 &&
                    heat == .84f && f.Clearance == .4f && f.Detail == 1.46f && f.SparkSpeed == 7.17f &&
                    f.TailSpeed == 1.48f && f.Spread == 1.8f && f.Breakup == .97f && f.FillEnabled &&
                    f.FillDensity == 2 && f.FillWidth == 1.04f && f.BlueMix == .81f && f.HullGain == 1.73f &&
                    f.WrapGain == 2 && f.SmoothSeconds == .35f && f.ExtraReach == .05f && f.WingGain == 1 &&
                    f.SkirtGain == 1.8f && f.SkirtLength == 1 && f.BowGain == 1 && f.BowDrift == 0 &&
                    f.BowWidth == 1 && f.BowStandOff == 1 && f.BowCurve == 1 && f.BowFlare == 1 &&
                    f.Taper == 1.45f && f.Volume == .90f && f.StreakWidth == 2 && f.FarGlow == 1.43f &&
                    f.SparkAmount == 1.03f && f.SparkReach == 1.9f,
                "vivid settings");
        Pass("Vivid restores all six panels and the original bow controls after Extreme");
        ship.Pose(f, 75, false);
        for (int i = 0; i < 150; i++)
            f.AdvanceLoad(1f / 60, ship.Nose, 0, true, heat);
        AdaptiveFrame(f);
        float gap = f.BowDistance, peak = f.PeakReach, skirt = f.SkirtReach;
        Dot tip = f.dots[FirstBow(f)];
        f.BowStandOff = 2;
        AdaptiveFrame(f);
        Require(gap > 0 && Close(f.BowDistance, 2 * gap) && Close(tip.p.z - f.dots[FirstBow(f)].p.z, gap) &&
                    Close(peak, f.PeakReach) && Close(skirt, f.SkirtReach),
                "offset independence");
        Pass("double stand-off moves the leading tip without moving the wake target or taper");
        f.BowStandOff = 1;
        f.BowCurve = 0;
        AdaptiveFrame(f);
        int sample = FirstBow(f) + 20;
        Dot shoulder = f.dots[sample];
        f.BowCurve = 2;
        AdaptiveFrame(f);
        Require(f.dots[sample].p.z < shoulder.p.z && Close(f.dots[FirstBow(f)].p.z, tip.p.z), "curvature");
        f.BowWidth = 1.6f;
        f.BowFlare = 2;
        AdaptiveFrame(f);
        V delta = f.dots[sample].p - shoulder.p;
        Require(delta.x * delta.x + delta.y * delta.y > .01f && f.dots[FirstBow(f)].size > tip.size,
                "flare and width");
        Pass("curvature, flare and thickness alter the cap around a fixed tip");
        f.BowDrift = 1;
        float first = f.dots[FirstBow(f)].alpha, change = 0;
        for (int j = 0; j < 16; j++)
        {
            f.AdvanceVisuals(.065f);
            AdaptiveFrame(f);
            Dot now = f.dots[FirstBow(f)];
            Require(Close(now.p.z, tip.p.z), "stationary geometry");
            change = Math.Max(change, Math.Abs(first - now.alpha));
        }
        Require(change > .01f, "moving highlights");
        f.BowGain = 0;
        AdaptiveFrame(f);
        Require(f.BowCount == 0 && f.BowDistance == 0 && f.HullCount > 0, "bow control");
        Pass("drift varies brightness on a stationary cap and bow switches off independently");
        foreach (Flow.Look look in Enum.GetValues(typeof(Flow.Look)))
        {
            f.Apply(look, out gain, out near, out plasma, out trail, out tier, out heat);
            ship.Pose(f, 75, false);
            // This synthetic preview has no KSP Part temperatures. Supply a hot skin.
            f.Atmosphere(0, 0, true);
            for (int i = 0; i < 180; i++)
            {
                f.AdvanceVisuals(.033f);
                f.AdvanceLoad(.033f, ship.Nose, 0, true, heat);
            }
            f.Draw(5, heat, gain, near, Flow.Tint("Kerbin"), true, true, true, plasma, trail, tier);
            CheckLong(f);
            Console.WriteLine("{0}  gap {1:F2} m, target {2:F1} m, last {3:F1} m, particles {4}/{5}", look,
                              f.BowDistance, f.PeakReach, MaxZ(f) - f.Aft, f.Count, f.Limit);
            Require(f.BowCount > 0 && f.SkirtCount > 0 && f.FillCount > 0 && f.ActiveSparks > 0 &&
                        (trail <= 12 || f.FarCount > 0),
                    "complete preset");
        }
        Pass("six presets retain the wing, bow, skirt, fill and active sparks");
        f.Apply(Flow.Look.Extreme, out gain, out near, out plasma, out trail, out tier, out heat);
        for (int q = 0; q < 4; q++)
        {
            float last = 0;
            foreach (int mult in new int[] { 180, 181, 210, 240, 300, 359, 360 })
            {
                f.Draw(2, 1, gain, near, X, true, true, true, plasma, mult, q);
                CheckLong(f);
                Require(f.PeakReach > last && f.FarCount > 0 && f.InteriorCount > 0 &&
                            MaxZ(f) - f.Aft > .78f * f.PeakReach,
                        "range");
                last = f.PeakReach;
            }
            Require(Math.Abs(last - 7200) < .01f, "360x cap");
            Console.WriteLine("Tier {0} at 360x full heat   last {1:F1} m, far {2}, total {3}/{4}", q,
                              MaxZ(f) - f.Aft, f.FarCount, f.Count, f.Limit);
        }
        Pass("continuous 180x to 360x range and 7.2 km full heat ceiling across four tiers");
        f.BowStandOff = f.BowGain = f.HullGain = f.WrapGain = 3;
        f.BowDrift = 1;
        f.BowCurve = f.BowWidth = f.BowFlare = f.TailSpeed = 2.5f;
        f.BulbLength = 6;
        f.SkirtGain = 2.6f;
        f.Spread = 2.8f;
        f.SparkSpeed = 12;
        f.SparkAmount = 2;
        f.SparkReach = 2.5f;
        f.FillDensity = f.StreakWidth = 3;
        f.FarGlow = 4;
        f.SmoothSeconds = .6f;
        for (int i = 0; i < 160; i++)
        {
            ship.Pose(f, (float)Math.Sin(i * .065) * 85, true);
            f.AdvanceVisuals(.04f);
            f.AdvanceLoad(.04f, ship.Nose, 20, false, 1);
            f.Draw(i * .04f, 1, 4, 3, X, true, true, true, 6, 360, i % 4);
            CheckLong(f);
            Require(f.BowCount > 0 && f.FarCount > 0 && f.ActiveSparks > 0, "control limits");
        }
        Pass("combined maximum bow and trail controls over 160 attitudes");
    }
    static void BulbTests()
    {
        var f = new Flow { ProjectedAxis = Y };
        var ship = new Pitched();
        float gain, near, plasma, trail, heat;
        int tier;
        f.Apply(Flow.Look.Vivid, out gain, out near, out plasma, out trail, out tier, out heat);
        Require(f.BulbLength == 1.35f, "default bulb");
        ship.Pose(f, 75, false);
        for (int i = 0; i < 180; i++)
            f.AdvanceLoad(.033f, ship.Nose, 0, true, heat);
        f.BulbLength = 1;
        f.Draw(5, heat, gain, near, X, true, true, true, plasma, trail, tier);
        float original = f.SkirtReach, target = f.PeakReach;
        int count = f.BowCount;
        Dot[] front = new Dot[count];
        Array.Copy(f.dots, FirstBow(f), front, 0, count);
        Require(count > 0 && original > 100, "baseline");
        foreach (float mult in new float[] { 1.35f, 2, 4, 6 })
        {
            f.BulbLength = mult;
            f.Draw(5, heat, gain, near, X, true, true, true, plasma, trail, tier);
            CheckLong(f);
            Require(Math.Abs(f.SkirtReach - original * mult) < .001f && f.PeakReach == target &&
                        f.FarCount > 0 && f.BowCount == count,
                    "independent length");
            for (int j = 0; j < count; j++)
                Require(front[j].Equals(f.dots[FirstBow(f) + j]), "bow changed");
            Console.WriteLine("Bulb {0}x   {1:F1} m   trail {2:F1} m", mult, f.SkirtReach, target);
        }
        Pass("1x to 6x bulb leaves every bow sample and trail target unchanged");
        int start = f.Count - f.PlasmaCount;
        float shell = 0, fill = 0;
        for (int i = start; i < start + f.SkirtCount; i++)
            shell = Math.Max(shell, f.dots[i].p.z - f.Aft);
        for (int i = f.Count - f.FarCount - f.InteriorCount; i < f.Count - f.FarCount; i++)
            fill = Math.Max(fill, f.dots[i].p.z - f.Aft);
        Require(shell > .8f * f.SkirtReach && fill > .5f * f.SkirtReach && MaxZ(f) - f.Aft > 2 * shell,
                "extended coverage");
        Pass("both shell and interior extend past 300 m while retaining a long narrow streak");
        foreach (float t in new float[] { .5f, 5, 12, 14, 36, 90, 180, 360 })
            for (int q = 0; q < 4; q++)
            {
                f.Draw(3, heat, gain, near, X, true, true, true, plasma, t, q);
                CheckLong(f);
                Require(f.SkirtReach <= f.PeakReach && (t <= 12 || f.FarCount > 0), "short trail clip");
            }
        Pass("maximum bulb respects short trails and all four quality budgets");
    }
    // Same projected diameter for two very different windward surfaces.
    internal class Revolved : ISurface
    {
        public bool taper;
        public float radius = 2;
        float r;
        public bool Select(int index, Solid bounds, int cells) { return true; }
        public float Front(float x, float y)
        {
            r = (float)Math.Sqrt(x * x + y * y) / radius;
            if (r > 1)
                return Flow.Miss;
            return taper ? -1.6f + .25f * r * r : -14 + 2 * (1 - (float)Math.Sqrt(1 - r * r));
        }
        public float Rear
        {
            get {
                return taper ? Math.Min(1.6f, -1.20f + (1 - r) * 4.2f) : 14;
            }
        }
        public void Scan(Flow f, bool transition = false, int parts = 1)
        {
            f.shapes[0] = Stack(radius, taper ? 1.6f : 14, 0);
            if (parts > 1)
                f.shapes[1] = f.shapes[0];
            f.Scan(parts, this, transition, taper ? Z : Z * (-1));
        }
    }
    static void SectionTests()
    {
        var f = new Flow { ProjectedAxis = Y };
        var surface = new Revolved();
        float gain, near, plasma, trail, heat;
        int tier;
        f.Apply(Flow.Look.Vivid, out gain, out near, out plasma, out trail, out tier, out heat);
        surface.Scan(f);
        for (int j = 0; j < 120; j++)
            f.AdvanceLoad(1f / 60, Z * (-1), 0, true, heat);
        f.Draw(3, heat, gain, near, X, true, true, true, plasma, trail, tier);
        CheckLong(f);
        float area = f.Area, gap = f.BowDistance, range = f.PeakReach, open = f.Opening;
        Require(Math.Abs(area - 4 * Math.PI) < .3f && f.ResponseWeight > .99f && f.TipExtension == 0 &&
                    f.Bluntness < .8f && f.Separation < .01f && f.Opening < .15f && gap > .15f,
                "rounded tip");
        Console.WriteLine("Round nose   area {0:F2} m², tip extension {1:F2} m, bow {2:F2} m, trail {3:F1} m",
                          area, f.TipExtension, gap, range);
        Pass("round nose suppresses the artificial hull-length spike");
        surface.Scan(f, false, 2);
        Require(area == f.Area, "duplicate projection");
        Pass("overlapping parts occupy one windward cross-section");
        surface.taper = true;
        surface.Scan(f);
        f.ResetLoad();
        for (int j = 0; j < 120; j++)
            f.AdvanceLoad(1f / 60, Z, 0, true, heat);
        f.Draw(3, heat, gain, near, X, true, true, true, plasma, trail, tier);
        CheckLong(f);
        float broad = f.PeakReach;
        Require(f.Area == area && f.Separation > .95f && f.Bluntness > .95f && f.BowDistance > gap &&
                    f.Opening > open + .65f && f.SkirtCount > 0 && f.InteriorCount > 0 && f.FarCount > 0 &&
                    broad > range,
                "blunt face");
        int released = 0;
        for (int j = f.Count - f.PlasmaCount; j < f.Count - f.PlasmaCount + f.SkirtCount; j++)
        {
            V p = f.dots[j].p;
            if (p.z < 0 && p.x * p.x + p.y * p.y > 4)
                released++;
        }
        Require(released > 10, "release too late");
        Console.WriteLine(
            "Receding shoulder   area {0:F2} m², bow {1:F2} m, trail {2:F1} m, early samples {3}", f.Area,
            f.BowDistance, broad, released);
        Pass("same area with receding shoulders opens from the rim at zero incidence");
        for (int q = 0; q <= 3; q++)
            foreach (float length in new float[] { .5f, 12, 180, 360 })
            {
                f.Draw(5, heat, gain, near, X, true, true, true, plasma, length, q);
                CheckLong(f);
                Require(f.BowCount > 0 && f.SkirtCount > 0 && (length <= 12 || f.FarCount > 0),
                        "missing layers");
            }
        Pass("axial pressure response respects all budgets and trail ranges");
        f.Atmosphere(1400, .03, false);
        f.Draw(3, heat, gain, near, X, true, true, true, plasma, trail, tier);
        float dim = f.PeakReach;
        f.Atmosphere(3000, .003, false);
        f.Draw(3, heat, gain, near, X, true, true, true, plasma, trail, tier);
        Require(dim < broad && f.PeakReach > broad, "persistence");
        f.Atmosphere(3000, .003, true);
        f.Draw(3, heat, gain, near, X, true, true, true, plasma, trail, tier);
        Require(f.PeakReach == broad, "preview drift");
        Pass("live speed and density vary streak reach while preview stays repeatable");
        surface.radius = 1.6f;
        surface.Scan(f, true);
        Require(f.Changing && Close(f.Area, area), "transition start");
        f.AdvanceVisuals(.1f);
        Require(f.Area < area && f.Area > 8.3f, "transition skipped");
        for (int i = 0; i < 8; i++)
            f.AdvanceVisuals(.1f);
        f.Draw(3, heat, gain, near, X, true, true, true, plasma, trail, tier);
        Require(f.PeakReach < broad && f.Area < 8.4f, "area response");
        Pass("changing the exposed radius smoothly changes area and reach");
        f.Adaptive = false;
        surface.Scan(f);
        f.ResetLoad();
        f.AdvanceLoad(.01f, Z, 0, true, heat);
        f.Draw(3, heat, gain, near, X, true, true, true, plasma, trail, tier);
        Require(f.ResponseWeight == 0 && f.SkirtCount == 0 && f.TipExtension > .15f &&
                    Close(f.TrailLength, 3.2f),
                "geometry off");
        f.Adaptive = true;
        f.Scan(0);
        Require(f.Area == 0 && f.ResponseWeight == 0 && f.Separation == 0 && f.Loading == 0, "stale section");
        Pass("geometry off restores the old extension and empty scans clear the response");
        f.shapes[0] = Stack(2, .15f, 0);
        f.Scan(1, null, false, Z);
        Require(f.EstimatedParts == 1 && f.ResponseWeight > .98f && f.Separation > .9f, "thin disk");
        Pass("thin disk still opens on estimated bounds");
        for (int i = 0; i <= 90; i++)
        {
            float a = (float)(i * Math.PI / 180), sine = (float)Math.Sin(a), cosine = (float)Math.Cos(a);
            V axis = new V(0, sine, cosine);
            f.shapes[0] = new Solid(new V(), X, axis, new V(0, -cosine, sine), new V(2, 14, 2));
            f.Scan(1, null, false, axis);
            Require(f.TipSuppression > .999f, "artificial tip at " + i);
        }
        Pass("axial to side-on cylinder stays free of artificial length extension");
        var ship = new Pitched();
        for (int i = -90; i <= 90; i++)
        {
            ship.Pose(f, i, false);
            Require(f.ResponseWeight == 0 && f.TipSuppression == 0, "delta weight at " + i);
        }
        Pass("swept delta needs zero correction throughout a 181-angle sweep");
    }
    sealed class B9Surface : ISurface, IWingGrid
    {
        public WingGrid Grid { get; private set; }
        public B9Surface() { Grid = new WingGrid(); }
        public float Rear { get { return 10; } }
        public bool Select(int i, Solid s, int cells) { throw new Exception("mixed wing and collider"); }
        public float Front(float x, float y) { throw new Exception("unwanted collider ray"); }
    }
    static void B9Wing()
    {
        var slots = new WingSlots();
        object l = new object(), r = new object();
        slots.Match(new[] { l, r }, 2);
        int left = slots.ids[0], right = slots.ids[1];
        slots.Match(new[] { new object(), r }, 2);
        Require(slots.ids[0] != left && slots.ids[1] == right, "replaced panel reused wing");
        slots.Match(new[] { r }, 1);
        Require(slots.ids[0] == right, "part ordering shifted wing");
        Pass("wing blending stays on the same part as other panels detach or become shielded");
        var surface = new B9Surface();
        WingGrid g = surface.Grid;
        g.Reset();
        g.Begin();
        // Two wind-facing depths of a swept section, plus an adjacent edge mesh.
        foreach (float z in new[] { -1f, 2f })
        {
            int start = g.Vertices;
            g.Vertex(new V(0, 0, z));
            g.Vertex(new V(4, 0, z));
            g.Vertex(new V(0, 4, z));
            g.Vertex(new V(61, -8, -20));
            g.Triangle(start, 0, 1, 2);
            g.Triangle(start, 3, 3, 2);
            g.Triangle(start, -1, 2, 3);
        }
        int edge = g.Vertices;
        g.Vertex(new V(0, 0, -1));
        g.Vertex(new V(0, 4, -1));
        g.Vertex(new V(-1, 0, -2));
        g.Triangle(edge, 0, 1, 2);
        Solid bounds;
        Require(g.Finish(0, out bounds) && g.Has(0) && !g.Has(1), "wing ownership");
        Require(Close(bounds.Width, 2.5f) && Close(bounds.c.x, 1.5f) && Close(bounds.c.z, 0),
                "wrong visual bounds");
        var edges = new WingEdges { Step = .25f };
        edges.Begin();
        g.Outline(0, edges);
        Require(edges.Finish(0), "wing edge");
        for (int i = 0; i < edges.Count; i++)
            Require(edges.sites[i].p.Within(6), "unreferenced helper polluted outline");
        Pass("wing outline and bounds include active edge pieces and exclude unused vertices");
        float[] front = new float[36], back = new float[36];
        Require(g.Raster(0, -1, 0, 1, 6, 0, 5, 0, 4, front, back) == 16 &&
                Close(front[8], -1) && Close(back[8], 2) && Close(front[0], -2) && front[28] == Flow.Miss,
                "triangle coverage");
        var flow = new Flow();
        flow.shapes[0] = bounds;
        flow.Scan(1, surface);
        Require(flow.TracedParts == 1 && flow.EstimatedParts == 0 && flow.SkinCount > 0, "grid trace");
        Pass("swept wing uses visible front and rear with empty corners and no competing collider");
        g.Reset();
        Require(!g.Has(0), "stale span");
        g.Begin();
        g.Vertex(new V(0, 0, 3));
        g.Vertex(new V(-4, 0, 3));
        g.Vertex(new V(0, 4, 5));
        g.Triangle(0, 0, 1, 2);
        Require(g.Finish(1, out bounds) && g.Has(1) && !g.Has(0), "change owner");
        Require(g.Raster(1, -4, 0, 1, 6, 0, 5, 0, 4, front, back) == 15 &&
                Close(front[9], 3.5f) && front[5] == Flow.Miss, "mirror and deflect");
        Pass("mesh edits, mirrored winding and owner changes replace the previous scan");
        g.Reset();
        g.Begin();
        g.Vertex(new V(0, 0, 0));
        g.Vertex(new V(4, 0, 0));
        g.Vertex(new V(0, 4, 0));
        for (int i = 0; i < 8000; i++) g.Triangle(0, 0, 1, 2);
        Require(g.Finish(0, out bounds) &&
                g.Raster(0, 0, 0, 1, 6, 0, 4, 0, 4, front, back) == -1, "partial coverage on cap");
        Pass("excessive overlapping wing triangles request a whole-part fallback");
    }
    static void Main(string[] args)
    {
        B9Wing();
        Require(Heat.Level(0, 1, 0) == 0 && Heat.Level(2400, 0, 8) == 0 && Heat.Level(1000, 1, 1.95) == 0,
                "low heat");
        Pass("pad, vacuum and low Mach suppress live entry");
        foreach (float threshold in new[] { 400f, 680f, 1200f, 2000f })
        {
            Require(Heat.Global(threshold, .12, 3, threshold) == 0 &&
                        Heat.Global(threshold - 1, .12, 3, threshold) == 0,
                    "no early wake");
            float mid = Heat.Global(1.1 * threshold, .12, 3, threshold);
            Require(mid > 0 && mid < Heat.Global(1.24 * threshold, .12, 3, threshold), "smooth onset");
            Require(Heat.Global(3000, 0, 10, threshold) == 0 &&
                        Heat.Global(3000, .01, 10, threshold) == Heat.Level(3000, .01, 10),
                    "density");
        }
        Require(Heat.Global(800, .12, 2.5, 680) > .30f && Heat.Global(800, .001, 2.5, 680) < .1f &&
                    Heat.Global(double.NaN, .3, 3, 680) == 0,
                "default and invalid speed");
        Pass("global onset, fractional ramp and vacuum");

        Require(Heat.Level(double.NaN, 1, 5) == 0 && Heat.Level(2200, double.NaN, 6) == 0 &&
                    Heat.Level(2000, 1, double.PositiveInfinity) == 0,
                "invalid heat");
        Pass("invalid telemetry is dark");
        float previous = 0;
        for (int i = 0; i < 80; i++)
        {
            float h = Heat.Level(500 + i * 60, .01, 6);
            Require(h >= previous && h <= 1, "heat curve");
            previous = h;
        }
        Require(previous == 1 && Heat.Level(2200, .01, 6) > .8 &&
                    Heat.Level(2200, .01, 6) > Heat.Level(2200, .001, 6),
                "heat magnitude");
        Pass("speed and density response, saturation");
        Solid shield = Stack(1.25f, .08f, -.5f);
        Require(Close(shield.Front(0, 0), -.58f) && shield.Front(1, 1) == Flow.Miss, "end cap");
        Pass("end-on cylinder rejects square corners");
        Solid tank = new Solid(new V(), X, Y, Z, new V(1, 3, 1));
        Require(Close(tank.Front(.6f, 2), -.8f) && tank.Front(.6f, 3.5f) == Flow.Miss, "side");
        Pass("side-on cylinder intersects curved wall");
        Solid wing = new Solid(new V(), X, Y, Z, new V(5, .25f, 2));
        Require(Close(wing.Front(4.8f, 0), -2) && wing.Front(1, .3f) == Flow.Miss, "wing");
        Pass("flat wing uses box profile");
        Flow f = new Flow();
        V tint = Flow.Tint("Kerbin");
        f.shapes[0] = Stack(.8f, 1, 1);
        f.shapes[1] = shield;
        f.Scan(2);
        Require(f.SkinCount > 1020 && f.SkinCount < 1120 && f.RimCount > 86 && f.RimCount < 130, "coverage");
        f.Draw(1, .85f, 1, 1, tint, true, false, false);
        for (int i = 0; i < f.Count; i++)
            Require(f.dots[i].p.z < -.58f, "shield leaks");
        Pass("windward heat shield occludes a narrower stack");
        f.shapes[1] = f.shapes[0];
        f.shapes[0] = shield;
        f.Scan(2);
        f.Draw(1, .85f, 1, 1, tint, true, false, false);
        for (int i = 0; i < f.Count; i++)
            Require(f.dots[i].p.z < -.58f, "order");
        Pass("part order independence");
        for (int i = 0; i < 8; i++)
        {
            f.Draw(3.5f, .84f, 1, 1, tint, (i & 1) > 0, (i & 2) > 0, (i & 4) > 0);
            Valid(f);
            Require((f.Count > 0) == (i > 0), "toggle");
            if (i == 2 || i == 4)
                for (int j = 0; j < f.Count; j++)
                    Require(f.dots[j].p.z > -.58f, "upstream");
        }
        Pass("eight layer combinations and downstream direction");
        f.Draw(10, .18f, 1, 1, tint, false, false, true);
        Require(f.Count == 0, "cold sparks");
        Pass("sparks gated below threshold");
        f.Draw(1, .84f, 1, 1, tint, true, true, true);
        Console.WriteLine("Capsule preview   " + f.SkinCount + " face, " + f.RimCount + " rim, " + f.Count +
                          " billboards");
        if (args.Length > 0)
        {
            using (var w = new System.IO.StreamWriter(args[0])) for (int i = 0; i < f.Count; i++)
            {
                Dot d = f.dots[i];
                w.WriteLine(string.Join(
                    " ", new float[] { d.p.x, d.p.y, d.p.z, d.size, d.rgb.x, d.rgb.y, d.rgb.z, d.alpha }));
            }
        }
        f.Scan(0);
        f.Draw(1, 1, 1, 1, tint, true, true, true);
        Require(f.Count == 0 && f.RimCount == 0 && f.SkinCount == 0, "stale");
        Pass("empty vessel clears all sites");
        f.shapes[0] = Stack(float.NaN, 1, 1);
        f.shapes[1] = Stack(1000, 1, 1);
        f.Scan(2);
        Require(f.SkinCount == 0, "invalid models");
        Pass("bad or oversized bounds rejected");
        for (int k = 0; k < Flow.MaxParts; k++)
            f.shapes[k] = shield;
        f.Scan(900);
        f.Draw(666, .99f, 2, 2, tint, true, true, true);
        Valid(f);
        Require(f.Count > 0, "parts");
        Pass("part and particle caps");
        string[] bodies = { "Kerbin", "Sarnus", "Urlum", "Neidon", "Thatmo",
                            "Tekto",  "Eve",    "Duna",  "Jool",   "Unknown" };
        int high = 0;
        for (int i = 0; i < 1440; i++)
        {
            float a = (float)(i * Math.PI / 720), s = (float)Math.Sin(a), c = (float)Math.Cos(a);
            f.shapes[0] = new Solid(new V(), X, new V(0, s, c), new V(0, -c, s), new V(1, 4, 1));
            f.shapes[1] = new Solid(new V(), X, new V(0, s, c), new V(0, -c, s), new V(5, .1f, 1));
            f.Scan(2);
            f.Draw(i / 60f, .83f, 1, 1, Flow.Tint(bodies[i % 10]), true, true, true);
            Valid(f);
            Require(f.Count > 0, "rotating");
            high = Math.Max(high, f.Count);
        }
        Console.WriteLine("Rotation test high water   " + high);
        Pass("1440 orientations, ten body palettes, finite bounded output");
        Upgrade();
        GuidanceTests();
        Console.WriteLine("Repeat skin checks at DeltaPreset clearance of 0.08 m");
        GuidanceTests(.08f);
        FieldTests();
        FillTests();
        Transitions();
        HullTests();
        ExtendedChecks();
        EntryTests();
        AdaptiveTests();
        TailTests();
        LensTests();
        BowTests();
        BulbTests();
        SectionTests();
        Console.WriteLine(passed + " checks passed");
    }
}
