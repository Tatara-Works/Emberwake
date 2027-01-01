// Emberwake 09G. MIT. No file I/O. Only plain BCL values cross the plugin boundary.
using System;
using UnityEngine;


namespace Emberwake
{
public sealed partial class EntryDisplay
{
    static EntryDisplay published09;
    string variant09;
    public static string WakeVariant
    {
        get { var e = published09; return e==null || e.stamp09!=Time.frameCount ? "" : e.variant09; }
    }
    int stamp09;
    double time09;
    float target09;
    string mode09;
    Flow.Pass pass09;
    int quality09;
    bool glow09,wake09,sparks09,streaks09,thermal09;
    float gain09,plasma09,trail09,start09;

    void Unpublish09D()
    {
        if(ReferenceEquals(published09,this)) published09=null;
    }
    void Publish09D(float target)
    {
        if(preview) return;
        // Capture defaults and settings at submission, before OnGUI can change them.
        // Scalar reduction and image allocation are both deferred until requested.
        try
        {
            stamp09=Time.frameCount;
            time09=Planetarium.GetUniversalTime();
            target09=target;
            mode09=ActiveLook; pass09=flow.LightPass; quality09=quality;
            glow09=glow; wake09=wake; sparks09=sparks; streaks09=streaks;
            thermal09=flow.StudyA; gain09=gain; plasma09=plasma; trail09=trail; start09=wakeStart;
            variant09=flow.WakeProfile;
            published09=this;
        }
        catch(Exception) { Unpublish09D(); }
    }

    // Call on the main thread after WaitForEndOfFrame. Never substitute an older frame.
    public static object[] Read09D(string vesselGuid, bool images)
    {
        try
        {
            EntryDisplay e=published09;
            if(e==null || !e.isActiveAndEnabled || e.failed || e.preview || e.off || !External())
                return Wire09.Result("no_live_sample");
            Guid id;
            if(!Guid.TryParse(vesselGuid,out id) || e.active==null || e.active!=FlightGlobals.ActiveVessel ||
               e.active.id!=id || e.active.rootPart!=e.root)
                return Wire09.Result("vessel_mismatch");
            if(e.stamp09!=Time.frameCount) return Wire09.Result("stale_frame");
            return e.Observe09(images);
        }
        catch(Exception) { return Wire09.Result("observer_error"); }
    }

    object[] Observe09(bool images)
    {
        int n=submitted;
        Split09 split=n==0?default(Split09):new Split09(flow,n);
        // Names come exclusively from the fixed shader whitelist. Never export arbitrary user strings.
        string shader=material==null?"pending":shaders[shaderIndex].Replace(' ','_').Replace('/','_');
        string prefix=Wire09.Fields(stamp09,time09,"0.16.0",mode09,pass09,quality09,start09,
            level,target09,split.skin.count,split.air.count,split.sparks.count,split.skin.source,
            split.air.source,split.sparks.source,n>0,thermal09,glow09,wake09,streaks09,sparks09,
            gain09,plasma09,trail09,shader,QualitySettings.activeColorSpace);
        string cameraFields=new string(',',11);
        string status="scalars";
        try
        {
            Camera cam=FlightCamera.fetch==null ? null : FlightCamera.fetch.mainCamera;
            if(cam!=null)
            {
                Vector3 p=cam.transform.InverseTransformPoint(n>0 ? anchor.transform.position : root.transform.position);
                Vector3 d=n>0 ? cam.transform.InverseTransformDirection(anchor.transform.forward) : Vector3.zero;
                cameraFields=Wire09.Fields(cam.pixelWidth,cam.pixelHeight,cam.aspect,cam.fieldOfView,
                    cam.nearClipPlane,cam.farClipPlane,p.x,p.y,p.z,d.x,d.y,d.z);
            }
            if(images)
            {
                if(n==0 || material==null || anchor==null || billboards==null || !billboards.enabled)
                    status="no_particles";
                else if(cam==null || !cam.isActiveAndEnabled || cam.orthographic || cam.pixelWidth<=0 ||
                        cam.pixelHeight<=0 || (cam.cullingMask & (1<<anchor.layer))==0)
                    status="camera_unavailable";
                else if(!SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf) ||
                        !SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf))
                    status="hdr_unavailable";
                else
                {
                    using(var pair=new Render09())
                    {
                        pair.Init(cam,anchor.transform,material,billboards.maxParticleSize,buffer,n);
                        pair.CheckProjection();
                        Frame09 dark=pair.Pass(split,Group09.Sparks,true);
                        Frame09 skin=pair.Pass(split,Group09.Surface,false);
                        Frame09 air=pair.Pass(split,Group09.Atmosphere,false);
                        string flags="";
                        if(dark.peak>0) flags+="dark_nonzero_";
                        if(skin.peak==0 && split.skin.source>0) flags+="skin_blank_";
                        if(air.peak==0 && split.air.source>0) flags+="air_blank_";
                        if(skin.peak>=65504 || air.peak>=65504) flags+="saturated_";
                        if(shaderIndex>=3) flags+="alternate_blend_";
                        if(skin.edge>0 || air.edge>0) flags+="border_";
                        string suffix=Wire09.Fields(pair.width,pair.height,skin.r,skin.g,skin.b,skin.peak,skin.edge,
                            air.r,air.g,air.b,air.peak,air.edge,dark.peak,flags==""?"ok":flags.TrimEnd('_'));
                        return Wire09.Result("images",prefix+","+cameraFields+","+suffix,skin.exr,air.exr,dark.exr);
                    }
                }
            }
        }
        catch(Exception ex)
        {
            status=ex is Render09.Failure ? ex.Message : "render_error";
        }
        return Wire09.Result(status,prefix+","+cameraFields+new string(',',14)+"none");
    }
}

