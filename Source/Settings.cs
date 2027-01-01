// Emberwake 0.16.0 | MIT | Local preferences independent of Unity and game saves.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Emberwake
{
internal sealed class Profile
{
    internal readonly Dictionary<string, float> Values = new Dictionary<string, float>();
    internal string Name = "";
    internal bool Changed;
    // The same binding list handles capture and restore. Missing and invalid
    // values leave the built-in defaults alone. Capture allocates no strings.
    internal void Bind(string key, ref float value, float min, float max, bool restore)
    {
        float saved;
        bool found = Values.TryGetValue(key, out saved);
        if (restore)
        {
            if (found && saved >= min && saved <= max)
                value = saved;
        }
        else if (!found || saved != value)
        {
            Values[key] = value;
            Changed = true;
        }
    }
    internal void Bind(string key, ref int value, int max, bool restore)
    {
        float n = value;
        Bind(key, ref n, 0, max, restore);
        if (restore && n == (int)n)
            value = (int)n;
    }
    internal void Bind(string key, ref bool value, bool restore)
    {
        int n = value ? 1 : 0;
        Bind(key, ref n, 1, restore);
        value = n == 1;
    }
}

internal sealed class Settings
{
    const string Header = "; Emberwake 1", Footer = "; end";
    internal const int Slots = 5;
    internal Profile Current = new Profile();
    internal readonly Profile[] Looks = new Profile[Slots];
    readonly string path;
    readonly string study, snapshot;
    bool recovered;
    string original;
    internal bool Protected { get; private set; }
    internal Settings(string file) { path = file; }
    Settings(string directory, string legacyStudy) : this(Path.Combine(directory, "settings.ini"))
    {
        study = Path.Combine(directory, legacyStudy);
        snapshot = Path.Combine(directory, "settings.pre-0.16.ini");
    }
    internal static Settings ForGame(string root)
    {
        return new Settings(Path.Combine(root, "GameData/Emberwake/PluginData"), "study09d.ini");
    }

    internal static string Clean(string text)
    {
        var result = new StringBuilder();
        foreach (char c in text)
        {
            if (result.Length == 20)
                break;
            if (char.IsLetterOrDigit(c) || " ._-+".IndexOf(c) >= 0)
                result.Append(c);
        }
        return result.ToString().Trim();
    }

    internal string Load()
    {
        recovered = Protected = false;
        original = null;
        if (Read(path) || (recovered = Read(path + ".bak")))
        {
            // 0.15.3 stored full values without a base look. Save the known good
            // file once before changing it, even if it came from the backup.
            if (snapshot != null && !Current.Values.ContainsKey("BaseLook"))
                original = recovered ? path + ".bak" : path;
            return recovered ? "Backup loaded" : "Saved";
        }
        if (File.Exists(path) || File.Exists(path + ".bak"))
        {
            // A broken public file never authorizes a silent default or study overwrite.
            Protected = true;
            return "Load failed";
        }
        // Study builds saved separately. Read only when no public file exists.
        // All writes still go to settings.ini. Never merge slots from two profiles.
        if (study != null)
        {
            if (Read(study) || Read(study + ".bak"))
                return "Imported";
            if (File.Exists(study) || File.Exists(study + ".bak"))
                return "Study unreadable";
        }
        return "Defaults";
    }

    bool Read(string file)
    {
        try
        {
            if (!File.Exists(file) || new FileInfo(file).Length > 65536)
                return false;
            string[] lines = File.ReadAllLines(file);
            if (lines.Length < 4 || lines[0] != Header || lines[1] != "[Current]" ||
                lines[lines.Length - 1] != Footer)
                return false;
            var current = new Profile();
            var slots = new Profile[Slots];
            Profile p = current;
            for (int i = 2; i < lines.Length - 1; i++)
            {
                string line = lines[i];
                if (line.StartsWith("[Look ", StringComparison.Ordinal) &&
                    line.EndsWith("]", StringComparison.Ordinal))
                {
                    int index;
                    if (!int.TryParse(line.Substring(6, line.Length - 7), NumberStyles.None,
                                      CultureInfo.InvariantCulture, out index) ||
                        index < 1 || index > Slots || slots[index - 1] != null)
                        return false;
                    p = slots[index - 1] = new Profile();
                    continue;
                }
                int split = line.IndexOf('=');
                if (split <= 0 || split > 48)
                    return false;
                string key = line.Substring(0, split), data = line.Substring(split + 1);
                if (key == "Name" && p != current)
                    p.Name = Clean(data);
                else
                {
                    float number;
                    if (!float.TryParse(data, NumberStyles.Float, CultureInfo.InvariantCulture, out number) ||
                        float.IsInfinity(number) || float.IsNaN(number) || p.Values.ContainsKey(key))
                        return false;
                    p.Values.Add(key, number);
                }
            }
            if (!current.Values.ContainsKey("Intensity"))
                return false;
            foreach (var look in slots)
                if (look != null && (look.Name.Length == 0 || !look.Values.ContainsKey("Intensity")))
                    return false;
            Current = current;
            slots.CopyTo(Looks, 0);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
    static void Write(TextWriter output, Profile p)
    {
        foreach (var pair in p.Values)
            output.WriteLine(pair.Key + "=" + pair.Value.ToString("R", CultureInfo.InvariantCulture));
    }
    internal bool Save()
    {
        try
        {
            if (Protected) return false;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (original != null && !File.Exists(snapshot))
            {
                // Finish the copy before publishing the snapshot. Never rotate it.
                string copy = snapshot + ".tmp";
                File.Copy(original, copy, true);
                File.Move(copy, snapshot);
            }
            string temp = path + ".tmp";
            using (var output = new StreamWriter(temp, false, new UTF8Encoding(false)))
            {
                output.WriteLine(Header);
                output.WriteLine("[Current]");
                Write(output, Current);
                for (int i = 0; i < Slots; i++)
                {
                    Profile p = Looks[i];
                    if (p == null)
                        continue;
                    output.WriteLine("[Look " + (i + 1) + "]");
                    output.WriteLine("Name=" + Clean(p.Name));
                    Write(output, p);
                }
                output.WriteLine(Footer);
            }
            if (!File.Exists(path))
                File.Move(temp, path);
            else
            {
                // Never rotate a corrupt primary over the copy we just recovered.
                string backup = recovered ? null : path + ".bak";
                try
                {
                    File.Replace(temp, path, backup);
                }
                catch (PlatformNotSupportedException)
                {
                    if (backup != null)
                        File.Copy(path, backup, true);
                    File.Copy(temp, path, true);
                    File.Delete(temp);
                }
            }
            recovered = false;
            original = null;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
}
