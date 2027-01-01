// MIT. Actual emitter and observation code, with a mock Unity surface. No GPU or EXR validation.
using System;
using System.Globalization;
using UnityEngine;
using Emberwake;

namespace UnityEngine.Rendering
{
 public enum IndexFormat { UInt32 }
 public enum ShadowCastingMode { Off }
}
namespace UnityEngine
{
 public static class Mathf {public static float Min(float a,float b){return Math.Min(a,b);}public static int RoundToInt(float x){return (int)Math.Round(x);}}
 public class Object {public static void Destroy(Object o){}}
 public enum HideFlags { HideAndDontSave }
 public struct Vector3 {public Vector3(float a,float b,float c){x=a;y=b;z=c;}public float x,y,z; public static Vector3 zero;}
 public struct Quaternion {}
 public struct Matrix4x4 {}
 public struct Color { public float r,g,b; public static Color clear; public static Color white=new Color{r=1,g=1,b=1}; }
 public struct Rect {public Rect(float x,float y,float w,float h){}}
 public class Transform {public Vector3 position,forward=new Vector3(0,0,1),right=new Vector3(1,0,0),up=new Vector3(0,1,0); public Quaternion rotation;public Matrix4x4 localToWorldMatrix;
  public Vector3 InverseTransformPoint(Vector3 x){return x;} public Vector3 InverseTransformDirection(Vector3 x){return x;}
  public void SetPositionAndRotation(Vector3 x,Quaternion y){}}
 public class Camera {public bool isActiveAndEnabled=true,orthographic;
  public int pixelWidth=1600,pixelHeight=900,cullingMask=1;public Transform transform=new Transform();
  public float aspect=16/9f,fieldOfView=60,nearClipPlane=.1f,farClipPlane=500;
  public Matrix4x4 projectionMatrix,worldToCameraMatrix;}
 public static class QualitySettings {public static string activeColorSpace="Linear";}
 public static class Time {public static int frameCount=100;}
 public enum RenderTextureFormat {ARGBHalf}
 public enum RenderTextureReadWrite {Linear}
 public enum TextureFormat {RGBAHalf}
 public class Material {public bool SetPass(int i){return true;}}
 public class SystemInfo {public static bool supports32bitsIndexBuffer=true,supported=true;
  public static bool SupportsRenderTextureFormat(RenderTextureFormat x){return supported;}
  public static bool SupportsTextureFormat(TextureFormat x){return supported;}}
 public static class GL {
  public static int depth,open; public static bool sRGBWrite=true,flip,blank; public const int QUADS=7;
  public static int full,pushed; public static float offset,scale=1; 
  static int corners; static float lx,ly; static Color tint;
  public static void PushMatrix(){depth++;pushed++;} public static void PopMatrix(){depth--;}
  public static void LoadOrtho(){if(depth!=1)throw new Exception();}
  public static void Clear(bool x,bool y,Color c){Graphics.px=new Color[512*288];}
  public static void Begin(int type){open++;corners=0;if(type!=7) throw new Exception("wrong mode");}
  public static void End(){open--;}
  public static void Color(Color c){tint=c;}
  public static void TexCoord2(float s,float t){}
  public static void Vertex3(float x,float y,float z) {
    if(Graphics.error) throw new Exception("draw");
    if(open!=1||depth!=1||sRGBWrite||z!=0)throw new Exception("state");
    x=x*512+offset;y=y*288;if(flip)y=288-y;
    if(corners==0){lx=x;ly=y;}
    if(corners==2 && !blank) {
        float cx=(lx+x)/2,cy=(ly+y)/2;
        float rx=Math.Abs(lx-x)*.5f*scale,ry=Math.Abs(ly-y)*.5f*scale;
        for(int j=Math.Max(0,(int)(cy-ry));j<288 && j<cy+ry;j++)
        for(int i=Math.Max(0,(int)(cx-rx));i<512 && i<cx+rx;i++){
            double xx=(i+.5-cx)/rx,yy=(j+.5-cy)/ry;
            double a=Math.Max(0,(Math.Exp(-5*(xx*xx+yy*yy))-.00674)/.99326);
            Graphics.px[i+512*j].r+=(float)a*tint.r;
        }
        full++;
    }
    corners=(corners+1)%4;
  }
 }
 public static class Graphics {public static bool error; public static Color[] px;}
 public class RenderTexture {public bool sRGB;public RenderTextureFormat format;public static RenderTexture active=new RenderTexture();
  public static int temps;
  public static RenderTexture GetTemporary(int w,int h,int d,RenderTextureFormat f, RenderTextureReadWrite t){temps++;return new RenderTexture();}
  public static void ReleaseTemporary(RenderTexture t){temps--;}}
 public class Texture2D:Object {public HideFlags hideFlags;
  public Texture2D(int w,int h,TextureFormat f,bool a,bool b){}public enum EXRFlags{None}
  public void ReadPixels(Rect x,int a,int b,bool q){} public Color[] GetPixels(){return Graphics.px;}}
 public class ImageConversion {public static bool error;
  public static byte[] EncodeToEXR(Texture2D tex,Texture2D.EXRFlags f){
   if(error)return null;
   var b=new byte[100];b[0]=118;b[1]=47;b[2]=49;b[3]=1;return b;}}
 public class ParticleSystemRenderer {public bool enabled=true; public float maxParticleSize=.32f;}
 public class ParticleSystem {public struct Particle {public Vector3 position; public Color startColor; public float startSize;}}
 public class GameObject:Object {public Transform transform=new Transform();public int layer;
  public HideFlags hideFlags;public GameObject(string n){}public T AddComponent<T>() where T:new(){return new T();}
  public void SetActive(bool q){}}
}
class Planetarium{public static double GetUniversalTime(){return 41234.56789;}}
class FlightCamera{public static FlightCamera fetch=new FlightCamera();public Camera mainCamera=new Camera();}
class Part{public Transform transform=new Transform();}
class Vessel{public Part rootPart=new Part();public Guid id=Guid.NewGuid();}
class FlightGlobals{public static Vessel ActiveVessel=new Vessel();}

