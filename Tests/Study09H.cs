// Study 09H. Same thermal and particle paths as the DLL, without Unity. MIT.
using System;
using System.Globalization;
using System.IO;
namespace Emberwake {
internal sealed partial class Flow {
    static int tests;
    static void Need(bool v,string msg){if(!v)throw new Exception(msg);++tests;}
    static float g,n,p,l;
    static V front=new V(0,0,-1);
    Dot[] Render(Pass pass,int tier){
        LightPass=pass;
        Draw(4,.84f,g,n,Tint("Kerbin"),true,true,false,p,l,tier,1);
        Need(Count>0 && Count<=Limit,"budget");
        Dot[] result=new Dot[Count]; Array.Copy(dots,result,Count); return result;
    }
    static void Equal(Dot[] a,Dot[] b){
        Need(a.Length==b.Length,"count");
        for(int i=0;i<a.Length;i++) Need(a[i].alpha==b[i].alpha && (a[i].p-b[i].p).Within(0) &&
          (a[i].rgb-b[i].rgb).Within(0) && a[i].size==b[i].size,"non-reversible switch");
    }
    void Setup(Look mode){
        int tier;float demo;
        Apply(mode,out g,out n,out p,out l,out tier,out demo);
        for(int i=0;i<2;i++){
            shapes[i]=new Solid(new V(i==0?-1.2f:1.2f,0,0),new V(1,0,0),new V(0,1,0),new V(0,0,1),new V(1,1,2));
            shapes[i].round=false;
        }
        Scan(2,null,false,front);Atmosphere(2105,.01,false);
        for(int t=0;t<240;t++){AdvanceVisuals(1f/60);AdvanceLoad(1f/60,front,0,false,.84f);}
        SetSkinKelvin(0,1776); SetSkinKelvin(1,2132);
    }
    void Exercise(){
        Setup(Look.Realism);
        for(int q=0;q<4;q++){
            SelectLight(false,false);var d=Render(Pass.Soft,q);
            Need(WakeProfile=="09D","D");
            SelectLight(true,false);var f=Render(Pass.Soft,q);
            Need(WakeProfile=="09F","F");
            SelectLight(false,true);var h=Render(Pass.Soft,q);
            Need(WakeProfile=="09H","H");
            var a=Render(Pass.GasOnly,q);var s=Render(Pass.SurfaceOnly,q);
            Need(h.Length==d.Length&&d.Length==a.Length&&a.Length==s.Length,"layers");
            double dAir=0,hAir=0;
            for(int i=0;i<h.Length;i++){
                Need(h[i].alpha==s[i].alpha+a[i].alpha && s[i].alpha*a[i].alpha==0,"pass partition");
                Need(h[i].alpha>=0 && h[i].alpha<=d[i].alpha+1e-6f,"bounded light");
                Need((h[i].p-d[i].p).Within(0) && (d[i].rgb-h[i].rgb).Within(0) && d[i].size==h[i].size,"motion or hue");
                if(i>=FirstBow && i<FirstBow+BowCount)Need(Math.Abs(.55f*d[i].alpha-h[i].alpha)<1e-6f,"bow");
                if(a[i].alpha>0){dAir+=d[i].alpha;hAir+=a[i].alpha;}
            }
            Need(BowCount>0 && dAir>hAir && hAir>0,"no light");
            SelectLight(false,false);Equal(d,Render(Pass.Soft,q));
            SelectLight(true,true);Equal(f,Render(Pass.Soft,q));
            SelectLight(false,true);Equal(h,Render(Pass.Soft,q));
            PreviousLight();Need(!Use09H,"legacy path");ResetPreviewLab();Need(Use09H,"resume");
        }
    }
    void Synthetic(){
        Setup(Look.Realism);SelectLight(false,true);
        // One slot per group, plus a second fill slot for the nested interior.
        Aft=0;HullLength=1;Count=10;BowCount=1;SkirtCount=1;FillCount=2;InteriorCount=1;FarCount=1;
        float[] near={1,.90f,1,.55f,1,.88f,1,.55f,.55f,.72f};
        float[] far={1,.65f,1,.55f,1,.64f,.78f,.25f,.25f,.45f};
        for(int x=-1;x<=50;x++){
            float z=x/10f;
            for(int j=0;j<10;j++)dots[j]=new Dot{p=new V(0,0,z),alpha=1};
            SeparateLight(1,2,3,5);
            for(int j=0;j<10;j++){
                float t=Heat.Sat((z-.15f)/2.35f);t=t*t*(3-2*t);
                float u=(j==1||j>=5)?WakeTransmission(z,CapsuleWeight):1;
                Need(Math.Abs(dots[j].alpha-u*(near[j]+(far[j]-near[j])*t))<1e-6,"layer range "+j);
            }
        }
    }
    static void Main(string[] args){
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        foreach(double k in new double[]{-1,double.NaN,0,599,double.PositiveInfinity,10001})
            Need(ThermalLight.At(k).strength09H==0,"temperature cutoff");
        float prev=0;
        for(int k=600;k<=10000;k++){
            float v=ThermalLight.At(k).strength09H;
            Need(v>=prev&&v>0&&v<=1.1f,"monotone and bounded");prev=v;
        }
        double r=ThermalLight.RedRatio(2100);
        Need(Math.Abs(ThermalLight.Exposure09H(.8*r)-.8)<1e-7,"smooth knee");
        Need(Math.Abs(ThermalLight.Exposure09H(.8001*r)-ThermalLight.Exposure09H(.7999*r)-.0002)<2e-7,"smooth join");
        new Flow().Exercise();new Flow().Synthetic();
        foreach(Look mode in Enum.GetValues(typeof(Look))){
            if(mode==Look.Realism)continue;
            Flow f=new Flow();f.Setup(mode);
            f.SelectLight(false,false);var a=f.Render(Pass.Soft,2);
            f.SelectLight(false,true);Equal(a,f.Render(Pass.Soft,2));Need(f.WakeProfile=="artist","artist");
        }
        Console.Error.WriteLine("PASS. {0} checks. Four tiers, D/F/H toggles, gas/surface, five artist looks, temperature sweep and synthetic far layer.",tests);
        if(args.Length==0)return;
        Console.WriteLine("segment,elapsed_s,shield_K,red_over_1958,old_strength,H_strength");
        var lines=File.ReadAllLines(args[0]);
        for(int i=1;i<lines.Length;i++){
            var cells=lines[i].Split(','); var k=Double.Parse(cells[10]);var t=ThermalLight.At(k);
            Console.WriteLine("{0},{1},{2:R},{3:R},{4:R},{5:R}",cells[0],cells[2],k,ThermalLight.RedRatio(k),t.strength,t.strength09H);
        }
    }
}
}
