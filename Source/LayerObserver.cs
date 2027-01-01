// Emberwake Study 09D. MIT. Pure observation of a single finished Draw.
using System;
using System.Globalization;
namespace Emberwake
{
internal enum Group09 { Surface, Atmosphere, Sparks }
internal struct Layer09
{
    public int count;
    public double source;
    public void Add(Dot d)
    {
        count++;
        source+=(double)d.alpha*Math.Max(d.rgb.x,Math.Max(d.rgb.y,d.rgb.z))*d.size*d.size;
    }
}

internal struct Split09
{
    public Layer09 skin,air,sparks;
    readonly int wake,spark,bow,panels,plasma;
    public Group09 At(int i)
    {
        if(i<wake || (i>=panels && i<plasma)) return Group09.Surface;
        return i>=spark && i<bow ? Group09.Sparks : Group09.Atmosphere;
    }
    public Split09(Flow f, int count)
    {
        skin=air=sparks=new Layer09();
        wake=f.FirstWake; spark=f.FirstSpark; bow=f.FirstBow;
        panels=bow+f.BowCount; plasma=f.FirstPlasma;
        if(count!=f.Count || count<1 || count>Flow.MaxDots || wake<0 || wake>spark ||
           spark>bow || bow>panels || panels>plasma || plasma>count ||
           plasma-panels!=f.WingCount+f.HullCount || count-plasma!=f.PlasmaCount)
            throw new InvalidOperationException("draw_order");
        for(int i=0;i<count;i++)
        {
            switch(At(i))
            {
                case Group09.Surface: skin.Add(f.dots[i]); break;
                case Group09.Atmosphere: air.Add(f.dots[i]); break;
                default: sparks.Add(f.dots[i]); break;
            }
        }
    }
}
internal static class Wire09
{
    public const string Header="emitter_frame,emitter_ut_s,build,mode,pass,quality,wake_start_m_s,gas_control,gas_target,skin_count,air_count,spark_count,skin_source,air_source,spark_source,emitting,thermal_skin,glow,wake,streaks,sparks,gain,plasma,trail,shader,project_color_space,camera_width,camera_height,camera_aspect,fov_y_deg,near_m,far_m,anchor_x_m,anchor_y_m,anchor_z_m,axis_x,axis_y,axis_z,exr_width,exr_height,skin_r_sum,skin_g_sum,skin_b_sum,skin_max,skin_edge_px,air_r_sum,air_g_sum,air_b_sum,air_max,air_edge_px,dark_max,image_quality";
    public static string Fields(params object[] values)
    {
        string[] fields=new string[values.Length];
        for(int i=0;i<values.Length;i++)
        {
            object v=values[i];
            if(v==null) fields[i]="";
            else if(v is float || v is double)
            {
                double n=Convert.ToDouble(v,CultureInfo.InvariantCulture);
                if(double.IsNaN(n) || double.IsInfinity(n)) throw new InvalidOperationException("nonfinite");
                fields[i]=((IFormattable)v).ToString("R",CultureInfo.InvariantCulture);
            }
            else if(v is bool) fields[i]=(bool)v?"1":"0";
            else fields[i]=Convert.ToString(v,CultureInfo.InvariantCulture);
        }
        return string.Join(",",fields);
    }
    public static object[] Result(string status,string row="",byte[] surface=null,byte[] air=null,byte[] dark=null)
    {
        return new object[]{"09D1",Header,row,status,surface,air,dark};
    }
}
}
