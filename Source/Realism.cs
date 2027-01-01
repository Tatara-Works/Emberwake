// Emberwake 0.16.0 · Realism model. MIT. Pure particle guidance.
// No file reads, scene queries, game physics writes or per-frame curve allocations.
// The small tables describe a mean *velocity deficit*. All mappings from them
// to light, turbulence and exposure are deliberately bounded design decisions.
using System;
namespace Emberwake
{
internal sealed partial class Flow
{
    public const float ReferenceSpeed = 2105;
    public float PreviewSpeed = ReferenceSpeed, RealismSpeed = ReferenceSpeed;
    public bool EarthPalette = true;
    public float CapsuleEvidence = 0;
    public float CapsuleWeight { get; private set; }
    public bool Compare08K { get; private set; }
    public bool StudyY { get { return Realism && !Compare08K; } }

    // 08Y is an exact preview fallback for comparisons at unchanged controls.
    public bool Compare08Y { get; private set; }
    public bool StudyZ { get { return StudyY && !Compare08Y; } }
    public float LowWeight { get; private set; }
    public bool Compare08Z { get; private set; }
    public bool StudyA { get { return StudyZ && !Compare08Z; } }
    public float PreviewKelvin = 1958f;
    float zInvLength;
    public void PreviousLight()
    {
        if (Compare08Z) return;
        Compare(false);
        Compare08Z = true;
        balanceValid = false;
    }
    public void PreviousWing()
    {
        if (Compare08Y) return;
        Compare08Z = false;
        Compare08K = false;
        Compare08Y = true;
        balanceValid = false;
    }
    public void Compare(bool baseline)
    {
        if (baseline == Compare08K && !Compare08Y && !Compare08Z) return;
        Compare08Z = false;
        Compare08Y = false;
        Compare08K = baseline;
        balanceValid = false;
    }
    public void ResetPreviewLab()
    {
        Compare(false);
        PreviewSpeed = ReferenceSpeed;
        PreviewKelvin = 1958f;
        LightPass = Pass.Soft;
    }

    // 09A. The source for incandescence is Part.skinTemperature in kelvin.
    // Three narrow samples of Planck B_lambda use a common gray emissivity.
    // Mapping to an additive game material is intentionally exposure-compressed.
    internal struct ThermalLight
    {
        public V rgb;
        public float strength, strength09H;
        // Keep a linear B_lambda response at 650 nm through the cooling tail.
        // 2100 K is a display reference, not a material limit. A C1 knee
        // avoids a hard saturation edge at high surface temperatures.
        static readonly double Reference09H = RedRatio(2100.0);
        internal static float Exposure09H(double red)
        {
            double q = red / Reference09H;
            if (!(q > 0)) return 0;
            if (q <= .80) return (float)q;
            return (float)(1.10 - .30 / (1 + (q - .80) / .30));
        }
        internal static double RedRatio(double kelvin)
        {
            if (!(kelvin >= 600 && kelvin <= 10000)) return 0;
            const double red = 14387768.77 / 650.0;
            return (Math.Exp(red / 1958) - 1) / (Math.Exp(red / kelvin) - 1);
        }
        internal static ThermalLight At(double kelvin)
        {
            double r = RedRatio(kelvin);
            if (r <= 0) return new ThermalLight();
            double refRed = (Math.Exp(14387768.77 / (650 * 1958.0)) - 1);
            double g = 2.30543740802603 * refRed / (Math.Exp(14387768.77 / (550 * kelvin)) - 1);
            double b = 5.633491259128049 * refRed / (Math.Exp(14387768.77 / (460 * kelvin)) - 1);
            double peak = Math.Max(r, Math.Max(g,b));
            double exposure = Math.Sqrt(peak);
            return new ThermalLight {
                rgb = new V((float)Math.Sqrt(r/peak), (float)Math.Sqrt(g/peak), (float)Math.Sqrt(b/peak)),
                strength = (float)Math.Min(1.1, 1.35 * exposure / (.5 + exposure)),
                strength09H = Exposure09H(r)
            };
        }
    }
    readonly ThermalLight[] skinLight = new ThermalLight[MaxParts];
    readonly double[] skinK = new double[MaxParts];
    ThermalLight simulated;
    bool simulatingSkin, thermal;
    // Slots are compacted shape indices, not v.parts indices.
    public void SetSkinKelvin(int index, double kelvin)
    {
        if (index<0 || index>=MaxParts) return;
        if (!(kelvin >= 600 && kelvin <= 10000)) kelvin=0;
        // Keep tiny numerical fluctuations from recomputing the spectrum.
        if (Math.Abs(skinK[index]-kelvin)<.25) return;
        skinK[index]=kelvin;
        skinLight[index]=ThermalLight.At(kelvin);
    }
    void AddSurface(int owner, V p, float size, V oldColor, float a)
    {
        int index=Count;
        Add(p,size,oldColor,a);
        if (!thermal || index==Count) return;
        ThermalLight light=simulatingSkin ? simulated :
                           owner>=0 && owner<MaxParts ? skinLight[owner] : new ThermalLight();
        dots[index].rgb=light.rgb;
        // Keep sampling stable even if a part is too cold to emit visible light.
        dots[index].alpha=Heat.Sat(dots[index].alpha * (Use09H ? light.strength09H : light.strength));
    }

