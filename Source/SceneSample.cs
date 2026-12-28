using System;
namespace Emberwake
{
// Pixel-space offsets. Preserve ordinary refraction, compress extremes smoothly
// and taper at the edge so clamped pixels do not smear across the image.
internal static class SceneSample
{
    public static void Limit(float u,float v,int width,int height,ref float dx,ref float dy)
    {
        float distance2=dx*dx+dy*dy;
        float room=Math.Min(Math.Min(u,1-u)*width,Math.Min(v,1-v)*height)-1;
        if(!(room>0) || !(distance2>0) || float.IsInfinity(distance2))
        { dx=dy=0; return; }
        float length=(float)Math.Sqrt(distance2);
        float knee=Math.Max(3f,Math.Min(width,height)*.009f);
        float reach=length<=knee ? length : 2*knee-knee*knee/length;
        float edge=Math.Min(1,room/(reach+1));
        float gain=Math.Min(room,reach*edge*edge*(3-2*edge))/length;
        dx*=gain; dy*=gain;
    }
}
}
