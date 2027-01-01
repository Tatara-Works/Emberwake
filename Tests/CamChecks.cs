using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Emberwake;

namespace UnityEngine {
  public class Object { public static implicit operator bool(Object o){return o!=null;} public static void Destroy(Object o){} }
  public struct Vector3 {
    public float x,y,z;
    public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
    public static Vector3 operator +(Vector3 a,Vector3 b){return new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);}
    public static Vector3 operator -(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}
    public static Vector3 operator *(Vector3 a,float f){return new Vector3(a.x*f,a.y*f,a.z*f);}
  }
  public struct Quaternion {
    public static Quaternion Inverse(Quaternion q){return q;}
    public static Vector3 operator *(Quaternion q, Vector3 v){return v;}
  }
  public struct Vector2 {public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}}
  public struct Color32 {public Color32(byte a,byte b,byte c,byte d){}}
  public struct Matrix4x4 {public static Matrix4x4 identity;}
  public class Transform:Object {public Transform transform{get{return this;}}public Vector3 position; public Quaternion rotation;}
  public class Shader:Object {public bool isSupported=true;public static Shader Find(string name){return new Shader();}}
  public class Material:Object {public Material(Shader s){} public RenderTexture mainTexture;}
  public class Mesh:Object {
    public List<Vector3> verts; public List<Vector2> tex; public List<int> idx;
    public void Clear(){} public void MarkDynamic(){}
    public void SetVertices(List<Vector3> v){verts=v;} public void SetTriangles(List<int> i,int s){idx=i;}
    public void SetColors(List<Color32> c){} public void SetUVs(int s,List<Vector2> u){tex=u;}
  }
  public enum TextureWrapMode{Clamp} public enum FilterMode{Bilinear} public enum RenderTextureFormat{DefaultHDR,Default}
  public class RenderTexture:Object {
    public int width,height;public TextureWrapMode wrapMode;public FilterMode filterMode;
    public RenderTexture(int w,int h,int d,RenderTextureFormat fmt){width=w;height=h;}
    public bool Create(){return true;} public void Release(){}
  }
  public static class Debug {public static int warnings;public static void LogWarning(string msg){warnings++;Console.WriteLine(msg);}public static void Log(string msg){}}
  public class Camera:Object {
    public Transform transform=new Transform(); public static Action<Camera> onPreCull; public float nearClipPlane=.1f;
    public int pixelHeight=900,pixelWidth=1600; public bool allowHDR;
    public CameraEvent pass;public CommandBuffer current;
    public void AddCommandBuffer(CameraEvent e,CommandBuffer b){if(current!=null)throw new Exception("Duplicate hook");current=b;pass=e;}
    public void RemoveCommandBuffer(CameraEvent e,CommandBuffer b){if(e!=pass||current!=b)throw new Exception("Wrong camera removal");current=null;}
    // Orthographic side view. X camera looking along -X, Z to screen right.
    public Vector3 WorldToViewportPoint(Vector3 p){var d=p-transform.position;return new Vector3(.5f+d.z/55f,.5f+d.y/(55f*pixelHeight/pixelWidth),-d.x);}
  }
}
namespace UnityEngine.Rendering {
  public enum CameraEvent{BeforeForwardAlpha,AfterForwardAlpha,AfterEverything}
  public enum BuiltinRenderTextureType{CameraTarget, CurrentActive}
  public class CommandBuffer{
    public string name;public static Mesh rendered;public static int copies,draws;public static bool failCopy;
    public static BuiltinRenderTextureType source;
    int stage;
    public void Clear(){stage=0;rendered=null;}public void Release(){}
    public void SetRenderTarget(BuiltinRenderTextureType t){if(stage!=1||t!=BuiltinRenderTextureType.CameraTarget)throw new Exception("wrong target");stage=2;}
    public void Blit(BuiltinRenderTextureType x,RenderTexture y){if(failCopy)throw new InvalidOperationException("copy error");if(stage!=0)throw new Exception("Blit order");stage=1;source=x;copies++;}
    public void DrawMesh(Mesh m,Matrix4x4 mat,Material material,int sub,int shader){if(stage!=2)throw new Exception("Expected a scene copy and target restore before drawing");stage=3;rendered=m;draws++;}
  }
}
public class FlightCamera:UnityEngine.Object{public static FlightCamera fetch=new FlightCamera(); public Camera mainCamera;}
namespace Emberwake { public sealed partial class EntryDisplay {
  internal Flow flow;internal Transform anchor=new Transform(); internal bool flipBow,bowAfterAlpha; internal float refraction=1;
  internal void UpdateBow(){ShowRefraction();}
  internal bool Failed{get{return lens!=null&&lens.failed;}}
}}
class CamChecks {
  static void Assert(bool ok,string why){if(!ok)throw new Exception(why);}
  static void Same(Flow f,Dot[] dots){
    Assert(f.Count==dots.Length,"particle count");
    for(int i=0;i<f.Count;i++){
      Dot a=f.dots[i],b=dots[i];
      Assert(a.p.x==b.p.x&&a.p.y==b.p.y&&a.p.z==b.p.z&&a.rgb.x==b.rgb.x&&a.rgb.y==b.rgb.y&&a.rgb.z==b.rgb.z&&a.alpha==b.alpha&&a.size==b.size,"particle changed "+i);
    }
  }
  static void Main(){
    var f=new Flow{ProjectedAxis=new V(0,1,0),BowGain=1,HullGain=1};
    var ship=new Check.Pitched();
    var display=new EntryDisplay{flow=f};
    var c=new Camera(); c.transform.position=new Vector3(80,0,0);FlightCamera.fetch.mainCamera=c;
    var c2=new Camera(); c2.transform.position=new Vector3(80,0,0);
    display.UpdateBow(); Assert(Camera.onPreCull==null,"empty flow");
    bool alternate=false; int frames=0;long dotsChecked=0;
    for(int angle=0;angle<180;angle+=15){
      ship.Pose(f,angle,false);
      f.AdvanceLoad(1f/60,ship.Nose,0,true,.84f);
      for(int tier=0;tier<4;tier++){
        f.Draw(3,.84f,2.88f,2,Flow.Tint("Kerbin"),true,true,true,2.2f,36,tier);
        Assert(f.BowCount>0&&f.Count>0,"live geometry");
        var dots=new Dot[f.Count];Array.Copy(f.dots,dots,f.Count);
        for(int sample=0;sample<4;sample++){
          display.refraction=(sample&1)==0?1:24;
          display.flipBow=(sample&2)!=0;display.bowAfterAlpha=alternate;
          c.pixelWidth=tier%2==0?1600:1920;c.pixelHeight=tier%2==0?900:1080;
          c.allowHDR=tier>1;
          display.UpdateBow();
          Assert(c.current!=null && Camera.onPreCull.GetInvocationList().Length==1,"single capture");
          Assert(c.pass==(alternate? CameraEvent.AfterForwardAlpha : CameraEvent.AfterEverything),"pass");
          int before=CommandBuffer.copies;
          Camera.onPreCull(c2);Assert(CommandBuffer.copies==before,"wrong camera");
          Camera.onPreCull(c);
          Assert(!display.Failed&&CommandBuffer.copies==before+1&&CommandBuffer.draws==before+1,"one copy and draw");
          Assert(CommandBuffer.source==BuiltinRenderTextureType.CameraTarget,"source");
          var m=CommandBuffer.rendered;
          Assert(m.verts.Count==441 && m.idx.Count==4608,"mesh stats");
          float peak=0;
          for(int i=0;i<m.tex.Count;i++){
            var v=c.WorldToViewportPoint(m.verts[i]);var t=m.tex[i];
            float dx=(t.x-v.x)*c.pixelWidth,dy=((display.flipBow?1-t.y:t.y)-v.y)*c.pixelHeight;
            float d=(float)Math.Sqrt(dx*dx+dy*dy);
            Assert(d<=.01801f*c.pixelHeight,"uv out of range");peak=Math.Max(peak,d);
          }
          Assert(peak>0,"flat displacement");
          Same(f,dots); dotsChecked+=dots.Length;
          if(frames<2)Console.WriteLine("{0} source {1} peak displacement {2:F2}px",c.pass,CommandBuffer.source,peak);
          frames++;alternate=!alternate;
        }
      }
    }
    Console.WriteLine("PASS "+frames+" frames across four quality tiers, two capture timings, two image sizes, two gain values. "+dotsChecked+" particles unchanged.");
    display.refraction=0;display.UpdateBow();Assert(c.current==null && Camera.onPreCull==null,"off cleanup");
    display.refraction=1;display.UpdateBow();FlightCamera.fetch.mainCamera=c2;display.UpdateBow();
    Assert(c.current==null&&c2.current!=null&&Camera.onPreCull.GetInvocationList().Length==1,"camera changed");
    var last=new Dot[f.Count];Array.Copy(f.dots,last,f.Count);CommandBuffer.failCopy=true;Camera.onPreCull(c2);
    Assert(display.Failed&&Debug.warnings==1&&c2.current==null&&Camera.onPreCull==null,"failure cleanup");
    Same(f,last);
    f.Draw(4,.84f,2.88f,2,Flow.Tint("Kerbin"),true,true,true,2.2f,36,1);
    Assert(f.Count>0&&f.PlasmaCount>0&&f.BowCount>0&&f.HullCount>0,"live despite lens failure");
    Console.WriteLine("PASS camera swap, stop and forced copy failure isolated. Subsequent frame: "+f.Count+" particles, "+f.PlasmaCount+" plasma, "+f.BowCount+" bow, "+f.HullCount+" hull.");
  }
}