    // Distance is measured from the aft scan bound in projected hull lengths.
    // A smooth 1/(1+k*x^2) taper approximates fading. It is not an ion lifetime.
    internal static float WakeTransmission(float downstream, float capsule)
    {
        if (downstream<=1) return 1;
        float x=downstream-1;
        return 1/(1+(.16666667f+.13333333f*Heat.Sat(capsule))*x*x);
    }
    // 09F and 09H are visual hypotheses. The flight UI starts on H.
    // No model time, number density or shock-tube length is passed to the game.
    public bool TestWake09F = false;
    public bool TestWake09H = false;
    public bool Use09H { get { return StudyA && TestWake09H && !TestWake09F; } }
    public string WakeProfile { get { return !StudyA ? "artist" : Use09H ? "09H" : TestWake09F ? "09F" : "09D"; } }
    public void SelectLight(bool f, bool h)
    {
        Compare(false);
        TestWake09F=f;
        TestWake09H=h && !f;
    }
    // Independent visual test. Opacity only. D is normalized distance aft.
    // Preserve strand positions, slip response and bow standoff. The diffuse
    // fills take the largest cut. Never boost the near wake above baseline.
    void WakeBand09H(int first,int end,float inv,float startFactor,float farFactor)
    {
        for(int i=first;i<end;i++){
            float d=(dots[i].p.z-Aft)*inv;
            float a=Smooth((d-.15f)/2.35f);
            dots[i].alpha *= WakeTransmission(d,CapsuleWeight)*(startFactor+(farFactor-startFactor)*a);
        }
    }
    internal static float Shoulder09F(float d)
    {
        if (!(d>0)) return 1f;
        // Peak near 0.30 projected lengths aft. Smooth on both joins.
        float a = d * (1f/.30f);
        float u = a*a;
        float c = 1f/(1f+u);
        float b = Math.Max(0f,d-.50f)*(1f/1.50f);
        return 1f + .40f*c*(1f-c) - .30f*(1f-1f/(1f+b*b));
    }
    void WakeBand09F(int start, int end, float inv)
    {
        for(int i=start;i<end;++i)
        {
            float d=(dots[i].p.z-Aft)*inv;
            float a=dots[i].alpha*WakeTransmission(d,CapsuleWeight);
            dots[i].alpha=TestWake09F ? Heat.Sat(a*Shoulder09F(d)) : a;
        }
    }
    void SeparateLight(int skinEnd, int wakeEnd, int bowStart, int plasmaStart)
    {
        int afterBow=bowStart+BowCount;
        if (LightPass==Pass.SurfaceOnly)
        {
            Attenuate(skinEnd,afterBow,0);
            Attenuate(plasmaStart,Count,0);
            return;
        }
        if (LightPass==Pass.GasOnly)
        {
            Attenuate(0,skinEnd,0);
            Attenuate(wakeEnd,bowStart,0);
            Attenuate(afterBow,plasmaStart,0);
        }
        float inv=1/Math.Max(.10f,HullLength);
        if(Use09H)
        {
            int lines=plasmaStart+SkirtCount, far=Count-FarCount, fill=far-FillCount;
            Attenuate(bowStart,afterBow,.55f);
            WakeBand09H(skinEnd,wakeEnd,inv,.90f,.65f);
            WakeBand09H(plasmaStart,lines,inv,.88f,.64f);
            WakeBand09H(lines,fill,inv,1f,.78f);
            WakeBand09H(fill,far,inv,.55f,.25f);
            WakeBand09H(far,Count,inv,.72f,.45f);
            return;
        }
        // Older profiles leave the bow unchanged.
        WakeBand09F(skinEnd,wakeEnd,inv);
        WakeBand09F(plasmaStart,Count,inv);
    }


