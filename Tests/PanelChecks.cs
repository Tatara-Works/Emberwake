// Headless flight panel tests. Stand-ins stay outside the plugin.
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace UnityEngine
{
public class Object
{
    public static object instance;
    public static T FindObjectOfType<T>()
        where T : class { return instance as T; }
    public static void Destroy(object obj) {}
    public int GetInstanceID() { return 13; }
}
public class MonoBehaviour : Object
{
}
public class AudioSource
{
    public bool mute;
}
public struct Vector2
{
    public float x, y;
    public Vector2(float a, float b)
    {
        x = a;
        y = b;
    }
}
public struct Vector3
{
    public float x, y, z;
    public Vector3(float a, float b, float c)
    {
        x = a;
        y = b;
        z = c;
    }
    public static Vector3 operator -(Vector3 a, Vector3 b)
    {
        return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
    }
}
public struct Quaternion
{
    public static Quaternion identity;
}
public class Transform : Object
{
    public Vector3 position, forward = new Vector3(0, -1, 0);
    public Transform gameObject
    {
        get {
            return this;
        }
    }
    public bool activeInHierarchy = true;
}
public static class Mathf
{
    public static float Clamp01(float f) { return Clamp(f, 0, 1); }
    public static float Max(float a, float b) { return Math.Max(a, b); }
    public static float Min(float a, float b) { return Math.Min(a, b); }
    public static float Sqrt(float a) { return (float)Math.Sqrt(a); }
    public static float Abs(float a) { return Math.Abs(a); }
    public static int RoundToInt(float n) { return (int)Math.Round(n); }
    public static int CeilToInt(float n) { return (int)Math.Ceiling(n); }
    public static float Clamp(float x, float a, float b) { return Math.Min(b, Math.Max(a, x)); }
}
public static class Time
{
    public static float unscaledTime, unscaledDeltaTime = .02f;
}
public enum KeyCode
{
    Escape,
    P,
    LeftAlt,
    RightAlt
}
public static class Input
{
    public static bool GetKeyDown(KeyCode k) { return false; }
    public static bool GetKey(KeyCode k) { return false; }
    public static Vector3 mousePosition;
    public static bool GetMouseButton(int n) { return false; }
}
public static class Debug
{
    public static void LogWarning(string s) { Console.WriteLine(s); }
}
public struct Rect
{
    public float x, y, width, height;
    public Rect(float a, float b, float c, float d)
    {
        x = a;
        y = b;
        width = c;
        height = d;
    }
    public bool Contains(Vector2 p) { return p.x >= x && p.y >= y && p.x < x + width && p.y < y + height; }
}
public struct Color
{
    public float r, g, b, a;
    public static Color white = new Color(1, 1, 1, 1);
    public Color(float x, float y, float z, float w)
    {
        r = x;
        g = y;
        b = z;
        a = w;
    }
}
public struct Matrix4x4
{
    public static Matrix4x4 Scale(Vector3 x) { return new Matrix4x4(); }
    public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) { return a; }
}
public enum TextureFormat
{
    RGBA32
}
public enum TextureWrapMode
{
    Clamp
}
public class Texture2D
{
    public Color[] pixels;
    public TextureWrapMode wrapMode;
    public static Texture2D whiteTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
    public Texture2D(int w, int h, TextureFormat f, bool m) {}
    public void SetPixels(Color[] p) { pixels = p; }
    public void Apply(bool a, bool b) {}
}
public enum TextAnchor
{
    MiddleCenter,
    MiddleLeft
}
public enum TextClipping
{
    Clip
}
public enum FontStyle
{
    Normal,
    Bold
}
public class GUIStyle
{
    public GUIStyle() {}
    public GUIStyle(GUIStyle s) {}
    public static GUIStyle none = new GUIStyle();
    public object font;
    public int fontSize;
    public FontStyle fontStyle;
    public bool wordWrap, richText;
    public TextClipping clipping;
    public TextAnchor alignment;
    public GUIStyle normal
    {
        get {
            return this;
        }
    }
    public Color textColor;
}
public enum EventType
{
    MouseDown,
    MouseDrag,
    MouseUp,
    Repaint
}
public enum FocusType
{
    Passive
}
public class Event
{
    public static Event current = new Event();
    public EventType type = EventType.Repaint;
    public Vector2 mousePosition = new Vector2(-1, -1);
    public int button;
    public void Use() {}
}
public static class GUIUtility
{
    public static int hotControl;
    public static int GetControlID(int hint, FocusType f) { return hint; }
    public static int GetControlID(FocusType f, Rect r) { return 1 + (int)r.x * 1000 + (int)r.y; }
}
public static class Screen
{
    public static int width = 1440, height = 900;
}
public class GUI
{
    public static bool enabled = true;
    public static GUI skin = new GUI();
    public GUIStyle label = new GUIStyle(), textField = new GUIStyle();
    public static Matrix4x4 matrix;
    public static Color color = Color.white, backgroundColor = Color.white, contentColor = Color.white;
    public delegate void WindowFunction(int id);
    public static Rect Window(int id, Rect r, WindowFunction draw, string caption, GUIStyle s)
    {
        draw(id);
        return r;
    }
    public static Vector2 hit = new Vector2(-1, -1);
    public static bool Button(Rect r, string s, GUIStyle style)
    {
        if (!r.Contains(hit))
            return false;
        hit = new Vector2(-1, -1);
        return true;
    }
    public static void DragWindow(Rect r) {}
    public static string TextField(Rect r, string value, int limit, GUIStyle s) { return value; }
    public static Action<Rect, Texture2D> paint;
    public static Action<Rect, string, GUIStyle> labelDraw;
    public static void DrawTexture(Rect r, Texture2D tex)
    {
        if (paint != null)
            paint(r, tex);
    }
    public static void Label(Rect r, string s, GUIStyle style)
    {
        if (labelDraw != null)
            labelDraw(r, s, style);
    }
}
}

