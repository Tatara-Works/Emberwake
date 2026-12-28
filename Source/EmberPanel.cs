// Ember | MIT. Shared panel controls, compiled into each plugin independently.
using System;
using UnityEngine;
#if EMBERWAKE
namespace Emberwake
#else
namespace EmberLaunch
#endif
{
public abstract class EmberPanel : MonoBehaviour
{
    protected static Color Hex(int value)
    {
        return new Color((value >> 16 & 255) / 255f, (value >> 8 & 255) / 255f, (value & 255) / 255f, 1);
    }
    protected static readonly Color bg = Hex(0x111110), rail = Hex(0x1b1b19), raised = Hex(0x292926),
                                    line = Hex(0x484642), text = Hex(0xfaf8f4), muted = Hex(0xbdbbb5),
                                    accent = Hex(0xff8045), activeFill = Hex(0x40251a), ink = Hex(0x20140d),
                                    warm = Hex(0xffc384), hover = Hex(0x393834);

    protected float scale = 1;
    protected GUIStyle normal, tiny, bold, title, center, field;
    protected Texture2D[] icons;
    protected static readonly string[] art = {
        "2 10 2 14 0 0 6 6 6 18 0 0 11 2 11 22 0 0 16 7 16 17 0 0 21 10 21 14",
        "5 5 19 19 0 0 19 5 5 19",
        "3 6 6 6 0 0 10 6 21 6 0 0 6 4 10 4 10 8 6 8 6 4 0 0 3 17 14 17 0 0 18 17 21 17 0 0 14 15 18 15 18 " +
            "19 14 19 14 15",
        "7 4 20 12 7 20 7 4",
        "5 5 19 5 19 19 5 19 5 5",
        "12 2 16 8 16 18 8 18 8 8 12 2 0 0 8 11 4 16 4 20 8 18 0 0 16 11 20 16 20 20 16 18 0 0 12 20 12 22",
        "8 3 16 3 15 8 19 16 5 16 9 8 8 3 0 0 9 8 15 8 0 0 9 19 9 21 0 0 15 19 15 21",
        "12 2 14 6 14 9 22 15 22 17 14 14 14 18 17 21 7 21 10 18 10 14 2 17 2 15 10 9 10 6 12 2",
        "10 4 15 4 20 9 20 14 14 14 10 10 10 4 0 0 11 12 4 19 0 0 8 9 3 14 0 0 14 15 9 20",
        "8 8 16 8 16 16 8 16 8 8 0 0 12 2 12 5 0 0 2 12 5 12 0 0 19 12 22 12 0 0 12 19 12 22 0 0 5 5 7 7 0 " +
            "0 17 17 19 19",
        "14 2 4 14 11 14 10 22 20 10 13 10 14 2",
        "3 8 7 8 12 4 12 20 7 16 3 16 3 8 0 0 16 9 18 12 16 15 0 0 19 6 22 12 19 18",
        "3 12 9 18 21 5",
        "9 5 16 12 9 19",
        "15 5 8 12 15 19",
        "11 2 16 8 16 12 19 9 20 15 17 20 12 22 6 19 4 14 6 8 9 11 11 7 11 2",
        "3 7 14 7 18 5 16 2 0 0 3 12 20 12 22 15 19 17 0 0 3 17 12 17 15 20 12 22",
        "3 17 8 21 16 21 21 17 0 0 12 2 12 15 0 0 6 9 12 15 18 9",
        "20 19 20 14 17 10 12 8 3 8 0 0 8 3 3 8 8 13",
        "3 6 12 2 21 6 12 11 3 6 0 0 3 11 12 16 21 11 0 0 3 16 12 21 21 16",
        "3 6 5 3 18 3 21 6 21 21 3 21 3 6 0 0 7 3 7 9 16 9 16 3 0 0 7 21 7 14 17 14 17 21",
        "21 4 15 5 9 8 5 14 4 21 0 0 21 10 17 11 12 14 10 21",
        "2 4 8 4 15 10 22 10 0 0 2 20 8 20 15 14 22 14 0 0 3 12 9 12"
    };
    static Texture2D Glyph(string path)
    {
        string[] p = path.Split(new[] { ' ' });
        const int size = 48;
        var pixels = new Color[size * size];
        float ax = 0, ay = 0;
        for (int j = 0; j < p.Length; j += 2)
        {
            float x = int.Parse(p[j]) * 2, y = int.Parse(p[j + 1]) * 2;
            if (ax > 0 && x > 0)
            {
                float u = x - ax, v = y - ay;
                for (int i = 0; i < pixels.Length; i++)
                {
                    float dx = i % size + .5f - ax, dy = size - i / size - .5f - ay;
                    float t = Mathf.Clamp01((dx * u + dy * v) / Mathf.Max(.001f, u * u + v * v));
                    dx -= u * t;
                    dy -= v * t;
                    float alpha = Mathf.Clamp01(2.45f - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[i] = new Color(1, 1, 1, Mathf.Max(alpha, pixels[i].a));
                }
            }
            ax = x;
            ay = y;
        }
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return tex;
    }
    Texture2D mission;
    void LoadMission()
    {
#if TATARA_BADGE
        Texture2D tex=null;
        try
        {
            using(var stream=typeof(EmberPanel).Assembly.GetManifestResourceStream("Tatara.Mission.png"))
            {
                if(stream==null) return;
                using(var reader=new System.IO.BinaryReader(stream))
                {
                    tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
                    if(!ImageConversion.LoadImage(tex,reader.ReadBytes((int)stream.Length),true)) return;
                    tex.wrapMode=TextureWrapMode.Clamp;
                    tex.filterMode=FilterMode.Bilinear;
                    mission=tex;
                }
            }
        }
        catch(System.Exception e) { Debug.LogWarning("[Tatara Works] Mission art unavailable: "+e.Message); }
        finally { if(tex!=null && mission==null) UnityEngine.Object.Destroy(tex); }
#endif
    }
    protected void FreeIcons()
    {
        if (icons != null)
            foreach (var icon in icons)
                if (icon != null)
                    UnityEngine.Object.Destroy(icon);
        icons = null;
        if (mission != null) UnityEngine.Object.Destroy(mission);
        mission=null;
    }
    protected static GUIStyle Style(int size, bool heavy = false, bool middle = false)
    {
        var s = new GUIStyle(GUIStyle.none);
        s.font = GUI.skin.label.font;
        s.fontSize = size;
        s.fontStyle = heavy ? FontStyle.Bold : FontStyle.Normal;
        s.wordWrap = false;
        s.richText = false;
        s.clipping = TextClipping.Clip;
        s.alignment = middle ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        s.normal.textColor = Color.white;
        return s;
    }
    protected void InitUi()
    {
        normal = Style(14);
        tiny = Style(12);
        bold = Style(14, true);
        title = Style(17, true);
        LoadMission();
        center = Style(13, true, true);
        field = new GUIStyle(GUI.skin.textField);
        field.fontSize = 14;
        icons = new Texture2D[art.Length];
        for (int i = 0; i < art.Length; i++)
            icons[i] = Glyph(art[i]);
    }
    protected static void Paint(Rect r, Color c, Texture2D tex)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        GUI.color = c;
        GUI.DrawTexture(r, tex);
        GUI.color = Color.white;
    }
    protected static void Fill(float x, float y, float w, float h, Color c)
    {
        if (w > 0 && h > 0)
            Paint(new Rect(x, y, w, h), c, Texture2D.whiteTexture);
    }
    protected void Icon(int icon, int x, int y, int size, Color color)
    {
        Paint(new Rect(x, y, size, size), color, icons[icon]);
    }
    protected void Txt(int x, int y, int w, int h, string s, Color c, GUIStyle style = null)
    {
        GUI.color = c;
        GUI.Label(new Rect(x, y, w, h), s, style ?? normal);
        GUI.color = Color.white;
    }
    protected bool Btn(int x, int y, int w, int h, string label, bool on = false, int icon = -1,
                       bool primary = false, bool enabled = true)
    {
        Rect r = new Rect(x, y, w, h);
        bool over = r.Contains(Event.current.mousePosition);
        Color fg = !enabled ? muted : primary ? ink : on ? accent : text;
        Fill(x, y, w, h,
             !enabled  ? rail
             : primary ? (over ? text : accent)
             : on      ? activeFill
             : over    ? hover
                       : raised);
        if (on && !primary)
            Fill(x, y + h - 2, w, 2, accent);
        if (icon >= 0)
            Icon(icon, x + (label == "" ? (w - 18) / 2 : 10), y + (h - 18) / 2, 18, fg);
        int pad = icon >= 0 ? 22 : 0;
        if (label != "")
            Txt(x + pad, y, w - pad, h, label, fg, center);
        return enabled && GUI.Button(r, "", GUIStyle.none);
    }
    protected float Rail(int x, int y, int width, float value, float min, float max)
    {
        Rect rect = new Rect(x, y, width, 24);
        int id = GUIUtility.GetControlID(FocusType.Passive, rect);
        var e = Event.current;
        if (e.type == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition))
            GUIUtility.hotControl = id;
        if (GUIUtility.hotControl == id &&
            (e.type == EventType.MouseDown || e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
        {
            value = min + (max - min) * Mathf.Clamp01((e.mousePosition.x - x - 5) / (width - 10));
            if (e.type == EventType.MouseUp)
                GUIUtility.hotControl = 0;
            e.Use();
        }
        float pos = (width - 10) * Mathf.Clamp01((value - min) / (max - min));
        Fill(x + 5, y + 10, width - 10, 4, line);
        Fill(x + 5, y + 10, pos, 4, accent);
        Fill(x + pos, y + 4, 10, 16, text);
        return value;
    }
    protected float Slider(int x, int y, int w, string name, float v, float lo, float hi,
                           string format = "0.##")
    {
        Txt(x, y, 112, 24, name, muted);
        Txt(x + w - 54, y, 54, 24, v.ToString(format), text, bold);
        return Rail(x + 112, y, w - 178, v, lo, hi);
    }
    // Each mod owns one preferred screen anchor across its panels and scenes.
    // A wider panel can slide into view without rewriting the user's anchor.
    static bool placedByUser;
    static float anchorX, anchorY;
    // Title capture stays local to the active IMGUI window. Screen-pixel deltas
    // keep the grab stable as the window moves, including scaled layouts.
    int titleOwner;
    float downX, downY, fromX, fromY, roomX, roomY;
    void MoveTitle(Rect area)
    {
        var e = Event.current;
        int id = GUIUtility.GetControlID(0x45574447, FocusType.Passive);
        if (titleOwner != 0 && GUIUtility.hotControl != titleOwner)
            titleOwner = 0;
        if (e.type == EventType.MouseDown && e.button == 0)
        {
            if (titleOwner != 0)
            {
                GUIUtility.hotControl = 0;
                titleOwner = 0;
            }
            if (!GUI.enabled || GUIUtility.hotControl != 0 || !area.Contains(e.mousePosition))
                return;
            var p = Input.mousePosition;
            downX = p.x;
            downY = p.y;
            fromX = Mathf.Clamp(anchorX, 0, roomX);
            fromY = Mathf.Clamp(anchorY, 0, roomY);
            GUIUtility.hotControl = titleOwner = id;
            e.Use();
            return;
        }
        if (titleOwner == 0)
            return;
        bool up = e.type == EventType.MouseUp && e.button == 0;
        bool drag = e.type == EventType.MouseDrag && e.button == 0;
        bool repaint = e.type == EventType.Repaint;
        if (drag || up || (repaint && Input.GetMouseButton(0)))
        {
            var p = Input.mousePosition;
            if (p.x != downX || anchorX <= roomX)
                anchorX = Mathf.Clamp(fromX + (p.x - downX), 0, roomX);
            if (p.y != downY || anchorY <= roomY)
                anchorY = Mathf.Clamp(fromY + (downY - p.y), 0, roomY);
            if (up || drag)
                e.Use();
        }
        if (up || (repaint && !Input.GetMouseButton(0)))
        {
            GUIUtility.hotControl = 0;
            titleOwner = 0;
        }
    }
    protected void Window(ref Rect box, GUI.WindowFunction panel)
    {
        Matrix4x4 oldMatrix = GUI.matrix;
        Color c = GUI.color, cc = GUI.contentColor, bc = GUI.backgroundColor;
        try
        {
            GUI.color = GUI.contentColor = GUI.backgroundColor = Color.white;
            if (icons == null)
                InitUi();

            scale = Mathf.Min(1, Mathf.Min((Screen.width - 4) / box.width, (Screen.height - 4) / box.height));
            scale = Mathf.Max(.1f, scale);
            if (Screen.width < 5 || Screen.height < 5)
                return;
            if (!placedByUser)
            {
                anchorX = box.x * scale;
                anchorY = box.y * scale;
                placedByUser = true;
            }
            float edgeX = Mathf.Max(0, Screen.width - box.width * scale);
            float edgeY = Mathf.Max(0, Screen.height - box.height * scale);
            box.x = Mathf.Clamp(anchorX, 0, edgeX) / scale;
            box.y = Mathf.Clamp(anchorY, 0, edgeY) / scale;
            roomX = edgeX;
            roomY = edgeY;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1)) * oldMatrix;
            GUI.Window(GetInstanceID(), box, panel, "", GUIStyle.none);
            box.x = Mathf.Clamp(anchorX, 0, edgeX) / scale;
            box.y = Mathf.Clamp(anchorY, 0, edgeY) / scale;
        }
        finally
        {
            GUI.matrix = oldMatrix;
            GUI.color = c;
            GUI.contentColor = cc;
            GUI.backgroundColor = bc;
        }
    }

    protected void Header(int width, int height, string brand, string detail)
    {
        Fill(0, 0, width, height, line);
        Fill(1, 1, width - 2, height - 2, bg);
        Fill(1, 1, width - 2, 54, rail);
        if (mission != null) Paint(new Rect(10,5,44,44),Color.white,mission);
        else Icon(0,18,15,25,accent);
        Txt(63,5,122,18,"TATARA WORKS",accent,tiny);
        Txt(62,20,126,26,brand,text,title);
        Txt(196,14,width-413,28,detail,muted,tiny);
        Fill(1,54,width-2,1,line);
        MoveTitle(new Rect(0, 0, 294, 52));
    }
    protected bool Tab(int x, int y, int w, int h, string label, int icon, bool on)
    {
        Rect r = new Rect(x, y, w, h);
        Fill(x, y, w, h, on ? activeFill : r.Contains(Event.current.mousePosition) ? hover : rail);
        if (on)
            Fill(x, y, 3, h, accent);
        Icon(icon, x + 12, y + (h - 20) / 2, 20, on ? accent : text);
        Txt(x + 41, y, w - 44, h, label, on ? accent : text, on ? bold : normal);
        return GUI.Button(r, "", GUIStyle.none);
    }
}
}
