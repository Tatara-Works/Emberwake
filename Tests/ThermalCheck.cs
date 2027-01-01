// Thermal and optical layer invariants for Emberwake Study 09A. MIT.
using System;
using Emberwake;
static class ThermalCheck
{
    static int checks;
    static void Need(bool test, string name)
    {
        if(!test) throw new Exception(name);
        ++checks;
    }
    static float gain, near, plasma, trail;
    static Dot[] Draw(Flow f, Flow.Pass pass, float gas, int q)
    {
        f.LightPass=pass;
        f.Draw(4,gas,gain,near,Flow.Tint("Kerbin"),true,true,false,plasma,trail,q,1);
        Need(f.Count>0 && f.Count<=f.Limit,"budget");
        var a=new Dot[f.Count];
        Array.Copy(f.dots,a,a.Length);
        return a;
    }
    static float Sum(Dot[] a)
    {
        float s=0;
        foreach(var d in a) s+=d.alpha;
        return s;
    }
    static void Equal(Dot[] a,Dot[] b, bool rgb)
    {
        Need(a.Length==b.Length,"length");
        for(int i=0;i<a.Length;i++)
            Need(a[i].alpha==b[i].alpha && (a[i].p-b[i].p).Within(0) &&
                 a[i].size==b[i].size && (!rgb || (a[i].rgb-b[i].rgb).Within(0)),"layer changed");
    }
    static void Main()
    {
        foreach(double v in new double[]{double.NaN,double.PositiveInfinity,-1,0,300,599,10001})
            Need(Flow.ThermalLight.At(v).strength==0,"invalid temperature");
        double previous=0;
        for(int k=600;k<=10000;k+=5)
        {
            double red=Flow.ThermalLight.RedRatio(k);
            var light=Flow.ThermalLight.At(k);
            Need(red>previous && light.rgb.Within(1) && light.strength>0 && light.strength<=1.1f,"temperature ordering");
            previous=red;
        }
        Need(Math.Abs(Flow.ThermalLight.RedRatio(1958)-1)<1e-8,"reference");
        for(int blend=0;blend<=10;blend++)
        {
            float last=1;
            for(int n=-200;n<=2000;n++){
                float x=n/100f, a=Flow.WakeTransmission(x,blend*.1f);
                Need(a>0 && a<=last && (x>1 || a==1),"transmission");
                last=a;
            }
        }
        Need(Math.Abs(Flow.WakeTransmission(4,0)-.4f)<1e-6 &&
             Math.Abs(Flow.WakeTransmission(4,1)-1/3.7f)<1e-6,"station response");
        var f=new Flow();
        int quality;
        float demo;
        f.Apply(Flow.Look.Realism,out gain,out near,out plasma,out trail,out quality,out demo);
        var forward=new V(0,0,-1);
        for(int i=0;i<2;i++){
            f.shapes[i]=new Solid(new V(i==0?-1.2f:1.2f,0,0),new V(1,0,0),new V(0,1,0),new V(0,0,1),new V(1,1,2));
            f.shapes[i].round=false;
        }
        f.Scan(2,null,false,forward);
        f.Atmosphere(2105,.01,false);
        for(int tick=0;tick<240;tick++){
            f.AdvanceVisuals(1f/60);
            f.AdvanceLoad(1f/60,forward,0,false,.84f);
        }
        for(int q=0;q<4;q++){
            f.SetSkinKelvin(0,1958); f.SetSkinKelvin(1,300);
            var all=Draw(f,Flow.Pass.Soft,.84f,q);
            var skin=Draw(f,Flow.Pass.SurfaceOnly,.84f,q);
            var gas=Draw(f,Flow.Pass.GasOnly,.84f,q);
            Need(Sum(skin)>0 && Sum(gas)>0,"empty layer");
            Need(all.Length==skin.Length && skin.Length==gas.Length,"pass count");
            for(int i=0;i<all.Length;i++)
                Need(skin[i].alpha+gas[i].alpha==all[i].alpha && skin[i].alpha*gas[i].alpha==0 &&
                     (skin[i].p-gas[i].p).Within(0) && (skin[i].rgb-gas[i].rgb).Within(0),"partition");
            f.SetSkinKelvin(0,300);
            Need(Sum(Draw(f,Flow.Pass.SurfaceOnly,.84f,q))==0,"cold skin");
            Equal(gas,Draw(f,Flow.Pass.GasOnly,.84f,q),false);
            f.SetSkinKelvin(1,1958);
            var swapped=Draw(f,Flow.Pass.SurfaceOnly,.84f,q);
            int left=0,right=0;
            for(int i=0;i<f.SkinCount;i++){
                if(skin[i].alpha>0){Need(skin[i].p.x<0 && swapped[i].alpha==0,"left owner");left++;}
                if(swapped[i].alpha>0){Need(swapped[i].p.x>0 && skin[i].alpha==0,"right owner");right++;}
            }
            Need(left>0 && right>0,"both owners");
            Need(Sum(Draw(f,Flow.Pass.SurfaceOnly,0,q))>0,"hot skin persists");
            Need(Sum(Draw(f,Flow.Pass.GasOnly,0,q))==0,"zero gas");
            f.SetSkinKelvin(1,double.NaN);
            Need(Sum(Draw(f,Flow.Pass.SurfaceOnly,.84f,q))==0,"stale owner");
        }
        f.Atmosphere(0,0,true);
        f.PreviewKelvin=800;
        var cool=Draw(f,Flow.Pass.SurfaceOnly,.84f,quality);
        f.PreviewKelvin=2160;
        Need(Sum(Draw(f,Flow.Pass.SurfaceOnly,.84f,quality))>Sum(cool),"preview");
        f.PreviousLight();
        var legacy=Draw(f,Flow.Pass.Soft,.84f,quality);
        f.PreviewKelvin=800;
        Equal(legacy,Draw(f,Flow.Pass.Soft,.84f,quality),true);
        f.ResetPreviewLab();
        f.Atmosphere(2105,.01,false);
        Need(f.StudyA && Sum(Draw(f,Flow.Pass.SurfaceOnly,.84f,quality))==0,"return to flight");
        Console.WriteLine("PASS 09A. {0} checks including swapped owners, cold skin, thermal persistence, gas split, preview, four budgets and decay.",checks);
    }
}