// Separate black-background diagnostic passes of the submitted billboard arrays.
// No secondary scene camera, render-layer changes or writes to the live particle system.
internal struct Frame09
{
    internal double r,g,b;
    internal float peak;
    internal int edge;
    internal byte[] exr;
}
internal sealed class Render09 : IDisposable
{
    internal sealed class Failure : Exception { internal Failure(string why):base(why){} }
    public int width,height;
    RenderTexture target;
    Texture2D sensor;
    ParticleSystem.Particle[] original;
    Material brush;
    int count;
    bool invertY;
    internal struct Lens
    {
        internal Vector3 origin,right,up,forward;
        internal float fx,fy,aspect,near,far,cap;
        internal Lens(Camera cam,Transform anchor,float limit)
        {
            origin=cam.transform.InverseTransformPoint(anchor.position);
            right=cam.transform.InverseTransformDirection(anchor.right);
            up=cam.transform.InverseTransformDirection(anchor.up);
            forward=cam.transform.InverseTransformDirection(anchor.forward);
            aspect=cam.aspect;
            near=cam.nearClipPlane; far=cam.farClipPlane;
            cap=limit*.5f;
            if(!(cam.fieldOfView>0 && cam.fieldOfView<180 && near>0 && far>near && cap>0))
                throw new Failure("camera_range");
            fy=(float)(.5/Math.Tan(cam.fieldOfView*(Math.PI/360.0)));
            fx=fy/aspect;
        }

        // Camera space has +Z forward. Both the live anchor and flight
        // camera are unit scale. Use the camera-relative basis only once.
        internal bool Project(Vector3 p,float size,out float x,out float y,out float radius)
        {
            x=y=radius=0;
            float z=origin.z+right.z*p.x+up.z*p.y+forward.z*p.z;
            if(!(z>=near && z<=far && size>0))return false;
            x=.5f+(origin.x+right.x*p.x+up.x*p.y+forward.x*p.z)*fx/z;
            y=.5f+(origin.y+right.y*p.x+up.y*p.y+forward.y*p.z)*fy/z;
            radius=Math.Min(cap,.5f*size*fy/z); // Radius in fractions of image height.
            float rx=radius/aspect;
            return x+rx>0 && x-rx<1 && y+radius>0 && y-radius<1;
        }
    }
    Lens lens;
    internal void Init(Camera cam,Transform anchor,Material mat,float maxSize,
                       ParticleSystem.Particle[] live,int n)
    {
        if(!(cam.aspect>=.125f && cam.aspect<=8)) throw new Failure("camera_aspect");
        width=Mathf.RoundToInt(512*Mathf.Min(1,cam.aspect));
        height=Mathf.RoundToInt(512*Mathf.Min(1,1/cam.aspect));
        lens=new Lens(cam,anchor,maxSize);
        target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
        if(target==null || target.format!=RenderTextureFormat.ARGBHalf || target.sRGB)
            throw new Failure("hdr_unavailable");
        sensor=new Texture2D(width,height,TextureFormat.RGBAHalf,false,true);
        sensor.hideFlags=HideFlags.HideAndDontSave;
        brush=mat;
        original=live; count=n;
    }