    // V.x = radius ratio minus one, y = signed pitch shift / L, z = peak
    // axial speed deficit divided by station one's. Study 08V, wall 295 K,
    // step 800, outer (5%) cut. See Research/guides.csv. At 15 degrees
    // the cut vanishes at the last station. Fade both corrections to neutral.
    // Never shrink an emitter to zero or invent a centroid for an empty cut.
    V knot2, knot3, knot4, projectedNose, bodyNormal, midBody;
    float surfaceContrast, invBand, invCapsule;

    static V AngleBlend(V low, V mid, V high, float lo, float hi)
    {
        return mid + (low - mid) * lo + (high - mid) * hi;
    }
    void SetNearTable(float sine, float lo, float hi)
    {
        knot2 = AngleBlend(new V(-.022156f, .001077f,.596118f),
                           new V( .028402f,-.007954f,.670713f),
                           new V( .011515f,-.021503f,.704064f),lo,hi);
        knot3 = AngleBlend(new V(-.111723f, .007325f,.468188f),
                           new V( .034877f,-.012128f,.517146f),
                           new V( .016252f,-.034001f,.567177f),lo,hi);
        knot4 = AngleBlend(new V(0,0,.257472f),
                           new V(-.170236f,-.002935f,.291682f),
                           new V( .026682f,-.054830f,.329250f),lo,hi);
        float sign = sine < 0 ? -1f : 1f;
        projectedNose = pitchNormal * sign;
        bodyNormal = (pitchNormal - guideForward * sine) * sign;
        midBody = new V(centre.x,centre.y,Aft - .5f * HullLength);
        invBand = 1 / Math.Max(.10f, .045f * bodyLength);
        // Study 08W paired forward triangles 1886/1914, wall 1400 K.
        // Dimensionless (belly-top)/(belly+top). Use the asymmetry as a
        // weak directional cue only. This is neither local heat nor RGB.
        surfaceContrast = (.935f + lo * (.826f - .935f) + hi * (.967f - .935f)) * guideWeight;
    }

    internal V NearSample(float x)
    {
        if (x <= .028925f) return new V(0,0,1);
        if (x < .116219f) return Mix(new V(0,0,1),knot2,Smooth((x-.028925f)/.087294f));
        if (x < .203513f) return Mix(knot2,knot3,Smooth((x-.116219f)/.087294f));
        if (x < .421749f) return Mix(knot3,knot4,Smooth((x-.203513f)/.218236f));
        return knot4 * (1 - Smooth((x-.421749f)/.578251f));
    }
    // The mean-loss trend determines where to release the existing animated
    // perturbations. It cannot predict their RMS amplitude or their frequency.
    float QuietY(float distance, bool fill)
    {
        if (guideWeight > 0)
        {
            float x = distance*invBody;
            if (x >= 2.25f) return 0;
            // Retain 08K's outer damping. Removing it entirely nearly tripled
            // visual side motion near one length in the first replay.
            float floor = guideWeight * (1-Smooth(x-1.25f));
            float loss = x<1 ? NearSample(x).z : 0;
            return floor * (fill ? .94f+.06f*loss : .70f+.22f*loss);
        }
        // The short central reverse-flow zone in the two 08W capsule runs
        // ended at roughly 0.19 and 0.25 diameters. Ease out around that range.
        if (CapsuleWeight > 0) return CapsuleWeight * (fill ? 1 : .86f) * (1-Smooth((distance*invCapsule-.10f)/.25f));
        return 0;
    }

    // Study 08Z. Four axial stations at 0.029, 0.116, 0.204 and 0.422 L.
    // For each angle, trim is the squared fraction of the peak axial speed
    // loss recovered from cut one to cut four. Endpoints are 0 and 1.
    // Values rounded to 4 decimals from the 400-step reference fields.
    // The 800-step and slower cases are cross-checks. See Research/knots.csv.
    // Using this timing for light is a visual choice, never a plasma model.
    float second, third, coreCut;
    void SetLowWing(float angle, float heat)
    {
        LowWeight = (1 - Smooth((angle-10)*.2f)) *
                    (1 - Smooth((Math.Abs(GuideRight.z)-.09f)*4)) *
                    Smooth((heat-.30f)/.35f) * (1-section.weight);
        zInvLength = 1/bodyLength;
        V low = new V(0.4076f, 0.6333f, 0);
        V mid = new V(0.3562f, 0.5861f, 0);
        V high = new V(0.3322f, 0.5415f, 0);
        V k = angle<=5 ? Mix(low,mid,Smooth(angle/5)) : Mix(mid,high,Smooth((angle-5)/5));
        second = k.x;
        third = k.y;
        // Compensate for overlapping hot cores when viewing the thin profile.
        coreCut = .135f * (1-Smooth(angle/12));
    }
    static float Hermite(float a, float b, float m, float n, float u)
    {
        return a+(b-a)*u*u*(3-2*u)+u*(1-u)*(m*(1-u)-n*u);
    }
    internal float LowTrim(float d)
    {
        float x=d*zInvLength;
        if (x<=.028925f || x>=4.5f || LowWeight<=0) return 0;
        // Matching slopes across stations, bounded by the smaller secant.
        float v=third-second, w=(1-third)*.4f;
        if (x<.116219f) return LowWeight*Hermite(0,second,0,v,(x-.028925f)/.087294f);
        if (x<.203513f) return LowWeight*Hermite(second,third,v,w,(x-.116219f)/.087294f);
        if (x<.421749f) return LowWeight*Hermite(third,1,1-third,0,(x-.203513f)/.218236f);
        // Beyond the last measured cut, gradually restore animated motion.
        return LowWeight * (1-.53f*Smooth((x-.421749f)/.69f)) * (1-Smooth((x-1.70f)/2.8f));
    }

