// Offline fixtures, compiled outside the game assembly. MIT.
using System;
using System.Collections.Generic;
using Emberwake;
using UnityEngine;

namespace UnityEngine
{
    internal struct Vector3
    {
        public float y;
        public Vector3(float y) { this.y = y; }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3(a.y - b.y); }
        public static float Dot(Vector3 a, Vector3 b) { return a.y * b.y; }
    }
    internal sealed class Transform
    {
        public Vector3 up = new Vector3(1), position = new Vector3(0);
    }
}
internal class PartModule { public string moduleName = ""; }
internal class ModuleEngines : PartModule {}
internal class ModuleEnginesFX : ModuleEngines {}
internal class ModuleLiftingSurface : PartModule {}
internal class ModuleControlSurface : ModuleLiftingSurface {}
internal class ModuleResourceIntake : PartModule {}
internal class ModuleAblator : PartModule {}
internal class ModuleCommand : PartModule {}
internal class Info { public string name = ""; }
internal class Part
{
    public int CrewCapacity;
    public bool ShieldedFromAirstream;
    public Transform transform = new Transform();
    public Info partInfo = new Info();
    public List<PartModule> Modules = new List<PartModule>();
}
internal class Vessel
{
    public Transform ReferenceTransform = new Transform();
    public List<Part> parts = new List<Part>();
}

internal static class CapsuleCheck
{
    static int tests;
    static void Check(bool good, string test)
    {
        if (!good) throw new InvalidOperationException(test);
        tests++;
    }
    static void Evidence()
    {
        var v = new Vessel();
        var pod = new Part { CrewCapacity = 3 };
        var shield = new Part();
        shield.transform.position = new Vector3(-1);
        shield.Modules.Add(new ModuleAblator());
        pod.Modules.Add(new ModuleCommand());
        v.parts.Add(shield);
        Check(CapsuleParts.Evidence(v) == 0, "No control part");
        v.parts.Add(pod);
        Check(CapsuleParts.Evidence(v) == 1, "Stock shield behind the pod");
        v.parts.Reverse();
        Check(CapsuleParts.Evidence(v) == 1, "Part ordering");
        shield.ShieldedFromAirstream = true;
        Check(CapsuleParts.Evidence(v) == 0, "Hidden ablator");
        shield.ShieldedFromAirstream = false;
        v.ReferenceTransform.up = new Vector3(-1);
        Check(CapsuleParts.Evidence(v) == 0, "Shield forward of control");
        v.ReferenceTransform.up = new Vector3(1);
        Part extra = new Part();
        v.parts.Add(extra);
        foreach (var m in new PartModule[] {
            new ModuleResourceIntake(), new ModuleEnginesFX(), new ModuleControlSurface(),
            new ModuleLiftingSurface(), new PartModule {moduleName = "ProceduralWing" }})
        {
            extra.Modules.Clear(); extra.Modules.Add(m);
            Check(CapsuleParts.Evidence(v) == 0, "Stage or wing");
        }
        extra.Modules.Clear(); extra.partInfo.name = "B9_PWing";
        Check(CapsuleParts.Evidence(v) == 0, "Wing name");
        v.parts.Remove(extra); v.parts.Remove(shield);
        Check(CapsuleParts.Evidence(v) == .3f, "Bare pod fallback");
        pod.CrewCapacity = 0;
        Check(CapsuleParts.Evidence(v) == 0, "Probe without shield");
        pod.Modules.Add(new ModuleAblator());
        Check(CapsuleParts.Evidence(v) == 1, "Integrated ablator");
        Check(CapsuleParts.Evidence(null) == 0, "Missing vessel");
    }