    // No baked replica or inherited camera projection. The shader receives
    // screen-aligned quads with the live texture and submitted packed colors.
    static void Quad(float x,float y,float rx,float ry,Color tint)
    {
        GL.Color(tint);
        GL.TexCoord2(0,0); GL.Vertex3(x-rx,y-ry,0);
        GL.TexCoord2(0,1); GL.Vertex3(x-rx,y+ry,0);
        GL.TexCoord2(1,1); GL.Vertex3(x+rx,y+ry,0);
        GL.TexCoord2(1,0); GL.Vertex3(x+rx,y-ry,0);
    }
    void Draw(Split09 split,Group09 group,bool markers)
    {
        if(!brush.SetPass(0)) throw new Failure("shader_unavailable");
        GL.LoadOrtho();
        GL.Begin(GL.QUADS);
        try
        {
            if(markers)
            {
                Quad(.25f,.25f,10f/width,10f/height,Color.white);
                Quad(.75f,.75f,10f/width,10f/height,Color.white);
                return;
            }
            for(int i=0;i<count;i++)
            {
                if(split.At(i)!=group)continue;
                var dot=original[i];
                float x,y,r;
                if(!lens.Project(dot.position,dot.startSize,out x,out y,out r))continue;
                Quad(x,invertY?1-y:y,r/lens.aspect,r,dot.startColor);
            }
        }
        finally { GL.End(); }
    }

    Color[] Read(Split09 split,Group09 group,bool dark,bool markers)
    {
        var saved=RenderTexture.active;
        bool write=GL.sRGBWrite;
        GL.PushMatrix();
        try
        {
            RenderTexture.active=target;
            GL.sRGBWrite=false;
            GL.Clear(true,true,Color.clear);
            if(!dark) Draw(split,group,markers);
            sensor.ReadPixels(new Rect(0,0,width,height),0,0,false);
        }
        finally
        {
            RenderTexture.active=saved;
            GL.sRGBWrite=write;
            GL.PopMatrix();
        }
        Color[] px=sensor.GetPixels();
        if(px.Length!=width*height) throw new Failure("readback_size");
        return px;
    }

    // Two independent position and scale fiducials on a separate cleared pass.
    // A failure leaves the numerical row intact and emits no image files.
    internal void CheckProjection()
    {
        Color[] px=Read(default(Split09),Group09.Sparks,false,true);
        double[] sum=new double[2],cx=new double[2],cy=new double[2],r2=new double[2];
        for(int i=0;i<px.Length;i++)
        {
            double a=px[i].r;
            if(!(a>=0 && a<=65504)) throw new Failure("projection_invalid");
            if(a==0)continue;
            double x=(i%width)+.5,y=(i/width)+.5;
            int j=x<.5*width?0:1;
            sum[j]+=a;cx[j]+=a*x;cy[j]+=a*y;r2[j]+=a*(x*x+y*y);
        }
        for(int j=0;j<2;j++)
        {
            if(sum[j]<=0)throw new Failure("projection_blank");
            double x=cx[j]/sum[j],y=cy[j]/sum[j],spread=r2[j]/sum[j]-x*x-y*y;
            if(j==0)invertY=y>.5*height;
            double desired=.25+.5*j;
            if(Math.Abs(x-desired*width)>1.25 || Math.Abs((invertY?height-y:y)-desired*height)>1.25)
                throw new Failure("projection_position");
            // Gaussian radial second moment is approximately 18 px^2.
            // Tolerate filtering, bilinear interpolation and color-space differences.
            if(!(spread>=7 && spread<=34))throw new Failure("projection_scale");
        }
    }
    internal Frame09 Pass(Split09 split,Group09 group,bool dark)
    {
        Color[] px=Read(split,group,dark,false);
        Frame09 result=new Frame09();
        for(int i=0;i<px.Length;i++)
        {
            Color c=px[i];
            if(!(c.r>=0 && c.r<=65504 && c.g>=0 && c.g<=65504 && c.b>=0 && c.b<=65504))
                throw new Failure("invalid_pixel");
            result.r+=c.r; result.g+=c.g; result.b+=c.b;
            float v=Math.Max(c.r,Math.Max(c.g,c.b));
            if(v>result.peak) result.peak=v;
            if(v>0 && (i<width || i>=width*(height-1) || i%width==0 || i%width==width-1))
                result.edge++;
        }
        byte[] bytes=ImageConversion.EncodeToEXR(sensor,Texture2D.EXRFlags.None);
        if(bytes==null || bytes.Length<100 || bytes.Length>2200000 ||
           bytes[0]!=118 || bytes[1]!=47 || bytes[2]!=49 || bytes[3]!=1)
            throw new Failure("encode_failed");
        result.exr=bytes;
        return result;
    }
    public void Dispose()
    {
        if(sensor!=null) UnityEngine.Object.Destroy(sensor);
        if(target!=null) RenderTexture.ReleaseTemporary(target);
    }
}
}
