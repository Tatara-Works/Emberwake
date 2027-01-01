// MIT. Offline integration test for the real Settings implementation.
// The inputs are synthetic profiles saved with the public and study DLLs.
using System;
using System.IO;
using System.Globalization;
using System.Threading;
using Emberwake;
class UpgradeCheck
{
    static int passed;
    static void Verify(bool ok, string label)
    {
        if (!ok) throw new Exception(label);
        passed++;
    }
    static void Compare(Profile a, Profile b)
    {
        Verify(a.Name==b.Name && a.Values.Count==b.Values.Count, "profile name/key count changed");
        foreach (var v in a.Values)
            Verify(b.Values[v.Key]==v.Value, "changed " + v.Key);
    }
    static void Main(string[] args)
    {
        Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
        string root = args[0];
        string dir=Path.Combine(root,"GameData/Emberwake/PluginData");
        string pub=Path.Combine(dir,"settings.ini"), bak=pub+".bak";
        string study=Path.Combine(dir,"study09d.ini"), snapshot=Path.Combine(dir,"settings.pre-0.16.ini");
        string old=File.ReadAllText("Tests/Fixtures/legacy.txt"), h=File.ReadAllText("Tests/Fixtures/study.txt");
        var clean = Settings.ForGame(root);
        Verify(clean.Load()=="Defaults" && !Directory.Exists(dir),"clean load must not write");
        Directory.CreateDirectory(dir);
        File.WriteAllText(study,h);
        var first=Settings.ForGame(root);
        Verify(first.Load()=="Imported" && first.Current.Values["BaseLook"]==2,"study import");
        Verify(!File.Exists(pub) && first.Save(),"study copy");
        Verify(File.ReadAllText(study)==h && !File.Exists(snapshot),"study untouched");
        var copied=Settings.ForGame(root);
        Verify(copied.Load()=="Saved","study restart");
        Compare(first.Current,copied.Current);
        Compare(first.Looks[0],copied.Looks[0]);
        File.WriteAllText(pub,old);
        File.WriteAllText(bak,h);
        var current=Settings.ForGame(root);
        Verify(current.Load()=="Saved" && current.Current.Values.Count==51,"public first");
        Verify(!File.Exists(snapshot) && File.ReadAllText(pub)==old,"load must not write");
        current.Current.Values["BaseLook"]=6;
        Verify(current.Save() && File.ReadAllText(snapshot)==old,"snapshot before conversion");
        var restart=Settings.ForGame(root);
        Verify(restart.Load()=="Saved","restart");
        Compare(current.Current,restart.Current);
        for (int i=0;i<Settings.Slots;i++)Compare(current.Looks[i],restart.Looks[i]);
        restart.Current.Values["Quality"]=0;
        Verify(restart.Save() && File.ReadAllText(snapshot)==old,"snapshot never rotates");
        File.Delete(snapshot);
        File.WriteAllText(bak,old);
        File.WriteAllText(pub,"truncated");
        var safe=Settings.ForGame(root);
        Verify(safe.Load()=="Backup loaded" && safe.Save(),"backup recovery");
        Verify(File.ReadAllText(snapshot)==old && File.ReadAllText(bak)==old,"protect recovered source");
        File.WriteAllText(pub,"broken");
        File.WriteAllText(bak,"damaged");
        var locked=Settings.ForGame(root);
        Verify(locked.Load()=="Load failed" && locked.Protected && !locked.Save(),"protect corrupt files");
        Verify(File.ReadAllText(pub)=="broken" && File.ReadAllText(bak)=="damaged","corrupt files left in place");
        File.Delete(pub); File.Delete(bak);
        File.WriteAllText(study+".bak",h);
        File.WriteAllText(study,"broken");
        var studyFallback=Settings.ForGame(root);
        Verify(studyFallback.Load()=="Imported" && studyFallback.Save(),"recover study backup");
        Verify(File.ReadAllText(study)=="broken" && File.ReadAllText(study+".bak")==h,"leave study alone");
        Console.WriteLine("PASS  {0} preference checks across upgrades, study import and recovery",passed);
    }
}