enum ControlTypes
{
    ALL_SHIP_CONTROLS
}
static class InputLockManager
{
    public static bool locked;
    public static void SetControlLock(ControlTypes kind, string name) { locked = true; }
}
namespace Emberwake
{
public sealed partial class EntryDisplay : EmberPanel
{
    class Surface
    {
        public int WingMode = 1, WingCandidates = 2;
        public void Clear() {}
    }
    class Vessel
    {
        public float dynamicPressurekPa = 1;
    }
    readonly Surface surface = new Surface();
    readonly Vessel active = new Vessel();
    readonly Flow flow = new Flow { TestWake09H = true };
    readonly Airflow airFlow = new Airflow();
    readonly Settings settings = new Settings("standin");
    static readonly string[] previewModes = { "Auto", "Nose first", "Tail first" };
    static readonly string[] densities = { "Light", "High", "Ultra", "Max" };
    string saveStatus = "Saved", draft = "", status = "Preview   /   Nose first", shaderName = "Additive";
    const string EditorLock = "name";
    string[] shaders = { "A", "B" };
    int shaderIndex, editing = -1, quality = 1, tunePage, submitted = 0, used = 4;
    bool manage, off, preview, glow = true, wake = true, streaks = true, sparks = true, panel = true,
                               estimating = false, trackingTurn = false, failed = false;
    float gain = 1, stretch = 1, plasma = 2, trail = 5, level = 0, previewLevel = .84f, demoPitch,
          skinGap = .12f, hotspots = 1, nextScan;
    void CloseEditor()
    {
        editing = -1;
        InputLockManager.locked = false;
    }
    void Flush(bool force = false) {}
    void Bind(Profile p, bool restore, bool local)
    {
        p.Bind("Intensity", ref gain, 0, 4, restore);
        BindLayers(p, restore);
    }
    void DisposeFx() {}
    void ApplyLook(Flow.Look look)
    {
        SelectLook(look);
    }
    void SetPreview(bool yes) { RestoreFlightControls(); preview = yes; demoSlip=0; demoPitch=0; if (yes) off=false; }
    void Snapshot() {}
    Rect rect = new Rect(24, 60, 620, 650);
    void OnGUI() { Window(ref rect, Panel); }
    int checks;
    void Test(bool ok)
    {
        if (!ok)
            throw new Exception("Panel check " + checks);
        checks++;
    }
    void Click(int x, int y)
    {
        GUI.hit = new Vector2(x, y);
        OnGUI();
        Test(GUI.hit.x < 0);
    }
    void DragLight(int row, int x)
    {
        Event.current.mousePosition = new Vector2(x, 255 + 35 * row);
        Event.current.type = EventType.MouseDown;
        OnGUI();
        Event.current.type = EventType.MouseUp;
        OnGUI();
        Event.current.type = EventType.Repaint;
    }
    void CheckLayers()
    {
        // Keep pitch and slip fixed while changing the base preset.
        Click(257, 169);
        Test(flow.Realism && flow.Use09H && demoSlip == -5 && demoPitch == 35);
        Click(340, 25);
        Click(78, 521);
        Test(fineTune && tunePage == 7);
        DragLight(1, 322);
        DragLight(2, 462);
        DragLight(3, 357);
        Test(flow.SkirtLight == 0 && flow.InteriorLight == 2 && flow.NearLight == .5f);
        Click(455, 22);
        Click(364, 239);
        draft = "Lab";
        Click(137, 289);
        Test(settings.Looks[1].Name == "Lab" && !InputLockManager.locked);
        Click(450, 25);
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".ini");
        try
        {
            var persisted = new Settings(path);
            Bind(persisted.Current, false, true);
            Test(persisted.Save());
            var loaded = new Settings(path);
            Test(loaded.Load() == "Saved");
            Click(60, 169);
            Test(!flow.Realism);
            Bind(loaded.Current, true, true);
            Test(flow.Realism && styles[baseLook] == Flow.Look.Realism);
            Test(flow.SkirtLight == 0 && flow.InteriorLight == 2 && flow.NearLight == .5f);
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".tmp");
        }
        for (int i = 0; i < styles.Length; i++)
        {
            Click(60 + 97 * i, 169);
            Test(styles[baseLook] == styles[i] && flow.Realism == (styles[i] == Flow.Look.Realism));
            if (!flow.Realism)
                Test(flow.SkirtLight == 1 && flow.InteriorLight == 1 && flow.NearLight == 1);
        }
        Click(455, 22);
        Click(521, 255);
        Test(!manage && flow.Realism && styles[baseLook] == Flow.Look.Realism);
        Test(flow.SkirtLight == 0 && flow.InteriorLight == 2 && flow.NearLight == .5f);
        bool highlighted = false;
        GUI.labelDraw = (r, label, style) => {
            if (label == "Realism" && GUI.color.g == accent.g) highlighted = true;
        };
        OnGUI();
        GUI.labelDraw = null;
        Test(highlighted && preview && demoPitch == 35 && demoSlip == -5 && flow.Use09H);
        Click(340, 25);
        Test(!fineTune && flow.Use09H);
    }
    // Check placement and disabled states through the same widgets as the real panel.
    void NoClick(int x, int y)
    {
        GUI.hit = new Vector2(x, y);
        OnGUI();
        Test(GUI.hit.x == x);
        GUI.hit = new Vector2(-1, -1);
    }
    void Shows(string expected)
    {
        bool found=false;
        GUI.labelDraw=(r,label,style)=>{
            if (r.x<0 || r.y<0 || r.x+r.width>620 || r.y+r.height>650)
                throw new Exception("Label outside window " + label);
            if (label!=null && label.Contains(expected)) found=true;
        };
        OnGUI();
        GUI.labelDraw=null;
        if(!found) throw new Exception("Missing label " + expected);
        Test(found);
    }
    void TestRelease()
    {
        Shows("0.16.0");
        Shows("Simulated skin 1958 K");
        Shows("Layers");
        Test(flow.Use09H && flow.LightPass == Flow.Pass.Soft);
        Click(342,606);
        Test(fineTune && tunePage==7);
        Shows("Test skin");
        DragLight(6,462);
        Test(flow.PreviewKelvin==2800);
        Click(340,25);
        Shows("Simulated skin 2800 K");
        Click(485,86);
        Test(!preview && demoSlip==0 && demoPitch==0 && flow.PreviewKelvin==1958);
        Shows("Live KSP skin");
        Click(211,475);
        Test(flow.Use09H && quality==0 && baseLook==2);
        Click(435,475);
        Test(flow.Use09H && quality==2 && baseLook==2);
        Click(255,169);
        Test(flow.Use09H && quality==2 && trail==9);
        // Legacy profiles have all the numbers but no BaseLook in any slot.
        // Loading them after Realism must not leave thermal mode or layer gains on.
        Profile old = new Profile { Name = "Flight 0.15" };
        old.Values["Intensity"] = 1.125f;
        Bind(old,true,true);
        Test(!flow.Realism && ActiveLook=="Custom" && gain==1.125f);
        Test(flow.SkirtLight==1 && flow.InteriorLight==1 && flow.NearLight==1);
        Shows("Custom");
        Profile converted = new Profile();
        Bind(converted,false,true);
        Click(255,169);
        Test(flow.Use09H && ActiveLook=="Realism");
        Bind(converted,true,true);
        Test(!flow.Realism && ActiveLook=="Custom" && gain==1.125f);
        settings.Looks[2]=old;
        Click(255,169);
        Click(450,22);
        Click(521,310);
        Test(!manage && ActiveLook=="Custom" && !flow.Realism && gain==1.125f);
        Click(255,169);
        Test(flow.Use09H && ActiveLook=="Realism");
    }
    void Run()
    {
        OnGUI();
        Test(wakeStart == 680 && !fineTune);
        Click(55,606);
        Test(fineTune && tunePage==3);
        Click(335,24);
        Test(!fineTune);
        Click(210,607);
        Test(fineTune && tunePage==6);
        Click(55,253);
        Test(tunePage==0);
        wakeStart=1115.625f;
        OnGUI();
        Test(wakeStart==1115.625f);
        Event.current.mousePosition = new Vector2(322, 509);
        Event.current.type = EventType.MouseDown;
        OnGUI();
        Test(wakeStart == 400);
        Event.current.mousePosition = new Vector2(462, 509);
        Event.current.type = EventType.MouseDrag;
        OnGUI();
        Event.current.type = EventType.MouseUp;
        OnGUI();
        Event.current.type = EventType.Repaint;
        Test(wakeStart == 2000);
        Click(540, 80);
        Test(preview);
        Click(167, 123);
        Test(airFlow.Mode == PreviewMode.Nose);
        for (int i = 0; i < 7; i++)
        {
            Click(75, 254 + i * 38);
            OnGUI();
            Test(tunePage == i);
        }
        Test(refraction==1 && !flipBow);
        Event.current.mousePosition = new Vector2(320, 509);
        Event.current.type=EventType.MouseDown;
        OnGUI();
        Test(refraction==0);
        Event.current.mousePosition = new Vector2(437,509);
        Event.current.type=EventType.MouseUp;
        OnGUI();
        Test(refraction==24);
        Event.current.type=EventType.Repaint;
        Click(550,509);
        Test(flipBow && !bowAfterAlpha);
        Click(244,464);
        Test(bowAfterAlpha);
        var optics=new Profile();
        BindBow(optics,false);
        refraction=1;flipBow=bowAfterAlpha=false;
        BindBow(optics,true);
        Test(refraction==24 && flipBow && bowAfterAlpha);
        BindBow(new Profile(),true);
        Test(refraction==24 && flipBow && bowAfterAlpha);
        Click(65, 412);
        Click(401, 350);
        Test(demoPitch == 35);
        Click(64, 334);
        Click(440, 250);
        Test(flow.BlueMix == .38f);
        Click(68, 260);
        Click(558, 463);
        Test(trail == 360);
        Click(450, 22);
        Test(manage);
        Click(406, 193);
        Test(editing == 0 && InputLockManager.locked);
        draft = "Test preset";
        Click(137, 289);
        Test(settings.Looks[0].Name == "Test preset" && !InputLockManager.locked);
        Click(521, 191);
        Test(!manage);
        Click(275, 610);
        Test(nextScan == 0 && !trackingTurn);
        Click(134, 620);
        Test(shaderIndex == 1 && !failed);
        Click(167, 123);
        Click(73, 412);
        Click(495, 354);
        Test(demoPitch == 75);
        Click(390,350);
        Test(demoPitch==35);
        DragLight(6,322);
        Test(demoSlip==-5);
        if (fineTune) Click(338,24);
        CheckLayers();
        TestRelease();
        Test(panel);
        Click(583, 28);
        Test(!panel);
        Console.WriteLine(checks + " panel checks passed");
    }
    static void Main() { new EntryDisplay().Run(); }
}
}
