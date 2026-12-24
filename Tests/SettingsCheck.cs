// Run in a temporary directory with test.sh. Write and read run in separate processes.
using System;
using System.Globalization;
using System.IO;
using System.Threading;
using Emberwake;
class SettingsCheck
{
    static void Verify(bool valid, string name)
    {
        if (!valid)
            throw new Exception(name);
        Console.WriteLine("PASS   " + name);
    }
    static void Main(string[] args)
    {
        string path = Path.Combine(args[1], "settings.ini");
        var file = new Settings(path);
        if (args[0] == "write")
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR");
            Verify(file.Load() == "Defaults", "first launch without settings");
            float light = 3.23f, bulb = 5.01321f, left = 390.5f;
            bool sparks = false;
            int quality = 2;
            Profile p = file.Current;
            p.Bind("Intensity", ref light, .10f, 4, false);
            p.Bind("BulbLength", ref bulb, 1, 6, false);
            p.Bind("WindowX", ref left, 0, 65535, false);
            p.Bind("Sparks", ref sparks, false);
            p.Bind("Quality", ref quality, 3, false);
            for (int i = 0; i < Settings.Slots; i++)
            {
                var slot = new Profile { Name = "Look " + i };
                slot.Values["Intensity"] = .5f + i * .5f;
                file.Looks[i] = slot;
            }
            Verify(file.Save() && File.ReadAllText(path).Contains("Intensity=3.23"),
                   "write invariant values and five named looks");
            return;
        }
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        Verify(file.Load() == "Saved" && file.Looks[0].Name == "Look 0" &&
                   file.Looks[4].Values["Intensity"] == 2.5f,
               "fresh process restores independent slots");
        var live = file.Current;
        float value = 1, x = 0;
        bool enabled = true;
        int tier = 0;
        live.Bind("BulbLength", ref value, 1, 6, true);
        live.Bind("WindowX", ref x, 0, 65535, true);
        live.Bind("Sparks", ref enabled, true);
        live.Bind("Quality", ref tier, 3, true);
        Verify(value == 5.01321f && x == 390.5f && !enabled && tier == 2,
               "restart restores floats, toggle, window position and tier");
        live.Bind("BulbLength", ref value, 1, 6, false);
        Verify(!live.Changed, "same settings do not trigger autosave");
        live.Values["Quality"] = 1.5f;
        live.Values["BulbLength"] = 99;
        live.Bind("Quality", ref tier, 3, true);
        live.Bind("BulbLength", ref value, 1, 6, true);
        Verify(value == 5.01321f && tier == 2 && Settings.Clean("a\n=[x]") == "ax",
               "invalid ranges, fractional tier and unsafe name characters rejected");
        value = 3;
        live.Bind("BulbLength", ref value, 1, 6, false);
        live.Bind("Quality", ref tier, 3, false);
        Verify(live.Changed && file.Save() && File.Exists(path + ".bak") && !File.Exists(path + ".tmp"),
               "changed settings rotate a backup");
        File.WriteAllText(path, "; Emberwake 1\n[Current]\nIntensity=NaN\n; end");
        file = new Settings(path);
        Verify(file.Load() == "Backup loaded" && file.Current.Values["BulbLength"] == 5.01321f && file.Save(),
               "damaged primary recovers from backup");
        Verify(File.ReadAllText(path + ".bak").Contains("Intensity=3.23"),
               "recovery protects known good backup");
        File.WriteAllText(path, "incomplete");
        File.WriteAllText(path + ".bak", "incomplete");
        file = new Settings(path);
        Verify(file.Load() == "Load failed" && file.Current.Values.Count == 0,
               "truncated files leave defaults intact");
        Verify(!new Settings(Path.Combine(path, "bad.ini")).Save(), "write failure stays nonfatal");
        Console.WriteLine("11 settings checks passed");
    }
}
