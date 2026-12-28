using System;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
namespace Emberwake
{
internal sealed class BowLens
{
    internal bool failed;
    bool flip;
    const int Rows=BowTrace.N, Cols=9, Max=Rows*Cols;
    readonly BowTrace trace=new BowTrace();
    Flow flow;
    Transform anchor;
    float gain;
    readonly List<Vector3> points=new List<Vector3>(Max);
    readonly List<Vector2> uv=new List<Vector2>(Max);
    readonly List<int> tris=new List<int>(Max*12);
    readonly List<Color32> colors=new List<Color32>(Max);
    Camera camera;
    CommandBuffer draw;
    Material sample;
    Mesh mesh;
    RenderTexture scene;
    CameraEvent Pass;
    int w,h;
    public void Fail(Exception e)
    {
        failed=true;
        Dispose();
        Debug.LogWarning("[Emberwake] Optics unavailable "+e.GetType().Name);
    }
    internal void Dispose()
    {
        if (draw!=null) Camera.onPreCull-=Render;
        if(draw!=null)
        {
            if(camera) camera.RemoveCommandBuffer(Pass,draw);
            draw.Release(); draw=null;
        }
        if(scene){ scene.Release(); Object.Destroy(scene); }
        if(mesh) Object.Destroy(mesh);
        if(sample) Object.Destroy(sample);
        scene=null; mesh=null; sample=null; camera=null;
    }
    void Init(Camera c)
    {
        var shader=Shader.Find("Unlit/Transparent");
        if(!shader || !shader.isSupported) shader=Shader.Find("Sprites/Default");
        if(!shader || !shader.isSupported) throw new InvalidOperationException("No refraction material");
        sample=new Material(shader);
        mesh=new Mesh(); mesh.MarkDynamic();
        draw=new CommandBuffer { name="Emberwake | Bow refraction" };
        camera=c; camera.AddCommandBuffer(Pass,draw);
        Camera.onPreCull+=Render;
    }
    internal void Set(Camera c, Transform frame, Flow f, float amount, bool flipY, bool afterAlpha)
    {
        if (failed) return;
        CameraEvent desired=afterAlpha?CameraEvent.AfterForwardAlpha:CameraEvent.AfterEverything;
        if (camera!=c || draw==null || Pass!=desired) { Dispose(); Pass=desired; Init(c); }
        anchor=frame; flow=f; gain=amount; flip=flipY;
    }
    static Vector3 Vec(V v) { return new Vector3(v.x,v.y,v.z); }
    void Strip(Camera c)
    {
        if (!anchor || flow==null) return;
        Vector3 origin=anchor.position;
        Quaternion rotation=anchor.rotation;
        Vector3 eye=Quaternion.Inverse(rotation)*(c.transform.position-origin);
        if(!trace.Trace(flow,new V(eye.x,eye.y,eye.z))) return;
        Vector3 across=rotation*Vec(trace.up)*trace.half;
        int start=0;
        float xmin=1,xmax=0,ymin=1,ymax=0;
        for (int i=0;i<Rows;i++)
        {
            Vector3 mid=origin+rotation*Vec(trace.center[i]);
            Vector3 lo=c.WorldToViewportPoint(mid-across), hi=c.WorldToViewportPoint(mid+across);
            if (lo.z<=c.nearClipPlane || hi.z<=c.nearClipPlane) { points.Clear(); return; }
            float dx=(hi.x-lo.x)*w, dy=(hi.y-lo.y)*h;
            float width=(float)Math.Sqrt(dx*dx+dy*dy);
            float taper=Math.Min(1,Math.Min(i,Rows-1-i)*.20f);
            // Preserve the old 0–4 response. Above 4 the displacement
            // budget grows with the dial even on a narrow projected bow.
            float limit=.32f*Math.Max(1,gain*.25f);
            float amp=taper*trace.strength*Math.Min(limit,2.6f*gain/Math.Max(.01f,width));
            for(int col=0;col<Cols;col++)
            {
                float t=2f*col/(Cols-1)-1;
                Vector3 point=mid+across*t;
                Vector3 q=c.WorldToViewportPoint(point);
                xmin=Math.Min(xmin,q.x); xmax=Math.Max(xmax,q.x);
                ymin=Math.Min(ymin,q.y); ymax=Math.Max(ymax,q.y);
                // Zero displacement along both borders and at the ends of the strip.
                float bend=-3.4f*t*(1-t*t)*(1-t*t)*amp;
                // Leave a texel at the viewport edge instead of stretching the border.
                float sx=dx*bend, sy=dy*bend;
                SceneSample.Limit(q.x,q.y,w,h,ref sx,ref sy);
                float y=q.y+sy/h;
                points.Add(point);
                uv.Add(new Vector2(q.x+sx/w,flip ? 1-y : y));
                colors.Add(new Color32(255,255,255,255));
            }
        }
        if(xmin>=1 || xmax<=0 || ymin>=1 || ymax<=0) { points.Clear(); return; }
        for(int row=1;row<Rows;row++)
            for(int col=1;col<Cols;col++)
            {
                int n=start+row*Cols+col;
                for(int pass=0;pass<2;pass++)
                {
                    int b=pass==0?n-1:n-Cols,d=pass==0?n-Cols:n-1;
                    tris.Add(n);tris.Add(b);tris.Add(d);
                    tris.Add(n-Cols-1);tris.Add(d);tris.Add(b);
                }
            }
    }
    void Render(Camera c)
    {
        if(c!=camera || draw==null || failed) return;
        try
        {
            draw.Clear();
            w=c.pixelWidth; h=c.pixelHeight;
            if(w<16 || h<16) return;
            points.Clear(); uv.Clear(); colors.Clear(); tris.Clear();
            Strip(c);
            if (points.Count == 0)
                return;
            if (!scene || scene.width != w || scene.height != h)
            {
                if (scene)
                {
                    scene.Release();
                    Object.Destroy(scene);
                }
                scene = new RenderTexture(
                    w, h, 0, c.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default);
                scene.wrapMode = TextureWrapMode.Clamp;
                scene.filterMode = FilterMode.Bilinear;
                if (!scene.Create())
                    throw new InvalidOperationException("No scene texture");
                sample.mainTexture = scene;
            }
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tris, 0);
            draw.Blit(BuiltinRenderTextureType.CameraTarget, scene);
            draw.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
            draw.DrawMesh(mesh, Matrix4x4.identity, sample, 0, 0);
        }
        catch (Exception e)
        {
            Fail(e);
        }
    }
}
public sealed partial class EntryDisplay
{
    BowLens lens;
    void StopRefraction() { if(lens!=null) lens.Dispose(); }
    void ShowRefraction()
    {
        if(refraction<=0 || flow.BowCount==0 || !FlightCamera.fetch || !FlightCamera.fetch.mainCamera)
        {
            StopRefraction();
            return;
        }
        if(lens==null) lens=new BowLens();
        try { lens.Set(FlightCamera.fetch.mainCamera,anchor.transform,flow,refraction,flipBow,bowAfterAlpha); }
        catch(Exception e) { lens.Fail(e); }
    }
}
}