    void StartStudy(float heat)
    {
        CapsuleWeight = Capsule.Weight(this,guideForward,bodyLength,heat,CapsuleEvidence);
        if (CapsuleWeight > 0)
        {
            invCapsule = 1 / Math.Max(.05f, section.diameter);
            Opening *= 1 - .45f * CapsuleWeight;
        }
    }

    // Follow only a fraction of the signed pitch change. Blend *instead* of
    // summing two downwash corrections. The normal is transverse to the span.
    V NearPosition(V p, V relaxed, float x)
    {
        if (x <= .028925f || x >= 1) return relaxed;
        V cut = NearSample(x);
        float gate = Smooth((x-.028925f)/.087294f) * (1-Smooth((x-.421749f)/.578251f));
        V radius = p - centre;
        radius.z = 0;
        return relaxed + (p-relaxed) * (.55f*gate) +
               radius * (.70f*guideWeight*cut.x) + projectedNose * (.55f*guideWeight*bodyLength*cut.y);
    }

    // At matched preview heat, speed affects colour only. Preserve body tints
    // outside Kerbin/Earth. No inferred ionization threshold, spectral or
    // radiometric calibration. The visible palette is an artistic choice.
    internal V Palette(float heat)
    {
        float pale = Smooth((RealismSpeed - 1450f) / 2500f);
        float violet = Smooth((RealismSpeed - 7000f) / 2000f) * Smooth((heat-.35f)/.45f);
        V warm = Mix(new V(1,.29f,.095f), new V(1,.78f,.56f),pale);
        return Mix(warm,new V(.48f,.42f,1),.56f*Heat.Sat(BlueMix*2)*violet);
    }
    void ShadeY(int skinEnd, int wakeEnd, int bowStart, int plasmaStart, float heat)
    {
        float blend = Smooth((heat-.14f)/.51f);
        if (blend <= 0) return;
        V tint = Palette(heat);
        int lineStart = plasmaStart + SkirtCount;
        int fillStart = Count - FarCount - FillCount;
        float inv = 1 / Math.Max(.10f, .55f*bodyLength);
        for (int i=0;i<Count;++i)
        {
            if (i>=wakeEnd && i<bowStart) continue; // sparks
            if (i<skinEnd || (i>=bowStart && i<plasmaStart))
            {
                // 09A surface light has already been set by its own part.
                if (thermal) continue;
                // Avoid a second complete shell on the cool side. Preserve
                // the line of the leading edge and the detached bow.
                float cut = 0;
                if (guideWeight>0)
                {
                    V delta = dots[i].p - midBody;
                    float lee = Smooth(.5f + .5f*delta.Dot(bodyNormal)*invBand);
                    float rear = Smooth(.5f - delta.Dot(guideForward)*invBody);
                    cut = surfaceContrast*(.53f*lee + .18f*rear);
                }
                if (CapsuleWeight>0 && (i<bowStart || i>=bowStart+BowCount))
                    cut = .25f * CapsuleWeight;
                dots[i].alpha *= 1 - blend * cut;
                continue;
            }
            float aft = (dots[i].p.z - Aft) * inv;
            float release = Smooth(aft);
            bool strand = i>=lineStart && i<fillStart;
            // Reduce luminous overlap close to the hull without darkening
            // the independent fill or touching its control or particle count.
            if (strand || i<lineStart)
            {
                float cut = strand ? .35f : .23f;
                dots[i].alpha *= 1 - blend * (cut + .18f*CapsuleWeight) * (1 - release);
            }
            if (EarthPalette)
            {
                float amount = blend * (.21f+.38f*release);
                dots[i].rgb = Mix(dots[i].rgb,tint,amount);
            }
        }
    }
}
}
