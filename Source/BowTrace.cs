// Emberwake | Project the live bow onto a camera-facing plane at its nose.
// All coordinates are in the same wind frame as the submitted particles.
using System;
namespace Emberwake
{
internal sealed class BowTrace
{
    internal const int N = 49;
    internal readonly V[] center = new V[N];
    readonly float[] edge = new float[N];
    internal V up;
    internal float half, strength;
    static float Root(float n) { return (float)Math.Sqrt(Math.Max(0,n)); }
    internal bool Trace(Flow f, V eye)
    {
        strength = 0;
        // Flow emits wings, hull and plasma after the bow in that order.
        int end = f.Count - f.PlasmaCount - f.HullCount - f.WingCount;
        int begin = end - f.BowCount;
        if (begin < 0 || f.BowCount < 3 || f.Step <= 0) return false;
        V pivot = f.dots[begin].p;
        V view = eye - pivot;
        float dist = Root(view.Dot(view));
        if (dist < .1f) return false;
        view = view * (1 / dist);
        float across = Root(view.x * view.x + view.y * view.y);
        if (across <= .14f) return false;
        V side = new V(view.y / across, -view.x / across, 0);
        up = new V(-side.y * view.z, side.x * view.z, -across);
        float low = float.MaxValue, high = -low, peak = 0;
        // First find screen extent, then rasterize only within each splat's support.
        for (int pass=0; pass<2; pass++)
        {
            for (int i=begin; i<end; i++)
            {
                Dot d = f.dots[i];
                if (d.alpha <= 0) continue;
                V delta = d.p - pivot;
                float depth = dist - view.Dot(delta);
                if (depth < .12f * dist) return false;
                float scale = dist / depth;
                float x = side.Dot(delta) * scale, r = d.size * .32f * scale;
                if (pass == 0)
                {
                    low = Math.Min(low,x-r);
                    high = Math.Max(high,x+r);
                    peak = Math.Max(peak,d.alpha);
                    continue;
                }
                float stride = (high-low)/(N-1);
                float y = up.Dot(delta) * scale;
                int last = Math.Min(N-1,(int)((x+r-low)/stride)+1);
                for (int j=Math.Max(0,(int)((x-r-low)/stride)); j<=last; j++)
                {
                    float dx = x-(low+j*stride);
                    if (Math.Abs(dx) <= r) edge[j] = Math.Max(edge[j],y+Root(r*r-dx*dx));
                }
            }
            if (!(high-low > .001f) || peak <= .0001f) return false;
            if (pass == 0) for (int i=0;i<N;i++) edge[i]=float.MinValue;
        }
        int prev = -1;
        for (int i=0;i<N;i++)
        {
            if (edge[i]==float.MinValue) continue;
            for(int j=prev+1;j<i;j++)
                edge[j]=prev<0 ? edge[i] : edge[prev]+(edge[i]-edge[prev])*(j-prev)/(i-prev);
            prev=i;
        }
        if (prev<0) return false;
        for(int i=prev+1;i<N;i++) edge[i]=edge[prev];
        half = Math.Max(.012f, .31f*f.BowDistance + .32f*f.Step);
        for (int i=0;i<N;i++)
        {
            float smooth = (edge[Math.Max(0,i-1)] + 2*edge[i] + edge[Math.Min(N-1,i+1)])*.25f;
            float h = Math.Max(edge[i],smooth) + 1.12f*half;
            center[i] = pivot + side*(low+i*(high-low)/(N-1)) + up*h;
        }
        float s=(across-.14f)/.86f;
        strength = s*s*(3-2*s)*Math.Min(1,peak*9);
        return strength > .001f;
    }
}
}