    // 08W analytic shield, fillets and cone in metres. Sample via the stock scanner.
    sealed class Reference08W : ISurface
    {
        public bool Select(int i, Solid s, int n) { return true; }
        public float Rear {get; private set;}
        public float Front(float x, float y)
        {
            double r = Math.Sqrt(x*x+y*y);
            if (r>1.25) return Flow.Miss;
            double tip = 2.5-Math.Sqrt(2.38*2.38-1.13*1.13);
            double z = r<1.13*2.5/2.38 ? 2.5-Math.Sqrt(6.25-r*r) :
                tip-Math.Sqrt(.12*.12-(r-1.13)*(r-1.13));
            double yh = 1.13 + .12*Math.Sqrt(.75), yl = .32+.15*Math.Sqrt(.75);
            double baseZ = tip + .06 + (yh-yl)*Math.Sqrt(3)+.075;
            Rear = (float)(r>=yh ? tip+Math.Sqrt(.12*.12-(r-1.13)*(r-1.13)) :
                       r>=yl ? tip+.06+(yh-r)*Math.Sqrt(3) :
                       r>.32 ? baseZ-.15+Math.Sqrt(.15*.15-(r-.32)*(r-.32)) : baseZ);
            return (float)z;
        }
    }
    static void Main()
    {
        Evidence();
        var f = new Flow { Realism = true };
        V X = new V(1,0,0), Y = new V(0,1,0), Z = new V(0,0,1);
        f.shapes[0] = new Solid(new V(0,0,.94916f),X,Z,Y,new V(1.25f,.94916f,1.25f));
        f.Scan(1,new Reference08W(),false,Z);
        float d = 2*(float)Math.Sqrt(f.Area/Math.PI);
        float w = Capsule.Weight(f,Z,1.898325f,.84f,1);
        float gap = Capsule.Gap(.08f,d,.55f,w);
        Console.WriteLine("08W scanned diameter {0:F4} m. Bluntness {1:F3}. Weight {2:F3}. Bow {3:F4} m.",
                          d, f.Bluntness, w, gap);
        Check(w>.95f && gap>.34f && gap<.385f, "08W reference");
        Check(Capsule.Weight(f,Z,1.899f,.84f,0)==0,"No evidence");
        Check(Capsule.Weight(f,Z,1.899f,.84f,float.NaN)==0,"Bad evidence");
        Check(Capsule.Weight(f,Z,1.899f,.15f,1)==0,"Cold");
        Check(Capsule.Weight(f,Z*(-1),1.899f,.84f,1)==0,"Nose first");
        Check(Capsule.Weight(f,Y,1.899f,.84f,1)==0,"Sideways");
        Check(Capsule.Weight(f,Z,8,.84f,1)==0,"Rocket");
        Check(Capsule.Weight(f,Z,.12f,.84f,1)==0,"Shield alone");
        Check(Capsule.Gap(.08f,d,.55f,0)==.08f,"No gap when disabled");
        Check(Math.Abs(Capsule.Gap(.08f,d,.275f,w) - gap*.5f)<.001,"User stand-off");
        float prev = 1;
        for(int i=0; i<=180; ++i)
        {
            double a = i*Math.PI/180;
            V axis = new V((float)Math.Sin(a),0,(float)Math.Cos(a));
            float now = Capsule.Weight(f,axis,1.899f,.84f,1);
            Check(now>=0 && now<=prev && prev-now<.085f,"Tumble continuity on fixed silhouette");
            prev = now;
        }
        f.Adaptive = false;
        Check(Capsule.Weight(f,Z,1.899f,.84f,1)==0,"Manual response");
        f.Adaptive = true; f.Realism = false;
        Check(Capsule.Weight(f,Z,1.899f,.84f,1)==0,"Artist look");
        float gain, near, plasma, trail, heat;
        int tier;
        f.Apply(Flow.Look.Realism,out gain,out near,out plasma,out trail,out tier,out heat);
        f.CapsuleEvidence=1;
        f.Scan(1,new Reference08W(),false,Z);
        for(int i=0;i<120;++i)
        {
            f.Atmosphere(2105,.01,false);
            f.AdvanceVisuals(1f/60);
            f.AdvanceLoad(1f/60,Z,6,false,.84f);
        }
        f.Draw(2,.84f,gain,near,Flow.Tint("Kerbin"),true,true,true,plasma,trail,tier);
        Console.WriteLine("Actual 09A live-path draw. Weight {0:F4}. Bow {1:F4} m. {2} particles.",
                           f.CapsuleWeight, f.BowDistance, f.Count);
        Check(f.StudyY && f.CapsuleWeight>.95f && f.ShapeWeight==0, "09A shield guide");
        Check(f.BowCount>0 && f.BowDistance>.34f && f.BowDistance<.385f, "09A drawn bow");
        Check(f.Count<=Flow.Capacity(tier) && f.PlasmaCount>0, "09A budget");
        float narrow=f.Opening;
        f.Compare(true);
        f.Draw(2,.84f,gain,near,Flow.Tint("Kerbin"),true,true,true,plasma,trail,tier);
        Check(f.CapsuleWeight==0 && f.BowDistance<.30f && f.Opening>narrow,"08K baseline");
        f.ResetPreviewLab();
        f.CapsuleEvidence=0;
        f.Draw(2,.84f,gain,near,Flow.Tint("Kerbin"),true,true,true,plasma,trail,tier);
        Check(f.CapsuleWeight==0,"09A unknown shape fallback");

        Console.WriteLine("Capsule gate checks passed: " + tests);
    }
}