namespace Emberwake
{
 public sealed partial class EntryDisplay {
  Flow flow=new Flow(); float level=.84f,wakeStart=680,gain=1,plasma=2,trail=1;
  int submitted,shaderIndex=0,quality=2,baseLook=0;
  Flow.Look[] styles={Flow.Look.Realism};
  string ActiveLook { get { return styles[baseLook].ToString(); } }
  bool isActiveAndEnabled=true,failed=false,preview=false,off=false,glow=true,wake=true,sparks=true,streaks=true;
  string[] shaders={"Particles/Additive"};Material material=new Material();
  Vessel active=FlightGlobals.ActiveVessel;Part root=FlightGlobals.ActiveVessel.rootPart;
  GameObject anchor=new GameObject("");ParticleSystem.Particle[] buffer=new ParticleSystem.Particle[Flow.MaxDots];
  ParticleSystemRenderer billboards=new ParticleSystemRenderer();static bool External(){return true;}
  static int checks;static void Need(bool ok,string label){++checks;if(!ok)throw new Exception(label);}
  static string[] Get(string id,bool images,string expected)
  {
   var before=RenderTexture.active;
   object[] r=Read09D(id,images);
   Need((string)r[3]==expected,(string)r[3]+" expected "+expected);
   Need((string)r[0]=="09D1" && r.Length==7,"version");
   Need(GL.open==0 && GL.depth==0 && GL.sRGBWrite && RenderTexture.temps==0 && RenderTexture.active==before,"state");
   for(int i=4;i<=6;i++)Need((r[i]!=null)==(expected=="images"),"image set");
   var row=((string)r[2]).Split(',');
   if(row.Length>1)Need(row.Length==52 && ((string)r[1]).Split(',').Length==row.Length,"width");
   return row;
  }
  static void Near(float x,double y){Need(Math.Abs(x-y)<.00001,x+" != "+y);}
  static void LensTest()
  {
   var camera=new Camera();
   var a=new Transform();a.position=new Vector3(0,0,30);
   var lens=new Render09.Lens(camera,a,.32f);
   float x,y,r;
   Need(lens.Project(Vector3.zero,2.5f,out x,out y,out r),"in view");
   Near(x,.5);Near(y,.5);
   Near(2*r*288,2.5*144*Math.Sqrt(3)/30);
   float r30=r;
   Need(lens.Project(new Vector3(0,0,-15),2.5f,out x,out y,out r),"near");
   Near(r,2*r30);
   Need(!lens.Project(new Vector3(0,0,-31),1,out x,out y,out r),"behind");
   Need(!lens.Project(new Vector3(0,0,480),1,out x,out y,out r),"far");
   Need(!lens.Project(new Vector3(60,0,0),1,out x,out y,out r),"offscreen");
   Need(lens.Project(Vector3.zero,70,out x,out y,out r),"limit");
   Near(r,.16);
   a.position=new Vector3(2,-1,31);
   a.forward=new Vector3(-1,0,0);a.right=new Vector3(0,0,1);
   lens=new Render09.Lens(camera,a,.32f);
   Need(lens.Project(new Vector3(-1,3,1),2.5f,out x,out y,out r),"shifted rotated anchor");
   Near(x,.5+Math.Sqrt(3)*.5*9/16/30);
   Near(y,.5+Math.Sqrt(3)/30);
   Near(r,r30);
   camera.fieldOfView=90;
   lens=new Render09.Lens(camera,a,.32f);
   Need(lens.Project(new Vector3(-1,3,1),2.5f,out x,out y,out r),"fov");
   Near(r,2.5*.25/30);
   camera.fieldOfView=0;
   try{new Render09.Lens(camera,a,.32f);Need(false,"bad field of view");}
   catch(Render09.Failure f){Need(f.Message=="camera_range","status");}
  }
  void Test()
  {
   CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("de-DE");
   string id=active.id.ToString();
   Get(id,false,"no_live_sample");
   flow.Apply(Flow.Look.Realism,out gain,out wakeStart,out plasma,out trail,out quality,out level);
   wakeStart=680;level=.84f;
   var forward=new V(0,0,-1);
   flow.shapes[0]=new Solid(new V(0,0,0),new V(1,0,0),new V(0,1,0),new V(0,0,1),new V(1,1,2));
   flow.Scan(1,null,false,forward);
   flow.Atmosphere(2105,.01,false);
   for(int i=0;i<240;i++) {flow.AdvanceVisuals(1f/60);flow.AdvanceLoad(1f/60,forward,0,false,.84f);}
   flow.SetSkinKelvin(0,1958);
   LensTest();
   anchor.transform.position=new Vector3(0,0,30);
   for(int i=0;i<buffer.Length;i++)
   {buffer[i].startColor=Color.white;buffer[i].position=new Vector3(1,1,0);buffer[i].startSize=.40f;}
   long particles=0;
   for(int t=0;t<4;t++)for(int bits=0;bits<16;bits++)
   {
    quality=t;glow=(bits&1)!=0;wake=(bits&2)!=0;sparks=(bits&4)!=0;streaks=(bits&8)!=0;
    flow.LightPass=Flow.Pass.Soft;
    Draw();
    submitted=flow.Count;
    Publish09D(.93f);
    int calls=GL.pushed;var row=Get(id,false,"scalars"); Need(GL.pushed==calls,"no signal render");
    Need(row[0]=="100" && row[1]=="41234.56789" && row[3]=="Realism" && row[51]=="none","timestamp");
    if(submitted==0) {Get(id,true,"no_particles");continue;}
    var split=new Split09(flow,submitted);
    Need(split.skin.count+split.air.count+split.sparks.count==submitted,"counts");
    Need((split.sparks.count>0)==sparks,"sparks");
    var original=new Dot[submitted];Array.Copy(flow.dots,original,submitted);
    if(bits==15){
     var img=Get(id,true,"images");
     for(int c=0;c<38;c++)Need(img[c]==row[c],"repeated read");
     Need(img[38]=="512" && img[39]=="288" && img[40]!="0" && img[45]!="0" && img[50]=="0" && img[51]=="ok" && img[2]=="0.16.0","image units");
    }
    for(int layer=0;layer<2;layer++)
    {
     flow.LightPass=layer==0?Flow.Pass.SurfaceOnly:Flow.Pass.GasOnly;
     Draw();Need(flow.Count==submitted,"stable support");
     for(int i=0;i<flow.Count;i++)
     {
      Group09 g=split.At(i);
      Need(flow.dots[i].alpha==((int)g==layer?original[i].alpha:0),"layer ownership");
     }
    }
    particles+=submitted;
   }
   flow.LightPass=Flow.Pass.Soft;Draw();submitted=flow.Count;Publish09D(.93f);
   SystemInfo.supported=false;Get(id,true,"hdr_unavailable");SystemInfo.supported=true;
   GL.blank=true;Get(id,true,"projection_blank");GL.blank=false;
   GL.offset=4;Get(id,true,"projection_position");GL.offset=0;
   GL.scale=2;Get(id,true,"projection_scale");GL.scale=1;
   GL.flip=true;var f=Get(id,true,"images");GL.flip=false;
   Need(Graphics.px[264+152*512].r>0 && Graphics.px[264+135*512].r==0,"projected flipped location");
   var s=Get(id,true,"images");
   foreach(int code in new int[]{40,45}) {double delta=double.Parse(f[code],CultureInfo.InvariantCulture)/double.Parse(s[code],CultureInfo.InvariantCulture)-1;Console.WriteLine("Flipped sum delta {0}",delta); Need(Math.Abs(delta)<.0002,"upside-down projection recovered");}
   Need(Graphics.px[264+152*512].r>0 && Graphics.px[264+135*512].r==0,"projected location");
   Graphics.error=true;Get(id,true,"render_error");Graphics.error=false;
   ImageConversion.error=true;Get(id,true,"encode_failed");ImageConversion.error=false;
   Get(Guid.NewGuid().ToString(),false,"vessel_mismatch");
   preview=true;Get(id,true,"no_live_sample");preview=false;
   flow.SelectLight(false,true);Draw();submitted=flow.Count;Publish09D(.93f);flow.SelectLight(true,false);Need(WakeVariant=="09H","09H tag before switch");
   Draw();submitted=flow.Count;Publish09D(.93f);flow.TestWake09F=false;Need(WakeVariant=="09F","variant stamped prior to GUI");
   Time.frameCount++;Get(id,false,"stale_frame");Unpublish09D();Get(id,false,"no_live_sample");
   Need(WakeVariant=="","variant stale");
   Console.WriteLine("PASS. {0} particles across 4 tiers and 16 layer combinations. {1} assertions.",particles,checks);
   Console.WriteLine("Projection and mock GL passed. Position, rotation, range, FOV, clipping, scale, marker failures, vertical flip, state cleanup, draw and encoding failures. Live GPU untested.");
  }
  void Draw() {flow.Draw(4,level,gain,1,Flow.Tint("Kerbin"),glow,wake,sparks,streaks?plasma:0,trail,quality,1);}
  public static void Main(){new EntryDisplay().Test();}
 }
}
